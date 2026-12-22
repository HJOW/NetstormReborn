# dotnetpj 공통 출력 경계·그래픽 API 지원 설계(DN-GFX-4)

2026-12-22, 작업 PC HJOW-Athlon. 이 문서는 [DN-GFX-4](../LEFT_JOBS.dotnetpj.md#dotnet-graphics-api)의 조사·설계 결과이며, Vulkan·DirectX 12 제품 구현(DN-GFX-5~8)의 기준이다. 기존 [2.361 조사](dotnet-gfx-2361-20261222.md)·[2.362 DirectX 12 구현](dotnet-gfx-2362-20261222.md)·[2.363 ZIP 검증](dotnet-gfx-2363-20261222.md)은 변경 전 DirectX 12 이력으로 보존한다.

## 1. 조사한 실행 환경

| 항목 | 이 PC(HJOW-Athlon)에서 확인한 값 | 비고 |
| --- | --- | --- |
| OS·아키텍처 | Windows x64, .NET SDK 11.0.101, Release 빌드 성공 | Windows 10/11 x64가 우선 대상이고 ARM64 Windows는 고려 대상이다 |
| Vulkan 로더 | `C:\Windows\System32\vulkan-1.dll`, `vulkaninfo` 인스턴스 1.3.204 | Windows에는 GPU 드라이버가 Vulkan 런타임을 제공한다 |
| Vulkan 장치 | AMD Radeon(TM) Graphics, API 1.3.217, 드라이버 22.20.27.09, `VK_KHR_surface`·`VK_KHR_win32_surface` 포함 | 창 표면은 SDL HWND에 `VK_KHR_win32_surface`로 만든다 |
| DirectX 12 | 기존 2.362 경로, `NETSTORM_GFX_DIAG=1`에서 `출력 장치: DirectX 12` 로그, 120프레임 종료 0 | 회귀 결과는 [2.366](dotnet-canon-2366-20261222.md)에 적는다 |
| Vulkan NuGet | `Vortice.Vulkan` 3.4.0(net10.0), `Vortice.ShaderCompiler` 1.10.0 → `Silk.NET.Shaderc.Native` 2.23.0 | 2026-12-22 NuGet에서 받을 수 있다. Vulkan SDK 설치는 요구하지 않는다 |
| 셰이더 컴파일 | 기존 DX12는 `d3dcompiler_47` HLSL Shader Model 5.0 컴파일 | Vulkan은 SPIR-V가 필요하며 glslang/shaderc로 GLSL에서 만든다 |

## 2. 현재 경로와 공통 경계

게임 논리·8비트 화면·입력·음향은 그래픽 API와 무관하게 유지한다. API별로 달라지는 것은 **CPU가 완성한 8비트·RGBA 프레임을 창의 스왑체인까지 올려 최종 표시하는 경계**뿐이다.

| 계층 | 책임 | API 의존성 |
| --- | --- | --- |
| `Screen`·`Renderer`·`VfxDraw`·`Gump*` | 8비트 인덱스 화면과 256색 팔레트, 논리 픽셀·L2/L4a 비교 기준 | 없음(CPU) |
| `ClientHostGame.DrawNativeOutput`·`OutputRect` | 현재 표시 크기·표시 사각형(정수 배율 또는 FSR 비율 유지)·AA 여부 결정, 8비트 화면을 RGBA로 변환 | 없음(CPU) |
| `ScreenTextureConverter` | 인덱스 화면·렌더 사각형을 행 우선 RGBA8로 변환 | 없음(CPU) |
| `FrameInterpolation`·`FrameOutput` | 향상 출력의 중간 프레임 계산과 반 프레임 대기 | 없음(CPU) |
| **출력 presenter(공통 계약)** | 창 크기·스왑체인 리사이즈, 원본 RGBA 업로드, AA·FSR 업스케일 패스, 레터박스·클리어, 최종 present, 장치 손실 시 재생성 또는 실패 반환, 자원 해제 | Vulkan 또는 DirectX 12 |
| `MonoGame`/SDL2 창·입력·`OpenGlFsrPresenter` | 창·입력·오디오 장치와 OpenGL 진단·폴백 경로 | SDL2/OpenGL(기존 유지) |

### 공통 presenter 계약

`Dx12ScreenPresenter`의 현재 공개 계약을 새 API도 그대로 구현한다.

- `Create(nint windowHandle, out string reason)`은 Windows 창 핸들과 함께 장치·스왑체인·셰이더를 준비한다. 실패하면 `null`과 원인을 반환하고 만든 자원을 모두 해제한다.
- `Present(byte[] pixels, int sourceWidth, int sourceHeight, ScreenRect output, int clientWidth, int clientHeight, bool antiAlias, bool upscale)`는 다음 순서를 지킨다.
  1. 클라이언트 크기에 맞춰 스왑체인을 리사이즈한다.
  2. 원본 크기·출력 크기에 맞춰 텍스처를 준비한다.
  3. RGBA8을 업로드하고, 선택 시 13탭 AA → FSR 1.0 EASU → RCAS를 순서대로 실행한다.
  4. 검정 백버퍼에 `output` 사각형만 그린다. 사각형 밖은 검정이며, 사각형은 창 밖으로 일부 나갈 수 있다.
  5. 현재 프레임을 제출하고 present한다.
- `IsDeviceLost`/호출 예외는 장치 손실·타임아웃을 복구 가능 실패로 구분한다. `Dispose`는 대기 후 모든 네이티브 자원을 해제한다.
- 입력 좌표·`OutputRect`·표시 크기·`options.cfg` 계약은 API와 무관하게 공통 코드가 소유한다. presenter는 `Screen`이나 옵션을 읽지 않는다.

장치 선택·복구 정책은 표현 계층이 소유한다.

- 요청 API가 `vulkan`이면 Vulkan을 먼저 만들고, 만들지 못하면 Windows에서 DirectX 12를 복구 후보로 시도한 뒤, 그마저 실패하면 기존 OpenGL 경로로 내려간다.
- 요청 API가 `directx12`이면 DirectX 12만 먼저 시도하고 실패 시 OpenGL로 내려간다. Vulkan을 임의로 대신 선택하지 않는다.
- 실행 중 장치 손실이 나면 같은 API를 제한된 횟수만 다시 만든다. 재생성도 실패하면 다른 API나 OpenGL 폴백으로 내려가고 요청·실제 사용 API를 로그와 사용자 안내에 남긴다.
- `NETSTORM_NO_GPU=1`은 어느 API도 만들지 않는 기존 진단 계약을 유지한다.

## 3. API별 책임·자원·의존성

| 구분 | DirectX 12(기존 2.362 경로) | Vulkan(DN-GFX-5 신규) |
| --- | --- | --- |
| 관리 바인딩 | `Vortice.Direct3D12`·`Vortice.DXGI`·`Vortice.D3DCompiler` 3.9.0, `SharpGen.Runtime` 계열 | `Vortice.Vulkan` 3.4.0 |
| 네이티브 런타임 | Windows 포함 `d3d12.dll`·`dxgi.dll`·`d3dcompiler_47.dll` | GPU 드라이버의 `vulkan-1.dll`(Windows 10/11 기본 설치 아님, 드라이버 제공) |
| 셰이더 | HLSL Shader Model 5.0을 `d3dcompiler_47`로 실행 시 컴파일 | GLSL 450(FSR 헤더의 `A_GLSL` 경로)을 `Vortice.ShaderCompiler`/shaderc로 실행 시 SPIR-V 컴파일 |
| 장치·큐 | `ID3D12Device`·직접 명령 큐·명령 할당자·목록·펜스 | `VkInstance`·물리 장치·논리 장치·그래픽/표시 큐·명령 풀/버퍼·펜스 |
| 창 표면 | SDL HWND에 DXGI flip-model 스왑체인 | 같은 HWND에 `VK_KHR_win32_surface` 표면과 `VK_KHR_swapchain` |
| 렌더 타깃 | 백버퍼 2장·AA/EASU/RCAS 중간 텍스처, RTV/SRV 디스크립터 힙 | 같은 구성의 `VkImage`/`VkImageView`, 프레임버퍼·디스크립터 셋 |
| 업로드 | 256바이트 행 간격 업로드 버퍼 → 기본 텍스처 복사 | 같은 행 간격의 host-visible staging 버퍼 → `vkCmdCopyBufferToImage` |
| 동기화 | 자원 상태 배리어·펜스 대기 | 이미지 레이아웃 전이·파이프라인 배리어·펜스/세마포어 대기 |
| 동기·표시 | `Present(0, AllowTearing)` | FIFO 또는 지원 시 IMMEDIATE/MAILBOX를 포함한 표시 모드 선택, `vkQueuePresentKHR` |
| 장치 손실 | `DXGI_ERROR_DEVICE_REMOVED` 계열·타임아웃 | `VK_ERROR_DEVICE_LOST`·`VK_TIMEOUT`·재생성 실패 |
| 해제 | 대기 후 COM 자원 역순 해제 | `vkDeviceWaitIdle` 뒤 자원·디스크립터·파이프라인·스왑체인·표면·장치·인스턴스 해제 |

### 의존성·라이선스 고지

| 패키지·구성 요소 | 버전 | 라이선스 | 배포 포함 |
| --- | --- | --- | --- |
| `Vortice.Direct3D12`·`Vortice.DXGI`·`Vortice.D3DCompiler`·`Vortice.DirectX`·`Vortice.Mathematics`·`SharpGen.Runtime`·`SharpGen.Runtime.COM` | 기존 3.9.0 계열 | MIT | 관리 DLL을 ZIP에 포함하고 `THIRD_PARTY_NOTICES.txt`에 기록(기존) |
| `Vortice.Vulkan` | 3.4.0 | MIT | 관리 DLL을 ZIP에 포함하고 고지에 기록 |
| `Vortice.ShaderCompiler` | 1.10.0 | MIT | 관리 DLL을 ZIP에 포함하고 고지에 기록 |
| `Silk.NET.Shaderc.Native` | 2.23.0 | Apache-2.0 | Windows x64/ARM64 네이티브 shaderc DLL을 ZIP에 포함하고 라이선스 고지 |
| FSR 1.0 `ffx_a.h`·`ffx_fsr1.h` | 기존 내장 자원 | MIT(AMD) | 기존 `FSR1-LICENSE.txt` 유지 |
| `vulkan-1.dll` | OS/GPU 드라이버 | 배포하지 않음 | 실행 환경 요구 사항으로만 안내 |
| SDL2/MonoGame/DesktopGL | 기존 | 기존 고지 | 기존 유지 |

Vulkan 네이티브 DLL(shaderc)은 RID별 `runtimes/win-x64/native`·`runtimes/win-arm64/native`를 찾아 ZIP에 포함해야 한다. 패키지 DLL이 없으면 DN-GFX-5 빌드/배포에서 명시 오류로 드러낸다.

## 4. OS·API 제한

- **Windows 10/11 x64:** Vulkan 우선, DirectX 12 양쪽 지원. Vulkan은 `vulkan-1.dll`과 창 표면 확장을 제공하는 GPU 드라이버가 있어야 한다. DirectX 12는 Windows 10/11의 구성 요소다.
- **Windows ARM64:** 코드는 같은 관리 경로와 ARM64 네이티브 shaderc를 사용한다. 이 PC는 x64이므로 ARM64 실제 실행은 DN-V6 미확인 범위다.
- **Linux x86-64·Apple Silicon Mac:** DirectX 12는 쓸 수 없고 Vulkan도 플랫폼 표면(`xcb`/`wayland`/`Metal` 계층)과 장치 장치 구성이 별도다. 제품 지원은 R10 후순위로 유지하며 이번 Vulkan 코드는 Windows `VK_KHR_win32_surface`만 연결한다. 설정·저장 경로는 `$HOME/.netstorm/` 규칙을 유지한다.
- **OpenGL:** Vulkan·DirectX 12 초기화 실패와 `NETSTORM_NO_GPU=1` 진단 시 기존 MonoGame/OpenGL 경로를 남긴다. OpenGL FSR은 Vulkan/DX12를 대체하는 완료 기준이 아니다.

## 5. DN-GFX-5~8 이행 기준

1. **DN-GFX-5 Vulkan:** 위 공통 계약을 구현하는 `VulkanScreenPresenter`를 추가한다. GLSL 450 셰이더(출력·AA·EASU·RCAS)는 기존 OpenGL/FSR 알고리즘과 같고, 푸시 상수 블록으로 원본·출력 크기·목적지 좌표를 넘긴다. `ClientHostGame.Display`는 Windows에서 Vulkan을 먼저 시도하고, 실패 시 기존 DirectX 12와 OpenGL 순서로 내려간다. 실제 창 실행에서 `NETSTORM_GFX_DIAG=1`이 실제 Vulkan 선택을 출력하고 메뉴·미션 캡처가 기존과 같아야 한다.
2. **DN-GFX-6 DirectX 12 통합:** 두 presenter를 같은 요청 API·복구 정책 아래 연결한다. Windows에서 Vulkan 강제와 DirectX 12 강제를 각각 실행해 메뉴·미션·FSR/AA·창/전체화면·장치 해제/복구를 확인한다. 한 API의 리소스·설정이 다른 API에 남지 않아야 한다.
3. **DN-GFX-7 옵션·저장:** 메인 메뉴 → Options에 「그래픽 모드(그래픽 API)」 행(Vulkan/DirectX 12)과 6개 언어 번역을 추가한다. `options.cfg`의 `graphicsApi` 키(`vulkan`/`directx12`), 기본 Vulkan, 변경 시 재시작 안내·적용, 잘못된 값·미지원 API·초기화 실패 복구, Reset All 초기화, 다른 옵션 보존, 로그와 사용자 안내를 연결한다.
4. **DN-GFX-8 회귀·배포:** 같은 입력·시드·프레임에서 두 API의 논리·표시 화면을 대조하고 ZIP 패키지·DLL·shaderc·라이선스·README/BUILD_INFO를 갱신한다. 새 ZIP 일반 실행에서 두 API 양방향 선택·재시작을 확인한다.

## 6. 기존 DirectX 12 회귀(DN-GFX-4 확인)

- `dotnet build dotnetpj/Netstorm.sln -c Release --no-restore` 성공(오류 0).
- 집중 시험 `ScreenResolutionPolicyTests`·`OpenGlFsrPresenterTests`·`HostStartupSceneTests`·`ClientWindowOptionsTests`·`ClientMonitorOptionsTests` 62/62 통과.
- 개발 빌드 실제 창(DirectX 12 진단 환경 변수, 1024×768·120프레임·격리 사용자 루트) 종료 0, 표준 오류에 `출력 장치: DirectX 12`, 메뉴 스냅샷 생성. 증거는 `extracted/dn-gfx-2366/dx12-regression/`에 있다.
