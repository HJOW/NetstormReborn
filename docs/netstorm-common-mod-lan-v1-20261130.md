# NetStorm MOD LAN 확장 v1 — 구성과 실행 의미

이 확장은 단일 플레이 공통 [API0.1.0](netstorm-common-mod-api-v0-20261128.md)의 이름·인자·조회 값·원래 입력 의미를 유지하면서 LAN 입장/실행/복구 규칙을 별도로 정의한다. guest의 새 파일·네트워크·OS 기능을 추가하지 않는다. WB와 DN이 이 확장을 구현했다는 뜻은 아니다.

**1428 상태:** CPP의 구성/입장/실행·기존 ID 복구와 실제 TCP5b 관문을 완료했다. 정상 입력/생산/건설/복구/인수1421~1423, 보존 계수/로비·게임 네 불일치1424~1426, 공통 적합성/관리 삭제·로컬 오류 복구1427~1428을 각 원시/검사 범위로 확인했다. 최신1428은 최초 원문/seed·다음 설정/로컬 오류를 분리한 최종6프로세스 종료0이다. 배포5c는1429에서 완료했고 사용자 실물 LAN 확인은 남아 있다. 제작자 안내/추가 예제·동봉 배포는1431이며 [한국어](modding/mod-development.ko.md)·[English](modding/mod-development.en.md)를 참고한다. [1428 근거/최초 실패](exe/cpp-mod-frozen-recovery-1428-20261130.md)·[1426 네 복구 불일치](exe/cpp-mod-mismatch-recovery-1426-20261130.md)·[1425 로비](exe/cpp-mod-mismatch-lobby-1425-20261130.md)·[1423 정상 TCP](exe/cpp-mod-tcp-proof-1423-20261130.md). 저장/reader/guard의 선행 근거는 [1420](exe/cpp-lan-recovery-wiring-1420-20261130.md)·[1419](exe/cpp-lan-recovery-store-1419-20261130.md)·[1418](exe/cpp-lan-recovery-guard-1418-20261130.md)·[1417](exe/cpp-lan-recovery-capsule-1417-20261130.md)이다. [기계 판독 형식](../shared/modding/lan-v1/contract.json)·[독립 구성 벡터](../shared/modding/lan-v1/conformance/config-vectors.json).

## 1. 구성 고정

전투를 시작할 때 다음 미션 설정의 **활성 모드만** 값 사본으로 고정한다. ID는 공통 v0 소문자 ASCII 어휘, 버전은 선행0 없는 세 십진수 부분(최대32자), 최대8개다. ID를 ASCII 오름차순으로 정렬하며 중복은 거부한다. 비활성 설치 목록은 제외한다.

각 항목은 ID·정확한 버전·공통 검증기가 반환한 정규화 패키지 UTF-8 원문의 SHA-256이다. `ModPackageResult.normalized` 전체 바이트를 해시한다. Native `Json::Dump()`로 재직렬화하면 WB의 필드 순서가 바뀌므로 이 문자열을 대신할 수 없다. 소스/메타데이터가 달라지면 같은 버전도 내용 불일치다.

신뢰 API/고정 JS 수학의 실제 원문도 별도 해시로 비교한다. 활성 목록이 비었으면 신뢰 자산을 읽거나 적재하지 않고 해시32바이트를0으로 둔다. 패키지 소스 전체를 네트워크로 전송하지 않는다.

전투 중 Options의 켜기/끄기·설치/교체/삭제는 다음 미션 설정만 바꾼다. 현재 전투의 구성·원문·seed는 유지한다. 고정 입력/오라클에서는 저장소/모드 실행을 생략하는 기존 정책을 따른다.

## 2. 정규 바이트와 해시

모든 정수는 unsigned32 little endian이다. `text`는 UTF-8 바이트 수4바이트와 해당 바이트이며 BOM/종료 NUL을 넣지 않는다. 해시는32바이트 raw 값이고 표시할 때만 소문자64자리 hex를 쓴다.

| 구성 본문 순서 | 값 |
| --- | --- |
| magic4B | ASCII `NSML` (`4e534d4c`) |
| version u32 | `1` |
| apiVersion text | `0.1.0` |
| mathProfile text | `stdlib-fdlibm-js-v0` |
| execution text | `peer-local-input-v1` |
| runtime hash32B | 아래 신뢰 자료 해시 또는 빈 목록의0값 |
| activeCount u32 | 0~8 |
| 항목 반복 | id text, version text, normalizedPackage hash32B |

