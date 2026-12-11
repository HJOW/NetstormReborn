# 세 Client 초기 Regular 부착 시계 — E2008

Node26과 Node22에서 각각 세 Client 전투를 새로 실행했다. 실제 전투 전환 직전에 각 장면의 `attachRegular` 호출을 감싸 현재 게임 시계와 반환된 Form·PID·예약 시각을 읽었다. 호출과 결과는 변경하지 않았고 종료 시 관측 함수를 제거했다. 전투 풀과 Kernel 상태를 함께 저장한 [Node26 관측](../elecpj/tests/fixtures/three-initial-clock-e2008-node26.json.gz), [Node22 관측](../elecpj/tests/fixtures/three-initial-clock-e2008-node22.json.gz)은 서로 다른 무작위 장면이다.

각 Client에서 사제 SID15003·15004의 602 이벤트 다음 거주 구역 SID15005의 0·1·3 이벤트가 부착됐다. 이 30건은 모두 부착 호출 전후 시계와 결과의 예약 시각이 같았으며, 이후 저장된 동일 Form·PID의 Kernel 시각도 같고 실행 횟수는 0이었다. 세 Client의 해당 시각은 Node26에서 2.944·3.159·3.691초, Node22에서 약 3.361·3.595·4.205초였다. 따라서 이 두 관측에서 차이는 나중의 재예약이 아니라 초기 부착 시점부터 존재했다.

웹 `SquidProcessHost.attachRegular`와 C++ `SquidProcessHost::AttachRegular`의 코드에는 모두 부착이 돌아온 뒤 현재 시각을 예약에 쓰는 동작이 있다. 이것은 코드 비교일 뿐 같은 시계와 같은 초기 장면을 사용하는 C++ 실행 대조는 아니다. Client별 시계 차이의 발생 원인과 결과, 전체 종속·해시 체인 및 지형 생성 순서는 계속 확인해야 한다.

게임 창 없이 실제 네트워크 세 Client 관측은 Node26·Node22 각각 1/1 통과했다. 보존 자료의 부착 순서·시계·Kernel 대응은 `three-initial-clock.test.mjs`로 다시 검사한다.
