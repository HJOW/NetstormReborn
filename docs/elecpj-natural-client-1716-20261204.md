# E1716 — 자연 게임 Client의 전송 수명

EL-9b5d3b2는 실제 Netstorm 앱의 Player/Core/연결표·NSInfo·현재 프레임 시계/CRT·기록 owner에 보호 MessagePort와 MetaConnectionRuntime을 연결한다. E1713의 독립 검사 Client를 자연 Client의 증거로 대신 쓰지 않는다. CPP `ClientMain.cpp` 기준 `329d2ac691f8ca4665cc219163bc4aa4fed74cf9`의 실제 프레임/CRT 결합·옵션 해석, `ClientConnectionGlobals`/`MetaConnectionRuntime` 기준 `9580902335535eccdfbb32b25b04b32f8f108d2a`와 E1714·E1715 소유자를 잇는다.

## 생성과 반납

공유 Netstorm에는 연결/NSInfo factory와 자산 준비·옵션 해석·destroy·quit 확장 지점만 추가했다. 웹 기본값은 기존 클래스와 무효과 fallback을 사용한다. Electron은 같은 local 동기화 DWORD를 빌린 연결표와 NSInfo를 생성하고, 자산/Gump/Guide가 준비된 실제 Client만 `NetstormNetworkClient`에 공개한다. Player/Core/Gameplay/Local/연결표/NSInfo/TYPE/87BYTE 옵션을 복제하지 않는다. 지연은 같은 FrameTime.wall과 같은 CRT.next를 사용하며 생성·조회에서 난수나 소켓을 소비하지 않는다.

기록 owner는 같은 FrameTime을 빌리고 명시 open 전 FILE/디렉터리/IPC를 만들지 않는다. 옵션 해석에서는 현재 lag만 선택하고 요청 DWORD만0으로 쓰며 열린 FILE과 기존 지연 큐는 보존한다. Runtime은 첫 실제 선택에서만 origin/token이 일치하는 보호 window MessagePort를 받아 만들고 같은 Source 장부에 공개한다. 생성 중 중복 호출은 한 Promise/같은 Runtime이다. 파일명 고리는 원문 RawFileName을 사용하며 자산의 논리 경로는 실제 사용자 파일 위치와 분리한다. 실제 쓰기는 기존 main 고정 파일 장치가 맡는다.

destroy는 Node/시계/장기 물리를 반납하기 전에 실제 Client 정리를 시작한다. quit은 모드/저장 장벽 뒤 소켓·기록의 실제 정리가 끝나야 호스트 종료를 요청한다. callback/등록 대여 중 정리는 먼저 거부하며 장부를 지우지 않는다. 진행 중 포트 인계도 실제 완료/반납까지 기다리고 폐기한 Client의 새 Runtime/Node를 공개하지 않는다. 이전 owner는 같은 앱의 새 Client와 구별하고, 늦은 완료/close가 새 연결표/UUID FILE을 건드리지 않는다. 최종 반납 뒤 보관한 Client 조회도 거부한다. World 교체에는 Client 전체 dispose를 사용하지 않는다.

## 실제 결합에서 찾은 수정

- 실제 표면의 challenge 모드는 bool인데 공유 Core 조회는 DWORD를 요구했다. CPP의 암묵 bool→DWORD 변환을 MetaConnectionRuntime의 조회 경계에 명시해 실제 Core를 그대로 읽는다. Core/known/server를 강제로 채우지 않았다.
- 한글 사용자 경로의 내부 Root는 실제 절대 경로를 BYTE RawFileName에 넘겨 setup.cfg를 못 찾고 `i<COUNTOF(searchPaths)` 진단을 냈다. worker 코어에는 ASCII 논리 CWD/상대 FileSpec만 주고 OS 장치가 같은 실제 Unicode 작업 폴더에 결합한다. process.chdir나 임시 ASCII 사용자 경로로 우회하지 않았다. 기본 standalone OS FileSpec 계약은 유지하고 worker 적응만 선택한다. CPP 원문/기존 파일은 수정하지 않았다.
- 새 실제 장면 helper 반환값을 중첩 IO 객체로 잘못 읽은 초기 검사 오류도 고쳤다. 실제 Root 경고 UI 미연결 오류가 원인을 가리지 않도록 검사에서 원래 진단 내용을 보존했다. 이 실패들은 TCP 포트 점유 충돌이 아니었다.

## 검증

