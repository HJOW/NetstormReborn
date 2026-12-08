# E1867 웹 Node22 전체 회귀 — 7188/7188

2026-12-09, HJOW-Athlon. 정기 전체 회귀 차수(웹 Node22 E1867, v22.23.3)를 수행했다. E1866 웹 Node26 정기 이후의 동일 버전 교차 확인이다. 직전 단위는 [E1866 웹 Node26 전체 회귀](docs/webpj-full-regression-1866-20261209.md)다.

## 범위

- 코드 변경은 없다.
- 전체 회귀 중에는 번들을 다시 빌드하지 않았다.

## 검증

- `& "C:\Program Files\nodejs22\node.exe" --test "webpj/tests/*.test.mjs"` 7188/7188, 실패·취소·미실행·todo 0 (약 482초, Node v22.23.3).
- E1866(Node26) 7188과 동일하며, 버전별 차이는 없다.
- 게임 창 실행은 없다.

## 다음 단위

선행 교정이 닫혔으므로 EL-9e2c3 checkpoint 거래(b Client 복구 owner → c 저장 hooks → d 삭제 거래)·EL-9e3b 실제 재접속으로 진행한다.
