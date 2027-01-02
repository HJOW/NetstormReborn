# NVIDIA SDK가 없는 PC에서 DLSS를 넣어 빌드하기와 dotnetpj 2.529·2.530 배포본(2027-01-03)

작업 PC HJOW-X3D(RTX 5080, 드라이버 596.36). 빌드 방법은 게임 코드를 바꾸지 않아 2.529 그대로이고, 뒤이은 [표시 변경](#dn-2530)이 2.530이다.

## 방법

DLSS 빌드에 필요한 것은 설치형 SDK가 아니라 NVIDIA 공개 GitHub의 파일 11개(약 63MB)다. PC마다 한 번 받으면 된다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File dotnetpj\fetch-dlss.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File dotnetpj\package-dotnetpj.ps1 D:\dist\NetstormReborn-dotnetpj.zip
```

- 빌드에는 NVIDIA 그래픽 카드가 필요 없다. Visual Studio 2026의 C++ 도구와 CMake 4.2 이상, .NET 10 SDK는 있어야 한다.
- DLSS 시험 6건은 RTX GPU가 있어야 돈다. 없는 PC에서는 건너뛰므로 HJOW-X3D에서 따로 확인한다.
- SDK 파일을 저장소에 커밋하지 않는 결정은 그대로다. 라이선스가 SDK의 단독 배포를 금지한다(4(b)).

## 바꾼 것

| 파일 | 내용 |
| --- | --- |
| `dotnetpj/fetch-dlss.ps1`(신규) | 태그 v310.9.16의 커밋으로 주소를 고정해 받고, SHA-256이 모두 맞을 때만 넣는다. `-Check`는 확인만, `-Force`는 다른 파일 교체 |
| `dotnetpj/package-dotnetpj.ps1` | DLSS 파일이 없으면 멈춘다. 전에는 DLSS 없는 배포본을 만들었다. DLSS 없이 만들려면 `-WithoutDlss`. `BUILD_INFO.txt`에 DLSS 줄을 더했다 |
| 같은 파일 | 게시를 `dotnetpj` 폴더에서 실행한다. 저장소 루트에서 부르면 `global.json`이 적용되지 않아 이 PC에서는 .NET 11 SDK가 잡혔다 |
| `dotnetpj/source-package.list` | 소스 배포판에 `fetch-dlss.ps1`을 넣는다 |

내려받기는 라이선스 동의가 되므로 빌드와 배포 스크립트가 대신 하지 않는다.

## SDK가 없는 상태의 확인

소스 배포판을 새로 만들어 빈 폴더에 풀었다. 이 폴더에는 SDK 파일이 없다. 같은 PC에서 본 것이며 다른 PC에서는 해 보지 않았다.

| 단계 | 결과 |
| --- | --- |
| 받기 전 배포 | 안내를 내고 종료 코드 1, ZIP 없음 |
| `fetch-dlss.ps1` | 11개를 받음. 기존 SDK와 내용이 같음 |
| 받은 뒤 배포 | DLSS 파일 4개가 든 ZIP(2,264항목) |
| `-WithoutDlss` | 그 4개만 빠진 ZIP(2,260항목) |
| 파일 변조 | 멈춤. `-Force`로 그 파일만 다시 받음 |

<a id="dn-2530"></a>
## 2.530 — DLSS의 판 표시

사용자 요청으로 메인 메뉴 - 옵션 - 「업스케일링 방법」의 `DLSS`를 `DLSS 4.5`로 바꿨다. 목록은 `FSR 3.1`, `DLSS 4.5`, `FSR 1.0`이다. 고유 이름이라 여섯 언어에서 같다.

- `options.cfg`의 값은 `dlss` 그대로여서 전에 고른 설정이 유지된다. DLSS 5.0은 일반에 공개된 뒤 새 값으로 더한다.
- 게임 로그의 이름과 `dn_upscaler_smoke.py`가 찾는 문구, 배포본 README도 같은 표기로 맞췄다.
- 시험 `NamesShowVersions`를 더했다. 업스케일러·DLSS·옵션·메뉴 시험 275건이 통과했고 건너뛴 것은 없다. 전체 회귀는 2.529에서 돌렸고 다시 돌리지 않았다. 실제 메뉴 화면은 [배포본](#run-2530)에서 확인했다.

<a id="regression"></a>
## 전체 회귀(2.529)

| 묶음 | 통과 | 실패 | 건너뜀 |
| --- | ---: | ---: | ---: |
| Assets | 418 | 0 | 0 |
| Core | 4,981 | 0 | 0 |
| Client | 6,455 | 0 | 2 |
| Upscale | 15 | 0 | 0 |
| 합계 | 11,869 | 0 | 2 |

- **DLSS 시험 6건이 모두 실행돼 통과했다.** 건너뛴 2건은 실제 음향 장치 시험이다.
- 일곱 묶음을 동시에 돌려 316초가 걸렸다. Client의 합은 `--list-tests`의 6,457건과 같다.
- 사용자 `Saved Games\Netstorm`의 파일 538개는 회귀 전후의 SHA-256이 같다.

## 배포본

이 문서의 배포본은 [2.531](dotnet-dpi-2531-20270103.md)로 대체됐다. 2.530을 기준으로 적는다. 2.529와 항목 이름이 같고, 게임 DLL과 README·빌드 정보만 다르다.

| `dist/`의 파일 | 크기 | 항목 | 커밋 | SHA-256 |
| --- | ---: | ---: | --- | --- |
| `netstorm-dotnetpj-2.530-win-x64.zip` | 298,762,130 | 2,274 | `f1c915e8f` | `b84518760f7a8bdec29b25c3ee908cf880e41eb6a1a7f3ddbdb35bed2760f639` |
| `netstorm-dotnetpj-2.529-win-x64.zip` | 298,762,137 | 2,274 | `565fee1c6` | `58f4d492ded5c6d4c30478036410af96349dc639022430e66dd57d5b2d61de3d` |

- `nvngx_dlss.dll`은 310.9.16의 배포용 파일과 해시가 같고 NVIDIA 서명이 유효하다. `NetstormDlss.dll`, 라이선스, 제3자 고지도 들어 있다.
- `R.exe`는 cpppj 1615 소스로 다시 빌드했다.
- 압축 검사에서 손상된 항목이 없고, 디버그 기호·`.lib`·`MyOnlineGame.fort`가 들어 있지 않다.

<a id="run-2530"></a>
## 2.530 배포본 실행 확인

ZIP을 임시 폴더에 풀어 HJOW-X3D(3840×2160 화면, Windows 배율 125%)에서 사용자 허락을 받고 실행했다. 자동 입력으로 옵션에서 `DLSS 4.5`를 고르고 스커미시를 시작했다.

| 그래픽 모드 | 설정 | DLSS의 실제 출력 | 스커미시·종료 |
| --- | --- | --- | --- |
| Vulkan | 1920×1080 창 | 1920×1080 | 정상, 종료 코드 0 |
| DirectX 12 | 1920×1080 창 | 1920×1080 | 정상, 종료 코드 0 |
| Vulkan | 3840×2160 전체 화면 | **3072×1728** | 정상, 종료 코드 0 |
| DirectX 12 | 3840×2160 전체 화면 | **3072×1728** | 정상, 종료 코드 0 |

- 목록에 `FSR 3.1`, `DLSS 4.5`, `FSR 1.0`이 나오고, 고른 뒤 `options.cfg`에 `dlss`가 저장된다.
- 인자 없이 켜서 창 닫기로 끝내는 것도 정상이다.
- 사용자 저장 폴더의 파일 538개는 그대로다.

**찾은 결함([DN-DPI-1](../LEFT_JOBS.dotnetpj.md#dn-dpi-1), [2.531](dotnet-dpi-2531-20270103.md)에서 고침).** Windows 배율이 100%가 아니면 게임이 실제 화소보다 작은 크기로 그리고 Windows가 나머지를 늘린다. 배율 125%의 4K 전체 화면은 3072×1728까지만 그려진다. 1920×1080 창도 화면에서는 2400×1350으로 늘어난다.

- 원인: `Netstorm.Game.csproj`의 `ApplicationHighDpiMode`는 WinForms 전용 속성이라 이 프로젝트에서 효과가 없고, 실행 파일에 DPI 선언이 없다. cpppj는 `ClientMain.cpp`에서 직접 선언한다.
- 근거: 이 실행에만 `__COMPAT_LAYER=HIGHDPIAWARE`를 주면 두 그래픽 모드 모두 DLSS가 3840×2160으로 출력하고 나머지도 정상이었다.
- DLSS만의 문제가 아니다. FSR 3.1도 같은 크기로 출력했다.

## 확인하지 않은 것

- 1920×1080과 3840×2160 밖의 해상도(사용자 지시로 두 개만 봤다), 배포본의 LAN 전투, 사람이 직접 한 플레이.
- Linux 배포본은 만들지 않았다. 이 PC의 WSL에 .NET SDK와 CMake가 없다. Linux판에는 DLSS가 없다.
