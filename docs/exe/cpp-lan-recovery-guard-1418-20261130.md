# CP1418 Native 저장 열기 전 명시 차단

작업/마지막 디컴파일 PC는 **HJOW-Athlon**이다. 원본 정밀 디컴파일을 읽기 전용으로 대조했고 원문 변경·재디컴파일·원본/복원 게임 실행은 없었다. REA 스킬의 독립 원본 경계 검토를 적용했다.

**5b2c2b1 guard 완료.** `MakeSavedStateFileWriteHooks`의 마지막 선택 인자 `SavedStateWriteGuard`는 실제 CRT open/truncate 직전에 실제 경로로 호출된다. false이면 이 구현만 만들 수 있는 전용 취소가 `ObserveSavedStateWrite`까지 전달되고 `End(false)` 뒤 반환한다. 파일·open 뒤 복원 전역을 쓰거나 저장 성공을 게시하지 않는다. 일반 guard/Native 예외는 기존처럼 전파하며 관측 예외가 이를 덮지 않는다. 정책이 없으면 추가 정책 호출/TLS 보존 scope 없이 종전 CRT 경로를 사용한다.

이는 실패를 흡수하는 관측자와 다른 명시 차단 정책이다. 후속 파일 저장소가 pending 무효화 게시/lease 확인에 실패했을 때 false로 막는 경계를 제공한다. 현재 제품의 파일 거래에는 아직 연결하지 않았다. guard 함수의 진단/파일 효과는 errno/DOS/Win32 오류 상태를 덮지 않게 보존한다. post/미known 조기 반환에는 정책을 호출하지 않는다.

원본004b54e0(`Netstorm.c:144270–144295`)은0041b4c0 open이 정상 반환한 뒤 해제 책임을 잡고 restoreOwner/Subscriber를 쓴다. 현재 `RawSavedStateWrite.cpp:30`도 open이 active/try와 복원 쓰기보다 앞이다. BaseFile 열기 정책은 새 전용 취소를 catch/fallback하지 않으므로 실제 FILE 생성/절삭/쓰기/닫기에 도달하지 않는다. open 전 진단·이름 고리·BaseFile flags/offset 초기화 효과는 원문 순서대로 남는다. 이를 모든 Native 부분 효과의 롤백으로 설명하지 않는다.

첫 Release 빌드와 집중 **26/26**(기반18=경로6/관측8/새 guard4·자료8)을 통과했다. 기존 실제976B 파일을 만든 뒤 guard 거절의 CRT open0·파일 동일·복원 owner/subscriber/이전 이름 보존과 성공 false를 확인했다. 관측 없는 거절→다음 허용976B/추가 ferror0, 일반 guard 예외 타입/TLS 보존, 두 원문 조기 반환의 정책0도 확인했다. 창/게임 실행은 없고 별도 사용자 fixture만 썼다.

기존 보조 실행 파일 `cpppj/build/bin/Release/netstorm_lan_recovery_foundation_tests.exe`는 이제18사례다. `--list`/`--filter`를 지원한다. 원시 자료는 `extracted/cpp-lan-recovery-guard-1418/`, 해시/검사/보호 요약은 `cpppj/lan-recovery-guard-1418.json`이다. 보호3,232파일은 전후 불변이다.

다음5b2c2b2에서 pending/완료 세대·Native976B digest·불변 원문 자료·lease/원자 파일 거래·부분 실패·늦은 게시·삭제/Reset All을 구현한다. 이어5b2c3에서 reader/요청 검증과 기존 ID의 새 VM/최초 seed를 실제 TCP에 연결한다. 기존976B/Fort/Native wire와 새 ID 미추가 방침, CP-MOD-5 완료 뒤 DN 계획→한/영 제작 문서 순서는 유지한다.
