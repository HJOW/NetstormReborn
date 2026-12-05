# E1776 Native Join의 직접 수신과 선행 저장 입력 API

`EL-9e1c2c4b1`의 공개 Native API를 완료했다. 같은 실제 Client에서 입력의 뗌/명령 관문→전체 FortDescend 저장→이름 네 비교→40BYTE 지역 생성→직접1bh→Source 선택을 연결한다. 제품의 Guide/Gump 입력 등록과 실제 State7 부모, ViewMeta/next19 및 메타 장면은 아직 연결하지 않았다. 상위 c4b/c4 및 LAN Start 완료로 판정하지 않는다.

## 원천과 실행 범위

- CPP 원천: `NativeJoinTestBattle.cpp`의 마지막 변경 `8defb347c`와 현재 `ClientCampaignTransport.cpp`·`RawStateBattleStart.cpp`. 실제 제품 라이브러리는 CP1448 `36f16c42a` 이후 빌드된 `cpppj/build/lib/Release/netstorm.lib`를 연결했다.
- 공개 CPP `JoinNativeTestBattle`을 그대로 호출한다. 수신 함수를 교체하거나 private 접근을 추가하지 않았다. 같은 Client의 실제 `ReceiveClientBattleStartPeer`·현재 State·Subscriber·`ClientPacketRecord`를 실행한다. Source 선택 callback에서만 관측/중단하거나 빈 값을 반환해 실제 UI 부모 부재 오류를 얻는다.
- HJOW-Athlon의 콘솔 오라클이다. Client 초기화/게임 Run/창·프레임·소켓·음향을 실행하지 않는다. 기록 파일은 자기 `elecpj/out/e1776-files/<고유값>` 사용자 루트에만 생성한다. 원본 디렉터리는 변경하지 않았다.
- CPP 코드/라이브러리/관측 코드/독립 입력/실행물/디코더 SHA는 fixture 부속 JSON에 보존했다. 새 수집 경로만 허용하며 기존 fixture를 덮어쓰지 않는다.

## 변경과 관측

`native-join-test-battle.js`의 `joinNativeTestBattle`은 현재 Subscriber를 보유한 뒤 네 이름을 순서대로 모두 비교한다. 거부 로그의 문자열 순서도 CPP와 같다. 허용된 경우 실제 현재 할당 입력에 대응하는40BYTE를 준비하고 현재 생성자 헤더의 message/protocol/length를 쓴다. protocol bit7 제거·최소 길이4·seed0·주소 NUL을 보존한다. 빈 주소를 먼저 거부하지 않으며,31문자+NUL은 허용하고32문자 다음 NUL은 지역 물리 부족으로 실패한다.

같은 게임 보조 owner에 직접1bh 생성 헤더 `0052ed78/79/7c`를 추가했다. 초기 BYTE/BYTE/WORD는 원본 PE에서 직접 읽어 `1b/01/38`을 대조했다. 현재 수신 등록표를 생성 헤더로 사용하지 않는다. 독립 인스턴스와 일반 World reset에서 변경한 헤더가 유지되는지도 검사했다. 웹에는 이 장기 헤더만 공유한다.

`receiveClientBattleStartPeer`는 기존 실제 순수 수신 몸체를 재사용한다. server/Zone 예약, 기록 요청, 현재 주소·포트·State7과 phase29를 그대로 보존한다. Source 선택은 현재7을 쓴 뒤의 Run 위치에서만 실행한다. Source 선택 실패·미연결 UI 부모가 앞선 부분 효과를 되돌리지 않는다. 직접 호출은 wire38BYTE 절삭·등록표 조회·observer·배송 장부·queue·송신을 추가하지 않는다.

`NetstormNetworkClient.testBattleInput`은 원문의 현재 명령과 release 비트를 읽고, 기존 E1775의 실제 전체 저장 API를 이름 검사보다 먼저 선택한다. `joinNativeTestBattle` API도 같은 Client에 노출했다. 반납 뒤에는 둘 다 실행을 거부한다. 실제 Guide/Gump의 최종 입력 등록은 후속 제품 부모가 맡는다.

## fixture와 검사

CPP25사례의 전체 관측은 `native-join-test-battle-cpp-20261206.tsv` **47,432BYTE,180행**, SHA256 `8e09efb882eb81a6825afa37173964cd404f05ccdf6fa6c5356ffa725ec556de`다. State720BYTE·현재 이름64BYTE·주소64BYTE·server/Zone/포트/Subscriber/요청·선택 호출 시점·실제 기록 파일을 전부 비교한다. 다섯 콘솔 경고도 정확한 위치·문자열·횟수를 검사하며 해당 사례의 warning BYTE를 별도로 비교한다. 물리 부족 오류만 양 언어의 범위 오류 종류로 비교하고 다른 오류 문자열은 실제 값 그대로 대조한다.

