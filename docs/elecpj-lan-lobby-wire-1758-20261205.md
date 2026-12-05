# E1758 — LAN 대기실 제어 포장과 불변 광고 경로

EL-9c4a를 제어 wire/경로 선행(a1)과 실제 TCP/MOD 합의 본체(a2)로 나눴다. 이번 단위는 NRL1 포장·고정 BYTE 필드/문자열·광고 포트와 LanBattleRoutes만 이식한다. LanBattleLobby 전체는 partial이며 제품 대기실/시작을 완료한 것으로 세지 않는다.

## 실제 CPP 함수와 JS 경계

lan-lobby-wire.js는 LanBattleLobby.cpp의 Envelope/Read/Put/Text/Name/Ports/Copy/Peer/AdvertisedPort를 옮겼다. 원문4BYTE 프레임 뒤 NRL1·명령BYTE·자기 게임 광고WORD 포트를 작성한다. 제어 Join/Roster/Start/Acknowledge/Reject는 Native 게임 명령과 별개이며 같은 종류0x87은 별도 대기실 포트에서만 사용한다. Zone의15BYTE 헤더/71BYTE 참가자 폭도 같은 상수로 제공한다.

비정렬 little endian/폭0·하위 BYTE 절삭·인접 stale 저장소·첫 NUL/범위·원문 이름1~31BYTE/제어문자·분리된 두1..65535 포트·고정 필드의 종료 NUL만 쓰기·peer IPv4와 광고 게임 포트·마지막 콜론 뒤 매 단계 상한을 유지한다. 이름은 이미 부호화한 좁은 BYTE 문자열이며 Unicode 해석/표시 codec은 caller의 책임이다. C++의4BYTE 초과 shift 미정의 동작은 JS API 범위에 포함하지 않는다. 포장의16bit 길이/포트 절삭도 그대로이며 실제 유효 전송 범위/역할/단계 검사는 후속 transport/receiver가 맡는다.

LanBattleRoutes는 넓은 입력 포트를 WORD로 자르기 전에 최대8명·0/중복 subscriber·1..65535 포트를 검사하고 ID 오름차순의 독립 사본을 고정한다. 같은 포트의 다른 ID는 허용한다. find는 이진 검색하며 없으면 null이고 resolve는 기존 Native 포트 DWORD의 모든 비트를 유지한다. entries는 같은 불변 목록이며 JS에서는 배열과 각 항목을 동결해 caller 수정/별칭을 막는다.

## CPP 직접 관측

콘솔 probe는 수정 없는 LanBattleLobby.cpp를 같은 번역 단위에 포함해 그 지역 함수 자체를 호출하고 LanBattleRoutes.cpp를 직접 컴파일한다. 실제 CPP 라이브러리/decoder DLL과 링크하지만 Host/Join/Poll·소켓·게임·World·시각·난수를 실행하지 않는다. CPP 제품·원본/CD·기존 fixture를 수정하지 않았다.

82입력/82행은 모든 제어 번호와0/255 enum·빈/상위 BYTE payload·65,530BYTE payload의 길이 절삭, 비정렬0~4BYTE 읽기/쓰기·끝/부족 범위와 변경 입력 전체, NUL/빈/종료 없는 문자열·짧은/정확한 폭·stale/중간 NUL 복사, 이름 길이/제어/상위 BYTE, 넓은 포트/중복, 실제 peer 네BYTE/게임포트, 광고 주소의 마지막 콜론/상한/긴 숫자, 경로 빈 목록/역순/동일 포트/조회 없음/상위 DWORD/중복·0·범위/최대8·초과9를 포함한다.

기대값은 CPP stdout의 반환·예외 종류·변경된 전체 BYTE이며 JS는 같은 입력만 재생한다. 호스트 언어별 오류 문구는 예외 종류로 비교한다. 힙 마스크/기대 fixture 재생성은 없다. 초안을 먼저 대조한 뒤 새 fixture를 wx로 동결했다. TSV SHA-256은 a1af3bfe1f616d2fd1b69a130f76c6d03b640de5f49282d59ae74bbd5407984f이며 JSON은 실제 CPP/헤더·링크 라이브러리·EXE/DLL·probe/collector/CMake/입력 재생기 해시를 기록한다. checkout은 LF/원시 BYTE를 고정한다.

```powershell
cmake -S elecpj/tools/lan-lobby-wire-oracle -B elecpj/out/e1758-lobby-wire -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1758-lobby-wire --config Release
node elecpj/tools/lan-lobby-wire-oracle.mjs elecpj/out/e1758-lobby-wire/Release/lan-lobby-wire-oracle.exe 새TSV
node --test elecpj/tests/lan-lobby-wire.test.mjs
```

## 검증과 후속

집중3/3(0.1340512초), Node22 집중3/3(0.1768242초), 기존 TCP/MOD/실행 장부/wire·대응표/경계·웹/EL 분리 관련56/56(3.9769267초)을 통과했다. 소유권 추가 검사는 caller 입력/불변 목록 수정·기존 DWORD fallback·payload 소유 복사·NUL 뒤 stale 보존을 확인한다. 관련 TCP 시험은 기존 실제 로컬 OS/MessagePort 경로도 포함하며 CPP wire 관측의 소켓 미실행과 구별한다. 실제 GUI 게임·공격/포획/희생/승리는 수행하지 않았다.

lint와 최종 전체 빌드53.363/19.317초도 통과했다. 순수 선행 모듈은 아직 제품 대기실 caller에 연결하지 않아 Electron 번들은6,398,653BYTE로 유지한다. 공유 웹 소스는 바꾸지 않았다. 최신 정기 전체는 E1756 Electron1,007/1,007·웹 Node26 7,171/7,171이며 다음 Electron 전체는 E1759, 웹 Node26/22는 E1760이다. 이번 단위는 집중/연관·분리·lint/빌드만 실행했다. 로그는 Git 제외 elecpj/out/e1758-{cpp-configure,cpp-build,draft-focused,focused,node22,related,lint,build}.log다.

대응표211행의 LanBattleLobby를 todo에서 partial로 바꿨다. LanBattleRoutes는 별도 분모 행이 없어 이 선행의 출처로 기록한다. 전체는 port99/adapt25/partial5/todo69/skip12/-1이며 공유 경계57파일/직접 throw29곳·15파일은 유지한다. 다음 a2는 같은 Client의 실제 Player/수명/시계와 별도 registry·TCP를 빌려 MOD 구성 합의, 실제 명단/광고 포트·고정 Zone·ACK/drain·한 번 인계·거부/timeout·반납을 연결한다. 제품 메뉴/선택/로비 화면과 Native 전투 인계는 c4b/c3c4b~c 및9d~e에 남긴다.
