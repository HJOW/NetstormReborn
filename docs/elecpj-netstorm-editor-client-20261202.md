# 실제 Netstorm 앱의 Native Editor Client 어댑터 — WB04-E1581

Electron 전용 `makeNetstormEditorClient(app, editor)`가 실제 앱의 `_campaignSharedServices()`·Chat Client·화면 크기·Client 표면/진단을 Native Fort 준비와 같은 서비스 조립에 연결한다. Player/SP/난수/Template/연결표/미션 옵션/Renderer/Gump를 새로 만들지 않는다. 미설치 앱은 기존 실제 수명을 만들거나 쓰기 전에 거부한다.

Native 준비는 제품 앱에서 `cleanupNetstormStateWorld(app, 0)`를 호출한다. 이 실제 상위 부모가 모드/정지·기존 HUD/Gump·World의 부대 수명까지 원문 순서로 반납하고 새 HUD를 만든다. 독립 준비 경로는 기존 `cleanupClientStateWorld`를 그대로 쓴다. 실제 현재 Chat node의 Bubble과 이전 Battle52h 통지도 같은 앱 장치/공통 본문을 사용한다.

Editor hooks는 CPP `UberEditor.inc`의 실제 `EditorRuntime::Hooks`(452b8a9d4122f8104060daeb6d202a639041b463)와 같이 현재 벽시각·같은 Registry disconnect를 사용한다. 원문에서 선택적 기록과 로컬 OS close/release 관찰기는 빈 본문이다. 게임 수신/양끝의 실제 close·alive 변경을 임시 본문으로 대체하지 않으며 그 처리는 기존 실제 전송이 수행한다.

새4건은 실제 Netstorm 객체/Client/IndexedSurface/Renderer/색표/Gump/HUD에서 미설치 거부, Native 전체 정리와 새 Player/Core/HUD/전송/카메라, State3 재진입의 이전 양끝/listener 반납, 실제 World가 없는 Battle14의 앞단 부분 효과/정리 전 실패를 검사한다. DOM·창·루프·소리는 시작하지 않았다. 기록용 Root 문서의 제목 슬롯과 선택되지 않는 오디오 경계만 시험 장치이며 계산/수명은 실제 앱 모듈을 실행했다.

Node26 집중4/4(3.102초, `elecpj/out/e1581-first.log`)을 통과했다. Node22 집중/기존 Native 준비9/9(33.040초, `elecpj/out/e1581-node22-focused.log`)·Electron 전체276/276(139.022초, `e1581-electron-tests.log`)·lint/빌드·대응표210행/경계57파일도 통과했다. 실패/취소/미실행0이다. 새 어댑터는 제품 bootstrap 밖이며 Electron 번들은5,928,671BYTE로E1580과 같다. 제품 목록 명령/State1·4·표시 프레임·실제 입력 연결은 후속이다. E1580 정기 Node26 전체7,118/7,118(821.390초) 완료까지 공유 WWW 소스/번들을 유지했다.
