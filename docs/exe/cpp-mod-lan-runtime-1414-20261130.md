# CP1414 실제 게임 TCP와 고정 LAN MOD 실행

작업/마지막 디컴파일 PC는 **HJOW-Athlon**이다. 저장된 원본 정밀 디컴파일을 재사용했고 원본·디컴파일 소스를 변경하지 않았다. REA 스킬의 독립 원본/수명 검토와 별도 봇 구현으로 실제 Native 로그인 경계를 대조했다. 원본 게임 실행은 없었다. HJOW-Athlon 실행 확인 예외에서 복원 게임4프로세스(MOD 일치2·모드 없음2)를 실제 실행했고 모두 종료0이었다.

**5b2a2b 게임 정책·5b2b 기본 실행 완료.** `ModLanBattle`은 고정 패키지/신뢰 자료/구성과 최초 seed·로컬 오류 ID를 관리한다. 새 실제 게임 TCP가 소켓을 열기 전에 정책을 공급하며 기존 인계 TCP/노드는 정책을 다시 설정하지 않는다. 최초 host는 `PrepareLocalConnectionForState()`의 원래 밀도 초기화가 끝난 뒤 `Game().State()`를 한 번 복사한다. 추가 Next/SetState/FortCoreSeed 쓰기를 하지 않는다. client는 accepted에서 합의 seed를 저장한 뒤 Native1을 진행한다. 원래 경로는 server-star이며 host 선제 원격 접속이나 fresh client끼리 로그인 전 직접 접속 caller는 확인되지 않았다. 이 검색 결과를 역방향 연결의 실행 검증으로 세지 않는다.

Native State9의 준비 조회에는 별도 `AdmissionStatus`를 연결했다. OS 상태1을 그대로 쓰면 합의 중 로그인 한 번 송신이 전송 차단으로 유실되고 State10에서 멈출 수 있었다. 정상9와 simul pending 음수ID 모두 합의/Native1 전0을 돌려준다. `Status`·Registry `SocketReadiness`·원래 ReuseConnect는 기존 OS 의미를 유지한다. outgoing 실패만 수신 대여 종료 뒤 다음 Tick의 전체 정리/오류 UI로 예약하며 개별 incoming 거부는 현재 정상 전투를 종료하지 않는다.

실행기는 지정 sessionId에만 적용하는 일회성 `SetSessionPackages`를 받아 다음 미션 설정을 보존한다. 현재 고정 원문은 다음 설치/활성/삭제와 분리된다. 전투 오류 ID는 같은 실행 정규화 원문을 확인해 관리자 저장보다 먼저 누적한다. 이전 sessionEnd fault는 실행기의 이전 ID 매핑으로 기록하며 새 전투에 붙이지 않는다. 전체 중지한 빈 사본은 다음 설정으로 대체하지 않는다. Reset All/종료/World 반납은 약한 정책/늦은 오류를 차단한다. `mod_diag`/`mod_lan`은 마지막 실행 사본과 합의 값만 보고하며 새 Snapshot/VM/RNG를 관측하지 않는다.

Release와 집중 **83/83**(사건13·입장/전투21·로비7·기존 전송30·관리12)을 처음부터 통과했다. 고정 설정과 다음 설정의 분리·빈/다른 세션 사본·이전 종료 오류·순수 사본 조회, 실제 TCP host 준비 대기/seed0·Native 서비스9와 pending 준비0·합의 seed 후 Native1/63h·전투/seed 거부·로컬 faultmask/반납을 포함한다. 기존 WB 정규화 사건/입력 대조도13건에 포함된다. 빌드/검사 실패는 없었다.

실제 matching은 WB/Acorn으로 검증·정규화한 `lan.tcp-probe`를 새 두 사용자에 설치/활성했다. 구성 `9629efcabbbdb4bb67a8e61c323b5bf57b0249efe2f1d4e69a550c6928c9bc97`, seed1290712638과 최초 RNG3표본이 양쪽/독립 Python 계산에 일치했다. 각 VM은 공개 미션 LAN·owner1/2였고 실제 시작 보고의 선택0에서 원래 p FIFO가 소유 사제 SID15000/15002(type158·HP100)를 선택했다. 각2시도 중 초기 모달 차단1회·queued1회였으며 실제 선택 로그를 따로 확인했다. 공개값/TYPE의 독립 원본 전수 대조로 세지 않는다. 관측 쌍 안에서 공유 객체6,264·로컬 접속부46 다중집합·SP도 일치했다.

실제 off 기준은 새 두 사용자에서 VM0·세션/전투 구성 부재와 Native Ready/명단·공유 객체5,692·로컬 접속부48·SP 일치를 확인했다. 서로 다른 자연 게임의 seed/월드 수가 같아야 한다고 요구하지 않았다. 원본/CD/오라클/AGENTS/README 보호3,232파일과 실행 자료1,393파일이 전후 불변이었다. 원시 자료는 `extracted/cpp-mod-runtime-1414/`, 제품/결과/행 비교는 `cpppj/mod-lan-runtime-1414.json`에 있다. 두 실행의 새 사용자·로그·PNG·보고를 보존했다.

