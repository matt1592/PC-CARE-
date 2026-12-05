using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace PCCare
{
    // AI 도움: CPU 온도가 필요할 때만 UAC로 측정용 프로세스를 실행하고,
    // 일반 권한의 메인 창은 Named Pipe로 센서값을 받는다.
    internal sealed class CpuTemperatureSession : IDisposable
    {
        internal const string ReaderArgument = "--cpu-temperature-reader";
        private const string PipePrefix = "PCCare.CpuTemperature.";
        private const int MaximumSensors = 256;
        private readonly Guid sessionId = Guid.NewGuid();
        private readonly NamedPipeServerStream pipe;

        internal CpuTemperatureSession()
        {
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            {
                var security = new PipeSecurity();
                security.SetAccessRuleProtection(true, false);
                security.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null),
                    PipeAccessRights.FullControl, AccessControlType.Deny));
                security.AddAccessRule(new PipeAccessRule(identity.User, PipeAccessRights.FullControl, AccessControlType.Allow));
                security.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
                    PipeAccessRights.Write | PipeAccessRights.ReadPermissions, AccessControlType.Allow));
                pipe = new NamedPipeServerStream(PipePrefix + sessionId.ToString("N"), PipeDirection.In, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 4096, 0, security);
            }
        }

        internal static bool IsAdministrator()
        {
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }

        internal async Task RunAsync(IProgress<List<TemperatureItem>> updates)
        {
            using (Process current = Process.GetCurrentProcess())
            using (Process reader = await Task.Run(() => StartElevatedCpuReader(current.Id)).ConfigureAwait(false))
            {
                if (reader == null)
                    throw new InvalidOperationException("The Windows sensor reader did not start.");

                using (var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(12)))
                using (deadline.Token.Register(() => pipe.Dispose()))
                {
                    await pipe.WaitForConnectionAsync().ConfigureAwait(false);
                }

                if (!GetNamedPipeClientProcessId(pipe.SafePipeHandle, out uint clientId) || clientId != (uint)reader.Id)
                    throw new IOException("The sensor connection did not come from the launched reader.");

                await Task.Run(() => Receive(updates)).ConfigureAwait(false);
            }
        }

        private Process StartElevatedCpuReader(int ownerId)
        {
            string executable = typeof(CpuTemperatureSession).Assembly.Location;
            return Process.Start(new ProcessStartInfo
            {
                FileName = executable,
                WorkingDirectory = Path.GetDirectoryName(executable),
                Arguments = ReaderArgument + " " + sessionId.ToString("N") + " " + ownerId.ToString(CultureInfo.InvariantCulture),
                UseShellExecute = true,
                Verb = "runas"
            });
        }

        private void Receive(IProgress<List<TemperatureItem>> updates)
        {
            using (var reader = new BinaryReader(pipe, Encoding.UTF8, leaveOpen: true))
            {
                while (true)
                {
                    int count = reader.ReadInt32();
                    if (count < 0 || count > MaximumSensors)
                        throw new InvalidDataException("Invalid CPU sensor count.");

                    var readings = new List<TemperatureItem>(count);
                    for (int i = 0; i < count; i++)
                    {
                        string device = reader.ReadString();
                        string sensor = reader.ReadString();
                        float value = reader.ReadSingle();
                        if (TemperatureService.IsValid(value) && TemperatureService.IsAbsoluteTemperature(sensor))
                            readings.Add(new TemperatureItem { Kind = "CPU", Device = device, Sensor = sensor, Celsius = value });
                    }
                    updates.Report(readings);
                }
            }
        }

        internal static int RunReader(string[] arguments)
        {
            if (arguments.Length != 3 || !Guid.TryParseExact(arguments[1], "N", out Guid session) ||
                !int.TryParse(arguments[2], NumberStyles.None, CultureInfo.InvariantCulture, out int ownerId) ||
                ownerId <= 0 || !IsAdministrator())
                return 1;

            try
            {
                using (Process owner = Process.GetProcessById(ownerId))
                using (var client = new NamedPipeClientStream(".", PipePrefix + session.ToString("N"), PipeDirection.Out,
                    PipeOptions.None, TokenImpersonationLevel.Anonymous))
                {
                    client.Connect(5000);
                    if (!GetNamedPipeServerProcessId(client.SafePipeHandle, out uint serverId) || serverId != (uint)ownerId)
                        return 2;

                    // Ends this worker even if the window crashes while a sensor read is in progress.
                    owner.Exited += (sender, args) => Environment.Exit(0);
                    owner.EnableRaisingEvents = true;
                    using (var temperature = new TemperatureService(includeCpu: true, includeGpu: false))
                    using (var writer = new BinaryWriter(client, Encoding.UTF8, leaveOpen: true))
                    {
                        while (!owner.HasExited)
                        {
                            List<TemperatureItem> readings = temperature.Read().Take(MaximumSensors).ToList();
                            writer.Write(readings.Count);
                            foreach (TemperatureItem reading in readings)
                            {
                                writer.Write(reading.Device);
                                writer.Write(reading.Sensor);
                                writer.Write(reading.Celsius);
                            }
                            writer.Flush();
                            if (owner.WaitForExit(3000))
                                break;
                        }
                    }
                }
            }
            catch (IOException)
            {
                // The dashboard closed its pipe.
            }
            catch (Exception ex) when (ex is TimeoutException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is InvalidOperationException || ex is Win32Exception)
            {
                return 2;
            }
            return 0;
        }

        public void Dispose()
        {
            pipe.Dispose();
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out uint processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint processId);
    }
}
