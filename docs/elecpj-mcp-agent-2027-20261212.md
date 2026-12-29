# Electron MCP 게임 도구 연결 (E2027, 2026-12-12)

`--netstorm-mcp`를 명시한 Electron 게임에서만 `window.netstormAgent`를 제공한다. 기존 웹 `GameAgentHost`를 재사용하며 다섯 메서드 이름은 `netstorm_get_state`, `netstorm_input`, `netstorm_capture`, `netstorm_recording_start`, `netstorm_recording_stop`이다. 고정 MCP 서버의 `evaluate_script`로 해당 메서드를 호출한다. 메서드는 게임 정보 사본·실제 입력 사건·게임 Canvas와 녹화기만 사용한다. 렌더러에는 Node API를 공개하지 않는다.

예를 들어 MCP `evaluate_script`의 `function`에 `() => window.netstormAgent.netstorm_get_state()`를 전달해 상태를 읽고, `function`에 `(input) => window.netstormAgent.netstorm_input(input)`, `args`에 `[{"type":"pointer","action":"move","x":100,"y":100}]`를 전달해 입력한다. 다른 세 메서드의 인수와 결과는 웹 도구의 같은 호스트 계약을 따른다. 이 서버는 이름이 같은 독립 MCP 도구 다섯 개를 등록하는 대신 범용 `evaluate_script`로 호출하므로 클라이언트는 반환된 JSON 문자열을 해석해야 한다.

현재 앱의 AbortSignal이 취소되면 도구 호스트를 반납하고 새 게임 수명에는 새 호스트를 만든다. 별도 렌더러 코드만 추가했고 웹 배포 소스는 바꾸지 않았다. Node 26/22 집중 각 5/5에서 다섯 연산의 같은 호스트 사용, 취소 후 접근 거부, 새 수명 재생성 및 반납을 검사했다.

Windows x64 실제 개발 창 `extracted/e2027-mcp-agent/report.json`에서 명시 모드의 MCP 상태 조회, 논리 좌표 (100,100) 입력의 실제 포인터 반영, 게임 Canvas PNG 1,407,074바이트를 확인했다. `extracted/e2027-mcp-default/report.json`은 옵션 없는 창에서 `mcpEnabled=false`와 게임 도구 미노출을 확인했다. 두 창 모두 오류·외부 HTTP 0, 렌더러 Node API 없음, 게임·서버 종료 코드 0이다. 산출물은 Git에 넣지 않는다. Electron 운영 번들 빌드와 lint도 통과했다.

실제 소리·영상·파일과 게임 반납/재초기화는 [E2028 검증](elecpj-mcp-recording-2028-20261212.md)에서 확인했다. 외부 범용 서버의 MCP 요청 취소는 게임 도구로 전파되지 않는다. 녹화는 명시적으로 중지하거나 게임 수명을 반납해 종료한다.

**2026-12-23 추가(WB/EL-MCP-1, E2949).** 여섯 번째 메서드 `netstorm_placement_candidates`를 더했다. 덱에서 다리·유닛을 집은 상태에서 `(input) => window.netstormAgent.netstorm_placement_candidates(input)`에 `[{"radius":8,"limit":20}]`을 넘기면 현재 마우스 주변의 배치 가능 칸과 `netstorm_input` 클릭 좌표를 받는다. 형식은 [웹 도구 표](webpj-webmcp-20261126.md)와 같다. [E2949](webpj-elecpj-mcp-placement-2949-20261223.md)

**2026-12-29 추가(EL-MCP-2, E3063).** `netstorm_dialog()`, `netstorm_dialog_click({key|label|index, id, wait_frames})`, `netstorm_view({owner, relation, type, area, on_screen, terrain, limit})` 세 메서드를 더해 아홉 개다. 필드는 [공통 계약](mcp-dialog-play-contract-20261229.md), 확인 결과는 [E3063](webpj-elecpj-mcp-dialog-view-3063-20261229.md)에 있다.
