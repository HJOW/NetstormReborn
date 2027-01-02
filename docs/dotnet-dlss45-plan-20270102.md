# dotnetpj DLSS 4.5 작업 계획 (2027-01-02, 16차)

2027-01-02 사용자 지시로 DLSS 4.5가 보류에서 dotnetpj 작업 대상으로 바뀌었다. 이 문서는 착수 전의 계획과 자료 조사 기록이다. **Windows x64는 [2.527](dotnet-dlss-2527-20270102.md)에서 구현했고 확인한 사실과 결정은 그 문서가 기준이다.** Linux는 사용자 지시로 미뤘다. 진행 체크는 [인계 문서 3.5절](../LEFT_JOBS.dotnetpj.md#dotnet-dlss)만 갱신한다.

## 범위

- 기준은 AGENTS.md 16차다. 옵션 「업스케일링 방법」에서 FSR 1.0, FSR 3.1, DLSS 중에 고른다. 기본값은 지금처럼 FSR 3.1이고, 쓸 수 없으면 FSR 1.0이다.
- 넣는 것은 DLSS의 **화면 확대(Super Resolution)** 뿐이다. 프레임 보간(Frame Generation)과 Ray Reconstruction은 넣지 않는다.
- 첫 대상은 Windows x64의 Vulkan과 DirectX 12다. SDK에는 Linux x86-64와 Windows ARM64 폴더도 있으므로 지원할지는 DN-DLSS-1에서 정한다.
- cpppj·webpj·elecpj는 이번 지시의 대상이 아니다. threepj의 DLSS 4는 [TP-4](../LEFT_JOBS.threepj.md)에서 따로 다룬다.

## 확인한 사실

NVIDIA의 공개 페이지를 2027-01-02에 읽은 결과다. SDK를 실행해 본 것은 아니다.

| 항목 | 내용 |
| --- | --- |
| 지원 GPU | DLSS 4.5의 화면 확대는 모든 GeForce RTX가 대상이다. RTX 20·30은 새 모델(M·L)의 부담이 더 크다([NVIDIA 안내](https://www.nvidia.com/ko-kr/geforce/news/dlss-4-5-super-resolution-available-now/)) |
| SDK 판 | 모델 M·L은 310.5.0에서 들어왔다. 배포 목록의 최신은 310.9.16이다([배포 목록](https://github.com/NVIDIA/DLSS/releases)) |
| 권장 모델 | Performance(2배)는 M, Ultra Performance(3배)는 L, 나머지는 K다([Streamline 안내서](https://github.com/NVIDIA-RTX/Streamline/blob/main/docs/ProgrammingGuideDLSS.md)) |
| 입력 | 색, 깊이, 움직임, 결과 텍스처가 필요하다. 노출은 선택이다(같은 안내서) |
| 실행 파일 | `nvngx_dlss.dll`. 호출 함수는 C/C++용 정적 라이브러리 `nvsdk_ngx_*.lib`에 있고, Vulkan용 헤더 `nvsdk_ngx_vk.h`도 있다([폴더](https://github.com/NVIDIA/DLSS/tree/main/lib)) |
| 앱 번호 | Streamline 안내서는 NVIDIA가 주는 `applicationId`가 필요하다고 적었다. Streamline 없이 쓸 때도 필요한지는 확인하지 못했다 |

라이선스([원문](https://raw.githubusercontent.com/NVIDIA/DLSS/main/LICENSE.txt), 2024-03-14판)에서 작업에 영향을 주는 조건은 다음과 같다. 법률 검토가 아니라 읽은 내용의 요약이다.

- 게임에 포함한 실행 파일의 재배포는 허용하지만 SDK만 따로 배포할 수는 없다(1(c), 4(b)).
- SDK가 오픈소스 라이선스의 적용을 받게 만드는 사용을 금지한다(4(e)). 이 저장소는 MIT다.
- NVIDIA GPU가 있는 시스템에서 쓰는 용도로만 허락한다(부속 1). 다른 GPU에서 쓰지 않는 DLL이 배포본에 함께 들어 있는 경우는 적혀 있지 않다.
- 시작 화면, 정보 창, 크레딧에 NVIDIA 표기를 요구한다(부속 7.1(b)). 상표 사용에는 사전 승인을 요구한다(부속 7.2(c)).
- 상업 출시 전에는 NVIDIA에 알려야 한다(부속 4).

## 지금 코드에서 이어 쓸 것

- `TemporalUpscaleInputs`가 만드는 움직임·깊이·반응 마스크와 지터를 쓴다. DLSS에 반응 마스크에 해당하는 입력이 있는지, 움직임의 부호와 단위가 같은지는 확인해야 한다.
- 두 출력 장치의 `*.Temporal.cs`가 FSR 3.1을 부르는 자리에서 DLSS도 부른다. 확대 배율은 1280에서 1920·2560·3840으로 가는 1.5·2·3배다.
- FSR 3.1처럼 「프레임 출력」이 향상이면 DLSS도 쓰지 않는다. 중간 그림은 두 화면을 섞은 것이라 이전 화면과 맞지 않는다.

FSR 3.1과 다른 점은 다음과 같다.

- C#에서 정적 라이브러리를 바로 부를 수 없다. 작은 C++ 연결 DLL을 만드는 방법을 기본안으로 하고, `nvsdk_ngx_loader.h`로 DLL을 직접 부를 수 있는지도 본다.
- Vulkan은 장치를 만들 때 DLSS가 요구하는 확장을 켜야 한다. FSR 3.1용 장치 생성과 함께 동작해야 한다.
- 지금은 `upscaler` 값 `dlss`를 모르는 값으로 보고 FSR 3.1로 읽는다. 단위 시험도 이 동작을 고정하므로 함께 바꾼다.
- 메뉴 항목은 지금 FSR 3.1을 쓸 수 없으면 숨는다. 앞으로는 쓸 수 있는 방법만 보이고, 고를 것이 둘 이상일 때 항목을 보인다.
- 저장된 `dlss`를 쓸 수 없게 되면 AGENTS.md 문구대로 `fsr1`로 바꿔 저장한다.
- Windows에서는 cpppj와 `options.cfg`를 함께 쓴다. cpppj는 `dlss`를 FSR 3.1로 읽고, FSR 3.1을 쓸 수 없을 때만 `fsr1`로 바꿔 저장한다. 따라서 보통은 dotnetpj에서 고른 값이 유지되며 cpppj는 고치지 않아도 된다.

## 작업 순서와 완료 기준

| ID | 할 일 | 완료 기준 | 이 PC에서 |
| --- | --- | --- | --- |
| DN-DLSS-1 | 도입 조건 확정과 설계. 공식 프로그래밍 안내서(PDF)에서 8비트 색 입력, 반응 마스크, 지터, 필요한 드라이버와 Vulkan 확장, 앱 번호, `rel`과 `dev` DLL의 차이를 확인한다 | API별 도입 가능 여부와 근거, SDK 판, 연결 방식, 라이선스 처리 방법을 적는다. 불가능하면 이유를 보고하고 멈춘다 | 가능. SDK를 받으려면 사용자 허락이 필요하다 |
| DN-DLSS-2-01 | 연결 DLL과 Vulkan 적용 | RTX에서 세 출력 크기, 미션 중 크기 변경, 장치 재생성 뒤에도 이어진다. DLL이 없거나 지원하지 않는 GPU에서는 기존 FSR로 그린다 | 코드와 지원하지 않는 경우만 |
| DN-DLSS-2-02 | DirectX 12 적용 | 2-01과 같은 항목 | 코드와 지원하지 않는 경우만 |
| DN-DLSS-2-03 | 옵션·저장 | 쓸 수 있는 방법만 보이고, 선택·재실행·저장값 변경이 위 내용대로 동작한다 | 단위 시험과 지원하지 않는 경우만 |
| DN-DLSS-3 | 검증과 배포 | RTX에서 FSR 1.0·FSR 3.1·DLSS의 화질과 프레임당 시간을 비교한다. 잔상과 번짐도 본다. 배포 ZIP에 DLL·라이선스·정해진 표기를 넣고, DLL이 없는 소스 배포판도 빌드된다 | 불가. RTX GPU가 필요하다 |

## 사용자에게 필요한 것

2027-01-02에 모두 정해졌다. RTX 5080이 있는 HJOW-X3D에서 작업했고, SDK는 받되 커밋하지 않으며, NVIDIA 표기는 글자로만 한다. 아래는 물을 때의 내용이다.

1. **NVIDIA RTX GPU가 있는 PC.** 작업 PC HJOW-Athlon에는 AMD 내장 GPU만 있다. 이 PC에서 만든 코드는 RTX에서 확인하기 전까지 완료로 적지 않는다.
2. **SDK 내려받기 허락.** DN-DLSS-1에서 필요한 파일과 크기를 정한 뒤 묻는다.
3. **NVIDIA 표기 결정.** 크레딧과 시작 화면에 표기를 넣을지, 상표 승인을 받을지 정해야 한다. 정하기 전에는 DLSS를 넣은 배포본을 만들지 않는다.

그때까지 SDK와 DLL은 저장소에 커밋하지 않는다.
