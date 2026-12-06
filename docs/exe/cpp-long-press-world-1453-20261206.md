# CP1453 — 길게 누르기 월드 객체 실제 입력 대조

2026-12-06, HJOW-Athlon. 제품은 CP1452/11.01이며 제품 소스·디컴파일 원문 변경은 없다. 사용자의 재시도 요청 뒤 BUZZ 세션2가 `Active`로 바뀐 것을 확인해 CP-LPRC-4a를 진행했다. CP-LPRC-4 전체 완료는 아니다.

`tools/testing/cpp-long-press-check.py`는 실제 전경 게임 창에 왼쪽/오른쪽 물리 누름·뗌을 보내고 MCP의 보고/캡처로 결과를 읽는다. 일반 MCP 마우스 입력을 길게 누르기로 바꾸지 않는다. ESC·카메라 키만 정상 MCP 입력 큐를 사용하므로 `inspectPoll`의 합성 마우스 공급자는 비어 있다. 기한은 기본1.5초이며 실제 왼쪽 누름을1.7초 유지한다. 오른쪽 클릭과 길게 누르기의 대상 SID·종류·제목·표시 메뉴 명령/라벨을 비교하고 PNG/TSV를 남긴다. 매번 다른 UI 노드/Form 번호는 비교하지 않는다.

## 결과

| 대상 | 실제 객체 | 결과 |
| --- | --- | --- |
| 사제 | priest | High Priest Level I·대상/메뉴 일치 |
| 지상 유닛 | windWalker | Sail Skater Level I·일치 |
| 신전 | thunderVortex | Thunder Temple·일치 |
| 워크샾 | windFactory | Wind Workshop Level III·일치 |
| 제네레이터 | windBattery | Wind Generator Level I·일치 |
| 거주 구역 | residence | Residence·일치 |
| 다리 | bridge | Bridge·일치 |
| 에지 팜 | edgeFarm | Edge Farm·일치 |
| 간헐천 | geyser | Storm Geyser·일치 |
| 제단 | altar | Altar Level I·일치 |
| 비석 | buried | Obelisk·일치 |
| 스톰 크리스탈 | nugget | Storm Crystal·일치 |

전부 실제 활성·비정지 게임에서 관측했다. 공격·포획·희생·승리, 공중 공격3종 생성/생산/행동은 시험하지 않았다. 최초6종과 나머지3종, 제단·비석·크리스탈의 **5프로세스 모두 정상 종료0**이다. 설치 데이터는 `assets/game-data` 사본에 현재 보호 원본의 `TEST02.fort`·`TEST02.english`만 복사했다(준비본 맵은 옛2121바이트, 현재 원본 맵은5282바이트). 크리스탈만 기존 검사 도구의 `variant`로 사본 `geyser↔nugget` 타입 이름을 명시 교환한 뒤 복원했다. 상태/성공값 주입이나 보호 원본 수정은 없다.

원시와 사례별 JSON/PNG/TSV:

- `extracted/lprc-1453-world-1/`: 최초6종 성공·다리 화면 여백 판정에서 도구 중단(종료0). 이 부분 성공을 전체 성공으로 세지 않는다.
- `extracted/lprc-1453-world-2/`: 다리·에지 팜·간헐천3/3, 종료0.
- `extracted/lprc-1453-altar-2/`: 제단1/1, 종료0.
- `extracted/lprc-1453-obelisk/`: 비석1/1, 종료0.
- `extracted/lprc-1453-crystal-2/`: 크리스탈1/1, 종료0·맵 복원.

처음 재개한 임시 probe는 사제 우클릭/길게 누르기가 일치했으나 MCP 캡처의 텍스트 블록을 이미지로 읽는 도구 오류로 강제 정리됐다. 정식 도구는 `type=image` 블록만 저장한다. 첫 제단/크리스탈 실행의 브리핑 정체는 검사 버튼 목록에서 `More`/`Go!`를 빠뜨린 것이며 실제 표시 버튼 목록을 사용하도록 고쳤다. 최초 다리 중단은 유효 지도 좌표104를 임의 여백120 때문에 거부한 검사 오류다. 지도 왼쪽 경계85를 사용해 나머지만 확인했다. 실패 원시는 각 `-1` 또는 접미 없는 디렉터리에 유지한다.

## 재실행

실제 게임 창을 여는 개발 검사다. 새 출력 경로를 지정하고 AGENTS.md의 실행 확인/호스트 예외를 적용한다.

```powershell
python -X utf8 tools/testing/cpp-long-press-check.py --output extracted/new-lprc-world
python -X utf8 tools/testing/cpp-long-press-check.py --output extracted/new-lprc-altar --data-root extracted/new-lprc-world/data --mode altar
python -X utf8 tools/testing/cpp-long-press-check.py --output extracted/new-lprc-obelisk --data-root extracted/new-lprc-world/data --mode obelisk
python -X utf8 tools/testing/cpp-long-press-check.py --output extracted/new-lprc-crystal --data-root extracted/new-lprc-world/data --mode crystal
```

`--only bridge,edge-farm,geyser`처럼 미확인 사례만 지정할 수 있다. `--prepare-only`는 게임을 실행하지 않고 검사 데이터만 준비한다. 보호 원본 경로는 실행 자료로 받지 않으며 사용자 저장소는 출력 경로 아래 `run/user`로 격리한다. 물리 터치/펜·Windows 제스처 조합과 자연 플레이 동일성은 별도 사용자 확인이다.
