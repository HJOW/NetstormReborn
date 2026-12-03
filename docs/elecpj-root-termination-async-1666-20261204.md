# E1666 — 비동기 CCh 종료 통지와 소유권 반납

E1662의 실제 `EndParticipant`를 준비/퇴장과 전투 시작에 연결하기 전에 종료 호출 사슬의 누락을 발견했다. `receiveRootConnectionEnded`가 `endParticipant`의 Promise를 반환하지 않고, 직접 `Terminate`/flush 실패는 웹의 동기 분배기를 사용해 비동기 참가자 정리를 기다리지 않았다. Root17h 전송 중에도 연결 깊이/핀/외곽 대여가 끝나거나 다음 정리/상태 쓰기가 먼저 실행될 수 있었다.

Root 전용 비동기 분배 입구를 직접 종료에도 재사용했다. `RootTransceiverCallGuard.run`은 정상 동기 반환형을 유지하고 선택된 Promise만 정상/실패 완료까지 대여한다. 일반/대기/CCh 종료·flush·buffered 해제·소멸·CCh40연결/51owner 정리를 같은 방식으로 순차 처리한다. NetworkPump의 세 timeout도 실제 종료 완료를 기다린 뒤 다음 현재 슬롯을 조회한다. 소켓 생성 실패·EndParticipant의 실제 close도 후속 칸0을 앞당기지 않는다.

정상 동기 경로에 강제 비동기를 추가하지 않기 위해 `async-lifetime.js`가 현재 결과에만 이어 쓰기와 다음 슬롯을 적용한다. 앞선 완료 접두를 재실행하지 않고 실패 뒤 칸0/개수 감소/물리 반납을 합성하지 않는다. 소멸 중 재진입 guard와 원문의 flush 실패 시 기존 버퍼 보존도 유지한다. 소켓/Root17h 실패는 호출자에게 전파된다. 웹 공통 분배기/소스는 변경하지 않았다.

새 집중6개는 실제 CCh 종료 본문·같은 RootTransport/Node/등록표를 쓰며 OS 반환만 명시 장치로 분리한다. Root17h 지연 중 현재 참가자/연결·핀/깊이/owner 보유, 중복 종료 한 번, 통지 실패의 삭제/닫힘 미진행, writeLimit 종료·buffered 후속 지연, 대기/일반 close의 현재 쓰기·실패, CCh flush/destroy/shutdown의 순차 현재 조회, 일반/대기/CCh timeout 완료/실패를 검사한다.

관련 검사51/51(1.236초)과 추가 통합35/35(1.113초)를 통과했다. 서로 겹치는 검사가 있으므로86개 독립 검사로 합산하지 않는다. 기존 실제 TCP/UDP 루프백의 종료 검사3개는 호출자가 `await terminate()` 뒤에 반납을 확인하도록 갱신했다. CPP21 주기·CPP21 제어·CPP18 이동의 전체 바이트 대조도 유지됐다. E1668 실제 TCP2peer의 Ready→Start→EndParticipant와25개 이벤트·265/142BYTE는 현재 CPP와 정확히 같아 이 정리 호출 사슬을 다시 검증했다. 최종 lint와 E1665~1668 고정본 Electron **614/614**(436.416초), 실패·취소·미실행0을 통과했다. 동일 전체 실행은 단위별 횟수로 합산하지 않는다.

Git 제외 근거는 `elecpj/out/e1666-focused.log`·`e1666-integration.log`다. 원문 CPP는 동기 완료를 전제하므로 Node의 실제 비동기 장치에 맞춘 호출/수명 보완이며 새 게임 규칙이 아니다. 최종 서버 owner·실제 앱 LAN 전투는 후속이다.
