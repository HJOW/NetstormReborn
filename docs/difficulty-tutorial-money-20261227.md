# 튜토리얼의 난이도별 보유 자금 제외 (DN 2.488 · WB/EL E3039, 2026-12-27)

사용자 결정: 난이도 정책 가운데 **보유 자금 가산은 튜토리얼(Early Missions)에서 제외한다.**

- 대상: `Tutorial1`~`Tutorial6`. 원본 메뉴의 Early Missions 여섯 편이다.
- 제외하는 값: 플레이어(+1000/+2000), 동맹 AI(+1000/+2000), 적 AI(+1000/+2000)의 시작 자금.
  - 플레이어는 2.487·E3038에서 이미 뺐다. 이번 단위에서 동맹 AI와 적 AI도 뺐다.
- 그대로 두는 값: 행동 주기, 채취 유닛 수, 간헐천 최대량, 개선 AI 선택. 보유 자금이 아니다.

## 코드

- dotnetpj: `HostSession.DifficultyStartMoney`를 `ClientHostGame`이 미션 이름으로 정한다.
- webpj·elecpj: `raw-campaign-mission-start-bindings.js`의 `createAi`, `addEnemyDifficultyResources`의 `money` 인자.

## 확인

- DN: 개선 AI·난이도·미션 전환 143건 통과. 튜토리얼에서 동맹·적의 자금만 0이고 전략은 유지된다.
- WB: 난이도·미션 시작·서비스 집중 시험과 eslint 통과, 번들 6.23MB.
- 확인하지 않은 것: 튜토리얼에 들어간 실제 창에서 AI 자금을 읽는 확인, 새 배포 ZIP.
- cpppj: 다른 작업에서 CP1589로 진행 중이다. 플레이어뿐 아니라 동맹·적 AI의 시작 자금도 빼야 한다.
