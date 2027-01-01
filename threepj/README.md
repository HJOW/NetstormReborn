# threepj

Netstorm을 3D로 다시 만드는 프로젝트다. 지금은 캠페인 1-1 지도와 모델 7종을 보여 주는 **샘플** 단계이며 게임은 아직 진행되지 않는다. 계획은 [docs/plan-20270102.md](docs/plan-20270102.md), 남은 작업은 [LEFT_JOBS.threepj.md](../LEFT_JOBS.threepj.md)에 있다.

![플레이어 섬](docs/images/sample-player-island.jpg)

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
| 사제를 고른 뒤 오른쪽 단추 | 그 자리로 걷기 |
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

- **모델 7종:** 썬 디스크 발사기, 사제, 썬더 캐논, 아이스 타워, 썬더 신전, 레인 워크샾, 제단.
- 발사기와 사제는 원본 1-1 배치 그대로다. 나머지 다섯 종은 1-1에 없어 플레이어 섬에 시범으로 놓았다.
- 간헐천, 레인 신전, 윈드 신전, 윈드 제네레이터, 스톤 타워, 거주 구역은 **임시 모형**이다.
