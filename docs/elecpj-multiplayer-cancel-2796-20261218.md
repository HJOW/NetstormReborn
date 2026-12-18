# E2796 멀티플레이어 선택 화면 취소 복귀 (EL-9-66·67)

2026-12-18, 작업 PC HJOW-Athlon(AGENTS 예외 호스트). 원문 수정·재디컴파일 없음. [공통 요구](../LEFT_JOBS.md#multiplayer-cancel-return)·[cpppj CP1479](exe/cpp-multiplayer-cancel-1479-20261218.md)를 기준으로 Electron에만 반영했다(webpj 제외).

## 재현

수정 전 개발 창(`extracted/e2796/before`)에서 메인 Multiplayer → 이름 입력 → 선택 화면 Cancel 뒤 일반 Fort World(State6, phase6)가 남고 메인 메뉴가 복원되지 않는 제보와 같은 상태를 확인했다. 원인은 선택 창 Cancel이 cpppj의 옛 코드와 같이 `Tell(BLANK)`만 예약한 것이다.

## 수정

- `netstorm-multiplayer-fort-ui.js`: Cancel은 `LeaveBattle(0x020000c5, 2, 2)`를 일반 입력 큐에 예약하고 옵션 토큰을 0으로 만든다(선택 callback 안에서 World를 파괴하지 않는다).
- `netstorm-editor-state.js`: 편집·미션·LAN 전투가 아닌 일반 Fort World는 그 명령을 일반 이탈 부모(`leaveNetstormGeneralBattle` 이유2)로 받아 next3만 예약한다. 이어지는 State Poll이 State3 메인 메뉴 설치(World/HUD/선택 창 정리·메뉴 음악·버튼)를 실행한다. 프로필·설정·마지막 Fort/서버 주소는 초기화하지 않는다.
- 하위 이름/서버 입력창의 개별 Cancel과 LAN 대기실 Cancel(`Connect,6`)은 바꾸지 않았다.

### 함께 고친 결함: LAN 선택·대기실의 한글 `취소` 단추

한국어 반복 검사 중 LAN 선택/대기실의 `취소` 단추가 만들어지지 않고 본문에 `$Button=,Connect,6` 글자가 보였다(수정 전부터). Native HTML 변환의 JS 이식에 cpppj `HtmlTextParser`의 `extendedText` 분기(표시 4BYTE 보존)가 빠져 있어 한글 BYTE(모두 0x1f 이하)를 버린 것이 원인이다. `webpj/www/ui/html-text-parser.js`에 분기를 옮기고(기본 꺼짐, 웹 동작 불변) Electron `ClientLoginWindow`에서 cpppj `ClientMain`처럼 켠다.

## 검증

- 단위: `netstorm-multiplayer-fort.test.mjs`에 Cancel → 다음 입력/Poll → 메뉴 복귀(World 반납·프로필/설정 보존) 추가, `html-text-parser.test.mjs`에 한글 보존/기본 버림 추가.
- 실제 창(새 도구 `elecpj/tools/smoke-multiplayer-cancel.mjs`): 영어·한국어 × 개발 실행(`extracted/e2796/dev-english`·`dev-korean-4`)과 새 Windows x64 ZIP 압축 해제본(`extracted/e2799/cancel-english`·`cancel-korean`). 각각 메인 → Multiplayer → Cancel → 메인 3회, 복귀 뒤 Campaign/Back·Options 열기/닫기, 첫 순환의 이름·서버 입력 개별 Cancel, Connect → Host 대기실 → 대기실 Cancel → 선택 화면 Cancel → 메뉴, 마지막 Fort/서버 주소 보존, 정상 종료 코드0·콘솔 오류0·외부 요청0.
- cpppj 대비 남은 차이: 없음(Cancel 경로). ESC 게임 메뉴의 항목 구성은 바꾸지 않았다. EL-9-54(대기실 취소 뒤 같은 포트 재할당 Winsock 10048)는 별개 항목으로 남는다.
