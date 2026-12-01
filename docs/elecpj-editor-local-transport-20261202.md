# Editor 실제 로컬 양끝 — WB04-E1568

cpppj `client/EditorLocalTransport.cpp/.h`(205fa2c07631f91de8dac8fbc4ec90f3eb74dc25)의 전체 공개 전송 API를 `elecpj/src/editor/editor-local-transport.js`로 옮겼다. 로그인/Player 성공 값 없이 별도 listener와 고정 client9/accepted 끝이 같은 실제 Registry·PacketRegistrationTable을 사용한다. `LocalMissionTransport`는 기존 분배/프레임 처리와 원래0x87 초기 등록에만 사용하고 Open/Login/자체 큐는 사용하지 않는다.

Open은 listener→client9 순서로 각기 두 시각을 읽고 실제 주소/포트와 unbuffered0x24를 쓴다. Poll은 실제 첫 빈 음수 칸에 수락하고 pending별 한 번·정상 ID별 sentinel까지 순회한다. 송신은 observer 뒤 현재 선언 길이만 소유 복제해 반대 큐에 넣는다. 송신 직후 동기 수신하거나 pending을 항상-1로 가정하지 않는다. 기본004e2f00 type1도 E1567의 실제 공유 복제를 보내며 이미 방문한 pending의 바이트는 다음 Poll에 남는다.

close/free는 같은 실제 노드·토큰 세대를 확인한다. 수신 중 close는 기존 분배/Native 부모의 깊이 규칙을 따르고 버전 종료 sentinel은 다음 Poll의 반납과 구별한다. 상대 socket 상실은 현재 type2를 한 번 분배하며 마지막 실제 수신 protocol BYTE를 보존한다. 장치 교체는 현재 큐/노드를 보존하고 다음 효과에서 새 hooks를 읽는다. owner 재배치 뒤 실제 Player active 관문·buffered 누적·type4 flush도 같은 끝을 사용한다. Source 자체 종료는 외부 Source를 보존하고 dispose는 자기 별칭만 반납하며 Native close 성공을 만들지 않는다.

CPP 단위 시험의 명시 입력/고정 trace를 기반으로 초기 시각/주소·Player 무변경, 요청/응답 순서, 재진입/종료/새 세대, client 버전 sentinel, 예외 전 응답 보존, Buffer caller 독립 복제/mutable observer, type2 단발/protocol, 음수 종료 경계·depth 변경, 실제 owner 재배치/집합/현재 서버 값, 외부 Source/첫 빈 pending/직접 수신, dispose/등록 활동 관문, 기본 접속 패킷을14건으로 검사했다. 기존 CPP13개를 기계적으로 동일 건수라 부르지 않는다. 첫 집중 검사는 외부 Source에 미설치한 readiness 장치가 false를 돌려준다고 잘못 기대한1건만 실패했고 실제 계약인 명시 오류 기대값으로 고쳤다. 제품 코드를 우회하지 않았다.

제품의 ReadFort/CreateNewMap·State4 프레임·같은 Session의 편집 명령 등록/입력 연결은 후속이다. 실제 GUI/플레이 또는 TCP 교차 전송 시험은 하지 않았다. Node/소켓 API를 렌더러에 추가하지 않았고 보호 원본/CD는 변경하지 않았다.

최종 Node26 집중14/14(1.613초, `elecpj/out/e1568-focused-final.log`)·Node22 집중14/14(1.576초, `e1568-node22-focused-final.log`)·Electron 전체223/223(103.703초, 실패/취소/미실행0, `e1568-electron-tests-final.log`)·lint를 통과했다. 기본 접속 복제 검사를 추가하기 전 전체222/222(94.859초)도 기록으로 남긴다. 대응표210행은port23/todo165/adapt9/skip12/-1이며 새 모듈은 제품 bootstrap 연결 전이다. 공유 웹 소스와 두 배포 번들은E1567 이후 바꾸지 않았다. 정기 웹 Node26→Node22 전체 검사는E1568 묶음으로 진행 중이며 종료 결과는 인계의 전체 회귀 항목에 추가한다.

E1571 시점에 같은 E1567 공유 소스/번들에서 정기 웹 Node26 전체7,108/7,108(727.925초, `extracted/webpj-e1568-node26-tests.log`)→그 종료 뒤 Node22 전체7,108/7,108(736.719초, `webpj-e1568-node22-tests.log`)을 순차 완료했다. 양쪽 실패/취소/미실행0이다. 그 사이 새 작업은 Electron 전용 소스/검사·문서에 한정했다. 다음 정기는E1572 Node26·E1576 Node26/22다.
