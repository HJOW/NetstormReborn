# webpj·elecpj E3064 — 개선 AI의 사제가 위험한 채집·건설을 피하고 신전 곁에 머문다 (2026-12-29)

작업 PC HJOW-Athlon. [LEFT_JOBS.webpj.md](../LEFT_JOBS.webpj.md)의 WB-AISAFE-1과 EL-AISAFE-1이다. [cpppj 1592](cpp-canon-1592-20261229.md)를 옮겼고 규칙과 수치는 [공통 계약](ai-priest-safety-contract-20261229.md)이 기준이다.

## 바뀐 것

- `webpj/www/core/ai-priest-safety.js`: 위험도 계산과 판단기. cpppj 헤더의 수치와 이름·순서·값을 대조하는 시험이 있다.
- `webpj/www/core/raw-campaign-session-ai-priest-safety.js`: 실제 Session의 사제·이동·경로에 연결한다.
- 이식 대응표에 위 두 모듈과, E3063에서 빠뜨린 `www/platform/agent-view.js`를 등록했다.

## 확인

| 확인 | 결과 |
| --- | --- |
| 단위 시험과 AI 관련 시험, 번들·대응표 검사 | 497건 통과 |
| 실제 Session 시험 | 기존 전략은 적 시설 옆으로 가고 개선 전략은 가지 않는다. 100초 동안 사거리에 들어가지 않고 신전 곁에 있었다. 위험이 없으면 짓고 5초 안에 신전으로 향한다 |
| 브라우저 1-5(`webpj/e2e/ai-priest-safety.spec.js`) | 두 진영의 사제가 건설하러 나갔다가 신전 곁으로 돌아온다. 오류 없음 |
| elecpj 실제 창(`elecpj/tools/smoke-difficulty-start.mjs`) | 다섯 난이도의 1-1·스커미시·튜토리얼에서 개선 AI에만 판단이 붙는다. 나머지 난이도 확인도 통과 |
| 편집 전투·LAN | 기존 AI로 남는 규칙은 바꾸지 않았고 기존 시험이 통과한다 |
| 번들 | 하나, 6,279,063바이트 |

## 보지 않은 것

- 사람이 직접 하는 플레이 체감.
- 새 배포판과 전체 회귀는 21차 캠페인 조정(WB-KYIS-08) 뒤에 한다.
