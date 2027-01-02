# threepj

Netstorm을 3D로 다시 만드는 프로젝트다. 지금은 캠페인 1-1 지도를 3D 모델로 보여 주는 **샘플** 단계이며 게임은 아직 진행되지 않는다. 계획은 [docs/plan-20270102.md](docs/plan-20270102.md), 남은 작업은 [LEFT_JOBS.threepj.md](../LEFT_JOBS.threepj.md)에 있다.

![플레이어 섬](docs/images/sample-player-island.jpg)

![적 섬과 다리](docs/images/sample-enemy-island.jpg)

![훨리베이스와 썬 캐논](docs/images/sample-whirlibase.jpg)

## 실행

.NET 10 SDK와 Vulkan을 지원하는 그래픽 드라이버가 필요하다. 저장소 최상위 폴더에서 실행한다.

```powershell
dotnet run --project threepj/src/Netstorm.Three.Game -c Release
```

| 조작 | 동작 |
| --- | --- |
| 휠 단추를 누른 채 끌기 | 보는 방향 바꾸기 |
| 휠 돌리기 | 카메라 높이 바꾸기 |
| 방향키, WASD, 창 가장자리 | 이동 |
| 왼쪽 단추 | 선택(창 제목에 이름 표시) |
| 사제나 골렘을 고른 뒤 오른쪽 단추 | 그 자리로 걷기 |
| 사제를 고른 뒤 P | 기도 동작 |
| Esc | 종료 |

화면을 파일로 남길 때는 `--screenshot 파일.png --view x,z,높이,방향,각도 --frames 수`를 쓴다. 전체 옵션은 [SampleOptions.cs](src/Netstorm.Three.Game/SampleOptions.cs)에 있다.

## 구성

| 경로 | 내용 |
| --- | --- |
| `src/Netstorm.Three.Scene` | 지도·지형·모델·카메라 계산(그래픽 장치 없이 시험 가능) |
| `src/Netstorm.Three.Game` | 창·입력·그리기(MonoGame Vulkan) |
| `tests/Netstorm.Three.Tests` | 시험. `dotnet run --project threepj/tests/Netstorm.Three.Tests -c Release` |
| `assets/models` | 게임용 GLB. 출처와 글 설명은 `assets/models.json` |
| `assets/reference` | 모델을 만들 때 쓴 참고 그림(Meshy 생성) |
| `tools/pack_models.py` | Meshy 원본 GLB를 게임용으로 줄이는 도구 |

## 샘플의 범위

- **원본 1-1에 있는 것(배치 그대로):** 사제, 썬 디스크 발사기, 스톤 타워, 윈드 제네레이터, 레인 신전, 윈드 신전, 거주 구역, 간헐천, 다리. 임시 모형은 없다.
- **1-1에서 플레이어가 만들 수 있는 것(플레이어 섬에 시범으로 놓음):** 썬 캐논, 훨리베이스와 훨리기그, 레인 제네레이터, 골렘.
- **1-1에 없어 시범으로 놓은 것:** 썬더 신전, 제단, 네 가지 워크샾, 썬더 캐논, 아이스 타워, 썬더 제네레이터, 썬 바리케이트, 폭풍 수정. 섬 동쪽 끝의 짧은 다리는 강화된 상태, 금 간 상태, 부러진 끝을 보여 준다.
- 썬 캐논의 조준, 훨리베이스가 열리고 훨리기그가 한 바퀴 도는 모습은 시각으로 정한 시범 동작이며 게임 규칙이 아니다.
- 간헐천 물줄기, 레인 신전의 수면, 썬더 워크샾의 뜰 바닥은 모델이 아니라 계산으로 만든다.
