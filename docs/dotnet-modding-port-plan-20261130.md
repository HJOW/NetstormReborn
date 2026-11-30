# dotnetpj MOD 이식 계획 — CPP 최종 단계 동기화1430

2026-11-30 사용자 요청의 CP-POST-MOD-1이다. CPP CP-MOD-1~5가 제품1428·배포1429에서 끝난 뒤 DN의 MOD-1~5를 아래 세부 단위로 나눴다. **이번 완료는 계획 동기화뿐이다. DN 제품1.274의 사용자 중지·기존 이식 기준1323/오라클1322·복원 순서는 유지하며 DN 엔진/바인딩/관리/LAN MOD 구현과 실행 검증은 미완료다.** DN 코드를 수정하거나 빌드·게임 실행하지 않았다.

CPP가 실제 구현한 [대응표](../shared/modding/v0/cpp-bindings.json)와 [1396~1429 이력](../LEFT_JOBS.md#cpp-modding), WB [공통 명세](netstorm-common-mod-api-v0-20261128.md)·[적합성 자료](../shared/modding/v0/conformance/README.md), [LAN-v1](netstorm-common-mod-lan-v1-20261130.md)이 기준이다. CPP 통과 수를 DN 통과 수로 복사하지 않는다. 원본10.78의 네트워크 의미는 [DN LAN 후속 계획](dotnet-cpp-lan-followup-20261126.md)을 함께 따른다.

## 재개 후 의존 순서

사용자의 DN 재개 지시 → 기존 R4/R5 작업판의 복원 순서 → MOD-1 계약 재대조 → MOD-2a/2b → MOD-3a/3b/3c → **R6 실제 세션/입력 소비자 준비** → MOD-4a/4b/4c → MOD-5a1/5a2/5a3 → **R11 실제 TCP와 기존 ID 복구 준비** → MOD-5b1/5b2/5b3/5b4/5b5 → MOD-5c 순이다. 순수 엔진/패키지 검사는 실제 게임 결선 전에 할 수 있지만 장치가 없는 단계를 성공 no-op·가짜 월드/입력으로 완료시키지 않는다.

각 아래 행을 독립 인수인계/로컬 커밋 단위로 삼는다. 규모가 커지면 행 안에서도 먼저 근거/순수 경계 → 실제 소비자 → 실제 관문으로 나누고 상태를 갱신한다. CPP와 다른 DN 장치 수명·관리 ABI·배포 형식은 별도 설계하며 공개 계약만 같게 맞춘다.

## 단계 대응과 완료 기준

| DN 미완료 단위 | CPP 완료 근거·재사용할 소스 | DN 작업·선행 조건·완료 기준 |
| --- | --- | --- |
| MOD-1-CP 계약 재대조 | CP1396 [ModContract](../cpppj/src/platform/ModContract.h)·[CPP 대응표](../shared/modding/v0/cpp-bindings.json) | 기존 MOD-1/E1470 완료는 유지한다. DN 실제 소유자와 공개 root10/명령7/사건4·키/오류·격리 프로필을 대응시키고 공통 JSON/스키마와 자동 대조한다. CP 전용 주소/객체를 DN API로 새로 노출하지 않는다. |
| MOD-2a 네이티브 경계 | CP1301/1397 [ScriptEngine](../cpppj/src/platform/ScriptEngine.cpp)·[QuickJS 출처](../cpppj/third_party/quickjs-ng/provenance.json) | 같은0.18.0 원천을 win-x64 DLL로 빌드하고 얇은 C ABI/PInvoke를 만든다. 엔진 헤더/JSValue를 C# 소비자에 흩뿌리지 않는다. 핸들/UTF8 문자열/JSValue 소유·예외 변환·콜백 rooting·Dispose/반복 생성·네이티브 오류 뒤 생존을 검사한다. CPP 자체 검사6항목에 대응하는 DN 실행 검사와 DLL/엔진 MIT 배포 확인이 기준이다. ARM64/Linux는 미검증 상태를 유지한다. |
| MOD-2b 모드별 VM/한도 | CP1397 [ModRuntime](../cpppj/src/platform/ModRuntime.cpp)·[실행 검사](../cpppj/tests/ModRuntimeTests.cpp) | 모드/미션별 runtime/context를 분리한다. 메모리16MiB·스택256KiB·등록/사건1,000ms를 실제 강제하며 무한 루프/메모리·재귀/예외가 해당 모드만 멈춰야 한다. quickjs-libc/std/os는 연결하지 않는다. 다른 모드·게임·반복 세션/반납 생존이 완료 기준이다. |
| MOD-3a 패키지/파일/로더 | CP1398~1399 [ModPackage](../cpppj/src/platform/ModPackage.cpp)·[ModFiles](../cpppj/src/platform/ModFiles.cpp)·[검사](../cpppj/tests/ModFilesTests.cpp) | `.nsmod.json`과 `Mods/<id>/manifest.json`+정적 모듈을 같은 WB 정규화 원문으로 만든다. 고정 Acorn8.19.0 AST와 UTF8·중복키/경로·정확 버전·1MiB/256KiB/32모듈을 검사한다. bare/URL/동적 import·async/await/import.meta와 Windows 예약명/대소문자 충돌·junction/reparse·상대 경로 탈출을 거부한다. 검증/가져오기/디스크 적재 중 guest0, 메모리 로더 밖 I/O0, 공통 정상/거부 fixture 대조가 기준이다. |
| MOD-3b 최소 전역/격리 | CP1400/1406 [ModIsolation](../cpppj/src/platform/ModIsolation.h)·[ModPrelude](../cpppj/src/platform/ModPrelude.h)·[ModRuntime](../cpppj/src/platform/ModRuntime.cpp) | Date/performance/타이머/Math.random/crypto·eval/Function/생성자 우회/Wasm·Promise/thenable/비동기 handler를 차단한다. 이름만 지워 격리를 판정하지 않는다. 호스트 파일/프로세스/네트워크 권한을 주지 않으며 모드 id/사건별 제한 로그만7차 기록기로 연결한다. UTF16 단독 surrogate·JSON/UTF8 변환을 의미 손실 없이 대조한다. |
| MOD-3c 고정 수학/RNG | CP1401~1402 [고정 번들 출처](../cpppj/assets/modding/v0/math-sources.json)·[ModMathTests](../cpppj/tests/ModMathTests.cpp) | `stdlib-fdlibm-js-v0`의 동일 JS 번들/lock 전이·172상류 고지를 재사용한다. sin/cos/atan2/pow29+256벡터를 binary64 비트(부호0/Infinity 포함, NaN payload 제외)로 맞춘다. native libm·기본 QuickJS Math·float32/허용 오차로 대신하지 않는다. 게임 최초 seed+modId의 FNV-1a/xorshift32를 별도로 쓰며 게임 RNG 소비0과 같은 입력 재현을 검사한다. |
| MOD-4a 조회/사건/세션 | CP1404~1405/1407/1415 [ClientMods](../cpppj/src/client/ClientMods.cpp)·[Runner](../cpppj/src/client/ModSessionRunner.cpp)·[시계](../cpppj/src/client/ModGameClock.cpp) | R6 실제 World/Player/Brain/선택/현재 시계에 연결한다. 조회는 새 값 사본, 실제 사람 로그인/AI 참가자만 번호순으로 준다. sessionStart→결과→tick·종료의 공통 순서/모드별 sequence·공유 경계 스냅샷을 맞춘다. tick은1게임초·경계당 최대1회, 원본 시계 역행은 공개값만 유지하며 Kernel/RNG를 조작하지 않는다. 적재 전 null·pause·종료/전환/재시작의 수명을 확인한다. |
| MOD-4b 실제 입력 장벽 | CP1403/1405/1407 [ModInputBoundary](../cpppj/src/client/ModInputBoundary.cpp)·[검사](../cpppj/tests/ModInputBoundaryTests.cpp) | R6 원래 FIFO/누름·뗌/보조 키로 공통7명령을 예약한다. 사람 입력 순서/39유효칸을 유지하며 쌍을 원자적으로 수용한다. 다음 원래 입력 단계의 로그인·현재 세션·pause/모달/채팅·화면·큐 여유를 재검증한다. 직접 SP/HP/기술/생산을 호출하지 않는다. queued는 게임 행동 성공과 다르며 stale/포화/종료의 결과·늦은 입력 폐기를 검사한다. |
| MOD-4c 양쪽 적합성/off | CP1397/1401/1404/1406~1407/1427 [공통 자료](../shared/modding/v0/conformance/README.md)·[고정 계약 관문](exe/cpp-mod-frozen-contract-1427-20261130.md) | 같은 패키지·정규화 상태/사건/입력열의 WB/DN JSON값·순서·로그·RNG/수학을 대조한다. 모드 꺼짐 상태 덤프/화면 기준과 원래 FIFO 불변을 확인한다. 원본 비교/고정 입력 fixture는 파일 읽기부터 강제 꺼짐이어야 하며 옛 fixture를 바꾸어 차이를 숨기지 않는다. DN 실제 단일 플레이 진입/대기·새 세션 반납 검증이 별도로 필요하다. |
| MOD-5a1 저장/원문 동일성 | CP1408 [ModStore](../cpppj/src/platform/ModStore.cpp)·[저장 검사](../cpppj/tests/ModStoreTests.cpp) | 사용자 루트 Mods/Saves에만 쓴다. 설치/교체는 꺼짐·비실행, 변경은 다음 세션이다. 직렬/원자 쓰기·실제 실패/부분 파일·junction을 검사한다. 옛 오류는 현재 정규화 원문이 같을 때만 끄며 교체/삭제를 덮거나 되살리지 않는다. |
| MOD-5a2 관리 UI/초기화 | CP1409 [관리자](../cpppj/src/client/ClientModManager.cpp)·[관리 검사](../cpppj/tests/ClientModManagerTests.cpp) | 메인/게임 Options 목록·파일 가져오기·켜기/끄기·명시 교체/취소·삭제·마지막 오류를 지원 언어로 연결한다. Reset All 확인/삭제에 설치·활성 설정을 포함하며 CustomMaps/logs 보존 정책과 종료 후 최초 상태를 지킨다. 현재 세션과 다음 설정을 분리한다. |
| MOD-5a3 실제 GUI 관문 | CP1410 [실제17경로](exe/cpp-modding-management-1410-20261130.md) | 실제 OS 파일 선택기/한글 경로·최대8목록·교체 취소/확정·오류 격리/재실행·초기화·쓰기 거부 설치를 DN 배포 사본에서 확인한다. 설치 자산 불변과 사용자 저장만 변경됨을 해시로 검증한다. CP17회를 DN 결과로 세지 않는다. |
| MOD-5b1 LAN 구성 | CP1411 [ModLanConfig](../cpppj/src/platform/ModLanConfig.cpp)·[공통 LAN 계약](../shared/modding/lan-v1/contract.json) | R11 소비자에 맞춰 활성ID/정확 버전/WB 정규화 패키지 SHA256·신뢰 API/수학 바이트 SHA256을 ASCII ID순으로 고정한다. 최대8/4,096B 정규 wire·독립 정상/잘린 접두어/재해시 잘못된 선언과 네 불일치(list/version/content/runtime)를 검사한다. 빈 목록은 guest/불필요 신뢰 자산 적재를 생략한다. |
| MOD-5b2 입장/로비 | CP1412~1413 [Admission](../cpppj/src/client/ModLanAdmission.cpp)·[로비 검사](../cpppj/tests/ModLanLobbyTests.cpp) | Native type1/보관 로그인·최초 Native 프레임 앞에서 별도 preface 합의를 끝낸다. 부분 송수신/상한/기한·OS 준비/합의 준비·Cancel/상대 교체와 불변 세션 인계 수명을 검사한다. 원래 Native wire를 MOD packet으로 바꾸지 않으며 불일치 때 Native receiver/guest0임을 보존 장부로 증명한다. |
| MOD-5b3 실제 전투 실행 | CP1414~1415 [Battle](../cpppj/src/client/ModLanBattle.cpp)·[Snapshot](../cpppj/src/client/ModLanSnapshot.cpp)·[TCP 봇](../tools/cpp_lan_opponent.py) | 동일 고정 원문/초기 post-density seed로 참가자별 로컬 입력 VM을 실행한다. 기본 simul=1/명시0·각 참가자 로컬 포트·로그인14/PlayerKnown 이후만 실행·게임 RNG 추가 소비0을 맞춘다. 실제 p 입력→본인 사제 선택·RNG 표본/참가자·공유 월드/SP를 비교한다. 공통 수학과 입력 계약은 세션마다 유지한다. |
| MOD-5b4a 복구 자료 | CP1416~1417 [Capsule](../cpppj/src/client/LanRecoveryCapsule.cpp)·[codec 검사](../cpppj/tests/LanRecoveryCapsuleTests.cpp) | R11 기존 ID 복구/Native976B 성공 저장과 별도 자료의 세대·digest를 묶는다. 고정 원문/구성/seed/로컬 fault mask·불변 LAN route를 저장하고 복구 시 현재 신뢰 자산·AST를 guest 비실행 재검증한다. 손상/누락/외래 구성·잘린 접두어·재해시 잘못된 필드·일반/off 전환을 검사한다. |
| MOD-5b4b 거래/실제 복구 | CP1418~1420/1426 [Store](../cpppj/src/client/LanRecoveryStore.cpp)·[Client 결선](../cpppj/src/client/ClientLanRecovery.cpp) | 실제 Native 열기 전 guard·pending→976B/nonce 완료·lease/늦은 저장/부분 실패·세대 교차·잠금 삭제·Reset All을 잇는다. 같은 검증976B reader 사본을 쓰며 현재 신뢰 자료 불일치는 guest/Native 진입 전에 거부한다. 거부 정리의 실제 커서/UI/World 반납을 잇고 기존 파일을 지우거나 다시 쓰지 않는다. 새 프로세스 기존 ID 복구·꺼짐·손상 부팅 거부가 기준이다. |
| MOD-5b5 최종 실제 TCP | CP1421~1428 [정상 증거](exe/cpp-mod-tcp-proof-1423-20261130.md)·[로비 거부](exe/cpp-mod-mismatch-lobby-1425-20261130.md)·[복구 거부](exe/cpp-mod-mismatch-recovery-1426-20261130.md)·[고정/오류](exe/cpp-mod-frozen-recovery-1428-20261130.md) | DN 실제 상대 봇을 개발/연결해 정상 MOD/off·생산/건설·기존 ID 복구/서버 인수·로비/게임 네 불일치·관리 교체/삭제·다음 설정 재활성과 로컬 오류 고정을 검증한다. 모든 시도 세대의 Native/receiver/guest 계수와 종료/보존을 수집한다. 원문 송신/수신/Pop→후속 권한 차이는 증거로만 분리하고 객체/SP 차이를 일괄 무시하지 않는다. 새 ID 중도 참가는 추가하지 않는다. |
| MOD-5c 배포/인계 | CP1429 [배포 관문](exe/cpp-mod-distribution-1429-20261130.md)·[배포 스크립트](../cpppj/package-cpppj.ps1) | DN ZIP에 Game/네이티브 DLL·외부 fonts·신뢰 API/수학/Acorn·전체 고지/출처·예제·한국어/영어 안내를 넣는다. 사용자 설치 MOD는 수집하지 않는다. 모든 항목 해시/중복/누락·취소 입력·한글 경로 압축 해제본 MOD/off·오류/복구·설치/보호 불변을 검사하고 DN 인계/로컬 커밋을 마친다. CPP ZIP 성공을 DN 배포 성공으로 세지 않는다. |

## 공통 고정값과 검증 규칙

[contract.json](../shared/modding/v0/contract.json)의 API0.1.0·패키지형식1·핸들러32·사건당 명령8/결과16/로그8·로그1,024 UTF16단위·메시지65,536B를 단일 기준으로 읽는다. 설치8·패키지1,048,576B·모듈262,144B/32개·등록/사건1,000ms·모드16,777,216B/스택262,144B·tick1게임초도 같다. 공개 오류/명령 이름과 허용 키를 복제한 별도 DN 방언을 만들지 않는다.

초기 벤치마크의 native Math 교체 제안은 **최종 CP1401의 동일 고정 JS 번들**로 구체화됐다. float32로 차이가 사라진다는 옛 측정을 binary64 적합성 통과로 해석하지 않는다. DN bridge의 JS↔C# 값 복사·UTF16/UTF8·JSON 경계도 새로 검증한다. INFO는 경고/오류가 파일을 열기 전까지 메모리 활동 기록이며, 정상 INFO 파일 부재를 모드 실패로 판정하지 않는다.

실제 게임 검사는 사용자 지시 범위를 따른다. 사제 포획/희생·특정 적 공격·승리는 캠페인1-1~1-5/스커미시의 아군 AI 활성화로만 자동 재현하고 다른 스테이지는 사용자 확인으로 남긴다. 진입·대기·생산·건설 검사는 진행 가능하다. 물리 입력/실물 LAN·OS/ARM·자연 완주 등 명시된 사용자 확인은 건너뛴다. 원본·기존 fixture를 수정하지 않고 각 DN 단위의 최초 실패/교정/실제 실행 범위를 보존한다.

MOD 전체 완료는 DN에서 위 미완료 행을 구현·검증한 뒤에만 표시한다. [DN 작업판](../LEFT_JOBS.dotnetpj.md#dotnet-modding)의 MOD-PLAN-CP 완료는 이 문서와 대응표를 마련했다는 뜻이다. CP-POST-MOD-2의 제작자 문서는 다음 작업이며 그 문서에 DN 미지원 상태도 명시한다.
