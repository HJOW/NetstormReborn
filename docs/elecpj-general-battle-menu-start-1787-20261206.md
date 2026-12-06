# E1787 일반 대기 명령과 메뉴 Start 자동 소비

2026-12-06, `EL-9e1c2d2b2b2b2b` 완료. E1777~E1786의 일반 완료·제품 World/State7·HUD 조립과 함께 상위 `EL-9e1c2d`를 닫는다. 최종 두 앱의 전투 왕복·실제 창/배포 Start는 c3/e에서 확인한다.

## 연결

CPP `UberLan.inc`·`UberGump.cpp`·`RawBattleLeave`·`RawMissionLoginTimer`와 기존 공유 원문 부모를 사용한다. 원본 게임·CD·frozen fixture는 수정하지 않았다.

- 대기 표시기가 같은 큐의 raw 사건을 Gump에 전달한 뒤, 명시 선택한 일반 명령만 같은 상태 부모에서 소비한다. `ServerForceBattleStart` 누름은 Begin=1만 기록하고 뗌은 무효과다. 실제 6eh와 초기화/저장·완료는 다음 원래 타이머/패킷에 남긴다.
- Cancel의 `LeaveBattle,3`은 원문 선행 삭제→sourceType=0→공통 중단의 두 번째 삭제를 실제 사용자 `!state.dat` 장치에 실행한다. abortPending·결과3·next6과 세 +84 기록은 원래 공유 부모가 처리한다. 타이머 Abort도 같은 실제 중단/삭제 부모에 연결했다.
- 실제 다음 State6은 같은 Native Fort/전투 snapshot·World 반납과 Fort 재설치를 수행한다. 전투 전송은 최종 Client Source의 수명은 유지하면서 자기 방·listener를 닫는다. 앱 최종 Shutdown에서 이미 닫은 장치는 다시 닫지 않는다. OS listener 완료 뒤 같은 게임 포트를 재사용한다.
- 메뉴 Host/Start의 실제 ACK가 예약한 요청만 Editor Poll이 자동 선택한다. 조회 때문에 LAN UI를 생성하지 않으며 비편집 일반 Fort·Guide 부재·callback 관문을 유지한다. 공통 비동기 State7/8 부모와 성공/실패 접두를 그대로 사용한다. 플랫폼 destination7도 Promise를 반환한다.
- 소비가 끝난 요청은 다음 예약을 막지 않는다. 취소할 때는 완료 기록만 놓으며 이미 인계/반납한 Zone이나 다른 next7을 변경하지 않는다. 미소비 요청의 기존 소유권 검사는 유지한다.

## 검증

Node 장면은 실제 App/World/보호 파일·MessagePort/main TCP·Native HTML/Gump와 메뉴 입력을 사용한다. World·Player/Ready·성공 상태를 직접 만들지 않는다.

- 제품 집중10/10,21.8080357초. 실제 Cancel 좌표→raw/Gump→두 삭제·파일 부재·next6, 원래 Idle의 HTML 반납, State6 Fort 복귀·포트 재사용을 확인했다.
- 실제 메뉴 Connect1→Host→Start→비동기 Poll→Cancel→BattleOver3 확인→같은 포트에서 두 번째 Host/Start→Login9/10/13/14·Ready/HUD·정상 종료가 통과했다.
- 강제 시작 뗌/누름의 Begin과 phase 불변·Ready 지연을 검사했다. 실제 두 Client가 대기실에서 합의한 뒤 한쪽이 종료하고 전투에 들어오지 않는 사례는 원래 로그인 타이머의 실제 만료/중단과 State6 복귀를 확인했다.
- 관련 Electron76/76,34.1035319초. 창/Native 일반 Fort·LAN 대기실·State8·앞단 저장·자연 Client·플랫폼과 메타 인계 회귀를 포함한다. 웹 이탈/복귀/로그인 타이머20/20,0.9360924초와 양쪽 lint가 통과했다.
- 첫 release 시험은 `pushCommand`의 원래 마스킹을 무시한 검사 입력이었다. raw `push`와 DWORD 변환으로 교정했다. 첫 만료 사례의 1인 전투는 전원이 Ready여서 정상 시작했다. 실제 두 참가자 합의 후 미접속 사례로 교정했으며 제품 타이머/Player 값을 시험 편의로 바꾸지 않았다.

Node22 v22.23.5 제품/창15/15,44.3172766초와 최종 Electron lint가 통과했다. 대응표212행 원천 일치·공유 경계57파일/직접 throw29곳·15파일을 유지한다. Electron 렌더러 빌드72.415초, 번들6,850,491BYTE다. 호스트 빌드도23.268초에 성공했다. 이번 단위는 웹 공유 소스를 바꾸지 않아 웹 번들/화면 기준은 E1786을 유지한다. 정기 전체는 Electron E1789·웹 Node26 E1788/Node22 E1792다.

## 남은 범위

양수 이유1/9의 원격 패널티/재접속 부모는 실제 Session에 아직 없으므로 선택되면 명시 오류를 유지한다. 이번 Cancel3·타이머 중단을 그 기능의 완료로 합산하지 않는다. JoinTestBattle/ViewMeta 제품 입력과 Native Source/메타 인계, 실제 LAN 상대 전송·MOD·두 앱 Start/복구/저장 관찰은 후속 범위다. GUI 실행·CPP 직접 픽셀 대조·공격/포획·희생·승리는 이번 시험에 포함하지 않았다.
