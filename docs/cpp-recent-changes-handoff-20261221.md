# cpppj 최근 변경의 webpj·elecpj·dotnetpj 후속 반영

2026-12-21 사용자 요청에 따른 **다음 작업 인계**다. 이 문서 작성으로 WB/EL/DN 코드·대응표 base·제품 번호·검사 차수를 바꾸거나 이식 완료로 표시하지 않는다. 각 판본의 기존 작업 ID를 소비 위치로 유지하고 누락된 대조/검증 단위만 보강한다.

<a id="baseline"></a>

## 다음 착수의 CPP 기준

- 최근 변경 검토 범위는 **CP1483~1546**, 확인한 끝 커밋은 `aa6cd9b98223e3497de751536b698dc450a4052c`이다. 게임 소스/CMake의 마지막 변경은 CP1529 `e1a3c421c`, 이후1530~1544는 검사 교정,1545는 전체 검사,1546은 같은 게임 소스 재빌드/배포다.
- 최신 실행 기준은 **제품1546 / 11.01**이다. Netstorm.exe SHA-256 `5d5cdfd83c08c21d9365759410f6aa0d9b7b62c72b951240674cfcb41ebbf67f`, R.exe `351afa8e050825df1ebef0eb26898beb61d400e70dc1035c8c10ba19fe20ec94`.
- 로컬 ZIP은 `extracted/cpp-final-package-1546/NetstormReborn-11.01-cpppj-1546.zip`,210,075,779바이트, SHA-256 `3b744799191aea44b2253342a9f0adaf1c60c9bb305823edac704a050cdeb206`다. 다른 PC에 이 산출물이 없으면 해당 소스/자산으로 재빌드·패키징하고 새 해시를 기록한다. [배포 검증](testing/cpp-final-package-1546-20261221.md)
- CPP 기본 CTest는 **5,494/5,494·실패0**, 기존 실패77이름도 모두 마감됐다. stdout/stderr를 분리한 별도 전체 실행에서 등록/완료 이름 순서까지 일치했다. 이 성공을 다른 판본의 검사 성공이나 자연 플레이 완료로 세지 않는다. [회귀 기준](testing/cpp-regression-final-1545-20261221.md)
- 웹 고정 기준선1313·기존 행별 base, DN/EL 대응표와 과거 L2/화면 수집은 그대로 둔다. 제품1546으로 새 비교할 때 이전 수집과 버전·자산·시드·설정·시계·실행 형태를 구별한다. 실제 대응을 확인한 행만 base/note를 갱신한다.

<a id="runtime"></a>

## 제품·공통 자료 변경의 소비 위치

표의 항목은 이식/검증의 소비 위치이며, 이미 반영된 것은 실제 근거를 확인해 중복 수정하지 않는다. 웹의 ① 영향 없음·② 재반영·③ 해당 소비 단계 처리 판정과 Electron 판정은 별도로 기록한다.

