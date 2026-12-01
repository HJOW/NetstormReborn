# Electron 실제 EditorPlayers·WorldFinish 연결 — WB04-E1556

`session-editor-players.js`는 E1538의 `initializeEditorPlayers`와 E1539의 `finishEditorWorld`를 같은 실제 Session에 연결한다. CPP 대조 기준은 `RawCampaignSession.cpp`의 `InstallExistingEditorPlayers`·`FinishEditorMap`(`c7cc50ab025acaf574988e8ebceebfaff79435ed`)이다. EL-8b2d5b의 Player/월드 정리 단계이며 전체 checkpoint·화면 설치는 후속이다.

현재 Client Player1620BYTE/handle, 실제 Player.Create(owner2..8), 현재 TYPE 기록/개수와 같은 ContainedCreate를 빌린다. 번역/서식은 값형 UI 장치를 복사하며 선택된 위치에서만 요구한다. 마지막 finish는 외부 빈 callback으로 대신하지 않고 같은 Pool/Finder·표면 WORD·spot·World.Unpop/Pool.Release·Graph를 사용한다.

Pool 전체의 `bytes()`와 `slot()`은 독립 진단 사본이다. 최초 연결에서 `slot(0)`을 실제 할당으로 잘못 가정해 전체 뷰 생성이 실패했다. 실제 수정 대여인 `physical(0)`에서 연속50BYTE 슬롯 뷰를 만들고 captured form이 현재 실제 할당과 같은지 검사하도록 고쳤다. hash도 `entries()` 사본이 아닌 `view(0)`를 사용한다.

## 검증

E1554와 같은 실제 일반 편집 월드를 먼저 읽었다. 실제 Player2~8의 기술 그릇과 각 TYPE75 기술 Form, 번호/이름/flags, Human Player 이름과 현재 handle, 서식 예약30/번호1~7을 확인했다. 실제 noIsland를 Pop한 뒤 finish가 같은 Pool에서 해제하고 surface/spot을0으로 썼다. 서식 장치 누락은 이미 만든 Player2/필드를 남겼고 World 준비 전 호출은 거부했다. loaded는 false를 유지했다.

- Node26 집중2/2(6.507초, `elecpj/out/e1556-focused.log`).
- Node22 집중2/2(26.340초, `e1556-node22-focused.log`).
- Electron 전체167/167(82.390초, 실패/취소/미실행0, `e1556-electron-tests.log`)·lint 통과(`e1556-lint.log`).

같은 시기 E1552 정기 Node26은7,096건 중7,095통과/번들 비교1실패로 끝났다(1,277.887초). 최종 재빌드 뒤 번들 포함 관련14건은 통과했다. E1552 Node22와 E1556 Node26 정기는 E1557 최종 공유 소스 빌드 뒤 순차 실행한다. 전체 통과로 앞당겨 기록하지 않는다.

이 단위는 게임/GUI·AI 프레임을 실행하지 않았고 공유 웹 제품 소스·기존 fixture·보호 원본/CD를 변경하지 않았다. 이후 E1557은 설치 중 snapshot 범위, 그 뒤 전체 checkpoint/신규 외곽·준비 대여다.
