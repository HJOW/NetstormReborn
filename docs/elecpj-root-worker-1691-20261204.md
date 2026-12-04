# E1691 — 앱 내부 worker의 실제 서버 진입 (완료)

`root-server-worker.js`는 Electron 내장 Node worker에서 실제 RootServer를 실행한다. 별도 R.exe/외부 서버/게임 창을 만들지 않는다. `root-server-codec.js`를 호스트 전용 `root-host.cjs`로 빌드하며 웹/renderer 번들에는 넣지 않는다. npm test 선행 단계에서 호스트 번들을 재빌드한다. 배포 필수 파일/템플릿 검사는 앱 접합 E1692에 포함한다.

원문 Lifecycle.Start 전체 복귀 뒤 실제 열린 TCP listener/포트만 준비로 알린다. 오류와 bind 실패를 준비 성공으로 바꾸지 않는다. reset은 같은 thread/owner의 다음 실제 cycle이다. stop은 마지막 OS 반납/worker exit까지 기다린다. 시작 중 stop은 준비 Promise를 취소하고 뒤늦은 준비를 외부 running으로 알리지 않는다. 현재 코드의 앱 main/preload 연결은 후속 E1692다.

진단은 SharedArrayBuffer/Atomics로 worker만 대기하고 main의 실제 동기 경고 callback 복귀 뒤 이어진다. UI 실패도 worker를 영원히 막지 않는다. 모든 정상/오류 raw 로그는 같은 사용자 logs/yyyyMMddHHmmss.log에 append하고, Source 예외 경로에 정상 Shutdown을 합성하지 않는다. PID는 별도 프로세스가 아닌 Electron 프로세스 실제 PID다.

호스트 빌드(webpack5.113.0,13.966초)·집중4/4(9.6884519초)·lint 통과다. 실제 UDP/TCP 접속·같은 worker reset/정상 종료·TCP bind 실패/최종 반납·실제 Config keyValue 진단/HTML와 parent 동기 응답·시작 취소를 검사했다. 경고 UI는 검사 callback이며 실제 Electron 창/대화상자 확인은 E1692다.

실제 idleExit1 종료가 상태에 원래 오류 코드를 남기도록 보완했다(서비스 재실행은 E1692). 교정 후 관련12/12·lint·고정 작업본 Electron724/724(681.1150029초), 실패·취소·미실행0으로 마감했다. main.cpp 대조 base는 dc59e44db이며 같은 argc/Run/수명 본문은 유지하고 실행 경계만 Node worker로 바꿨다. 실제 앱 main/preload는 E1692 후속이므로 대응표는 partial이다. Git 제외 근거: `elecpj/out/e1691-{build-host,focused,lint}.log`. 웹 소스/번들은 변경하지 않았다.
