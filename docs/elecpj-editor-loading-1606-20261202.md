# WB04-E1606 첫 Edit 로딩창·복사 진행률 — EL-EDLOAD-2 완료

2026-12-02 HJOW-Athlon에서 [E1605 계측/배치](elecpj-editor-import-measure-1605-20261202.md) 다음 단위를 마쳤다. 최초 이관 전에 기존 돌 로딩창을 출력하고 실제 복사4개마다, 마지막 잔여에서도 갱신한다. 무이관 재진입·실제 프로세스 재시작에는 표시하지 않는다.

## 동작과 보존

메인/프리로드의 고정 `netstorm:editor-import` 통로는 최상위 앱 출처·연산/필드를 검사하고 기존 목록과 같은 장치/장부/lease를 사용한다. 상태 외 실제 배치는 비동기 invoke다. 경로/Node 객체를 새로 노출하지 않는다. 동시 목록/파일 작업은 거부하며 취소·종료·실패도 부분 장부와 최초 원인을 보존한다.

실제 Edit는 필요 판정이 참일 때만 번역된 Loading / Please Wait (0%)를 먼저 그리고 두 rAF 표시 기회를 기다린다. 배치마다 같은 방식으로 표시한 뒤 다음 복사를 요청한다. 마지막100% 뒤에도 장부 게시·기존 목록 분류까지 기다리고 같은 캐시를 기존 두 열/스크롤 Tell에 넘긴다. 중복 Edit는 같은 작업을 빌린다.

로딩 동안 Native 프레임·입력/Guide/Kernel/RNG는 추가 진행하지 않는다. 게임 시계는 자기 일시 정지만 보유/반납하고 키·포인터/IME 입력은 자기 구독으로 막는다. 실패/앱 종료도 자기 창·시계·입력 수명을 반납한다. 다른 대화상자가 열렸다면 그 창은 닫지 않는다.

초기 시각 검사에서 LF가 공백으로 접히고 빈 줄이 늘어나는 문제를 발견했다. CP1440 실제 BMP와 cf570의 생성 뒤 metadata/body 재갱신을 확인해 메뉴 안내만 최종 원래 스타일 본문을 사용하도록 교정했다. 네 화면비의400×94 창·원래 두 줄·단추0과 한글만 있는 안내를 검사했다. 기존 미션 로그인 UI 공장 경로는 유지했다.

한국어 요청 화면의 안내가 영어인 것도 발견했다. 언어/글꼴은 정상이며 독립 웹 번역표에 Loading·Please Wait 두 키가 없었다. 공통 `assets/lang/korean/xlat.korean`과 같은 ‘불러오는 중’·‘잠시 기다려 주세요’를 추가하고 공개 자료510파일을 다시 준비했다. 검사도 요청 언어뿐 아니라 실제 GameData/옵션 언어·번역·Unicode 글꼴과 실제 두 줄 본문을 확인하도록 보강했다. 초기 한국어 실행은 최종 번역 검증으로 세지 않는다.

## 실제 창 검증

[검사 도구](../elecpj/tools/smoke-editor-loading.mjs)는 독립 UserData에서 변경 전 E1604 패키지의 main/host 장치로 **같은 절대 source/work identity**의 기준을 만든다. 확인한 출력 폴더 안으로 그 기준을 옮긴 뒤 실제 Edit를 마우스로 누른다. 상태/승패를 시험 값으로 덮지 않는다.

| 실행·Git 제외 결과 폴더 | 결과 |
| --- | --- |
| 영어 `elecpj/out/e1606-final-english` | 최초110출력(0%+실제4파일/잔여109회), Native695 고정. 재진입 추가0·새 프로세스 재시작0. |
| 한국어 `elecpj/out/e1606-translated-korean` | 실제 korean·갈무리11·편집/두 로딩 문구 확인. 최초110출력·Native1178 고정, 재진입 추가0·실제 재시작0. |
| 장부 실패 `elecpj/out/e1606-final-ledger-error` | 실제 main의 장부 rename만 의도적으로 실패시켰다.100% 뒤 창을 닫고 원래 오류를 기록했으며 lease를 반납했다. 기대 실패 처리 통과이며 정상 실행 성공으로 세지 않는다. |
| Windows x64 `elecpj/out/e1606-verified-package-smoke` | 최종 `Netstorm.exe` 패키지의 실제 한국어·글꼴·두 줄 확인.110출력·Native1335 고정, 재진입 추가0·실제 재시작0. |

영어/최종 한국어/패키지는 로딩 중 실제 F1·Escape·Enter·클릭 후에도432행 목록만 열리고 미션/Guide 요청이 없다.433작업본 파일의 경로/크기/SHA-256·장부 바이트·전체432행 값/순서가 변경 전 코드와 같고 재진입·재시작 뒤에도 유지된다. renderer Node API는undefined, 페이지/console 오류0이며 원본/CD/기존CPP fixture/AGENTS 전체 해시 불변과 종료 뒤 lease 반납을 확인했다.

영어·한국어0%/50%/100% PNG를 확인했다. CP1440의 `extracted/cpp-edit-load-1440/korean/first-present.bmp`와 같은400×94 배치/두 줄을 사용하며 타이틀 배경은 현행 RGB판이다. 초기 한 줄/번역 누락 실행과 동적 import를 지원하지 않는 Electron evaluate 도구 실패는 `e1606-live-*`·`e1606-*-audit`에 보존했다. 도구의 main 내장 모듈 조회를 교정한 뒤 최종 장부 실패를 검증했다.

## 최종 검사와 다음

| 검사 | 결과 |
| --- | --- |
| Electron 전체 | 351/351, 실패·취소·미실행0,377.227초 |
| 웹 집중·한국어·시계·오류·분리·운영 번들 신선도 | 53/53, 실패·취소·미실행0,118.564초 |
| Chromium 고정 시각 | 4/4.4:3·16:9·16:10 화면 차이0,90/130프레임 덤프 기존 허용 범위 일치 |
| 양쪽 lint·운영/호스트 빌드 | 성공 |
| 공개 자산 | 510파일 원본/복사본/매니페스트 일치 |
| 경계/대응표 | 57경계·직접 throw29곳/15파일, Electron210행 원천 일치. 웹 추가 판정 필요0 |

웹 운영 번들은5,915,920바이트, Electron은6,109,797바이트다. Windows 최종 패키지는 `elecpj/out/e1606-verified-package/build-fCi8SK/Netstorm-win32-x64`다. 공개 자료는 두 한국어 항목만 추가했다. Electron 전용 코드가 웹 번들에 들어가지 않았으며 웹 기본 동작·L2 오라클을 보존했다. CPP 원문/기존 fixture/AGENTS/README 개요를 바꾸거나 원격 push하지 않았다.

대응표는 `EditorMapCatalogFiles`·`SoloMapCatalog`의 CP1438/1439 계측/필요 판정/진행률을 처리한 base와 근거를 갱신했다. 웹의 Edit 제외①는 유지하고 Electron EL-EDLOAD는② 완료로 기록했다. 전체 웹 최신 정기는 E1604 Node26 7,131/7,131이며 이번53건을 정기 전체로 세지 않는다. 다음 정기는 E1608 Node26→Node22다.

원시 로그는 `elecpj/out/e1606-tests-final.log`, `webpj/extracted/e1606-final-{focused,fixed-time}.log`와 같은 접두어의 빌드/자료 로그다. 다음 E1607은 EL-8b4b2b2b(다리 외 TYPE 편집 메뉴)다. 자연 공격·포획·희생·승리는 재현하지 않았다.
