# E2981 종료 지연(EL-5-01) 재감사 — 2026-12-23 실제 창 종료 기록 집계와 배포본 재측정

## 결론

EL-5-01은 **열어 둔다**(완료 기준: 새 지연의 원인 구분. 이번에도 지연이 재현되지 않았고 미재현만으로 닫지 않는다). 대신 원인 후보를 줄였다.

## 근거

- **오늘 개발 실행 종료 47회:** `smoke-lan-battle-start.mjs`(MOD·재접속·인수·불일치 사례)·`smoke-lan-cross.mjs`의 `quitMs`는 모두 109~310ms, 종료 코드 0(`extracted/lan-mod-*`, `cross-*`). 메타 도구(`smoke-meta-cpp-cross.mjs`)의 개발·배포 종료도 108~154ms(E2965·E2968).
- **배포본 대기실 재측정(E1762와 같은 도구·시나리오):** 새 Windows x64 배포 폴더(`extracted/elecpj-2981-pkg`)로 `NETSTORM_LAN_EXECUTABLE=… node elecpj/tools/smoke-multiplayer-lobby.mjs`를 3회 — Host/Peer 종료 253/271, 269/232, 180/223ms, 모두 정상(`extracted/el501-lobby-pkg-1~3`). E1762의 배포 Peer 20,001.53ms는 재현되지 않았다.
- **고정 타이머 확인:** 20,001ms가 고정 제한처럼 보여 찾아봤으나, 당시 도구(`7bcdbe295`의 `smoke-multiplayer-lobby.mjs`)의 종료 대기는 30초 제한뿐이고, 현재 Electron main(`elecpj/main/*.js`)에도 20초 타이머가 없다(main의 `setTimeout`은 소켓 500ms 하나). LAN 이름 조회(800ms 제한, E2741 취소 보장)는 E1762 뒤에 생겼다. Electron 버전은 그때와 같다(45.5.0).
- 따라서 남은 후보는 당시 제품 쪽 종료 순서(그 뒤 MOD 종료·Session·소켓 반납이 여러 차례 정리됨, E1887·E1894·E1896·E2741 등) 또는 OS·Chromium 쪽 일회성 요인이다. 다음에 지연이 다시 보이면 `quitMs`와 함께 `windowAtTimeout`·`exitAfterDisconnect`(도구가 이미 기록)와 그 시점 main 프로세스의 핸들·스레드를 남겨 구분한다.

## 정기 웹 Node26 전체 회귀 (E2982)

E2976·E2978·E2979·E2981의 4개 비회귀 단위로 도래했다. 소스 `4f3e78cae`(20261223-70)에서 실행: 웹 전체 7,534/7,534(E2979 시험 1건 추가), 실패·취소·skip·todo 0, 228초.
