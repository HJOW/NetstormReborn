# LEFT_JOBS — cpppj 현행 상태와 남은 작업

**2026-12-18 CP1481 전체 회귀 검사 기록.** Release 빌드 성공, 주 CTest 비정상 종료(0xc0000409), 집중 131개 중 7개 실패, GUI 13개 중 편집 검사 1개 실패, ZIP 원천 대조 516개 미대응을 기록했다. 수정은 수행하지 않았다. [결과와 한계](docs/testing/cpp-regression-20261218.md). 제품과 기존 미완료 항목은 그대로 유지한다. 다음 새 CPP 단위는1482다.

**2026-12-18 CP1480 / CP-MPCANCEL-2 완료.** 영어·한국어 각 세 번 실제 메뉴 복귀와 Campaign/Options·Multiplayer 재진입, 하위 취소·프로필 보존·로컬 호스트 대기실 취소를 확인했고 두 실행 모두 종료0이다. [검증 및 한계](docs/exe/cpp-multiplayer-cancel-1480-20261218.md). 제품1479/11.01 유지, 다음 CPP 단위1481. 현재/마지막 디컴파일 PC HJOW-Athlon, 원문 수정 없음.

**2026-12-18 목표 해제로 중단 — CP1479 완료, CP1480 검증 진행 중.** CP-END-1~3은1476~1478 완료. CP-MPCANCEL-1은 정상 State3 복귀로 수정했고 집중226/226·영어/한국어 첫 실제 Cancel→메뉴·Campaign/Options 재진입을 확인했다. CP-MPCANCEL-2는 준비 도구의 Options 기대값 오류에서 중단하여 세 번 반복·LAN 대기실·정상 종료가 남았다. [수정/검증 결과·정확한 재개 위치](docs/exe/cpp-multiplayer-cancel-1479-20261218.md). 이번 작업 프로세스는 모두 종료됐다. 제품1479/11.01, 다음 새 단위1480. 현재/마지막 디컴파일 PC HJOW-Athlon, 원문 수정 없음. 다른 판본 변경은 이번 작업에 포함하지 않았다.

**2026-12-18 CP1478 / CP-END-1~3 완료.** 실제 성공 안내 확인 → 게임 전체 엔딩 → 종료 입력 → 메뉴를 연결했다. 집중17/17·영어/한국어×세 화면비6/6·전체 픽셀 일치·저장 재실행6/6, 정상 종료12/12다. 자연 최종 승리는 기존 사용자 확인으로 유지한다. [검증·음악/한계·해시](docs/exe/cpp-final-ending-1478-20261218.md). 제품1478/11.01, 다음1479. CP-MPCANCEL-1·2를 계속한다. 현재/마지막 디컴파일 PC HJOW-Athlon, 원문 수정 없음.

**2026-12-18 CP1477 / CP-END-2 구현 완료.** 실제 최종 성공 안내 확인 → 전체 화면 엔딩 → 새 종료 입력 → 기존 State3를 연결했다. Release 제품/R·집중17/17 통과. [근거](docs/exe/cpp-final-ending-1477-20261218.md). 제품1477/11.01, 다음1478. CP-END-3 실제 화면·저장과 CP-MPCANCEL-1·2를 계속한다.

**2026-12-18 CP1476 / CP-END-1 완료.** [11.01 공통 엔딩 계약](docs/final-campaign-ending-1101-contract.md)을 확정했다. 제품1472 유지, 다음 단위1478. 현재/마지막 디컴파일 PC HJOW-Athlon, 원문 수정 없음. CP-END-2·3과 CP-MPCANCEL-1·2를 계속한다.

