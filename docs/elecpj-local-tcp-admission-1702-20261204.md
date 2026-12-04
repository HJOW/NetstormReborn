# E1702 — 실제 TCP 입장 정책/복제/수명 (완료)

LocalTcpTransport.cpp(base 9580902335535eccdfbb32b25b04b32f8f108d2a)의 고정 MOD 정책/새 Node 수명과 실제 제어 I/O를 연결했다. socket 생성 전 offer/rules/선택 장치를 고정하고 Node는 생성 당시 정책/시작점을 보유한다. World hooks 인계가 정책/소켓/최초 장부 세대를 바꾸지 않는다. 실제 단조 정수 UINT64 ms를 쓰고 게임 시각과 독립적으로 OS 준비/offer 대기/제어 합의를 제한한다. 잘못된 시계 결과를 기본 시계/0으로 바꾸지 않는다.

정책 있는 connect는 새 고정 beginConnect 연산으로 실제 비동기 OS 개시를 요청한다. host는 검증한 LAN20BYTE를 내부 R client/TCP/비동기0x15로 바꾸며 임의 caller flag는 적용하지 않는다. renderer는 실제 개시 응답의 현재 상태만 받고 실제 준비는 status로 별도 관측한다. 이 경로는 OS 완료를 기다리는 Promise에 입장 timer가 가려지는 일을 막는다. 기존 정책 없는 connect의 실제 완료 대기는 유지했다. 모든 연산은 같은 요청/소켓 상한·정확한 메시지 키·LAN IPv4 범위를 사용하고 Node API는 공개하지 않는다. 최초 Node clock은 host 개시 응답 뒤 Adopt에서 읽는 MessagePort 플랫폼 적응이며 C++ syscall/IPC 시간의 완전한 동일성으로 세지 않는다.

한 Poll은 최대8번 실제 제어 IO만 소비하고 마지막 Ready/Failed는 같은 호출에서 확인한다. 제어는 원본 partial frame/aggregate와 분리한다. 빈 프로필이 읽은 원본2BYTE만 같은 input 뒤로 돌려준다. admissionDone/장부 Ready/accepted callback 뒤에만 Native1을 알리고 합의 전 일반 송신/observer/기록/초기 복제 송신을 차단한다. OS Status와 Native 로그인 AdmissionStatus를 구별한다. offer/rules/시간/accepted callback의 같은 Node 직접 수신은 connectionDepth guard로 재진입 Native를 보류한다.

합의 전 거부/EOF/시간 초과는 Native2를 합성하지 않는다. 자기 최초 packet id/token을 먼저 반납한 뒤 제한 원인/장부/거부 callback/실제 close/free를 실행한다. 거부 callback이 같은 슬롯에 새 버퍼를 써도 옛 Node가 지우지 않는다. accepted가 즉시 close하면 Native1과 초기 packet 송신을 막는다. 최종 dispose도 자기 최초 복제만 반납한다. Node 공개 전 clock/초기화 예외는 미등록 OS 장치를 반드시 닫는다.

CPP console은 실제 LocalTcpTransport 두 끝과 loopback TCP를 실행했다. 기존 ModLanAdmissionTests.cpp의 Endpoint/Initial/Poll 관측 helper만 사용하고 제품 구현은 기존 Release 라이브러리에 연결했다. 정상/불일치4/offer timeout/hooks 인계 후 accepted-close/직접 수신 재진입/정책 없는 기존 client/거부 중 새 복제의10관측을 독립 새 owner마다 채집했다. 실제 효과 개수·현재 복제/노드 존재·제한 원인·장부를 대조하며 OS port/opaque token/프로세스 간 일시적인 송수신 횟수는 정규화한다. Fixture SHA 331e57de699080c35c6110e9bdaae30e22c78225151f74d7b741ffe5f1b0590e, CPP 본문 SHA b0a7ee830fe455c8bef16bee4b9fce7b2bef54c1f8df9c8a18347b44d7a72729, 라이브러리 SHA 2e5ec94b57cb342a78ffc0607476e700491705f8ad24b454e3f9d82d8eb42e73. MSVC19.52/VisualStudio18 2026 x64다. tools/native-local-tcp-admission-oracle CMake와 local-tcp-admission-oracle.mjs EXE 새TSV로 재생성한다. 실제 게임/원본 게임 창은 실행하지 않는다.

집중9/9(2.7749717초, CPP TCP10관측 포함)·관련64/64(3.3677317초)·lint를 통과했다. 실제 Node MessageChannel/TCP에서 네 불일치의 Native/guest 진입0·초기 복제/새 세대 보존·OS 준비와 독립적인 offer 대기·정확한15000ms 경계·accepted-close·정책 재진입·clock 실패 뒤 상대 EOF/반납도 확인했다. 첫 집중 검사의3실패는 동일 BYTE를 일반 Array와 Uint8Array로 비교한 검사 표현 오류였으며 양쪽을 Array로 맞췄다. 제품 처리/CPP 기대값은 바꾸지 않았다. 기존 ‘MOD 후속 오류’ 검사는 구현된 정상 정책을 거부하는 기대를 제거하고 실제 잘못된 offer 장치를 거부하도록 갱신했다.

실제 두 Electron 개발 창은 NETSTORM_LAN_BEGIN_CONNECT=1로 순차 실행해 비동기 개시/OS 준비·7BYTE/4BYTE 왕복·동일 문서 교체/reload·게임 종료/실제 창 닫기(각 exit0)·OS port 실제 거부·송수신 중 설정 BYTE 불변/종료 뒤6개 값 보존·renderer Node globals 부재를 통과했다. report는 elecpj/out/e1702-two-apps-begin/report.json이다. main-menu-connected.png도 직접 확인해 기존 메인 메뉴를 보존했다. 이 검사는 실제 LAN 포트 API이며 게임 Client/로비/전투 전체 결합 완료를 뜻하지 않는다. 실제 창과 무거운 전체 검사는 병행하지 않았다.

E1700~E1702 세 단위 묶음 Electron789/789(440.8972284초), 실패/취소/미실행0을 통과했다. 대상 소스/fixture를 고정했고 미래 E1703의 미사용 이름 조회 모듈만 별도로 준비했다(이 전체789에는 포함하지 않는다). 대응표210행/경계 검사도 통과했다. 다음 Electron 전체는 E1705다. 다음 정기 웹은 E1704 Node26→Node22다. 다음은 hostname 첫 IPv4·개별 bind/backlog31, MissionNetwork/MetaConnectionRuntime/복합 전송과 실제 게임 Client/로비 결합이다. 역할별 seed 동결 정책의 상위 ModLanBattle/복구는 별도 후속이다. LocalTcpTransport 전체는 partial을 유지한다.

Git 제외 근거: elecpj/out/e1702-{focused-first,focused-second,focused-cpp,related-first,related-final,lint-first,lint,native-build,native-build-final,oracle,two-apps-begin}.log와 e1700-1702-electron-full.log. 웹 공통 소스/번들·원본/CD·다른 세션 DN 변경은 수정하지 않았다.
