# Electron 편집 Session의 실제 Client 이름 — WB04-E1564

`SessionEditorFortNames`는 실제 `ClientFortGlobals`의 현재/예약 이름과 dirty, 같은 Config·Session Template/State·보호 작업 파일을 공유 `setCurrentFortName` 부모에 연결한다. CPP 근거는 `FortCurrentNameDevices.cpp`(`a328ac1f977f47e9e983c34813466755a0491f04`)와 `UberEditor.inc`(`452b8a9d4122f8104060daeb6d202a639041b463`)다. 공유 부모는 앞서 원본876관측으로 이식한 구현을 그대로 쓴다.

checkpoint의 이름 선택·기본 이름 Config.PathSpec·같은 이름의 CRT 비교·실제 catalog kind·Guide.close를 조립했다. 현재 슬롯은 각 요청 시 읽으며 manager가 없는 초기 이름 변경은 World snapshot을 요구하지 않는다. manager가 생긴 뒤에는 같은 checkpoint 정상 완료와 World 증빙 또는 공개 loaded 부모가 필요하다. 이미 반납한 Session이나 다음 세대에 이름을 쓸 수 없다. 준비된 World의 이전 manager 대여는 별도 후속이다.

기존 전체 World의 이름 변경은 옛 경로 보관 → 옛 snapshot → 실제 이름/manager 갱신 → Notify의 새 파일 저장 → 후속 snapshot → 옛 작업 파일 삭제 → 제목/dirty/설정 순서다. 읽기 전용 표시인 이전 manager는 옛 snapshot/삭제를 건너뛰되 새 manager 이름과 저장은 수행한다. Notify 실패 시 이미 바뀐 current/manager를 되돌리지 않고 옛 파일을 남긴다. 절대 source FileSpec도 명시 resolver를 통해 같은 보호 작업 namespace로 옮길 수 있다. 경로는 UTF-8이며 UI 이름의 좁은 부호화와 구분한다.

## 검증과 범위

6건의 실제 Session 검사는 새 current/pending 이름 선택, 전체 TEST01 World의 공개 State 확정 뒤 rename/같은 manager·State 보존, 새 Notify 저장 실패, 활성 Tutorial1 Guide의 실제 kind0 대상 전환/해제, readonly 옛 파일 보존, Config 기본 이름 선택을 확인한다. 표시/프레임을 만들지 않고 Native State Run과 E1561 공개 장치를 사용했다. 실제 Guide.close는 같은 World 미션 전역과 Config를 정리하며 미션 요청 분기를 가짜 성공으로 채우지 않았다.

첫 시험에서 manager 이름의 원문 UTF-8 BYTE 문자열을 Unicode 경로와 직접 비교한 기대를 올바른 해독 경계로 고쳤다. 영어 Tutorial은 개별 공개 파일이 아닌 실제 GameData VFS/아카이브에서 읽도록 고쳤고, 실제 catalog에서 부재 맵의 State 진단이 나오는 것은 CPP와 같음을 확인했다. Guide 해제 장면은 임의 kind0 반환 대신 State+17=0인 별도 TEST01 작업본을 읽는다. Native State 장면에서 빠진 로그 장치도 실제 관측으로 연결했다.

검사한 맵 이름은 CPP 비교 부모가 지원하는 ASCII이고 사용자 작업 폴더는 한글이다. Unicode Save as 대화창/sidecar·준비 대여·Guide의 kind1/2 미션 요청과 실제 Edit UI/제품 명령은 후속이다. 보호 원본/CD·공유 웹 소스는 바꾸지 않았으며 실제 게임 창/프레임은 실행하지 않았다.

Node26 집중6/6(51.835초, `elecpj/out/e1564-focused-final2.log`), Node22 집중6/6(156.328초, `e1564-node22-focused.log`), Electron 전체196/196(109.635초, 실패/취소/미실행0, `e1564-electron-tests.log`)·lint 통과(`e1564-lint.log`)다. 대응표210행/공유 경계58파일·직접throw29곳도 원천과 일치한다. 공유 웹 소스/번들은 변경하지 않았다.

E1560 웹 정기 회귀 Node26→Node22는 각각7,098/7,098(688.679초·1,068.281초)을 순차 통과했다. 그 뒤 E1564 Node26 정기를 순차 실행 중이다(`extracted/webpj-e1564-node26-tests.log`). 다음 정기는E1568 Node26/22다.
