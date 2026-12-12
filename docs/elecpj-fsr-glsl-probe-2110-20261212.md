# AMD FSR 1.0 WebGL2 셰이더 컴파일 조사 (E2110)

저장소의 MIT `cpppj/third_party/fsr1/ffx_a.h`·`ffx_fsr1.h`를 수정 없이 읽어 AMD의 32비트 EASU·RCAS 경로를 WebGL2에 넣어 보았다. 원본 그대로는 GLSL ES 3.00의 `bitfieldExtract`·`bitfieldInsert` 부재와 부호 없는 정수 상수 형식 때문에 두 셰이더가 컴파일되지 않았다. 검사에서만 해당 비트 함수 두 곳과 `0u` 상수 세 곳을 호환 표현으로 바꾸고, WebGL2의 네 `texelFetch`로 gather 입력을 구성하자 두 셰이더가 컴파일·링크됐다.

Node26·22의 headless Chromium과 실제 격리 Electron 메인 메뉴의 WebGL2에서 같은 결과를 확인했다. 초기의 동적 채널 색인은 Electron 드라이버의 성능 경고를 냈고 정적 채널 접근으로 바꾼 뒤 경고가 사라졌다(`extracted/e2110-fsr-node26/`, `e2110-fsr-node22/`, `e2110-fsr-electron2/`). Electron 페이지 오류와 외부 요청은 없었고 lint가 통과했다. 이전 실패와 초기 경고는 `extracted/e2110-fsr-glsl1/`, `e2110-fsr-electron/`에 남았다.

이는 **컴파일·링크 조사**이며 gather 순서·좌표·색·경계 및 C++ 출력 동등성이나 실제 성능을 입증하지 않는다. 제품은 아직 자체 대체 확대를 사용한다. 고정 입력의 EASU/RCAS 픽셀 출력과 CPP 대조, 라이선스를 보존한 제품 배선은 EL-6a1b에 남는다. 게임 목표나 편집기 유닛·다리 배치는 시험하지 않았다. [조사 도구](../elecpj/tools/probe-fsr-glsl.mjs)
