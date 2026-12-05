# E1760 — 일반 Fort의 LAN 선택·서버 주소 복귀

EL-9c4b1을 구현했다. 같은 실제 앱/Client의 일반 Fort에서 Multiplayer Options의 Connect 버튼이 원래 입력 큐에 예약한 Connect1을 소비해 LAN 선택을 연다. Host/Join/Server Address/Cancel은 각각 Connect2/3/4/6을 같은 parser·80문자열 고리·40입력 큐로 보낸다. Host/Join/Start의 실제 TCP 대기실 부모는 다음 E1761(EL-9c4b2)에서 연결한다. 연결되지 않은 부모를 성공으로 처리하지 않는다.

## 근거와 표시

`cpppj/src/client/UberLan.inc`의 `OpenLanChoice`·`ResumeLanChoiceAfterInput`·자기 창 정리(마지막 변경 `7d38e666fdb7e571bab8a2f881bf8739d7cd6c90`)와 `UberEditor.inc`의 `MultiplayerOptionsEvent`·`OpenMultiplayerInput`(`452b8a9d4122f8104060daeb6d202a639041b463`)을 대조했다. 실제 설치 완료된 비편집 Fort만 받으며 새로운 Player/World/State/소켓을 만들지 않는다.

기존 앱의 HtmlWindow/TellWindow 준비·배치·돌 버튼·명령 callback을 사용한다. 폭440·원문 제목/서버와 네 버튼을 보존하며 빈 주소는 `127.0.0.1`로 표시한다. 주소의 `&<>"`는 CPP `LanHtmlText`처럼 보호한다. 주소 변경은 기존 41BYTE TextEntry와 실제 Config에만 적용한다. 같은 Client·World·입력 큐·Player를 유지한다.

## 입력과 정리

LAN 선택에서 열린 주소 모달만 원래 선택으로 돌아간다. 입력 확정 후 Config/옵션 라벨을 갱신하며, 실제 모달이 닫히고 문자 분배가 원래 값으로 돌아온 다음 선택을 다시 만든다. 옵션에서 독립적으로 연 주소 입력은 LAN 선택을 만들지 않는다. 설정 실패 시 모달과 기존 설정을 보존해 Enter로 다시 확정할 수 있다.

집중 검사에서 취소 버튼은 공통 `CancelSaveFortName`/`cancelFortName`의 비영 복귀만 수행하고 `Tell(BLANK)`를 보내지 않음을 확인했다. CPP UberEditor의 BLANK 복귀 callback만 옮기면 이 경로가 누락된다. Electron에서는 주소 입력을 열 때 실제 복귀 대상을 기록하고 공통 모달의 종료를 감지해 취소에도 복귀시킨다. CPP 제품은 수정하지 않았다.

State가 새 Fort를 설치하거나 Client가 종료되면 모달·자기 LAN 창을 World보다 먼저 정리한다. 다른 Tell/옵션 창을 자기 창으로 닫지 않으며 반납/교체한 Client·World의 복귀를 거부한다. 기존 Connect0과 World 없는 큐의 FIFO·release 관문은 유지한다. 메인 Multiplayer 버튼 노출은 c3c4b, 실제 대기실은 c4b2, 개발/배포 두 앱과 State7은 c4b3/e1에 남는다.

## 검증

실제 자산·보호 파일 IPC·Netstorm 앱/장기 Client·일반 State6·Gump 옵션/입력과 같은 큐를 사용하는 Node 집중 검사6/6(10.769683초), 관련21/21(16.6993849초)을 통과했다. 첫 초안의 취소 복귀 실패는 위 종료 감지로 고쳤다. 검사 준비도 실제 Connect 버튼 serial을 사용하며 기존 옵션을 수동으로 무시하지 않는다. 새 Fort의 자동 이름 입력도 실제로 확정한 뒤 LAN을 연다.

집중 검사는 주소 확정/취소·독립 옵션 입력·쓰기 실패/재시도·새 Fort/최종 Client 종료·host/join/Start 인자·다른 창 보존·반납/교체 거부·본문 보호를 포함한다. 관련 검사는 기존 일반 Fort/이름/선택/Connect0·옵션·대응표·공유 경계/웹 분리를 포함한다.

lint·제품 빌드(렌더러72.582초/호스트15.870초), 대응표211행/원천 일치·경계57파일/직접 throw29곳·15파일, 인계 로컬 링크202개/UTF-8 점검을 통과했다. Electron 번들은6,401,533BYTE이며 Git 제외다. 정기 웹 Node26 전체7,171/7,171(579.4253572초)와 Node22 전체7,171/7,171(888.2256014초)을 순차로 통과했다. 두 전체 모두 실패·취소·미실행·todo0이며 다음 웹 정기는 Node26 E1764·Node22 E1768이다. 실제 GUI 실행·공격/사제 포획/희생/승리는 이 단위에서 수행하지 않았다. Electron 전체 정기 차수는 E1762다. 기존 원본/CD·fixture·공통/다른 프로젝트 파일은 변경하지 않았다.

Git 제외 로그: `elecpj/out/e1760-{focused,related,lint,build,web26,web22}.log`.

## E1761 준비 조사

`NetstormNetworkClient`는 현재 `ensureMeta()`에서만 보호 MessagePort의 `#channel`을 생성하고 최종 Client 종료에서 반납한다. 대기실을 같은 Client에 붙일 때 이 생성/반납 부모를 먼저 대조한다. 현재 MOD 관리자는 `store.list()`·`getPackage()`·`loaded`·`whenIdle()`을 제공하지만 LAN 고정 API는 없다. `freezeModLanSnapshot()`은 검증된 정규화 패키지와 실제 신뢰 API/수학 원문을 요구하므로 제품의 구성 고정 경로가 필요하다. 관련 코드는 이번 단위에서 변경하지 않았다.

CPP `PollLanLobby()`는 실제 `Poll()`·`TakeBattle()` 뒤 `RequestLanBattle()`을 통해 소유 Zone token·주소/포트·next7을 예약한다. b2의 한 번 인계와 b3/e1의 실제 State7 소비를 구분하고, Host/Join 버튼 분배를 전투 인계 완료로 세지 않는다.

2026-12-05 사용자의 중지 지시에 따라 이 단위의 검증·문서·로컬 커밋을 마친 뒤 목표를 일시 중지한다. E1761은 준비 조사만 했으며 코드 변경은 없다. 재개 지점은 실제 TCP 대기실 화면/owner 연결(EL-9c4b2)이다. 다른 채팅의 dotnetpj 변경은 이번 커밋에 넣지 않는다.
