# CP1590 — 난이도 정책 최종 관문·판본 전달

2026-12-27 HJOW-Athlon. 마지막 디컴파일 PC도 같고 원문 변경·재디컴파일는 없다.

## 완료한 제품·배포 관문

- CP-DIFF-4~7은 CP1586~1589로 로컬 커밋했다. [공통 계약](../difficulty-contract-20261221.md)과 [실제 경로](cpp-difficulty-1589-20261227.md)를 따른다.
- **CP-DIFF-9 구현 완료:** 사용자의 튜토리얼 제외 결정은 보유 자금 정책으로 해석해 플레이어·동맹·적의 자금을 대본값으로 보존한다. 채취 수·주기·전략은 유지한다. 타 판본 DN2.488·WB/EL E3039와 같은 경계이며 최종 CPP 연결과 6개 튜토리얼×5단계 자금을 포함한 실제 Session 집중 32/32가 통과했다.
- 첫 전체 실행(8/20)은 5,574/5,574·실패 0·369.03초였다. 이 실행은 튜토리얼 AI 지갑 제외를 연결하기 전이다. 이후 최종 코드 전체 검사는 9/20부터 수행한다.
- 기본 전체 회귀와 CM-BSOD-1 연속 관찰을 함께 수행했다. 보호 설정/서비스를 변경하지 않는다. 실행 전후 [조사 기록](windows-bsod-options-disk-20261227.md)에 저장하고 원시는 `extracted/cp1590-observation/`에 둔다.
- ZIP 생성·원천 전수·압축 해제 검사 통과: 2,114항목·209,435,270바이트, SHA-256 `5eba8bd07cb2716aba3c0ef7d78f5244a687cbfec47649273c285b1c48ba5d87`. 원본 폴더를 쓰지 않고 `assets/game-data`·저장소 편집 맵·동봉 영상으로 만들었다.
- 압축 해제본 실제 실행 10경로(일반 미션 5단계·혼합 스커미시 2조합·Tutorial6 보통/어려움/아주 어려움의 자금) 통과, QuickJS 자체 검사 6/6. 실행 뒤 설치 파일 2,114개가 ZIP과 모두 같다. [결과 JSON](cpp-difficulty-1590-results.json)
- **CP-DIFF-8 완료:** 최종 코드 전체 9/20은 5,574/5,574·실패 0·431.72초였다. 같은 최종 검사 실행 파일 SHA-256은 `24488d9959d5a19bd13b82d3e03a3f14a825e35ac0917f392ca7b31cc71ec778`이다.
- **CM-BSOD-1 추가 관찰 종료:** 사용자가 “10회 정도면 충분하니 건너뛰어줘”라고 정해 전체 11회·충돌 0에서 마감했다. 최종 코드 전체 9~11회는 각각 5,574/5,574·실패 0이며 같은 검사 실행 파일이다. 진행 중 12회차는 사용자 중단으로 완료/실패 어느 쪽에도 넣지 않았다. 관찰 프로세스와 그 자식만 종료했고 추가 반복을 예약하지 않았다.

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