봇 사용은 [실제 TCP 안내](../testing/cpp-lan-opponent-guide.md)를 따른다. `--mod-probe`만 WB/고정 Acorn 검증을 위한 Node가 필요하며 기본 봇/게임에는 새 Node 의존이 없다. 생성 도구는 `python -X utf8 tools/build_mod_lan_probe.py --check`, 실제 실행은 기존 명령에 `--mod-probe`를 붙인다. 재시작 조합은 Native 월드/SP뿐 아니라 같은 최초 구성/seed와 재시작 VM1을 필수 검사하도록 했으나 아직 실제 MOD 복구 관문을 완료한 것은 아니다. `netstorm_mod_lan_admission_tests.exe`는 현재21건, `netstorm_mod_session_tests.exe`는13건인 창 없는 개발용 집중 검사이며 `--list`/`--filter`를 지원한다.

## 다음 원본 옵션/로컬 포트 단위

독립 조사에서 미복원 `simulconnect` 설정을 발견했다. 원본 `Netstorm.c:43417`은00441270으로0054db50을 읽으며,00441270(:53499)은 atol/키 누락시 현재값 보존이다. PE의 초기 zero-fill0과 달리 제공 `originals/d/setup.cfg`를 메모리 XOR 해독한134행은 `simulconnect = 1`이다. 현재 `InterpretNetworkOptions`에는 읽기가 없고 실제 bool은 false로 남는다. 따라서 이번 actual matching/off는 현행 cpp의 simul0 범위이며 원본 기본1 관문 완료로 세지 않는다.

다음5b2a2c에서 원본 읽기와 같은 bool 비0 의미를 복원한다. true이면 client도 자기 gameServerPort에서 listen하므로 같은 PC의 두 프로세스는 다른 포트를 써야 한다. 현재 NRL1은 상대 광고 포트를 자기 포트와 같아야 한다고 검사하고 client의 로컬 listen/host 대상 포트도 구별하지 않는다. 참가자별 광고 포트·client 로컬 포트/host 접속 대상 포트·봇 상대 포트를 분리하고 실제 simul1 matching/off를 확인해야 한다. 이는 실제 재현된 seed 교착이 아니라 확인된 원본 옵션/대기실 제약이다. 관련 순수 검사: ConfigInterfaceTests·ClientFortFileOptionsTests, MissionLoginTests·PlayerParticipationTests·LocalMissionStateTests. MissionLogin의 미연결 hook 예외를 정상 simul 완료로 세지 않는다.

## 후속 복구 자료 경계

5b2c는 원본976B/Fort를 유지하고 별도 사용자 capsule을 Native 저장에 묶는다. `RawSavedStateWrite.cpp`의 정상 마지막 DWORD/close 뒤와 예외 close/자연 조기반환을 구별해야 한다. 현행 `SavedStateFileWrite`는 fwrite/fclose 반환을 버리므로 정상 본문 종료·실제976B/부분 I/O/ferror/fclose 성공을 계측한 뒤 Native digest/세대와 capsule을 게시한다. WriteReconnect 정상 반환만 성공으로 보지 않는다. Native 저장 시작 때 이전 연결을 무효화하고 일반/빈 전투 저장도 옛 capsule을 남기지 않는다.

capsule은 고정 guest 원문/구성·최초 seed·로컬 오류 ID를 보존한다. 신뢰 API/수학은 실행 파일 옆 현재 신뢰 자료를 읽어 저장한 해시와 비교하고, 사용자 capsule의 임의 신뢰 JS를 실행 자산으로 채택하지 않는다. 다음 설치 목록의 교체/삭제를 되살리지 않고 새 로컬 VM·사건 번호/RNG를 시작한다. JS heap/대기 입력 직렬화를 주장하지 않는다. 저장과 capsule은 두 파일이므로 중간 종료/부분 파일을 채택하지 않는 세대/무효화 규칙이 필요하다. 976B 자체에는 MOD 표식이 없어 모든 별도 자료가 없는 원본 저장과 MOD 자료를 잃은 저장을 파일만으로 구별할 수 없다는 한계도 명시해 처리해야 한다.

`ReadClientSavedState`의 단순0은 일부 호출자가 무시하므로 검증 상태를 QueueReconnectBattleWorld까지 전달한다. 일반 삭제는 DeleteSavedStateFile, Reset All은 명시 삭제 목록과 DisposeMods 세대 무효화에 연결한다. 저장 callback은 메뉴의 현재 전투를 다시 찾지 않고 같은 Session context의 weak/세대를 사용해야 한다. 현재 ModStore 활성 목록에서 faultmask를 재구성하지 않는다. 이 작업과 전체5b3 TCP 불일치/복구/오류·결정론/최종 off 관문,5c 배포는 미완료다.

CP-MOD-5 전체 완료 뒤 CP-POST-MOD-1 DN 계획 동기화→CP-POST-MOD-2 한/영 제작 문서를 진행한다. DN 실제 구현 중지 상태는 유지한다.
