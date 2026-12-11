# 세 Client 초기 서버 종속 프로세스 — E2007

세 Client 초기 전투를 Node26·Node22에서 다시 독립 실행하고, 기존 전체 50바이트 풀뿐 아니라 각 ProcessForm이 가리키는 실제 Kernel 프로세스의 종류·부모·이벤트·payload 비트·횟수·시각을 읽어 보존했다. 두 실행은 서로 다른 무작위 장면이다. 결과는 [Node26 관측](../elecpj/tests/fixtures/three-initial-process-e2007-node26.json.gz)과 [Node22 관측](../elecpj/tests/fixtures/three-initial-process-e2007-node22.json.gz)에 있다. 상태와 성공 신호는 주입하지 않았다.

각 관측에서 세 Client 간 서버 +6 머리가 다른 객체는 사제 SID15003·15004와 거주 구역 SID15005였다. 각 사제의 체인은 RegularProcess(TYPE46) 한 개이고 이벤트 602, payload 비트 `0x41000000`, 실행 횟수 0이었다. 거주 구역은 연결 목록 순서로 이벤트 3·1·0, payload 0, 실행 횟수 0인 RegularProcess 세 개였다. 각 Form의 부모·PID가 실제 Kernel 객체와 일치했다. C++ `RawPriestPostPop`의 회복 이벤트와 `RawAssetPostPop::Residence`의 0·1·3 생성 및 앞쪽 연결 순서에 부합한다. C++ 전체 장면을 재실행한 대조는 아니다.

폼 SID와 Kernel PID는 Client마다 달랐고 다음 실행 시각도 서로 달랐다. 예를 들어 Node26 관측의 세 Client 시각은 각각 3.010·3.276·3.799초였고 Node22 관측은 3.633·4.910·4.204초였다. 이벤트·payload 일치는 전체 프로세스의 동등성이나 시각 차이가 무해하다는 증명이 아니다. 실제 생성 순서와 시각, 전체 체인의 동일 조건 C++ 비교는 남는다.

재생 분석기 `node elecpj/tools/three-initial-process-input.mjs`는 서버 머리 차이를 찾아 Form의 VT·부모·PID와 실제 Kernel의 Form·부모를 검증하고 원래 SID·PID·시각을 그대로 출력한다. 두 실제 세 Client 초기 관측은 각각 1/1, 보존 관측의 프로세스·해시 집중 검사는 Node26·Node22 각 2/2, Electron lint·경계·대응표가 통과했다. 정기 Electron 전체 3,240/3,240과 웹 Node26 전체 7,333/7,333은 새 집중 검사 추가 전에 통과했으며 실패·취소·skip·todo는 0이다. 게임 창은 실행하지 않았다.
