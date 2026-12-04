# E1694 — 실제 MessagePort의 LAN TCP 소켓 세션 (완료)

main/lan-socket-session.js는 실제 MessagePortMain 한 개당 독립 RootSocketDevice 집합을 소유한다. 생성은 OS 소켓을 열지 않는다. 고정 listen/connect/accept/read/write/status/close만 허용하며 임의 Node 객체/경로/실행/이름 조회는 받지 않는다. LAN IPv4 literal20BYTE/유효 WORD 포트·op별 정확한 키/Uint8Array/수신65535·송신100000·자원/진행 요청64 상한을 OS 진입 전에 검증한다.

소켓 ID는 세션별 발급기이며 OS fd/포인터를 renderer에 내주지 않는다. 실제 Node bind/connect와 부분 IO 결과/오류만 응답하고 입력/응답 바이트를 소유 복사한다. close는 실제 Node 논리 반납을 요청하되 accepted peer를 보존하는 listener close의 최종 OS 대기로 IPC를 막지 않는다. 문서 dispose는 준비 중 장치와 모든 자기 자식을 닫고 실제 OS close 전체를 기다린다. 다른 세션의 자원은 유지한다.

실제 Node MessageChannel/DOM 이벤트 형식 adapter와 TCP 두 끝의 집중5/5(0.2543652초)·lint를 통과했다. 실제 수신2BYTE 분할/회신·현재 ID/반납·상대 세션 유지·잘못된 외부IP/프로토콜/키/폭·동일 포트 재바인딩을 검사했다. 마지막 검사는 원래 connectStream Promise를 그대로 감싸 실제 OS 접속 준비 중 같은 장치를 관측하고 그 완료 전에 문서를 반납했다. 성공/소켓 응답을 주입하지 않았다.

Electron 실제 main/preload 채널 전달과 게임 Client registry/프레임 조립은 후속이다. 현 단계는 OS/MessagePort adapter이며 LocalTcpTransport 전체 port로 올리지 않는다. 첫 고정본 Electron738 통과는 종료 알림 교정 전이다. 현행 E1694~1696 묶음 전체는 E1696에서 수행한다. 웹 소스/번들을 변경하지 않았다.

Git 제외 근거: elecpj/out/e1694-focused-final.log, e1694-lint.log, e1693-1694-electron-full.log.

추가 실제 문서 교체 검사에서 원격 close만으로는 이전 renderer의 미완료 요청이 거부되지 않는 사례를 재현했다. 포트를 닫기 전에 고정 closed 메시지를 보내고 실제 OS 반납은 계속하도록 교정했다. renderer/controller와 관련14/14(1.8330495초)·preload/구조/종료/TCP 포함41/41을 통과했다. 사용자 지시(Electron 전체3단위당1회)에 따라 집중/연관46·lint·실제 개발/배포 두 앱으로 이 단위를 마감하고, 교정 후 묶음 전체는 E1696에서 진행한다. E1693 C++ 프로브를 Git의 LF 바이트로 재빌드/재수집했고 관측12행/fixture SHA는 같았다. 입력 프로브 SHA만 f62d4cb84be668ef2e1f4a38077d237dd6be1200da050e33f45efcef804d692f로 현행화했다.

후속 묶음 확인(E1696): 고정본 Electron751/751(569.8258346초)·웹 Node26/22 각7,143을 순차 통과했다. 같은 실행을 이 단위의 추가 전체 횟수로 합산하지 않는다.
