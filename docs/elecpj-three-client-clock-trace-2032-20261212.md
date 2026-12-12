# 세 Client 초기 부착 시계의 실제 관측 (E2032, 2026-12-12)

E2008에서 발견한 Client별 Regular 예약 시각 차이를 조사했다. 실제 TCP 세 Client 초기 전투를 Node 26·22에서 각각 새로 실행했다. 시험 전용 관측은 각 Client 장면 생성 직후와 실제 `attachRegular` 호출 직전의 단조 시각, 공급 밀리초, 벽·현재 게임·고정 프레임 시각, 보정 DWORD 및 표본 송수신 수를 읽는다. 게임 상태·시계·난수·성공 신호를 쓰지 않는다. 전체 풀과 원시 관측은 Git 제외 `extracted/e2032-clock-node26.json.gz`, `...node22.json.gz`, 필요한 시계 필드는 [Node26](../elecpj/tests/fixtures/three-client-clock-e2032-node26.json.gz)과 [Node22](../elecpj/tests/fixtures/three-client-clock-e2032-node22.json.gz)에 보존했다. 두 실행은 다른 무작위 맵이다.

각 실행의 세 Client에서 서버 Regular 부착을 51건씩, 총 306건 관측했다. 모두 프로세스 부착 전·후와 예약 시각이 같은 Client의 고정 프레임 `game` 값과 일치했다. `RawProcessHostStorage.bindDevices`는 실제 장기 시각 객체의 이 프레임 값을 빌린다. 이 306건에서는 보정 DWORD와 수신 표본 수가 모두 0이었다. 이후 안정 관측에서는 두 피어가 각각 적어도 한 시간 표본을 받고 보정값이 0이 아니었다. 즉 이 표본에서 초기 예약 차이는 나중 보정값을 이미 사용한 결과가 아니다.

예를 들어 SID15000의 이벤트 602 첫 부착 프레임은 Node26의 세 Client에서 2.118·3.342·3.812초, Node22에서 2.548·3.593·4.198초였다. 같은 시점의 현재 게임 시계는 이 고정 프레임보다 앞설 수 있었으며 관측된 최대 차이는 각각 약 0.864·1.752초였다. 장면 생성 직후 공급 밀리초와 벽 시각에서 역산한 각 Client의 원점도 서로 달랐고, 부착 호출은 서로 다른 단조 시점에 발생했다. 공급 밀리초와 벽 시각은 연속해서 읽으므로 역산 원점에는 읽기 간격 오차가 있다. 이 결과는 이 시험의 초기 프레임과 시간 표본 순서를 설명하지만, 네트워크 전체 동기화가 올바른지나 이 차이가 장기 게임 결과에 미치는 영향을 판정하지 않는다. 동일 조건 C++ 전체 장면과 예측 지형 비교도 남는다.

원래 세 Client 시험은 계측 모드에서 Node26·22 각 1/1, 계측하지 않은 기본 모드 Node26 1/1 통과했다. 새 시계 자료와 기존 C++ 부착·전체 목록 집중은 각 Node 버전 5/5, Electron lint 통과다. 게임 창은 열지 않았다. 관측 재실행에는 `NETSTORM_THREE_INITIAL_TRACE=1`, `NETSTORM_THREE_INITIAL_TRACE_CLOCK=1`, `NETSTORM_THREE_INITIAL_CAPTURE`에 저장소 루트 `extracted` 아래 새 파일을 지정하고 `node --test --test-name-pattern='^세 Client 초기 전투:' elecpj/tests/lan-battle-reconnect.test.mjs`를 실행한다.
