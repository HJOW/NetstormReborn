# E1710 — 동일 복합 통신 조정자 인계 (완료)

EL-9b7a2를 완료했다. `CompositeMissionTransport.cpp/.h` 기준 `eabbe0df2bb47241c91d092d7d35583eb417aba6`의 네 역할과 기존 `ClientCampaignTransport`의 같은 composite 재사용을 Electron 전용 `src/network/composite-mission-transport.js`로 연결했다. E1709의 참조 묶음을 실제 소비하며, 웹의 단독 미션 조정자는 수정하지 않는다.

## 동작

생성은 같은 Player9·server 참조·Registry·등록표·World lifetime을 보유한다. InternalMission은 공용 내부 끝, Editor는 실제 unbuffered owner, LanHost는 내부/TCP, LanClient는 TCP를 선택한다. 인계된 TCP·UDP·전체 네트워크 lifetime·Editor는 기존 객체를 유지한다. 생성 자체는 소켓·시계·로그인 성공 상태를 만들지 않는다.

Poll은 하위 전체 Poll을 연결하지 않는다. Begin TCP→UDP→내부→Editor, 수락 내부→Editor→TCP, pending−1..−31 각1회, 정상0..21의 sentinel 반복, End Editor→내부→TCP→UDP 순서다. 수신 중 새 내부 owner가 생기면 첫 per-ID 수신 전에만 대여를 시작하고 수락은 다음 Poll에 남긴다. 모든 End를 시도하며 원래 수신 오류 또는 첫 정리 오류를 보존하고 중첩 guard를 반납한다. 이전 Source의 살아 있는 노드는 같은 Registry의 실제 가상 수신/flush로 처리한다.

SharedNetwork/SharesNetwork는 동일한 다섯 owner와 두 표를 확인한다. `inheritCompositeMissionTransport`는 기존 composite가 있으면 같은 객체에 RebindWorld하고, 새 World의 hooks/lifetime만 바꾼다. 기존 소켓·Node·token·주소·현재 칸은 재생성하지 않는다. Session callback이 반납 중일 때 인계를 거부한다. UDP 송신의 외곽 등록 pin은 실제 비동기 OS 완료까지 보유한다. 기존 listener가 열렸으면 Serve/ListenLan은 동기 순서를 유지한다.

`dispose()`는 최종 Client 종료 전용 비동기 반납이다. World 인계에서는 Session 등록 대여만 detach하고 같은 조정자를 재사용한다. 같은 장기 네트워크를 나눠 가진 Source 중간 반납에 dispose를 호출해서는 안 된다. 실제 앱의 이 규칙 결합은 EL-9b5d3에 남는다. 메타 참조는 같은 network의 weak 식별이며 실제 MetaConnectionRuntime 본문은 EL-9b7b에서 연결한다.

## 검증

- 집중9/9: 네 역할 생성/실제 내부·Editor Poll, 실제 TCP9/UDP12 두 World 수신과 TCP 송신, 같은 Poll의 내부−1/TCP−2 수락, 실제 TCP callback 중 host 전환, UDP OS 완료의 Session pin, 네 backend End 오류/순서/재진입, 다른 Source 보존, Editor/내부의 같은 조정자 LAN 인계.
- 실제 CPP public 관측15행: 네 생성 역할, 내부/Editor의 open→poll→rebind→close 각4행, 실제 UDP12 공유/인계/close3행. 숫자 token과 임의 OS 포트만 정규화하고 flags·sender·시계·주소·현재 표·close/release 순서를 그대로 비교했다. 관측 SHA-256은 `634d8fe8ac13de9373ae9a17336f96c8cd20d6bb3f4f0d1e63f36bac67a772a4`다.
- 도구 `composite-transport-probe.cpp`, CMake `native-composite-transport-oracle`, 수집기 `composite-transport-oracle.mjs`. VS18/MSVC19.52 x64 Release와 기존 `netstorm.lib`를 사용했다. 제품 CPP/라이브러리·도구·관측 해시는 fixture 옆 JSON에 있다. 수집기는 새 출력만 허용한다. 원본 게임/GUI는 실행하지 않았다.
- TCP·UDP·Editor·MissionNetwork 포함 관련49/49, lint·대응표·웹 경계 검사 통과. 최종 관련 로그는 Git 제외 `elecpj/out/e1710-related-final.log`다. E1709~E1711 Electron 전체는 E1711, 다음 정기 웹 Node26→Node22는 E1712에 실행한다.

## 남은 작업

EL-9b7a와 `MissionNetwork.h` 라이브러리 인계는 완료다. 실제 MetaConnectionRuntime 접속/Root 로그인(b7b)과 게임 Client 수명(b5d3), LAN UI/메타/전투·재접속(c~g)은 미완료다. 이번 단위의 구조적 메타 참조 검사나 실제 소켓 라이브러리 검사를 게임 화면의 LAN 접속 완료로 세지 않는다. WWW source/번들·원본/CD·다른 채팅 DN 변경은 수정하지 않았다.