runtime hash는 `text("NetStorm MOD runtime 1") + text(api 원문) + text(math 원문)`의 SHA-256이다. 길이 접두어로 `ab+c`와 `a+bc`를 구별한다. 전송 구성은 **본문 + SHA-256(본문)32B**이며 전체4096바이트 이하다.

수신기는 길이를 할당 전에 검사하고 지원 버전/프로필·정확한 어휘·개수·순서·중복·본문 해시·후행 바이트 부재를 모두 확인한다. 목록/버전/내용/실행 자료 차이는 각각 `modListMismatch`, `modVersionMismatch`, `modContentMismatch`, `modRuntimeMismatch` 순서로 진단한다. 이 코드는 호스트의 LAN 제어 진단이며 guest의 기존 오류 코드 목록은 유지한다.

독립 기대값은 [생성 도구](../tools/build_mod_lan_vectors.py)의 Python `hashlib.sha256`/`struct.pack('<I')`로 만든다. 기존 WB 정규화 observer/core-probe·observer의 ID만 바꾼 최대8개 사례를 사용한다. Native encoder로 기대값을 생성하지 않는다.

## 3. 각 참가자의 실행

각 Client는 자신의 실제 World/Player/선택/UI 관문을 조회하고 원래 FIFO에 입력을 예약한다. `localOwner`와 선택·UI·잠금 상태는 Client마다 다를 수 있다. 공유 월드 변경은 기존 게임 동작 패킷과 서버/피어 처리기를 따른다. 모드의 눌림/뗌을 다른 Client에 동일 재생하는 새 경로를 만들지 않는다.

LAN 상태의 미션 표기는 `LAN`으로 정한다. 로컬 sessionId/sequence·사건 순서·시계 보유·한도·다음 입력 장벽은 v0를 따른다. seed는 호스트의 실제 전투 초기화 경계에서 복사해 합의하며 게임 RNG를 추가 호출하지 않는다. 전투의 모든 참가자가 같은 최초 seed를 사용한다.

구현할 캡처 위치는 `LoadGeneralBattleWorldBody`의 `PrepareLocalConnectionForState()`가 정상 반환한 직후, 외부 State7 부모가 State8 접속으로 넘어가기 전이다. 이때 호스트의 실제 `RandomGlobals()->Game().State()` DWORD를 한 번 복사한다. 원본에 별도 전투 seed 필드가 있었다는 주장이 아니라 새 확장의 명시 정책이다. `BeginGeneral`의 원래 밀도 초기화/RNG 소비를 먼저 끝내고 `State()`를 읽기만 한다. Native RNG/FortCoreSeed를 덮어쓰지 않는다.

`FortCoreSeed.low16`은 State7 정리에서0이 되며 자기 Fort 수신 또는 로그인 완료의 CoreWrite에서 다시 정해질 수 있다. 비영 값이 될 때까지 입장을 막으면 로그인과 순환 의존이 생길 수 있다. `RawStateWorldCleanup.cpp`·`RawCampaignSessionLogin.inc`·`RawFortCoreWrite.cpp`와 원본005c89b4의 정리/재적재 흐름을 구별한다. 생성 때 설치한 정책의 offer는 캡처 전에는 보류하고, 수신자의 accepted가 합의 seed를 저장한 다음 Native1을 진행한다. 복구는 같은 최초 seed를 재사용한다. 1414에서 이 캡처/합의/실행 결선을 구현했다. 복구의 같은 최초 seed 재사용은5b2c에서 연결한다.

Native LAN 시간 보정은 합법적으로 게임 시각을 뒤로 움직일 수 있다. MOD 공개 `gameSeconds`는 로컬 세션 안에서 비음수 Native 관측값의 최대값을 사용하며, Native가 따라잡을 때까지 직전 공개 시각을 유지한다. 새 실제 World에서만 초기화한다. 사건/tick/직접 snapshot은 같은 공개 경계를 사용하고 Native 시계/delta/동기화/RNG는 수정하지 않는다. 순수 MCP 진단은 유지 관측 수를 읽기만 한다. 1415의 실제 명시0 실행에서 발견한 JS 단조 시각 오류를 이 방식으로 교정했다.

결정론은 같은 정규화 상태/사건/입력열을 주었을 때의 공통 결과로 검증한다. 실제 LAN은 기존 공유 월드/객체/SP 일치와 입력 전송으로 검증한다. 서로 다른 localOwner/UI를 같은 입력이라고 간주하지 않는다.

## 4. 연결 입장 제어 — 전송 기반과 앱 결선

대기실의 NRL 제어 합의에서 목록/해시를 검사하고 전투의 고정 구성을 인계한다. 실제 게임 소켓에서도 Native 연결 type1 통지/로그인 전 입장 검사를 끝낸다. type1은 보관된 로그인/63h를 즉시 송신하므로 검사 완료까지 보류해야 한다.

