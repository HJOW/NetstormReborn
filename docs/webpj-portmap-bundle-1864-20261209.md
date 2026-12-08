# E1864 선행 교정 — 웹 대응표 공유 모듈 등록·번들 갱신

2026-12-09. 2026-12-09 정리 재검사에서 발견한 선행 교정(LEFT_JOBS.webpj.md 다음 작업 1-1) 중 대응표·번들을 닫았다. 직전 단위는 [E1863 읽기 판정 ClientLanRecovery](docs/elecpj-client-lan-recovery-1863-20261209.md)다.

## 배경

- E1857이 웹 공용 `webpj/www/core/raw-saved-state-write.js`를 신설(E1780 writer 3종을 한 글자도 바꾸지 않고 웹 공용으로 이동, elecpj 사본은 재내보내기 유지)하면서 웹 대응표·번들 절차(0.5절 2·6)를 빠뜨렸다.
- 증상: `node webpj/tools/port-map.mjs` 오류1(`대응도 웹 전용 표시도 없는 웹 모듈: www/core/raw-saved-state-write.js`), `webpj/tests/port-map.test.mjs` 2건 실패, `webpj/tests/bundle-fresh.test.mjs` 실패(커밋 번들 E1847 판, 소스 빌드 6,072,347바이트). 웹 lint는 통과.

## 구현

- `webpj/PORT_MAP.tsv` — `cpppj/src/o/RawSavedStateWrite.cpp` 행(`exclude-mp`, base `97c6d36c`, status `-`)의 web 칸에 `www/core/raw-saved-state-write.js` 등록. 메모에 `WB04-E1857` 신설 경위(웹 공용 이동, elecpj 재내보내기 유지, 웹 `pollReconnectSave` 부모로 사용, 실제 파일 쓰기는 미사용)와 `WB04-E1864` 등록 기록 추가. 분류·base·status는 유지(웹 제외 경계 유지, Electron EL-9f 반영 대상은 그대로).
  - 근거: 웹 `raw-campaign-session-login-front.js:13`이 `pollSavedStateWrite`만 import하며, `writeSavedState`의 실제 파일 쓰기는 웹 단독(미션) 경로에서 호출되지 않는다(`#saveReconnect`는 미션·미확정 시 조기 반환, 비미션은 명시 오류). 공유 부모를 웹에 두는 구조는 E1857 결정 그대로 유지한다.
- `webpj/www/dist/netstorm.bundle.js` — `npm --prefix webpj run build`로 재생성(6,072,347바이트, 한도 9.9MB 통과) 후 커밋(Git 추적 번들).

## 검증

- `node webpj/tools/port-map.mjs` — 대응표 1,160행, 오류 0개, 분류 port 959/adapt 48/exclude-mp 73/exclude-edit 42/exclude-host 37/exclude-legacy 1, 상태 port 275/session 732/todo·partial 0. 기준선 뒤 변경·신규 파일 보고는 3.6절 예비 판정 그대로(판정 필요 9행, 대응표 밖 50파일).
- `node --test webpj/tests/port-map.test.mjs webpj/tests/bundle-fresh.test.mjs` — 8/8 통과.
- `npm --prefix webpj run lint` — 통과.
- 정기 전체 회귀 3종(Electron E1850 후속, 웹 Node26 E1851 후속, 웹 Node22 E1855 후속)은 다음 차수에서 순차 수행한다(0.5절 주기 밀림 유지). 전체 회귀 중에는 번들을 다시 빌드하지 않는다.
- 게임 창 실행은 없다.

## 다음 단위

E1865 Electron 전체 회귀 → E1866 웹 Node26 전체 회귀 → E1867 웹 Node22 전체 회귀 뒤 EL-9e2c3 checkpoint 거래·EL-9e3b 실제 재접속으로 진행한다.
