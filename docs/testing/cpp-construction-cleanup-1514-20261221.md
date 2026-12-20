# 건설 표시 생성 실패 정리와 전체 회귀 재개 (1514)

2026-12-21 HJOW-Athlon에서 중단된 CP1514를 이어 작업했다. 마지막 디컴파일 PC도 HJOW-Athlon이며 원문 변경·재디컴파일은 없다. 원래 중단 위치는 [1513 추적](cpp-regression-trace-1513-20261221.md)의 `ConstructionVisualSystem_AttachRunDrawKillAndReuse`다.

## 원인과 수정

검사 장면의 TYPE 표는 HP 등 합성 입력만 제공하고 실제 내장 Form 생성자 주소를 빠뜨렸다. 공통 Form 생성 경로가 현재 TYPE의 생성자를 사용하도록 복원된 이후 이 입력은 Form 생성 전에 예외를 발생시킨다. `MakeFormTypeInputs`로 두 판본의 실제 네 Form 생성자 주소를 공급했다. 기존 동작·출력·삭제 단언은 유지했다.

제품의 `ConstructionVisualSystem::Add`도 부분 생성 상태를 잘못 처리했다. `SquidProcessHost::Attach`가 객체 소유권을 Kernel에 넘긴 뒤 Form 생성에서 예외를 던지면 `Form()==0`인 객체가 Kernel과 표시 조회표에 남는다. 기존 catch는 이 객체에 정상 Form 삭제용 `Kill`을 호출해 다시 예외를 던진다. 이후 시스템 소멸자도 같은 객체를 삭제하다 예외를 내므로 원래 예외가 검사 진입점까지 돌아오기 전에 프로세스가 비정상 종료된다.

Form이 생긴 객체는 공통 삭제로 정리하고, Form 생성 전 실패 객체는 새 `SquidProcessHost::DiscardUnattached`로 정리한다. 이 함수는 같은 Host·현재 Kernel 슬롯·Form 없음 조건을 확인한 뒤 Kernel의 가상 소멸 경로를 호출한다. 현재 World의 Runtime 대여는 가상 소멸이 끝날 때까지 유지한다. 건설 표시 소멸자가 버퍼·표시 슬롯·토큰 조회를 함께 반납한다. `Add`는 생성 중 표시를 해제하고 원래 예외를 다시 던진다.

새 회귀 검사는 10.78과 CD10.72의 창 없는 독립 장면에서 현재 ProcessForm 번호를 생성자가 없는 TYPE4로 바꾼다. 실제 공장의 예외 내용, Kernel/시스템/부모 종속 체인의 정리, 표시 빈 칸과 다음 정상 생성의 슬롯 재사용, 정상 Form의 우회 반납 거부를 검사한다. CD 제품 실행 복원은 이 검사 범위에 포함되지 않는다.

## 최초 검사 교정

최초 집중 실행은 기존 건설 표시 9사례가 통과하고 새 1사례에서 6개 체크가 실패했다. Host가 독립 TYPE 입력을 복사해 보관하는데 원본 벡터만 수정해 실패를 유발하려 했기 때문이다. 실제 Host가 매번 읽는 `SquidProcessState::processFormType`에 실패 입력을 넣도록 바꿨다. 최초 로그는 `extracted/cpp-regression-cleanup-1514/construction-first-stdout.log`와 `construction-first-stderr.log`에 보존했다.

## 후반부의 추가 종료

수정 뒤 첫 기본 CTest는 293.20초에 다시 `0xc0000409`로 종료했다. 마지막 출력은 버퍼 중간에서 끊겼으므로 그 사례를 원인으로 단정하지 않았다. 실제 등록 순서의 다음 사례들을 단독 실행해 20번째 `ConnectionCleanup_ClientLongTablesPreserveAddressAndCurrentValues`에서도 같은 종료 코드를 확인했다(`late-abort-probe/results.json`).

이 검사는 주소 보존을 확인하려고 실제 Client의 연결/버퍼/pending 표와 동기화/개수에 가짜 값을 기록했다. 최종 `ShutdownTrackedDevices`가 연결된 뒤에는 Client 소멸자가 미등록 토큰을 실제 장치로 해석하다 예외를 던진다. 제품의 미등록 장치 거부는 유지하고, 검사에 `CleanupSentinelRestore`를 두어 정상/예외 모두 Client보다 먼저 변경한 다섯 칸을 원래 값으로 복원했다. 원문580입력·prefix·주소/현재값 단언은 그대로이며 관련4사례가 통과했다.

