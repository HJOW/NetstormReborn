# CP1455 — 편집 모드 길게 누르기 실제 입력 검증

2026-12-06, HJOW-Athlon. 제품1452/11.01·디컴파일 원문 변경 없음. CP-LPRC-4c를 완료했다.

`cpp-long-press-check.py --mode editor`는 정상 메인 Edit/맵 행에 대응하는 `AskEditFort,0`→`ReadFort,TEST02` 명령으로 격리 사용자 사본을 연다. `page=editor`, 실제 `raw_world_modes=1,1`을 확인한 뒤 사제·워크샾·다리의 물리 우클릭과 왼쪽1.7초 누름을 비교했다. MCP의 마우스/폴링 공급자는 사용하지 않았다.

세 사례 모두 같은 대상 SID·종류·제목·현재 메뉴 명령/라벨이다. 사제/워크샾의 편집 전용 Destroy·CHEAT Set Owner, 다리의 Set as Cracked/Normal/Hard를 포함한 실제 메뉴가 일치했다. 메뉴를 열고 닫는 범위만 확인했으며 배치·파괴·소유자 변경·원본 맵 저장은 실행하지 않았다. 게임은 정상 종료0이다.

원시: `extracted/lprc-1455-editor/`의 실행 시 도구 사본·요약 JSON과 `run/`의 진입/사례별 TSV·PNG·프로세스 종료 기록. 앞서 직접 정상 명령으로 진입을 확인한 `lprc-1455-editor-probe/`는 정식3사례와 별도다.

```powershell
python -X utf8 tools/testing/cpp-long-press-check.py --output extracted/new-lprc-editor --data-root extracted/lprc-1453-world-1/data --mode editor
```

새 결과 경로와 격리 자료를 사용한다. 실제 게임 창이 열리므로 AGENTS.md 실행 확인/호스트 예외 규칙을 적용한다. CP-LPRC-4d 메타맵·최종 계약과 물리 터치/펜의 사용자 확인은 별도다.
