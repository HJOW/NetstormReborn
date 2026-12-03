# E1632 — 서버 전용 FullTime과 난수 기반

EL-9a1 수명·설정11단위를 공개 API에 따라 나눠, 서버 전용 시계/난수(a1a)를 먼저 옮겼다. 설정(a1b), 메인 반복/예약(a1c), 진단(a1d), 전체 수명·최종 owner(a1e)는 후속이다. 아직 서버를 기동하거나 소켓/패킷/클라이언트 연결을 실행하지 않는다.

근거는 cpppj `root/Clock.cpp/.h`의 마지막 변경 `51ba77f03781f131e658398e14e5a3c769962e74`(CP1073)와 `root/Random.h`의 `7087ed4d688d3a77b3f8f8684bb3fd92709586ef`(CP1074)다. `cpppj/root-clock-record-20261107.json`은 정적 원문/PE 감사이며 새 fixture0·시계 실행0을 명시한다. 이번 검사도 새로운 원본 CPU 관측이나 CPP 실행 대조로 세지 않는다.

서버의 현재 ClockState와10칸 history는 같은 장기 참조를 빌린다. DWORD 밀리초 감김·remainder/1000+quotient·별도 game/wall 캡처·진단 후 현재 값 재조회·최초/마지막 중첩 정지·signed IsPaused·현재 wall 정수 조회를 옮겼다. Tick의 firstGame0, 최초 history 초기화, signed 인덱스 실패의 앞선 부분 쓰기,10/9간격 평균, 현재 번호 DWORD 증가도 유지한다. Client GameClock이나 Client 난수 owner를 재사용하지 않는다.

Initialize의 실제 초 경계/시각/우선순위는 명시 호스트 장치로 요구한다. 초 변경 대기만 이벤트 루프에 양보하며 현재 history/frame/정지 전역을 재초기화하지 않는다. 최초 Tick 실패에서도 우선순위 대여를 반납한다. 이 비동기 대기 동안 다른 서버 작업을 실행하지 않는 최종 owner 조립과 실제 OS 장치는 a1e에서 연결한다. 시계/난수 API 준비를 서버 실제 실행 완료로 계산하지 않는다.

R 난수는 원본 초기1을 별도 소유하고 같은 MSVC LCG/15비트 계산만 기존 CRT 모듈에서 빌린다. Seed0·현재 상태 조회와 Client 스트림 독립을 검사했다. 재시작 때 이 owner를 다시 만들지 않는 최종 수명은 후속이다.

집중8/8(0.278초)과 새 파일 lint가 통과했다. BigInt DWORD 모듈러 기대값, nested pause·high-bit signed 관문, 복귀형 진단,12프레임 FPS, 음수 history 부분 실패, signed64/lowDWORD와 별도 전송 시각, 초 경계/우선순위 호출 순서를 검사한다. 장치는 명시 외곽 입력이며 실제 OS 우선순위/UTC 대기나 서버 실행 증거로 세지 않는다. 최초 검사에서 두 번째 초기화에도 가상 초를5로 고정한 시험 입력 때문에 대기가 끝나지 않아 해당 시험 프로세스만 중단했다. 매 양보마다 초를 증가시키는 입력으로 고친 최종8건은 통과했다.

Electron 전체417/417(459.400초), 정기 웹 Node26 7,143/7,143(639.339초)→Node22 7,143/7,143(822.621초)이 실패·취소·미실행0으로 순차 통과했다. E1630/E1631의 새 공유 검사6건도 이번 정기 전체에 포함한다. Electron lint/운영 빌드(renderer64.052초·host16.351초)와 대응표/경계57파일·직접 throw29곳도 통과했다. 앱 번들은 기존6,198,725바이트이며 아직 최종 서버 owner가 없으므로 새 API가 게임 서버로 동작한다고 세지 않는다.

E1633~E1636의 후속 설정/메인/진단/연결 수명 코드와24건은417 대상 확정 뒤 별도로 준비했고, 이번 전체 수에 넣지 않는다. 해당 모듈은 통합 집중32/32(0.910초, 이번8건 포함)·최종 lint를 먼저 통과했으며 별도 전체 마감 대기다. 다음 정기 웹 Node26은E1636, Node22는E1640이다.

증거는 `elecpj/out/e1632-clock-focused*.log`, `e1632-electron-full.log`, `e1632-electron-lint.log`, `e1632-electron-build.log`, `e1632-web-node26-full.log`, `e1632-web-node22-full.log`다. 원본/CD·AGENTS.md·README 개요·다른 세션 변경을 보존하고 push하지 않는다.
