# Electron 신규 Fort 자료·실제 Session 연결 — WB04-E1555

`createSessionNewFortData`는 이미 이식한 신규자료 부모(E1531)를 현재 실제 Client/Session에 연결한다. CPP 기준은 `RawCampaignNewFort.inc`의 `a6a0657add0f4d33979812867d53a9e0124a2b3b`이며 EL-8b2d5c의 선행 자료 단계다. 신규 manager 생성·State bit0·alternate·Subscriber 재읽기와 전체 checkpoint/GUI는 외곽의 후속 작업이다.

현재 Subscriber/handle·editor/known/두 owner·Core active·Client fortCoreSeed를 매 소비 위치에서 읽고 쓴다. 기존 등록 helper와 같은 Client CRT를 사용하고, 현재 분산 SP/보상 AddSp·CoreData 실제 writer의 편집 자연 반환·시각 reseed/같은 게임 난수·Subscriber writer·Territory writer·Money writer·State/Notify를 연결했다. 설정 장치에는 같은 이름 포인터의 NUL까지 전달한다. 임의 ID/난수나 별도 Core 사본으로 대체하지 않는다.

## 검증

같은 Client Subscriber/난수/Player1 Core와 새 실제 Template를 사용했다. 한글 ‘이름없음’의 UTF-8/NUL·handle 꼬리 보존, 등록ID12345·실제 Subscriber 파일, Core10BYTE0/active1, seed 상위WORD 보존·0이 아닌 하위WORD, reseed 뒤 mode7 복원, Territory120BYTE0·Money float333~1342·State kind2와 이웃 바이트 보존을 확인했다. 파일 저장은 실제 header의 preventSave 관문으로 억제했으며 파일 저장 자체는 E1535/후속 checkpoint 범위다.

CoreWrite 바로 뒤 실패하면 앞선 이름/ID/Core/active는 남고 seed와 Subscriber/Territory/Money/State kind는 앞당기지 않았다. 실제 Client 난수 소유자가 없으면 최초 Subscriber 대입 전 실패했다. loaded/Runtime은 변경하지 않았다.

- Node26 집중2/2(8.817초, `elecpj/out/e1555-focused.log`).
- Node22 집중2/2(14.492초, `e1555-node22-focused.log`).
- Electron 전체165/165(66.385초, 실패/취소/미실행0, `e1555-electron-tests.log`)·lint 통과(`e1555-lint.log`).

공유 웹 제품 소스·기존 fixture·보호 원본/CD를 변경하지 않았고 게임/GUI를 실행하지 않았다. 다음은 같은 실제 EditorPlayers/WorldFinish 연결과 전체 checkpoint/snapshot scope다.