| CPP 변경·근거 | webpj·elecpj 다음 작업 | dotnetpj 다음 작업 |
| --- | --- | --- |
| 1483~1493 난이도: [확정 계약](difficulty-contract-20261221.md) | WB-DIFF-1~2·EL-DIFF-1. 5단계 값/목록/해금·localStorage와 파일 저장·Reset All | DN-DIFF-1~2. 기존 번호1/2/3 보존·추가4/5, 해금 키와 플레이 당시 난이도/결과·저장 호환 |
| 1494~1495 한일 일반 굵기: [확장+라틴](exe/cpp-cjk-regular-latin-1495-20261221.md) | 이번 굵기 변경 대상 아님. 기존 WB/EL 보통체/레이아웃 유지 근거만 기록 | DN-FONT-1. 한국어·일본어의 확장 문자와 혼합 라틴 모두 weight400, 외부 fonts/기존 캐시 구별. D8/일본어 글꼴 종류 결정과 분리 |
| 1496~1497 단가·1525 전용 헤더 제거: [관리 원천](testing/cpp-unit-cost-resources-1525-20261221.md) | WB-COST-1·EL-COST-1. `prepare-assets.js` 수집/공개 사본/일반 파일 우선 로더/두 배포 경로까지 같은 TYPE cost를 사용 | DN-COST-1. 일반 TYPE의 빌드/배포 복사·우선 읽기·표시/차감 일치. 별도 C#/C++ 가격 표를 만들지 않음 |
| 1503~1504 스커미시 시작 후보: [두 번째 후보 판정](exe/cpp-skirmish-island-1504-20261221.md) | WB-SKM-01/WV-3. 공유 후보의 `sh3_n_2`·`tnron51` 각4번을 실제 생성/지면/이동으로 판정하고 필요한 수정·양쪽 검사 | DN2.320에서 이미 제외한 범위. DN-AUDIT에서 후보 유지/공유 자료 변화 여부만 확인하고 재구현하지 않음 |
| 공통1506~1508 독일어 종료2건·한국어 LAN27·Knowledge 메뉴: [독일어](language-german-quit-1506-20261221.md)·[LAN](language-korean-lan-1507-20261221.md)·[메뉴](language-knowledge-menu-1508-20261221.md) | 공통/웹 공개 사본은 이미 반영된 근거 유지(WB-L13-04 완료). 다음 자산 재생성·Electron 패키지에도 값이 보존되는지 확인. 번역을 다시 만들지 않음 | DN-OPTTR-1·DN-LANG-2·DN-ZIP-01. 공통 표를 제품에 복사하고 실제 독일어 종료/한국어 LAN/우클릭 메뉴까지 소비되는지 확인 |
| 1500·1519 메타 좌우 태그/재부착: [실제 두 창](testing/cpp-meta-info-1519-20261221.md) | 웹①. EL 재부착 소비는 E2779 반영 판정 유지, CPP 성공으로 EL 실제 창·EV-1/EV-5를 닫지 않음 | DN-CP1500-1. 좌/우 태그·UI 어댑터의 재부착 사건 소비, 원문 함수 반환은 유지. 두 참가자 옵션87바이트·정렬·제외 동기화 |
| 1512 메타 번개 부모: [복원](exe/cpp-meta-thunder-1512-20261221.md) | EL-CP1512-1. 메타 참가자+0xb8의 실제 Form 수명 연결, 웹 기존 경로 보존 | DN-CP1512-1. 미복원 예외/현재 참가자 조회 대조·메타 실제 실행 |
| 1514 건설 Form 생성 전 예외: [소유권/반납](testing/cpp-construction-cleanup-1514-20261221.md) | WB/EL-CP1514-1. 같은 Host/Kernel의 미부착 객체만 반납, 원래 예외·슬롯/표시/부모 체인 보존 | DN-CP1514-1. Form0 객체에 일반 Kill을 호출하는 catch를 같은 실제 소유권/반납 계약으로 대조 |
| 1518 준비 Core 대여/NB12: [판정](testing/cpp-native-core-1518-20261221.md) | 웹①·EL-CP1518-1/EL-10-02. phase29/33의 NULL·Active0·known0·owner0/1 허용을 실제 Native 적재에 연결 | 기존 DN 판정은 같은 잘못된 Player1 고정 검사가 없어 수정 대상 없음. NULL 보존을 유지하고 DN-MP-10/DN-V4 자체 실행으로 검증 |
| 1520 애시드 회전·1521~1522 Drop SP: [삭제 억제 전파](testing/cpp-lan-carrier-1522-20261221.md) | EL-10-03~05. CPP NB15/16의 로컬 TCP 미재현을 EL 완료로 세지 않음. Drop의+22 억제를 자기 통신에 보존·원격 가상 삭제 전에 복원. CPP 호환 경로는0x2e flags WORD0x4000 의미 준수 | DN-CP1522-1/DN-V4. 억제 무지급/정상 반납200SP·소유자/부모 죽음·비Content/CD 비적용과 실제 양쪽 SP 확인 |
| 1524 관측·1526~1528 Native 복구/시작/활동: [최종 판정](testing/cpp-native-begin-1528-20261221.md)·[조회](testing/cpp-fort-inspection-1527-20261221.md) | EL-10-06을 EL-CP1526-1·1527-1·1528-1로 나눠 소비. 아래 완료 조건 참고 | 기존 DN-CP1526-1·DN-CP1528-1과 DN-MP-08에서 소비. phase14만으로 시작 완료/복구 파일 게시 허용을 판단하지 않음 |
| 1529 BYTE HP 상위 잔존: [왕복/표시](testing/cpp-lan-hp-1529-20261221.md) | WB/EL-CP1529-1 공유 수신 수정·관련 검사, 원격 자연 교전은 EL-10-07/사용자 확인과 구별 | DN-CP1529-1. 최대5000/HP0·255와 WORD256·최대값 생략·signed WORD·표시 경계. 실제 BYTE 읽기 성공 뒤에만 상위BYTE0 |

