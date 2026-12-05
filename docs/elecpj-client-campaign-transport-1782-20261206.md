# E1782 일반 전투 Client 전송 공장

EL-9e1c2d2b2를 공장 API와 제품 World/HUD 부모로 나누고 전자를 완료한다. 실제 Netstorm Client·전체 GameWorld와 같은 시계/기록/연결표를 사용하는 LAN 공장을 연결했다. 제품 State7에서 새 World를 구성하고 HUD/입력을 공개하는 caller는 b2b에 남긴다.

## 구현과 근거

CPP `ClientCampaignTransport.cpp`의 `798369eb46de2ba2c23119c185804a6c37822863`에 있는 `MakeClientCampaignTransport`를 읽고 같은 순서로 연결했다.

- 현재11.01/10.78 계열 Client·초기화된 Player와 World Session의 동일 base를 검사한다. 장기 소유 묶음에는 실제 PlayerRecords·Gameplay·ClientFrameClock을 보관한다. FrameClock은 실제 GameClock/시각 공급원을 보유하며 현재 wall을 새로 조회한다.
- 같은 Client 실행 장부의 game 채널과 실제 PacketDelays를 하위 TCP/UDP에 제공한다. players getter는 매번 현재 레코드 base를 읽고 송수신 기록은 같은 ClientPacketRecord를 사용한다.
- 수신은 방향0 기록을 먼저 한 뒤 weak World를 현재 호출 구간에 빌려 전체 Session을 조회한다. 이전 Login/Session을 캐시하지 않는다. 기록 예외가 발생하면 Session 호출을 진행하지 않는다. 송신 기록은 원문처럼 방향1이다.
- 같은 composite가 있으면 실제 coordinator/내부 끝·TCP/UDP/Editor·표/노드를 재사용한다. 새 TCP만 MOD 정책을 설정하고 기존 coordinator/TCP 정책은 덮지 않는다.
- 선택 Meta Source를 결합하고 실제 ClientPacketSources에 coordinator를 게시한 뒤, Session bind 전에 공유 공통 기본 F/관찰기/metadata를 설치한다. 생성 자체로 소켓 연결·파일 열기·Ready/Player 성공을 쓰지 않는다.
- 웹 공장과 실제 LAN 분기의 범위가 달라 `ClientCampaignTransport.cpp`를 Electron 분할 대응표 원천에도 추가했다. 전체 Native/Meta 추가 기본 F와 제품 caller는 아직 남아 partial로 유지한다. 기존 웹 공장과 웹 대응표 분류/대상 수는 유지한다.

## 검증과 교정

새 공장4사례는 실제 제품 메뉴 Connect0/State6·이름 입력으로 만든 Netstorm Client/전체 Fort World를 사용한다. 프레임/게임 창·공격/포획/희생/승리를 실행하지 않았다. 별도 actual General Start/전투 완료로 합산하지 않는다.

- 현재 세 owner·시계·동일 Player/State/노드 불변과 기본 canonical 등록, 잘못된 판본/Player/시계/새 MOD 정책 거부를 확인했다.
- 실제 Node MessageChannel/main LanSocketSession/RootSocketDevice·TCP 수신으로 방향0→현재 Session 순서와 실제 송신 방향1·같은 실행 장부를 확인했다. 게임/기록 성공 응답을 모의하지 않았다. 기록은 실제 ClientPacketRecord의 disabled 자연 경로를 통과하며 새 기록 파일을 열지는 않았다.
- 현재 Editor 노드/Source를 실제 composite에 인계하고 같은 coordinator 재진입 뒤에도 Node/표/TCP owner와 최신 Source 경로를 유지함을 확인했다. 기존 정책은 잘못된 새 정책 입력도 해석하지 않는다.
- 최종 집중4를 포함한 관련30/30: 7.7458448초. CPP 기존 composite15관측·실제 TCP/UDP·기록/Source·State8 비동기/반납을 포함했다. 웹 공장/공통 canonical·분할 대응표/분리 검사32/32: 2.0705874초. 전체 Electron lint·대응표/경계 통과다.
- Electron 대응표212행 port104/adapt25/partial8/todo62/skip12/-1, 공유 경계57파일·직접 throw29곳/15파일이다. 같은 CPP 단위를 분할 원천으로 추가해1행 늘었으며 누락된 제품 기능을 port로 올리지 않았다.

초기 시험은 coordinator를 Client Source shutdown보다 먼저 dispose해 종료 순서를 어겼고, 내부 backend가 공개하지 않는 훅 필드와 Session의 빈 sharedConnectionTransport를 실제 장기 Editor Source로 오인했다. 현재 ClientPacketSources와 실제 node로 조회하도록 교정했다. TCP 검사도 listener의 wildcard/종류 비트 대신 실제 포트의 명시 loopback 접속 주소를 사용하고, App 최종 shutdown 대신 상태 교체의 closeAll/closePending으로 바꿨다. 실제 Login 없는 공장을 내부 serve로 시작하려던 시험은 준비된 실제 Editor node 인계로 교정했다. 실패 로그는 자기 out에 남겼으며 제품 동작을 시험 성공용으로 바꾸지 않았다.

이번 단위의 CPP 근거는 실제 공장 소스의 호출/분기와 기존 composite15관측이다. 새 CPP 전체 공장 오라클을 수집한 단위로 주장하지 않는다. 공유 WWW/번들 입력을 바꾸지 않았고 새 adapter는 제품 caller가 아직 import하지 않아 번들을 재생성하지 않았다. 정기 전체는 E1780 결과를 유지하며 다음 Electron E1783·웹 Node26/22 E1784를 따른다.

## 다음 작업

E1783 b2b에서 같은 요청·파일/서비스·World/전송을 제품 State7 부모에 구성하고, 일반 완료 뒤 실제 HUD/입력/표시를 공개한다. 그 뒤 c3/e에서 개발/배포 두 앱의 실제 Start/전투를 마감한다. Native/Meta 기본 F·메타 수신 중 인계는9d/c1b에서 판정한다.
