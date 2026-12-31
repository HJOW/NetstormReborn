# DN 2.522 — 커스텀 맵 목록 창 개편(2027-01-01, DN-MAPLIST-1~2)

작업 PC HJOW-Athlon. 창의 모양과 규칙은 [공통 계약](editor-map-list-contract-20270101.md), 기준 구현은 cpppj [1609](cpp-canon-1609-20270101.md)·[1610](cpp-canon-1610-20270101.md)이다.

## 바뀐 것

- 메인 메뉴 → Edit의 맵 목록이 전용 창으로 열린다. 한 줄에 맵 하나, 창 안의 검색 칸, 화살표 페이지 버튼이 있고 Page Up/Down과 Esc도 된다. 1280×720 한국어 화면의 배치와 글꼴이 cpppj와 같다.
- 640×480에서도 모든 버튼이 보인다. 고치기 전 창은 두 버튼이 y=570에 있어 화면 밖이었다.
- 열 수 없는 맵의 안내나 이름이 겹친다는 안내를 닫으면 뒤의 창이 그대로 남는다. 전에는 메인 메뉴로 돌아갔다.
- 목록 위에 뜬 새 맵 이름 창에서는 Esc가 듣지 않고 취소 버튼으로 닫는다. cpppj와 같다.
- MCP의 `netstorm_dialog`가 이 창을 `mapList`로 알린다. 자동 입력의 키 이름에 `pageup`·`pagedown`을 더했다.

| 파일(`dotnetpj/src`) | 맡은 일 |
| --- | --- |
| `Netstorm.Client/Host/MapListModel.cs` | 검색, 페이지 계산, 여섯 언어 문구 |
| `Netstorm.Client/Host/HostMapListWindow.cs` | 기존 입력 칸·메뉴·돌 버튼으로 만든 창 |
| `Netstorm.Client/Host/HostHtmlWindows.cs` | 안내를 닫을 때 남길 창을 정하는 `KeepOnBlank` |
| `Netstorm.Game/ClientHostGame.EditorMaps.cs` | 메인 메뉴의 `LoadEditable`만 새 창으로 연다 |

`TellMapMenus`는 고치지 않았다. 멀티플레이 저장 요새 목록과, 미션 안에서 대본이 여는 목록이 계속 쓴다.

## 확인

- 공통 표본 132건과 문구 표, 640×480에서 실제 부품으로 만든 창의 시험(`MapListTests` 3건) 통과. 관련 기존 시험(창·메뉴·편집기·MCP·입력 등) 1,693건 통과.
- `tools/editor_map_list_smoke.py --engine dn`을 실제 창에서 돌렸다. 640×480 영어·스페인어, 800×600 독일어, 1024×768 프랑스어, 1280×720 한국어, 1280×1024 일본어 통과. Vulkan과 DirectX 12도 각각 통과했다.
- WSL Linux에서 새로 빌드해 640×480 영어와 1280×720 한국어 통과(그래픽 카드가 없는 소프트웨어 출력).
- 이름이 겹친다는 안내 뒤의 이름 창과 목록, 새 이름으로 편집 화면이 열리는 것을 cpppj와 같은 순서로 비교했다.
- 멀티플레이 저장 요새 목록(`Tell,LoadMultiplayer`)은 cpppj와 마찬가지로 원래 창이다.
- `mcp_dn_nsmap_smoke.py` 37/37. 목록이 남아 있는 새 동작에 맞춰 도구를 고쳤다.

## 하지 않은 것

- 전체 회귀와 배포 ZIP. `dist/`의 2.520에는 이 변경이 없다.
