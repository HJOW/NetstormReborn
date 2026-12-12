# Electron 전용 FSR 헤더 생성 (E2117)

`node elecpj/tools/generate-fsr-sources.mjs`는 `cpppj/third_party/fsr1/ffx_a.h`와 `ffx_fsr1.h`를 읽고 Electron 렌더러가 Node API 없이 읽을 수 있는 `elecpj/src/platform/fsr-headers.generated.js`를 생성한다. 각 헤더 전체와 AMD·Michal Drobot 등의 원본 저작권 및 라이선스 고지를 문자열 안에 보존한다. Git 줄바꿈 설정의 영향을 없애기 위해 LF로 정규화한다.

WebGL2에 없는 정수 함수 두 곳과 정수 리터럴 세 곳만 변경하며, 각 대상이 정확히 한 번 발견되지 않으면 중단한다. `--check`는 재생성하지 않고 결과 전체를 비교한다. Node 26·22의 집중 검사는 원본과 생성 결과 및 고지를 확인했다. Electron lint도 통과했다.

E2115의 픽셀 비교 도구를 생성 모듈을 사용하도록 바꾸어 Chromium과 실제 Electron 창에서 다시 실행했다. 네 입력의 평균·최대 오차는 이전과 같았고 페이지 오류와 외부 요청은 없었다(`extracted/e2117-generated-chromium`, `extracted/e2117-generated-electron`). 기준에 대한 자세한 수치는 [E2115](elecpj-fsr-webgl-pixels-2115-20261212.md)에 있다.

생성 헤더는 아직 제품에 연결하지 않았다. 제품 연결 시 배포물에 사용된 라이선스 고지를 확인하고, 실제 장면·해상도별 품질과 성능 및 실패 복구를 검사해야 한다.
