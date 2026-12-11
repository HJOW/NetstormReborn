# 세 Native Client 선출과 원격 재입장 — E1978

세 제품 Client의 실제 TCP 대기실과 Fort·Begin을 E1977과 같은 초기 검사로 안정시킨다. 두 생존 Client에서 제품 자동 재접속 옵션을 켜고 원래 호스트의 Client와 소켓을 실제 종료한다. 실제 프레임·연결 수신·끊김 감시·UI 정리만 진행하여 owner 순서의 후보가 `LanHost`, 다른 Client가 새 World의 `LanClient`로 돌아오고 양쪽 phase14·Ready·9번 연결이 확인되는지 검사한다. 준비나 선출·복원 성공 신호는 주입하지 않는다.

선출된 Client는 기존 World를 유지하고 원격 Client는 다른 World에 입장하며, 이전 원격 World의 Session 조회는 반납 오류를 낸다. 마지막에 모든 Client의 소켓·장치를 정리한다. 기존 시간 소켓 검사가 들어 있는 정식 재접속 파일에 추가했으며 초기 안정화 본문을 두 검사에서 재사용한다. 실제 창이나 포획·공격·승리 행동은 실행하지 않았다.

이 결과는 선출과 재입장만 확인한다. 원격 새 World의 전체 50BYTE 차이, 공유 객체·SP·난수와 포트 반납의 완료 판정은 i3a3c에 남는다. 특히 TYPE89 거주 구역 +42는 원본의 프레임 잔여 값이며 postPop과 savedGame에 따라 계산된다(`cpppj/src/o/RawAssetPostPop.cpp`, `RawResidenceRegular.cpp`). 전체 객체 writer에는 이 필드가 있지만 압축 송신에는 포함되지 않으므로 실제 선택된 패킷과 재생성 순서를 비교해야 한다. 이 관찰만으로 차이를 정상 또는 버그라고 단정하지 않는다.

검증: Node26·Node22에서 초기 안정 및 선출/재입장 각 2/2, Electron lint 통과. 정기 웹 Node26 전체 7,331/7,331(172,850.1768ms), 실패·취소·skip·todo 0.
