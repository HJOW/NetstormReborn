# dotnetpj 2.487 · webpj/elecpj E3038 — 2026-12-27 난이도 정책 반영

작업 PC HJOW-Athlon. AGENTS.md 11차 변경(`7e3c5b148`)과 [공통 계약](difficulty-contract-20261221.md)을 따른다.

## 바뀐 규칙

| 난이도 | 플레이어·동맹 시작 SP | 동맹 AI 전략 | 적 채취 목표 |
| --- | --- | --- | --- |
| 아주 쉬움 | +2000 | 개선 AI | 그대로(1/2, 최소 1) |
| 쉬움 | +1000 | 기존 | 그대로(2/3, 최소 1) |
| 보통·어려움 | 그대로 | 기존 | 그대로(어려움 +1) |
| 아주 어려움 | 그대로 | 기존 | **+2**(전에는 +1) |

- 플레이어와 동맹은 스커미시에서도 **메인 옵션 난이도**를 쓴다. 적은 스커미시에서 자기 난이도를 쓴다.
- 데모·편집·Test Battle·LAN/메타에는 적용하지 않는다. 잠긴 아주 쉬움은 보통이다.
- **튜토리얼 1~6의 플레이어 가산은 뺐다.** 튜토리얼 1은 보유 SP가 200·600을 넘으면 다음 단계로 가므로 1,000을 더하면 채취 수업이 건너뛰어진다. 2026-12-27 사용자가 이 예외를 승인했다. cpppj는 CP1589에서 맞춘다.
- 시험용 시작 금액(`--test-start-sp`)은 가산하지 않는다.

## 코드

| 구분 | dotnetpj | webpj·elecpj(공유) |
| --- | --- | --- |
| 수치 | `AiDifficulty.FriendlyStartBonus`·`AddAllyDifficultyStartMoney`·`AddEnemyDifficultyCollector` | `ai-difficulty.js`의 `friendlyStartBonus`·`addAllyDifficultyMoney`·`addEnemyDifficultyResources` |
| 플레이어 | `ClientHostGame.AddNativeFriendlyStartMoney` | `raw-campaign-mission-start-bindings.js`의 `setSp` |
| 동맹 자금 | `HostSession.ApplyEnemyDifficultyBonuses`·`AllyDifficulty` | 같은 파일의 `createAi`, `RawCampaignSession.friendlyMissionDifficulty` |
| 동맹 전략 | `AiImprovedStrategy.SelectAiPolicy`, `HostSession.AiPolicyFor` | `selectAiPolicy`, `aiPolicyFor`, `ai.friendlyDifficulty` |

## 확인한 것

- dotnetpj: Core 난이도·전략 46건, Client 미션 전환·난이도·AI 생성·스커미시 164건 통과. 메뉴로 시작한 1-1과 동맹이 있는 스커미시의 값을 실제 게임 객체에서 읽는다.
- dotnetpj 실제 창(1-1, 한국어): 보통 3000, 쉬움 4000, 아주 쉬움 5000, 잠긴 아주 쉬움 3000.
- webpj: 난이도·전략·미션 시작·Session 적재 시험 통과. 적재 시험 1건의 기대값(쉬움 1200)은 2200으로 바꿨다.
- elecpj 실제 창 `elecpj/tools/smoke-difficulty-start.mjs`: 다섯 난이도 × (1-1, 동맹·적이 하나씩인 스커미시).

| 난이도 | 1-1 플레이어 / 적 채취 | 스커미시 플레이어·동맹 / 적 | 동맹 전략 |
| --- | --- | --- | --- |
| 아주 쉬움 | 5000 / 1 | 7000 / 5000 | improved |
| 쉬움 | 4000 / 1 | 6000 / 5000 | legacy |
| 보통 | 3000 / 1 | 5000 / 5000 | legacy |
| 어려움 | 3000 / 2 | 5000 / 5000 | legacy |
| 아주 어려움 | 3000 / 3 | 5000 / 5000 | legacy |

## 확인하지 않은 것

- 새 배포 ZIP(두 판본 모두), 정기 전체 회귀, 전투 체감과 개선 AI 동맹의 실제 전투 전개.
- elecpj 묶음(`app/dist`)은 Git에 넣지 않는다. 실행 전에 `npm run build`가 필요하다.
