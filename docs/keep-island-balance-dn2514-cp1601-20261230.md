# Twisted Tide 추가 조정 — dotnetpj 2.514, cpppj 1601 (2026-12-30)

규칙은 [공통 계약 3.2절](keep-your-island-sacred-contract-20261229.md#balance-3), 본보기는 [webpj·elecpj E3080](keep-island-balance-e3080-20261230.md)이다. 난이도별 시작 자금, Arc Spire 업그레이드, 6번째 웨이브부터의 난이도 심화, 업그레이드 비용을 넣은 회수 금액의 네 가지다.

## dotnetpj 2.514

| 파일 | 내용 |
| --- | --- |
| `Mission/KeepIslandStages.cs` | `difficultyMoney`·`hpPerWaveLate`·`upgrade.linearDamage`를 읽는다. 대본의 머리말은 읽을 때마다 그때의 난이도로 만든다 |
| `Mission/KeepIslandUpgrades.cs` | Arc Spire를 대상에 넣고, 두 스파이어의 배율(`ArcLink`)과 들어간 돈(`Invested`)을 알려 준다 |
| `Original/RawArcSpire.cs` | 선택 장치 `Link`. 이웃을 찾을 때마다 거리와 피해를 따로 정한다. 없으면 원본 계산 그대로다 |
| `Original/RawSurfaceStorage.Attack.cs` | 위 장치의 연결 지점. dotnetpj는 전류를 내는 곳이 이 한 군데다 |
| `Original/RawSquidReward.cs` | 선택 장치 `Invested`. 회수 금액과 간헐천에 쌓이는 자원에 쓴다 |
| `Host/HostSession.KeepIsland.cs`, `ClientHostGame.KeepIsland.cs` | 연결과 해제, 다시 시작할 때 난이도 갱신 |

**다시 시작해도 처음 난이도가 남던 결함이 여기에도 있었다.** 적 HP가 처음 난이도 그대로였다. 시작 자금과 함께 고쳤다.

| 확인 | 결과 |
| --- | --- |
| 관련 시험 | Core 75건(전류·배율·보상·저장소), Client 21차 18건, 실패 0. 전체 회귀는 하지 않았다 |
| 다시 시작(배포 ZIP, `dn_keep_island_restart.py`) | 보통 2000·첫 적 HP 50, 어려움으로 바꾸고 다시 시작하면 1500·63, 쉬움은 2500·40 |
| 업그레이드 도구(`dn_keep_island_upgrade.py`) | Arc Spire 메뉴 행, 피해 45 → 45(한쪽만 2레벨) → 47(둘 다 2레벨), 회수 200 → 400, 진행 중에는 200 그대로. 다른 네 유닛의 10레벨 회수 금액도 25% |
| 일반 실행(배포 ZIP, 실제 시계) | 시작 자금 2000, 메뉴 "업그레이드 비용 800"·"회수 이득 200", 피해 45·45·47 |
| 메뉴의 회수를 실제로 누름(배포 ZIP) | 1레벨 아처 50, 3레벨 Arc Spire 640, 2레벨 아처를 3레벨로 올리는 중 100 |

배포 ZIP은 `dist/netstorm-dotnetpj-2.514-win-x64.zip`이다.
