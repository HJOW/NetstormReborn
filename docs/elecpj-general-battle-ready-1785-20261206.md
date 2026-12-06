# E1785 일반 Login Ready 공개와 Native 정상 종료

2026-12-06, `EL-9e1c2d2b2b2b1` 완료. 상위 일반 전투 시작/메뉴 공개는 완료하지 않는다. E1784의 실제 대기 창에 이어 실제 TCP 로그인 완료, 같은 World의 HUD/입력 공개와 Native 전투 저장/정상 종료를 연결했다. 대기 중 입력/화면 합성과 메뉴 Start 자동 소비는 b2b2b2에 남는다.

## 기준과 연결

CPP `UberLan.inc::FinishLanBattleWorld`(마지막 변경 `7d38e666fdb7e571bab8a2f881bf8739d7cd6c90`), `RawCampaignSessionLogin.inc`(`84182644ad4805ae95e95e9a2b97df73f8decf81`), `ClientMain.cpp`(`329d2ac691f8ca4665cc219163bc4aa4fed74cf9`)의 현재 제품 흐름을 읽었다. 기존 원문 Login/Player/타이머·State 정리·Native snapshot·보호 파일 writer를 사용하며 CPP/frozen fixture는 수정하지 않았다.

- 실제 Session Ready 뒤 World.completeLocalConnection→일반 입력/커서 효과→Resize/현재 팔레트→같은 새 HUD의 실제 Session/Form/미니맵 도킹을 수행한다. Editor에서도 쓰던 실제 입력·생산 결선 함수를 명시 공개했다. Guide/Ready/known 성공을 합성하지 않는다.
- 공유 프레임에 `battle.finishConnection` 선택점을 추가했다. 같은 일반 owner가 맡지 않으면 기존 웹 미션 완료 경로를 그대로 실행한다. 완료 때문에 Native owner를 새로 만들지 않는다.
- State7 준비에서 이미 빌린 실제 Gump Form 호스트는 새 읽기 API로 같은 Session인지 확인하며 다시 Set하지 않는다. 다른 호스트이면 거부한다.
- 일반2bh Player 수신도 같은 reconnect writer를 선택하게 했다. 생성한 실제 Session의 Template Notify에는 기존 보호 Fort 파일 writer를 연결했다. 파일 정책은 현재 Native Client의 readOnlyForts와 현재 Player/숨김 상태를 읽는다.
- 앱 전체 정리에 선택 saveBattle을 전달한다. 일반 전투 phase14에서는 같은 Native Client의 전체 Battle snapshot/파일 저장을 사용한다. Source/Node/listener 최종 종료는 한 번만 선행하고, 실제 World/메뉴 반납이 끝날 때까지 Client/파일 장부를 유지한 뒤 Network Client와 OS를 최종 반납한다. 기존 callback 예비 검사와 첫 동기 실패를 보존한다.

## 실제 제품 검사

별도 창/Run 루프 없이 실제 App/Client·보호 IPC·임시 사용자 파일·MessagePort/main OS TCP·Root/game coordinator·Fort/World·Login/타이머를 사용했다. 단일 호스트의 실제 대기실 ACK/소유 Zone/next7에서 준비한 뒤 실제 poll/pump/timer로9→10→13→14를 진행했다. minBattlePlayers=1은 실제 설정이며 phase/known/Ready를 직접 쓰지 않았다. 검사 장면의 MAIN_MENU 장면과 rAF 재예약만 Node 구동기에서 정했다. 모드 관리자는 실제 빈 Store/ModGameHost/ModTimeSource를 사용한다. LAN 모드 실행은 별도9d/f 범위다.

- 기존 준비3에 실제 Ready 완료 API·정상 Native 저장/종료1, 공유 프레임의 일반 Ready/Kernel 진입1을 추가해 집중5/5(11.5442834초), 관련 Electron91/91(35.7190435초), Node22 v22.23.5 집중5/5(39.2818202초) 통과.
- 실제 phase14/known1 뒤 같은 World·Form 호스트·입력·HUD/유지·표시 활성,976BYTE !state.dat magic0xa004e와 사용자 GeneralStart.fort를 확인했다. 종료 뒤 World/HTML 인스턴스0·전체 물리 대여 반납·Native Client 재사용 거부도 확인했다.
- 웹 관련32/32(4.0624612초), 공유 비동기 프레임/정리·대응표27/27(3.2445658초)와 양쪽 lint 통과. State 정리의 기존 CPP294행·평탄16행 관측도 일치한다. 웹 대응표 추가9/9(15.8706627초)도 통과했다.
- 실제 입력/포트·Native 저장 중 드러난 실패를 아래와 같이 교정했고 성공 비트로 우회하지 않았다. 실행기를 성공 대체로 바꾸지 않았다.

- 양쪽 운영/호스트 빌드 통과. 웹 번들은5,928,516BYTE(Git 추적), Electron은6,842,624BYTE(Git 제외)다. Electron 대응표212행의 수를 유지하고 공유 경계57파일·직접 throw29곳/15파일을 재검사했다. Netstorm.js 경계 정규화 해시만 갱신했으며 실제 미연결 오류는 제거하지 않았다.
- 공유 프레임 변경 뒤 Chromium 고정 시각4/4(1.8분)도 통과했다. 실제 웹 게임을 headless에서 실행해4:3·16:9·16:10의 화면0픽셀,90/130프레임 덤프 허용 밖 차이0과 시작 그림360프레임/9초·두 실행 동일성을 확인했다. 실제 AudioContext의 표준 none sink만 선택했고 소리/난수/시계 계산을 교체하지 않았다. 실제 청취 확인으로 합산하지 않는다.
- 정기 Electron 전체는 E1783을 유지하며 다음 차수는 E1786이다. 웹 전체는 E1784 Node26/22 각7,177개를 유지하며 다음은 E1788/1792다. 웹 번들 신선도1/1(67.4518875초)도 통과했다.

## 실패와 교정

첫 실제2bh 수신은 saveReconnect 소비자 미연결로, 이후 State13은 Template 파일 저장 미연결로 실패했다. CPP와 같은 실제 writer를 각각 연결했다. 완료 커서는 State7의 같은 Form 호스트를 중복 Set하여 실패했으므로 같은 owner 조회/검증으로 교정했다. 시험 장면이 IDLE이었던 표시 판정과 빈 모드 관리자에 snapshot을 제공하지 않은 문제는 실제 MAIN_MENU/ModGameHost 장면으로 교정했다. 마지막 정상 종료는 일반 Battle snapshot이 빠져 실패했고, Native Source 종료/Client 수명/World 저장 순서를 함께 복원했다.

## 남은 범위

b2b2b2에서 실제 대기 중 Gump 입력의 Cancel/Start와 Native 중단 상태/저장 삭제, 대기 화면 합성, 실제 메뉴 Start 요청의 Poll 자동 소비를 연결한다. 완료 API와 공유 프레임 검사는 메뉴 Start/개발·배포 두 앱 왕복의 완료 기준을 대체하지 않는다. 다음 상태7 인계의 Promise를 Boolean으로 삼키지 않도록 플랫폼 destination7 분기도 함께 확인한다. 두 앱 Start/왕복은 c3/e, 실제 LAN 모드/메타 전송·저장 관찰/복구는 각 후속 범위다. 공격/포획·희생·승리는 사용자 제한을 유지한다.
