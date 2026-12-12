# Electron WebGL2 FSR 기준 픽셀 비교 (E2115)

`elecpj/tools/compare-fsr-glsl.mjs <새 결과 폴더> [chromium|electron]`은 AMD FSR 1.0 헤더를 WebGL2용으로 필요한 정수 함수와 상수만 변환한 [생성 모듈](elecpj-fsr-generated-headers-2117-20261212.md)을 이용해 EASU와 RCAS를 실행한다. 헤더 원본은 수정하지 않는다. EASU의 gather는 위쪽 행 기준으로 네 `texelFetch`를 이용하며, 입력·중간 텍스처와 `readPixels`의 상하 방향을 C++ 기준에 맞춘다. RCAS 선명도는 C++과 같은 0.2이며 중간 버퍼는 RGBA8이다.

8×6 합성 입력 네 장을 48×36으로 확대해 [E2111 C++ Direct3D 기준](elecpj-fsr-cpp-oracle-2111-20261212.md)의 각 6,912바이트 RGBA 출력과 비교했다. 알파를 포함해 바이트당 절대 오차를 집계했다.

| 입력 | Electron 평균 / 최대 | Chromium 평균 / 최대 |
| --- | --- | --- |
| 단색 | 0.02373 / 1 | 0.02373 / 1 |
| 네 사분면 | 0.04557 / 7 | 0.05917 / 7 |
| 기울기 | 0.07914 / 4 | 0.21195 / 7 |
| 대각선 | 0.03921 / 3 | 0.05165 / 3 |

Node 26과 Node 22의 헤드리스 Chromium 결과는 같았다. Electron 실제 창도 격리 사용자 데이터로 실행했으며 페이지 오류와 외부 요청은 없었다. 결과와 원시 RGBA는 `extracted/e2115-fsr-node26-final`, `extracted/e2115-fsr-node22-final`, `extracted/e2115-fsr-electron-final`에 있다. Electron lint도 통과했다. 조사 도구는 최대 오차 8 또는 평균 오차 0.5 초과를 실패로 보고하지만, 이는 이 입력에서 방향·채널 등 큰 오류를 찾기 위한 기준일 뿐 모든 GPU에서 바이트 동일성을 보증하는 값은 아니다.

이는 합성 입력에 대한 이식 가능성 검증이다. 제품은 여전히 별도의 Adaptive Upscaling 구현을 사용한다. 실제 FSR 셰이더를 제품에 넣으려면 AMD MIT 라이선스 보존, 배포 포함, 더 다양한 장면과 해상도·GPU·연속 프레임 성능, 오류 시 복구를 검증해야 한다.
