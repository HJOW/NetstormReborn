# 실제 메뉴 입력의 C++·Electron FSR 픽셀 대조 (E2148)

E2122에서 저장한 실제 게임의 1280×720 메뉴 입력과 독립 Electron FSR 장치의 3840×2160 PNG를 사용했다. 이 Electron 장치는 E2123에서 제품 표시기에 연결한 `createFsrUpscaler`와 같다. 별도 C++ 검사기 `elecpj/tools/fsr-image-oracle.cpp`는 입력 RGBA를 cpppj `GpuPresenter::PresentBgra`의 FSR 1.0 EASU/RCAS(선명도 0.2)에 전달하고 실제 Direct3D 출력을 RGBA로 읽는다. 같은 PC의 어댑터는 AMD Radeon(TM) Graphics다. 두 경로의 화면 입력은 같은 E2122 PNG이고 입력 알파는 전부 255다.

| 관측 항목 | 결과 |
| --- | --- |
| 출력 크기·RGB 값 수 | 3840×2160·24,883,200 |
| RGB 평균 절대 오차 | 0.1524 / 255 |
| RGB 최대 절대 오차 | 104 / 255 |
| 차이 7 초과 RGB 값 | 61,960 (약 0.249%) |
| 차이 16 초과 RGB 값 | 12,196 (약 0.049%) |
| 하나 이상 RGB 값이 다른 픽셀 | 1,054,597 / 8,294,400 |
| 알파 차이 | 0 픽셀 |

최대 차이는 `(1393, 2125)` 빨강으로 Electron 204, C++ 100이다. 16을 넘는 픽셀은 화면 가장자리 100픽셀 안에 725개, 나머지 내부에 6,078개다. 두 번째 C++ 실행은 첫 출력과 SHA-256이 완전히 같았다. E2115의 작은 합성 자료에서 관측한 최대 7을 실제 화면에 일반화할 수 없으며, 큰 차이의 원인과 다른 화면·장치에서의 영향은 아직 확인되지 않았다. 따라서 이 관측을 픽셀 동등성 또는 품질 합격으로 판정하지 않는다.

재현에는 Pillow·NumPy와 cpppj Release 빌드가 필요하다. CMake 구성은 `cmake -S elecpj/tools/fsr-image-oracle -B extracted/e2148-fsr-image-build`, 빌드는 `cmake --build extracted/e2148-fsr-image-build --config Release`다. `python elecpj/tools/compare-fsr-image.py decode extracted/e2122-fsr-menu-sizes/menu-source.png extracted/e2148-menu-source.rgba`로 원본을 읽고, 검사기에 입력 경로·1280·720·3840·2160·새 RGBA 경로를 넘긴 뒤 `compare <C++ RGBA> <Electron PNG>`로 통계를 구한다. 새 출력 파일만 허용하며 원본 이미지는 수정하지 않는다.

입력 PNG SHA-256은 `68624f2fac97f962570b99ac2fcd39ebf5e24c873b54f92bd93a02e9c99f4a3a`, Electron 출력 PNG는 `a4179dd61e80850130ae519457de26d2259b9cfdb53f6e649cc00177d68219a5`, 반복한 C++ RGBA는 `030abda3831a6164055001200d2196ce10d6e8e816bb8440269ef3096fd4f93d`다. 이 PC의 생성 이미지·전체 분포는 `extracted/e2122-fsr-menu-sizes`와 `extracted/e2148-menu-diff.json`에 있다. 게임 장면 전체와 제품 창의 물리 디스플레이는 이 픽셀 비교의 대상이 아니다.
