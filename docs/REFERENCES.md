# PC CARE 참고 자료

## Windows와 .NET

- [GetSystemTimes](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-getsystemtimes), [GlobalMemoryStatusEx](https://learn.microsoft.com/en-us/windows/win32/api/sysinfoapi/nf-sysinfoapi-globalmemorystatusex) — CPU와 물리 메모리 측정값의 의미.
- [Win32_VideoController](https://learn.microsoft.com/en-us/windows/win32/cimwin32prov/win32-videocontroller), [DXGI_ADAPTER_DESC1](https://learn.microsoft.com/en-us/windows/win32/api/dxgi/ns-dxgi-dxgi_adapter_desc1) — 장치 이름과 전용 그래픽 메모리.
- [Process.WorkingSet64](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.process.workingset64), [NetworkInterface](https://learn.microsoft.com/en-us/dotnet/api/system.net.networkinformation.networkinterface), [DriveInfo](https://learn.microsoft.com/en-us/dotnet/api/system.io.driveinfo) — 프로세스, 링크 상태, 용량 API.
- [EventLogReader](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.eventing.reader.eventlogreader), [이벤트 ID 41 조사](https://learn.microsoft.com/en-us/troubleshoot/windows-client/performance/event-id-41-restart), [재시작 이벤트 조사](https://learn.microsoft.com/en-us/troubleshoot/windows-server/performance/troubleshoot-unexpected-reboots-system-event-logs) — 로그 조회와 종료 기록 해석.
- [MSFT_PhysicalDisk](https://learn.microsoft.com/en-us/windows-hardware/drivers/storage/msft-physicaldisk), [MSFT_StorageReliabilityCounter](https://learn.microsoft.com/en-us/windows-hardware/drivers/storage/msft-storagereliabilitycounter) — 물리 디스크와 신뢰성 카운터.
- [SQL Server 매개변수](https://learn.microsoft.com/en-us/dotnet/framework/data/adonet/configuring-parameters-and-parameter-data-types) — 쿼리 매개변수와 데이터 형식.
- [LibreHardwareMonitorLib 0.9.6](https://www.nuget.org/packages/LibreHardwareMonitorLib/0.9.6), [v0.9.6 소스](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/tree/v0.9.6) — CPU·GPU 센서 API와 버전 확인.

- [Windows NVMe 장치 정보 조회](https://learn.microsoft.com/en-us/windows/win32/fileio/working-with-nvme-devices), [NVMe SMART 로그](https://learn.microsoft.com/en-us/windows/win32/api/nvme/ns-nvme-nvme_health_info_log), [NVIDIA NVML 장치 조회](https://docs.nvidia.com/deploy/nvml-api/latest/api/group__nvmlDeviceQueries.html) — 읽기 전용 장치 조회와 전용 그래픽 메모리.