별도 preface 상태·부분 송신/수신·deadline·거부 이유를 transport에 둔다. 원본 게임 표/aggregate의 프레임을 처리하기 전에 끝내며, 기존 슬롯에 새 명령을 덮지 않는다. 활성 모드 서버는 입장 검사 없는 연결을 Native 처리 전에 거부한다. 빈 구성은 기존 모드 없는 연결 경로를 유지한다. 일치 ACK가 끝난 연결만 원래 네 바이트 Native 프레임으로 진행한다. 거부 응답은 송신 완료 뒤 닫는다.

입장 완료는 OS 소켓 연결 상태와 구별한다. Native State9의 정상9/음수 pending 준비 조회는 `AdmissionStatus`로 합의/Native1을 기다린다. 그렇지 않으면 한 번뿐인 로그인 송신이 차단돼 유실될 수 있다. 기존 `Status`/Registry socket 재사용은 원래 OS 의미를 유지한다. 기존 소켓/버퍼의 `RebindHooks` 인계에는 고정 구성/입장 상태도 따라간다. 실제 packet observer에서 닫는 것만으로 원본 receiver 실행을 막았다고 간주하지 않는다.

대기실은 State7 전에 닫히고 Player span도 재할당된다. 이 수명의 로비 객체를 게임 내내 보관하지 않는다. 게임 소켓의 독립 입장 상태가 초기 접속과 기존 ID 복구에 공통으로 적용된다.

1412의 `ModLanAdmission`/`LocalTcpTransport`는 선택 정책이 있는 새 소켓에만 이 기반을 적용한다. 1413에서 실제 앱/로비의 정책 공급과 고정 원문 인계까지 연결했다. 1414에서 새 실제 게임 TCP 정책 공급·host 준비/합의 seed 저장까지 연결했다. 정책이 없는 기존 전송 경로는 그대로다. magic8B는 `ff fe 4e 53 4d 4c 01 00`이며 두 번째 BYTE `fe`는 원본 마지막 패킷 타입89h 밖이라 Native 버전/타입과 혼동하지 않는다. 헤더16B는 magic8B·kind u32·payload 길이 u32이며 payload는 최대4108B다.

| kind | payload |
| --- | --- |
| 1 Hello | battleId u32, seed u32, flags u32, 구성 wire |
| 2 Welcome | battleId u32, seed u32, flags=0 u32, 구성 wire |
| 3 Confirm | 구성 본문 SHA-256 raw32B, battleId u32, seed u32 |
| 4 Reject | code text(최대32B), id text(최대64B) |

Hello flags의 bit0은 seed 비교, bit1은 battleId 비교다. 수신자의 자체 비교 조건과 OR하므로 상대가 수신자의 복구 검사를 끌 수 없다. 구성 비교 뒤 전투/seed 조건을 확인한다. 서버는 Welcome 송신 뒤 유효한 Confirm 수신까지, 클라이언트는 Confirm 전체 송신까지 Native1을 보류한다. 거부 시 고정 코드/검증된 ASCII id만 허용한다. 구성 네 코드 외 `modBattleMismatch`·`modSeedMismatch`·`modProtocolRequired`·`modInvalidAdmission`·`modAdmissionTimeout`을 사용한다.

서버는 최초2B가 `ff fe`가 아니면 빈 활성 구성일 때만 그2B를 Native 입력에 돌려주고 기존 경로를 허용한다. 활성 모드가 있으면 거부 응답을 보낸다. 빈 구성의 송신자는 기본으로 원래 경로를 사용하고, 확장 상대를 아는 경우 `sendEmptyProfile`로 빈 구성도 명시 합의할 수 있다. 통신 합의를 마친 상태와 OS 준비 상태를 구별하므로 기존 `ReuseConnect`의0/1/-1 의미는 유지된다.

제한 시간15초는 OS connect·호스트 준비 대기·부분 I/O·거부 송신을 포함한 실제 단조 시각이며 게임 pause와 무관하다. `RebindHooks` 뒤에도 같은 노드의 정책/부분 버퍼/제한 시각을 유지한다. 거부는 Native2를 만들지 않는다. Native1 전에 취소된 양수 노드는 자신의 정확한 초기 패킷 토큰만 반납하고, 거부 콜백이 같은 슬롯에 새로 보관한 패킷은 보존한다.

[독립 입장 벡터](../shared/modding/lan-v1/conformance/admission-vectors.json)는 Python struct로 요청/수락/확인/내용 거부의 네 프레임을 만든다. 이는 실제 게임의 로비 결선·MOD 실행·복구 검사 완료를 뜻하지 않는다.

