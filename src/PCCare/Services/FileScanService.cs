using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Threading;

namespace PCCare
{
    public sealed class ScannedFile
    {
        public string Name { get; }
        public string FullPath { get; }
        public long Bytes { get; }

        internal ScannedFile(FileInfo file, long bytes)
        {
            Name = file.Name;
            FullPath = file.FullName;
            Bytes = bytes;
        }
    }

    public sealed class FileScanProgress
    {
        public long VisitedFolders { get; }
        public long VisitedFiles { get; }
        public int Matches { get; }
        public long SkippedEntries { get; }
        public long Errors { get; }

        internal FileScanProgress(long folders, long files, int matches, long skippedEntries, long errors)
        {
            VisitedFolders = folders;
            VisitedFiles = files;
            Matches = matches;
            SkippedEntries = skippedEntries;
            Errors = errors;
        }
    }

    public sealed class FileScanResult
    {
        public IReadOnlyList<ScannedFile> Files { get; }
        public FileScanProgress Progress { get; }

        internal FileScanResult(List<ScannedFile> files, FileScanProgress progress)
        {
            Files = files.AsReadOnly();
            Progress = progress;
        }
    }

    public static class FileScanService
    {
        public static FileScanResult Scan(string root, long minimumBytes, CancellationToken token,
            IProgress<FileScanProgress> progress = null)
        {
            if (minimumBytes < 0)
                throw new ArgumentOutOfRangeException(nameof(minimumBytes));

            token.ThrowIfCancellationRequested();
            var rootFolder = new DirectoryInfo(Path.GetFullPath(root));
            FileAttributes rootAttributes = File.GetAttributes(rootFolder.FullName);
            if ((rootAttributes & FileAttributes.Directory) == 0)
                throw new IOException("폴더 또는 드라이브를 선택하세요.");
            if ((rootAttributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("연결 지점을 따라가면 같은 폴더를 다시 탐색할 수 있습니다. 연결 대상 폴더를 직접 선택하세요.");

            var results = new List<ScannedFile>();
            var pending = new Stack<DirectoryInfo>();
            pending.Push(rootFolder);
            long visitedFolders = 0;
            long visitedFiles = 0;
            long skippedEntries = 0;
            long errors = 0;
            var stopwatch = Stopwatch.StartNew();

            void ReportProgress(bool force = false)
            {
                if (progress == null || (!force && stopwatch.ElapsedMilliseconds < 200))
                    return;
                progress.Report(new FileScanProgress(visitedFolders, visitedFiles, results.Count, skippedEntries, errors));
                stopwatch.Restart();
            }

            ReportProgress(true);
            while (pending.Count > 0)
            {
                token.ThrowIfCancellationRequested();
                DirectoryInfo folder = pending.Pop();
                try
                {
                    // An entry may be replaced while it is waiting in the stack.
                    if ((File.GetAttributes(folder.FullName) & FileAttributes.ReparsePoint) != 0)
                    {
                        skippedEntries++;
                        continue;
                    }

                    visitedFolders++;
                    foreach (FileSystemInfo entry in folder.EnumerateFileSystemInfos())
                    {
                        token.ThrowIfCancellationRequested();
                        try
                        {
                            FileAttributes attributes = entry.Attributes;
                            if ((attributes & FileAttributes.ReparsePoint) != 0)
                            {
                                skippedEntries++;
                            }
                            else if (entry is DirectoryInfo childFolder)
                            {
                                pending.Push(childFolder);
                            }
                            else if (entry is FileInfo file)
                            {
                                visitedFiles++;
                                long length = file.Length;
                                if (length >= minimumBytes)
                                    results.Add(new ScannedFile(file, length));
                            }
                        }
                        catch (Exception exception) when (IsReadFailure(exception))
                        {
                            errors++;
                        }
                        ReportProgress();
                    }
                }
                catch (Exception exception) when (IsReadFailure(exception))
                {
                    errors++;
                }
                ReportProgress();
            }

            token.ThrowIfCancellationRequested();
            results.Sort((left, right) => right.Bytes.CompareTo(left.Bytes));
            token.ThrowIfCancellationRequested();
            ReportProgress(true);
            return new FileScanResult(results,
                new FileScanProgress(visitedFolders, visitedFiles, results.Count, skippedEntries, errors));
        }

        private static bool IsReadFailure(Exception exception)
        {
            return exception is IOException || exception is UnauthorizedAccessException || exception is SecurityException;
        }
    }
}
