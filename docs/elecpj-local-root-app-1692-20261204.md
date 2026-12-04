# E1692 — 실제 앱의 내장 LAN 서버 진입 (완료)

메인 프로세스의 LocalRootService가 같은 앱 내부 worker를 소유한다. 생성/조회는 파일·소켓을 열지 않으며 보호된 start 요청에서만 사용자 루트 Server/session-*을 생성한다. 실제 배포의 암호화 setup.cfg를 그대로 복사하고 전용 user.cfg에 LAN/TCP·진단/가상 참가자/idleExit 비활성 및 두 포트를 지정한다. 기존 Saves/options.cfg는 읽기만 한다. 불변 설치 폴더에 실행 중 파일을 쓰지 않는다.

실제 원본 설정 전체를 유지해야 두 명의 실제 로그인에서 IPFind 등의 필수 키를 읽을 수 있다. 최소 임의 기본값으로 실제 설정을 대체하지 않았다. 서버 페이지 Admin/Update/Guild.server도 외장 server 자산으로 배포하고 원본 바이트로 검증한다. 실제 main 모듈 경로와 템플릿 경로를 구별한다.

고정 IPC는 같은 앱 최상위 renderer 출처·단일 평문 객체·허용 operation·정수 포트 두 개만 받는다. renderer에 경로/코드/Node 장치/worker/log 경로를 내주지 않는다. preload의 frozen localRoot는 status/start/reset/stop/onChanged만 공개하고 Electron event는 전달하지 않는다. UI 로비/서버 찾기는 EL-9c 후속이다.

서비스 stop은 실제 worker/OS 종료 뒤 같은 바이트의 소유 설정 파일만 지운다. 사용자가 수정한 파일·바뀐 실경로/링크는 보존한다. 게임 Quit의 flush와 실제 창 닫기 before-quit 모두 실행 중 서버 종료를 기다린다. 서버 자체 idle 종료 뒤 재실행을 거부하는 문제를 실제 재현했고, 종료 상태 controller의 exit/설정 정리를 기다린 뒤 새 worker를 열도록 고쳤다. 실제 종료 코드도 오류 상태에 남긴다.

집중 검사는 preload3와 service8이다. 무IO 생성·잘못된 포트/엄격 IPC·기존 사용자 설정 보존·변경 파일 보존·bind 실패·실제 TCP 두 참가자의 1Ch 로그인→1Dh13 성공 응답/16h23BYTE 목록·실제 idleExit1 종료→재실행을 포함한다. 재실행 교정 후 관련12/12(7.9879622초)·lint를 통과했다.

실제 개발 앱의 게임 Quit와 창 닫기는 각각 종료0·포트 반납·원래 설정 바이트 보존을 통과했다. 실제 main-menu-server.png를 육안 확인했다. renderer의 process/require는 undefined이고 잘못된 start는 사용자 Server 디렉토리도 만들지 않는다. 앱 메뉴를 거쳐 정상 시작한 뒤 실제 TCP16h 요청/0Fh23BYTE 응답, 같은 owner reset generation2, stop·restart·게임 종료를 검사했다. 승리·공격·포획·희생을 조작하지 않았다.

최종 x64 배포본 build-44uYJp를 재생성/자산 검증했고 실제 Netstorm.exe 창에서도 서버 실행→TCP23BYTE→같은 owner reset→stop/restart→게임 Quit 종료0/포트 반납을 통과했다. Electron 전체724/724(681.1150029초), 정기 웹 Node26 v26.13.0 전체7,143/7,143(843.7661625초), 각각 실패·취소·미실행0·lint·대응표/경계를 통과해 마감했다. 다음 정기는 E1696 Node26→Node22다. 앞선 Electron723/723은 최신 재실행 수명 교정 전 기준이며 최종 결과로 혼용하지 않는다. 첫 Electron713의 Registry helper10초 시간 제한 실패1건도 보존한다.

Git 제외 근거:
- elecpj/out/e1692-app/report.json, e1692-native-close/report.json
- elecpj/out/e1692-final-packages 및 e1692-final-package-app/report.json
- elecpj/out/e1692-rearm-focused.log, e1692-lint-final.log
- elecpj/out/e1689-1692-electron-full-rearm.log

서버 원천57행은 port45·adapt12·partial0·todo0이다. LAN 클라이언트 전송/로비/메타/전투는 EL-9b~g 후속이며 전체 멀티플레이 완료로 세지 않는다. 서버 자체 종료 후 재실행 집중 검사는 실제 OS/worker를 사용했다. 정기 웹 실행 버전은 e1692-web-node26-version.log에 별도로 기록했다.
