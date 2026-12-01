# 같은 Session의 선택 패킷 전송 — WB04-E1572

CPP `RawCampaignSession.cpp`의 editorTransport 송신/수신·같은 Player/Registry 검사와 생성자1092의 `carrierRequest` 값 복사 순서를 참고해 공용 선택 전송 확장을 추가했다. 기존 준비 World 대여를 이식한 것으로 세지 않는다. `services.packetTransport(context)` 공장은 실제 Player 초기화 뒤·나머지 생성 모듈이 송신 함수를 값 복사하기 전에 호출된다. Electron 전용 전송 클래스/코드·Node API는 웹 소스에 넣지 않았다. 기본 웹 캠페인은 공장이 없어 기존 Login 경로를 유지한다.

공장은 같은1620BYTE Player 물리/현재 server 조회/선택 Client Registry를 받고 실제 wire를 반환한다. 공용 계층은 같은 Player buffer/offset/폭과 실제 RawConnectionRegistry/RawPacketDispatch·필수 send/sendMutable/poll을 검증한다. 다른 Client Registry·복사한 Player·Login 중복·비공장·누락 입구를 거부한다. 검증 뒤 같은 실제 등록표에 Session 전체 owner를 대여하고 현재 Registry/이동 요청 함수를 소유 서비스 사본에 연결한다. 송신 함수가 캐시되는 Motion/의식도 초기 생성 순서에서 이 경로를 선택한다.

공개 `sendLocalPacket`/mutable 송신은 기존 loaded 관문 뒤 실제 wire를 사용하고 `pumpLocalConnection`은 최종 설치 뒤 실제 Poll만 실행한다. Login State/Flush/timer나 Player 성공 값을 합성하지 않는다. 원문처럼 내부 carrier 요청은 실제 전송 가능 여부를 wire에 맡긴다. `localConnectionReady`는 원래 Login/State14 뜻을 유지하므로 독립 편집 전송을 Login 성공으로 표시하지 않는다. 건설 방송의 기존 현재 Registry 경로도 같은 wire를 사용한다.

Session 반납은 자기 패킷 등록 대여만 돌려주고 Client wire의 노드/큐/리스너는 닫지 않는다. 캐시한 낡은 송신 closure는 다음 세대를 사용하지 못한다. callback 중 반납은 실제 등록표 활동을 유지하고 이전 baseline을 복원한다. 공장 이후 실제 World 조립 실패도 같은 대여를 반납한다. 생성 후반 실패 시험의 최초 주입 위치가 공장보다 이른 configureOwner여서 wire가 없었던 오류는 실제 공장 뒤 prepareTemplate 중단으로 고쳤다.

새 웹 계약4건과 실제 Electron 결합3건을 추가했다. 실제 외곽 Session·같은 Client Player/Registry·신규 checkpoint·실제 RawLocalMissionState ret와 UI 모듈 준비 뒤에만 loaded를 열었다. 원본 패킷의 큐/지연 수신·mutable observer·캐시한 이동 송신·건설 Registry 중계, 반납 뒤 살아 있는 노드/수신기 복원·낡은 호출 거부·실제 생성 후반 실패를 확인했다. 수신 관측용0x24 처리기를 사용한 전송 결합 시험이며 전체 실제 게임 명령 수신 등록/편집 GUI 완료로 세지 않는다.

Node26 관련60/60(6.677초, `elecpj/out/e1572-focused-final.log`)·Node22 같은60/60(8.498초, `e1572-node22-focused.log`)·양쪽 lint 통과다. 기존 Construction/Login 전송53건을 함께 실행했다. 실제 게임 창은 실행하지 않았다. 실제 Client 패킷 기본값·전체 게임 수신기 등록을 최종 공개 전에 연결하는 범위, 준비 World 대여, 제품 ReadFort/CreateNewMap/State4 입력은 후속이다.

Electron 전체239/239(109.184초, 실패/취소/미실행0, `elecpj/out/e1572-electron-tests.log`)·양쪽 빌드·웹 대응표1160행 오류0·Electron210행/경계57파일/실제throw29곳·`git diff --check`도 통과했다. 새 번들은 웹5,906,173BYTE·Electron5,926,349BYTE다. 마지막 웹 빌드가 끝난 소스/번들을 고정해 정기 Node26 전체 검사를 시작했다(`extracted/webpj-e1572-node26-tests.log`). 전체 결과는 완료 후 인계에 갱신한다. 그 동안 공유 소스는 바꾸지 않는다.

E1574 착수 전에 E1572 정기 웹 Node26 전체7,112/7,112(577.992초, 같은 로그)이 완료됐다. 실패/취소/미실행0이다. 그 사이 E1573은 Electron 전용 코드·시험·문서만 바꾸었고 공유 소스/번들은 고정했다. 다음 정기는E1576 Node26→Node22다.
