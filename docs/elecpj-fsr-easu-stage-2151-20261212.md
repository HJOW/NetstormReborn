# FSR 확대 단계의 픽셀 비교 (E2151)

E2148의 같은 1280×720 메뉴 입력을 3840×2160으로 확대하면서 EASU와 RCAS 사이를 비교했다. 제품은 변경하지 않았다. CMake `FSR_EASU_ONLY=ON`은 현재 cpppj `GpuPresenter.cpp`의 사본을 빌드 폴더에 만들고 RCAS 호출을 출력 크기가 같은 쌍선형 복사로 바꾼다. Electron 시험 서버 역시 RCAS 셰이더를 해당 좌표의 texelFetch 복사로 바꾼 모듈만 제공한다. 둘 다 EASU 결과를 직접 관측하기 위한 검사 전용 변경이며, C++ 복사 경로에 쌍선형 표본 연산이 한 번 들어간다는 한계가 있다.

| 비교 | RGB 평균 절대 오차 | 최대 | 차이 7 초과 | 차이 16 초과 |
| --- | --- | --- | --- | --- |
| EASU 뒤 복사 | 0.04383 | 90 | 14,886 | 1,319 |
| EASU·RCAS 전체(E2148) | 0.15239 | 104 | 61,960 | 12,196 |

큰 차이가 EASU 뒤 이미 존재하고 이 장면의 전체 통계는 RCAS 뒤 더 크다. 같은 픽셀의 차이가 모두 RCAS 때문에 커졌다는 뜻은 아니다. 실제 Electron에서 gather에 0.55픽셀을 더한 대조군은 EASU 비교 평균 4.7052·최대 255로 달라져 검사 모드의 민감도를 확인했다. 두 프로세스 모두 오류 없이 끝났으며 Electron lint가 통과했다. 어댑터는 AMD Radeon(TM) Graphics, C++ EASU 복사 RGBA SHA-256은 `232728963916c11a7d02facee618a9e24a45be857d34010f8c1d6cf007450f23`다.

재현은 `cmake -S elecpj/tools/fsr-image-oracle -B extracted/e2151-fsr-easu-build -DFSR_EASU_ONLY=ON`과 Release 빌드 뒤 E2148 입력을 검사기에 넣는다. 생성 RGBA와 E2122 메뉴 PNG를 `node elecpj/tools/probe-fsr-gather.mjs <PNG> <RGBA> <새 결과 폴더> --easu`로 비교한다. 결과는 `extracted/e2151-easu-compare/report.json`에 있다. 차이의 원인, 다른 입력·해상도·GPU 영향은 계속 조사해야 한다.
