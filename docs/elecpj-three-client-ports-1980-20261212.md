# 세 Native Client 재접속 TCP 반납 — E1980

실제 세 Client의 호스트 종료·선출·원격 재입장 검사에 OS TCP 포트 반납 확인을 추가했다. 최초 대기실 포트와 세 Client의 게임 포트를 기록한다. 복구된 두 생존 Client를 닫기 전 독립 `RootSocketDevice`로 각 포트에 실제 bind를 시도하여 적어도 하나가 `EADDRINUSE`에 해당하는 10048로 점유돼 있음을 확인한다. 실패는 다른 소켓 오류를 허용하지 않는다. 시험용 장치는 성공·실패 모두 실제 닫힘을 기다린다.

그 다음 세 Client를 역순으로 정상 반납하고 기록한 모든 포트에 실제 bind하여 즉시 해제할 수 있음을 확인한다. 이전 원격 World의 Session 접근이 반납 오류로 끝나는 기존 단언과 SP·시각 보존도 같은 검사에서 유지한다. 단일 프로세스의 실제 OS TCP·MessagePort 검사이며, 별도 두 Electron 창이나 UDP·그 밖의 모든 자원까지 확인한 것은 아니다.

Node26·Node22 집중 검사 각 1/1, Electron lint 통과. 공유 객체·난수·비영 전투 seed 및 UDP/다른 비동기 자원의 남은 수명 판정은 계속 별도로 추적한다.
