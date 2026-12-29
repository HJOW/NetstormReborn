# MCP 추가 요구 — 메시지 창 도구와 AI 플레이용 조회 (네 판본 공통 계약)

2026-12-29 등록. 요구는 AGENTS.md 4차(`a0933d332`, `c3d0ed6a9`)와 같은 날의 사용자 지시다. 도구 이름과 응답 형식은 에이전트가 정했고 **cpppj 구현(CP1591)에서 확정했다.** 나머지 판본은 이 문서에 맞춘다.

## 요구

AGENTS.md에 더해진 것은 세 가지다.

1. AI가 MCP 도구로 게임을 플레이할 수 있어야 한다.
2. 게임 중 메시지 창이 떠 있는지 조회하는 도구가 있어야 한다. 그 창 때문에 게임이 일시정지됐는지와, 누를 수 있는 버튼 목록도 알려 준다.
3. 메시지 창의 특정 버튼을 누르는 도구가 있어야 한다.

먼저 있던 요구(모든 조작, 화면 캡처, 소리를 포함한 녹화, 덱에서 고른 다리·유닛의 배치 가능 좌표 조회)도 그대로 유효하다.

## 지금 상태 (소스 확인, 2026-12-29)

| 판본 | 도구 | 부족한 것 |
| --- | --- | --- |
| cpppj(CP1591 이전) | `netstorm_status`, `report`, `screenshot`, `input`, `wait_frames`, `record_start`, `record_stop`, `quit`, `watch_bridge` | 메시지 창 도구, **배치 가능 좌표 조회**, 읽기 쉬운 게임 상태 |
| dotnetpj | cpppj의 도구 + `netstorm_placement_candidates` | 메시지 창 도구, 읽기 쉬운 게임 상태(보고가 객체의 원시 바이트다) |
| webpj | WebMCP `netstorm_get_state`, `input`, `placement_candidates`, `capture`, `recording_start`, `recording_stop` | 메시지 창 도구, 객체 목록(상태는 요약만 준다) |
| elecpj | webpj와 같은 이름의 메서드 | webpj와 같다 |

메시지 창 도구가 없어서 생긴 실제 문제가 있다. dotnetpj 1-5 시험에서 편지 창이 게임을 멈췄는데 시험 도구가 이를 알지 못해 6만 프레임을 기다렸다.

## 공통 도구

네 판본의 도구 이름과 응답 필드를 같게 한다.

### `netstorm_dialog` — 메시지 창 조회

입력은 없고 게임 상태를 바꾸지 않는다.

| 필드 | 뜻 |
| --- | --- |
| `open` | 메시지 창이 떠 있으면 참 |
| `pausesGame` | **이 창 때문에** 게임이 멈췄으면 참 |
| `gamePaused` | 이유와 관계없이 지금 게임이 멈춰 있으면 참 |
| `dialogs` | 떠 있는 창 목록. 맨 위 창이 첫 번째다 |
| `section` | 맨 위 창이 스크립트로 연 창이면 그 섹션 이름(예: `A.`, `Failed`). 언어와 무관하다. 아니면 빈 값 |
| `dialogs[].id` | 창을 구별하는 값. 창이 바뀌면 달라진다 |
| `dialogs[].kind` | `message`(브리핑·편지·결과·확인), `help`(유닛 설명), `loading`, `saveName`, `knowledge`(지식 화면), `window`(그 밖) |
| `dialogs[].modal` | 다른 입력을 막는 창이면 참 |
| `dialogs[].title`, `text` | 화면에 보이는 본문. 이어지는 빈 줄은 한 줄로 줄이고, `title`은 첫 줄이다. 이름 입력·접속 창의 한 줄 글자도 화면 위에서 아래 순서로 넣는다(cpppj는 1592부터) |
| `dialogs[].buttons` | `index`, `kind`, `label`(화면 글자), `key`(언어와 무관한 이름, 없으면 빈 값), `enabled`, 누를 좌표 `x`·`y` |
| `dialogs[].inputs` | 글자 입력 칸의 좌표 |

- `key`는 명령 번호와 인자다. 예: 「미션 시작」 `0x02000089`, 「지식 확인」 `0x020000a0`, 「계속」 `0x02000095:TryAgain`. 유닛 설명 창은 `ok`, `back`, `cancel`, `sacrifice`, 지식 화면은 `close`다.
- 단추의 `kind`는 `button`, `menuItem`(창 안 목록의 줄), `outside`(창 밖을 눌러 닫음)다.
- 지식 화면은 카드가 모인 화면이라 단추가 없다. 카드 밖을 누르는 `close` 하나만 준다. Esc는 위쪽 메뉴를 함께 열어 정지가 남으므로 쓰지 않는다.
- 메인 메뉴는 메시지 창이 아니다. 그 단추는 `netstorm_view`의 `menus`에 있다.
- 대상은 브리핑, 편지, 안내, 승패 결과, 예/아니요 확인, 오류 창이다. 구현할 때 창 종류를 모두 찾아 판본별 단위 문서에 표로 남긴다.
- 아래에 가려져 누를 수 없는 창의 버튼은 `enabled`가 거짓이다.

### `netstorm_dialog_click` — 버튼 누르기

