# 21차 캠페인 "Twisted Tide" 공통 자료

cpppj, dotnetpj, webpj, elecpj가 함께 쓰는 자료다. 규칙은 [공통 계약](../../docs/keep-your-island-sacred-contract-20261229.md)을 따른다. 고친 뒤에는 저장소 루트에서 검사기를 실행한다.

```powershell
python tools/keep_island_check.py
```

`--table`을 붙이면 웨이브별 적 HP 합계와 예상 수입 표가 나온다.

## 파일

| 파일 | 내용 |
| --- | --- |
| `stages.json` | 공통 규칙, 적 유닛, 강화 단계, 여섯 스테이지 |
| `endless.json` | 무한 모드 스테이지 하나(`KeepIsland7`). `stages.json`의 규칙·유닛·단계를 함께 쓴다 |
| `<언어>/KeepIsland.<언어>` | 캠페인 이름, 화면 문구, 스테이지 선택 창 |
| `<언어>/KeepIsland1~6.<언어>` | 스테이지 이름, 시작·승리·패배 창 |
| `<언어>/KeepIsland7.<언어>` | 무한 모드의 이름, 시작·패배 창. 승리 창은 없다 |

언어 파일은 기존 미션 대본과 같은 형식이다. 영어는 BOM 없는 UTF-8, 나머지는 UTF-8 BOM이다. 시작 자금이나 금지 유닛 같은 `[Header]` 값은 대본에 쓰지 않는다. 게임이 `stages.json`을 읽어 대본 앞에 붙인다.

## 좌표

월드는 256×256칸이다. 좌표는 `[가로 칸, 세로 칸]`이고 왼쪽 위가 0이다. 신전, 워크샾, 간헐천의 좌표는 그 물체가 차지하는 사각형의 **오른쪽 아래 칸**이다(신전과 워크샾 8×8, 썬 워크샾 7×8, 간헐천 3×3).

## `stages.json`

- **`rules`**: 난이도별 시작 자금(`difficultyMoney`: 아주 쉬움부터 아주 어려움까지), 처치 수입 비율(%), 웨이브마다 더하는 적 HP(`hpPerWave`: 첫 웨이브 기준 %, `hpPerWaveLate`: `after`번째 웨이브를 지난 뒤에 대신 더하는 `percent`), 적이 나오는 속도(`spawn`: `waves`의 시각에 곱하는 배율 `pace`, 같은 갈래에서 띄우는 최소 초 `minGap`, `restEvery`마리마다 더 쉬는 `restSeconds`초), 공중 적이 갈래의 시작점에서 좌우로 퍼지는 최대 칸 수(`spawn.airSpread`), 카운트다운(초), 난이도별 적 HP 배율(아주 쉬움부터 아주 어려움까지), 가격 변경, 생산 금지 유닛, 주문 허용 여부, 유닛 업그레이드(`upgrade`: 최대 레벨 `maxLevel`, HP·공격력이 레벨마다 복리로 느는 비율 `percent`, 가격이 복리로 느는 비율 `costPercent`, 사정거리·공급 범위에 더하는 비율 `rangePercent`와 그 증가가 멈추는 레벨 `rangeMaxLevel`, 걸리는 초 `seconds`, 공격력이 복리 대신 원래 값의 정해진 비율만 더해지는 유닛 `linearDamage`), 처음부터 올려 두는 워크샾 레벨(`workshopLevels`: 화면에 나오는 레벨), 적이 지나는 최상위 다리의 색(`bridgeLook`: 적의 겉모습과 같은 형식이며 크기와 흔들림은 쓰지 않는다).
- **`units`**: 적 유닛의 HP, 초당 이동 칸 수, 신전 피해, 가치. `kind`는 `ground`(경로를 따라감)나 `air`(신전으로 곧장 날아감)다. `attack`은 나중에 넣을 공격 기능의 자리이며 지금은 항상 `null`이다.
- **`tiers`**: 강화 단계. 앞의 네 값은 `units` 값에 곱한다. `look`은 화면에서 유닛을 일그러뜨리는 값이다. `tint`(색), `mix`(색을 섞는 비율), `scale`(크기), `stretch`(세로 늘임), `wobble`(좌우 흔들림, 화소).
- **`stages`**
  - `ratio`: 1스테이지 경로를 1로 본 길이 비율.
  - `hiddenRows`: 이 줄보다 위(번호가 작은 쪽)는 가려진 구역이다.
  - `island`: 영역 패턴 번호, 회전, 16칸 단위의 가로·세로 위치, 씨앗. 같은 값이면 세 게임에서 같은 섬이 나온다.
  - `temple`, `workshops`: 신전과 워크샾 4기의 위치.
  - `geysers`: `[가로, 세로, 매장량]`.
  - `paths`: 갈래마다 꼭짓점 목록. 첫 점은 적이 나오는 곳, 마지막 점은 신전 바로 앞이다. 이웃한 두 점은 가로나 세로로만 이어진다. 섬 지면이 아닌 칸에는 최상위 다리가 놓인다. `tools/keep_island_paths.py --write`가 다리 조각을 이은 모양으로 만든다.
  - `stubs`: 길 옆에 남는 다리 조각의 팔(칸 목록). 모양일 뿐 적은 지나지 않는다.
  - `waves`: 웨이브마다 적 묶음 목록. 묶음은 `delay`초 뒤에 시작해 `gap`초 간격으로 `count`마리를 `path`번 갈래에서 내보낸다. 공중 적은 그 갈래 시작점의 가로 위치에서 좌우 `airSpread`칸 안에 흩어져 나온다.

## `endless.json`

`stage`는 위 `stages`의 한 칸과 같은 모양이고 `endless`가 더 있다. (2027-01-01 CM-KYIS-19)

- `repeatFrom`: `waves`가 끝난 뒤 되풀이할 첫 웨이브 번호(1부터). 마지막 웨이브까지 되풀이한다.
- `hpPercent`: `waves`를 넘어선 뒤 웨이브마다 복리로 늘리는 적 HP(%).
- `hpLimit`: 적 하나의 HP 상한.

목록 대본의 실적과 무한 모드 문구는 `textPlayTime`, `textKills`, `textMoney`, `textReached`, `textBest`, `textWaveEndless`, `textEndless`, `textEndlessBest`다. 무한 모드 행은 대본의 `$Checked` 줄에 쓰지 않고 게임이 마지막 스테이지 아래에 넣는다.
