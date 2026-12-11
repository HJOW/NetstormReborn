# 세 Native Client 초기 전투 — E1977

실제 TCP와 독립 Native 저장소를 쓰는 세 제품 Client에서 일반 대기실·Fort·전투14에 들어가고, 실제 ForceStart 입력 후 세 `loginEnd`가 0이 된 것을 확인했다. 세 Client의 서버 SID별 TYPE·소유자·좌표 비트와 호스트↔두 Client의 실제 지연 FIFO 네 개가 같고 비어 있는 상태가 250ms 이상 유지되는지 검사한다. 각 풀의 현재 TYPE122 간헐천이 양수임도 확인한다. 제품 성공 신호나 상태는 주입하지 않았다. 창을 실행하거나 게임 플레이 행동을 수행한 검사는 아니다.

기존 초안은 `loginEnd == 0`만으로 비교를 시작해 한 관측에서 서버 객체 수 6,292 대 6,301로 달랐다. 정상 프레임과 실제 소켓·타이머를 진행하여 위 공유 필드와 큐의 안정 구간을 관측한 뒤에는 한 관측에서 서버 객체 수 7,543이 같았다. 따라서 이전 총수 차이가 모든 초기 상태에서 해소됐다고 단정하지 않으며 동일 조건 CPP 비교는 계속 남긴다. 새 검사는 선택한 공유 필드만 비교하므로 모든 50BYTE의 일치를 보장하지 않는다.

## 후속 원격 복원 관측과 잔여

별도 진단 초안에서 원래 호스트를 닫자 한 생존 Client가 실제 `LanHost`로 선출되고 다른 생존 Client가 새 World의 `LanClient`로 다시 들어와 양쪽 phase14·Ready·9번 연결에 도달했다. 한 관측에서 두 생존 Client의 복원 전 서버 객체 수는 각 8,168이었으나 전체 50BYTE SHA-256은 처음부터 서로 달랐다. 복원 뒤 선출 Client의 전체 50BYTE는 자신이 보관한 복원 전 값과 일치했고, 원격 Client는 개수가 8,168로 같아도 자신의 복원 전 전체 50BYTE 해시는 달라 검사가 실패했다. 따라서 선출 및 재입장 관찰을 전체 복원 완료로 처리하지 않는다.

같은 진단에서 원격 Client의 복원 전후 차이는 TYPE97·102·121의 +36 프레임, TYPE121의 +4/+5와 +33, TYPE158·89·122의 +6 등에서 나타났다. TYPE89의 +42도 두 객체에서 달랐다. `cpppj/src/o/RawSquidPopParent.cpp`는 +4를 공간 해시 다음 SID, +33을 해시 단계로 기록하고 `cpppj/src/o/SquidFrame.cpp`는 +36을 프레임으로 쓴다. +6은 객체별 종속 head로도 사용된다(`RawSquidDestroy.cpp`). `cpppj/src/o/RawSquidTransmission.cpp`의 전체 writer는 +42를 포함하므로 해당 차이를 단순 로컬 연결 또는 애니메이션 차이로 일괄 처리할 수 없다. 객체별 초기화·전송·복원 순서를 추적해 원본과 비교해야 한다.

읽기 전용 진단 초안은 `extracted/lan-battle-reconnect-three-observe-1977.mjs`에 보존했다. 실행할 때는 `elecpj/tests/`에 복사한 뒤 `node --test --test-name-pattern="세 Client 원격 복원" tests/lan-battle-reconnect-three-diagnostic.mjs`를 사용한다. 이 초안의 마지막 전체 50BYTE 비교 실패는 의도적으로 유지되어 있으며 정기 검사에는 포함하지 않는다. 기존 정식 검사 파일의 시간 소켓 검사를 덮어쓰지 않는다.

검증: Electron 재접속 파일 전체 22/22(Node26), 새 세 Client 초기 검사 Node22 1/1 및 Node26 검사에 포함. Electron lint 통과.
