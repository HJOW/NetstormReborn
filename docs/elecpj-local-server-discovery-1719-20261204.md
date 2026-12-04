# E1719 로컬 서버 검색과 같은 Client의 66h 수신

`RawLocalServerDiscovery`의 OS 없는 몸체와 `ClientCampaignTransport`의 66h canonical 수신기를 옮겼다. 현재 `ClientLocalStateGlobals` 토큰/별도 두 double 기한·다섯144BYTE State와 같은 CRT를 빌린다. `MetaConnectionRuntime`의 TCP/UDP 공통 등록표에 등록하며 게임 성공 표식이나 별도 Player/Core를 만들지 않는다.

## 원문과 호출 관계

- 기준 `cpppj/src/o/RawLocalServerDiscovery.cpp` 커밋 `eb680d67dbde6bbe7e909b34989f7820261a0be9`. `Begin`은 open→새 wall×1000의 signed64 절삭 하위DWORD srand→네 rand lowBYTE의 토큰→첫 송신 순서다. `Start`는 안내→Begin→새 wall+5→다음 rand의0.500~0.599 지연+다른 wall→팔레트→immediate35다.
- `Continue`는 재송신을 먼저 검사하고 만료 때 searchEnd를 먼저0으로 만든 뒤 실제 서버 존재를 묻는다. 서버가 없으면 immediate37/next35, 있으면 새 wall+4/next35다. 미선택 장치 조회나 Request 진단을 추가하지 않는다.
- `ClientCampaignTransport.cpp`의 66h `004b8a10`은 version1/길이12/빈 observer와 nullable canonical F를 등록한다. 별도 Meta/World/known 조건이 없다. 명령1에서 현재36을 먼저 쓰고 현재 sender의 실제20BYTE IP:sourcePort를 조회한다. 주소+NUL 기록 뒤 packet+8을 다시 읽어 current+0x30에 쓰고 현재 State Run을 호출한다. packet과 current가 같은 물리인 경우도 이 순서를 지킨다. 그 외 명령은 signed32 토큰이 작을 때만 wall+12다.
- `CampaignTransportServices.cpp`의 주소 형식은 IP가 전부0이면 `*:port`, 아니면 IPv4:port이며 SPX family6만 거부한다. DNS를 추가하지 않는다.
- 일반 Fort의 `UberEditor.inc`→`UberLan.inc`의 `OpenLanChoice`/`StartLanLobby`는 별도 `LanBattleLobby` 제어 프로토콜과 MOD 구성/경로 합의를 쓴다. 원본 State34/35 검색→36 발견 주소 접속→37 서버 시작→38 실제 로컬 IPv4 조회/Challenge 접속과 같은 기능으로 간주하지 않는다(E1720에서38의 실제 본문을 추가 확인).
- `NativeLocalServerLaunch`의 원문은 State37에서 closeDiscovery 뒤 외부 R.exe의 여섯 후보를 찾는다. elecpj는 외부 R.exe를 배포하지 않으므로 다음 단위에서 내부 `LocalRootService`로 어댑트해야 한다. 원문 다음/즉시 상태와 실패 경계는 유지해야 한다.

## 대조 방법과 결과

게임/원본 실행 파일 없이 CMake 도구 `elecpj/tools/native-local-discovery-oracle`로 복원한 `RawLocalServerDiscovery.cpp`와 `CrtRandom.cpp`를 직접 컴파일했다. 실제 출력51행을 `local-discovery-cpp-20261204.tsv`에 저장했다. SHA256은 `6a317e88e05a66e9ba2bbfdd16937ba270cebd631ad2f4b52254c05290e18ac2`이며 생성기·원문 해시/커밋은 옆 JSON에 있다. 기대 결과를 JS로 생성하지 않았다.

대조 범위는 packet0/1/최댓값·같은 가변 공지의 세 송신·음수/0/NaN/무한대/signed64/lowDWORD 시드·각 장치 실패 직전과 부분 쓰기·독립 wall 호출·재송신/만료/서버 존재 조합·송신 중 현재 전역 변경·signed 토큰 경쟁·135/136BYTE 주소·중간NUL·짧은 실제 packet·packet/current alias·주소/Run 오류다. double은 저장한 IEEE 비트, 세 State는 전체144BYTE, 장치는 진입 직전 현재 값으로 비교했다.

