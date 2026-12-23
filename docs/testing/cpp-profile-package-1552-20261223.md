# CPP1552 배포 개인 프로필 제외

배포 스크립트가 원본 데이터의 `d/MyOnlineGame.fort`까지 담아 같은 이름/ID를 배포했다. 원본은 보존하고 배포 상대 경로 제외 목록에만 추가했다. 독립 ZIP 검증기도 이 파일을 금지한다. 게임 제품은1551 그대로다.

`package-cpppj.ps1 -OutputPath extracted/cpp-profile-1552/Netstorm-cpp1552.zip -NoBuild`와 `tools/verify_cpp_package.py`로2,138항목의 원천 해시/필수·금지 목록과 압축 해제 파일 수/크기를 전수 확인했다. 종전2,139에서 개인 fort 한 개만 빠졌다. 압축 해제 게임을 빈 NETSTORM_USER_DATA로 실행해 Multiplayer를 누르자 실제 `Player Name?` 입력 모달·Unnamed 상태가 나타났고 종료0이었다. 이름/ID 강제 주입과 서버 접속은 하지 않았다.

원시 ZIP·화면·보고·로그는 Git 제외 `extracted/cpp-profile-1552/`에, [검증 결과](cpp-profile-package-1552-20261223-results.json)는 Git에 남긴다. 현재/마지막 디컴파일 PC는HJOW-Athlon이며 원문 변경은 없다. 최종 번역 변경 뒤 배포/전체 회귀는 별도로 갱신한다. 타 판본 전달은 CPP 작업판에만 등록했다.
