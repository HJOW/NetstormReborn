# E1720 State37과 내부 서버 시작

`NativeLocalServerLaunch`의 동기 원문 몸체와 elecpj용 내부 서버 시작을 구별해 구현했다. 원문 몸체는 여섯 파일 후보/부분 다음34 쓰기/첫 비영 출처/`lan`, wait0/다음38 순서로 C++와 비교한다. 제품의 `MetaConnectionRuntime.launchLocalServer()`는 외부 R.exe 없이 보호 main `LocalRootService`의 실제 준비를 기다리는 어댑터다. 두 대응표 행 `NativeLocalServerLaunch`·`LocalServerProcess`를 adapt로 판정했다.

## 원문과 플랫폼 차이

원문 근거는 `cpppj/src/client/NativeLocalServerLaunch.cpp` 커밋 `dcf0013e7a637bc1a0d05f33c0fd8d226d7eb08e`, `LocalServerProcess.cpp`·`MetaConnectionRuntime.cpp`의 State37/38이다. State37은 현재37 확인→안내→UDP12/연결13 닫기→rootServerExe 문자열→여섯 후보 검색이다. 각 없는 후보 뒤 next34를 쓰고 첫 비영 파일 출처에서 실제 `program,lan,0`을 호출한 뒤 next38을 쓴다. 공통144BYTE phase 확정은 바깥 Run의 책임이다. 원문 Windows 실행 실패의 bool 반환은 void 부모가 무시한다.

elecpj는 AGENTS 요구대로 외부 실행 파일을 사용하지 않는다. 같은 안내→현재12/13 정리→현재 rootServerBasePort/rootServerBroadcastPort를 읽고 보호 preload의 `localRoot.start`를 호출한다. main은 별도 Node API를 renderer에 공개하지 않고 실제 worker/listener 준비를 기다린다. 준비 성공 뒤 같은 Client가 살아 있고 실제 현재 State가 여전히37일 때만 next38을 쓴다. 준비 실패/Client 폐기/현재 명령 교체는 오류를 보존하고 next38을 쓰지 않는다. 이 비동기 실패 처리는 플랫폼 어댑트이며 원문 void 실행의 실패 무시와 동일하다고 주장하지 않는다.

현재 Promise와 중복 시작을 Runtime이 보유한다. 동기 안내 callback 중 전체 반납·시작 재진입은 거부한다. 최종 Client 반납은 진행 중 시작 완료를 기다리되 폐기한 State를 덮어쓰지 않는다. Root 서버는 main 소유이므로 Client 교체만으로 중지하지 않는다. 최종 앱 종료는 기존 main 정리 경로가 서버·소켓·사용자 작업 폴더를 반납한다.

## 원문/실제 장치 검사

`elecpj/tools/native-local-discovery-oracle`에 두 번째 콘솔 타깃 `local-server-launch-oracle`을 추가했다. 복원한 C++ `NativeLocalServerLaunch.cpp`를 직접 컴파일한 실측18행은 `local-server-launch-cpp-20261204.tsv`, SHA256 `80e5cb2cff626c442343e0d75cde3f23370424c20e947c57dc927a1b6a69e81a`다. 원문/생성기 해시는 옆 JSON에 있다. 원문 실행 파일과 게임 GUI는 이 대조에 사용하지 않았다.

행별 검사는 여섯 후보의 각 위치/전부 없음·기존 next34 보존·첫 비영0xffffffff 출처·각 선택 callback 실패·처음 현재37 계약·callback의 현재 변경·실제 launch 장치 누락과 전체144BYTE current/next를 비교한다. 내부 어댑터는 Promise 준비/거부·미연결 오류를 비교했다. 실제 Runtime/MessagePort/worker/TCP/UDP에서는 현재12/13 정리 뒤 서버 준비·현재/Player 보존·실제 bind 실패와 자기 포트 반납 후 재시도·Client 폐기/명령 교체 중 늦은 결과 차단을 확인했다. 점유 시험은 자기 소켓만 닫았다.

관련37/37, 18311.5813ms(`elecpj/out/e1720-related.log`), lint와 제품/host 빌드를 통과했다. C++ 동기 원문 관측은 제품 외부 실행 기능을 켠다는 뜻이 아니다.

## 실제 창 검사

`NETSTORM_LAN_ROOT_ADAPTER=1` 검사에서는 게임의 실제 자연 Client Runtime에서 보호 내부 서버 시작을 요청했다. 실제 State37 메뉴 요청은 아직 연결 전이며 GUI에 임의 현재/성공 flag를 쓰지 않았다. 이후 원래 Client destroy/init·Root TCP10/11 요청/응답·UDP12/66h 실제 수신·166BYTE 기록·최종 종료를 그대로 검사했다. 실제 Tutorial1은 브리핑을 유지하고 World/AI 프레임을 멈췄다.

