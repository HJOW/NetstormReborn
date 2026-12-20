# 편집기 회귀 자료 누락 판정 (1505)

2026-12-18 검사 도구는 `fortSpec=d/title950/{local.1}.fort`를 지정하고 `TEST01`을 선택했다. 회귀 실행 스크립트가 `assets/game-data`만 게임 사본에 복사해 `d/title950/TEST01.fort`는 없었다. 당시 목록에는 Create New Map과 Cancel만 있었고 사용자 자료·게임 자료는 변하지 않았다. 이 실행만으로 목록 스크롤 제품 결함을 입증하지 않는다.

`mcp_cpp_editor_title_smoke.py --prepare-fixture`는 지정한 게임 자료를 새 출력 폴더 안으로 복사하고 그 사본의 `d/TEST01.fort`를 `d/title950/TEST01.fort`에 준비한다. 기존 대상이 다른 파일이면 덮어쓰지 않으며 게임 폴더 내부를 출력으로 지정하는 것도 거부한다. 옵션 없이 필요한 파일이 없으면 원인을 명시한다.

제품1504로 실제 편집 목록 선택 → `EDITOR:TEST01` → Test Battle `TEST:TEST01` → 편집 복귀 → 메인 메뉴를 두 번 확인했다. 수동 격리 사본 실행과 새 옵션 실행 모두 10개 관측, 종료 코드0, 게임 자료 불변이다. 보고는 각각 `extracted/cpp-editor-1505-run/summary.json`, `extracted/cpp-editor-1505-prepared/summary.json`이다. 이번 시험은 긴 목록의 스크롤 전체를 재검증하지 않는다.
