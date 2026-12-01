# 준비된 Client 월드의 실제 Session 대여 — WB04-E1576

CPP `RawCampaignSession.cpp`의 준비 대여·Player/Core 분기(c7cc50ab025acaf574988e8ebceebfaff79435ed)와 `UberEditor.inc`의 준비/설치 경계(452b8a9d4122f8104060daeb6d202a639041b463)를 대조했다. 공유 코어는 `adoptPreparedWorld`와 명시 `worldInstall`을 함께 받을 때 같은 실제 Gameplay/Surface/State/Player/Core/난수/SP/Kernel을 요구한다. 기본 캠페인은 기존 초기화를 유지한다. Editor 전용 코드와 모드는 Electron 확장에서만 결정한다.

준비 경로는 기존 `acquirePrepared`로 같은 전역과 표면을 빌리며 Player를 재할당하지 않는다. 현재 known·커서·Graph·모드·SP와 난수는 일반 초기화로 덮지 않는다. 공통 Player 테이블은 기존 Core1 재선택 대신 같은 실제 Player1+6ch의10BYTE 선택과 전체1620BYTE를 검증한다. 다른 Kernel/누락 owner는 첫 대여 전에 거부한다. World 생성 뒤 늦게 실패한 경우에는 이미 수행한 효과와 실제 부분 실패 위치를 유지하고 자기 대여만 반납한다.

Electron의 `makeExistingEditorWorldInstall({ adoptPrepared: true })`는 실제 Fort/비전투/비메타·Editor1·missionPost·known1·owner1 prefix를 검사한다. 독립 편집 시험의 기존 모드 구성은 유지한다. 준비 경로에서는 fullDeck을 강제로1로 쓰거나 Core를 재선택하지 않으며, 파일 이름 비교 뒤 Guide를 닫을 때까지 남은 mission 표식도 보존한다.

추가6건은 공유 기반3건과 Electron 실제 외곽3건이다. 전체 TEST01/신규 checkpoint에서 먼저 열린 같은 EditorLocalTransport·Player base/Core/장기 물리·미리 보낸 실제 큐를 보존한다. 틀린 known/모드/Core 주소/폭은 외곽 생성에서 실패하며 잘못된 값을 자동 교정하지 않는다. Guide 미션 요청의 조기 반환은 World/loaded 완료로 세지 않는다. 최초 새 시험에서 노드의 초기 flags24h를 프레임24h로 혼동한 기대값을 바로잡고, 준비 시 실제 프레임을 직접 보내 큐 보존을 검사하도록 수정했다.

Node26 관련64/64(22.912초, `extracted/webpj-e1576-focused.log`)·Node22 같은64/64(64.774초, `webpj-e1576-node22-focused.log`), Electron 전체254/254(136.887초, `elecpj/out/e1576-electron-tests.log`)와 양쪽 lint/빌드를 통과했다. 웹 번들5,907,579BYTE·Electron5,927,755BYTE다. 실패/취소/미실행0이다. 정기 웹 전체 Node26→Node22를 순차 실행해 각각7,118/7,118(832.848초·1,016.832초, `extracted/webpj-e1576-node26-tests.log`·`webpj-e1576-node22-tests.log`)을 완료했다. 실패/취소/미실행0이다. E1577~1579는 Electron 전용 소스/시험만 바꾸었으며 이 공유 소스/번들은 E1580 변경 전까지 유지했다.

실제 Native cleanup/prefix의 제품 호출과 DOM/입력/State 프레임 연결은 후속이다. 이 시험은 준비 자료를 같은 실제 자식으로 구성한 뒤 Session에 대여한 증거이며 전체 Native 부모 실행을 대신하지 않는다. 실제 게임 창은 실행하지 않았다. 원본/CD와 고정 오라클은 변경하지 않았다.
