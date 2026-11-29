# CP1417 고정 복구 원문 자료의 검증 형식

작업/마지막 디컴파일 PC는 **HJOW-Athlon**이다. 기존 정밀 디컴파일을 변경하거나 다시 수행하지 않았으며 원본/복원 게임을 실행하지 않았다. 이 단위는 **5b2c2a 자료 검증 완료**다. Native976B에 결합하는 파일 거래와 실제 게임 복구는 아직 연결하지 않았다.

`LanRecoveryCapsule`은 전체 고정 패키지/구성·전투 ID·최초 seed·로컬 오류 ID·불변 광고 포트를 보유한다. 오류 ID는 전체 구성의 부분집합이며 선언이나 원문 목록을 줄이지 않는다. 다음 설치/활성/삭제 상태를 읽거나 옛 설치를 되살리지 않는다. 파일/소켓/World/게임 RNG 장치는 없다.

개인 복구 자료 형식 `NSLCAP01/v1`은 다음 순서다. 정수는 모두 little endian u32이며 LP는 u32 바이트 길이와 정확 UTF-8 바이트다. 전체 상한은8,396,800바이트다. 순서가 다르거나 중복/잡문자/초과 길이가 있으면 거부한다.

| 순서 | 자료 |
| --- | --- |
| 1 | ASCII `NSLCAP01` 8B, version1, 비0 battleId, hasMods(0/1), seed |
| 2 | routeCount(1..8), subscriber/port 쌍. subscriber 비0·오름차순·고유, port1..65535 |
| 3 | configBytes 길이, 기존 `EncodeModLanConfig`의 정규 wire(최대4096B) |
| 4 | packageCount(0..8), ASCII id 순서의 LP 정규화 원문(각 최대1MiB) |
| 5 | faultCount(0..8), 오름차순 고유 LP id(각 최대64B·구성의 부분집합) |
| 6 | 앞선 전체 본문의 SHA256 원시32B |

hasMods는 구성/원문 개수와 일치해야 한다. MOD가 없으면 seed0·오류 목록 없음이고 검증기/신뢰 JS도 만들거나 보유하지 않는다. MOD seed0은 유효하다. 신뢰 API/수학/Acorn/패키지 규칙을 담는 필드는 없다. 복호화 호출자는 실제 EXE 배포 자료를 제공해야 하며 검증 API와 실행 API도 일치해야 한다. guest는 현재 신뢰 Acorn으로 AST를 다시 검사하고 WB 정규화 원문이 한 바이트라도 바뀌면 거부한다. 다시 만든 입장 구성 전체가 저장한 wire와 같아야 한다.

C++ 구현 전에 Python `struct`/`hashlib`와 기존 WB/Acorn 구성 벡터로 독립219/1,155/3,040/7,323B 자료4개를 만들었다. 빈 구성·유니코드·역순 입력 둘·최대8개/최대 포트/최대 seed와 로컬 오류 부분집합을 포함한다. `python -X utf8 tools/build_lan_recovery_capsule_vectors.py --check`는 재생성 바이트 동일성을 확인한다. 기본 실행은 이 새 fixture만 생성한다.

첫 Release 빌드와 집중 **33/33**(새 자료8·기반14·공통 구성11)을 통과했다. 독립 wire 전수 일치·정상 선언/오류 목록 유지·자산 없는 빈 구성·잘린 접두어1,155개·digest 변경·재해시한 필드 오류17개/잡문자/없는 오류 ID·잘못된 신뢰 자료/검증기·금지 eval/비정규 원문·생산 입력 경합/초과 상한을 검사했다. 최상위 `throw 7`을 가진 정상 guest도 검증/복호화가 성공해 guest가 평가되지 않음을 확인했다. 이 증거를 실제 게임 VM 복구 성공으로 세지 않는다.

새 창 없는 실행 파일 `cpppj/build/bin/Release/netstorm_lan_recovery_capsule_tests.exe`는8사례를 실행하며 `--list`/`--filter`를 지원한다. 사용자 설치나 원본을 수정하지 않는다. 보호3,232파일은 전후 불변이다. 빌드/검사 자료는 `extracted/cpp-lan-recovery-capsule-1417/`, 기계 판독 요약은 `cpppj/lan-recovery-capsule-1417.json`이다.

다음5b2c2b는 Native 열기 전 명시 guard·pending 세대·정상976B digest와 같은 세대의 완료 게시·파일/관측 실패·늦은 callback·삭제/Reset All을 연결한다. 이후5b2c3에서 reader→요청의 검증 상태와 새 VM/최초 seed·로컬 오류 중지를 연결하고 MOD/off의 기존 ID 실제 재접속을 검사한다. 976B/Fort/Native wire와 새 ID 참가 미추가 방침은 유지한다. CP-MOD-5 전체 완료 뒤 DN 계획 동기화→한/영 MOD 제작 문서 순서도 유지한다.
