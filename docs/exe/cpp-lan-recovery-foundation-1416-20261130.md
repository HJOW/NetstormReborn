# CP1416 기존 참가자 복구의 포트와 저장 관측 기반

작업/마지막 디컴파일 PC는 **HJOW-Athlon**이다. 기존 정밀 디컴파일을 읽기 전용으로 재사용하며 원문 변경·재디컴파일·원본 실행은 없다. REA 스킬의 독립 작업으로 원본 후보/경로와 파일 장치 경계를 나눠 검토했다.

이 단위는 **5b2c1 기반**이다. 별도 복구 파일 저장/로드·새 프로세스 MOD 복구는 다음5b2c2/3에서 연결하며, 기반 검사를 실제 복구 성공으로 세지 않는다.

`LanBattleRoutes`는 최대8명의 실제 subscriber→광고 listen 포트를 독립 불변 사본으로 소유한다. 중복/0/범위 밖 값은 게시하지 않으며 서로 다른 PC의 동일 포트는 허용한다. 목록 밖 subscriber는 원래 포트 DWORD의 모든 비트를 그대로 보존한다. 로비는 host의 빈 자기 주소를 해당 host 광고 포트로 보충하고 전체 참가자의 포트를 시작 때 고정해 host/client의 `TakeBattle`과 일반 요청에 넘긴다. MOD 없는 전투에도 같은 자료가 있다.

원본 `Netstorm.c:146899`과 현재 `RawBattleReconnect.cpp`는 후보를 고른 뒤 별도 포트 DWORD를 쓴다. 현재 `RawMissionLogin::Joined`는 Native 주소를 실제 accepted 소켓 주소로 갱신하므로 그 ephemeral 포트를 listen으로 재사용하지 않는다. 선택적 `remoteSelected(owner,subscriber)` 통지는 정상 원격 후보 작성/로그 뒤에만 발생하며 기존 후보 순환·flags·자기 서버 인수·주소 쓰기를 바꾸지 않는다. Uber는 이 subscriber의 광고가 있을 때만 `next[31]`을 보정한다. 로컬 `GameServerPort`·976B·Fort·Native wire는 그대로다.

Native writer는 `WriteSavedState`의 정상 반환만으로 완전한 저장을 판단할 수 없다. post/미known의 조기 반환도 정상이며 예외 중 close도 있다. `SavedStateWriteObservation`은 실제 Session wrapper의 시작/본문 정상 반환과 Unicode CRT 장치의 열기·각 fwrite element 반환·각 ferror·최종 fclose를 결합한다. 정확976B·완전 쓰기·무오류·정상 닫기·관측 건강을 모두 만족한 경우에만 성공이다. Native 본문/바이트/반환/예외와 부분 효과는 유지하며 관측 예외가 원래 예외를 덮지 않는다. 관측자가 없으면 이미지 복사/ferror 관측을 생략한다. 독립 정적 검토에서 시작 observer 재진입이 내부 완료 결과를 외부 성공으로 오인하게 할 수 있음을 찾아 최초 빌드 전에 깊이 가드를 추가했다. 중첩 Native 본문은 유지하되 같은 관측을 실패로 누적하며 다음 독립 시도는 초기화한다.

**5b2c1 완료.** 첫 Release 빌드와 집중93/93(새 경로6·저장 관측8·기존 네트워크4/로비10/입장21/전송30/사건14)을 통과했다. 실제 Client/VFS/원문 writer의 정상65회 쓰기/976B와 관측 없음의 동일 바이트·추가 오류 조회0, 실제975B 부분 쓰기·읽기 전용 FILE의 ferror·닫기 실패·264B 본문 예외·관측 오류/TLS 보존·두 조기 반환·중첩/다음 독립 시도를 포함한다. 검사는 창/게임을 실행하지 않는다.

최종 EXE SHA-256은 `f012e66a8b7ced3f640861457eaa68d8a6fb7284009f72403393873459ccdd01`이다. HJOW-Athlon 실행 확인 예외에서 같은 실행 파일로 모드 없는 기본 LAN과 MOD 일치 LAN의4프로세스를 실제 실행해 모두 종료0이었다. 양쪽 순수 `lan_routes`가 subscriber6356993/6356994의16799/16801로 일치했고 실제 client의 Native/TCP9 목적지는host16799였다. off는 VM0/공유 객체5,781/접속부52, 일치는 VM1/공유8,274/접속부44와 실제 소유 사제 선택·합의 구성/seed/RNG를 확인했다. 각 쌍의 SP도 같으며 네 Native 저장은 모두976B였다. 이 실행을 새 프로세스 복구나 관측자 연결 저장 완료로 세지 않는다.

보호3,232파일과 실행 자료1,393파일은 전후 불변이었다. 원시 자료는 `extracted/cpp-lan-recovery-foundation-1416/`, 판독 가능한 요약은 `cpppj/lan-recovery-foundation-1416.json`이다. 새 창 없는 보조 실행 파일 `netstorm_lan_recovery_foundation_tests.exe`는 `--list`/`--filter`를 지원한다. [사용법](../testing/cpp-lan-opponent-guide.md).

후속5b2c2는 Native 쓰기 전 무효화와 완료976B digest/세대에 묶인 단일 별도 기록을 게시해야 한다. 보관할 값은 고정 guest 정규화 원문/구성·최초 seed·로컬 faultmask·모든 LAN route다. 신뢰 API/수학/검증기는 실행 파일 옆 현재 배포 자료에서 읽어 검증하며 capsule의 임의 JS를 신뢰 자산으로 채택하지 않는다. 현재 설치 목록을 복구의 대체 자료로 사용하거나 옛 설치를 되살리지 않는다.

두 파일은 한 번에 원자 교체되지 않으므로 pending/완료 세대와 Native digest로 중간 종료·부분 쓰기·교차 세대를 구별해야 한다. 현재 관측 예외는 Native와 분리되므로 후속 저장소의 무효화 실패를 단순히 삼킨 채 안전하다고 가정하면 안 된다. 실제 Native 열기 전 게시 가능 여부를 확인하는 명시 정책과 실패 처리를 별도로 연결해야 한다. 별도 자료가 모두 없는 Native976B는 진짜 구형 저장과 자료를 잃은 MOD 저장을 구별할 표식이 없다는 한계가 있다. 이전 Session의 약한 context/세대는 World 반납/Reset All/종료 뒤 게시할 수 없어야 한다. 일반 저장과 빈 MOD 전투도 옛 capsule을 적용하지 않는다.

후속 결선 후보는 관측과 별개인 Native 파일 열기 직전의 명시 guard다. 조기 반환에는 기존 자료를 무효화하지 않고, 실제 truncate 전에 pending 세대를 원자 게시할 수 있는지 확인한다. 게시 불가/반납한 Session은 Native 파일을 열지 않으며 기존 Native 예외와 구별한 확장 취소를 처리한다. 성공 완료는 Native 파일의 실제 digest도 다시 대조해 같은 세대에만 게시한다. 이 guard는 이번 관측 기반의 구현/검증 범위에 포함하지 않았다.

후속5b2c3는 시작 reader와 수동/서버 장애 복구의 검증 상태를 Queue까지 전달해 손상/불일치 시 소켓 전에 차단한다. 원래 ID의 World를 복원한 뒤 새 VM/sessionStart/sequence·합의 최초 seed의 새 MOD RNG를 시작하며 JS heap/대기 입력을 직렬화했다고 주장하지 않는다. 실제 봇으로 MOD/off의 서로 다른 로컬 포트 복구를 확인하고 전체5b3로 이어간다.
