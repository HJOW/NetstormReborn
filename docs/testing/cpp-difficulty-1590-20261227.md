# CP1590 — 난이도 정책 최종 관문·판본 전달

2026-12-27 HJOW-Athlon. 마지막 디컴파일 PC도 같고 원문 변경·재디컴파일는 없다.

## 진행 중

- CP-DIFF-4~7은 CP1586~1589로 로컬 커밋했다. [공통 계약](../difficulty-contract-20261221.md)과 [실제 경로](cpp-difficulty-1589-20261227.md)를 따른다.
- **CP-DIFF-9 구현 완료:** 사용자의 튜토리얼 제외 결정은 보유 자금 정책으로 해석해 플레이어·동맹·적의 자금을 대본값으로 보존한다. 채취 수·주기·전략은 유지한다. 타 판본 DN2.488·WB/EL E3039와 같은 경계이며 최종 CPP 연결과 6개 튜토리얼×5단계 자금을 포함한 실제 Session 집중 32/32가 통과했다.
- 첫 전체 실행(8/20)은 5,574/5,574·실패 0·369.03초였다. 이 실행은 튜토리얼 AI 지갑 제외를 연결하기 전이다. 이후 최종 코드 전체 검사는 9/20부터 수행한다.
- 기본 전체 회귀와 CM-BSOD-1의 남은 연속 관찰을 함께 진행한다. 보호 설정/서비스를 변경하지 않는다. 실행 전후 [조사 기록](windows-bsod-options-disk-20261227.md)에 저장하고 원시는 `extracted/cp1590-observation/`에 둔다.
- ZIP·압축 해제본·다른 판본 후속은 검증 뒤 결과를 덧붙인다.

## 대응 파일

| CPP | DN | WB/EL 공유 |
| --- | --- | --- |
| `o/AiDifficulty.cpp` | `Netstorm.Core/Original/AiDifficulty.cs` | `core/ai-difficulty.js` |
| `o/AiImprovedStrategy.cpp` | `Netstorm.Core/Original/AiImprovedStrategy.cs` | `core/ai-improved-strategy.js` |
| `client/RawCampaignMissionStartBindings.cpp` | `HostSession.AiBrains.cs`, `ClientHostGame.Difficulty.cs` | `core/raw-campaign-mission-start-bindings.js` |
| `RawCampaignSession::FriendlyMissionDifficulty`, `AiPolicyFor` | `HostSession.AllyDifficultyFor`, `HostSession.AiPolicyFor` | `RawCampaignSession.friendlyMissionDifficulty`, `aiPolicyFor` |
| `CampaignClientServices.cpp` | `ClientHostGame.cs` | `core/campaign-client-services.js`, `netstorm.js` |

CPP를 작업하면서 DN/WB/EL 제품 소스·기존 대응표의 기준 커밋은 수정하지 않았다. 각 판본의 새 구현과 기존 표는 이 대응 관계로 대조하고 다음 배포/대응표 후속을 해당 인계에 등록한다. 현재 병행 세션의 미커밋 변경을 CPP의 검증 완료로 세지 않는다.

자연 완주·체감·물리 환경·사용자 직접 확인 검사는 남긴다. 사제 포획/희생·특정 적 공격·승리가 필요한 다른 스테이지를 실행하지 않았다.
