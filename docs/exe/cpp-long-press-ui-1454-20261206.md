# CP1454 — 길게 누르기 UI·입력 회귀 실제 검증

2026-12-06, HJOW-Athlon. 제품은1452/11.01이며 제품 소스·디컴파일 원문은 변경하지 않았다. CP-LPRC-4b 완료이며 편집·메타/최종 계약(4c~4d)은 남았다.

`tools/testing/cpp-long-press-check.py --mode ui`와 `--mode off`를 격리 TEST02 사본·별도 사용자 폴더에서 실행했다. 두 실제 게임 프로세스 모두 정상 종료0이다. MCP는 보고/캡처와 일반 ESC/F3/Enter 키에만 쓰며, 검사 누름·뗌과 이동은 실제 전경 게임 창에 물리 입력으로 보낸다.

| 사례 | 실제 확인 |
| --- | --- |
| 예산 도움말 | (40,10)의 오른쪽 클릭과 왼쪽1.7초 누름 모두 `Storm Power Available`/About 메뉴 |
| 생산 아이콘 | 실제 TYPE133 재고 항목의 현재 경계 중심. 두 입력 모두 `Golem Level I`/소유자·원소·종류·비용/같은 About 명령 |
| 버튼 도움말 | 원래 F3/Enter로 Chat과 입력줄을 열고 `>` Chat Helper 버튼을 오른쪽 클릭/길게 누름. 두 입력 모두 `Chat Helper`/About 메뉴 |
| 짧은 클릭 | 정상 우클릭으로 종류·SID를 먼저 확인한 사제를 짧게 눌러 같은 SID 선택. 우클릭 메뉴 없음 |
| 이동 취소 | 누른0.25초 뒤에는 미선택, 가로12논리픽셀 이동 후 같은 사제 선택. 기한을 넘겨도 오른쪽 메뉴 없음 |
| 기능 끔 | `longPressRightClick=0`인 별도 프로필. 버튼을 뗄 때까지 기다리지 않고0.25초 관측에서 같은 사제가 선택됨. 기한 이후에도 선택 유지·오른쪽 메뉴 없음 |

UI의 현재 표시 명령·문구·제목을 비교하며 할당 때 바뀌는 토큰은 비교하지 않는다. 생산 아이콘은 실제 `raw_production_item`의 경계를 사용한다. 사제의 그림 중심이 겹친 건물을 가리킬 수 있으므로 오른쪽 클릭 결과로 사제 SID가 확인된 점만 짧은 클릭·이동/꺼짐 검사에 쓴다.

원시는 `extracted/lprc-1454-ui/`(5사례), `extracted/lprc-1454-off/`(1사례)에 있으며 각 실행의 `tool-at-launch.py`·`summary.json`·`run/process.json`·TSV·PNG·stderr를 보존했다. 앞선 탐색은 `lprc-1454-ui-probe*`이고 정식6사례와 합산하지 않는다. 물리 터치/펜, 제스처 설정 조합·다른 DPI/모니터는 사용자 확인 범위로 유지한다.

```powershell
python -X utf8 tools/testing/cpp-long-press-check.py --output extracted/new-lprc-ui --data-root extracted/lprc-1453-world-1/data --mode ui
python -X utf8 tools/testing/cpp-long-press-check.py --output extracted/new-lprc-off --data-root extracted/lprc-1453-world-1/data --mode off
```

실제 게임을 실행하므로 AGENTS.md의 실행 확인/예외 호스트 규칙을 적용한다. 새 출력 경로만 사용하며 원본과 실제 Saved Games는 변경하지 않는다.
