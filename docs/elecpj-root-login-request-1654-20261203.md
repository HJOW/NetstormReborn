# E1654 — Root1Ch 로그인 요청·실제 소켓 이전

EL-9a3a의 `LoginRequest.cpp`(`27e5a762cd22f787e7860f5a05d05918da3dbebc`)를 `elecpj/src/root/login-request.js`로 옮겼다. 현재 실제 표에1Ch observer/버전1/가변 길이·NULL 거부 receiver를 설치한다. 종료·CHAL 진단·실제20BYTE 로컬 주소와 원문 정확한127.0.0.1 예외/하위WORD 비교·signed BYTE 존과 현재 표를 원문 순서로 처리한다.

양수 sender는 요청 사본의 실제 CCh 로그인 완료 뒤1252를 기록한다. pending 경로는 Root 관문 뒤 실제 소켓을 detach하기 전에 숫자 이전 token 소유권 칸부터 확보한다. 옛 pending을 닫고 local CCh에만+29h token을 써서 실제 본체를 호출한다. Claim은 한 번만 소비되며 미소비/예외는 소켓을 닫는다. token과 OS 핸들 폭은 구별한다. 비동기 로컬 주소·로그인 완료 동안 자기 대여를 유지하고 중간 최종 반납을 거부한다.

집중4/4(1.140초), 최종 주소 폭 보강 뒤 후속 통합26/26(0.798초)과 lint를 통과했다. 실제 TCP 시험2건은 같은 listener/수락 pending의1Ch→명시 CCh 본체 계약 callback의 단일 Claim/실제 Adopt→기존 Node 반납 뒤 새 Node 송신, 미소비 소켓/로그인 예외의 OS 종료다. CCh 전체 로그인 응답 본체는 후속이며 계약 callback을 완성된 본체로 세지 않는다.

첫 시험의 비공개 queuedBytes 가정과 최초 빈 수신 뒤 재시도 누락을 실제 반복 ReceiveOne 경로로 고쳤다. 최종 집중은 실패·취소·미실행0이다. 실제 OS 로컬 주소 장치/최종 서버 owner 연결은 후속이다. 증거는 Git 제외 `elecpj/out/e1654-focused-final.log`, `e1651-1657-focused-final.log`, `e1651-1657-lint.log`다. 웹 소스/번들은 변경하지 않았다.

최종 Electron 전체558/558(620.345초)이 실패·취소·미실행0으로 통과했다. 같은 E1654~E1657 작업본 전체 수치이며 단위별로 합산하지 않는다. 전체 증거는 Git 제외 `elecpj/out/e1655-1657-electron-full.log`다.
