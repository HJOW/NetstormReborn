# threepj

Netstorm을 3D로 다시 만드는 프로젝트다. **캠페인 1-1을 3D 화면에서 처음부터 끝까지 진행할 수 있다.** 계획은 [docs/plan-20270102.md](docs/plan-20270102.md), 남은 작업은 [LEFT_JOBS.threepj.md](../LEFT_JOBS.threepj.md)에 있다.

![1-1 전투](docs/images/play-battle.jpg)

![훨리베이스와 썬 캐논](docs/images/play-whirligig.jpg)

![선택한 유닛의 사거리](docs/images/play-select.jpg)

## 실행

.NET 10 SDK, CMake 4.2 이상, Visual Studio 2026(Insiders 포함) 또는 Build Tools 2026의 C++ 도구, Vulkan 1.1을 지원하는 그래픽 드라이버가 필요하다. CMake가 PATH에 없으면 Visual Studio에 든 것을 쓴다. 저장소 최상위 폴더에서 실행한다.

```powershell
dotnet run --project threepj/src/Netstorm.Game -c Release
```

1-1을 바로 열려면 끝에 `-- --mission TheWarBegins`를 붙인다.

| 조작 | 동작 |
| --- | --- |
| 휠 단추를 누른 채 끌기 | 보는 방향 바꾸기 |
| 휠 돌리기 | 카메라 높이 바꾸기 |
| 방향키, Alt, 전체화면 가장자리, 미니맵 | 이동. 방향키는 보는 방향을 기준으로 움직인다 |
| 그 밖 | 2D 판본과 같다(왼쪽 단추 선택·이동·놓기, 오른쪽 단추 메뉴·조각 돌리기, Esc 메뉴) |

설정과 진행 상황은 `%USERPROFILE%\Saved Games\Netstorm3D`에 저장하며 2D 판본과 섞이지 않는다.

## 다른 서브프로젝트와의 관계

**threepj는 dotnetpj를 참조하지 않는 독립 프로젝트다.** 게임 규칙·AI·메뉴·입력·소리 코드는 2027-01-02에 dotnetpj 소스(커밋 `f60371f96` 기준)를 복사해 시작했다. 이후 dotnetpj의 수정은 자동으로 들어오지 않으므로 필요한 것을 골라 옮긴다. 두 쪽의 차이는 다음으로 본다.

```powershell
git diff --no-index --stat dotnetpj/src threepj/src
```

게임 자료(`assets/game-data`), 글꼴, 그리고 cpppj의 번역·영상·모드 자료와 제삼자 라이브러리(`cpppj/assets`, `cpppj/third_party`, `cpppj/src/platform`)는 저장소의 것을 함께 쓴다.

## 구성

| 경로 | 내용 |
| --- | --- |
| `src/Netstorm.Assets`, `Netstorm.Core`, `Netstorm.Net`, `Netstorm.Client` | 게임 자료, 규칙과 AI, 통신, 메뉴와 세션 |
| `src/Netstorm.Three.Scene` | 지형·모델·자세·카메라 계산(그래픽 장치 없이 시험 가능) |
| `src/Netstorm.Game` | 실행 파일(`Netstorm3D.exe`). 창·입력·소리는 MonoGame, 화면 출력은 Vulkan(`Vortice.Vulkan`) |
| `src/Netstorm.Game/VulkanScreenPresenter.Scene*.cs` | 3D 그리기(그림자, 4배 안티에일리어싱, 깊이·움직임 출력, 2D 메뉴 덮기) |
| `src/Netstorm.Game/WorldView3D*.cs` | 월드의 현재 상태를 3D 장면으로 옮기고 클릭을 판정한다 |
| `tests/Netstorm.Three.Tests` | 시험. `dotnet test threepj/tests/Netstorm.Three.Tests -c Release` |
| `assets/models` | 게임용 GLB. 출처와 글 설명은 `assets/models.json` |
| `assets/reference` | 모델을 만들 때 쓴 참고 그림(Meshy 생성) |
| `tools/pack_models.py` | Meshy 원본 GLB를 게임용으로 줄이는 도구 |

## 2D 판본과 다른 점

- 사정거리와 방어는 x, y로만 판정한다. 유닛의 그림 높이를 방어 범위에 넣는 원본 규칙은 뺐다. 그래서 다른 판본과는 LAN 대전을 할 수 없다.
- 모델이 없는 유닛과 전투 효과는 원본 그림을 3D 공간에 세워 보여 준다.
- 대전 준비 지도(메타맵)는 2D로 나온다.
- MCP 도구는 2D 판본과 같고, 카메라를 돌리는 `netstorm_camera`가 더 있다.