NRL1 envelope의 포트는 각 송신자의 자기 listen 포트다. host는 참가자별 광고를 명단에 보존하며 같은 연결의 후속 ACK에서 바뀐 포트를 거부한다. client는 최초 host 포트를 고정하고 자신의 로컬 listen 설정과 구별해 Native 목적지로 쓴다. 서로 다른 포트의 fresh 실행은1415에서 검증했으며, 원래 복구 후보의 포트 보정과 광고 route 저장은5b2c에서 연결한다.

## 5. 기존 ID 복구 설계 — 후속 구현 대상

원본 `!state.dat`976바이트와 Fort 형식은 유지한다. 사용자 Saves의 별도 자료에 Native 저장과 묶인 전투 식별자/해시·최초 seed·고정 구성/원문·해당 로컬 전투에서 오류로 꺼진 모드를 보관한다. 읽기는 원문/구문/경로/크기와 Native 저장 결합을 검증한 뒤 수행한다. 손상/누락/불일치는 명시 오류로 중단한다.

복구는 같은 기존 subscriber/owner의 원래 State7/8·63h 경로를 사용한다. 새 ID 중도 참가를 추가하지 않는다. 복구 소켓도 같은 구성 입장 검사를 거쳐야 한다.

Native 월드를 복원한 뒤 새 로컬 MOD scope를 시작한다. JS heap·콜백·옛 입력 예약을 직렬화/복원하지 않으며 sequence/RNG는 새 scope에서 초기화한다. 처음 합의한 전투 seed와 고정 원문을 사용하고 `sessionStart`를 발행한다. 이전 전투에서 저장된 로컬 오류 중지는 유지한다. 모드 오류는 그 로컬 실행기만 끄고 다음 설정을 갱신하며 전투 구성의 식별자는 고정한다.

전투 중 교체/삭제한 다음 설정과 복구 원문을 분리한다. 복구용 고정 원문은 사용자의 Mods 목록에 재설치하지 않는다. 오류 저장은 기존 원문 비교 규칙을 따라 교체/삭제된 설치를 덮거나 되살리지 않는다. Reset All은 입장/실행/저장 콜백을 먼저 반납하고 별도 복구 자료도 초기화한다.

## 6. 원본 근거와 완료 관문

정적 근거는 HJOW-Athlon의 2026-11-03 Ghidra12.1.4 정밀 결과다. originals/Netstorm.exe SHA-256은 `a305414cfe0b94494bb32fef2b359e920e9daba225e0821b76aea1f9f8e7d236`이다. 실제 원본 실행 관찰과 구별한다.

| 원본/현재 경계 | 근거 |
| --- | --- |
| Zone slot+1·기존 subscriber 설치 | 원본004b4be0, `extracted/refined/originals/Netstorm.c:143800`; `LanBattleLobby::Zone`의15+71×N 이미지 |
| 기존 ID 재접속·새 ID 거부 | 원본004a7800·004a7510; `RawMissionLogin.cpp`의 일반/63h 입력 |
| 원본 저장976B | 원본004b54e0, `Netstorm.c:144275`; `RawSavedStateWrite/Read.cpp` |
| 로비를 거치지 않는 복구 | 원본004b8cb0, `Netstorm.c:146881`; `UberReconnect.inc`의 RequestBattleReconnect→State7/8 |
| 원본과 별도인 로비 | `LanBattleLobby.cpp` NRL1/0x87·별도 포트/등록표; TakeBattle 뒤 `UberLan.inc`에서 닫힘 |
| 게임 표의 기존0x87 | `ClientCampaignTransport.cpp`; 원본0x87은274B, PATCH 마지막 타입0x89 |
| type1 이전 송신 장벽 | `LocalTcpTransport::CompleteConnection`→`RawConnectionRegistry::SendConnectPacket` |

위 시작/로그인 전 네 불일치·일치 구성 실제 입력/공유 객체/SP·기존 ID 새 프로세스 복구·고정 원문/다음 설정·오류/손상/Reset All·정규화 결정론을1428까지 검증했다. 결과의 단위/버전·실제 실행/창 없는 검사를 혼합하지 않는다. [기존 상대 봇](testing/cpp-lan-opponent-guide.md)과 [최종 고정 복구 도구](exe/cpp-mod-frozen-recovery-1428-20261130.md)의 실행 안내를 따른다. 새 ID 중도 참가와 사용자 실물 LAN 확인의 기존 제외는 유지하며 다음은 배포5c다.
