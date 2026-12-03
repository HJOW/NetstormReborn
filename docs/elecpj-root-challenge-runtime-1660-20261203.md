# E1660 — CCh 실행 부모·등록·종료 API

EL-9a4d1의 `ChallengeRuntime.cpp`(`27e5a762cd22f787e7860f5a05d05918da3dbebc`) 실행 부모를 `elecpj/src/root/challenge-runtime.js`로 옮겼다. 같은 Root/Transport/CCh/옵션·뉴스/시계/난수를 빌리고 최초0인5000BYTE scratch를 유지한다. 실제188BYTE 참가자/344BYTE 전투 view와 현재 등록 길이의 헤더만 쓰며 공유 본문은 지우지 않는다.

Send/Broadcast는 진단/await 뒤 현재 token을 다시 읽는다. SendBattle은 원문처럼 DWORD 주소 계산 뒤 실제 물리만 검사하므로 Battle()의 논리10칸 관문과 구별한다.20종 observer·41h/8종 제어의 mutable/NULL 가능한 직접 receiver, 실제 고정/가변 길이와83 수신 전용·88 별칭을 같은 표에 설치한다. EndParticipant는 옛 전투 snapshot→Root 통지/현재 삭제→현재 연결 close/0→삭제 명단→옛 전투 master 순서를 유지한다.

별도 소스 단위의 실제 본문은 생성 시 고정 함수 표로 연결한다. sync packet과 async IO 결과를 그대로 반환하고 누락 본문은 선택 시 명시 오류다. 현재 Send(E1661)·참가자(E1662) 표는 구현됐으나 receiveChat/receiveBattleControl/login/tick 등 나머지 전체 CCh 본문과 최종 서버 owner 조립은 후속이다. 따라서 대응표 Runtime 전체는 partial이며 이번 완료는 실행 부모 API다.

집중5/5(0.660초)·lint를 통과했다. 공유 본문/지정 view·현재 token·논리 밖 실제 전투 물리·Session 핀/await/구성 뒤 외부 교체 차단·종료 순서/실패 앞 효과를 검사했다. E1662는 실제 RootRouting/17h와 같은 실제 참가자 삭제/종료 부모의 연결도 확인했다. 선택된 미이식 하위 body의 명시 계약 검사를 전체 본문 완성으로 세지 않는다.

증거는 Git 제외 `elecpj/out/e1660-focused.log`, `e1660-lint.log`, `e1660-1661-lint.log`, `e1662-focused.log`다. 웹 소스/번들은 변경하지 않았고 게임/앱 서버 기동은 하지 않았다.

최종 집중 통합16/16(2.653초)·lint와 Electron 전체582/582(672.335초)이 실패·취소·미실행0으로 통과했다. 같은 E1660~1662 고정 작업본 전체이며 단위별 수치를 합산하지 않는다. 최종 근거는 Git 제외 `elecpj/out/e1660-1662-focused-final.log`, `e1660-1662-lint.log`, `e1660-1662-electron-full.log`다.
