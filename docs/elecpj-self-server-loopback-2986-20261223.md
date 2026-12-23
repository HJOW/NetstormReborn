# E2986 자기 서버 루프백 접속(EL-CP1547-1)

2026-12-23, 작업 PC HJOW-Athlon.

## 바꾼 것

cpppj CP1547(`670a4501c`)은 `MetaConnectionRuntime.cpp` State38(자기 서버 로그인)에서 로컬 주소 문자열 대신 `127.0.0.1`로 접속하게 고쳤다.
다중 어댑터 PC에서 hostname의 첫 주소와 R이 듣는 LAN 주소가 달라 자기 로그인 요청이 응답 없이 멈추던 문제다(CP-UDPREUSE-3).

- `elecpj/src/network/local-server-connection-state.js`: 38분기가 `localServerPeerAddress(address)`로 만든 주소 대신 `SELF_SERVER_ADDRESS`(`127.0.0.1`)로 `connect`한다.
  로컬 주소 조회와 family 0 실패 분기(`Root Server login failure.` → 요청 20)는 원문 순서대로 남겼다. 쓰지 않게 된 `localServerPeerAddress` 가져오기는 뺐다.
- `elecpj/tests/local-server-connection-state.test.mjs`: 예전 "SPX family면 connect 전에 예외" 기대는 CPP1547에서 주소 변환이 빠져 더는 맞지 않는다. family 2·6 모두 루프백 접속과 즉시 26/+34 쓰기를 확인하도록 바꿨다. CPP 관측 fixture 대조 시험은 그대로 통과한다.
- Electron 대응표 `MetaConnectionRuntime.cpp` 행: base `670a4501c`, 메모 추가(상태 partial 유지 — 다른 잔여는 이 행의 기존 메모를 따른다).

## 확인

- `node --test tests/meta-connection-runtime.test.mjs tests/port-map.test.mjs tests/local-server-connection-state.test.mjs`: 34/34.
- 실제 창(개발 실행, 번들 재빌드 뒤): `CROSS_CASE=elec-server-first CROSS_LANGUAGE=1 node elecpj/tools/smoke-meta-cpp-cross.mjs extracted/el-cp1547-1` 통과.
  elecpj State `6,19,34,35,37,38,26,27,28,29,33`(검색 실패 → 내장 서버 → 자기 로그인 → 메타), CPP `… 34,35,36,26,27,28,29,33`(elecpj 서버 발견 → 메타), TCP 양끝 일치, 포트 남김 0.
- 이 PC는 단일 어댑터라 다중 어댑터 멈춤 자체는 재현하지 않았다. 동작 근거는 CPP1547 기록([cpp-local-self-connect-1547](testing/cpp-local-self-connect-1547-20261223.md))과 같은 접속 주소다.