개발 결과 `elecpj/out/e1720-root-development/report.json`은 ok:true다. Root TCP55213/UDP51322와 Client UDP57368/57375에서 실제 두 OS 표시 창을 확인했다. 같은 Client/Player/Core/known1/server/Node를 유지하고 두 앱 모두 종료0·TCP 반납·UDP 재사용·renderer 오류0이었다.

새 x64 배포판은 `elecpj/out/e1720-root-package/build-fmbXjE/Netstorm-win32-x64/Netstorm.exe`이며 포장/아이콘/자산 검증을 통과했다. `e1720-root-packaged/report.json`도 ok:true·실제 표시 두 창·두 종료0으로 통과했다. 상세 포트/번들 해시는 전체 회귀 완료와 함께 아래에 기록한다.

## 전체 회귀 및 잔여 경계

E1718~E1720 묶음 Electron 전체와 E1720 웹 Node26→Node22 전체를 GUI 종료 뒤 순차 실행했다. 제품/검사/fixture는 `elecpj/out/e1720-full-freeze.json`에 고정하고 검사 동안 수정하지 않았다. Node22는 기존 별도 런타임이 현재 v22.23.5임을 확인해 자기 결과 폴더에 복사했다(SHA256 `247e9693d316da9857e44990e5e11709f596f18112251b8026ec6eed80bdf38a`). 최종 결과와 고정 해제는 아래에 기록했다.

검색/접속/로비의 UI 부모 EL-9c3/4·메타/전투/재접속은 남았다. State37/38 게임 UI를 검증했다고 주장하지 않는다. 종료 지연 EL-5a1b도 미완료이며 이번 실제 창에서는 지연이 없었다. 원본/CD·webpj 제품·dotnetpj 파일/프로세스/포트를 변경하지 않았다.

배포판 Root TCP55525/UDP62593, Client UDP49397/62950이며 두 OS 표시 창 핸들 모두 비영이다. 최종 Electron 번들은6,293,647BYTE·SHA256 `1c7d79927ca779360f584bb30a6dfc14a6d00bac716b44a7db04de0851ba442f`다. WWW 소스 `44355e1374faa68e31c132e280eea6ca087e95baaeaec7f9c095859e3ff1262a`와 웹 번들5,917,911BYTE·`fc24ead709e9e6dcd82f210a58a9f040be8682c471968401d4d7fff1a9b30012`는 그대로다.

후속 State38의 원문은 단순 대기가 아니다. UDP LocalAddress의 실제 로컬 IPv4를 조회하고 family가0이면 로그인 실패 안내/요청20, 아니면 포트를 제거한 endpoint로 현재 설정 포트의 Challenge 연결을 시작한 뒤 immediate26/+0x34=1을 쓴다. E1719 문서의38 대기 표현을 이 확인에 맞게 고쳤다. 다음 c3에서는 State34/35의 같은 CRT·실제 비동기 open 경계,36의 발견 주소/포트 연결,38의 실제 로컬 주소 분기를 먼저 연결하고 RawMenuMultiplayer·MultiplayerOptionsWindow UI를 잇는다.

E1718~E1720 정기 Electron 전체는877/877, 479801.8431ms로 통과했다(`elecpj/out/e1720-electron-full.log`). 실패·취소·미실행·todo는0이다. 이어서 웹 Node26→Node22를 순차 실행했다.

웹 Node26 v26.13.0 전체도7,146/7,146, 732910.6353ms로 통과했다(`webpj/extracted/e1720-node26-full.log`). 실패·취소·미실행·todo0이며 같은 고정을 유지해 Node22 v22.23.5 전체를 이어 실행했다.

웹 Node22 v22.23.5 전체는7,146/7,146, 824337.1487ms로 통과했다(`webpj/extracted/e1720-node22-full.log`). 세 전체 검사 모두 실패·취소·미실행·todo0이다. 완료 후 고정4,477파일의 SHA256 차이0과 복사 Node22 런타임 해시 동일을 확인하고 고정을 해제했다(`elecpj/out/e1720-full-freeze-result.json`).

고정 해제 후 관측 도구의 초기화 중첩 반복문에 한국어 설명 주석을 보강하고 생성기 소스 해시만 갱신했다. 콘솔 타깃을 재빌드/실행해 실제18행 바이트 동일을 확인하고 해당2검사도 통과했다(239.4681ms). 제품 JS와 번들은 이후 수정하지 않았다. 대응표210행은 port91/adapt25/partial4/todo77/skip12/-1이다. 다음 Electron 정기는 E1723, 웹 Node26은 E1724·Node26→Node22는 E1728이다. 다음 구현은 E1721 EL-9c3a 실제 검색/접속 상태 부모이며 전체 목표는 미완료다.