**2026-12-18 CP1475 멀티플레이어 취소 복귀 제보 등록 완료(제품 변경 없음).** 프로토콜·플레이어 프로필 선택 화면에서 Cancel 클릭 시 메인 메뉴로 복귀하도록 [CP-MPCANCEL-1·2](#multiplayer-cancel-return)와 DN/EL 후속을 미완료로 추가했다. webpj는 제외한다. 실제 재현·제품 수정은 후속이며 제품1472/11.01, 다음 새 CPP 단위1478이다.

**2026-12-18 CP1474 최종 엔딩 사용자 결정 문서 반영 완료(제품 변경 없음).** 원본10.78과 달라도 **최종 미션 승리 메시지 확인 → 전체 화면 엔딩 호출 → 엔딩 종료 → 메인 메뉴 이동**을 네 판본 모두 적용한다. [CP-END-1~3](#final-campaign-ending)과 DN/WB/EL 구현은 미완료이며 원본 실제 엔딩 확인은 선행 조건이 아니다. CP1473의10.72/10.78 정적 비교는 [참고 근거](docs/final-campaign-ending-1473-20261218.md)로 유지한다. 다음 새 CPP 단위1478, 제품1472/11.01 유지다.

**2026-12-16 사용자 제보 CP1472 완료.** 향상 모드에서 일반 프레임 끝까지 보류되던 동기식 스플래시를 즉시 출력하고, 원본 EXE가 없는 설치의 초기 로딩 그림은 원본과 동일한 자체 RT_BITMAP147로 보완했다. Edit는 설치/사용자 경로 이동 뒤 장부 전체 검증·현재 identity 원자 갱신으로 진입하며 편집본/삭제/Pending을 보존한다. Release 제품·R 빌드와 관련57/57, 실제 창 기본/향상·전체화면/FSR·Edit 최초/재진입/재시작을 확인했다. 모든 실행은 extracted/cp1472 아래 격리했고 원문 변경·재디컴파일은 없다(현재/마지막 PC HJOW-Athlon). [근거·제품 해시](docs/exe/cpp-startup-editor-fixes-1472-20261216.md). DN·EL에 같은 장부 identity 고정이 남아 [DN-CP1472-1](LEFT_JOBS.dotnetpj.md#dn-cp1472)·[EL-CP1472-1](LEFT_JOBS.webpj.md#el-cp1472)로 등록했다. 이번 사용자 제보 범위를 완료하며 나머지 CPP 일반 작업·다른 판본 중지는 유지한다. **제품1472/11.01, 다음 새 CPP 단위1478.**

**2026-12-15 WB E2334까지 마감 후 사용자 요청으로 일시 중지.** cpppj는 이 작업의 선행 결함만 CP1471(사제 이동 현재 모드·두 TYPE, CP1470 현재 권한)까지 수정했다. 다음 새 CPP 단위는1473이며 CPP 일반 작업과 DN의 중지는 별도로 유지한다. dotnetpj는 2026-12-14 정리 뒤 2.153~2.194를 진행하고 멈췄다(튜토리얼 목표 표시·미션 수명 DN-TUT-2·3, 갈무리11 출력과 한국어 임무 본문·화면 DN-KO-1, 월드 객체 메뉴·게임 메뉴 하위 명령 R6-G5, 덱 크기 변경·창 제목2.194, R4 2/8·R5 3/5·아직 플레이 불가, 정기 전체2.194 통과). DN 재개는 생산 덱 DN-DECKCOL-1a·1b → CP1467·1468 대조(같은 결함 없음) → R6-G6 순이다. webpj·elecpj는 E2321에서 재개해 E2331/2332 현재 권한·모드/TYPE, E2333 하위 owner 관측과 E2334 전체 회귀를 마친 뒤 사용자 요청으로 다시 중지했다(덤프 밖 장기 전역 대조 E2249~E2287, 건설 기록 재생의 C++ 대조 E2292~E2297, CP1467·1468 반영과 원격 수입 실제 수집 E2301·E2303, 같은 입력 재생 E2305~E2320). EL-9-01 원격 수입 재생은 E2323 완료이고 다음은 나머지 장기 전역 → 재접속 전체 복원 → 메타 장면 순이다. 2026-12-15 정리에서 WB 인계의 남은 항목을 평면 ID(`EL-9-01` 등)와 검증 묶음(EV·WV·UV)으로 다시 붙였고 옛 ID는 [대응표](docs/elecpj-task-id-map-20261215.md)에서 찾는다. 재개 순서는 각 인계 맨 앞을 따른다([dotnetpj](LEFT_JOBS.dotnetpj.md)·[webpj·elecpj](LEFT_JOBS.webpj.md)). **사용자 실제 폴더([D13](#decisions), 2026-12-15 정리):** 사용자 결정으로 `options.cfg`는 게임 최초 실행 때 생기는 파일이라 남기지 않는다(확인 때 이미 없었다). 그 뒤 격리 없이 생긴 시험 부산물 `Saves/!state.dat`(DN Client 정기 전체 회귀 중 생성)와 빈 `Saves` 폴더도 사용자 지시로 지워 폴더는 비어 있다. 원인 시험의 격리는 [DN-ISO-1](LEFT_JOBS.dotnetpj.md#dn-iso-1)이다.

**제품 1479 / 11.01 · 16차 정리 2026-12-15(HJOW-Athlon, 문서 최신화1469) · 최신 ZIP1431(제품1428·MOD 제작 안내/예제·2,136항목, 1433 이후 수정 미포함) · M8 관문1327 · 일본어 최종 관문1362 · 출력 프레임 기본/향상 CP1390·배포1391 · 6개 언어 CP1392~1394 · QuickJS 모딩 CP-MOD-1~5 완료1396~1429·DN 계획1430·제작 안내1431 · 사제 훈련 완료 기록1433 · 메뉴 타이틀 높이1435·RGB 업스케일1442~1443(네 판본 완료) · 최초 Edit 로딩창 CP-EDLOAD-1~3 완료1438~1440(DN·EL도 완료) · 아크 스파이어0×0 빔 제보 수정1444(WB/EL·DN 반영, DN 실제 회귀 DN-ARC0-3 남음) · LAN UDP 첫 bind 공유 CP-UDPREUSE-1~2 완료1446~1447 · Surrounded 중앙섬 영역 읽기 교정1448 · 길게 눌러 오른쪽 클릭 CP-LPRC-1~4 완료1450~1456(DN-LPRC-1·2·WB-LPRC-1~3·EL-LPRC-1·2a 완료, DN-LPRC-3~4·EL-LPRC-2-01 메타맵 남음)·CP-LPRC-5는 D11 보류 · 사용자 제보 점검1458~1462(전체 보내기 정상·AI 배치 직전/수송 유닛 에너지 검사 추가·MOD SP 사본 정규화, WB/EL 완료·DN 남음) · CP-DECKCOL-1a/1b 비교·최소2열 개선1464~1465 완료(WB/EL 완료, DN 남음) · LAN 운반체 현재 송신·도착 권한1467~1468(WB/EL 반영, DN 같은 결함 없음·대조 남음) · 보류 D1/D8/D11·사용자 확인·D13 사용자 폴더 정리(2026-12-15 사용자 결정: options.cfg·시험 부산물 삭제, DN 시험 격리 DN-ISO-1 남음) · 새 ID 중도 참가 추가 안 함 · CD 실행 복원 보류 · elecpj 신설(2026-12-01, WB 인계) · 마지막 디컴파일 HJOW-Athlon**

현재 상태·남은 작업·유효한 규칙만 유지한다. 정리 직전 원문 전체는 [1468 보관본](LEFT_JOBS.old.md#archive-20261215-through-1468)에, 그 앞 정리의 원문은 [1465 보관본](LEFT_JOBS.old.md#archive-20261212-through-1465)에 보존했다. 이전 이력은 [7절](#refs), 단위별 구현·검증은 아래 근거 문서를 따른다. [dotnetpj](LEFT_JOBS.dotnetpj.md)·[webpj·elecpj](LEFT_JOBS.webpj.md)는 각 인계 문서가 기준이다.

**2026-12-19 스커미시 시작 섬 후보 2건(DN 2.320에서 발견, CP 미확인).** `sh3_n_2` 4번·`tnron51` 4번 영역은 전투 섬으로 만들면 사제가 지면 밖에 놓여 움직이지 못한다(DN 후보에서는 뺐다). cpppj `client/SkirmishStartIslands.inc`에는 남아 있으므로 CP 작업 때 재현 여부를 확인한다([DN 2.320](docs/dotnet-canon-2320-20261219.md)).

**2026-12-19 공통 번역 자료 오역(DN 2.316에서 발견, 수정 완료).** 스페인어 `Quit`의 `Dejar de fumar`(금연하다)를 `Salir`로 고쳤다. `european-overrides.json`에 낱말·전투 중 종료 문장·제목 보정(`bodyFixes`)을 두고 `tools/build_european_languages.py --write`와 `webpj/tools/prepare-assets.js`로 다시 생성했다. 독일어 `Quit`의 `Hör auf`("그만해")와 `Jetzt kündigen, ohne zu speichern?`("해지하다")도 같은 종류의 오역이며 아직 고치지 않았다.

<a id="now"></a>

## 0. 현재 작업판

**2026-12-15 사용자 요청 — 인게임 Options 비교 fixture 재생성.** 원본 x86 918행은 보존하고 C++ 호환 해상도·언어 관측 384행을 별도 표식으로 추가했다. C++ 검사 8건과 C# 기존 메뉴 검사 5건 통과, C# 호환 행 이식은 DN 2.188(R6-G5a1d)에서 마쳤다. [생성 방법·차이](docs/exe/cpp-game-menus-fixture-20261215.md).

### 0.1 현재 위치와 재개 기준

**2026-12-15 WB E2334 마감·사용자 요청 중지.** Electron 전체3,552/3,552·1,475,286.3963ms·실패/취소/skip/todo0을 고정 소스 `2d0627427`에서 확인했다. 실제 사용자 경로 대신 extracted/e2334-electron-user-data로 격리했다. 다음은 E2333 Gameplay 하위 owner의 같은 응답 수집/보존 연결과 EL-9-03~05 관측이다. 제외 경로 초안7개는 구문만 확인했으며 미적용/미검증이다. [WB 마감 인계](docs/elecpj-electron-regression-2334-20261215.md). 문서/로컬 커밋 뒤 목표를 일시 중지하고 새 재개 지시를 기다린다. CPP 일반·DN 중지도 유지한다.

**CP1471 / WB E2332 CPP 선행 완료.** 사제 정지의 현재 전투·두 운반체 TYPE와 도착의 로딩 깊이/미션 억제를 같은 장기 owner에 연결했다. 집중5/5·Carrier5/5·실제 Session 모드4행/권한4배열/송신6사례·제품/R 빌드가 통과했다. 현재/마지막 디컴파일 PC HJOW-Athlon 일치, 원문 변경 없음. [근거](docs/exe/cpp-priest-current-modes-1471-20261215.md). WB E2332 공유 구현·집중/같은 입력 재생·대응표/번들 마감을 완료했다. CPP 일반·DN 중지는 유지한다.

**2026-12-15 WB 재개·CP1470 선행 완료.** 새 사용자 목표로 WB를 재개해 원격 수입 재생 EL-9-01(E2323)·LAN10행 판정(E2325)·Gameplay 관측 준비(E2326·E2328)와 Electron E2329 3,547건·웹 Node26 E2330/Node22 E2327 각7,376건 정기 회귀를 마쳤다. CP1470은 남은 세 이동 상태를 현재 권한에 연결했다. CPP 집중5/5·Carrier5/5·송신6/6·실제 Session 네 권한 배열0/1/0/1·제품/R 빌드 통과. WB E2331은 공유 구현·대조·대응표/번들 마감을 완료했다. [CP1470 근거](docs/exe/cpp-motion-current-authority-1470-20261215.md). 다른 Gameplay 전역·모드와 새 C++ 관측은 EL-9-02~05에 남긴다. 이 재개는 DN이나 CPP 일반 작업 재개를 뜻하지 않는다.

**CP1468 / WB E2303 반영·수집 완료.** CarrierArrival의 기본true 권한 사본을 현재 Client 권한에 연결했다. Session 조회0/1/0/1·도착5/5(양판본406입력 포함)·관련10/10·송신6/6과 제품/R 빌드 성공이다. 새 실제 세 Client는 소유자2 SP1100→1300(+200)·수입 할당1회·종료0/0/0·FATAL/할당 진단0·설정 불변3/3을 확인했다. WB는 같은 입력56파일 fixture와 공유 권한·두 대응 행 반영을 마쳤고 Node26·22 관련각27/27·수입자료각7/7·일반제품21/21/집중1/1·기존 전체 장면 재생1/1·양쪽 빌드/관문을 통과했다. c2b JS 재생은 E2323 완료했고 halt·priest·cleanup 권한은 CP1470/WB E2331에서 판정·수정했다. 나머지 Gameplay 관측은 WB EL-9-02 잔여다. DN은 도착 판정이 이미 현재 `Authority.Boss`를 읽어 같은 결함이 없고(2026-12-15 DN 정리 확인), 대조 검사와 PORT_MAP 13행 base 갱신을 [DN-CP1467-1·DN-CP1468-1](LEFT_JOBS.dotnetpj.md#dn-cp1467-1468)로 남겼다. 현재/마지막 디컴파일 PC HJOW-Athlon·원문 변경 없음. [실제 결과·해시](docs/exe/cpp-carrier-arrival-authority-1468-20261215.md) · [WB·fixture](docs/elecpj-carrier-arrival-authority-2303-20261215.md).

**2026-12-15 CP1467 / WB E2301 반영 완료.** 세 운반체 경계를 호출 시점의 현재 송신 조회로 바꾸고 제품/R 빌드·실제 결선6/6·연관10/10과 실제 peer→host 동일18바이트 이동 요청을 확인했다. 광범위 Session 검사는 수정 전/후 같은 CHECK20개와 `0xc0000005`라 통과로 세지 않는다. 실제 수집은 이후 peer/remote의 별도 `contained 생성 SID 범위 오류`·종료0/1/1로 미완료이며 **CP1468**에서 선행 조사한다(UTF-8 로그 원문으로 ‘부모’ 표기 정정). WB는 공유 세 경계의 교체/해제 의미를 웹②·EL②로 맞추고 Node26·22 관련 각51/51·일반 제품21/21/집중1/1·양쪽 빌드/관문을 통과했다. DN은 집기·AI 이동 송신이 이미 호출 시점 조회라 변경이 없고, 아직 제품 호출자가 없는 회수·운반체 이동 수신은 R6 결선 때 같은 규칙(값 복사 금지)을 지킨다. 현재/마지막 디컴파일 PC HJOW-Athlon 일치·원문 변경 없음. [검사·실패·해시](docs/exe/cpp-current-carrier-sender-1467-20261215.md) · [WB 반영](docs/elecpj-current-carrier-sender-2301-20261215.md).

**사용자 제보/결정(2026-12-12) — CP-DECKCOL-1 생산 덱 최소2열, cpppj 완료(1464~1465)·webpj·elecpj 완료(E2053~E2062).** 원본 x86도 높은 화면/작은 다리 영역에서 유닛48개를 1열로 배치한다. 사용자 결정으로 **실제 표시 유닛24개 초과 시 최소2열**로 개선하며(원본과의 승인된 차이) **cpppj·dotnetpj·webpj·elecpj 모두 적용**한다. 기존3열 이상·24개 이하·고정 다리2/4/6은 유지한다. [공통 규칙·근거](docs/production-deck-columns-20261212.md). DN은 [DN-DECKCOL-1](LEFT_JOBS.dotnetpj.md#dn-deck-columns), WB/EL은 [WB-DECKCOL-1·EL-DECKCOL-1](LEFT_JOBS.webpj.md#wb-el-deck-columns)로 등록했다(WB/EL은 E2050의 칸 높이 기준 두 열 규칙을 개수 기준으로 바꾸는 WB-DECKCOL-1a/1b(E2053~E2056)·EL-DECKCOL-1a/1b(E2057~E2062)로 완료했고, DN은 DN-DECKCOL-1a~1c로 나눠 미착수다).

- [x] **CP-DECKCOL-1a 원본·cpppj 비교(1464 완료).** 원본 x86 두 정밀도196입력과 C++의 격자·항목·부착 호출 일치, 집중17/17, 실제 편집48개/다리6(800×600·1024×768은2열, 1280×1024는1열)·1-1 일반 생산 종료0·보호 불변. 작은 다리 수/원본 높은 화면은 새 원본 GUI가 아닌 격리 x86 대조라는 한계를 유지한다. [요약](cpppj/deck-columns-comparison-1464.json)
- [x] **CP-DECKCOL-1b 최소2열 구현·검증(1465 완료).** 24개 이하·기존3열 이상·고정 다리·슬롯/재고를 보존하고 집중20/20, 실제 편집 다섯 화면(800×600~1280×1024) 모두48개2열·다리6·종료0, 1-1 일반 생산·보호 불변을 확인했다. [검증/EXE 해시](cpppj/deck-columns-1465.json)

**사용자 제보 점검(2026-12-10) — CP1458~1462·WB/EL E1875~E1880 완료, DN 후속 남음.** 전체 보내기(All) 무동작은 cpppj에서 재현되지 않아 제품을 바꾸지 않았고 웹 이식 결함으로 확정·수정됐다. AI의 에너지 부족 위치 건설은 원본에도 있는 배치 직전 재검사 누락으로 확인한 뒤 사용자 승인으로 최종 에너지 재검사·D12 수송 유닛 검사를 원본과의 의도적 차이로 추가했고, 점검 중 찾은 MOD 공개 SP 사본 오류도 고쳤다. DN은 DN-SENDALL-1·DN-AIPOW-1b·DN-AIPOW-2·DN-MODSP-1이 남았다(DN 맨 뒤). [0.14](#user-reports-20261210)·[공통 계약](docs/user-reports-sendall-ai-energy-20261210.md). 원본과 같은 동작이면 고치기 전에 사용자에게 묻는다.

**공통 복원 결함 수정 후속 — CP1444(아크 스파이어0×0 빔)·CP1448(Surrounded 중앙섬 영역 읽기).** 두 수정 모두 WB/EL에 반영됐다(E1611·E1774). DN은1444를1.565~1.576에 반영했고 실제 Vicious 회귀 [DN-ARC0-3](LEFT_JOBS.dotnetpj.md#arc-spire-zero-footprint)은 `RawArcSpire` 본체 이식(R6) 뒤다. 1448은 DN이1.753부터 정적 `RawFortWorldLoad.ReadTerritory`를 써서 같은 결함이 없다(base·진단 차이 판정 [DN-CP1448-1](LEFT_JOBS.dotnetpj.md#dn-cp1448-territory)). 원인·검증은 [1절](#done)·[1444](docs/arc-spire-zero-footprint-20261202.md)·[1448](docs/exe/cpp-surrounded-territory-reader-1448-20261206.md).

**제품 범위(2026-12-15).** 제품1468/11.01은 6개 언어·출력 기본/향상·해상도별 FSR·QuickJS 모딩(단일 플레이 API·모드 관리·로컬 LAN 구성 일치/기존 ID 복구)·길게 눌러 오른쪽 클릭([0.13](#long-press-right-click), CP-LPRC-1~4 1450~1456, 메타 기본 이름 교정1456)·사용자 제보 점검1458~1462·생산 덱 최소2열1465·LAN 운반체 현재 송신/도착 권한1467~1468을 포함하며 최신 배포는 ZIP1431(제품1428·2,136항목)이다. 그 앞 완료: CP-MOD-1~5(1396~1429)·후속1430~1431, 사제 훈련 완료 기록1433, 메뉴 타이틀 높이1435, 최초 Edit 로딩창1438~1440([0.11](#edit-first-load)), 타이틀 업스케일1441~1443, 아크 스파이어1444, LAN UDP 공유1446~1447([0.12](#lan-udp-reuse)), Surrounded 영역 읽기 교정1448([1절](#done)). 남은 것은 멀티플레이어 취소 복귀([CP-MPCANCEL-1·2](#multiplayer-cancel-return))·보류 결정(D1·D8·D11, [0.2](#decisions))·사용자 직접 확인([0.3](#user-checks))·DN/WB/EL 후속(각 인계)이다. 작업/마지막 디컴파일 PC는 **HJOW-Athlon**, 원문 변경·재디컴파일 없음이다.

**AGENTS 변경.** 마지막 변경은 2026-12-01(사용자 커밋 `5920ad91b`~`309ffd034`: elecpj 신설, DN 맥·16차 DLSS 4.5 검토, 공통 글꼴 줄 정리)이며 모두 반영했고 그 뒤 변경은 없다(2026-12-12 정리1466 재확인). elecpj는 webpj 소스를 공유하고 Edit·멀티플레이는 cpppj 분석 기준, Windows에서는 cpppj와 같은 `%USERPROFILE%\Saved Games\Netstorm` 경로·파일 형식이다([WB 인계 7절](LEFT_JOBS.webpj.md#elecpj)). cpppj 1~15차 범위는 바뀌지 않았다. 커밋별 서술은 [1436 보관본](LEFT_JOBS.old.md#archive-20261202-through-1436)에 있다. **cpppj에서 options.cfg·진행·fort/english·LAN 패킷 형식을 바꾸면 webpj([3.6](LEFT_JOBS.webpj.md#cpp-delta))와 함께 elecpj(7절)에도 영향을 기록하고, 공통 복원 결함을 고치면 DN·WB/EL 대응 파일의 반영 여부를 각 인계에 등록한다([6절](#rules-ops) 11번).**

| 구분 | 현재 기준 / 다음 행동 |
| --- | --- |
| 제품·배포 | **제품1472/11.01**: CP1471까지의 현재 권한/모드 수정과 시작 화면·Edit 장부 이동 CP1472를 포함한다([해시·검증](docs/exe/cpp-startup-editor-fixes-1472-20261216.md)). 최신 ZIP1431은 제품1428이라 이후 수정 미포함. 다음 ZIP 생성 시 제품1472 이상 EXE를 사용한다. |
| 현재 작업 | **제품1478·최종 미션 엔딩 CP-END-1~3 완료1476~1478·CP-MPCANCEL-1·2 진행([0.15](#final-campaign-ending)).** CP1467~1468에서 실제 원격 수입 SP+200·종료0/0/0을 확인했고 WB는 그 입력의 같은 입력 재생(EL-9-01)을 E2320까지 이었다. 광범위 Session 검사의 기선 동일 CHECK20개/충돌은 별도 잔여로 보존한다. CP-LPRC-5(D11)·D1/D8 보류와 사용자 확인은 유지한다. D13은 2026-12-15 사용자 결정으로 정리했다. WB·DN 후속은 각 인계가 기준이다. |
| 사용자 결정(2026-11-29) | ① **출력 프레임 기본/향상:** CP1390·배포1391, WB E1503 완료, DN-FR-1~4 미구현([0.9](#output-frame-quality)). ② **6개 언어:** CP1392~1394, WB E1504 완료, DN-LANG-1~4 미구현([2.2](#language-expansion)). ③ **QuickJS 모딩:** CP-MOD-1~5 완료1396~1429, WB 계약/기준 구현 E1470~E1484 완료, DN은 MOD-1 계약만 완료(WB E1470)·MOD-2~5 미구현(D7). elecpj는 공유 소스로 WB 결과를 쓴다([WB 7절](LEFT_JOBS.webpj.md#elecpj)). |
| LAN | 상대 봇1364~1370·골렘1373·추가 건설1374·기존 ID 복구1375·최신 제품 재확인1380(공유7,305/로컬51·SP 일치·세 종료0)을 마쳤다. **D9: 원본대로 전투 중 새 ID 참가를 추가하지 않는다.** elecpj의 LAN·내장 로컬 서버는 이 cpppj 구현을 분석 기준으로 삼는다(TCP가 어려우면 외부 서버 없는 대체 통신·elecpj끼리 호환만 허용, AGENTS). [봇 안내](docs/testing/cpp-lan-opponent-guide.md)·[공통 LAN 확장](docs/netstorm-common-mod-lan-v1-20261130.md) |
| 기존 관문 | 최신 M8 관문1327(제품1326)·일본어 최종 관문1362는 당시 범위의 완료 기록으로 유지한다. 이후 집중/실행 검증을 전수 관문 재실행으로 세지 않는다. [3절](#final-gate)·[검사 기준선](#baselines) |
| WB 후속 | 고정 기준선1,160행·대상1,007단위(port275/session732)·partial/todo0. 클릭 시작·메뉴·미션/스커미시·생산/건설/전투·저장과6개 언어를 구현했고 사용자 실제 완주·문장·물리 표시/음향·DN 모딩 적합성은 남았다. CP1470/1471 현재 권한·모드/TYPE는 E2331/2332 반영, 웹 번들6,146,334바이트. 최신 웹 정기는 Node26 E2330·Node22 E2327 각7,376/7,376이다. **E2321 재개 후 E2334에서 사용자 요청으로 다시 중지.** [WB 현재 상태/인계](LEFT_JOBS.webpj.md#next)·[3.6](LEFT_JOBS.webpj.md#cpp-delta) |
| EL 후속 | 상위7/14, 개발 실행·Windows x64 ZIP의 메뉴/미션/파일·Edit/Test Battle·로컬 서버/LAN·로컬 MCP를 구현했다. 실제 두 창 Start/전투/재접속과 C++ 같은 입력 Session6개 일치, 원격 수입 재생 EL-9-01(E2323)을 확인했다. E2333 Gameplay 하위 owner 관측기는 독립 C++ 입력 검증까지이며 실제 같은 입력 대조 EL-9-02~05는 남았다. Electron 정기 E2334는3,552/3,552·실패/취소/skip/todo0. **E2334 마감 후 사용자 요청 중지.** 다음 수집/보존 연결·나머지 전역·재접속/메타/두 창/Players·품질/장치/사용자 확인은 [WB 인계](LEFT_JOBS.webpj.md#next-elecpj)·[E2334 마감 인계](docs/elecpj-electron-regression-2334-20261215.md)를 따른다. |
| DN 후속 | **완료:** 가격/난이도·정지 커서1.215, 생산 격자 DN-GRID-1~2 1.230, 메뉴 타이틀 높이1.415·RGB 업스케일1.440, 메인 메뉴 Options·Help 표시 순서1.441, 아크 스파이어 DN-ARC0-1~2(1.565~1.576), 최초 Edit 로딩창 DN-EDLOAD-1~2(1.651~1.653·1.792~1.796), 시계 역행·simulconnect DN-MP-06·09(1.777·1.782), 사제 훈련 완료 기록1.784, 튜토리얼 문구표 DN-TUT-1(1.791), 갈무리11 판독기·혼합 판정1.794~1.795, 정기 실패 규명 DN-REG-1·2(1.807·1.903), 길게 누르기 DN-LPRC-1·2(1.895~1.898), 메타 기본 이름 [DN-CP1456-1](LEFT_JOBS.dotnetpj.md#dn-cp1456-meta-name)(실제 TCP 메타 확인은 R11), 배치 직전 에너지 재검사 DN-AIPOW-1a(1.962~1.966). 2026-12-11 정리 뒤 새 `[x]`는 R6-G1~G4(AI 세션 진입점·Dais/룬·배치 건설·live 틱 부착, 2.052~2.055)와 사용자 목표 요새 적재 DN-FORTPOP-1a~c(2.152)다. **현재(2.194, 2026-12-15 멈춤):** 2.153~2.194에서 튜토리얼 목표 표시와 미션 수명·창 크기 처리(DN-TUT-2·3), 갈무리11 출력과 한국어 임무 본문·화면(DN-KO-1, 2.189~2.190), 월드 객체 메뉴와 단일 미션 게임 메뉴 하위 명령(R6-G5, 2.160~2.188), 덱 크기 변경·창 제목(2.194)과 미션 진입 덱 도킹 결함 수정(DN-DECK-VISUAL-1)을 마쳤다. R6-G1~G5 완료, R4 2/8·R5 3/5·L2 0/34·아직 플레이 불가. 정기 전체는 2.194에서 Assets392·Core4,774·Client5,756 모두 통과했다(다음 2.198). **다음:** 생산 덱 DN-DECKCOL-1a·1b → CP1467·1468 대조(DN-CP1467-1·DN-CP1468-1) → R6-G6·DN-DECKCOL-1c → R6 나머지 → 메뉴 경로 진행 검증 묶음 DN-V3 → R5/R4 마감·R7 → R11 → R8/R9 → 제보 항목([DN 인계](LEFT_JOBS.dotnetpj.md#autonomous-order)·[검증 묶음](LEFT_JOBS.dotnetpj.md#verify-bundles)). **남음:** 생산 덱 최소2열 [DN-DECKCOL-1a~1c](LEFT_JOBS.dotnetpj.md#dn-deck-columns)(정책 위치 `InventoryGump.cs` `AttachGrid`·`HostProductionWindows.Root.cs` `TeleportGrid`)·DN-RES-1~4·DN-TUT-4·[DN-LPRC-3~4](LEFT_JOBS.dotnetpj.md#long-press-right-click)·DN-FR-1~4·DN-LANG-1~4(한국어 외)·MOD-1-CP/MOD-2~5([계획1430](docs/dotnet-modding-port-plan-20261130.md))·DN-ARC0-3(R6)·DN-CP1447-1~2·DN-CP1448-1(R11)·DN-CP1467-1·DN-CP1468-1·시험 격리 [DN-ISO-1](LEFT_JOBS.dotnetpj.md#dn-iso-1)·제보 후속 DN-SENDALL-1·DN-AIPOW-1b·DN-AIPOW-2·DN-MODSP-1([맨 뒤](LEFT_JOBS.dotnetpj.md#user-reports-20261210))·스커미시 아이콘1387·DN-MP-02~05·07·08·추가 요구1328~1330·Reset All·최초 실행 잔여·글꼴/창 아이콘 사람 확인([0.6](#first-run)~[0.8](#exe-icon))·리눅스/맥·DN-DLSS-1~3. PORT_MAP은3,166줄(자료3,160행, 고유 base840 모두 commit)이며 base 뒤 cpppj가 바뀐 재대조 대상은625행/cpp174파일이다(2026-12-15 정리 재집계, CP1467·1468로 13행 증가). 계약: [튜토리얼](docs/tutorial-objectives-porting-20261127.md)·[생산 격자1386](docs/exe/cpp-production-grid-parent-loss-1386-20261129.md)·[LAN](docs/dotnet-cpp-lan-followup-20261126.md)·[생산 덱](docs/production-deck-columns-20261212.md). |
| 보류·사용자 확인 | CD10.72 실행 복원(D1)·한국어 선명도(D8)는 보류다. 자연 완주·실물 LAN·물리 입력/다른 모니터·DPI/Windows11·ARM·탐색기 아이콘·출력 프레임 육안/청취·모국어 문장 교정은 [0.3](#user-checks), 필요한 결정/자료(사용자 실제 폴더 부수 효과 D13 포함)는 [0.2](#decisions)를 따른다. |
| 후속 시 | 구체적 보류/제보 항목의 새 지시가 있으면 그때의 다음 번호부터 새 단위로 연다(1450~1456은 CP-LPRC-1~4, 1457·1463·1466은 문서 정리, 1458~1462는 사용자 제보 점검, 1464~1465는 생산 덱, 1467~1468은 LAN 운반체 송신/도착 권한, 1469는 문서 최신화, 다음 단위1478). 자동 플레이는 먼저 [AI 검사 안내](docs/testing/cpp-autoplay-test-guide.md)를 읽고 [도구](tools/cpp_campaign_autoplay.py)를 사용한다. MP·MOD LAN 계약은 [DN 후속](docs/dotnet-cpp-lan-followup-20261126.md)·[공통 LAN 확장](docs/netstorm-common-mod-lan-v1-20261130.md)과 공유하되 CP 검증을 DN/EL 검증으로 세지 않는다. |

<a id="user-requests-20261123"></a>

**사용자 추가 요구(2026-11-23 goal, 단위1328~1330 — cpppj 완료).** 공통 요구는 cpppj가 규칙을 먼저 정하고 webpj(elecpj는 공유 소스)·dotnetpj가 따른다([WB](LEFT_JOBS.webpj.md#next)·[DN](LEFT_JOBS.dotnetpj.md#now)). 요구 원문과 단위별 세부는 [1339 정리 전 보관본](LEFT_JOBS.old.md#archive-20261124-through-1339)에 있다.

- [x] **방향키 카메라 이동(1328).** 게임 중 ↑↓←→로 카메라를 32논리픽셀/누름·Windows 반복으로 옮긴다(원본에 없는 추가 요구, 가장자리·Alt·가운데 버튼·미니맵·화면 위치 키와 별도). TextEntry·채팅 커서 이동(`TextEntryGump.cpp:194~199`)과 조각을 든 상태의 좌우 회전(`RawCampaignCursor.cpp:179~180`, 0x250000/0x270000)이 우선이다. DN/WB가 따를 계약: [근거](docs/exe/cpp-arrow-camera-1328-20261123.md).
- [x] **ESC 게임 메뉴 한국어 점검(1329).** Game·View·Options·Players·About와 하위를 실제 GUI로 점검해 누락23키·프레임 속도 번역 경계를 고쳤다. webpj에서 제보된 Players 글자 깨짐은 cpppj에서 재현되지 않았다. [근거](docs/exe/cpp-esc-menu-korean-1329-20261123.md).
- [x] **정보(About) ▸ 버전 창 Copyright(1330).** 원본 Tell `[About]`의 원작/10.78 Ticonderoga 표기를 보존하고 `11.01 … HJOW`와 `Copyright 2026 HJOW`를 세 언어 창에 추가했다. [근거](docs/exe/cpp-about-copyright-1330-20261123.md).

<a id="tutorial-next-condition"></a>

**사용자 추가 요구(2026-11-27, 1371~1372 완료).** 원본에 없던 튜토리얼 진행 조건 안내를 우선 구현했다. 공식 초기 미션6개의40단계·영어/한국어/일본어·배경 없는 우측 하단 글자·원본 진행 상태 읽기 전용 결선을 완료했다. Release 성공·집중22/22·실제GUI19경로/모두 종료0·보호2,810파일 불변이다. [조건표](docs/exe/cpp-tutorial-objectives-1371-20261127.md)·[구현/검증/화면](docs/exe/cpp-tutorial-objective-display-1372-20261127.md). 포획/희생·특정 적 공격/승리의 튜토리얼 후반 자연 전환은 사용자 확인으로 남긴다.

- **적용 범위.** 초기 미션(튜토리얼)의 미션 진행 중에만 표시한다. 일반 캠페인·스커미시·멀티플레이·편집 모드로 확대하지 않는다.
- **표시 내용.** 현재 단계에서 다음 알림창 또는 미션 종료창이 뜨기 위해 충족해야 하는 조건을 문구로 계속 보여 준다. 단순한 최종 승리 목표가 아니라 현재 기다리는 다음 단계의 실제 조건을 안내하고, 단계가 바뀌면 문구도 갱신한다.
- **표시 형태.** 화면 우측 하단에 글자만 표시한다. 글자 뒤에는 게임 화면이 그대로 보여야 하며, 별도 배경·패널·불투명 또는 반투명 상자를 넣지 않는다. 기존 HUD와 조작을 가리지 않도록 배치한다.

- [x] **TUT-1~5 cpppj 완료.** 조건 조사·39키 문구·우측 하단 표시·진행/수명 연동·허용 범위 검증을1371~1372에서 마쳤다. 세부 완료 기준과 경과는 [1380 보관본](LEFT_JOBS.old.md#archive-20261127-through-1380)과 위 단위 문서에 있다.
- **DN/WB 필수 후속(2026-11-27).** 같은40단계 안내를 두 프로젝트에도 적용한다. WB는 E1386~E1389에서 완료했고(elecpj는 공유 소스로 포함) DN은 DN-TUT-1(조건·문구 자료, 1.791)·DN-TUT-2(표시, 2.153~2.159)·DN-TUT-3(진행·미션 수명·창 크기 변경, 2.191~2.193)을 마쳤고 DN-TUT-4(화면비·전체화면 검증·배포 확인)가 남았다. [공통 계약](docs/tutorial-objectives-porting-20261127.md)·[DN-TUT-1~4](LEFT_JOBS.dotnetpj.md#tutorial-objective-port)·[WB-TUT-1~4](LEFT_JOBS.webpj.md#tutorial-objective-port).

<a id="decisions"></a>

### 0.2 사용자 결정/정보 대기

별도 지시 전에는 아래 권고 범위를 유지한다.

| ID | 항목 | 현행 기준 / 필요한 결정 |
| --- | --- | --- |
| D1 | CD10.72 범위·CD 정책 | **CD판 실행 복원은 보류**. 재개 시 메뉴+튜토리얼 최소 범위부터 권고하며 세부 단위는 [CD-R1~R4](#cd1072-resume)다. 로컬 `CDDir`+표시 파일로 확인하며 CD 삽입 대기·온라인 검증은 복구하지 않는다. 언어 확장의 선행 작업인 CD 번역 자료 조사·재사용 계획은 이 보류와 구별한다([2.2](#language-expansion)). |
| D2 | 출력 프레임 기본/향상 | **2026-11-29 결정 완료.** 60/75/120 상한 선택을 없애고 기본(원본10.78의 대상별 출력·기본값)/향상(모든 동적 출력의 프레임 수2배·보간)으로 바꿨다. 비행체만의 선택 보류를 대체한다. CP1390·배포1391과 WB E1503(기본만 사용·향상 잠금)은 완료, DN은 대기다. [공통 계약](#output-frame-quality) |
| D3 | 일본어·6개 언어 지원 | 일본어1362 AI 범위 완료를 유지한다. 독일어·프랑스어·스페인어는1392 원천 조사·1393 공통 자료/제품 구현·검증·배포1394 완료다(독일어 원본 번역 재사용, 프랑스어/스페인어 원본 시험 자료 거부). 모국어 교정·물리 IME는0.3 사용자 확인이다. [확장 근거](docs/language-expansion-20261129.md). |
| D4 | 알려진 버그12건 | NB28 설계 기준, NB01/06/13/14/19/21/25/26/27/32/33 재현 조건·올바른 동작이 필요하다. [건별 필요한 자료](docs/exe/cpp-known-bugs-status-20261111.md). |
| D5 | NB04·NB29 공식 | 현행 Even 구역 순서 섞기·6명 이후 인당 간헐천6개 증가 공식을 유지한다. 변경 목표가 주어질 때만 조정한다. |
| D6 | 스커미시 시작 섬 | 현행22개 모양 후보·사람 남쪽(소유자1)을 유지한다. 위치/모양 확장은 선택 사항이다. |
| D7 | QuickJS 모딩 | **CP-MOD-1~5 전체 완료1396~1429, DN 단계 계획1430·제작 안내/배포1431 완료.** 단일 플레이/로컬 LAN 관리·구성/입장/실행/기존 ID 고정/오류 복구를 검증했다. 공개 API/기존 입력 의미와 파일/네트워크/OS 비노출을 유지한다. [모딩](#cpp-modding)·[한국어 안내](docs/modding/mod-development.ko.md)·[English](docs/modding/mod-development.en.md) |
| D8 | 한국어 글자 선명도(2026-11-23 기록, 작업 보류) | ① 전체화면 확대 방식: 현행 픽셀 중심 최근접 비정수 확대(`ScreenPresentation.cpp` `ScaleScreenPresentation`)를 유지할지, 정수 최근접 뒤 부드러운 축소(webpj `sharp`)나 8차 안티앨리어싱·FSR 경로와 묶을지. ② '고해상도 글자 층'(아래 0.7) 채택 여부와 글꼴(갈무리11 정수배 또는 Noto Sans KR 등 외곽선 글꼴; AGENTS.md 지정은 현재 갈무리11). ③ 한국어 큰 슬롯 배율·굵기를 webpj(제목 2배·보통체)와 맞출지. 결정 전에는 현행 유지. |
| D9 | 진행 중 LAN의 새 ID 참가 | **1380 사용자 결정 완료(2026-11-27): 원본대로 유지, 새 ID 중도 참가 기능은 추가하지 않는다.** 기존 ID의 저장 복구는1375 완료이며 현재 작업 범위를 확장하지 않는다. |
| D10 | Git 제외 산출물 복원(2026-12-03 정리1445 확인) | **해결(2026-12-03).** HJOW-Athlon의 `H:\Workspace\git`가 새로 만들어져 없던 Git 제외 산출물(디컴파일 `extracted/refined/`·Release EXE·`extracted/` ZIP·WB/EL/DN 산출물)을 옛 위치 `I:\Workspace\git\NetstormReborn`에서 없는 파일만 복사해 복원했다(1,046,602파일·221.8GB, 릴리스 EXE·ZIP1431 SHA-256 일치, 덮어쓰기 없음, CP 정션 시험 임시 자료만 제외). 새 체크아웃에서 같은 부재가 보이면 옛 위치 복사 또는 재디컴파일(`tools/ghidra/refine_all.ps1`)·재빌드·ZIP/오라클 재생성으로 먼저 확보한다. 2026-12-12 정리1466에서 `extracted/refined/` 존재를 다시 확인했다. 복사 목록·발견 당시 기록은 [1448 보관본](LEFT_JOBS.old.md#archive-20261206-through-1448) 0.2절. |
| D11 | 조각 회전 대체(2026-12-06 등록, **보류**) | 길게 눌러 오른쪽 클릭([0.13](#long-press-right-click))에서 조각을 든 상태의 오른쪽 클릭 회전은 변환하지 않고 다른 대체 방안을 고안하기로 했다(사용자 지시). **같은 날 사용자 지시로 보류했다: 사용자가 나중에 결정해 알려 줄 때까지 방안을 고르거나 착수하지 않는다.** 후보 R-A 조각을 든 동안 회전 버튼 표시(권고)·R-B 집은 HUD 칸 다시 누르기·R-C 두 손가락 탭과, 터치에는 hover가 없어 미리보기를 목적지에 먼저 맞출 수 없다는 고려 사항은 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11)에 있다. 결정 통보 전에는 CP-LPRC-5·DN-LPRC-4·WB-LPRC-4에 착수하지 않는다. |
| D12 | AI 수송 유닛의 에너지 없는 배치(2026-12-10 등록·결정) | **결정 완료(2026-12-10): 에너지 검사를 추가한다.** 원본 `00415920`(cpppj `RawAiCollectors::PlaceInHome`·웹 `placeInHome`·DN `RawAiCollectors.PlaceInHome`)에는 검사가 없어 원본과 의도적으로 달라진다. cpppj는1461, webpj·elecpj는 E1878~E1879에서 구현·검증을 마쳤고 dotnetpj는 [DN-AIPOW-2](LEFT_JOBS.dotnetpj.md#user-reports-20261210)로 남았다(DN 맨 뒤). 규칙은 [공통 계약 6절](docs/user-reports-sendall-ai-energy-20261210.md). |
| D13 | 사용자 실제 폴더 부수 효과(2026-12-12 정리1466 등록, **2026-12-15 사용자 결정으로 정리 완료**) | WB E2050의 cpppj 비교 첫 실행이 `NETSTORM_USER_DATA` 격리 없이 돌아 `%USERPROFILE%\Saved Games\Netstorm`에 맵434파일·Editor 카탈로그·로그를 만들고 `Saves/options.cfg`를 다시 썼으며, 같은 날 13:15:02에 폴더 안 전체(E2050 이전 `Saves/!state.dat`·`logs`·`Cache` 포함)가 지워졌다(삭제 경위 미확인, 실행 명령·관측 세부는 [1468 보관본](LEFT_JOBS.old.md#archive-20261215-through-1468)). **2026-12-15 사용자 결정:** `options.cfg`는 기본 제공 파일이 아니라 게임 최초 실행 때 생성되어야 하므로 삭제가 맞다(확인 때 이미 없었다). 그 뒤 격리 없이 생긴 `Saves/`(2026-12-13 02:18)와 `Saves/!state.dat`(2026-12-15 06:43:49, 976바이트, `Player`·`0x11223344` 시험 값, DN Client 정기 전체 회귀 06:40~06:47 중 생성)도 시험 결과물이라 사용자 지시로 지웠다. 폴더는 지금 비어 있고 복원은 하지 않는다. 남은 일은 원인 시험을 찾아 격리하는 [DN-ISO-1](LEFT_JOBS.dotnetpj.md#dn-iso-1)과 [6절](#rules-ops) 12번 재발 방지다. |

<a id="cd1072-resume"></a>

**D1 재개 시 세부 단위(2026-11-30 분할, 사용자 재개 지시 전 착수 금지).** C1 구동 원인·해결 방안과 C2 판본 게이트 목록은 [C1·C2](docs/exe/cpp-cd1072-startup-and-gates-20261111.md)에서 마쳤다. CD 로컬 자료/실행 옵션/기본 화면 크기/메시지 Gump/설정 CDDir/전투 옵션8바이트/Player 초기화 API는1302~1309, 미션 Start·AI 설정의 순수 몸체는1310까지다. 아래는 권고 최소 범위(메뉴+튜토리얼)인 C3·C5의 남은 순서이며 근거는 [보류 인계](docs/exe/cpp-cd1072-deferred-20261114.md)·[튜토리얼 설치 경계](docs/exe/cpp-cd1072-tutorial-integration-audit-20261114.md)다. 보류 인계의 미완성 `prepare.py`는 그대로 실행하지 않는다.

- [ ] **CD-R1 Tell(HTML) 창 CD판.** CD `HtmlWindowGump`(실제 크기0x11e8)·Factory 단일 Parse·Metadata7패턴·Fit 중심 계산을 복원하고 `RawMenuHtml.inc`의 PATCH 전제 게이트를 판본별로 나눈다. 완료 기준: CD 원문(`004c2210`~`004c3430`) 대조 집중 검사 통과, 10.78 Tell 창 상태/화면 대조 불변.
- [ ] **CD-R2 Player·Start/AI 실제 결선.** 1309 Player 초기화 API와1310 Start/AI 순수 몸체를 실제 CD Session에 연결하고 172바이트 Player 기록·Early 1 판정(`00410c60`)·단계 증가(`00410be0`)를 더한다. `00411570`은 지정 단계 이동이라 단계 증가로 쓰지 않는다. 완료 기준: 원문 대조 집중 검사 통과, 기존 PATCH fixture·호출자 불변.
- [ ] **CD-R3 CD 월드 설치.** SessionAssets·World에 CD 판본을 전달하고 CD 공장·Pop·Graph를 같은 공유 저장소에 연결한 뒤 Guide·Start를 켠다. 완료 기준: 도달 생성자를 원문 순서로 복원하고 Tutorial1 월드 조립이 명시 오류 없이 끝나는 집중 검사 통과.
- [ ] **CD-R4 실행 검증(C5).** `originalCD` 사본을 `--run <사본> --cd --window`로 실행해 메인 메뉴→튜토리얼 진입·대기를 확인한다. 완료 기준: 실제 실행 종료0·FATAL0, CD 삽입 대기/외부 접속 없음, originalCD 해시 불변, 10.78 관련 집중 검사 불변.
- 최소 범위 밖(CD 일반 전투·모든 미션·CD LAN 호환 C4)은 D1에서 따로 결정한다.

<a id="user-checks"></a>

### 0.3 사용자 확인 대기 — AI 실행 제외

| 영역 | 확인할 것 |
| --- | --- |
| 플레이·동일성 | 모든 시나리오 자연 완주, 사제 포획/희생·특정 적 공격·승리, 전체 화면/음향 동일성. |
| MP·LAN | 실제 LAN/Join/Test Battle·debugBurst·Outpost·희생 안내 UI/패킷, 메타 맵 커서 깊이0 반례, 로비 섬 사제·거주 구역 표시. TCP/IP 상대 봇으로 AI가 확인한 범위(대기실·두 참가자 시작·시계·재접속·서버 인수·Wind 신전 배치/SP/복구 저장·골렘 생산·추가 건설·기존 참가자 복구, 1364~1375, 최신 제품 재확인1380)는 [봇 안내](docs/testing/cpp-lan-opponent-guide.md)에 있다. 새 ID 추가는 D9에서 하지 않기로 확정했다. 실물 LAN·물리 환경 확인은 사용자 몫이다. |
| 한국어 | 물리 IME·클립보드·본문 문장 교정. 좁은 창의 영문/한글 혼합 H2 제목 잘림은 근본 원인 미확정이다. |
| 일본어 | 물리 IME·클립보드·번역/라이선스 저작권 줄·화면 크기별 굵기. 가변 Noto Sans JP 기본 인스턴스는 Thin이다. |
| 알려진 버그 | NB03/05/09/10/11/18/19/22/23의 실제 조작·장시간·MP·교전 확인. 건별 조건은 [현황표](docs/exe/cpp-known-bugs-status-20261111.md)를 따른다. |
| 난이도·스커미시 | AI 속도 체감·게임 중 변경 반영, 금지 유닛의 AI 적용·동맹/전투/승패·유닛 이름·MP 규칙 섬 배치 체감. |
| 화면·설치 | 1390 기본/향상의 원본 기준 출력·2배 보간 육안 품질/소리 동기·실제 주사율 확인([0.9](#output-frame-quality)), 실물4K/FSR(1384의1920·2560·3840 폭 네 화면비 출력 포함)·활성 전체화면·다른 모니터/DPI·앱 전환·청취, 실제 Program Files/UAC·CD·Windows11/ARM. |
| 초기 미션 진행 안내 | 1372의40단계 안내 구현·초기6미션 진입·실제 F4 단계 변경/F8/미션 전환·이탈은 확인했다. 튜토리얼 후반 포획/희생·특정 적 공격·승리의 자연 진행은 사용자 직접 확인이다. |
| 미션 흐름·관전 | 실제 승리 창의 Next Missions 버튼 클릭(1320), 테스트 자동 플레이 관전 카메라의 희생 의식 중 제단 이동·전체 자연 플레이/원본 전략 동일성(1312·1326). |
| 모딩·MOD LAN | 실물 LAN(두 PC)의 MOD 구성 일치/불일치·기존 ID 복구, 물리 입력의 모드 관리 UI 사용, KO/EN 제작 안내 문장 검수. AI가 확인한 범위(1410 실제 GUI17회·1421~1428 로컬 TCP 봇·1429/1431 압축 해제본 실행)는 [0.10](#cpp-modding)·[1431](docs/exe/cpp-mod-author-guides-1431-20261130.md)에 있다. |
| 아이콘 | cpppj 배포 ZIP 압축 해제본의 탐색기 아이콘 표시([0.8](#exe-icon)). |
| 길게 눌러 오른쪽 클릭 | 실물 터치스크린·펜의 체감, Windows 터치/펜 '길게 눌러 오른쪽 클릭' 설정 켬/끔 조합([0.13](#long-press-right-click)). AI는 마우스 물리 입력24사례(1453~1456)만 확인했다. |

<a id="stages"></a>

### 0.4 AGENTS 단계별 상태

10.78의 구현 마감과 전체 플레이·물리 환경 확인을 구별한다. 2026-12-01 AGENTS 변경(elecpj 신설·DN 맥/16차)은 cpppj 단계 범위를 바꾸지 않는다([0.1](#now)).

| 단계 | 상태 | 잔여 |
| --- | --- | --- |
| 1차 10.78 복원 | 비MP 활성 범위 마감, 최초 상태 교정/검증1314 완료, 사용자 제보 복원 오류 수정1444(아크 스파이어0×0 빔), 사용자 제보 점검1458~1462(AI 배치 에너지 검사 추가는 승인된 원본과의 의도적 차이), 생산 덱 유닛24개 초과 최소2열1464~1465(승인된 의도적 차이) | 최종 미션 엔딩 CP-END-1~3 완료1476~1478([0.15](#final-campaign-ending)). 자연 완주·전체 동일성은 사용자 확인. 최신 전체34진입은1327 완료, 검사 기준선은4.2절 |
| 2차 Windows10/11 | 호환 구현 마감 | 다른 모니터/DPI·Windows11/ARM 실기 |
| 3차 LAN·Outpost | 구현·정적 대조 마감, TCP 상대 봇 실행 검증1364~1370·1373~1375·1380(기존 참가자 복구까지 완료), MOD 구성 일치/불일치·기존 ID 복구 TCP 관문1411~1428 완료, UDP 첫 bind 공유1446~1447·Surrounded 중앙섬 영역 읽기 교정1448·메타 링 기본 이름 결선1456 | D9 원본 범위 확정([0.1](#now)), 실물 LAN은 사용자 확인 |
| 4차 MCP·와이드 | 구현 마감, 1384에서 최대1280×720·800·960·1024로 변경(AGENTS `33aae129b`) | 구체적 누락 제보 시 재개 |
| 5차 사용자 홈·맵 목록 | 구현·읽기 전용 설치 확인, 최초 Edit 이관 로딩창·진행률1438~1440 완료([0.11](#edit-first-load)) | 실제 Program Files/UAC |
| 6차 한국어 | K1~K5·갈무리11 전환/상수 분리1322 완료 | 사람 검수·물리 입력·다른 DPI, 전체화면 글자 선명도는 D8 |
| 7차 오류·상세 로그 | 완료·1377 표시/Regular 문맥 보완18/18 | 던진 위치 스택 없음·ARM64 레지스터 미구현 |
| 8차 AA·FSR1.0 | 구현 마감, AA 기본OFF·FSR은1389에서 해상도별 자동ON/OFF·직접 선택 제거, 1384의 출력1920·2560·3840 폭(입력1280) | 실물4K·성능·물리 출력 |
| 9차 시나리오 편집 | S1~S4 완료 | 없음 |
| 10차 알려진 버그 | 34건 판정 마감, NB18 운반물 방어 교정1339 | D4/D5·사용자 확인 |
| 11차 난이도 | 구현 완료, 1312 동맹 AI 판정 보정·1383 메인 Options에서만 변경 | 실제 전투 체감 |
| 12차 스커미시 | UI·MP 규칙 월드 완료 | D6·사용자 확인 |
| 13차 기타 언어 | 일본어1362·독일어/프랑스어/스페인어1393 구현/제품 검증·배포1394 완료([CP-LANG-1~5](#language-expansion)) | 사람 문장 교정·물리 입력 |
| 14차 QuickJS·모딩 | v0.18.0 정적 탑재·자체 검사·ARM64 교차 빌드 완료. CP-MOD-1~5 완료1396~1429(단일 플레이 API·관리·LAN·배포), 제작 안내1431([0.10](#cpp-modding)), MOD 공개 SP 사본 정규화1462 | ARM64 실기, 실물 LAN·문장 검수는 [0.3](#user-checks) |
| 15차 설정 초기화 | **1325 완료** | 없음. 집중6/6·실제GUI8경로, 초기화 후 정상 종료·최초 상태 재실행 및 맵/로그 보존 |
| 후순위 | 출력 프레임 기본/향상·완성 화면2배 보간1390 구현/제품 검증, 배포1391 완료([CP-FR-1~4](#output-frame-quality)) | 물리 육안/청취 확인, CD 실행 복원 보류(D1) |

### 0.5 기준값

| 항목 | 현재 기준 |
| --- | --- |
| 서버 정책 실제 검증1447 | UDP 첫 bind 공유·compact 지연·메타 그림 삭제 결선·집중13/13·실제 Native 서버 선실행/내부 실행 Client 각 종료0·기존 직접 대기실 두 종료0·보호2,816파일 불변(당시 `R.exe` `4d5f19b7…`·`Netstorm.exe` `8c22142d…`, 전체 값은 근거 문서). 다음 ZIP은 아래 현 제품1468의 두 EXE를 쓴다. [1447](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)·[기계 요약](cpppj/lan-udp-reuse-1447.json) |
| 이전 제품1465 | Release `Netstorm.exe` SHA256 `8f3650b6064bb8d4a7ec23a8099d3e669671cd5249d98c2bd18b9324f9f998fa`, `R.exe` SHA256 `1f8284a7455655bd1550f4a389088457e15091ecefe18d4058fc4de9c3586e9e`. 최소2열 구현·집중20/20·실제 편집5화면/일반1-1 생산·각 종료0·보호 불변·Release 성공. [1465](docs/production-deck-columns-20261212.md)·[검증 JSON](cpppj/deck-columns-1465.json) |
| 이전 제품1468 | Release `Netstorm.exe` SHA256 `29ccf5a739a617136cae008de524c6c5f7b85ca732fdde3aeff4b8239d8ac7b7`, `R.exe` SHA256 `a3121a8cb1cf90d1fcc476def55ec7762d9b666995008e733e22e5042a5d2625`. CP1467 현재 운반체 송신·CP1468 도착 권한 결선, 관련10/10·송신6/6·실제 세 Client 원격 수입 SP+200·종료0/0/0·Release 성공. 새 ZIP은 만들지 않았다. 2026-12-15 문서 최신화1469에서 작업 트리 Release 두 EXE(2026-12-15 06:04 빌드)의 SHA-256을 확인했다(`Netstorm.exe`는 1468 근거 문서 값과 같고 `R.exe`는 이때 실측). [1467](docs/exe/cpp-current-carrier-sender-1467-20261215.md)·[1468](docs/exe/cpp-carrier-arrival-authority-1468-20261215.md) |
| **현 제품1472·다음 배포** | Release `Netstorm.exe` SHA256 `1aab88beb6d43bb90f66734fe4fa98ed26df6025b68101bfe6c5812ad043c729`, `R.exe` SHA256 `28fa45404933b1165c3d8aa746f8aefaa3aa8d4e82a06b32999d1347ed38806a`. 시작 로딩/향상 스플래시·Edit 장부 경로 이동 수정, 관련57/57·격리 실제 창6회 종료0·제품/R 빌드 성공. 새 ZIP은 만들지 않았다. [1472](docs/exe/cpp-startup-editor-fixes-1472-20261216.md) |
| 실행·플레이 | 10.78 메뉴·미션·스커미시 플레이 가능. CD는 메뉴만 확인했고 튜토리얼/플레이 미완료다. 전체 원본 동일성은 미확정이다. |
| ZIP·전체 검사 | **최신 ZIP1431**은 제품1428·2,136항목 전수 SHA256·한글 경로 사본 제작 예제 실제 로그/종료0·설치/보호 불변([1431](docs/exe/cpp-mod-author-guides-1431-20261130.md)). 기존1429의 MOD/off·고정/오류 복구9프로세스 관문은 별도 유지한다. 전체 관문은 **1327 M8**(제품1326: ZIP1,437항목·배포38고유경로(일반31+데모3+언어Credits3+스커미시1)·QuickJS6/6·배포1,437/보호2,808불변, 최신 선정752는751통과·NB08 검사1실패 뒤 해당1건 교정 통과, [1327](docs/exe/cpp-m8-final-gate-1327-20261122.md))과 일본어 최종 관문1362다. 최신 전체34진입은1327이며 전체 솔루션 전수 통과로 확대하지 않는다. ZIP별 경로·바이트·SHA-256과 확인 범위는 [3절](#final-gate) 표에 있다. |
| 디컴파일 | Client 양판본2026-11-03·R전용2026-11-07, 모두 **HJOW-Athlon(192.168.0.94)**. 이후 원문 변경·재디컴파일 없음. [기록](docs/exe/cpp-decompilation-20261103.md). 결과 폴더 `extracted/refined/`는 2026-12-03 새 체크아웃에 없어 옛 위치에서 복원했고2026-12-12 정리1466에서 존재를 다시 확인했다([D10](#decisions)). |
| 보호 | AGENTS.md·originals·originalCD·기존 fixture·README 개요를 보존한다. 최근 CD 사본 실행 전후 originalCD 전체 해시는 불변이었다. 비교용 10.37 자료 `original1037/`은 사용자 커밋 `e1f4d1ba5`(2026-12-03)로 저장소에서 제거됐다. 저장된 fixture를 쓰는 시험은 영향이 없으나 10.37 오라클 재생성·비교 도구(`tools/decomp_*_oracle.py`의 `original1037` 명세, `tools/compare_original1037*.py`)는 자료 없이 다시 돌릴 수 없다. 분석 결과([10.37 비교](docs/exe/original1037-comparison.md))는 유지한다. |

<a id="first-run"></a>

### 0.6 최초 실행 상태 — cpppj1314 완료, DN 적용 대기

사용자 커밋 `4040c1029`로 `originals/d/options.cfg`·`originals/fullscreenStateFile.dat`가 제거됐다. **원래 처음 설치 시 없는 파일이므로 복원하지 않는다.** 기존 스크린샷의 완료 기록·옛 옵션을 기본값으로 삼지 않는다. 기준은 [원본 분석](docs/exe/original-first-run-20261116.md), 완료 근거는 [cpppj1314 구현·제품 화면·검증](docs/exe/cpp-first-run-1314-20261116.md)과 [analyzeManager1317](docs/exe/analyze-manager-first-run-1317-20261117.md)이다.

- **기준 동작.** Welcome(OK) → Welcome2(Play Early Missions / Main Menu) → 메뉴. Welcome2가 열릴 때 `welcomeGiven=1`을 저장하며 최초에는 Tips로 대체하지 않는다. Struggle For Freedom은 1번만 선택 가능하고 모두 체크가 없다. 자기 `Done*`는 체크, 직전 `Done*`는 해금이다(1번은 상수1). Options는 소리·음악·바람·가장자리 스크롤·Auto-Demo·시작 팁 ON, 스피커 교환 OFF, **효과음5·음악5**, 800×600·전체화면 요청이다. 원본 캡처용1024×768을 기본값으로 가져오지 않으며 기존 사용자 설정·진행(예: 음량3·2)은 초기화하지 않는다.
- [x] **cpppj1314·analyzeManager1317.** 빈 사용자 루트/무옵션 사본의 시작 안내·잠금·옵션과 저장/재실행·전체화면 재실행을 집중48건·제품GUI13회로 확인했다. analyzeManager는 없는 `options.cfg`의 관찰 사본에만 네 화면/경로 키를 만든다(단위114통과).
- [x] **WB 적용.** webpj E616에서 반영하고 Chromium 2/2로 확인했다. [webpj 최초 실행](docs/webpj-first-run-20261116.md)
- [ ] **DN 적용.** 빈 사용자 홈에서 같은 시작창·잠금/체크·Options·저장 수명을 반영한다. 남은 세 항목(Welcome2 저장/재실행·Struggle For Freedom 최초 상태·최초 Options)과 완료 기준은 [DN 인계 0.2](LEFT_JOBS.dotnetpj.md#first-run)에 있다.

<a id="korean-font-change"></a>

### 0.7 한국어 글꼴 — 갈무리11: cpppj1322·webpj 적용 완료, DN 화면 적용 대기

작은 게임 글씨에서 D2Coding이 깨져 보인다는 제보로 세 프로젝트 모두 갈무리11을 사용한다. 이 사용자 지시가 AGENTS.md의 이전 D2Coding 지정과 기존 유지/업그레이드 계획보다 우선했으며(현재 AGENTS.md도 갈무리11 지정) AGENTS.md는 수정하지 않는다.

| 대상 | 제공 파일과 상태 |
| --- | --- |
| cpppj | `fonts/Galmuri11Bitmap-Regular-2.40.4.ttf`·`fonts/Galmuri11Bitmap-Bold-2.40.4.ttf`(내부 family `Galmuri11Bitmap`)를 실행 파일 옆 `fonts/`에서 읽는다. GDI가 TTF를 등록하지 못해 `EmbeddedBitmapFont`로 외부 EBDT/EBLC를 직접 읽고, 굵은 파일에 없는 글자는 같은 일반 파일로 대체한다. 글꼴명·파일명은 `cpppj/assets/korean-font.json` → CMake 생성 상수(`kKoreanFontFamily` 등)로 파일 탐색·FontStore·배포 스크립트·ZIP 검사가 공유한다. **1322 완료**(관련47/47·실제GUI5회, 파일 바이트 내장0). [근거/화면](docs/exe/cpp-korean-galmuri-1322-20261117.md) |
| dotnetpj | 같은 두 TTF. 0.807에서 배포·ZIP 배치와 D2Coding 배포 의존 제거를 마쳤다. 1.794~1.795에서 `KoreanFontFamily` 상수·`EmbeddedBitmapFont` 판독기·혼합 판정/측정을 마쳤고, 8비트 출력 적용·작은 글씨 확인이 남았고, 2026-12-14 사용자 지시로 R8 6차에서 DN 자율 순서 2번(튜토리얼 목표 표시 다음)으로 앞당겼다. [DN 인계](LEFT_JOBS.dotnetpj.md#korean-font-change) |
| webpj | `fonts/Galmuri11.woff2`·`fonts/Galmuri11-Bold.woff2`를 `webpj/www/data/fonts/`로 복사해 FontFace에 등록한다. 굵기는 사용자 결정으로 보통체를 유지한다. elecpj는 같은 글꼴을 배포판 `fonts/`에서 읽고 일본어도 CDN 대신 로컬 Noto Sans JP를 쓴다(E1508, 2026-12-01 사용자 결정 D-EL-4·AGENTS `309ffd034`: 오프라인 실행을 위해 elecpj는 로컬 내장·CDN 대체는 webpj만). E1288에서 12px 설계 격자·4배 그리기 칸 평균으로 Canvas 번짐을 없애고 cpppj처럼 숫자·영문·공백을 원본 `.chfnt` 글리프로 그린다. [WB 인계](LEFT_JOBS.webpj.md#korean-font-change) · [E1288](docs/webpj-korean-glyph-grid-20261123.md) |
| 라이선스 | `fonts/Galmuri11-LICENSE.txt`를 각 배포판에 글꼴과 함께 포함한다. |

**WB E1288 점검의 cpppj 해당 여부(2026-11-23, 정적 대조·기존 화면 캡처, cpppj 실행 없음).** 사용자 지시로 기록만 한다([D8](#decisions)). webpj에서 고친 세 결함(11px 축소로 획 빠짐·SP 숫자 확대·Tutorial3 D1 그림 줄바꿈)은 cpppj에 없다: strike 비트맵을 정수배 복제하고(`EmbeddedBitmapFont`) Windows-1252 글자는 `EncodeBytes`→`.chfnt`로 그린다. [근거](docs/webpj-korean-glyph-grid-20261123.md)

- [ ] **전체화면 1px 획 불균일(D8 ①).** 1024×768을 1080p 등으로 픽셀 중심 최근접 비정수 확대(1.40625배, `ScreenPresentation.cpp:50` `ScaleScreenPresentation`)해 갈무리11의 1px 획·간격이 1~2px로 들쑥날쑥하다. 창 모드 1:1은 해당 없음. 완료 기준: D8에서 정한 방식으로 1080p 전체화면의 획 굵기가 고르고 기존 화면 대조 시험이 통과한다.
- [ ] **고해상도 글자 층(D8 ②, 제안).** `GumpTextDraw` 글리프 출력 훅에서 위치·코드·슬롯·색·잘림 영역과 그리기 전후 표면 픽셀을 기록하고, 표시 단계(`StretchDIBits`/`ScaleScreenPresentation`)에서 가려지지 않은 글자만 배경을 되돌린 뒤 GDI/DirectWrite로 출력 해상도 글자를 덧그린다. 논리 화면은 바뀌지 않아 대조 시험에 영향이 없고 8차 AA 옵션과 묶는 것이 자연스럽다. 완료 기준: 옵션 ON에서 한국어가 출력 해상도로 그려지고 OFF는 현행 화면과 같다.
- [ ] **webpj와의 차이(D8 ③).** 큰 슬롯 배율(cpppj strike ppem16 → 슬롯3 1배·슬롯4 3배, webpj 2배·4배)·굵기(cpppj 굵기700 슬롯은 굵은 갈무리, webpj 보통체)·한글 기준선(cpppj 칸 기준12줄이라 슬롯0에서 원본 기준선보다 1줄 아래, webpj 잉크 기준11줄). 완료 기준: 결정된 쪽으로 맞추거나 차이 유지 결정을 기록한다.

<a id="exe-icon"></a>

### 0.8 실행 파일 아이콘·favicon — cpppj1323·DN0.807·WB E894/E1446·EL E1523~E1524 적용, cpppj 탐색기·DN 창 확인 남음

사용자 커밋 `d047bf9a3`(cpppj·dotnetpj `Netstorm.exe`)과 `11b16b778`(webpj favicon)의 요구이며, 2026-12-01 AGENTS(`5920ad91b`)가 elecpj의 Windows `Netstorm.exe` 이름·아이콘과 favicon을 더했다. 기준은 원본 `originals/Netstorm.exe`(SHA-256 `a305414cfe0b9449…`)의 RT_GROUP_ICON **102(0x66)** 32×32·4bpp(탐색기 파일 아이콘)와 **144(0x90)** 16×16·4bpp, 언어1033이다. 원본 `R.exe`에는 아이콘이 없다. 두 이미지를 공통 [assets/Netstorm.ico](assets/Netstorm.ico)에 담았다. [추출 도구·SHA-256](docs/exe/cpp-exe-icon-1323-20261119.md)

| 대상 | 상태 |
| --- | --- |
| cpppj | `cpppj/src/app/ProductVersion.rc`에 102·144/1033을 지정하고, 창 아이콘은 `ClientMain.cpp`에서 게임 폴더의 원본 `Netstorm.exe`를 자료로 열어 같은 ID를 읽는다. Release PE 바이트 대조·Windows 추출 API·배포 `-DryRun` 통과(1323). |
| dotnetpj | 0.807에서 `Netstorm.Game`/`Netstorm.exe`의 `ApplicationIcon`으로 공통 ICO를 지정하고 EXE·ZIP의 두 원시 아이콘 바이트 일치를 확인했다. DesktopGL 창·작업 표시줄 확인이 남았다. [DN 인계](LEFT_JOBS.dotnetpj.md#exe-icon) |
| webpj | E894에서 `webpj/www/favicon.ico`와 상대 경로 링크를 넣고 바이트 대조·Chromium HTTP 200·해독을 확인했다. **E1446(2026-11-27)에서 실제 Chrome 탭의 favicon 표시를 직접 시각 확인해 완료했다.** [WB favicon](docs/webpj-favicon-20261119.md)·[WB 인계](LEFT_JOBS.webpj.md#favicon) |
| elecpj | 2026-12-01 AGENTS 요구. E1523(EL-11a) 패키지의 Windows `Netstorm.exe`는 공통 [assets/Netstorm.ico](assets/Netstorm.ico)로 만들고 32·16 프레임을 PE `RT_ICON`과 바이트 대조한다. E1524(EL-11e)에서 `elecpj/app/favicon.ico`(공통 ICO·webpj favicon과 같은 SHA-256)와 `BrowserWindow.icon`을 연결해 실제 Windows 패키지 창의 `WM_GETICON` 16·32픽셀이 원본과 차이0임을 확인했다. Windows x64·ARM64 ZIP 스크립트는 E1525다(ARM64 실기 미확인). [아이콘](docs/elecpj-icons-20261201.md)·[패키징](docs/elecpj-packaging-20261201.md)·[WB 7절](LEFT_JOBS.webpj.md#elecpj) |

- [ ] **사용자 확인.** cpppj 배포 ZIP 압축 해제본의 탐색기 아이콘 표시를 확인한다(0.3).

<a id="output-frame-quality"></a>

### 0.9 출력 프레임 — 기본/향상 공통 계약(2026-11-29 사용자 결정)

**CP1390 구현/제품 검증·배포1391, WB E1503 완료. DN-FR-1~4는 미구현이다(DN은 2.194까지 진행한 뒤 2026-12-15 멈춘 상태이며 R9에서 진행한다).** CP는 관련439검사·실제 메뉴/미션/영상/표시 전환·기준 상태/화면 대조와 ZIP1391 검증을 마쳤다([1390](docs/exe/cpp-frame-output-1390-20261129.md)·[1391](docs/exe/cpp-frame-output-package-1391-20261129.md)). WB는 Node26 전체7,048/7,048·Chromium11경로·lint/번들을 확인했다([E1503](docs/webpj-frame-output-basic-20261129.md)). 이 사용자 결정이 AGENTS.md의 이전60/120 목표와 F1~F5를 대체하며 AGENTS.md는 수정하지 않는다.

| 설정 | cpppj·dotnetpj | webpj |
| --- | --- | --- |
| **기본** | **기본값. 원본 게임 10.78의 대상별 출력·애니메이션 동작을 따른다.** 현행 cpppj의 화면을 그대로 유지하는 의미가 아니다. | **유일하게 사용할 수 있는 설정·기본값.** 같은 원본 기준을 브라우저 표시 환경에 적용한다. |
| **향상** | 원본 기준의 **모든 동적 출력 프레임 수를 2배로 늘리고 보간을 적용**한다. 기존 프레임 사이의 중간 시각을 보간하여 전체 재생 시간과 동작 속도는 유지한다. | 메뉴에 선택지를 표시하되 **잠긴 상태로 선택 불가**다. 실제 동작과 저장된 유효값은 기본만 허용한다. |

- **숫자 상한 선택 제거.** 메인 Options·게임 중 Options와 해당 보조 경로의 60/75/120 FPS 및 임의 숫자 상한 조절을 위 두 선택지로 교체한다. 원본의 내부 `maxFPS` 기본75는 원본 동작을 설명하는 값이며 사용자에게 고르는 FPS 항목으로 제공하지 않는다. 내부 표시 일정과 필요한 대기는 모드에 맞춰 관리하며 화면 상한을 무제한으로 푸는 요구로 해석하지 않는다.
- **원본 기준 확보.** 원본은 대상마다 그림 장수·교체 주기·이동 계산 방식이 다르다. 영상의 간헐천 약24회/초·회오리/연기 약12회/초는 관측 예이며 모든 대상을 24/12 또는 하나의 FPS로 고정하는 규칙이 아니다. 기본의 타이머·이동·출력은 원본 코드와 해당 관측을 대조한다. [원본 루프](docs/exe/main-loop.md)·[영상 측정](docs/videos/animation-timing.md)
- **모든 출력 적용.** 이동·스프라이트·건물·투사체·연기/불/폭발 등 효과·지형/팔레트·구름·카메라·메뉴/UI·커서·영상 등 게임의 동적 출력 경로를 목록화하여 기본/향상을 적용한다. 일부 비행체나 좌표만 처리하고 전체 완료로 세지 않는다. 정지 요소는 원래 모양을 유지한다.
- **표시와 게임 진행 분리.** 향상의 중간 프레임에서는 원본 논리 갱신을 추가 실행하지 않는다. 공격/판정·AI·이동 속도·난수 소비·네트워크·저장·음향/영상 재생 시간은 기본과 동일하게 유지한다. 그림을 두 번 반복하는 것으로 보간을 대신하지 않으며, 위치 보간과 스프라이트 그림 변화 보간을 각각 확인한다.
- **설정 이행.** 새 설정이 없거나 유효하지 않으면 기본이다. 옛 `maxFPS`·`Patch1101.SetFrameRate(...)` 및 일반 설정/실행 인자 경로가 숫자 상한 선택을 되살리거나 향상으로 암묵 전환하지 않도록 이행한다. webpj는 설정 불러오기·localStorage·직접 명령으로 향상을 우회 선택할 수도 없어야 한다. 검사 전용 고정 시각·프레임 수 제한은 제품의 FPS 선택과 구별한다.
- **표시 한계와 검증.** 향상의 생성 표본은 원본 각 대상의 2배를 기준으로 하며, 모니터 주사율·브라우저 표시 기회·처리 성능에 따른 실제 표시 횟수는 별도로 기록한다. 이 한계를 이유로 일부 출력 경로를 보간 대상에서 임의 제외하지 않는다. 메뉴/저장·재실행·모드 전환·일시정지/재개·생성/삭제·방향/상태 전환·장면 변경과 화면비·AA/FSR 조합을 확인한다.

**cpppj 작업 단위 CP-FR-1~4는 모두 완료했다(1390 구현/제품 검증, 1391 배포).** 메뉴·설정 교체, 원본 기준·표시 분리, 전체 출력2배 보간, 통합 검증·배포의 단위별 완료 기준은 [1394 보관본](LEFT_JOBS.old.md#archive-20261129-through-1394) 0.9절에 있다. 옛60/120 검사 결과를 새 모드 완료 근거로 세지 않으며 물리 환경의 육안/청취는 [0.3](#user-checks) 사용자 확인이다.

<a id="cpp-modding"></a>

### 0.10 14차 모딩 — CP-MOD-1~5 완료(2026-11-29 사용자 결정)

**CP-MOD-1~5 전체 완료(1396~1429), 후속 DN 계획 동기화1430·MOD 제작 안내/배포1431 완료.** 2026-11-29 결정으로 DN의 [MOD-1~5](LEFT_JOBS.dotnetpj.md#dotnet-modding)를 cpppj에도 적용했다. 이 결정은 D7의 추가 연동 보류와 2026-11-23/28 기록의 cpppj 모딩 제외를 대체한다. 엔진 탑재1301과 WB 계약 E1470/기준 구현 E1471~E1484는 재사용 근거다. 세부 단위(2a~5c)별 완료 기준·체크와 진행 문장은 [상세 계획](docs/exe/cpp-modding-plan-20261129.md)과 [1431 보관본](LEFT_JOBS.old.md#archive-20261130-through-1431) 0.10절에 있다.

**단위별 범위·근거.** CP-MOD-1 공통 계약(WB API v0.1.0 채택, 공개 root10·명령7·사건4와 오류/키/한도 JSON 일치, [1396](docs/exe/cpp-modding-1396-20261129.md)) → CP-MOD-2 실행 수명(기존 v0.18.0 엔진 재사용, 모드별 runtime/context·16MiB/JS 스택256KiB/1000ms 한도·오류 격리, [1397](docs/exe/cpp-modding-1397-20261129.md)) → CP-MOD-3 로더·shim(검증된 정적 ES 모듈·고정 Acorn8.19.0·경로 탈출 거절, 시간/난수/eval/비동기 차단·공통 RNG/JS 수학, 1398~1402) → CP-MOD-4 게임 API(조회 사본·네 사건·공통7명령→원본39유효칸 입력 FIFO, 1403~1407) → CP-MOD-5a 관리(Options 목록/가져오기/켜기·끄기/교체/삭제·Reset All, 1408~1410·[도구](docs/testing/cpp-mod-management-guide.md)) → CP-MOD-5b LAN(구성 해시·입장 장벽·게임 TCP 정책·기존 ID 복구·실제 TCP 봇 관문, 1411~1428·[공통 LAN 확장](docs/netstorm-common-mod-lan-v1-20261130.md)) → CP-MOD-5c 배포(ZIP1429 2,133항목, [1429](docs/exe/cpp-mod-distribution-1429-20261130.md)). 단위별 근거 링크 표 전체는 [1448 보관본](LEFT_JOBS.old.md#archive-20261206-through-1448) 0.10절에 있다.

- **유지할 경계.** 공개 API와 기존 입력 의미만 노출하고 파일/네트워크/OS·quickjs-libc·임의 평가는 노출하지 않는다([4.1](#contracts)). 모드 난수와 게임 난수를 분리한다. 새 ID 중도 참가·물리 LAN·자연 플레이로 검증 범위를 넓히지 않는다(D9·[0.3](#user-checks)).
- **보조 도구 사용법.** [패킷 실행 계수](docs/testing/cpp-packet-execution-guide.md)·[로비 불일치](docs/testing/cpp-mod-mismatch-lobby-guide.md)·[복구 불일치](docs/testing/cpp-mod-mismatch-recovery-guide.md). 1416~1420·1422의 원문 경계와 최초 실패는 각 단위 근거에 있다.

<a id="cpp-mod-post"></a>

**CP-MOD-5 직후 후속(2026-11-30 사용자 요청) — 완료.** CP-POST-MOD-1 DN 모딩 계획 동기화1430([DN MOD-1~5](LEFT_JOBS.dotnetpj.md#dotnet-modding)·[CPP→DN 대응표](docs/dotnet-modding-port-plan-20261130.md), DN 코드/실행 없음)과 CP-POST-MOD-2 MOD 제작자용 [한국어](docs/modding/mod-development.ko.md)/[English](docs/modding/mod-development.en.md) 안내·예제 동봉 ZIP1431(한글 경로 사본 hello 예제 실제 VM/세션·tick 로그·종료0, [근거](docs/exe/cpp-mod-author-guides-1431-20261130.md)·[감사](cpppj/mod-author-guides-1431.json))을 마쳤다.

<a id="edit-first-load"></a>

### 0.11 최초 Edit 목록 이관 로딩창 — CP·DN·EL 공통(2026-12-02 사용자 요청, 세 판본 완료)

**사용자 요청(2026-12-02) — 세 판본 완료.** 최초 실행 뒤 메인 메뉴 Edit의 첫 목록 갱신이 설치 폴더의 loose 맵을 사용자 `CustomMaps`로 이관하느라(빈 홈 첫 Refresh7.39초·433파일) 오래 멈추는 동안, 캠페인 진입 로딩창(원문 `cf570`, **Loading / Please Wait** 6개 언어 번역 뒤 ` (n%)`, 실제 파일4개마다 갱신·이관 중 입력 차단·오류 때 닫고 기존 처리)을 띄운다. 이관이 필요 없는 재진입에는 띄우지 않으며 목록 내용·50행 두 열 배치(결함 아님, 2026-12-02 사용자 확인)·이관 정책은 바꾸지 않는다. 대상은 cpppj·dotnetpj·elecpj이고 Edit가 없는 webpj는 해당하지 않는다. CP-EDLOAD-1~3은1438~1440, EL은 E1604~E1606, DN은1.651~1.653·1.792~1.796에서 완료했다. 원인 계측(`ImportDisk`)·로딩창 계약 세부는 [공통 계약](docs/exe/cpp-edit-loading-1440-20261202.md)과 [1456 보관본](LEFT_JOBS.old.md#archive-20261207-through-1456) 0.11절에 있다.

- [x] **CP-EDLOAD-1 원인 계측(1438 완료).** [계측/판정 근거](docs/exe/cpp-edit-loading-1438-20261202.md)
- [x] **CP-EDLOAD-2 로딩창 표시(1439 완료).** 실제 첫 클릭110 Present·재진입 표시0·원본/이관/장부/목록 불변. [구현/진행률 검증](docs/exe/cpp-edit-loading-1439-20261202.md)
- [x] **CP-EDLOAD-3 검증·계약(1440 완료).** 영어 최초/재진입·재시작·한국어·실제 장부 오류 정리와 DN/EL 계약. [최종 확인·공통 계약](docs/exe/cpp-edit-loading-1440-20261202.md)
- **DN/EL 후속 — 완료.** EL-EDLOAD-0~2(E1604~E1606, 실제 배포 503개 목록, [EL-EDLOAD](LEFT_JOBS.webpj.md#el-edit-first-load))와 DN-EDLOAD-1~2(미션 로딩창 본체1.651~1.653·첫 Edit 이관 중 표시1.792~1.796 실제 GUI, [DN-EDLOAD-1~2](LEFT_JOBS.dotnetpj.md#edit-first-load)).

<a id="lan-udp-reuse"></a>

### 0.12 LAN 서버 UDP 포트 공유 — CP·DN·EL 공통(2026-12-04 사용자 결정, CP-UDPREUSE-1~2 완료1446~1447)

**사용자 결정(2026-12-04).** cpppj 로컬 서버 `R.exe`의 UDP 소켓도 첫 bind부터 포트를 공유(`SO_REUSEADDR`)한다. 원본 10.78을 옮긴 `cpppj/src/root/SocketDevice.cpp`는 첫 bind가 실패한 뒤에만 공유를 켜서, 같은 PC에서 R.exe를 먼저 띄운 뒤 Client가 서버 찾기를 하면 처음부터 공유하는 Client 탐색 소켓(`client/LocalUdpTransport.cpp`)의 같은 `rootServerBroadcastPort`(`MetaConnectionRuntime.cpp`) bind가 Windows 10/11에서 실패했다(Winsock 직접 관측 10013, 재시도 10048). 2차 목표(Windows 10/11에서 오류 없는 실행)에 따른 원본과의 의도적 차이다. elecpj는 E1721에서 같은 정책을 먼저 적용했다([D-EL-6](LEFT_JOBS.webpj.md#el-decisions)). 열기 순서별 관측 결과는 [1448 보관본](LEFT_JOBS.old.md#archive-20261206-through-1448) 0.12절과 [1446](docs/exe/cpp-lan-udp-reuse-1446-20261205.md)에 있다.

- [x] **CP-UDPREUSE-1 구현(1446 완료).** `SocketDevice`의 UDP 열기에서 bind 전에 `SO_REUSEADDR`를 켜고 TCP listener·broadcast 설정·오류 보고(`Error`·`Close`)는 원문대로 두었다(바꾼 이유·원본과의 차이를 한국어 주석으로 기록). Release 빌드·기존 root 소켓 시험과 "R 방식 UDP 선bind 뒤 Client 방식 bind 성공"·TCP 포트 충돌 오류 보존 새 시험이 통과했다.
- [x] **CP-UDPREUSE-2 실제 검증·문서(1447 완료).** 실제 R 선실행 뒤 Native 발견·TCP 로그인·대기·Client 종료0, 서버 없는 상태의 제품 R 실행→자기 주소 접속·Client 종료0, 기존 직접 TCP 대기실 두 참가자/두 종료0과 수정 전 R 음성 대조를 확인했다(새 검사13/13·보호2,816파일 불변). 원문과의 의도적 차이·CLI 전용 진입/검증 범위·EXE 해시는 [1447](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)과 0.5에 있다. 실제 두 PC의 발견은0.3 사용자 확인이다.
- **실제 검증 중 함께 수정한 결선(1447).** strict10.71 compact0Fh가 지연 observer1에서28→72로 늘어나던 오류를 EL E1713과 같은 제한으로 고쳤고, 메타108/109/161·VT50c9f0의 공통 삭제/Pre/Post 누락을 원문 가상표와 대조해 연결했다. 최초 실패·검사 장치 교정·실제 종료 오류와 최종 성공을 모두 [1447](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)에 보존했다. 일반 메뉴는 직접 LAN을 쓰므로 Native 검사는 CLI 전용 진입이며 자연 메뉴 검색 동선 검증으로 세지 않는다.
- **DN/EL 후속.** EL은 E1721에서 같은 정책(LAN 서버 UDP만 첫 bind부터 공유)을 적용했고 1447 결선의 메타 그림 삭제 대조(EL-CP1447-META)는 E1731에서 마쳤다. cpppj↔elecpj 교차 접속은 최신 CPP 제품 EXE(현재1468) 기준 EL-9-38·39(옛 EL-9g2)로 남았다. DN은 Client 탐색 소켓이 이미 처음부터 공유하고(`Netstorm.Net/LocalUdpTransport.cs`) 서버는 cpppj `R.exe`를 버전 정보(11.01)로 식별해 실행하므로 UDP 코드 변경이 없다. DN 배포판에 서버를 넣거나 옮길 때(DN-MP-05) CP-UDPREUSE를 반영한 R.exe·정책을 쓴다. 1447 결선의 DN 대응은 DN-CP1447-1(compact 지연 복제, R11)·DN-CP1447-2(메타 그림 삭제, R6/R11)로 남았다([DN 인계](LEFT_JOBS.dotnetpj.md#now)). webpj는 LAN이 없어 해당하지 않는다.

<a id="long-press-right-click"></a>

### 0.13 길게 눌러 오른쪽 클릭 — CP·DN·WB·EL 공통(2026-12-06 사용자 요청, CP-LPRC-1~4 완료1450~1456)

**사용자 요청(2026-12-06).** 마우스 오른쪽 버튼을 쓸 수 없는 환경(터치스크린, 제스처 지원 브라우저 등)을 위해 왼쪽 버튼을 오래 누르면 오른쪽 버튼과 똑같이 처리한다. 선택 기능이지만 기본 켜짐이며, 기준은 기본1.5초이고 0.5초 단위로 **1.0~3.0초**에서 고른다. 설정은 **메인 메뉴 Options에만** 둔다. 대상은 오른쪽 클릭이 가능한 모든 대상으로 ① 월드(편집·메타맵 포함) 객체(유닛·사제·신전·워크샾·제단·다리·거주 구역·에지 팜(섬 가장자리 풀숲, 정보 창 `Edge Farm`)·간헐천·스톰 크리스탈·비석 등) ② UI 오른쪽 클릭(버튼 도움말·생산 메뉴 아이콘 정보 등)이다. ③ 조각을 든 상태의 오른쪽 클릭 회전은 변환하지 않으며, 그 대체 방안은 사용자가 나중에 결정해 알려 줄 때까지 보류한다([D11](#decisions)). 네 판본이 따를 규칙·대응 위치·회전 후보는 [공통 계약](docs/long-press-right-click-20261206.md)에 있고, cpppj가 먼저 구현해 확정값(2.4~2.7절)으로 그 문서를 갱신했다(1450~1456).

- **핵심 규칙.** 원본은 월드 객체를 왼쪽으로 누르는 즉시 선택·이동·편집 취득을 실행하고(`UserInput.cpp:71~99`), 그 뒤의 오른쪽 누름은 선택 모드에서 객체 메뉴 대신 선택 해제가 된다(`UserInput.cpp:65`). 그래서 기능이 켜져 있고 조각을 들지 않은 상태에서 오른쪽 대상 위를 왼쪽으로 누르면 그 누름을 보류한다. 기준 시간 전에 떼면 보류한 왼쪽 누름과 뗌을 넣고, 이동 허용치를 넘거나 다른 버튼·창 비활성이 생기면 보류한 왼쪽 누름을 즉시 넣는다. 기준 시간에 닿으면 같은 좌표·수정 키의 오른쪽 누름과 뗌을 넣고 뒤의 왼쪽 뗌을 삼킨다. 대상 위 왼쪽 동작이 뗄 때로 늦어지는 것은 사용자가 수용했다(끄면 원본처럼 즉시 동작). 물리 입력에만 적용하고 MOD·스크립트·MCP 합성 입력은 바꾸지 않는다.
- **cpppj 구현 위치(1450~1456).** 순수 판정·설정 `cpppj/src/client/LongPressRightClick.h/.cpp`, 물리 입력 변환·폴링 `ClientMain.cpp`, 메타 `ClientMetaPointerInput.cpp`, UI 대상 `RawButtonControls`·`InventoryItemGump`·`RawProductionControls`·`ScrollingTextGumpWidgets`·`RawMenuControls`, 메인 Options `RawGameMenus.cpp`·`UberGump.cpp`. 등록 시점의 원본 대응 위치(월드 `UserInput.cpp:64~70`·조각 `RawCampaignCursor.cpp:178~185` 등)는 [공통 계약 3절](docs/long-press-right-click-20261206.md), 확정값은 2.4~2.7절에 있다.

- [x] **CP-LPRC-1 판정 조사·계약 확정(1450 완료).** 키·이동 허용치8논리픽셀·메뉴 라벨·보류 판정 순서·월드/메타/UI 대상·제외 UI·폴링 경로·시간 측정·Windows 길게 누르기 속성을 [공통 계약 2.4절](docs/long-press-right-click-20261206.md)에 확정했다. 순수 판정 `LongPressRightClick.h/.cpp`·`netstorm_long_press_tests`.
- [x] **CP-LPRC-2 설정·메인 Options(1451 완료).** `longPressRightClick`(기본1)·`longPressRightClickMs`(1000~3000, 500 단위, 기본1500)의 정규화와 메인 Options 토글·시간 하위 메뉴·6개 언어 라벨, 무효 값→기본·재실행 유지를 실제 GUI와 집중 검사로 확인했다. 게임 중 ESC Options·보조(CD/호스트) Options에는 넣지 않았다(D1 보류). [2.5절](docs/long-press-right-click-20261206.md)·[1451](docs/exe/cpp-long-press-options-1451-20261206.md)
- [x] **CP-LPRC-3 입력 변환(1452 완료).** 창 WM_LBUTTON과 실제 폴링만 변환한다(`LongPressTracker` 보류/짧은 클릭/취소/기한·오른쪽 사건열·물리 뗌 소비). 꺼짐은 즉시 전달, MCP/MOD/일반 UI script 입력은 미변환. Release·순수17/17·실제 UI12/12·메뉴178/178. [1452](docs/exe/cpp-long-press-input-1452-20261206.md)·[2.6절](docs/long-press-right-click-20261206.md)
- [x] **CP-LPRC-4 실제 입력 검증·계약(1453~1456 완료).** 물리 우클릭과 왼쪽1.7초 누름의 SID·제목·메뉴 명령/라벨 일치를 월드12종([1453](docs/exe/cpp-long-press-world-1453-20261206.md))·UI/회귀6사례(짧은 클릭·12픽셀 이동 취소·꺼짐, [1454](docs/exe/cpp-long-press-ui-1454-20261206.md))·편집3사례([1455](docs/exe/cpp-long-press-editor-1455-20261206.md))·로컬 TCP 메타3사례([1456](docs/exe/cpp-long-press-meta-1456-20261207.md))에서 확인했다(정식9프로세스 정상 종료0). 메타 링 우클릭의 전투 전용 이름 장치 의존 오류를 고쳤다(집중2/2·Release). DN/WB/EL이 따를 검사 기준은 [2.7절](docs/long-press-right-click-20261206.md)이고, 실물 터치·펜은0.3 사용자 확인이다.
- [ ] **CP-LPRC-5 조각 회전 대체(D11 보류 — 사용자 결정 통보 뒤).** 완료 기준은 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11)이다: 터치만으로 회전 가능, 오른쪽 클릭·←/→ 원본 회전과 `rotmode` 방향 유지, 회전 뒤 배치 결과 동일.
- **DN/WB/EL 후속 — CP 선행 완료, DN-LPRC-1·2(1.895~1.898)·WB-LPRC-1~3(E1906~E1921)·EL-LPRC-1·2a(E1922~E1924) 완료.** 남은 것은 [DN-LPRC-3~4](LEFT_JOBS.dotnetpj.md#long-press-right-click)(월드 객체 메뉴는 R6, 메타맵 메뉴는 R6/R11 이식 뒤)와 EL-LPRC-2-01(메타맵, EL-9-24 뒤)·WB-LPRC-4(조각 회전, D11 보류)다([WB 0.10](LEFT_JOBS.webpj.md#long-press-right-click)). CP-LPRC-1~4 계약은1456에서 확정했다. 메타 기본 이름 교정의 후속은 [DN-CP1456-1](LEFT_JOBS.dotnetpj.md#dn-cp1456-meta-name)(실제 TCP 메타 확인은 R11)·WB/EL-CP1456-1(E2011 완료, 실제 메타 우클릭 EL-9-28(옛 EL-CP1456-1b)은 EL-9-24 뒤, [WB 3.6](LEFT_JOBS.webpj.md#cpp-delta))이다. 각 프로젝트의 재개 순서를 따르며 CP 검증을 다른 판본 검증으로 세지 않는다.

<a id="user-reports-20261210"></a>

### 0.14 사용자 제보 점검 — 전체 보내기·AI 에너지·MOD SP 사본 (CP1458~1462·WB/EL E1875~E1880 완료, DN 후속 남음)

**사용자 제보(2026-12-10).** webpj에서 확인한 버그 두 가지가 cpppj·elecpj에도 있을 것으로 의심된다. ① 다른 플레이어에게 스톰파워를 보내는 메뉴 중 **"전체 보내기"(All)가 동작하지 않는다.** ② **적 인공지능이 에너지 공급원(제네레이터·신전 등)이 부족한 위치에도 건설**하는 모습이 관측된다. 조사 단서(코드 경로·의심 후보·재현 틀)·판정 원칙·완료 기준은 [공통 계약](docs/user-reports-sendall-ai-energy-20261210.md)에 있다. 원본과 같은 동작으로 판명되면 임의로 고치지 않고 사용자에게 묻는다(계약 1절). dotnetpj는 아직 플레이 가능 수준이 아니므로 DN 인계의 맨 뒤에 두었다.

- [x] **CP-SENDALL-1 전체 보내기 점검(1458 완료).** 현재 cpppj 영어/한국어 실제 메뉴에서 All/Yes 정상(775→0 SP·AI 지갑2225→3000), 원본 All 격리20관측·집중7/7 통과. 실제 사람 상대 LAN은 미실행(패킷 경계만 확인). [근거](docs/exe/cpp-sendall-1458-20261210.md).
- **CP-SENDALL-2 수정 적용 없음(1458 판정).** 복원 결함이 재현되지 않아 제품 송금 코드를 바꾸지 않았다. 웹 제보 해소로 세지 않으며 새 재현이 있으면 다시 연다. 웹 증상은 정적 asksend 토큰 해석 누락(웹 이식 결함)으로 E1875에서 고쳤다.
- [x] **CP-AIPOW-1 원본 경로/공급 소실 조건 점검(1459).** 원본00412b90은 최초 후보 평가 때 에너지를 검사하지만004162e0/00411a10은 배치 직전 공간만 재검사한다. cpppj도 같은 경로다. 실제 에너지+저장 후보의 명시 경계에서 공급0에도 배치 요청1회, 실제 Session 제네레이터 생성/삭제의 공급0→1→0, 집중23/23·Session1/1·기존Session2/2 통과. **사용자 webpj 장면 전체의 자연 재현은 미확정**이며 이 한정된 조건과 구별한다(2026-12-11 사용자가 webpj에서 직접 확인하기로 함). [1459 근거/한계](docs/exe/cpp-ai-energy-1459-20261210.md).
- [x] **CP-AIPOW-2 배치 직전 에너지 재검사 추가(1460 완료, 사용자 승인 2026-12-10).** 최종 TYPE/좌표/owner를 같은 실제 EnergySupply로 검사하고 부족 후보를 비용/생산품 소비 없이 압축·건너뛴다. 공급 복구/다음 충분 후보/최종 인자/장치 회귀26/26·실제 Session AI27중26/기존 실패1·제품 GUI 종료0·Release 빌드 통과. [1460](docs/exe/cpp-ai-energy-recheck-1460-20261210.md). WB/EL은 E1876에서 반영했고 DN-AIPOW-1이 남았다.
- [x] **CP-AIPOW-3 AI 수송 유닛의 에너지 검사(1461 완료, D12 승인).** 공간 허용 뒤 최종 TYPE·좌표·현재 owner의 실제 EnergySupply를 검사한다. 부족 후보 건너뛰기·20회/난수40회·무효과·공급 소실/복구·장치 누락·무요구 TYPE 및 기존 집중38/38·Session27중26/기존 실패1·제품GUI 종료0·Release 빌드를 확인했다. 충분 경로 난수는 동일하고 부족 경로만 승인된 차이다. WB/EL은 E1878~E1879에서 반영했고 DN-AIPOW-2가 남았다. [구현·검사·제품 해시](docs/exe/cpp-ai-collector-energy-1461-20261210.md)
- [x] **CP-MODSP-1 SP 음수/소수일 때 모드 상태 오류(1462 완료).** 실제 Client AI -600.5 입력에서 수정 전 오류/종료1을 확인했다. 게임 지갑은 유지하고 공개 사본만 유한 SP→0..UINT32_MAX 정수 절삭으로 바꿨다(비유한 명시 오류·외부 상태 엄격 검증 유지). 입력13/13·실행기17/17·실제 Client MOD1개/미설치 입력6개씩·덤프/지갑/난수 불변·tick 지속·오류0·종료0·Release 빌드 성공. 자연 음수 발생 원인·장시간 플레이를 확인한 것은 아니다. [근거/사용법](docs/exe/cpp-mod-sp-snapshot-1462-20261210.md)·[공통 규칙7절](docs/user-reports-sendall-ai-energy-20261210.md#mod-sp-copy), WB/EL은 E1880에서 반영했고 DN-MODSP-1이 남았다.
- **웹·Electron 결과(2026-12-10).** 전체 보내기는 웹 이식 결함(정적 asksend 토큰 미해석)으로 확정·수정했다([E1875](docs/webpj-sendall-static-token-1875-20261210.md), cpppj 해당 없음). AI 저장 후보 재검사([E1876](docs/webpj-ai-energy-recheck-1876-20261210.md))·수송 유닛 검사([E1878](docs/webpj-ai-collector-energy-1878-20261210.md))·MOD 공개 SP 사본([E1880](docs/webpj-mod-sp-copy-1880-20261210.md))을 웹/Electron 공유 소스에 반영했고, Electron 실제 창 확인은 [E1877](docs/elecpj-user-reports-1877-20261210.md)·[E1879](docs/elecpj-ai-collector-energy-1879-20261210.md)다. 이때 드러난 기존 고정 시각 L3 실패9건은 E1881~E1884에서 첫 변경 경계·비교 조건을 확정했다(WB-L3-1).
- **다른 판본.** [WB-SENDALL-1~2·WB-AIPOW-1~3·WB-MODSP-1·EL-SENDALL-1·EL-AIPOW-1~2](LEFT_JOBS.webpj.md#user-reports-20261210)는 완료했고, [DN-SENDALL-1·DN-AIPOW-1~2·DN-MODSP-1](LEFT_JOBS.dotnetpj.md#user-reports-20261210)이 남았다(DN 맨 뒤, DN-MODSP-1은 MOD-4 호스트 이식 때). CP 점검을 다른 판본 점검으로 세지 않는다.

<a id="final-campaign-ending"></a>

### 0.15 최종 미션 승리 후 엔딩 — 네 판본 공통(2026-12-18 CP1474 사용자 결정 반영)

**11.01 확정 요구·cpppj 구현/검증 CP1476~1478 완료(다른 판본은 각 인계 미완료).** 사용자가 **10.78과 달라도 `Final Confrontation 승리 → 승리/미션 종료 메시지 확인 → 게임 화면 전체 엔딩 연출 호출 → 엔딩 종료 → 메인 메뉴 이동`을 적용**하기로 결정했다. cpppj·dotnetpj·webpj·elecpj 모두 대상이며 원본과의 승인된 의도적 차이다. 메시지 확인 전에 엔딩을 열거나 엔딩이 끝나기 전에 메인 메뉴를 표시하지 않는다. 완료 저장은 보존하고 해당 승리당 한 번만 호출한다. **10.78/10.72의 실제 엔딩 확인은 구현 선행 조건에서 제외한다.** 원본 대본·승리 GIF 동일성과 원본 실제 연출 미확정이라는 CP1473의 정적 조사 결과는 참고로 유지한다. [공통 결정·근거·완료 기준](docs/final-campaign-ending-1473-20261218.md). CP1474 문서 결정 이후 CP1476~1478에서 계약·연결·검증을 마쳤다. 제품1478/11.01, 다음 새 CPP 단위1479. 원문 변경/재디컴파일 없음(마지막 디컴파일 PC HJOW-Athlon).

- [x] **CP-END-1 11.01 엔딩 세부 계약(CP1476 완료).** [네 판본 계약](docs/final-campaign-ending-1101-contract.md)에 그림·음악·전체 표시·종료 입력·상태/수명을 확정했다.  위 확정 순서를 기준으로 재사용할 엔딩 이미지/음악·표시 크기·종료 조건(대기/입력)·상태와 수명을 정하고 네 판본 공통 계약으로 기록한다. 원본 연출과 동일함을 증명하기 위해 구현을 보류하지 않는다. 기존 CD판 일반 실행 복원 보류(D1)는 유지한다.
- [x] **CP-END-2 최종 승리 흐름 연결(CP1477 완료).** [제품 연결·17/17 집중 검사](docs/exe/cpp-final-ending-1477-20261218.md)를 마쳤다.  최종 미션 성공 메시지의 확인 입력에서 엔딩을 한 번 호출하고, 엔딩 종료가 완료된 뒤 메인 메뉴로 이동한다. 완료 저장을 보존하며 일반 미션·실패·중단·재시작·스커미시/LAN에서는 호출하지 않는다.
- [x] **CP-END-3 표시·수명·저장 검증(CP1478 완료).** [집중17/17·실제6화면·재시작6회·전체 픽셀 일치](docs/exe/cpp-final-ending-1478-20261218.md)를 확인했다. 자연 완주는 기존 사용자 확인으로 유지한다.  집중 검사와 영어/한국어·4:3/16:9/16:10의 게임 화면 전체 표시·입력·엔딩 종료 후 메뉴 이동·저장 재실행을 확인한다. 검증 기준은 승인된11.01 흐름이며 원본10.78/10.72와의 완전 일치를 요구하지 않는다. 코드 경로 검사와 최종 자연 완주는 구별하고 기존 자연 승리 사용자 확인 제한을 유지한다.

**다른 판본:** [DN-END-01~03](LEFT_JOBS.dotnetpj.md#final-campaign-ending)·[WB-END-01~02/EL-END-01~02](LEFT_JOBS.webpj.md#final-campaign-ending)에도 같은 결정을 적용했다. cpppj는 CP1476~1478에서 완료했으며 다른 판본의 구현/독립 검증은 각 인계를 따른다.

<a id="multiplayer-cancel-return"></a>

### 0.16 멀티플레이어 선택 화면 취소 시 메인 메뉴 복귀(CP1475 등록, 2026-12-18 사용자 제보)

**cpppj 수정 CP1479·반복/LAN 실제 검증 CP1480 완료.** 메인 메뉴 → Multiplayer → 프로토콜·플레이어 프로필 선택 화면에서 **Cancel 클릭 시 메인 메뉴로 돌아가야 한다.** 사용자 제보는 취소 시 선택 창만 사라지고 메인 메뉴가 복원되지 않으며, ESC로 상단 메뉴를 열어도 메인 메뉴 복귀 항목이 없어 빠져나올 수 없다는 것이다. 적용 대상은 **cpppj·dotnetpj·elecpj**, 멀티플레이어 메뉴가 없는 **webpj는 제외**한다. CP1479에서 실제 재현·수정을 마쳤고 첫 영어/한국어 취소 복귀를 확인했다. 남은 검증은 아래 CP-MPCANCEL-2를 따른다.

수정 전 정적 확인: `RawMenuMultiplayer.inc`의 취소 입력은 action 호출 뒤 선택 창을 Kill하며, 당시 `MultiplayerOptionsAction::Cancel`은 `Tell(BLANK)`를 예약했다. CP1479에서 정상 메인 메뉴 상태로 복귀하도록 변경했다. 사용자 제보를 게임 프로세스 종료로 단정하지 않는다. 원문 변경/재디컴파일 없음(마지막 디컴파일 PC HJOW-Athlon). 제품1479/11.01, 다음 새 CPP 단위1480.

- [x] **CP-MPCANCEL-1 취소 복귀 수정(CP1479 완료).** [구현·집중226/226·영어/한국어 첫 실제 복귀](docs/exe/cpp-multiplayer-cancel-1479-20261218.md)를 확인했다.  메인 메뉴에서 연 프로토콜·플레이어 프로필 선택 화면의 Cancel을 정상 메인 메뉴 복귀 경로에 연결한다. 선택 창만 사라지는 상태를 남기지 않으며, 선택 화면의 UI/임시 상태·대여를 적절히 정리한 뒤 메인 버튼과 입력을 복원한다. 프로필·설정을 초기화하지 않으며 프로필/이름/주소 등 하위 입력창의 개별 취소 및 연결 이후 대기실 취소는 문맥을 구별해 보존한다.
- [x] **CP-MPCANCEL-2 실제 복귀·재진입 검증(CP1480 완료).** 영어/한국어 각 세 차례 왕복·Campaign/Options·하위 취소·로컬 호스트 대기실 및 정상 종료를 확인했다. [실제 결과](docs/exe/cpp-multiplayer-cancel-1480-20261218.md).

후속: [DN-MPCANCEL-01·02](LEFT_JOBS.dotnetpj.md#multiplayer-cancel-return)(EL-9-66·67은 [E2796](LEFT_JOBS.webpj.md#multiplayer-cancel-return)에서 완료). 기존 구현 완료 이력이나 대기실 포트 반납 항목과 별개의 새 제보다.

<a id="done"></a>

## 1. 완료 묶음과 근거

이미 마감한 구현을 다시 만들지 않는다. 단위별 완료 행·주소·상세 수치는 [1380 정리 전 보관본](LEFT_JOBS.old.md#archive-20261127-through-1380)과 각 근거 문서를 따른다.

| 묶음 | 완료 범위·근거 |
| --- | --- |
| 10.78 비MP·호환 | UI·Edit·미션·수명/파일 구현 마감. [미션 범위](docs/exe/cpp-mission-state-scope-20261106.md)·[M6 종결](docs/exe/cpp-m6n-reachability-closure-20261111.md) |
| 사용자 데이터·한국어·편집 | 최초 실행1314·한국어 정보1315·갈무리11 1322·아이콘1323·Reset All1325, K1~K5·S1~S4 완료. [최초 실행](docs/exe/cpp-first-run-1314-20261116.md)·[갈무리11](docs/exe/cpp-korean-galmuri-1322-20261117.md)·[읽기 전용 설치/시나리오](docs/exe/cpp-scenario-s4-readonly-home-20261111.md) |
| M8·미션 흐름·검사 | 전환1320·검사 계약1304~1324·AI 진단1326·관문1327 완료. 최신 검사 범위는 [4.2](#baselines), 관문은 [3절](#final-gate) |
| 추가 요구1328~1330·주문1339 | 방향키 카메라·한국어 ESC 메뉴·버전 Copyright와 주문/골렘 포획 교정. [추가 요구](#user-requests-20261123)·[1339](docs/exe/cpp-spell-capture-1339-20261124.md) |
| 일본어1333~1362 | UI·공식43본문·help128주제·최종 관문 완료. 번역표는1393 뒤 한국어·일본어·독일어·프랑스어·스페인어 각579키다. [2절](#lang)·[최종 관문](docs/exe/cpp-japanese-final-gate-1362-20261126.md) |
| LAN1363~1375·1380 | 공통 도움말·옵션/로그인·Fort/수신·시계·인수·배치 저장·생산/건설·기존 ID 복구.1380 최신 제품 재확인/원본 범위 확정. [봇/단위별 근거](docs/testing/cpp-lan-opponent-guide.md)·[1380](docs/exe/cpp-original-lan-scope-1380-20261127.md) |
| 튜토리얼1371~1372 | 공식6미션/40단계 안내·집중22/22·GUI19경로 종료0. [조건](docs/exe/cpp-tutorial-objectives-1371-20261127.md)·[구현/화면](docs/exe/cpp-tutorial-objective-display-1372-20261127.md) |
| 로그/최신 ZIP1377~1378 | 표시 상세/Regular 문맥18/18·정상 GUI, ZIP1,480항목/GUI2회 종료0·배포/보호 불변. [1377](docs/exe/cpp-error-context-1377-20261127.md)·[1378](docs/exe/cpp-final-package-1378-20261127.md) |
| 사용자 요청1382~1384 | 정지 커서 에너지·공간 재판정, Tutorial6 가격 변수·메인 메뉴 전용 난이도, 1280 폭/화면비별 FSR. [1382](docs/exe/cpp-stationary-placement-1382-20261128.md)·[1383](docs/game-user-followups-20261128.md)·[1384](docs/resolution-policy-1280-20261128.md) |
| 사용자 요청1386~1387 | 생산 격자 부모 소실 뒤 반납된 Form 번호 재삭제 방지(원본과의 의도적 차이), 스커미시 선택을 기존 Options 아이콘으로 통일. [1386](docs/exe/cpp-production-grid-parent-loss-1386-20261129.md)·[1387](docs/exe/cpp-skirmish-selection-icon-1387-20261129.md) |
| 배포1388·FSR 자동1389 | 제품1387 ZIP 정적 전수와 한/영 안내 갱신(게임 미실행), 해상도별 FSR 자동 켜짐/꺼짐·저장과 FSR 직접 선택 제거. [1388](docs/exe/cpp-final-package-1388-20261129.md)·[1389](docs/exe/cpp-resolution-auto-fsr-1389-20261129.md) |
| 출력 프레임1390·배포1391 | 기본/향상·완성 화면 2배 보간·옛 설정 정규화(관련439검사), 제품1390 ZIP 압축 해제본 실행 확인. [1390](docs/exe/cpp-frame-output-1390-20261129.md)·[1391](docs/exe/cpp-frame-output-package-1391-20261129.md) |
| 6개 언어1392~1394 | CD/10.78 번역 원천 조사, 독일어 재사용·프랑스어/스페인어 번역(공식129본문·언어별579키), 6개 선택/저장/재실행과 배포1394. [원천·구현·검증](docs/language-expansion-20261129.md) |
| 모딩1396~1431 | CP-MOD-1~5(공통 계약·실행 수명·로더/shim·게임 API·관리/LAN/배포)와 DN 계획1430·제작 안내1431. 최신 ZIP1431(2,136항목). [0.10](#cpp-modding) |
| 사용자 요청1441~1443 | 메인 메뉴 titleMenu 업스케일: 무료 방법 조사(원본639×480·181색·CD와 동일, 8비트 표시 경계)1441, 로컬 Real-ESRGAN 2배1278×960 자산1442, 실제 RGB 표시/가림·캡처·녹화·배포 포함1443(실제8실행 종료0·네 화면비/향상/FSR/원본 대체/팝업 복귀·보호 불변). DN1.440·WB/EL E1603도 같은 자산을 적용했다. 시작 관문/스플래시 클릭 누락 제보는 [공통 UI 검사 안내](docs/testing/menu-title-ui-guide.md)의 실제 입력·메뉴 도달 확인으로 교정했다. [조사](docs/exe/cpp-title-upscale-research-1441-20261202.md)·[자산](docs/exe/cpp-title-upscale-1442-20261202.md)·[구현/검증](docs/exe/cpp-title-upscale-1443-20261202.md) |
| 사용자 요청1438~1440 | 최초 Edit 이관 계측·cf570 로딩창·4파일마다 % 갱신·재시작/한국어/오류 정리·DN/EL 계약. 49/49·172/172·제품GUI4회(정상3·의도 오류1)·보호 불변. [1440](docs/exe/cpp-edit-loading-1440-20261202.md) |
| 사용자 요청1433·1435 | 사제 훈련1·2단계 성공 안내의 공식 완료 키 기록 보완(`Mission.cpp`, 집중41/41·실제GUI3회 종료0·새 프로세스 목록 표시, WB E1505도 반영). 메인 메뉴 titleMenu를 비율 유지·화면 높이·가로 중앙으로 확대(`GifImage`·`RawBackgroundGifControls`·`UberGump`, 관련8/8·네 화면비 실제 종료0·원본 해시 불변, 같은 요청 DN1.415·WB/EL E1541). [1433](docs/exe/cpp-priest-training-progress-1433-20261201.md)·[1435](docs/main-menu-full-height-20261201.md) |
| 사용자 제보1444 | 캠페인3-3 아크 스파이어가 워크샾 파괴 뒤 생긴 Dude(TYPE70)의 정상0×0 발자국을 이웃 중심 조회(`RawSquidNeighbors::ReadObject`)에서 거부하던 복원 오류 수정(하한1→0, 음수·초과·비유한 거부 유지). 실제 Vicious 3조합150초 재현/수정2/2·이웃 자료5/5·재빌드(창 없는 실제 Session/Kernel 검사). WB/EL E1611·DN1.565~1.576 반영(DN 실제 회귀 [DN-ARC0-3](LEFT_JOBS.dotnetpj.md#arc-spire-zero-footprint)은 R6 뒤). [근거](docs/arc-spire-zero-footprint-20261202.md) |
| LAN 후속1446~1447 | UDP 첫 bind 공유·strict compact 지연 복제·메타 그림 공통 삭제 결선. Release·집중13/13·실제 Native 발견/내부 서버 실행 두 Client 종료0·기존 직접 대기실 두 종료0·수정 전 R 음성 대조·보호2,816파일 불변. [1446](docs/exe/cpp-lan-udp-reuse-1446-20261205.md)·[1447](docs/exe/cpp-lan-udp-reuse-1447-20261205.md) |
| WB 대조 교정1448 | Electron E1774의 CPP 대조에서 찾은 LAN 일반 Login layout2의 Surrounded 중앙섬 읽기 실패(영역 표만 읽으면서 전체 Fort child 검사에 걸림)를 독립 `ReadFortWorldTerritory`로 교정했다. 기존 전체 child 검사·원본534입력·CD 깊이 순서 유지, Release·집중4/4·실제 CPP16사례/WB 집중20 일치(창 없는 검사). WB/EL E1774 반영, DN은 1.753부터 정적 영역 읽기라 결함 없음(base 갱신·진단 차이 대조 [DN-CP1448-1](LEFT_JOBS.dotnetpj.md#dn-cp1448-territory)). [1448](docs/exe/cpp-surrounded-territory-reader-1448-20261206.md) |
| 길게 누르기1450~1456 | 2026-12-06 사용자 요구 CP-LPRC-1~4: 판정·계약1450, 설정·메인 Options1451, 입력 변환1452, 마우스 물리 입력24사례(월드12·UI/회귀6·편집3·로컬 TCP 메타3)1453~1456. 메타 링 기본 이름 조회가 전투 AI 설치를 요구하던 복원 오류를 같은 현재 Pool/TYPE·언어/설정 치환 대여로 교정(새/기존 집중2/2·Release). DN/WB/EL 후속 등록. [0.13](#long-press-right-click)·[1456](docs/exe/cpp-long-press-meta-1456-20261207.md) |
| 사용자 제보 점검1458~1462 | 전체 보내기 점검1458(재현 안 됨·제품 변경 없음, CP-SENDALL-2 미적용), AI 에너지 원본 대조1459(원본에도 배치 직전 재검사 없음), 사용자 승인에 따른 원본과의 의도적 차이로 배치 직전 에너지 재검사1460·D12 수송 유닛 본섬 배치 에너지 검사1461, MOD 공개 SP 사본 정수화1462. 모두 Release 빌드·제품/실제 실행 종료0(실제 Session AI27중 기존 AiCarrierActions 실패1 유지). [0.14](#user-reports-20261210)·[1458](docs/exe/cpp-sendall-1458-20261210.md)·[1459](docs/exe/cpp-ai-energy-1459-20261210.md)·[1460](docs/exe/cpp-ai-energy-recheck-1460-20261210.md)·[1461](docs/exe/cpp-ai-collector-energy-1461-20261210.md)·[1462](docs/exe/cpp-mod-sp-snapshot-1462-20261210.md) |
| 생산 덱1464~1465 | 원본 x86/C++196입력·집중20/20·실제 편집5화면/일반 생산. 실제 유닛24개 초과 최소2열은 원본과의 승인된 차이이며 DN/WB/EL 후속 등록. [공통 규칙·근거](docs/production-deck-columns-20261212.md) |
| 선택 기능 | 난이도·스커미시·AA/FSR·출력 프레임 기본/향상·QuickJS 엔진과 모딩 구현 완료. CD10.72는 메뉴까지 확인 후 보류([CD-R1~R4](#cd1072-resume)). [단계별 잔여](#stages) |

<a id="bugs"></a>

### 1.1 알려진 버그

판정34건: 수정10·기반영1·미재현4·해당없음1·D4 정보 필요12·MP 미수정6이다. [NB01~34 현황표](docs/exe/cpp-known-bugs-status-20261111.md)가 근거·재현 조건의 기준이다. NB04/NB29 공식은D5, 새로운 제보는 해당 행을 다시 연다. 사용자 지시로1339에서 NB18의 잘못된 주문1 검사를 실제 운반물0x20으로 교정했고 원본과 같은 주문 보유 골렘 포획/Drop을 확인했다. [1339](docs/exe/cpp-spell-capture-1339-20261124.md) 목록 밖 사용자 제보로1444에서 아크 스파이어0×0 Dude 빔 예외(원본 결함이 아닌 복원 검증 조건 오류)를 고쳤다([1절](#done), DN1.565~1.576 반영, 실제 회귀 [DN-ARC0-3](LEFT_JOBS.dotnetpj.md#arc-spire-zero-footprint) 남음). 1448에서는 WB E1774 대조로 찾은 Surrounded 중앙섬 영역 읽기 관문 오류(원본 결함이 아닌 복원 오류)를 고쳤다([1절](#done)). 1456에서는 길게 누르기 실제 검증 중 찾은 메타 링 기본 이름 조회 오류(전투 전용 장치 의존, 복원 오류)를 고쳤다(DN-CP1456-1·WB/EL-CP1456-1 후속).

- [ ] **NSInfo 태그 사건 대응 뒤바뀜(2026-12-18 WB E2779 발견, cpppj 미수정)** — 원본 PE의 `0x54278c`는 왼쪽 태그 `0x02000025`, `0x542790`은 오른쪽 태그 `0x02000026`인데 `cpppj/src/client/RawMenuControls.cpp`의 `NsRead`(약 348행)는 둘을 바꿔 돌려준다. 그 결과 메타 정보창에서 왼쪽 클릭으로 옵션을 바꿀 수 없고 옵션 행 왼쪽 클릭이 루트의 40칸 정렬표를 벗어난다. 설정·정렬·제외 명령 뒤 전투 패널 재부착이 Gump 순환 검사에 걸리는 점도 같은 E2779에서 Electron에만 적응했다. 근거: [두 창 관측](docs/elecpj-meta-info-panel-2779-20261218.md).


<a id="mp-bugs"></a>

**다음 작업 — 멀티 버그 선행(CP-MPBUG-1~5, 2026-12-18 사용자 요청 등록).** elecpj [EL-10-02~07](LEFT_JOBS.webpj.md#el-10b)은 cpppj에 옮길 수정 코드가 없어 먼저 cpppj에서 원인을 판정해야 한다. 지금까지는 "MP 실행 확인 시 재개"로 남겼으나, 1364~1380에서 로컬 TCP 실행이 가능해졌고 옛 MP 실행 제외는 적용하지 않는다(5절). HJOW-Athlon에서 격리 `NETSTORM_USER_DATA`로 두 실행본을 띄워 진행할 수 있다. 사용자 제한 검사(사제 포획/희생·특정 적 공격·승리)가 필요한 확인은 제외하고 남긴다. 각 항목의 공통 완료 기준은 **재현 또는 미재현의 판정 기록**이며, 재현되면 수정·집중 검사·[NB 현황표](docs/exe/cpp-known-bugs-status-20261111.md) 갱신까지 한다. 판정·수정이 끝난 항목만 대응 EL 항목의 착수 선행을 해소한다.

- [ ] **CP-MPBUG-1 NB12 시작 중 입력** — 채팅 입력 중 상대가 전투를 시작할 때의 시작 수신(1ah/1bh)·State7 전환과 입력 모달 정리 경로를 확인한다. 두 실행본에서 입력 중 시작해 즉시 이탈이 없는지 관측한다. → EL-10-02
- [ ] **CP-MPBUG-2 NB15 원격 애시드 바리케이드 회전** — 정적 대조로는 미재현이다(회전 예약이 서버 권한과 무관, `RawAcidFence.cpp`). 두 실행본에서 원격 화면의 회전을 관측해 미재현을 확정하거나 원인을 찾는다. → EL-10-03
- [ ] **CP-MPBUG-3 NB16·NB17 원격 벌프 줍기·내려놓기** — `RawCarrierPickup::Receive`는 서버만 처리한다. 서버 결과가 원격 Client에 반영되는 방송·소비 경로를 먼저 추적해 빠진 지점을 판정하고(설계 필요 판정), 두 실행본에서 운반물 표시·SP를 대조한다. → EL-10-04·05
- [ ] **CP-MPBUG-4 NB30 호스트 종료 시 fort 보존** — 모든 fort 적재 전에 호스트가 끝날 때의 저장·반납 경로를 확인하고, 그 시점 종료 뒤 참가자 fort 자료·통계 파일이 보존되는지 검사한다(창 없는 실제 World 검사 우선). → EL-10-06
- [ ] **CP-MPBUG-5 NB34 원격 HP 표시** — 피해/회복의 원격 반영 경로를 확인하고, 두 실행본에서 원격 Client의 HP(특히 Whirlibase)가 전체로 되돌아 보이는지 관측한다. → EL-10-07

<a id="lang"></a>

## 2. 언어 지원 — 총6개 언어 구현·검증

### 2.1 일본어 본문 번역(D3) 완료 범위

일본어 UI(509키+보완23키)·공식43본문·도움말128고유 주제/138앵커를1333~1361에 번역하고 최종 관문1362(용어 대조·언어52/채팅6검사·ZIP1,480항목·압축 해제본 실제GUI2회)를 통과했다. 새 본문은 `assets/lang/japanese/d/`(UTF-8 BOM)에 두며 없는 파일은 영어 대체를 유지한다. 단위 기준은 [번역판](docs/exe/cpp-japanese-translation-20261123.md), 묶음 요약은 [1절](#done)이다. 1340~1362 세부 단위 체크와 단위 공통 완료 기준은 [1370 보관본](LEFT_JOBS.old.md#archive-20261126-through-1370) 2절에 있다.

- 남은 것: 사람 문장·라이선스 저작권 줄 검수와 물리 IME([0.3](#user-checks)). 독일어·프랑스어·스페인어는 아래1392~1394 완료 근거를 따르며, webpj·dotnetpj의13차 반영은 각 인계 문서를 따른다.

<a id="language-expansion"></a>

### 2.2 6개 언어 공통 자료 — CP1392~1394·WB E1504 완료, DN 적용 대기(2026-11-29 사용자 결정)

cpppj·webpj·dotnetpj의 지원 목표는 **영어·한국어·일본어·독일어·프랑스어·스페인어**다. cpppj가 원천 조사(1392)·공통 자료/제품 연결(1393)·배포(1394)를, webpj가 E1504를 마쳤고 dotnetpj는 [DN-LANG-1~4](LEFT_JOBS.dotnetpj.md#dotnet-language-expansion)가 남았다. AGENTS.md는 수정하지 않는다. [원천·구현·검증](docs/language-expansion-20261129.md)·[조사 JSON](docs/language-source-audit-20261129.json)

- **원천 판정.** `originalCD`(10.72)·`originals`(10.78)의 TAFF 전수와 느슨한 파일·PE 리소스를 실행 없이 조사했다. 독일어는 실제 번역이 있어 현행10.78 대응 문구를 우선 재사용했고, 프랑스어·스페인어의 config/xlat는 게임과 무관한 시험 자료라 재사용을 거부한 뒤 번역했다. 한국어·일본어는 원본 자료가 없어 기존 공통 번역을 유지한다. 언어 선택지나 파일 존재만으로 번역 완료를 판정하지 않는다.
- **공통 자료.** `assets/lang/{german,french,spanish}/`에 언어별 공식43본문(합129)·UI579키·문장 캐시(`phrases.json`)·출처(`provenance.json`)가 있고 용어 교정은 `assets/lang/european-overrides.json`이다. 새 번역은 기계 번역 뒤 주요 용어를 교정한 것이며 사람 문장 교정 완료가 아니다. 번역 서비스 접속은 개발 도구의 `--translate`뿐이고 게임 실행에는 새 외부 접속이 없다. 재생성 명령은 근거 문서를 따른다.
- **세 프로젝트가 지킬 계약.** 기존 언어 번호(영어0/1·프랑스어2·독일어3·스페인어4·일본어5·한국어7)와 기존 설정을 보존한다. 공식 번들이 원본 TAFF의 유럽어 시험/구판 본문보다 우선하고, 누락 파일/키는 영어 대체를 유지하되 영어 대체를 번역 완료로 세지 않는다. 대본의 명령·초기값·진행 조건·치환자·그림·링크는 현행10.78 기준을 보존하며 CD판 대본을 통째로 이식하지 않는다. 11.01 추가 문구(Options·Credits/About·난이도·스커미시·Reset All·출력 모드·튜토리얼 조건 안내39키)도 공통 자료를 쓴다.
- **글꼴.** 독일어·프랑스어·스페인어의 악센트·ß·œ·ñ·¿·¡는 원본 비트맵 글꼴의 모든 사용 슬롯에 그림이 있어 그대로 쓴다. 한국어 갈무리11·일본어 글꼴 정책은 유지하며 CP/DN은 실행 파일 옆 외부 `fonts/`, WB는 제공 WOFF2 또는 WOFF2가 없는 글꼴의 Google Fonts CDN 규칙을 따른다(AGENTS `309ffd034` 뒤에도 2026-12-02 사용자 결정으로 유지). EL은 오프라인 실행을 위해 모든 글꼴을 배포판 `fonts/`에 내장하고 CDN을 쓰지 않는다(2026-12-01 사용자 결정 WB D-EL-4, AGENTS 공통 글꼴 줄도 `309ffd034`에서 같은 내용으로 바뀜).
- **남은 것.** 모국어 문장 교정·물리 입력([0.3](#user-checks))과 DN 적용이다.

### 2.3 cpppj 단위 — CP-LANG-1~5(1392~1394 완료)

CP-LANG-1 CD 번역 현황 조사(1392), CP-LANG-2 재사용 자료 확정·CP-LANG-3 누락 번역·CP-LANG-4 제품 연결(1393), CP-LANG-5 검증·배포·인계(제품1393·배포1394)를 모두 마쳤다. 단위별 완료 기준과 착수 전 공통 계획 원문은 [1394 보관본](LEFT_JOBS.old.md#archive-20261129-through-1394) 2.2~2.3절에 있다. [WB-LANG-1~4](LEFT_JOBS.webpj.md#web-language-expansion)는 E1504에서 완료했고 DN의 이식·실행 검증은 DN 인계에서 별도로 완료한다.

<a id="final-gate"></a>

## 3. M8 최종 관문 — 1327 완료

제품1326의 [최종 보고](docs/exe/cpp-m8-final-gate-1327-20261122.md)·[기계 판독 결과](cpppj/m8-final-gate-1327-20261122.json)가 현재 기준이다. Release 종료0·ZIP1,437항목 전수·일반31/데모3 전체진입·3언어Credits/스커미시4경로·QuickJS6/6·아이콘 원본4payload 일치·외부 정적 감사·배포1,437/보호2,808파일 불변을 확인했다. 최신 선정752는751통과·NB08의 옛 경로 기대1실패 뒤 해당1건만 교정해 통과했으며 전체를 반복하지 않았다.

ZIP: `extracted/cpp-m8-1327/NetstormReborn-11.01-cpppj.zip`(205,883,413바이트), SHA-256 `b8d7f37d9b649db46760ae02cea4140e36bc1954d6aa5b166433a85abaeb5a05`.

기존1327 관문은 유지한다. 그 뒤의 배포 확인은 아래 표와 같다. 어느 배포에서도 자연 플레이는 수행하지 않았으며 사용자 직접 확인·CD/선택 보류·전체 솔루션/원본 전체 동일성 미판정은 유지한다. ZIP은 모두 Git 제외 `extracted/` 아래에 있다.

| 단위 | 대상 | ZIP 바이트 / SHA-256 | 확인 범위·근거 |
| --- | --- | --- | --- |
| 1332·1378·1388·1391·1394 | 이전 배포(1,437~1,618항목) | 1332~1391은 [1431 보관본](LEFT_JOBS.old.md#archive-20261130-through-1431) 3절, 1394(제품1393·6개 언어 `cpp-languages-1394-final/`)는 [1433 보관본](LEFT_JOBS.old.md#archive-20261201-through-1433) 3절 | 1327 뒤 소규모 확인·로그 보완 ZIP·정적 전수·출력 프레임·6개 언어 배포. OK 교정 전의 `cpp-languages-1394/` ZIP은 쓰지 않는다. [1332](docs/exe/cpp-followups-gate-1332-20261123.md)·[1378](docs/exe/cpp-final-package-1378-20261127.md)·[1388](docs/exe/cpp-final-package-1388-20261129.md)·[1391](docs/exe/cpp-frame-output-package-1391-20261129.md)·[1394](docs/language-expansion-20261129.md) |
| 1362 | 일본어 최종 관문 | `cpp-japanese-final-1362/` 206,341,786 / `f11339669585ceb515fc0a5742127944224e6e0e76ff46f092efeebcdba65288`(1,480항목) | 용어 대조·언어/채팅 검사·압축 해제본 실제 GUI2회. [1362](docs/exe/cpp-japanese-final-gate-1362-20261126.md) |
| **1429** | 제품1428·MOD/6개 언어 | `cpp-mod-package-1429/NetstormReborn-11.01-cpppj-final.zip` 207,994,265 / `b04007bbcb9d9d1b3bcfda4bedcba69fcbe71350d8aeb3abf4e4a115cce52cbd`(2,133항목) | 전수 크기/SHA256·한글 경로 사본 MOD/off·관찰/고정 삭제/오류 복구9프로세스 종료0·설치/보호 불변. 최종 비실행3항목 변경 뒤 게임 재실행으로 세지 않는다. [1429](docs/exe/cpp-mod-distribution-1429-20261130.md) |
| **1431(최신)** | 제품1428·MOD 제작 안내/예제 | `cpp-mod-guides-1431/NetstormReborn-11.01-cpppj-final.zip` 208,012,387 / `d5e4d7b85c0d65d13f2940667af3ce298f43850f27ec552362c4008c84aa53cc`(2,136항목) | 전수 크기/SHA256·동봉 안내 링크20·한글 경로 사본 hello 실제 VM/세션·tick 로그/종료0·설치/보호 불변. 기존1429 LAN/off 관문 유지. [1431](docs/exe/cpp-mod-author-guides-1431-20261130.md) |

### 3.1 이전 관문1311 — 제품1310 기준

1311(제품1310)의 결과 표와 ZIP 해시(`extracted/cpp-m8-1310/NetstormReborn-11.01-cpppj.zip`)는 [최종 보고](docs/exe/cpp-m8-final-gate-1310-20261114.md)·[기계 판독 결과](cpppj/m8-final-gate-20261114.json)에, 더 이전 결과는 [1294~1297](docs/exe/cpp-m8-final-gate-1294-20261111.md)에 있다.

<a id="contracts"></a>

## 4. 유지할 계약과 검사 기준선

### 4.1 구현 계약

- 장기 Client의 Pool/TYPE/SP/HP/Canon/Chunks·목록·Player/시계/단일 난수를 공유한다. 임시 World/Player·가짜 ACK·빈 성공 callback으로 활성 호출자를 대신하지 않는다.
- weak 대여→실제 Runtime pin→함수 사본→호출을 유지한다. 본체를 backing보다 먼저 반납하며 메뉴/Session/Host 정리 뒤 장치를 끊는다. NoWorld 허용은 메타 TYPE108/109/161뿐이다. 나머지 도달 불가 경계의 명시 오류를 유지한다.
- LAN/R은 현재 TCP/UDP·등록표·Config/주소/시계 소유자를 유지한다. 3BYTE/47BYTE 존은 compact 호환 범위다. 폐기7f/80·온라인 검증·PIRATE quota·원문에 없는 관리 포트를 복구하지 않는다. IPX/SPX는 명시 미지원이다.
- 스커미시는 생성 동안만 MP 시작 규칙을 적용하고 예외에도 모드를 복원한다. 5명 이상은100개 섬 기록 제한 때문에 군도 밀도5~8%를 쓴다. 일반 미션에는 적용하지 않는다.
- QuickJS 상류 파일·provenance·`-text`와 엔진 헤더를 감추는 ScriptEngine 경계를 보존한다. [D7/CP-MOD-1~5](#cpp-modding)의 공통 모드 API만 추가하며 quickjs-libc·파일/네트워크/OS 기능·임의 진단 평가/미션 대본 확장은 노출하지 않는다. 메모리 한도는 할당자 callback 예산이고 게임 난수/논리와 모드 실행을 분리한다.
- 세부 가상표/필드/호출 순서 계약은 [1310 보관본4.1](LEFT_JOBS.old.md#archive-20261114-through-1310)과 [M6 종결](docs/exe/cpp-m6n-reachability-closure-20261111.md)을 따른다.

<a id="baselines"></a>

### 4.2 알려진 실패와 기준선 — 최신 전수 통과로 바꾸지 않는다

| 대상 | 마지막 확인 기준 |
| --- | --- |
| mission_entry(1320) | **전체119/119 통과**(1316 Template owner 교정115건 + 1320 flush·종료 수신/호출 수명4건). [근거](docs/exe/cpp-mission-transition-1320-20261117.md). |
| pop_context(1321) | **선정325: 324통과·1실패 → 일반 Sprite `0050cc08` 지원 기대값 교정 후 통과.** fixture988파일 불변. 전체1175건/옛 실패24건 재집계는 아니다. [근거](docs/exe/cpp-pop-test-baseline-1321-20261117.md). |
| world_generation(1319) | **제네레이터1/1·SharedKernel4/4 통과**(그림자 대상색 인자·외부 Client 프로세스 정리 가정 교정). AiCarrierActions 옛 실패는 제외 범위. 전체 통과로 확대하지 않는다. [근거](docs/exe/cpp-world-test-contracts-1319-20261117.md). |
| guide_fort_request(1324) | 선정89: 최초87통과·2실패 → 표본 복사/State6 오류 문자열 계약 반영 뒤 89/89(1327 재확인). |
| file_directory(1318) | **전체18/18 통과**(실제 존재조회37칸 소비 반영). [근거](docs/exe/cpp-startup-name-test-1318-20261117.md). |
| menu_session·main_popup·file(1324·1331) | 최초 menu4·file5 실패 → 교정 후 최신 menu194/194·popup79/79·file390 중389(NB08 1실패 → 교정 후 통과, 1327). 과거 전체 실패수와 구별한다. 1331 메뉴 확장256 중254통과·포획 안내2예외 → 검사 장치 교정 후 관련3/3 통과(전체 재실행 아님). [1331](docs/exe/cpp-carrier-notice-tests-1331-20261123.md). |
| 실제 미션 하네스 | 옛 AGENTS 해시 때문에 passed:false 기록이 있다. 실행/종료 결과와 보호 해시를 따로 확인한다. |

변경 전과 같은 실패인지 실제 기준선으로 비교한다. 과거 세부 로그·수치는 보관본4.2에 있다.

<a id="rules-verify"></a>

## 5. 검증 제외·남은 한계

- **실행 범위.** HJOW-Athlon은 AGENTS.md의 게임 실행 확인 예외 호스트다. 1389~1444는 메뉴·도움말·미션 진입·영상, 압축 해제본 GUI, 모드 관리 실제 GUI(1410), 로컬 TCP 봇 실행(1414~1428), 사제 훈련 완료 기록 GUI(1433), 메뉴 타이틀 네 화면비 실제 실행(1435·1443)과 최초 Edit 로딩창 제품 GUI(1439~1440)를 확인했고 자연 플레이는 수행하지 않았다. 1444는 창 없는 실제 Session/Kernel 검사만, 1448은 창 없는 집중 검사/관측기만 했다. 1451~1456은 메인 Options 6개 언어 GUI와 마우스 물리 입력(월드·UI·편집·로컬 TCP 메타24사례)을 확인했다. ZIP1388은 정적 검증만 했으며 실제 실행 미검증을 유지한다. 과거 허용을 근거로 자연 완주 등 검증 범위를 넓히지 않는다.
- **1458~1465 실행 범위.** 1458은 영어/한국어 실제 메뉴 송금, 1460·1461은 MasterOfWhirligigs 제품 GUI 진입/대기, 1462는 개발 검사 EXE의 실제 Client2회(MOD1개/미설치), 1464~1465는 실제 편집 화면(48개/다리6, 다섯 화면 크기)·1-1 일반 생산이며 모두 종료0이다. 사용자 webpj 장면 전체·자연 음수 SP·장시간 플레이/완주·최신ZIP 실행으로 확대하지 않는다. 실제 Session AI27중 기존 AiCarrierActions1실패는 변경 전 실행 파일에서도 같았다([1460](docs/exe/cpp-ai-energy-recheck-1460-20261210.md)·[1461](docs/exe/cpp-ai-collector-energy-1461-20261210.md)·[1462](docs/exe/cpp-mod-sp-snapshot-1462-20261210.md)·[1465](docs/production-deck-columns-20261212.md)).
- **1447 실행 범위.** 실제 Native 검색/메타 연결2경로·수정 전 R 음성 대조1경로·기존 직접 대기실2참가자를 확인했다. Native19 진입은 CLI 전용 검사이며 성공/ACK 주입은 없다. R은 자기 PID만 강제 정리했고 정상 종료로 세지 않는다. 실제 두 PC의 발견·물리 LAN은0.3 사용자 확인이다.
- 사제 포획/희생·특정 적 공격·시나리오 승리·전체 자연 완주·사용자 직접 확인 검사는 건너뛴다. 2026-12-02 새 goal의 단순 미션 진입/대기/생산/건설 검사는 허용되며, 사용자 직접 확인 항목은 제외한다.
- 예외(2026-11-21 사용자 요청, 1312 방식): **캠페인1-1~1-5·스커미시에 한해서** 테스트 전용 자동 플레이(`--test-*`, [AI 사용 안내](docs/testing/cpp-autoplay-test-guide.md))로 아군 AI가 캠페인/스커미시를 진행·승리하는지 확인하는 실행은 허용된다. 이는 사람 플레이·원본 동일성 검증을 대신하지 않으며 결과는 "테스트 자동 플레이"로 구분해 기록한다.
- 2026-11-26 사용자 goal로 TCP/IP 로컬 상대 봇 개발과 MP 실행 검증을 재개해 1364~1380에서 마쳤다(D9로 범위 확정). 기존 디컴파일을 기준으로 구현하며 실제 LAN·물리 환경의 사용자 확인은 유지한다. 옛 MP 단위/통신 실행 제외는 이 범위에 적용하지 않는다. 공중3종(훨리기그·맨오워·더스트 데빌) 전용 생성/생산/행동 관측도 실행 제외다.
- 스펠 도움말 그림·연녹색 직사각형 추가 분석은 보류다. 물리 입력/캡처는 이전 환경에서 반복 timeout이었으므로 환경 변화 전 재시도하지 않는다.
- 일반 Battle/자연 완주 잔여를 임의 demo=1·상태 주입·전략/승리 단언 약화로 우회하지 않는다. TEST02 자동 공략 지원은 별도 요청 전 하지 않는다.
- 설정/경로의 EncodeOriginalText와 화면용 EncodeDisplayText/DecodeDisplayText를 구별한다. [부호화 경계](docs/exe/cpp-font-face-encoding-20261103.md)를 따른다.
- 원문32비트 ABI·미작성값·x87 전 입력·물리 I/O 장애·ARM 실기·전체 화면/청취는 검증 한계다. 활성 호출자 미연결을 이 한계로 숨기지 않는다. 약200자를 넘는 설치 경로에는 원문256BYTE 경로 작성기 한계가 있다.

<a id="rules-ops"></a>

## 6. 착수·검증·커밋 규칙

1. AGENTS.md·이 문서와 git status/log를 확인한다(AGENTS 2026-12-01: cpppj·공통은 이 문서, dotnetpj는 LEFT_JOBS.dotnetpj.md, webpj·elecpj는 LEFT_JOBS.webpj.md). 공통 요구를 건드리면 해당 인계도 읽는다. 마지막 디컴파일 호스트가 다르거나 결과 폴더 `extracted/refined/`가 없으면([D10](#decisions) 같은 새 체크아웃) cpppj/원문 분석 전에 `tools/ghidra/refine_all.ps1`, 필요 시 `refine_root_server.ps1`을 다시 수행하고 호스트를 기록한다.
2. 단위마다 현행 상태/다음 번호·근거·인계를 갱신하고 **자기 파일만** `YYYYMMDD-NN CP 요약`+Co-Authored-By로 로컬 커밋한다. 실패해도 작업은 계속한다. DN/WB/EL 파일·stage와 저장소/전역 설정을 건드리지 않고 **push하지 않는다**.
3. HJOW-Athlon은 VS18/MSBuild18, HJOW-X3D는 VS17/v143이다. 아래4병렬 명령의 실제 종료0을 확인한다. **빌드 중 제품 소스를 수정하지 않는다.** 큰 헤더 변경은 긴 재컴파일을 일으킨다.
4. 최초 실패/교정 원시·기대값을 보존한다. 관련 집중 검사 뒤 다음 단위로 가며 전체 검사/ZIP은 관문에서만 반복한다. 준비본·정적 대조·컴파일·단위 실행·GUI·실물 검증을 구별한다.
5. AGENTS.md·originals/originalCD 기존 파일·기존 fixture·README.md **개요**를 보호한다. 실행 전후 해시/허용 설정 복원·내가 시작한 프로세스만 종료를 유지한다. 현재 HJOW-Athlon은 게임/별도 창 실행 확인의 호스트 예외다.
6. 제품은 Netstorm.exe·11.01·Patch Credits(HJOW/AI/카피라이트)를 유지한다. 무인자 GUI/--help/--run/분석 CLI/--quickjs-selftest, EXE 옆 game/netstorm.tarc 우선·원본 자동 탐색 금지, 배포 스크립트의 무인자 경로 입력/빈 값 취소·에셋/글꼴/라이선스 동봉을 보존한다.
7. 외부 접속은 [정책](docs/exe/cpp-external-services-20261101.md)·[목록](cpppj/external-endpoints-20261101.json)에 기록하며 폐기 클라이언트 검증은 비활성화한다.
8. 응답·새 주석은 한국어, 새 코드/문서는 UTF-8이다. 네임스페이스·상수·함수·구조체·클래스·멤버·반복문 주석, AGENTS 번역명·외부 fonts 규칙을 따른다. **LEFT_JOBS.md 작업 트리는 CRLF**로 저장한다(전역 `core.autocrlf=true`라 저장소 blob은 CP1444 `7f35da31d`부터 LF이고, 혼합 blob인 LEFT_JOBS.old.md는 보관본 바이트가 그대로 저장된다). 원시/fixture/`-text` 소스의 기존 바이트·혼합 줄바꿈은 국소 수정으로 보존한다. 코드 줄 중간의 `//`가 뒤 코드를 삼키지 않게 한다.
9. 현행 지시가 옛 보고서의 "다음"보다 우선한다. **2026-12-06 새 사용자 요구 CP-LPRC-1~4는1450~1456에 완료했다([0.13](#long-press-right-click), 실제 입력24사례). CP-LPRC-5는 D11 보류다. 2026-12-10 사용자 제보 점검(CP-SENDALL-1·CP-AIPOW-1~3·CP-MODSP-1)은1458~1462에 완료했다(최신 제품1468 — 1467~1468은 LAN 운반체 송신/도착 권한, 다음 새 단위1470).** CP-DECKCOL-1a/1b 비교·최소2열 개선1464~1465도 완료했다([공통 규칙](docs/production-deck-columns-20261212.md)). CP-MOD-1~5·후속1430~1431, CP-EDLOAD-1~3(1438~1440), 타이틀 업스케일1441~1443, 제보 수정1444, CP-UDPREUSE-1~2 1446~1447, WB 대조 교정1448도 완료다. D9 원본 범위 유지·CD 실행 복원(D1, [CD-R1~R4](#cd1072-resume))·D8 보류와 사용자 확인은 유지한다. DN/WB/EL 후속은 각 인계의 미완료 작업이며 해당 프로젝트 재개 순서를 따른다.
10. **LEFT_JOBS 정리 요청 시**(AGENTS.md `1fc63cb1a`): 정리 직전 원문 전체를 [LEFT_JOBS.old.md](LEFT_JOBS.old.md) 끝에 앵커·SHA-256과 함께 보관한 뒤 만료·상세 불필요 내용은 요약만 남기고, 완료됐는데 미표시인 항목을 점검하며, 너무 큰 작업 단위는 완료 기준이 있는 세부 단위로 나눈다.
11. **공통 복원 결함 수정**(예: 1444)은 같은 대응 파일을 가진 DN(`dotnetpj/PORT_MAP.tsv`)·WB/EL(`webpj/PORT_MAP.tsv`·`elecpj/PORT_MAP.tsv`)의 반영 여부를 커밋 전에 확인하고, 미반영이면 해당 인계에 완료 기준이 있는 `[ ]` 항목으로 등록한다. 2026-12-03 정리1445에서 CP1444의 DN 미반영이 인계에 없던 것을 찾아 추가한 규칙이다.
12. **실제 게임 실행(GUI·`--run`·UI 스크립트·자동 플레이)은 `NETSTORM_USER_DATA`를 `extracted/` 아래 별도 경로로 먼저 지정**해 사용자 실제 `%USERPROFILE%\Saved Games\Netstorm`을 쓰지 않는다. WB/EL이 cpppj를 비교 기준으로 실행할 때도 같다. 2026-12-12 정리1466에서 WB E2050의 격리 누락([D13](#decisions))을 보고 추가한 규칙이다. 자동 시험도 사용자 실제 폴더를 쓰면 안 된다(2026-12-15 DN Client 정기 회귀 중 `Saves/!state.dat`가 생겨 [DN-ISO-1](LEFT_JOBS.dotnetpj.md#dn-iso-1)로 등록).

```powershell
cmake --build cpppj/build --config Release --target NetstormCpp NetstormRoot --parallel 4 -- /p:UseMultiToolTask=true /p:MultiProcMaxCount=4 /p:EnforceProcessCountAcrossBuilds=true
```

<a id="refs"></a>

## 7. 근거·보관

**2026-12-15 최신화(문서 최신화1469).** [1468 전문](LEFT_JOBS.old.md#archive-20261215-through-1468)을 보관했다. 머리·0.1·현재 작업·WB/EL/DN 행을 CP1468·DN2.194·WB/EL E2320 현행으로 바꾸고(옛 2026-12-14 중지 서술과 E2248·2.152 기준 경과는 보관본), 0.5 제품 행을1468로 올렸으며, WB 인계 재편(평면 ID·검증 묶음)에 맞춰 옛 EL 하위 ID를 새 ID로 바꿨다. D13은 사용자 결정(options.cfg 삭제·시험 부산물 삭제)으로 정리했고 DN 시험의 격리 누락을 DN-ISO-1로 등록했다.

**2026-12-12 정리(문서 정리1466, 16차).** [1465 전문](LEFT_JOBS.old.md#archive-20261212-through-1465)을 보관했다. ① 0.1의 CP-DECKCOL-1a/1b 세부 수치·사용자 제보 점검 문단 세부, CP1444·CP1448 두 문단(한 문단으로 합침), 0.5 이전 제품1456·1461 행(EXE SHA-256), 1절1458~1462 행과 5절 실행 범위의 세부 수치, 7절의1463 정리 기록을 요약·이관했다. ② 완료됐는데 남은 것으로 적힌 곳을 고쳤다: 머리·5행·0.13의 WB/EL 길게 누르기 "미착수·바로 다음 작업"을 WB-LPRC-1~3·EL-LPRC-1·2a 완료(E1906~E1924)로, WB/EL 행의 E1886 기준(판정 필요9행·EL 상위5/14·MCP 남음·정기 차수)을 E2051 기준(판정 필요2행·6/14·EL-7 완료·Electron E2049/웹 E2051)으로, DN 행의 PORT_MAP 수치를 3,001줄·재대조 623행으로, 6절 9번의 다음 새 단위 번호(1466→1467)를 고쳤다. ③ cpppj의 남은 `[ ]`는 보류 D1(CD-R1~R4, 이미 분할)·D8·D11(CP-LPRC-5)·DN 적용 위임·사용자 확인뿐이라 새 분할은 없다. 새로 찾은 문제: WB E2050의 cpppj 비교 실행이 사용자 실제 폴더를 썼고, 정리 중 그 폴더 안 전체가 13:15에 지워진 것을 확인했다([D13](#decisions), 재발 방지 [6절](#rules-ops) 12번). 정리는 앞 세션이 시작해 DN/WB 정리까지 마친 것을 사용자 지시로 다른 세션이 이어받아 검증·마감했다.

**보관본(최신순).** 모두 정리 직전 문서 전체를 원문 바이트로 보존했으며 기존 보관본은 수정하지 않았다.

- [1468 정리 전 보관본](LEFT_JOBS.old.md#archive-20261215-through-1468): 머리의 2026-12-14 네 판본 중지 문단, 0.1의 E2304 중지 문단, WB/EL·DN 행의 E2248·2.152 기준 서술, 0.5 이전 제품1462 행(EXE SHA-256), D13의 E2050 실행 명령·폴더 관측 세부.
- [1465 정리 전 보관본](LEFT_JOBS.old.md#archive-20261212-through-1465): 0.1의 CP-DECKCOL-1a/1b 세부 수치·사용자 제보 점검 문단 원문·CP1444/CP1448 개별 문단, WB/EL·DN 행의 E1886·2.003 기준 서술, 0.5 이전 제품1456·1461 행(EXE SHA-256), 1절1458~1462 행·5절1458~1462 실행 범위 원문, 7절의1463 정리 기록.
- [1462 정리 전 보관본](LEFT_JOBS.old.md#archive-20261211-through-1462): 0.1의 사용자 제보 점검·CP1444·CP1448·길게 누르기 기준 문단 원문과 제품·배포 행의1456~1461 검사 수치, WB/EL·DN 행의 E1819·1.858 기준 서술, 0.5 이전 제품1452·1460 행(EXE SHA-256), 0.14 CP-SENDALL/CP-AIPOW [x]의 원래·조건부 완료 기준, 1절1458~1462 개별 행, 5절1460·1461~1462 실행 범위 원문, 7절의1457 정리 기록.
- [1456 정리 전 보관본](LEFT_JOBS.old.md#archive-20261207-through-1456): 0.1의 CP1444·CP1448 문단 세부와 CP-LPRC 단위별 경과, D10 세부, 0.5 이전 제품1448 행(EXE SHA-256), 0.11 원인 계측·로딩창 계약, 0.13 CP-LPRC-1~4 [x]의 원래 기준·4a~4d 세부와 등록 시점 대응 위치, 7절의 1449 정리 기록.
- [1448 정리 전 보관본](LEFT_JOBS.old.md#archive-20261206-through-1448): 0.1의 CP1444 세 판본 대조 경과·타이틀 업스케일 완료 문단, D10 복사 제외 목록·발견 당시 기록, 0.5 이전 제품1444 행·1447 행 세부, 0.10 CP-MOD 단위별 근거 표, 0.12 Winsock 관측과 CP-UDPREUSE [x] 세부 수치, 7절의 1445 정리 기록.
- [1444 정리 전 보관본](LEFT_JOBS.old.md#archive-20261203-through-1444): 0.1의 CP1442~1443 완료 문단과 현재 작업 행의 단위별 검사 수치, 0.1 AGENTS 변경 문단 원문, 0.11 CP-EDLOAD [x] 세 항목의 원 요구 설명·측정 전 원인 후보, 1절 1441 조사 행, 7절의 1437 정리 기록.
- [1436 정리 전 보관본](LEFT_JOBS.old.md#archive-20261202-through-1436): 0.1 AGENTS 변경 문단의 커밋별 서술, WB·EL·DN 행의 E1541·1.415 기준 서술, 0.9의 DN 중지 문장, 7절의 1436 정리 기록.
- [1435 정리 전 보관본](LEFT_JOBS.old.md#archive-20261202-through-1435): 0절 머리의 CP1435 완료 문단, 0.1 AGENTS 변경 문단 원문과 WB·EL·DN 행의 옛 서술, 0.5 제품1433 행(EXE SHA-256), 0.8 elecpj 미적용 행, 7절의 1434 정리 기록.
- [1433 정리 전 보관본](LEFT_JOBS.old.md#archive-20261201-through-1433): 머리·0.1 현재 위치의 1396~1433 경과, 0.1의 '완료한 사용자 요청1382~1389'·'튜토리얼 안내' 행과 옛 'DN/WB 후속' 한 칸 서술, CP-MOD-5 직후 후속 절의 [x] 두 항목 원문, 1절 요청/배포 행(1382~1394)의 검사 수치, 3절 ZIP1394 행(경로·바이트·SHA-256), 7절의 1432 정리 기록.
- [1431 정리 전 보관본](LEFT_JOBS.old.md#archive-20261130-through-1431): 머리·0.1의 1396~1431 단위별 경과 문장, 0.10의 CP-MOD-1~5 세부 체크(2a~5c)와 "구현 재개 시" 진행 문단, 3절 이전 배포 ZIP 행(1332·1378·1388·1391), 7절의 1395 정리 기록.
- [1394 정리 전 보관본](LEFT_JOBS.old.md#archive-20261129-through-1394): 0.1의 1382~1394 요청별 행·이전 FSR/배포 goal 완료 항목, 0.5 ZIP 행과 3절의 ZIP 경과 문장, 0.9 CP-FR-1~4·2.2 착수 전 공통 계획·2.3 CP-LANG-1~5의 완료 기준, 5절·6절 9번의 진행 문장, 7절의 모딩 요구 반영·1385 정리 기록.
- [1384 정리 전 보관본](LEFT_JOBS.old.md#archive-20261129-through-1384): 0.1의 1382~1384 단위 문단·중지 인계 문단, 0.3 MP·LAN 행의 단위별 경과, 0.5 ZIP 행과 3절의 ZIP1376 해시, 0.7 webpj 행 세부, 7절의 1381·2026-11-26 정리 기록.
- [1380 정리 전 보관본](LEFT_JOBS.old.md#archive-20261127-through-1380): 1371~1380의 중복 경과·완료 세부(TUT-1~5 세부 완료 기준 포함)와 D9 응답 대기 기록. 당시 정리 근거는 [1381 문서](docs/handoff-cleanup-1381-20261127.md).
- [1370 정리 전 보관본](LEFT_JOBS.old.md#archive-20261126-through-1370): 1340~1370 단위별 완료 행(일본어·LAN), 2절 일본어 세부 단위 체크와 단위 공통 완료 기준.
- [1339 정리 전 보관본](LEFT_JOBS.old.md#archive-20261124-through-1339): 1328~1339 단위별 경과, 추가 요구 세 항목의 원 설명.
- [2차 정리 전 보관본](LEFT_JOBS.old.md#archive-20261123-second-through-1327): 0.7의 WB E1288 점검 세부, 1절 검사 교정 단위별 행.
- [1327 전체 보관본](LEFT_JOBS.old.md#archive-20261123-through-1327): 1314~1327 단위별 상태, 0.6~0.8 완료 세부, 3.1 이전 관문1311 표.
- [1310 전체 보관본](LEFT_JOBS.old.md#archive-20261114-through-1310): 1302~1310 경과·끝난 작업 상세·AGENTS 변경 이력표.

주요 기준: [SOURCE_MAP](cpppj/SOURCE_MAP.md)·[디컴파일 신뢰도](docs/exe/decompile-reliability.md)·[제품](docs/exe/cpp-product-1101-20261101.md)·[미션 대응](docs/gameplay/demo-campaign-map.md)·[MCP/session dump](docs/exe/cpp-session-state-dump-20261109.md). DN/WB 요청·상태는 각 인계 문서를 따른다. AGENTS.md는 수정하지 않으며 현행1~15차·DN4~16차·WB/EL4~15차 범위는 각 프로젝트에서 유지한다.
