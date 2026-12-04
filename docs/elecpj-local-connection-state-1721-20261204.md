# E1721 발견/로컬 주소의 실제 Challenge 접속

EL-9c3a의 첫 하위 단위 c3a1로 `MetaConnectionRuntime`의36/38 몸체와 실제 TCP11 연결을 구현했다. 같은 Client의 UDP66h가 현재36을 쓴 뒤 제품 연결 몸체를 실행하고, 실제 내장 Root에 접속한다. State34/35 검색·일반 상태 분배기의 공통 확정·메뉴/메타 UI는 다음 단위다. LAN 전체 완료를 뜻하지 않는다.

## 원문과 처리 순서

근거는 `cpppj/src/client/MetaConnectionRuntime.cpp` 커밋 `9580902335535eccdfbb32b25b04b32f8f108d2a`의 `Run`36/38과 `CampaignTransportServices.cpp`의 주소 형식이다.

- 36: 현재36 계약→Local TCP/IP server found 안내→현재 UDP12/연결13 닫기→현재144BYTE의+8 NUL 주소/+0x30 포트 재조회→Challenge TCP11 접속→next26와 next+0x34=1이다. 접속 bool false도 다음26을 예약하며,26을 접속 성공으로 간주하지 않는다. 주소는 UTF-8 대체 문자가 아닌 원문 좁은 BYTE로 읽는다.
- 38: 실제 로컬20BYTE 조회→family0이면 로그인 실패 안내/요청20→그 외에는 IP:port에서 포트를 제거한 주소와 현재 설정 포트로 TCP11 접속→immediate26/+0x34=1이다. SPX 오류도 원문 주소 형식 경계에서 전파한다.
- 현재/다음/즉시 외의 phase·old 공통 확정은 바깥 분배기 책임이다. 원문 한 몸체를 generator로 보관하고 동기 대조/비동기 장치 실행기가 공유한다. 비동기 실행기는 Promise 장치만 기다리며, 실제 owner 폐기/현재 명령 교체가 있으면 이전 명령의 다음/즉시 쓰기를 거부한다. 이는 호스트 비동기 경계의 어댑트다.

## 실제 C++ 관측

`elecpj/tools/native-local-connection-oracle`은 기존 Release `netstorm.lib`에 있는 실제 Client와 MetaConnectionRuntime을 사용한다. Client를 자산 없이 생성한 초안은 필수 SurfaceStorage 조회에서 실패했다. 실제 Client를 격리 사용자 경로/음향·모드 비활성/창 모드/1프레임으로 자연 시작해 필요한 자산 물리를 준비했다. 원본 실행 파일을 실행하거나 원본 자료를 수정하지 않았다. HJOW-Athlon의 AGENTS 창 실행 예외를 적용했다.

초기 자연 시작 뒤의 도구는 현재 Source 공개가 빠져 UDP 닫기에서5행 후 중단됐다. 실제 ClientPacketSources에 Runtime을 공개하고 같은 Client의 실제87BYTE 옵션을 빌리도록 보강했다. 최종 실제11행을 얻었으며 동일87BYTE 대여 보강 뒤 재실행도11행 바이트 동일이다. 시작/자료/자기 Cache·Saves 외에 임의 World/loaded/known/server 성공값은 넣지 않았다. 각 사례의 State 배열은 명시 단위 입력이며 실제 게임 승리/입장을 만들기 위한 조작이 아니다.

실측은 `local-connection-state-cpp-20261204.tsv`, SHA256 `5996d4a823918981f1875bdde3997445e13c926b9a468c8497b515297eaeffdb`다. 원문·라이브러리·생성기 해시는 옆 JSON에 있다. 현재 계약·안내 실패·현재 UDP 닫힘/보존·중간 주소/포트 변경·NUL 부재·80BYTE 경계·실제 로컬 IPv4와 전체 current/next/immediate144BYTE를 JS와 대조했다. 공개 IPv4 입력은 기존 C++ LAN 정책이 접속 전에 거부하며 로컬38의 실제 접속 대상은 자기 호스트1번 포트다. 외부 도메인명을 입력하지 않고 숫자 거부 주소와 자기 호스트만 검사했다.

## 실제 소켓과 수명

집중20검사에서 실제 UDP66h→borrowed12 닫기→TCP11/다음26, 실제 호스트 IPv4/현재 설정 포트→TCP11/즉시26, 조회/접속 중 최종 반납·현재 명령 교체·동기 안내 callback의 반납 거부를 확인했다. 같은 Player/Core/server/Node/현재 State 물리를 사용한다. 동기38 family0/SPX와 비동기 선택 오류도 별도 검사했다.

최종 관련75/75, 16947.9035ms(`elecpj/out/e1721-related-final.log`), lint·제품/host 빌드를 통과했다. 전체 주기는 E1720의 Electron877/웹 두 런타임 각7,146이 최신이며 다음 Electron은 E1723·웹 Node26은 E1724다. 제품 WWW/웹 번들은 바꾸지 않았다.

## 서버 선기동 뒤의 UDP 공유 보정

