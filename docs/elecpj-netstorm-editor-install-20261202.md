# 실제 앱·보호 workspace의 전체 편집 checkpoint — WB04-E1582

`makeNetstormEditorServices`가 실제 앱의 공통/게임 계산/설정 서비스에 Editor Player UI·같은 Client 변환표·등록 부모·Chat 랭크 갱신·즉시 카메라 적용을 연결한다. 기술 UI와 카메라는 CPP `CampaignClientServices.cpp`(452b8a9d4122f8104060daeb6d202a639041b463)의 실제 위치에 대응하는 기존 공통 본문을 호출한다. 캠페인 요청 이미지는 편집 서비스에 전달하지 않는다.

`makeNetstormEditorCheckpoint`는 앱에 게시된 같은 GameWorld/Client만 허용한다. 실제 Client 이름/Guide, 현재 FileSpec/Config, `SessionEditorFortNames`, 원문 종류 조회용 `SoloMapCatalog`, 보호 파일 IPC의 경로/이관 장부/reader/writer를 전체 checkpoint에 묶는다. 지운 작업 파일은 원본에서 부활시키지 않는다. `readOnlyForts`는 저장할 때 현재 설정을 읽는다. 고정 사용자 저장 reader도 같은 State/Player/Core/이름·Client FileName 고리를 사용한다.

재사용하는 실제 앱 시험 장면을 별도 support로 옮겼다. 추가6건은 실제 앱과 실제 main→preload→renderer workspace를 함께 사용해 기존 전체 TEST01·신규 자료/파일·등록·비영 startup의 실제 파일 부재·손상 파일 거부/기본 신규 전환·늦은 고정 사용자 경로 실패를 검사한다. World/Player/이름/파일을 실제 부모로 설치하고 loaded/State 확정은 여전히 후속 UI 부모에 남긴다. 원본 사본의 바이트는 모든 경로에서 보존한다.

첫 기존 맵 통합에서 기술/랭크 UI 장치 누락을 발견하고 실제 Chat 랭크 본문과 카메라 장치를 연결했다. 등록 시험에서 설정값0을 미등록으로 잘못 기대한 부분은 원문 sentinel인-1로 수정했다. 생성 뒤 Config 쓰기의 원문 키 `registerdSubId`와 읽기 키 `registeredSubId`가 다른 것도 기존 검증 본문대로 보존했다. 코드 이식과 별개로 이 철자를 임의 수정하지 않았다. support 분리 뒤 미사용 import도 제거했다.

Node26 관련10/10(16.702초, `elecpj/out/e1582-focused-final.log`)을 통과했다. Node22 같은10/10(38.805초, `elecpj/out/e1582-node22-focused.log`)·Electron 전체282/282(128.140초, `e1582-electron-tests.log`)·최종 lint/빌드·대응표210행/경계57파일도 통과했다. 실패/취소/미실행0이며 Electron 번들은5,928,671BYTE로 유지된다. 공유 WWW 소스/번들은E1580으로 유지한다.

제품 목록 명령/최종 UI/프레임·입력 연결과 유효한 저장 파일의 질문 UI/재접속·Guide 종류1/2의 실제 미션 요청은 후속이다. 해당 선택 경계가 없으면 명시적으로 실패하며 임시 성공으로 처리하지 않는다. 실제 창/DOM/플레이를 실행하지 않았다.