- 입력은 `id`(선택)와 `index`, `label`, `key` 중 하나다.
- 사람이 누를 때와 같은 입력 경로를 쓴다. 명령을 직접 호출해 효과음이나 닫힘 처리를 건너뛰지 않는다.
- 창이 없거나, `id`가 지금 창과 다르거나, 맞는 버튼이 없거나, 누를 수 없으면 오류를 돌려주고 아무것도 누르지 않는다.
- `wait_frames`(기본 3)만큼 기다린 뒤 `{"clicked":{"dialogId","button"},"dialog":…}`로 답한다. `dialog`는 그때의 `netstorm_dialog` 응답이다.
- 오류 응답은 `{"error","dialog"}`이고 `isError`가 참이다. `index`·`label`·`key`를 둘 이상 주거나, 같은 글자의 단추가 둘이면 오류다.

### `netstorm_view` — 플레이용 상태 조회

화면을 보지 않고도 다음 행동을 정할 수 있게 한다. 게임 상태를 바꾸지 않는다.

| 필드 | 뜻 |
| --- | --- |
| `phase` | `menu`, `dialog`, `loading`, `briefing`, `mission` |
| `frame`, `gameSeconds`, `paused`, `mission`, `dialogOpen`, `screen` | 프레임, 게임 시각, 정지, 미션 이름(없으면 null), 창 여부, 화면 크기 |
| `localOwner`, `stormPower` | 내 소유자 번호와 스톰파워. 상대 것은 넣지 않는다 |
| `camera`, `mapRect`, `pointer`, `selected`, `holding` | 카메라(픽셀), 화면에서 지도가 보이는 영역, 커서와 그 지도 칸, 선택한 객체 번호(없으면 0), 들고 있는 것(`typeId`, `type`, `name`, `legal`, 없으면 null) |
| `objects[]` | `sid`, `typeId`, `type`(언어와 무관), `name`, `owner`, `relation`(`self`·`ally`·`enemy`·`neutral`), `cellX`·`cellY`, `mobile`, `onScreen`, 있으면 `hp`·`maxHp`·`resource`(간헐천에 남은 양)·`carrying`, 누를 수 있으면 `x`·`y` |
| `truncated` | `limit`을 넘어 객체를 줄였으면 참 |
| `deck[]` | 왼쪽 목록. `typeId`, `type`, `name`, `cost`, `enabled`(살 돈이 있는지), `shape`(다리 조각 모양), `x`·`y` |
| `menus[]` | 열린 메뉴. `object`(메뉴를 연 객체, 없으면 0)와 `items[]`(창의 단추와 같은 필드 + 하위 메뉴가 있으면 `submenu`) |

- 입력은 모두 선택이다: `owner`, `relation`, `type`, `area`(`left`·`top`·`right`·`bottom` 칸), `on_screen`, `terrain`(섬 바닥·가장자리·다리 포함, 기본 거짓), `limit`(1~1000, 기본 200). 거르기는 `objects`에만 적용한다.
- 객체의 `x`·`y`는 눌렀을 때 그 객체가 골라지는 점이다. 다른 것에 가려 있으면 넣지 않는다. 점은 그림 영역의 가운데부터 찾는다. 간헐천은 누른 칸이 맞아야 채집 명령이 되므로 판본마다 같은 영역을 쓴다. 게임이 정지한 동안은 아무것도 고를 수 없으므로 가운데 점을 준다.
- 승패는 따로 필드를 두지 않는다. 결과 창의 `section`이 `Succeeded` 또는 `Failed`다.
- **사람 플레이어에게 보이지 않는 정보는 넣지 않는다**(AI 내부 판단, 상대 스톰파워 등).

### `netstorm_placement_candidates` — cpppj에 추가

dotnetpj·webpj에 있는 도구와 이름, 입력, 응답을 맞춘다. 반경은 1~24칸(기본 8), 후보 수는 1~200(기본 40)이다.

## 지킬 것

- 기존 도구의 이름과 응답은 바꾸지 않는다. 이미 쓰는 시험 도구가 많다.
- 조회 도구는 게임 난수와 상태를 바꾸지 않는다. 조회를 반복한 실행과 하지 않은 실행의 결과가 같아야 한다.
- 외부에 접속하지 않는다. 지금의 로컬 연결 방식과 켜는 옵션을 그대로 쓴다.
- LAN 전투에서도 조회할 수 있지만, 상대에게 보이지 않아야 할 정보가 새지 않아야 한다.
- webpj 번들은 9.9MB 이하를 지키고, elecpj 전용 코드는 `webpj/www`에 두지 않는다.

- `key`에는 숫자 인자가 들어가지 않는다. 팁 창의 「확인」과 「다음 팁」처럼 키가 같으면 `index`나 `label`로 고른다.

## 완료 기준

판본마다 다음을 모두 확인한다. 3번과 조회 불변은 `tools/mcp_first_mission_play.py <cp|dn> <새 폴더> [english]`로 본다.

1. 창이 없을 때, 게임을 멈추는 창, 멈추지 않는 창, 버튼이 여럿인 창에서 `netstorm_dialog`의 값이 화면과 같다.
2. 한국어와 영어에서 `label`과 `key`로 버튼을 눌러 창이 닫히고 게임이 이어진다. 잘못된 요청은 아무것도 누르지 않는다.
3. **새 도구와 기존 입력 도구만으로** 1-1에서 창 닫기, 워크샾 건설, 골렘 생산, 채집, 다리 놓기를 마친다. 화면 캡처를 해석하거나 좌표를 미리 적어 두지 않는다.
4. 도구 설명 문서를 고친다.

미션 승리까지 가는 시험은 완료 기준이 아니다.

## 순서

cpppj → dotnetpj → webpj → elecpj. 이름과 응답 형식은 cpppj 구현에서 확정하고 이 문서를 고친 뒤 나머지에 적용한다.
