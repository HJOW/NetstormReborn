# 편집 객체 취득 부모와 같은 Session(E1608)

원문 기준은 `CursorObjectPickup.cpp/.h`의 447340과 `RawCampaignCursor::TakeObject`다. 대표 커밋은 `100d8808bf5910eb8793b7d5c0a6fa5f31aa5187`이다.

## 구현

공유 `webpj/www/core/client-input-commands.js`의 기존 E23 `pickupObjectForCursor`를 재사용한다. 이 부모는 물리 SID 범위/10.78 판본을 확인한 뒤 `Unpop(source,0)`을 먼저 실행한다. 이어 현재 슬롯의 WORD(+12)와 TYPE BYTE(+10)를 읽고 `Contained.Create(source,type,word,0x80,0x10,0)`의 반환을 `Take(form,flags|0x100)`에 전달한다. Form0도 그대로 전달하며 선택된 하위가 없으면 그 위치에서 실패한다. 앞선 Unpop/생성 효과를 되돌리지 않는다.

`session-cursor-object-pickup.js`는 설치 완료 전 취득을 거부하고, 완료 후에는 같은 설치 owner의 World·Contained·커서를 사용한다. 실제 UI/State 공통 ret 뒤 공개한 기존 TEST01 Session에서 취득을 실행했다. 같은 커서의 preview·TYPE·잠금0·비용 플래그100을 확인했고 사용자 fort 파일과 Native State 블록은 보존했다. 별도 Pool/World/난수/게임 프레임과 중복 취득 알고리즘을 만들지 않았다.

F8 뒤 좌클릭의 제품 입력 접합과 실제 창의 이동/배치/저장 왕복은 EL-8b3b1b에 남아 있다. 이 단위의 부모 모듈만으로 제품 F8 취득이 완료됐다고 판단하지 않는다.

## 다음 입력 접합 지점

F8은 기존 `_viewKeyHooks`와 `dispatchViewKeyInput`이 Editor에서 `Highlight(1)`을 실행한다. 남은 진입점은 `campaign-user-input.js`의 모드1/6 좌클릭 미연결 분기다. 모드1만 명시 호스트 콜백으로 넘기고, 모드6·웹 기본 오류·뗌/정지/활성 커서의 기존 우선순위를 보존한다.

호스트 콜백은 같은 실제 World 수명을 확인한 뒤 `Pick(x,y,0)`을 사용한다. 대상이 있으면 같은 Session의 취득과 실제 `selectTab.wav` 호출을 순서대로 실행하고, 대상 유무와 무관하게 마지막 `Highlight(0)`을 실행한다. 취득 도중 실패한 경우 원문 앞선 효과를 복구하거나 뒤의 강조0을 강제로 실행하지 않는다.

## 검사 기록

- 원본 `cursor-object-pickup-x86.tsv`의 전체96입력, LF SHA-256 `629909a2ea028ab370db21e24d7f20ac5aac47bff222994d4fe9d75e240b806f` 고정.
- 기존 공유 부모 집중2/2: 원본96관측의 늦은 TYPE/WORD·Form0·상위 flags·호출 trace·최종 TYPE/WORD와 늦은 실패 접두/범위 관문.
- 실제 기존/신규 앱 UI 집중1/1: 기존 Native checkpoint/State ret와 동일 Session의 실제 커서 취득.
- 정기 웹 전체를 순차 완료했다: Node26.13.0 7,132/7,132(1,549.426초) → 실제 설치 Node22.23.3 7,132/7,132(1,304.942초). 실패/취소/미실행0.
- Electron 전체352/352(403.314초), build/lint·대응표210행·공유 경계57파일/직접 throw29곳 통과. E1608은 WWW 소스/번들을 변경하지 않았다.

근거 로그는 `webpj/extracted/e1608-shared-pickup.log`·`elecpj/out/e1608-session-shared.log`, 정기는 `webpj/extracted/e1608-node26-full.log`·`e1608-node22-full.log`에 둔다. 실제 게임 창·전투·사제 포획/희생/승리 재현은 이 단위에서 실행하지 않았다.
