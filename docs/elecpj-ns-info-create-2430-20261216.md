# NSInfo 실제 생성 조립 (E2430, 2026-12-16)

EL-9-45를 완료했다. `ClientNsCreateControls`는 같은 Client 등록표의 `ClientNsInfoAllocations`와 원문 `HudNsInfoCreate`·`HudNsInfo`를 묶고, 생산 메뉴에서 빌린 실제 글자·스크롤·배경 및 호출자 소유 `ClientStoneControls`로 전체 NSInfo 자식을 생성한다. 생성기 구성만으로 노드를 할당하지 않으며 `create()`가 숨긴 루트를 만들고 장기 `current` 전역을 쓴다. `dispose()`는 부분 생성을 포함한 자기 노드만 반납하고 빌린 장치를 닫지 않는다. 호출자는 NSInfo를 먼저 반납한 뒤 메뉴·돌 공장을 닫아야 한다.

기준은 작업 시작 커밋 `6921af75c`의 cpppj `RawMenuControls::BindNs`, `HudNsInfoCreate`·`HudNsInfo`와 `NsInfoClientTests.cpp`다. Git 제외 미러 두 파일과 모든 상위 경로의 junction 부재를 확인하고 현행 제품과 비교한 뒤 생성 조립 모듈과 시험을 추적 경로로 옮겼다. 원본 파일이나 디컴파일 소스는 수정·실행하지 않았다.

실제 Client를 시작 루프·창 없이 준비한 검사에서 한 루트당 Gump count/serial 각각 +130, 별도 스크롤 버퍼 12개, 플레이어 8행의 글자·특수 버튼·Start 돌 버튼과 Slider 자식을 확인했다. 640×480 일반 루트 부착의 배경 크기, 두 루트 공존(+260)과 첫 루트 제거(+130), 전체 반납의 시작 count 복귀, 반납 뒤 생성 거부와 중복 반납을 검사했다. 원문처럼 반납 시 `current`의 죽은 토큰은 지우지 않는다.

첫 제목 번역·Start 번역·선택 메타 배치·직접 Start 돌 버튼 출력 결선의 네 실패 지점에서도 부분 노드를 반납했다. 초안의 돌 출력 결선은 할당기 소유권 기록 전에 실패할 수 있어, 같은 출력 장치를 원문 돌 생성 훅에서 소유권 기록 뒤 연결하도록 옮겼다. 첫 집중 실행의 버퍼 반납 검사는 실제 조회 API가 null 대신 오류를 내는 계약에 맞춰 고쳤다. 이어 실패 주입이 Slider 내부 돌 화살표까지 잡던 범위를 직접 Start 토큰으로 제한했다. 교정 후 아래 집중 검사는 모두 통과했다.

- Node 26.13.0·22.23.5: Electron 생성 조립·대여·할당·루트 입력 각 12/12, 웹 NSInfo·원본 생성/부착 fixture 각 24/24.
- Electron lint·renderer/host build, 대응표 원천 일치 228행, 경계 56파일·직접 throw 28곳/15파일 통과.
- `NETSTORM_USER_DATA`는 `extracted/e2430-*-user-data`에 격리했다. 공유 웹 소스·번들은 바꾸지 않았다.

가상 입력·파생 출력·TYPE·번역·전역 조회·서버 이름/서식·메타 배치는 시험 장치다. 실제 글자/버퍼/Slider/돌/배경 생성 수를 확인했으며 실제 화면 또는 LAN 일치를 입증한 결과로 세지 않는다. C++ 공장 토큰 간격142에는 Gump와 별도 버퍼가 포함되고 JS Gump serial 증가130과는 다른 값이다. `ClientUberHud` 제품 호출자·실제 입력/출력·같은 HUD 수명 결선은 EL-9-46, E2396 재생 진행창 재대조는 EL-9-51에 남긴다. 대응표 `RawNsInfoContext.h`는 근거 note만 추가하고 todo를 유지한다.

이 구현 뒤 주기는 Electron 3/3·웹 Node26 1/4·Node22 2/8이다. 다음은 Electron 정기 전체 회귀이며 회귀만 하는 단위는 다른 주기에 포함하지 않는다.