집중16·관련50/50(11.356852초), 실패·취소·미실행0이다. 실제 Netstorm·기존 TEST01 전체 설치의 현재 Core/Player/TYPE, 실제 Node MessageChannel/main 소켓·내부 Root worker·Unicode 사용자 FILE로 접속/응답/반납을 확인했다. 생성/조회에서 CRT/물리 정체성 보존, 실제 Root F 배송 중 종료 거부 뒤 정상 수신, 포트 인계 중 최종 반납, 원래 옵션/기록 요청 해석과 final getter 거부를 포함한다. 공유 quit 검사에서 OS 정리 장벽·중복·정리 중 재초기화의 새 앱 종료 억제·동기 callback 거부도 확인했다. 웹 분리2·두 판 lint·두 판 빌드가 통과했다. 호스트 경계 목록은 공유 파일의 LF 해시와 기존 throw 행 이동만 갱신했으며 표지57파일·직접 throw29곳/15파일은 그대로다. 대응표/경계 검사5건도 통과했다. 관련 로그는 Git 제외 `elecpj/out/e1716-related.log`다.

개발 두 앱 `elecpj/out/e1716-natural-development-final/report.json`은 ok:true다. Root TCP53307/UDP53683, 제품 UDP12는62884·62886이었다. 실제 한글/공백 사용자 루트를 사용하고, 소켓10이 열린 기존 앱을 destroy/init한 뒤 새 owner/연결표/Player 생성·이전 bindings0·이전 조회 거부를 확인했다. 두 앱은 Tutorial1에 단순 진입해 브리핑을 유지한 실제 Core를 사용했다. 이후 World/AI 루프는 진행하지 않고 실제 시각 capture/네트워크만 진행했다. 포획/희생/특정 적 공격/승리는 수행하지 않았다.

두 앱 각각 현재12의 실제 Node/등록표 일치·12BYTE UDP OS 수신, 같은 현재10/11 Root 요청/응답·누계2/종료2·재생성 없음, 현재 Player 전체/known1/server/Core/87BYTE 옵션 정체성을 보존했다. 기록은 Root 송신18BYTE 두 건/수신23BYTE 두 건에 각21BYTE 접두를 붙인166BYTE였다. game quit·native close 모두 종료 코드0, 서버 TCP 반납·UDP 재사용·pageerror0이었다. 현재 창에서 프로세스/require는 undefined다. E1715의 첫 앱 종료 지연은 이 실행에서 재현되지 않았으며 원인을 확정하거나 수정 완료로 표시하지 않는다.

새 x64 배포판 `elecpj/out/e1716-natural-package/build-GkEzxx/Netstorm-win32-x64/Netstorm.exe`도 같은 검사(`e1716-natural-packaged/report.json`)가 ok:true다. Root TCP53528/UDP59964·제품 UDP12는61541/63217이며 재초기화·두 앱의 Root10/11·원래 Player/Core 보존·166BYTE·각 종료0·포트 반납을 모두 확인했다. 패키징/아이콘/자산 검사도 통과했고 배포판 Tutorial1 캡처를 직접 확인했다. 대응표210행은 port90·adapt23·partial4·todo80·skip12·−1이다. 정기 웹 Node26 v26.13.0 전체는7,146/7,146·803.766784초·종료0, 실패/취소/미실행0이다(`webpj/extracted/e1716-node26-full.log`). 실행 전후 소스/번들 SHA-256 일치를 확인했으며 고정은 해제했다. 다음 웹 전체는 E1720 Node26→Node22다. 제품 웹 번들은5,917,911BYTE, Electron 번들은6,288,325BYTE다. 최신 Electron 전체는 E1712~E1714 849/849이고 다음은 E1717이다.

## 남은 범위

LAN 메뉴/로비 EL-9c, Runtime의 Run/ChallengeLogin·메타 장면 EL-9d, 일반 LAN 전투/Source 인계·저장/재접속 EL-9e는 남는다. 이 단위의 소켓/기록/생성 수명 검증을 자연 LAN 게임 플레이 완료로 세지 않는다. 동일 앱 재초기화에서 기존 EditState/이름 UI의 WeakMap 소비자도 이전 Client 물리를 보관하는 코드가 있어, E1717(EL-8f)에서 실제 편집 진입/재진입을 확인하고 수명 정리를 연결한다. 현재 실제 재초기화 증거는 메인 메뉴의 열린 전송에 대한 것이다.
