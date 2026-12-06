# E1808 Form 최초 장치와 약한 Runtime 등록

2026-12-06. EL-9e1c3b3b2b1b3c2c2c1 완료. 공개 최초 Content 장치/현재 전역과 Depend·Gump World/UI·Content의 약한 Runtime 등록을 복원했다. 실제 장기 Form 부모와 선택 통지/pin 소비는 c2c2c2~3에 남는다.

## 구현

RawSurfaceStorage는 네 Runtime을 별도 WeakRef로 보관하고 동일/다른 owner의 중복 등록을 거부한다. Gump UI만 최초 등록 때 notice/pin을 요구한다. 다른 세 등록은 빈 함수/pin을 허용하며 실제 선택 위치의 후속 경계가 소비한다. 등록 중 pin/통지 호출은 없다. 명시 release는 기존 공통 대여 방식처럼 같은 표식만 해제한다.

BindContentDevices는 실제 cursor/localOwner/contentType DWORD owner와 cancelCursor/localNotice/remoteNotice/sound를 최초 한 번 값으로 보관한다. Native 누락·대여 중·공통 ContainedUnpop 선행·중복·장치 누락은 거부한다. ContentState를 먼저 조회하거나 Processes를 생성한 것은 CPP처럼 허용한다.

ContentState는 같은 상태 정체성/수입 명령을 유지하며 현재 cursor 전체 DWORD·로컬 소유자·boss·너겟 TYPE을 빌린다. cursor 누락은 해당 조회 위치에서만 실패한다. ContentType과 공통 ContainedUnpop의 TYPE 입력은 실제 finder DWORD를 읽고 독립 경로의 containedType 입력도 유지한다. ContentLifetimeState에 현재 로컬 소유자 뷰와 조회를 추가하고 두 실제 알림/가산 소비 위치가 효과 뒤 현재 값을 읽도록 했다.

CPP 대조 중 Storage 고유 초기 수입 명령0x020000b4를 발견하여 독립 모듈 기본0과 구분했다. getter/결합/재대여는 이를 덮어쓰지 않는다. 실제 World 설치나 가짜 성공/pin은 추가하지 않았다.

## CPP 근거

- `elecpj/tools/form-devices-probe.cpp`, `form-devices-oracle.mjs`, `form-devices-oracle/CMakeLists.txt`, `elecpj/tests/form-devices.test.mjs`.
- 새 fixture `form-devices-cpp-20261206.tsv`·JSON, 54행/11,067바이트. SHA-256 `1dd920f776f30f17c0936734cf4bdee49dd94fff95c14621a4c989c146e7d30b`.
- 네 Runtime×9사례는 정상·Native/객체/notice/pin 누락·동일/다른 중복·약한 owner 만료·대여 중 등록을 비교한다. JS는 명시 release로 CPP weak_ptr 만료를 대응한다.
- Content18사례는 세 owner/네 효과 누락·중복·대여/ContainedUnpop 선행·실패 재시도·상태/Processes 선행·장치 값 복사·prepared/일반 반납과 전후 모든 전역을 비교한다. 높은 비트의 cursor/로컬 owner/TYPE·수입 명령과 같은 GameAux/권한 변경을 포함한다.
- 실제 공개 CPP Storage/Content 상태를 실행했다. 통지·pin·외부 효과는 선택되면 기록 후 실패한다. 원본/게임 Frame/GUI·SP 초기화는 실행하지 않았다. CPP 라이브러리/EXE·DLL·본문과 최종 probe/collector/CMake/독립 입력 SHA13개를 고정했다. 기존 fixture는 수정하지 않았다.
- 구현 전 두 그룹이 실패했고, 장기 수입 명령을 보정한 최종 집중2/2, 0.3309866초다. 초안은 Git 제외 out에 보존한다.

## 검증

Node22 v22.23.5 집중2/2, 2.1551351초. 제품 관련24/24, 46.7127157초. 웹 관련101/101, 11.1507075초. 대응표/경계15/15, 22.861601초. 양쪽 lint/빌드 통과. 첫 빌드는 웹5,949,182바이트·Electron6,878,147바이트다. 후속 검증 시점 수정의 최종 빌드는 아래에 기록한다. 최종 CPP 출처13개의 SHA가 일치한다. 예정된 웹 Node26/22 전체를 순차 실행 중이며 결과는 완료 뒤 기록한다. 다음 Electron 정기는 E1810이다.

## 정기 전체에서 발견한 검증 시점 회귀

첫 웹 Node26 전체는 7,181개 중7,180통과/1실패, 398.806734초였다. Node22는 이 실패 뒤 실행하지 않았다. 이 실패 검사는 정기 완료로 합산하지 않는다.

실패는 E1807의 GameAssets 최초 표 구성이 잘못된 range/orientations 숫자 AST를 기존 Session 자산/owner 구성보다 먼저 검증한 것이다. 생성자는 최초 정의의 flags/속성/프레임 수를 값으로 보존하고, loadedTypeRecords를 실제 선택할 때 검증·생성하도록 고쳤다. 원 정의가 getter 전후 수정되어도 최초 값은 유지하며, 실패 후에는 표를 게시하지 않는다. 장기 Reward도 SP owner를 먼저 요구하고 잘못된/조회 전용 자산 실패를 부분 성공으로 보관하지 않는다.

새 웹 검사4개는 CPP 최초 비용500/불변 정체성·정의 원본 변경·숫자 오류 지연/반복·이름 전용 자산·실제 SP 우선/반복 Reward 실패와 SP/난수 미소비를 확인한다. 기존 Session 오류/대여 반납과 CPP Reward/Form 관측을 포함한 수정 집중23/23, 1.9464031초가 통과했다. 원본 자료나 기존 fixture를 바꾸지 않았다. 수정 후 제품 관련24/24, 56.9517612초·Node22 집중18/18, 4.7544995초·양쪽 lint/빌드·대응표/경계15/15, 60.0963547초가 통과했다. 최종 웹5,949,522바이트·Electron6,878,487바이트. 수정 후 웹 Node26 v26.13.0 전체7,185/7,185, 437.4331248초(실패·취소·미실행·todo0)가 통과했다. 같은 고정 소스로 Node22 v22.23.5 전체7,185/7,185, 486.9278325초(실패·취소·미실행·todo0)가 통과했다. 번들 신선도도 두 전체에 포함해 통과했다. 다음 웹 정기는 Node26 E1812·Node22 E1816이다.

## 남은 작업

RawSurfaceDepend/Gump/Content를 Electron 분할 원천에 추가했다. 대응표222행(port110·adapt25·partial14·todo60·skip12·-1), root57(port45·adapt12)이다. 세 행은 실제 장기 부모/선택 통지와 수명 소비가 남아 partial이다. 기존 고정 웹 대응표 상태는 유지한다.

다음은 실제 DependForms/GumpForms·현재 가상34/UI 통지와 pin 정상/예외, ContentForms/ContentLifetime·부모/포획 안내·가상50/Reward 결합이다. DefaultProcessAssetHooks/ProcessFormDispatch·자산 효과와 실제 선택 해제·Regular/현재 World 장기 소비·private writer/첫 Host·Client3장치/Native Session·실제 Native 설치와 두 Ready도 남는다.

원본/CD·다른 채팅 변경과 사용자 지정 공격/포획·희생·승리 검사 제한을 보존했고 push하지 않았다.
