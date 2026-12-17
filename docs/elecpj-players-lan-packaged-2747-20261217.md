# E2747 Windows x64 배포판 두 창 Players 관측

기준 커밋 `703712d45`에서 Windows x64 ZIP을 생성했다. ZIP은 314,961,193바이트이며 SHA-256은 `63c35528368c375932c611d10ed3d0203c3ef6bfecf294af4a259d2ba3e0e3a6`이다. 같은 ZIP을 `extracted/e2747-unpacked-host/`·`e2747-unpacked-peer/`에 각각 해제하고 독립 사용자 자료·Chromium 프로필로 실행했다.

실제 두 참가자가 로컬 대기실에서 전투를 시작한 뒤 각 창의 메뉴막대 Players와 F9를 실제 입력으로 열었다. 두 창 모두 Host·Peer·레벨과 Host의 SERVER를 표시했고 F9의 두 항목은 styled 문자열과 자식 메뉴를 보유했다. 보고서·캡처는 `extracted/e2747-players-lan-packaged/`에 있다. 두 프로세스는 종료0, 약 158·192ms였고 오류·외부 HTTP 0, 세 TCP 포트 재바인드 성공이다. 공격·포획·승리는 실행하지 않았다.

개발판 E2745와 같이 호스트는 Host 1·Peer 0, 피어는 Host 0·Peer 1을 표시했다. 이 차이는 원인 미확정이며 각 Client의 Core 입력과 cpppj 같은 조건을 대조해야 한다. 같은 PC의 두 프로세스이며 다른 PC 검증을 대신하지 않는다. 양쪽 배포 빌드가 통과했다.