사례는 네 허용 이름·혼합 대소문자, 거부/접미사/빈/비ASCII 이름, 빈/31/32/64BYTE 주소, Zone 예약의 낮은/높은 DWORD, 현재 헤더의 최소/최대 길이, 기록 요청/예약/빈 주소, Source 누락·부모 누락·선택 callback의 현재값 변경, storage 없는 거부/허용이다. 별도의 할당 입력 검사에서 실제 지역40BYTE의 전체 hex와 미작성 tail을 비교했다. CPP에서 직접 관측하지 않은 지역 tail의 동일성을 CPP 관측 결과에 합산하지 않는다.

실제 앱 집중 검사는 기존 `prepareNativeFortState`로 NoWorld Client를 준비하고 같은 Gump/Template/파일 장치를 사용한다. release/다른 명령에서는 파일·난수·720BYTE가 그대로이고, 거부 이름에서도 전체 파일 저장을 먼저 마친다. 허용 이름의 Source callback에서는 이미 작성된 실제 파일·phase29·current7·포트를 확인하고 중단한다. 새 World나 전투 성공 플래그를 직접 쓰지 않는다.

- Node26 관련 **98/98**,47.3809692초. 새 집중3개·실제 앱1개·기존 State56+1/준비/전체 저장/실제 Client 회귀를 포함한다.
- Node22 새 집중 **3/3**,0.8276174초.
- 실제 앱 개별 집중 **1/1**,13.2694787초. 거부 안내문은 정상 관측이다.
- 양쪽 lint 통과. 번들·경계·정기 전체 결과는 아래 최종 검증에 기록한다.

처음 비교에서 새 JS 거부 문구의 마지막 두 이름 순서를 잘못 옮긴 점을 수정했다. 첫 검사 입력의 release 비트도 실제 `InputCode.release`를 사용하도록 바로잡았다. 마지막 TSV 열의 빈 BYTE를 일반 `trimEnd`로 제거하던 검사 파서를 마지막 개행만 제거하도록 고쳐 원문 열을 보존했다. CPP 관측 fixture의 바이트는 바꾸지 않았다.

## 최종 검증

- 웹 빌드129.353초, 번들5,926,116BYTE(Git 추적). Electron 렌더러90.921초·host32.563초, 번들6,781,785BYTE(Git 제외).
- 웹 GameAux/번들 갱신 검사14/14,138.1302788초.
- 웹 Node26 전체7,173/7,173,1,055.430302초. 실패·취소·미실행·todo0.
- 웹 Node22 전체7,173/7,173,880.1643027초. 실패·취소·미실행·todo0. 다음 정기는 웹 Node26 E1780·Node22 E1784·Electron E1777이다.
- Electron 대응표211행(port103/adapt25/partial5/todo65/skip12/-1) 원천 일치. 웹1,160행 오류0·기존 제외4행 자동 기록/대응표 밖48파일은 유지한다. 공유 경계57파일·직접 throw29곳/15파일 유지.
- 전체 회귀와 실제 창 검사는 겹치지 않았다. 이번 변경은 표시/프레임 계산을 바꾸지 않아 새 고정 시각 창 검사를 추가하지 않았으며, 최신 E1774 Chromium4/4·세 화면비0픽셀 근거를 유지한다.

첫 웹 전체 호출은 존재하지 않던 webpj/out 로그 경로 때문에 검사 시작 전에 실패했다. 기존 elecpj/out 경로와 오류 중단을 명시해 다시 시작했고, 시작되지 않은 호출을 통과 횟수로 집계하지 않았다.

staged diff 검사는 TSV의 빈 마지막 열을 공백으로 보고 중단했다. 그 열은 빈 진단/빈 파일 BYTE를 나타내므로 삭제하지 않았다. 기존 관측 자료 규칙과 같이 이 fixture만 text 변환/끝 공백 판정에서 제외하고, 새 관측/입력 원문은 LF로 고정했다. 저장된 index BYTE와 fixture SHA를 다시 대조했다. 검사 실패 단계에서 commit은 실행되지 않았다.

## 남은 제품 경계

`EL-9e1c2c4b2`는 실제 Guide/Gump 입력 caller·현재 Source·State7 부모와 ViewMeta/next19를 연결해야 한다. Source 생성이 비동기인 Electron에서는 그 수명/수신 Run 인계까지 확인해야 하며 임의 성공 Source로 대체할 수 없다. c2d의 실제 일반 Session/State7 부모를 선행해 함께 닫는다. 메타 장면은 EL-9d다.

일반 LAN Start의 원문 State7 선행 저장은 E1765 경로를 유지한다. 해당 경로에 FortDescend나 개발자 Join 명령을 임의 삽입하지 않는다. 두 앱의 실제 Start/전송/MOD·복구·배포 검증은 c3/e 및 후속 항목이다. 이번 단위에서는 실제 창이나 공격·포획·희생·승리 시험을 실행하지 않았다.
