# E1690 — 같은 실제 모듈의 최종 서버 owner (완료)

`src/root/server.js`는 Server.cpp의 현재 연결/타임아웃·프로세스/시계·난수·메시지/관리 표/별도 mirror·메인 요청 상태를 한 번 만든다. 같은 Config/Trace/Clock/전송/CCh/주소/라우팅/페이지/목록/Login/제어/Directory/Remote/Lifecycle/MainLoop를 생성 순서에 맞춰 연결한다. 모든 forward callback은 실제 같은 owner를 조회하며 고정 CCh/SharedFiles/Control 표를 사용한다. 생성 시 설정/소켓/시계를 실행하지 않는다.

`main/root-server-devices.js`는 실제 OS 플랫폼·길드 포함 저장소/목록/뉴스·같은 ClockState 기록기·TCP/UDP/select를 연결한다. accept/detach의 새 실제 소켓에도 close 관찰을 붙인다. 완료한 소켓을 배열로 영구 보관하지 않고 실제 진행 중 close Promise만 기다린다. 사용자 파일 정책/템플릿 경로는 실제 메인 장치가 공급한다.

Run은 정확한 argc2/소문자lan만 해석한다. reset은 같은 owner/clock/history/난수/설정을 재사용한다. 정상 Run이 끝나기 전 반납을 거부하며, 예외 반납에 Lifecycle.Shutdown을 합성하지 않는다. 등록 callback을 먼저 놓고 실제 소유권과 Node OS close를 모두 반납하며 첫 오류를 유지한다.

집중4/4(20.590704초)·lint 통과다. 실제 backend 생성 무IO/네 Config/같은 참조·CPP10 사례의 전체 번호/옵션/138등록/정리·실제 TCP accept/정상 Run/대기 연결 최종 반납·실제 CCh Tick과 같은 owner reset을 검사했다. 원본 대조는 E1688 fixture/동일 입력을 사용하며 OS 시각/미작성 padding은 같다고 세지 않는다.

TCP 종료 검사 첫 실행은 완료한 owner에 cleanup에서 stop을 다시 요청해 실패했다. cleanup 수명을 교정했고, select가 실제 다음 단계에 복귀하도록 stop 뒤 원문 heartbeat6 패킷을 보냈다. Source의 60초 무입력 select를 임의0 대기로 바꾸지 않았다.

E1689~1692 고정 작업본의 Electron 전체723/723(495.8871863초), 실패·취소·미실행0과 lint를 통과해 마감했다. 첫713 검사에서 난 Windows Registry helper 시간 제한은 E1689에서 교정했으며 성공으로 세지 않는다. Server.cpp 대조 base는 8f8a9f2219a6bd45b9f7ca47bc928b36829b3e40이다. 앱/worker 진입은 E1691 이후다. Git 제외 근거: `elecpj/out/e1690-{focused,lint}.log`. 게임/GUI·웹 소스/번들은 변경하지 않았다.
