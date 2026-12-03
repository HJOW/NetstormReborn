# E1647 — R 송신·flush와 실제 buffered 소멸

EL-9a2g4의 `TransceiverSend.cpp`(`d1e53e49c64d089a8e531d531e17434d7130d83e`)를 `elecpj/src/root/transceiver-send.js`로 옮기고 같은 `RootTransceiverTransport`의 `send`·`sendTo`·`flush`·`setBuffered`와 소멸에 연결했다. E1644의 buffered 미연결 예외와 부정 검사를 실제 배출·빈 버퍼 소멸로 교체했다. 앱 서버 기동은 후속이다.

observer 뒤 현재 길이로 쓰고 OS 복귀 뒤 현재 sender/헤더로 기록한다. 직접 TCP 짧은 쓰기는 종료 통지 후 무기록이며 UDP 짧은 쓰기는 통지 뒤 살아 있으면 기록한다. UDP 목적지20BYTE는 await 전에 복사하며 늦게 끝난 OS callback은 반납한 Node를 기록하지 않는다. 외곽 guard는 비동기 송신·기록 완료까지 유지한다.

집합 송신은 65,535 상한·flush 후 재검사·쓰기 전용 재할당·현재 input 보존·자기 별칭 거부를 처리한다. flush는 BYTE0을 보존해 집합 헤더를 확정하고 실제 수락한 접두만 이동한다. 반환0·부분 쓰기·쓰기 한계·예약 헤더와 물리 버퍼 경계를 구별한다. SetBuffered 켜기는 현재 offset4/0을 다시 쓰며 끄기는 실제 flush와 현재 진단을 거친다. 종료/소멸도 같은 몸체로 남은 집합을 먼저 전송한다.

집중 송신9건, owner6·수신9·Pump 부모5와 통합29/29(0.609초), lint와 Electron 전체518/518(543.013초)이 통과했다. 실패·취소·미실행0이다. 실제 TCP 직접5BYTE·집합14BYTE와 UDP 왕복, 공개 API의 추가9BYTE 집합 전송 뒤 EOF·별칭 제거/반납을 확인했다. 전체518은 아직 class에 연결하지 않은 E1648 Pump 부모5건도 포함한 작업본 수치이며 합산하지 않는다.

증거는 Git 제외 `elecpj/out/e1647-integration-focused.log`, `e1647-lint.log`, `e1647-electron-full.log`다. 웹 소스/번들은 변경하지 않았다. 대응표 Send는 port이며 Transport 전체는 최종 Pump 접합이 남아 partial이다. 실제 LAN 게임/서버 UI 완료로 세지 않는다.
