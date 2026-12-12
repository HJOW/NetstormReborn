# Electron MCP 실제 녹화와 수명 검증 (E2028, 2026-12-12)

고정 MCP 서버의 `evaluate_script`에서 E2027의 게임 도구를 호출해 실제 Windows x64 Electron 개발 창을 조작했다. 마우스 이동·메뉴 클릭과 Escape 입력, 게임 Canvas PNG 캡처, 녹화 시작·중지, 사용자 `Captures` 파일 저장을 확인했다. 녹화 재생은 게임 자체 오디오 출력 분기를 사용하며 마이크나 화면 공유를 요청하지 않는다.

녹화는 `evaluate_script`의 `function`에 `(input) => window.netstormAgent.netstorm_recording_start(input)`, `args`에 `[{"framesPerSecond":10,"maximumSeconds":15}]`를 넘겨 시작한다. 중지는 `(input) => window.netstormAgent.netstorm_recording_stop(input)`과 `[{"download":true}]`를 사용한다. 결과의 `url`은 현재 게임 수명에서만 유효하다. 도구 사용 전에는 [실행 방법](elecpj-mcp-local-2025-20261212.md)의 로컬 포트와 `--netstorm-mcp`를 명시한다. 범용 `evaluate_script`의 JSON 텍스트에 각 게임 도구의 결과가 담긴다.

최종 시험 `extracted/e2028-mcp-recording-keyboard/report.json`에서 저장된 파일은 46,566바이트다. ffprobe로 VP8 1024×768 영상과 Opus 48kHz 스테레오 소리를 확인했고, 실제 오디오 디코딩 결과 86,400표본·RMS 0.019336·최대 진폭 0.452013이었다. 게임 재초기화 시 이전 호스트 호출이 거부되고 기존 녹화 Blob 주소가 반납됐으며, 새 수명에서 도구가 다시 동작했다. 페이지 오류와 외부 HTTP 요청은 0, 서버·게임 종료 코드는 0이었다. 실제 게임의 특정 적 공격이나 승리는 시험하지 않았다. 결과 파일은 Git 제외 산출물이다.

첫 시도는 영상과 소리는 정상으로 만들었으나 Playwright CDP 접속이 Electron의 저장 경로를 임시 다운로드 경로로 덮어써 `Captures` 검사가 실패했다. 시험 도구에 `noDefaults: true`를 적용해 실제 Electron 다운로드 정책을 보존한 뒤 저장과 파일 크기를 확인했다. 이는 시험 설정 수정이며 제품 저장 정책을 바꾼 것은 아니다. 재실행: `NETSTORM_MCP_TEST_RECORD=1` 환경에서 `node elecpj/tools/smoke-mcp-local.mjs 새결과폴더`.

이 결과는 Windows 개발 창과 위 실제 조작 범위의 확인이다. Linux/macOS 물리 환경이나 독립 배포판 MCP 동봉을 검증한 것은 아니다. 외부 서버의 범용 도구 API는 웹 Document API와 다르며 클라이언트가 위 호출과 JSON 결과를 사용한다.