**단가 완료 경계:** 공통 [sunArcher.type](../assets/game-data/d/sunArcher.type) cost200·[sunBlocker.type](../assets/game-data/d/sunBlocker.type) cost300을 같은 원천으로 사용한다. 플레이어 자금199/200/201과299/300/301에서 부족 시 무생산/무차감, 충분 시 실제 생산·정확 차감과 다른 유닛 가격 보존을 확인한다. CPP1525·1546의 개발/배포 확인을 WB/EL/DN 실행 결과로 대신하지 않는다. AI 비용 실증·부족 자금 생산 조사는 기존 별도 진행 지시 전 보류를 유지한다.

**복구/시작 완료 경계:** ① 시작 타이머 완료 전 불완전 체크포인트 게시 차단·기존 Fort/비영 통계 보존, ② 안내 Inspect는 독립 출력·실제 재접속 Apply만 현재 Fort 수정, ③ 현재 Player 접속 비트/Registry/Source로 Ready·Begin·64h 활동 방송. Begin DWORD는 소비 후0이므로 영구 완료 표식으로 쓰지 않는다. 정상 양쪽 시작·heartbeat·현재/체크포인트/디스크/재읽기 일치와 Fort1/2 부분 적재 중 호스트 상실의 통계 보존을 자기 제품으로 확인한다. 기존 패킷/저장 형식을 유지하며 새 ID 중도 참가는 추가하지 않는다.

<a id="tests"></a>

## CP1530~1544 검사 교정의 소비 방법

이 범위는 **새 게임 규칙이 아니다.** CPP에서 잘못된 장치/옛 기대를 교정한 근거를 각 판본 검사 및 실제 결선의 대조 자료로 쓴다. C++ 전용 PID·주소·오류 문구를 그대로 이식하거나 검사를 약화해 통과시키지 않는다. 이미 충족한 계약은 해당 판본의 근거를 남기면 된다.

| CPP 범위·근거 | 다음 검사/결선 대조 |
| --- | --- |
| 1530~1532 [Session 소유권](testing/cpp-session-regression-1530-20261221.md)·[Guide Source](testing/cpp-guide-source-1531-20261221.md)·[실제 입력](testing/cpp-session-inputs-1532-20261221.md) | 같은 Template/직렬화 owner·실제 Source/World 수명, 현재 Host 자식만 정리·외부 Kernel/PID 보존, 실제 Player 이름/Tell·원시 저장 준비. 가짜 owner/null pin/미연결 후크의 무동작 성공 금지 |
| 1533~1535 [표시/생산](testing/cpp-draw-expectations-1533-20261221.md)·[저장 입력](testing/cpp-saved-inputs-1534-20261221.md)·[전진 공략](testing/cpp-forward-plan-1535-20261221.md) | 독립 원문 대상색·생산 타이머/프레임 설정·올바른 raw saved 객체·실제 송신 관측·공간 접점/공급 준비. 게임 공격/이동/생산 규칙을 검사에 맞춰 바꾸지 않음 |
| 1536~1538 [Pop 송신](testing/cpp-pop-transmission-1536-20261221.md)·[건설 순차 쓰기](testing/cpp-construction-contracts-1537-20261221.md)·[나머지4건](testing/cpp-pop-remainder-1538-20261221.md) | PATCH 송신/클라이언트 SID·CD 차이, Form 생성자 메타데이터·실제 삭제/지연 FIFO, 순차21/29/30바이트 prefix 효과·부모0 계약·같은 PID의 현재 실제 Process 클래스. 원문 fixture/부분 효과 보존 |
| 1539~1542 [로그인 전 게이트](testing/cpp-kernel-gate-1539-20261221.md)·[공유 수명](testing/cpp-session-owner-1540-20261221.md)·[패킷](testing/cpp-packet-contracts-1541-20261221.md)·[장기 장부](testing/cpp-storage-contracts-1542-20261221.md) | 현재 데모 게이트 연결 시점, 동일 Template owner, simulconnect/실제 Begin·Ready bytes, mutable와 고정 방향전용 observer의 수신/송신 차이, prepared 장기 장부/현재 Player getter 재사용. 전체 게임을 demo로 바꾸거나 장부를 매번 초기화하지 않음 |
| 1543~1544 [경계4건](testing/cpp-regression-boundaries-1543-20261221.md)·[UI3건](testing/cpp-ui-contracts-1544-20261221.md) | 실제 Form 입력·Pop 송신·recorder 거부·현재 Core 가상 분기, 이미 구현된 CPP1335 마나25/별칭·NB08 전체 목록·Present의 카메라 표식 소비. 일반 화면/메뉴는 대응 구현을 확인하고 각 판본의 HTML 목록 경로는 별도 판정 |