후반 진단을 위해 주 검사 실행 파일에 `--after <정확한 사례 이름>`을 추가했다. 지정 사례 다음부터 원래 등록 순서로 실행하고 각 시작/완료를 즉시 기록한다. 없는 경계와 마지막 사례는 실패로 반환한다. 예: `cpppj/build/bin/Release/netstorm_tests.exe --after ConnectionCleanup_EmptyAndNegativeBoundsDemandNoDevices`. 이 부분 실행은 추가 종료를 찾기 위한 것이며, 완료 판정은 기본 CTest 전체 재실행으로 한다.

## 검증 결과

| 검사 | 결과 |
| --- | --- |
| Release 빌드 | `NetstormCpp`·`NetstormRoot`·두 집중 대상·`netstorm_tests` 모두 종료0, 4병렬 |
| 건설 표시·렌더링 | 수정 파일의 실제16사례 전부 통과 |
| 연결 정리 | 기존4사례 전부 통과(독립 원문580입력 포함) |
| `--after` 선택 검사 | 없는 경계·마지막 사례 모두 실행0/실패1로 거부 |
| 후반 진단 | 1,626사례 완료·실패체크2·추가 비정상 종료 없음 |
| 기본 CTest 전체 | **5,484사례 완료, 5,407통과·77실패사례·237실패체크**, 312.52초·CTest 종료8·비정상 종료 없음 |
| 1513 중단 전 기준선 | 완료1,950사례의 결과 동일(실패51사례 포함) |
| 보호 자료 | AGENTS.md·README.md·원본·기존 fixture 합2,817파일 SHA-256 불변, 실제 사용자 저장 폴더 불변 |

기본 CTest 명령은 `ctest --test-dir cpppj/build -C Release -R '^netstorm_tests$' --output-on-failure --timeout 1800`이다. 실행 환경의 `NETSTORM_USER_DATA`는 `extracted/cpp-regression-cleanup-1514/user-data`로 지정했다. 실제 게임/GUI 실행은 추가하지 않았다.

CP-REG-1의 비정상 종료 수정과 전체 실패 수 확정은 완료했다. **전체 회귀는 통과하지 않았다.** 남은77실패 중46사례는 기존 CP-REG-2/3의 대상이고, 나머지31사례는 CP-REG-7로 등록했다. `CampaignKernelFrames_*`15개와 화면/메뉴/패킷/Session 수명 등16개다. 제품 결함·옛 기대값·검사 장치 분류는 후속 작업이며 이번 변경으로 새로 생긴 결함이라고 단정하지 않는다.

모든 실패 이름·제품 해시·검증 수치·31개 추가 목록은 [결과 JSON](cpp-construction-cleanup-1514-20261221-results.json)에 있다. 원시 자료는 `extracted/cpp-regression-cleanup-1514/`와 [증거 압축파일](cpp-construction-cleanup-1514-20261221-evidence.zip)(107항목·588,094바이트, SHA-256 `ff839c1251af42e06600488614c133eaa3e0fc7e49f2421c900378466acb35a1`)에 보존했다. CTest가 상태 이름 중간에 stderr를 합친17행은 등록 순서와5,484개 상태 행을 대조해 복원했다. 최초 원시 로그와 복원 자료를 함께 보존한다.

## 다른 판본 대조

DN의 `ConstructionVisualSystem.cs`도 Form 유무를 가리지 않고 catch에서 `Host.Kill`을 호출한다. WB/EL 공유 `construction-visual-system.js`는 Attach 예외에서 `process.destroy()`를 직접 호출하지만 Host의 Kernel 등록까지 제거하는 처리가 없다. [DN 인계](../../LEFT_JOBS.dotnetpj.md#cpppj-requests)에 DN-CP1514-1, [WB/EL 인계](../../LEFT_JOBS.webpj.md#cpp-delta)에 WB/EL-CP1514-1을 등록했다. 완료 기준은 실제 Form 생성 전 실패의 원래 예외·Kernel/표시 목록 정리·정상 재생성이다. 이번 단위에서 다른 판본의 제품 소스는 수정하지 않았다.
