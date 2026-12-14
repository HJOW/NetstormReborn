# E2257 — Native Session 비행체 TYPE 공유

E2256 조사에서 확인한 별도 수명 차이를 수정했다. C++ `RawCampaignSession`은 Native 전송 장치가 있는 경우 썬·윈드·레인 비행체 TYPE을 같은 Client `RawGameAuxState`에 참조로 연결하고, 독립 typed Session은 지역 초기값을 사용한다. 기존 JS는 Native에서도 세 지역 필드를 유지해 애시드·주문이 읽는 장기 전역과 비행장·비행체가 읽는 값이 달라질 수 있었다.

Native 전송 장치가 연결된 Session의 세 필드만 기존 장기 `GameAuxState`에 양방향 연결했다. 독립 typed Session은 기존 지역 필드를 유지한다. 원래 값이나 현재 전역을 새 기본값으로 덮어쓰지 않는다.

실제 Native 저장소·장치·Session 조립 검사에서 장기 전역 변경이 Session에, Session 쓰기가 같은 전역에 즉시 보이는지 확인한다. 수정 전에는 72/137/143 대신 초기 73/138/144를 읽어 실패했다. 별도 typed Session은 전역을 바꾸어도 기존 지역 값이 유지되는지 검증한다. 비행장·비행체 결선과 Session 소유자 관련 집중 검사는 Node26 및 Node22.23.5에서 각각 31/31 통과했다. 실제 게임 창이나 공격은 실행하지 않았다.

실제 E2254 LAN 입력을 사용하는 Node26 세 앱 재생도 시작·안정화 여섯 Session과 장기 SP 물리 차이 0으로 통과했다(60,510.0984ms). 웹·Electron lint와 빌드, 웹 대응표 1,160행·Electron 대응표 228행·공유 경계도 통과했다. 웹 번들 일치·Electron 분리·대응표 집중 검사는 Node26/22 각각 12/12다.

웹 Node26 정기 전체 회귀는 7,358/7,358, 168,679.6598ms이며 실패·취소·skip·todo는 모두 0이다.
