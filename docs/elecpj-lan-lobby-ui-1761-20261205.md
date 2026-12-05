# E1761 — 실제 Client의 LAN 대기실 화면·소켓 수명·시작 예약

EL-9c4b2를 완료했다. 같은 일반 Fort/Client에서 Connect2/3이 실제 LanBattleLobby Host/Join을 열고, 현재 명단·실패·Start/Cancel을 원래 TellWindow/Connect 입력 큐에 연결한다. GUI 두 실행본과 State7의 실제 World 설치는 EL-9c4b3/EL-9e1에 남는다.

## 근거와 구현

`cpppj/src/client/UberLan.inc`의 StartLanLobby·ShowLanLobby·PollLanLobby·RequestLanBattle·CloseLanLobby(`7d38e666fdb7e571bab8a2f881bf8739d7cd6c90`)와 `ClientModManager::FreezeForLan`(`2c377a546913a907707c7e895a20ec980ddf06b1`)을 대조했다. 기존 E1759의 CPP loopback 대조 백엔드를 그대로 사용한다.

NetstormNetworkClient는 메타와 LAN 대기실이 같은 보호 MessagePort를 한 번만 열도록 채널 준비를 분리했다. 대기실은 현재 Player1620BYTE·장기 Player owner·실제 벽시계·현재 Client 실행 장부를 빌리고 별도 registry/TCP만 소유한다. 메타 Source/World/Player 성공 값을 만들지 않는다. 취소 후에는 채널을 재사용하고 자기 TCP만 실제 OS 반납 완료까지 보유한다.

표시는 원문 폭440과 HTML 보호·이름 부호화 해독·실제 슬롯 순서를 보존한다. 같은 본문/살아 있는 창은 유지하고 명단·상태가 바뀌었을 때만 바꾼다. 실패/개별 거부 경고와 host/참가자/ACK 대기를 구분한다. 실제 bind 실패는 Back, 대기 중 fatal은 Cancel로 표시한다.

MOD 관리 저장소의 대기 작업을 기다리고 재검증된 활성 정규화 사본을 고정한다. 빈 목록도 명시 구성으로 합의한다. 저장소 오류를 빈 성공으로 바꾸지 않는다. 고정 시각 오라클은 CPP처럼 관리 저장소를 읽지 않는다. 활성 구성의 신뢰 API/수학 원문은 CPP 공통 자산을 빌드 시 문자열 자료로 넣으며 렌더러에 파일/Node API를 주거나 guest entry를 실행하지 않는다. 실제 전투의 고정 사본/seed/guest 연결은 EL-9e1/f2c가 맡는다.

## 시작과 종료

실제 Poll·ACK/drain 뒤 TakeBattle 한 번만 받아 같은 next7에 주소·게임 포트·소유 Zone token을 예약한다. host의 가변 Zone은 실제 Client 장부에 adopt하고 ZonePending을 증가시키며 client는 실제 host 주소/광고 포트를 보존한다. 현재 Fort/World/Player는 이 단계에서 변경하지 않는다. 예약된 요청은 후속 State7 부모가 조회한다. 이 예약을 실제 전투 설치 완료로 세지 않는다.

취소·새 Fort·최종 Client 종료는 자기 HTML/입력과 TCP를 정리한다. 준비 중 취소 뒤 즉시 다시 Host를 선택해도 이전 비동기 결과가 새 창/소켓을 덮지 않는다. 최종 반납은 늦은 채널 인계와 준비 중 TCP의 실제 OS 반납까지 기다린다. 다른 Tell은 닫지 않는다. 자기 미소비 요청 취소는 자기 Zone만 반납하고, 수신이 덮어쓴 다른 next7/token이나 실행 중 current7은 보존한다. 동기 앱 destroy가 Root를 반납하기 전에 옵션 Gump도 먼저 닫는다.

## 검증

실제 자산·일반 Fort 설치·이름 입력·HTML callback/원문 큐·main MessagePort/OS TCP를 사용하는 집중10/10과 기존 관련64/64를 통과했다. 최종 변경 후 합친74/74(47.1869184초), 실패·취소·미실행·todo0이다. 집중 범위는 두 Client의 명단·창 유지·Start/ACK/drain·한 번 next7·전체 Zone/현재 Player 불변, 취소/재호스트·채널 재사용·포트 재사용, 실제 bind 실패/Back/재시도, Fort 교체, 준비 중 종료/취소 후 즉시 재시도, 실제 상대 이탈/접속 실패, 다른 next/token 보존, 실제 MOD 저장소/CPP 구성/빌드 원문이다.

초안에서 게임 포트의 참조 접근자를 숫자 필드로 읽은 오류와 취소 직후 이전 준비가 재시도를 삼키는 경계를 고쳤다. 기존 순수 큐 검사에서 플랫폼 없는 비선택 정리도 효과 없이 통과하도록 했다. 최종 검사가 교정을 포함한다.

lint·제품 빌드(렌더러58.398초/호스트10.206초, 렌더러6,769,898BYTE)·대응표/공유 경계 검사를 통과했다. 공유 웹 소스/번들은 바꾸지 않았다. Electron 대응표는211행의 기존 집계(port100/adapt25/partial5/todo68/skip12/-1)를 유지하며 UberLan은 State7 본문/전투가 남아 partial이다. 정기 전체 차수는 Electron E1762, 웹 Node26 E1764/Node22 E1768이다.

Git 제외 로그: `elecpj/out/e1761-{focused,related,final-tests,lint,build}.log`. 실제 GUI·공격·포획/희생·승리는 수행하지 않았다. 원본/CD·fixture·다른 채팅의 dotnetpj 변경은 보존했다.
