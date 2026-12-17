# E2759 안티앨리어싱 옵션과 표시 경로 (EL-6-08·09)

AGENTS 8차의 후순위 항목이다. cpppj는 `RawGameMenus`·메인 Options의 `Anti-Aliasing` 토글(`antiAliasing` 키)과 `GpuPresenter`의 `PSAntiAlias` 패스를 쓴다. elecpj에는 FSR 1.0만 연결돼 있었다.

## 연결

- **저장:** cpppj와 같은 `Saves/options.cfg`의 `antiAliasing` 정수 키다. 값이 없거나 0이면 기본 꺼짐이며, 다른 설정·주석을 보존하는 기존 원자 게시와 초기화 가드를 쓴다(`options-codec.js`·`options-file-store.js`).
- **IPC:** `readAntiAlias`·`writeAntiAlias` 두 연산만 추가했다. 신뢰된 발신자의 불리언만 받으며 큰 해상도와 무관하게 끌 수 있다.
- **메뉴:** 메인 Options와 게임 Options 모두에 여섯 언어 토글을 FSR 행 다음에 둔다. WebGL2 미지원이면 켜기를 잠그고, 저장된 선택은 끌 수 있다. 직접 `Patch1101.ElectronAntiAlias(0|1)` Tell도 같은 저장 경계를 쓴다.
- **표시:** `fsr-upscaler.js`에 `PSAntiAlias`를 논리 해상도 패스로 옮겼다. 순서는 cpppj와 같이 AA → (FSR이면 EASU→RCAS, 아니면 `PSBlit`과 같은 쌍선형 확대)다. AA만 켠 경우에는 원본보다 작은 출력도 그린다. FSR은 종전대로 원본 이상 크기만 쓴다.

## C++ 대조

`elecpj/tools/fsr-image-oracle.cpp`에 `fsr|aa|fsr-aa` 모드 인자를 추가해 cpppj `GpuPresenter`의 실제 Direct3D 출력을 기준으로 저장했다(AMD Radeon Graphics). 합성 입력 4종×3모드 기준은 `elecpj/tests/fixtures/aa-cpp-2759`다.

| 입력 | 결과 |
| --- | --- |
| 합성 12종(Chromium ANGLE D3D11) | 모든 바이트 일치 |
| 실제 1280×720 메뉴(E2122 입력): AA 1280×720·AA 1920×1080·FSR+AA 1920×1080·FSR 1920×1080 | 네 출력 모두 RGB 오차 0 |

SwiftShader에서는 AA 경계 판정의 부동소수 차이로 최대 4(AA), 결합 결과는 EASU가 증폭해 최대 63까지 달랐다. 따라서 `fsr-upscaler.test.mjs`는 Windows에서 D3D11 백엔드로 최대 1 이내를 요구하고, 그 밖의 OS는 AA 단독만 최대 4로 비교한다.

## 검증

- 새 `anti-alias-option.test.mjs` 4/4(cfg·IPC/preload·제어기·메뉴), 확대·옵션·표시 관련 시험 75건, lint, `port-map`·`boundaries`, renderer/host 빌드 통과.
- 실제 Electron 창(`tools/smoke-anti-alias.mjs`, 한국어, 격리 사용자 자료): 메인 Options에서 켜면 메뉴 화면 픽셀이 바뀌고, 재시작 뒤 선택과 같은 화면이 복원됐다. 1-1에서 게임 Options로 끄면 저장값이 꺼졌다. 렌더러·콘솔 오류와 외부 요청은 0이다. 결과는 `extracted/e2759-aa-window`에 있다.
- 대응표 `GpuPresenter.cpp` 행은 partial에서 adapt로 판정했다.
