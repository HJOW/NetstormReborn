# x64 배포본 두 창의 장애·Yes 재접속 — E2020

E2018까지의 수정으로 Windows x64 ZIP을 새로 생성했다. 크기는 314,801,313바이트, SHA-256은 `49a466cd366ea015a3c69ec281ac4046f7b16fa03fb2d35d75cc303ea72b4f91`이다. 같은 ZIP을 `extracted/e2020-unpacked-host/`와 `extracted/e2020-unpacked-peer/`에 별도로 풀고 각각의 `Netstorm.exe`를 독립 사용자 자료로 실행했다. 두 새 멀티플레이어 섬의 실제 할당 사제는 각각 한 명이었다.

두 창이 LAN 전투 State14·Ready에 도달한 뒤 시험 소유 호스트만 의도적으로 종료했다. 다른 창이 같은 World를 유지하며 서버를 인수했고, 종료한 호스트의 OS PID가 반납된 다음 같은 사용자 자료로 다시 실행해 실제 시작 질문의 Yes를 눌렀다. 원래 호스트의 owner 1, SP 6,500, 사제 SID15000·TYPE158·좌표 (127, 201)이 복구됐고 5초가 지난 뒤에도 양쪽이 Ready였다. 서버 객체 230개의 SID·TYPE·owner·좌표 비트가 두 창에서 일치했다. 나머지 슬롯 전체나 다른 PC 간 통신의 일치는 이 시험으로 주장하지 않는다.

생존 창과 재실행 창은 오류·외부 HTTP 요청 없이 종료 코드 0, 약 243ms·159ms로 종료했고 대기실·양 게임 TCP 포트가 반납됐다. 최초 호스트 SIGTERM은 시험에 의도된 장애이며 정상 종료로 세지 않는다. 결과와 화면은 `extracted/e2020-packaged-resume-attempt1/`에 있다. 배포 스크립트에서 웹과 Electron 운영 빌드가 통과했으며 직전 E2019 정기 회귀는 Electron 3,246/3,246, 웹 Node26·Node22 각 7,337/7,337이다.
