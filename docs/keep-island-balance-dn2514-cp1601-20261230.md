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

## cpppj 1601

| 파일(`cpppj/src`) | 내용 |
| --- | --- |
| `client/KeepIslandStages`, `client/KeepIslandWaves` | 새 값 읽기, 난이도별 머리말, 웨이브 HP 식 |
| `client/KeepIslandUpgrades` | Arc Spire 대상, `ArcLink`, `Invested` |
| `o/RawArcSpire` | 선택 장치 `link`. 없으면 원본 계산 그대로다 |
| `client/RawSurfaceAttack.cpp`, `client/RawCampaignSession.cpp` | 위 장치의 두 연결 지점. 화면 없는 시험은 세션 쪽, 실제 게임은 장기 저장소 쪽을 쓴다 |
| `o/SquidReward` | 선택 장치 `invested` |
| `client/UberGump.cpp` | 시작할 때와 다시 시작할 때마다 난이도를 새로 읽는다 |

다시 시작해도 처음 난이도가 남던 결함이 cpppj에도 있었고 함께 고쳤다.

| 확인 | 결과 |
| --- | --- |
| 기본 전체 시험 | 5,626/5,626·실패 0 |
| 새 시험 | ㄱ자로 이은 세 기의 방향별 피해(5레벨과 3레벨은 110%, 5레벨과 10레벨은 120%), 10레벨까지 들어간 돈, HP와 들어간 돈에 따른 환불액과 간헐천에 쌓이는 값 |
| 다시 시작(배포 ZIP) | 보통 2000·첫 적 HP 50, 어려움 1500·63, 쉬움 2500·40 |
| 일반 실행(실제 시계) | 시작 자금 2000, 메뉴 "업그레이드 비용 800"·"회수 이득 200", 피해 45·45·47 |
| 메뉴의 회수를 실제로 누름(배포 ZIP) | 50, 640, 진행 중 100. dotnetpj와 같다 |

배포 ZIP은 `dist/netstorm-cpppj-1601-win-x64.zip`이다(2,220항목, 247MB).

## 옛 자료 값 정리

네 판본이 모두 새 이름을 읽으므로 `stages.json`에서 `startMoney`와 `upgrade.excluded`를 지웠다. 자료 안내, 검사기와 그 시험, 웹의 제외 목록 처리, webpj 자료 사본과 webpj·elecpj 번들을 함께 갱신했다. 전체는 webpj 7,671건, elecpj 4,165건, 실패 0이다.

## 사용자 결정과 남은 것

- 붉은 다리에는 지금처럼 플레이어의 다리를 이을 수 없다(CM-KYIS-17, 2026-12-30 사용자 결정).
- 난이도 체감은 사용자가 플레이해 본다. 후반 난이도는 `stages.json`의 `hpPerWaveLate`로 조절한다.
- webpj 배포 ZIP은 새로 만들지 않았다. elecpj 배포 ZIP 네 개는 이 조정을 넣어 만든다(사용자 요청).

## dotnetpj 2.515 웨이브 표시와 전체 회귀 (2026-12-31)

유닛의 오른쪽 클릭 메뉴를 열면 웨이브 표시가 사라졌다(DN-KYIS-16). 열린 메뉴의 수를 보던 조건을 cpppj처럼 지식 창과 도움말만 보게 바꿨다.

| 상태 | cpppj 1601 | dotnetpj 2.515 |
| --- | --- | --- |
| 열린 창 없음, 유닛 메뉴 | 보임 | 보임(글자 화소 수까지 같다) |
| 게임 메뉴, 지식 창 | 사라짐 | 사라짐 |

정기 전체 회귀는 **11,817건 실패 0**이다(Core 4,979, Client 6,405, Assets 418, Upscale 15). 소리 장치를 쓰는 2건은 평소처럼 실행하지 않았다. 사용자 저장 폴더는 전후가 같다. 한 번 빌드한 뒤 Client와 나머지를 동시에 돌려 약 9분 걸렸다.

배포 ZIP은 `dist/netstorm-dotnetpj-2.515-win-x64.zip`이고, 풀어서 웨이브 표시와 회수 금액을 확인했다.

확인하면서 본 다른 차이: 스테이지를 시작할 때의 화면 위치가 다르다. 1280×720에서 신전의 가운데가 cpppj는 (700, 395), dotnetpj는 (576, 308) 부근이다. 2.516에서 고쳤다(아래).

## dotnetpj 2.516 시작 화면의 위치 (2026-12-31)

cpppj(`CameraHome::CenterOn`)는 객체의 오른쪽 아래 좌표에서 크기를 모두 뺀 자리를 화면 가운데로 삼는데, dotnetpj는 빼지 않아 신전 크기(8×8칸)만큼인 128×88화소가 어긋났다. 같은 계산으로 고쳤다(DN-KYIS-17).

| 스테이지·해상도 | 시작 카메라(두 판본 같음) |
| --- | --- |
| 1, 1280×720 | 1408, 1400 |
| 3, 1024×768 | 1584, 1398 |
| 6, 1280×1024 | 1456, 1270 |

관련 시험 93건 실패 0. 배포 ZIP은 사용자 결정으로 만들지 않았다. `dist/`의 최신은 2.515이며 이 수정이 들어 있지 않다.