실제 OS UDP/MessagePort 검사에서도 같은 Runtime/TCP 공통 등록표로 경쟁 검색과 공지를 수신했다. recvfrom의 실제 peer sourcePort, current36와 TCP port, 같은 Node/Player/Core/server 보존, depth/pin/진행 guard 복구를 확인했다. 선택한 State36 UI가 미연결이면 오류를 그대로 전파한다. NULL canonical 경쟁 분기는 주소/UI를 조회하지 않으며 공지 분기는 현재36 뒤 실제 주소를 요구한다.

관련31/31(`elecpj/out/e1719-related.log`, 6817.6176ms), lint, 제품/host 빌드는 통과했다. 개발/배포 실제 창 결과도 아래와 같이 통과했다.

## 남은 일과 완료 범위

완료는 EL-9c1 검색 몸체/Client 수신이다. State34/35의 UI/비동기 UDP open 경계는 아직 제품 메뉴에 연결하지 않았다. 이식한 몸체의 `open`은 원문처럼 동기 장치다. 실제 Promise open을 완료 전에 성공으로 간주해 전달해서는 안 된다. 로비 UI·내부 서버 시작·검색 상태 부모·State36 연결·전투 진입은 후속 단위다.

LAN UI의 부모 EL-9c와 종료 지연 원인 EL-5a1b는 미완료다. 다음 정기 전체 검사는 E1720에서 Electron→웹 Node26→Node22를 실제 GUI와 겹치지 않게 수행한다. webpj 제품/번들은 변경하지 않았다. 원본 게임/전투/포획/희생/승리 재현은 실행하지 않는다. 다른 채팅의 dotnetpj 변경/프로세스/포트는 보존한다.

## 실제 창과 배포판

개발 `elecpj/out/e1719-discovery-development-final/report.json`은 ok:true다. Root TCP53790/UDP52562, Client UDP58567/58570에서 실제 두 창을 확인했다. 실제 peer의 sourcePort58568/58571과 current36/TCP53790을 수신했다. 두 앱 모두 같은 Player/Core/known1/server/Node를 유지했고 콜백 guard/depth가 복구됐다. 종료0·TCP 반납·UDP 재사용·오류0이며 기존 Root 요청/응답 네 packet/166BYTE 파일도 동일하다.

새 배포판 `elecpj/out/e1719-discovery-package/build-GVYKqL/Netstorm-win32-x64/Netstorm.exe`는 포장/아이콘/자산 검증을 통과했다. `e1719-discovery-packaged/report.json`은 ok:true이며 Root TCP54033/UDP54039, Client UDP57349/51937, peer sourcePort57350/51938로 동일 결과다. 자기 PID의 OS 표시 창 핸들 둘 다 비영이며 renderer process/require는 undefined다. 실제 Tutorial1 브리핑만 유지하고 World/AI 프레임은 멈췄다. 배포판 캡처에서 브리핑 표시도 직접 확인했다.

첫 개발 검사 `e1719-discovery-development`는 수신 오류 확인 뒤 Root 검사를 배치해 실패했다. 원문 지연 FIFO가 예외 난 현재 항목을 보존하므로 다음 pump에서도 같은 선택 오류가 발생했다. 제품/FIFO/성공 상태는 변경하지 않고 UI 미연결 수신을 마지막 단계로 옮겼다. 명시 packetRecord.close 뒤 오류를 현재 FIFO에 남긴 채 정상 최종 Client 반납이 정리하게 했다. 최종 개발/배포 모두 이 순서로 통과했다. 첫 실패는 통과 횟수에 포함하지 않는다. 거대한 data URL 번들은 별도 산출물로 남기고 오류 stack의 inline payload만 이름으로 바꿔 출력한다.

최종 Electron 번들은6,292,406BYTE·SHA256 `58d3fdd7fd17d0c770adc37b0cbc6ae916f8c3eb38ab9af4a2b6efcc1708b720`이다. WWW 소스 SHA256 `44355e1374faa68e31c132e280eea6ca087e95baaeaec7f9c095859e3ff1262a`, 웹 번들5,917,911BYTE·SHA256 `fc24ead709e9e6dcd82f210a58a9f040be8682c471968401d4d7fff1a9b30012`는 E1716과 같다. 대응표210행은 port91/adapt23/partial4/todo79/skip12/-1이다. 이번 포트 점유 충돌이나30초 종료 지연은 관측되지 않았으며 기존 종료 원인 미확정 항목은 닫지 않는다.
