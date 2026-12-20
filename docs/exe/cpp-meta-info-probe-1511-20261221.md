# 로컬 메타 정보창 왼쪽 클릭 탐색 (1511)

제품1504와 격리 게임·사용자 자료로 재구성 `R.exe lan`과 실제 Client를 띄웠다. 기존 CLI Native 로컬 서버 검색을 사용했다. 첫 실행은 전투 방 선택 때 `WarnFailedDiags`가 표시돼 방에 앉지 못했다. 두 번째부터 격리 프로필의 `passedDiags=1`로 기존 로컬 방장 조건을 충족했다. 외부 서버에는 접속하지 않았다.

링의 실제 좌석을 클릭해 `Players in Battle (Zone 1)` 전투 방과 정보 패널을 열었다. `extracted/cpp-meta-info-1513/battle-panel.bmp`는 `Map Size: Large`, 같은 화면에서 해당 행의 왼쪽 클릭 뒤 `option-left.bmp`는 `Map Size: Extra Large`를 보여 준다. 수정한 좌우 태그로 실제 한 참가자의 왼쪽 옵션 변경과 그 직후 패널 출력은 확인됐다. 실행 중 예외는 없었다.

검사 도구는 유한 CLI를 관찰한 뒤 이번에 띄운 Client·R 자식만 강제 정리했으므로 Client 종료1은 정상 종료 검증이 아니다. 원시 보고·캡처는 `extracted/cpp-meta-info-1511`, `-retry`, `extracted/cpp-meta-info-1512`, `-1513`이며 검사 사본은 `extracted/cpp-meta-info-1511-probe.py`·`-helper.py`다. 첫 두 탐색의 `passed`는 스크립트가 후보를 전부 눌렀다는 뜻일 뿐 방 진입 성공을 뜻하지 않는다. 두 참가자의 선택/동기화, 오른쪽 참가자 메뉴, 정렬·제외 명령의 재부착과 정상 종료는 미검증이라 CP-NSINFO-1은 열린다.
