# 제품 Fort 이어 설치와 Tell 뒤 Player 경계(E1628, EL-8b3a2d2)

## 연결

근거는 cpppj `UberEditor.inc`의 이식 기준 `452b8a9d4122f8104060daeb6d202a639041b463`과 현재 `RawCampaignSession.cpp`의 `c7cc50ab025acaf574988e8ebceebfaff79435ed`다. 원본 재실행/재디컴파일 없이 cpppj 소스와 기존 실제 Client 시험을 사용했다.

cpppj `UberEditor.inc`의 `InstallPreparedFortState(false)`와 `InstallMainMenuNativeState`의 `changedState/editorPlayers`를 같은 실제 앱/Client/보호 workspace에 연결한다. 원문 State3의 prefix와 HUD가 끝난 뒤 current가1/2로 바뀌면 앞단 정리·연결표/Player 준비·파일 전 HUD를 반복하지 않고 준비된 비편집 Fort의 파일/World/UI 꼬리만 설치한다. E1627의 `adoptMainMenuFort`와 State/공통 확정 조건을 사용한다.

State3의 이전 World 반납을 정리하는 finally는 현재 active World를 확인한다. continuation이 새로 설치한 World를 이전 World와 비교해 지워 버리지 않는다. 같은 Poll이 실제 current1/2를 확정한 뒤 새 UI/World의 loaded·수신 대여·HUD 도킹까지 완료한다. 다음4 Poll은 같은 World를 유지한다. Guide가 파일 설치 뒤 미션을 요청하는 조기 반환은 후속 EL-8b3a2e이며 이 단위에서 성공으로 대체하지 않는다.

Tell 뒤 Player 처리는 현재 이름을 `lastEditFort`에 먼저 쓰고 동일 World/owner와 실행 중 checkpoint를 확인한 뒤 기존 `installSessionEditorPlayers`를 실행한다. cpppj `RawCampaignSession::InstallExistingEditorPlayers`의 지연 설치 checkpoint guard를 보존한다. 준비 범위 밖의 호출도 이름 쓰기 접두 뒤 명시 실패하며 임의 성공을 만들지 않는다.

Fort UI가 메뉴 곡을 요청하면서 전투 장면 음악을 시작하던 호출도 같은 `makeNetstormFortMusic` 감독으로 연결한다. 메뉴 표시가 전투용 시작 난수를 소비하지 않으며 결과 곡 잠금은 E1626과 같은 감독이 처리한다. 공유 웹 소스/번들은 변경하지 않는다.

## 집중 검사

실제 앱/보호 IPC/World의 집중2/2(73.221초)가 통과했다. 첫 검사는 실제 Native 부모의 제목 callback에서 원문의 current1/2 분기를 선택한 뒤 prefix1회·기존 World 반납·새 비편집 World/실제 loaded·HUD·next4·다음 Poll의 동일 World를 확인한다. 완료 표식이나 World 복사본을 주입하지 않는다. 메인 전용 Tell/꼬리가 중복 실행되지 않는 것도 확인한다.

둘째 검사는 실제 checkpoint의 startup 조회 범위에서 같은 실제 Player/World 재설치 호출을 수행한다. 잘못된 owner와 실행 범위 밖 호출은 거부하고 올바른 범위에서는 같은 Player 저장소·현재 이름 기록·loaded0을 유지한다. 이 입력에서 사제가 없는 owner의 기존 원문 진단7줄이 나왔으며 예외는 없었다. 자연 플레이나 승패 검증으로 세지 않는다. 원문 경계 선택을 위한 callback과 물리 DOM 부착만 시험에서 제공하며 게임 계산/파일/State 확정은 제품 코드다.

## 재개 검증

사용자가 디스크 정리 뒤 작업 재개를 지시했다. 전투 장면 음악 시작을 금지하는 assertion을 포함해 집중2/2(59.307초)를 다시 통과했다. 중단 직전의 최종 renderer/host 빌드는 각각72.861/9.816초에 성공했고 Electron 번들은6,189,346바이트다. 이번 검증 사이 제품 소스는 변경하지 않았다. lint·대응표210행·공유 경계57파일/직접 throw29곳도 통과했다.

`node elecpj/tools/smoke-editor-menus.mjs elecpj/out/e1628-live-return --test-battle-return`로 실제 Electron 창에서 TEST01 편집→Test Battle 브리핑/시작→자연90프레임→편집 복귀→ReturnedTestCopy 저장→메인 메뉴→저장본 재열기를 확인했다. 전체7,267자산의 TYPE/owner/좌표와 English 원문이 보존됐고 페이지/console 오류0·HTTP(S) 요청0·렌더러 process/require 비노출이었다. 복귀 재열기와 메인 메뉴 PNG도 직접 확인했다. 실제 창 검사는 일반 편집 복귀의 회귀이며 희귀한 State3 current1/2 분기나 자연 승패를 재현한 것으로 세지 않는다.

Electron 전체400/400(391.371초), 실패·취소·미실행0을 확인했다. 같은 제품 소스의 전체 검사를 시작한 뒤 다음 단위 E1629의 독립 작성기/Session Subscriber·검사만 준비했으며 이400건에는 E1629 새 검사4건을 합산하지 않는다. E1629 전체는 별도로 수행한다.

정기 웹 Node26.13.0 전체7,137/7,137(836.447초)도 Electron 전체 종료 뒤 순차 통과했다. 실패·취소·미실행0이며 E1626의 음악 검사2건이 직전 정기 E1624의7,135건에 더해진 현재 집계다. 다음 정기는E1632 Node26→Node22다.

실행 증거는 `elecpj/out/e1628-focused-resume.log`, `e1628-build.log`, `e1628-electron-full.log`, `e1628-web-full-node26.log`, `e1628-live-return/report.json`과 해당 PNG다. 공유 웹 소스/번들5,916,417바이트는 불변이다. 원본/CD·AGENTS.md·README 개요는 수정하지 않으며 다른 세션 변경은 stage하지 않는다. push하지 않는다.
