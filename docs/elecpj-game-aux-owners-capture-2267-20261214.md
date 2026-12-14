# E2267 — 같은 LAN 요청의 별도 소유자 관측

선택형 검사 실행본이 같은 Session 요청에서 표면의 Gump TYPE·UI 사건·현재 내용물 TYPE, Gameplay finder의 내용물 TYPE, GameAux의 거주 조사 최대값·건설 기록 재생 TYPE과 원격 수입 헤더 BYTE/BYTE/WORD를 각각 원래 소유자에서 읽는다. 다른 주소를 같은 이름으로 합치지 않으며, 이전 103필드·배열·송신 물리와 같은 응답에만 추가한다. 이 실행은 판번호 5이고 기존 판번호는 유지한다. Session 내부의 별도 `contentUnpopEvent`는 이번 관측에 없다.

HJOW-Athlon의 격리된 세 실제 LAN Client에서 로비 시작과 자연 대기를 수행했다. 시작/안정화 프레임은 Host 1679/2156, Peer 923/1428, Remote 160/693이고 프로세스 종료 코드는 모두 0이다. 실행본 SHA-256은 `eafaaba173a199bb658a58b0b02a021e1100bc489927fac0256fbf7834034e51`이다. 같은 요청의 원문과 이 실행의 시각·난수·소켓·패킷·State 및 최초 SP 할당은 `elecpj/tests/fixtures/cpp-lan-socket-input-e2267`의 53파일에 있다.

여섯 실제 관측에서 표면이 읽은 내용물 TYPE과 finder TYPE은 모두 6이었다. 거주 조사 최대값은 Host 97/97, Peer 98/98, Remote 52/75였다. 이는 수집값이며 JS 일치를 뜻하지 않는다. 건설 기록 재생 TYPE 49는 이 장면에서 그 경로를 실행했다는 증거가 아니다.

Node26·Node22의 파서와 실제 요청 검사 각각 10/10, C++ Release 빌드, Electron lint·대응표·공유 경계가 통과했다. 다음에는 같은 실제 입력을 재생해 접근 가능한 대응 값을 비교하고, 별도 Session 사건·기록 재생·수입 패킷의 미관측 할당을 계속 추적한다. 실제 공격·사제 조작·승리는 수행하지 않았다.

웹 Node22 정기 전체 회귀는 7,359/7,359, 210,952.6956ms이며 실패·취소·skip·todo는 모두 0이다.