마나는 보호 CD25레코드·앞8그림/헤더·투명도, 별칭8→4/9→5/10→6/11→7/17→9를 대조한다. NB08 제품 모드는 전체 링크·꼬리·끝NUL, 원문 모드는 독립 fixture 계약을 유지한다. Draw 뒤 카메라 표식은 남고 Present에서 소비된다. DN2.338·WB의 기존 보충/별칭 구현 여부를 먼저 확인하며, 이 세 가지를 CP1544의 신규 제품 기능으로 중복 구현하지 않는다.

<a id="finish"></a>

## 판본별 마감과 유지할 경계

1. 다음 착수에서 이 목록과 각 판본 인계를 읽고 기존 작업 ID별 적용/불필요/차이/미검증을 기록한다. WB/EL-CP1546-1~3·DN-CP1546-1~3은 아래 연결된 인계의 대조·검증 단위이며, 기존 기능 항목과 같은 실행으로 함께 닫는다. [WB/EL](../LEFT_JOBS.webpj.md#cpp-recent-1546)·[DN](../LEFT_JOBS.dotnetpj.md#cpp-recent-1546)
2. WB/EL 공유 소스는 두 판본의 관련 검사·lint·번들·대응표/공유 경계를 모두 통과시키고 웹 추적 번들을 같은 커밋에 포함한다. Electron 전용 파일/Node API를 웹 배포에 넣지 않는다. DN은 실제 Core/Client/Assets 관련 검사를 고르고 정기 전체 시점 확인 규칙을 유지한다. 문서 등록만으로 각 판본의 최근 전체 검사 결과/차수를 올리지 않는다.
3. 각 판본의 새 배포본에서 생산 경계·언어·해당 실제 진입을 확인한다. EL은 내장 서버/자기 통신, DN은 동봉한 CPP11.01 R.exe의 출처/해시를 기록한다. CPP Netstorm.exe로 DN/EL 자체 실행 파일을 대체하지 않는다. CPP 0x2e 확장과 BYTE HP 수정은 서로 다른 변경이므로 별도 검증한다.
4. 모든 실제 게임은 격리 사용자 루트를 쓴다. 포획/희생·특정 적 공격·승리는 캠페인1-1~1-5/스커미시 아군 AI 범위만 허용하며 그 외 자연 플레이·물리 환경은 사용자 확인으로 둔다. Electron 편집기의 유닛·다리 실제 배치 시험도 기존 사용자 확인/실행 제외를 유지한다. CPP에서 NB15/16을 현행 미재현으로 판정한 것과 NB34 자연 교전 원증상이 남은 사실도 유지한다.
5. D1/D8/D11·AI 생산 조사·DN 모딩/DLSS 등 기존 보류를 이 문서로 해제하지 않는다. 비교 원시/이미지/ZIP은 Git 제외 로컬 경로에 보존하고 설명·결과 JSON만 커밋한다. 기존 대용량 자료는 삭제하지 않으며 index/미푸시 이력의100MB 초과 blob을 확인한다. 원본·기존 fixture 보호, 단위 인계/커밋·push 금지를 유지한다.