첫 개발 창 검사 `e1721-root-connection-development`는 Root TCP65126/UDP49829를 먼저 연 뒤 Client의 동일 UDP bind가 false라 실패했다. 자기 소켓 독립 관측에서도 서버 최초 reuse=false이면 후발 Client reuse=true의 bind가10013, 최초 reuse=true이면 성공이었다. 다른 채팅의 TCP 점유로 분류하거나 다른 프로세스를 종료하지 않았다.

원문 Root SocketDevice는 첫 bind 실패 뒤에만 reuse를 설정한다. 현대 Windows의 wildcard 공유에는 먼저 연 소켓에도 reuse가 필요하다([Microsoft의 Windows Server2003 이후 표](https://learn.microsoft.com/en-us/windows/win32/winsock/using-so-reuseaddr-and-so-exclusiveaddruse)). Node의 [현재 버전 libuv UDP 구현](https://raw.githubusercontent.com/nodejs/node/v26.13.0/deps/uv/src/win/udp.c)도 전달된 reuse 옵션을 실제 setsockopt에 적용한다. 독점 옵션이 원인이라고 추정해 수정하지 않았다.

기본 RootSocketDevice와 원문 커널/프로토콜/충돌 판정은 유지했다. LAN worker의 `createRootServerDevices` OS 어댑터만 첫 bind부터 `openDatagram(port,true)`를 호출하도록 했다. main 내부의 고정 lan 인자에서 선택하며 renderer에 옵션/Node 권한을 추가하지 않는다. accept/detach의 새 장치에도 같은 정책과 기존 close 추적을 적용한다. 실제 준비/오류 반환은 그대로다.

서버 선기동→후발 Client가 동일 탐색 포트에 bind→명령0 broadcast→실제 Root 명령1/TCP port 응답 회귀가 통과했다. 기본 장치의 기존 bind 충돌·오류 보존 검사도 통과했다. 이 정책은 LAN 호스트에 공통 적용하지만 Linux/macOS 실물 검증은 기존 EL-11에 남는다. C++ 자체 SocketDevice는 수정하지 않았으며 C++ 교차 접속 조건은 EL-9g에서 별도로 검증한다.

## 실제 창 검사와 잔여 경계

최종 개발 `elecpj/out/e1721-root-connection-development-final/report.json`은 ok:true다. Root TCP50476/UDP59989를 먼저 열고 두 실제 OS 표시 창이 `192.168.0.94:59989`에서 받은 실제 Root 공지를 사용했다. 현재36/다음26/+0x34=1과 실제 TCP11:50476, 기존2개 뒤 세 번째 실제 연결을 확인했다. UDP12는 닫히고 같은 Player/Core/known1/server/owner를 유지했다. 두 앱 종료0·TCP 반납·기존166BYTE 기록 보존·오류0이다.

새 x64 배포판은 `elecpj/out/e1721-root-connection-package/build-yBiauM/Netstorm-win32-x64/Netstorm.exe`다. 포장/아이콘/자산 검증과 실제 두 창 결과가 모두 통과했다. Tutorial1은 브리핑만 유지하고 World/AI 프레임을 멈췄다. 공격·포획·희생·승리 재현은 수행하지 않았다.

실제 Root가 보낸 응답만 사용하며 GUI에 현재36/접속 성공 flag를 쓰지 않는다. 검사 UI callback은 제품36 몸체를 실행하고 진행 문구/Promise를 기록한다. 일반 Gump의 접속 화면·공통 State 확정/프레임·Challenge 로그인은 아직 연결 전이다. EL-9c/9d와 종료 지연 원인 EL-5a1b는 미완료로 유지한다.

배포 결과 `elecpj/out/e1721-root-connection-packaged/report.json`은 ok:true다. 서버 선기동 TCP51313/UDP61174 뒤 두 앱이 실제 `192.168.0.94:61174` 공지를 받아 TCP11:51313에 접속했다. 각각 실제 연결3개/기존 닫힘2개·현재36/다음26/+0x34=1·같은 Player/Core/known1/server/owner·UDP12 닫힘·renderer 오류0·정상 종료0이다. 자기 PID의 두 OS 표시 창 핸들 모두 비영이며 기존 네 Root packet/166BYTE 파일도 유지했다. 배포판 Tutorial1 브리핑 캡처도 직접 확인했다. 임의 State/성공 flag를 GUI에 쓰지 않았다.

최종 Electron 번들은6,296,135BYTE·SHA256 `0da1eca3b223b2546166c1f0a6abdf48baf8db3249943a66457442d4b02c49ce`다. WWW 소스 `44355e1374faa68e31c132e280eea6ca087e95baaeaec7f9c095859e3ff1262a`와 웹 번들5,917,911BYTE·`fc24ead709e9e6dcd82f210a58a9f040be8682c471968401d4d7fff1a9b30012`는 그대로다. 대응표210행의 수(port91/adapt25/partial4/todo77/skip12/-1)는 같고 Meta Runtime은 부분 이식으로 유지했다. 대응표/최종 CPP fixture 관련7검사도 통과했다(2619.3809ms).

이번 실제 창에서30초 종료 지연은 없었다. SourceCurrent·OS 오류를 근거로 자기 UDP 공유만 보정했으며 다른 채팅의 파일/프로세스/TCP 포트를 변경하지 않았다. 다음 E1722는 c3a2 검색34/35, 이어서 c3a3 공통 확정/프레임이다. 전체 목표는 미완료다.
