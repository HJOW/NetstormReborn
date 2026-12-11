# x64 배포본 두 창 LAN 시작 — E1992

현재 소스의 `package-windows.ps1 -Architecture x64`로 새 ZIP을 생성했다. ZIP 크기는 314,797,746바이트, SHA-256은 `3af21028b239c8d5af115682c1d0ac73ace32a84550794ba71271431179979f2`다. 같은 ZIP을 `extracted/e1992-unpacked-host/`와 `extracted/e1992-unpacked-peer/`에 각각 해제하고 각 폴더의 `Netstorm.exe`를 독립 프로필·사용자 디렉터리로 실행했다. 원본 게임 파일은 읽기만 했다.

[실제 창 검사](../elecpj/tools/smoke-lan-battle-start.mjs)는 호스트·피어 실행 파일 경로를 따로 받을 수 있다. 실제 입력으로 두 참가자의 LAN 대기실과 Start를 진행하고 State14·서로 다른 플레이어 번호·미니맵/생산/채팅 HUD·각 976바이트 `!state.dat`를 확인했다. Ready 뒤 5초간 실제 프레임을 진행한 다음 정상 종료하고 대기실·양쪽 게임 TCP 포트 세 개를 실제 재바인드했다. 두 차례 모두 오류·콘솔 오류·외부 HTTP 요청 없이 통과했다. 결과와 화면은 `extracted/e1992-packaged-lan-attempt1/`과 `attempt2/`에 있다.

첫 실행의 호스트·피어 종료는 각각 약 148ms·167ms, 두 번째는 약 182ms·168ms였고 모두 종료 코드 0이었다. 과거 배포 피어의 약 20초 지연은 이번에 재현되지 않았으므로 원인을 확정하지 않는다. EL-5a1b는 계속 남긴다. 개발 두 창 시작 E1991과 기존 E1762 입장·취소·실패/재시도를 함께 대조해 EL-9c4b3 및 EL-9e4b를 완료한다. 전투 패킷의 화면 반영과 끊김·복구, CPP 교차 접속은 별도다.

배포 스크립트의 웹·Electron 빌드와 Electron lint·호스트 경계 검사가 통과했다. 제품 소스는 바꾸지 않았다.
