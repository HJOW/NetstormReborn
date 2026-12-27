# DN 2.490 — FSR 3.1 설계와 입력 자료 (2026-12-27)

## 결정

- **SDK는 FidelityFX SDK v1.1.4를 쓴다.** FSR 3.1.4가 들어 있고, 저장소의 `PrebuiltSignedDLL/`에 AMD가 서명한 `amd_fidelityfx_vk.dll`(8.9MB)과 `amd_fidelityfx_dx12.dll`(6.37MB)이 있다. 두 그래픽 모드에 하나씩 맞는다.
- **2.x는 쓰지 않는다.** 최신 v2.4.0도 Vulkan과 FSR 3.1.6을 지원하지만 DLL이 여러 개로 나뉘고 Vulkan 연결 구조체가 바뀌었다. v1.1.4로 충분하다.
- **C#에서 직접 부른다.** DLL의 다섯 함수(`ffxCreateContext`·`ffxDispatch`·`ffxConfigure`·`ffxQuery`·`ffxDestroyContext`)를 실행 중에 적재한다. DLL이 없으면 기능만 꺼진다.
- **FSR 1.0은 남긴다.** FSR 3.1은 Windows x64의 Vulkan·DirectX 12에서만 쓴다. Linux, ARM64, OpenGL 대체 경로와 초기화 실패 때는 FSR 1.0으로 돌아간다. SDK 문서에서 Linux 지원은 찾지 못했다.
- **라이선스는 MIT다.** 저작권과 허가 문구를 배포 ZIP에 넣는다. 라이선스 문서가 서명된 DLL을 따로 언급하지는 않는다.
- **배율은 1.5·2·3배다.** 1280 → 1920·2560·3840이며 3배는 SDK의 최고 배율 단계와 같다.

## 입력 자료

FSR 3.1은 색 말고도 픽셀별 움직임, 깊이, 누적하지 말아야 할 곳(반응 마스크)을 받는다. 이 게임은 완성된 2D 화면만 만들므로 `TemporalUpscaleInputs`가 이전 화면과 맞춰 보며 만든다.

| 경우 | 움직임 | 깊이 | 반응 마스크 |
| --- | --- | --- | --- |
| 카메라만큼 옮기면 색이 같다(지형, 구름, 서 있는 유닛) | 카메라 이동 | 월드 | 누적 |
| 제자리에서 색이 같다(메뉴판, 안내 창, 글자) | 0 | 앞쪽 | 누적 |
| 8×8 칸에서 가까운 이동(4픽셀 이내)으로 절반 이상 맞는다(움직이는 유닛) | 찾은 이동 | 월드 | 누적 |
| 어느 쪽도 아니다(새로 드러난 땅, 애니메이션, 불꽃) | 카메라 이동 | 월드 | 현재 색만 사용 |

첫 화면, 크기 변경, 화면의 60%를 넘게 바뀐 장면 전환에서는 누적을 버린다.

**지터.** 원본 그림은 픽셀 격자에 맞춰 그리므로 화면을 반 픽셀 어긋나게 그려도 새 정보가 없다. 그래서 지터 0으로 시작한다. SDK 문서는 모든 렌더링에 지터를 권하므로, DLL을 붙인 뒤 원본을 다시 표본화해 만든 지터와 화면으로 비교해 정한다.

## 확인

- 단위 시험 4건: 정지, 카메라 이동과 고정 메뉴판, 유닛 이동과 비킨 자리, 장면 전환.
- 1-1 실제 창 1280×720, 아군 AI, 좌우 스크롤: 프레임당 평균 1.1~1.6ms. 설명되지 않은 픽셀은 정지 장면 0~0.3%, 스크롤 중 약 2%(새로 드러난 띠)다. 메뉴판은 모두 고정으로 갈렸다.
- 진단 그림은 환경 변수 `NETSTORM_TEMPORAL_DUMP=폴더`로 켠다. 60프레임마다 BMP 한 장을 남긴다. 켜지 않으면 계산하지 않는다.

## 남은 것

DLL 두 개를 받아야 Vulkan·DirectX 12 연결과 화질 비교를 시작할 수 있다. 파일 내려받기는 사용자 허락이 필요하다.

자료: [SDK v1.1.4](https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK/tree/v1.1.4), [업스케일러 문서](https://raw.githubusercontent.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK/v1.1.4/docs/techniques/super-resolution-upscaler.md)
