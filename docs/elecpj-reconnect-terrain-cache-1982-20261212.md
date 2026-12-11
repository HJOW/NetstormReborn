# 세 Native Client 재입장 지형 캐시 — E1982

실제 세 Client의 호스트 종료·재입장 검사에서 양쪽 생존 Client의 지형 변형 캐시가 생성된 `Int32Array(99)`인지 확인하고, 재입장 전후 같은 객체와 모든 값을 보존하는지 비교한다. 원격 Client는 새 World를 사용하지만 같은 Client 전역을 유지한다. Node26·Node22 집중 검사 각 1/1, 정기 웹 Node26 전체 7,331/7,331(166,158.8307ms), Electron 전체 3,225/3,225(202,431.376ms), Electron lint가 통과했다. 두 전체 검사 모두 실패·취소·skip·todo 0이다.

원본 대응 C++의 `client/ClientGameplayGlobals.cpp`와 `client/RawCampaignSession.cpp`도 `TerrainStampState`를 Client 수명으로 보유해 월드 교체 뒤 빌린다. C++·웹 `RawTerrainStamp`는 첫 프레임에서 독립 CRT로 99개 캐시를 만든 다음 재사용하고, 다른 지형 후보와 fringe 선택에는 별도의 게임 난수도 사용한다. 따라서 같은 캐시가 유지된다는 이 검사만으로 예측 지형의 모든 프레임이나 원격 게임 난수 소비가 같다고 주장하지 않는다. 동일 입력 CPP 실제 비교와 서버 영역의 거주 구역 +42 등이 남는다.

정기 웹 검사에는 `tests/terrain-stamp.test.mjs`의 독립 10.78 PE 관측 780행(프레임·두 난수·99 캐시·생성 효과·raw 슬롯)과 새 실행기의 캐시 재사용 검사가 포함된다. 이 고정 입력 검사는 위 세 Client의 실제 맵·재접속과 동일한 입력을 비교한 것은 아니다.
