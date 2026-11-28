# 외부 구성 요소 및 라이선스

PC CARE는 아래 NuGet 패키지의 DLL을 수정 없이 사용합니다. 직접 참조와 전이 의존성의 버전은 `src/PCCare/packages.lock.json` 및 복원된 NuGet 패키지의 메타데이터에서 확인했습니다. 각 구성 요소의 원저작권 고지와 라이선스는 함께 배포되는 `licenses/`에 있습니다.

## 하드웨어 조회 구성 요소

| 구성 요소 | 버전 | 라이선스 | 역할 | 원본 |
| --- | --- | --- | --- | --- |
| LibreHardwareMonitorLib | 0.9.6 | MPL-2.0 | PC CARE가 직접 참조하는 CPU·GPU 온도 조회 라이브러리 | [NuGet](https://www.nuget.org/packages/LibreHardwareMonitorLib/0.9.6), [릴리스 소스](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/tree/v0.9.6) |
| BlackSharp.Core | 1.0.7 | MPL-2.0 | 하드웨어 조회 라이브러리 내부 공통 기능 | [NuGet](https://www.nuget.org/packages/BlackSharp.Core/1.0.7), [해당 소스](https://github.com/Blacktempel/BlackSharp/tree/c70b735c6cec123ee8a046ac4a0bc6c606f52cf0) |
| DiskInfoToolkit | 1.1.2 | MPL-2.0 | LibreHardwareMonitor가 참조하는 저장장치 정보 라이브러리 | [NuGet](https://www.nuget.org/packages/DiskInfoToolkit/1.1.2), [해당 소스](https://github.com/Blacktempel/DiskInfoToolkit/tree/25319eae5781e75bcf141e844ceab2afe94d40ea) |
| HidSharp | 2.6.4 | Apache-2.0 | LibreHardwareMonitor의 HID 장치 조회 의존성 | [NuGet](https://www.nuget.org/packages/HidSharp/2.6.4), [제작자 사이트](https://software.seekye.com/hidsharp) |
| RAMSPDToolkit-NDD | 1.4.2 | MPL-2.0 | LibreHardwareMonitor의 RAM SPD 지원 의존성, 드라이버 미포함 판 | [NuGet](https://www.nuget.org/packages/RAMSPDToolkit-NDD/1.4.2), [해당 소스](https://github.com/Blacktempel/RAMSPDToolkit/tree/3b47b960e0830fef344624ad5e389675d5f0a1ce) |

LibreHardwareMonitor의 저작권은 원저작자와 기여자에게 있습니다. BlackSharp.Core, DiskInfoToolkit, RAMSPDToolkit-NDD의 패키지에는 Florian K.의 저작권이 표시되어 있습니다. HidSharp의 패키지에는 Copyright 2010–2025 James F. Bellinger가 표시되어 있습니다. MPL 적용 소스는 표의 원본 링크에서 같은 버전으로 받을 수 있습니다. 사용자는 각 라이선스의 조건에 따라 해당 구성 요소를 수정하거나 다시 빌드할 수 있습니다. [MPL 2.0 전문](licenses/MPL-2.0.txt) · [LibreHardwareMonitor 원본 고지](licenses/LibreHardwareMonitor-0.9.6-THIRD-PARTY-NOTICES.txt) · [HidSharp Apache 2.0 전문](licenses/HidSharp-2.6.4-APACHE-2.0.txt)

### DLL에 포함된 구성 요소

- LibreHardwareMonitorLib 0.9.6에는 namazso와 기여자의 PawnIO.Modules 0.2.2 모듈 바이너리 12개가 들어 있습니다. DLL 리소스와 상류 변경 기록에서 이를 확인했습니다. 원본 LGPL 2.1 전문과 해당 버전의 소스 아카이브를 배포 자료에 포함합니다. 모듈 수정이나 디버깅을 위해 LGPL에서 허용하는 행위는 해당 라이선스 조건을 따릅니다. 설치형 PawnIO 드라이버는 시스템에 이미 설치된 경우 사용될 수 있으며, 이 배포본에는 설치 파일이나 드라이버를 동봉하지 않습니다. [모듈 버전 근거](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/pull/2174) · [소스 및 릴리스](https://github.com/namazso/PawnIO.Modules/releases/tag/0.2.2) · [LGPL 2.1 전문](licenses/PawnIO.Modules-0.2.2-LGPL-2.1.txt) · [동봉 소스](licenses/source/PawnIO.Modules-0.2.2.tar.gz)
- DiskInfoToolkit 1.1.2에는 PCI ID 2025.11.16과 USB ID 2025.09.15 데이터가 내장되어 있습니다. 데이터는 양쪽 원본이 허용하는 BSD-3-Clause 조건으로 동봉된 DLL에 포함됩니다. DiskInfoToolkit 원본 README가 출처로 명시한 CrystalDiskInfo의 MIT 고지도 함께 제공합니다. [PCI ID 프로젝트](https://pci-ids.ucw.cz/) · [USB ID 프로젝트](https://usb-ids.gowdy.us/) · [BSD 전문과 데이터 출처](licenses/PCI-USB-IDs-BSD-3-Clause.txt) · [DiskInfoToolkit 원본](https://github.com/Blacktempel/DiskInfoToolkit/tree/25319eae5781e75bcf141e844ceab2afe94d40ea#license) · [CrystalDiskInfo MIT 전문](licenses/CrystalDiskInfo-MIT.txt)

## Microsoft 패키지

아래 패키지는 하드웨어 라이브러리의 전이 의존성입니다. 메모리 버퍼, 코드 모델, WMI, 벡터 처리 또는 Windows 권한 관련 런타임 지원에 사용됩니다. 모두 Microsoft Corporation이 제공하며 MIT 라이선스입니다. .NET Framework에 포함된 표준 API도 운영체제에서 제공되는 구성 그대로 사용합니다. [Microsoft MIT 전문](licenses/Microsoft-MIT.txt)

| 패키지 | 버전 | 공식 패키지 |
| --- | --- | --- |
| System.Buffers | 4.6.1 | [NuGet](https://www.nuget.org/packages/System.Buffers/4.6.1) |
| System.CodeDom | 10.0.2 | [NuGet](https://www.nuget.org/packages/System.CodeDom/10.0.2) |
| System.Management | 10.0.2 | [NuGet](https://www.nuget.org/packages/System.Management/10.0.2) |
| System.Memory | 4.6.3 | [NuGet](https://www.nuget.org/packages/System.Memory/4.6.3) |
| System.Numerics.Vectors | 4.6.1 | [NuGet](https://www.nuget.org/packages/System.Numerics.Vectors/4.6.1) |
| System.Runtime.CompilerServices.Unsafe | 6.1.2 | [NuGet](https://www.nuget.org/packages/System.Runtime.CompilerServices.Unsafe/6.1.2) |
| System.Security.AccessControl | 6.0.0 | [NuGet](https://www.nuget.org/packages/System.Security.AccessControl/6.0.0) |
| System.Security.Principal.Windows | 5.0.0 | [NuGet](https://www.nuget.org/packages/System.Security.Principal.Windows/5.0.0) |
| System.Threading.AccessControl | 10.0.3 | [NuGet](https://www.nuget.org/packages/System.Threading.AccessControl/10.0.3) |

System.CodeDom, System.Management, System.Threading.AccessControl의 NuGet 고지 파일은 세 패키지에서 내용이 같아 한 부를 제공합니다. 아래 두 Windows 권한 패키지의 고지는 각 패키지에 동봉된 파일을 사용합니다. [Microsoft .NET 10.0.2–10.0.3 고지](licenses/Microsoft-dotnet-10.0.2-10.0.3-THIRD-PARTY-NOTICES.txt) · [System.Security.AccessControl 6.0.0 고지](licenses/Microsoft-System.Security.AccessControl-6.0.0-THIRD-PARTY-NOTICES.txt) · [System.Security.Principal.Windows 5.0.0 고지](licenses/Microsoft-System.Security.Principal.Windows-5.0.0-THIRD-PARTY-NOTICES.txt)

Windows x64 Release에 동봉된 DLL 13개를 NuGet 원본의 SHA-256과 대조했습니다. System.Management는 패키지 복원 목록에도 있지만, 실행 시에는 .NET Framework에 포함된 동일한 어셈블리 식별자의 구성 요소를 사용합니다.

## 실행 환경 및 참고 자료

SQL Server는 사용자가 설치한 환경에서 사용합니다. ADO.NET으로 접속하며 SQL Server 설치 파일은 배포본에 포함하지 않습니다. 저장장치 상태 조회와 드라이브 용량 계산에는 Windows Storage WMI, Windows의 NVMe 읽기 전용 장치 정보 조회 및 .NET Framework API를 사용합니다. NVIDIA 전용 메모리는 설치된 그래픽 드라이버의 NVML API를 사용할 수 있습니다. NVIDIA DLL은 배포본에 포함하지 않습니다.
