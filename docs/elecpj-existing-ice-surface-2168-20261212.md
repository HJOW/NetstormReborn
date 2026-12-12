# 기존 아이스 타워의 실제 편집 표면 (E2168)

E2166 후보를 격리된 실제 Electron 편집 창에서 읽었다. 새 유닛·다리는 배치하지 않았고 기존 타워 SID와 좌표, 같은 좌표의 실제 표면만 조회했다. 세 번 모두 페이지/콘솔 오류와 외부 HTTP 요청은 없고 각 원본 fort의 SHA-256은 전후 일치했다.

| 기존 지도 | 타워 좌표 | 타워 TYPE | 아래 표면 TYPE |
| --- | --- | --- | --- |
| KQ2 | 55, 138 | 147 | 97 |
| mewsie3 | 139, 157 | 147 | 157 (`NoIsland`) |
| TEST02 | 104, 173 / 105, 179 | 147 | 각각 157 (`NoIsland`) |

완성 아이스의 원문 `postDestroy`는 표면이 `NoIsland`이고 삭제 flags에 `0x08000000`이 있을 때 별도 받침 정리를 수행한다. 따라서 mewsie3와 TEST02는 새 타워를 배치하지 않고 이 조건을 관측할 수 있는 후보지만, 위 표만으로 실제 편집 명령의 flags나 섬 삭제 성공을 뜻하지는 않는다. 다음은 실제 편집 입력으로 기존 타워를 삭제하며 현재 flags·표면 변화를 확인하는 것이다. 결과는 `extracted/e2168-kq2-ice`, `e2168-mewsie-ice`, `e2168-test02-ice`에 있다. 재현: `node elecpj/tools/smoke-editor-existing-ice.mjs <새 결과 폴더> <맵 이름>`. Electron lint가 통과했다.
