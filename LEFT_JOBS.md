# LEFT_JOBS — cpppj 현행 상태와 남은 작업

**CP1547 완료(2026-12-23): 다중 어댑터의 자기 서버 로그인 정지를 루프백으로 수정했다. 실제 launch·prestarted 두 경로 메타33/종료0·재링크 집중9/9. 보호2816불변·AGENTS만 사용자 커밋4d40ffaef 변경(재열람). 다음1548은 CP-UDPREUSE-4 검색 창이다. 새 LAN·번역·배포 제보는 계속 진행하며 기존1546 마감은 당시 범위다. [근거](docs/testing/cpp-local-self-connect-1547-20261223.md).**

**제품1547 / 11.01 · 문서 정리1482(17차, 2026-12-20) · 다음 새 CPP 단위1548(CP-UDPREUSE-4) · 현재/마지막 디컴파일 PC HJOW-Athlon(원문 변경·재디컴파일 없음).** **2026-12-21 당시1546 허용 자동 작업 마감: 기본 CTest5,494/5,494·실패0, 최신 ZIP2,139항목 전수·실제 게임8/8 종료0. 사용자 보류·직접 확인만 남으며 이를 완료로 표시하지 않는다.** 종전 요구 기준의 10.78 대상1~15차 구현은 마감했으며 CP-DIFF 구현·허용 범위 검증은1493 완료했다. **중단된1514의 생성 실패 정리와 주 검사 중단2건을 마감했다. 1514 당시 전체5,484사례는 끝까지 실행됐고 77사례·237체크 실패를 기록했다(현재 전체 재집계 아님)([CP-REG](#cp-reg)). 유닛 비용의 플레이어 검증은 완료했고 AI 판정은 별도 지시를 기다린다. 1545 현재 기본 CTest 전체5,494/5,494·0실패체크·종료0, 최초77실패 이름 모두 마감. 최종 배포 ZIP도1546에서 당시 범위를 마감했다. 2026-12-23 새 제보는1547부터 재개한다.** 1515에서 검사 계약2건을 교정하고 건설 소유권657/657 통과를 확인했다(제품 변경 없음, 전체 재집계 아님). 1518에서 메타→전투의 준비 Core 검사 오류를 교정했고, 채팅 없음/입력 중 시작 모두 실제 양쪽 전투14·정상 종료를 확인했다. NB12는 이 로컬 TCP 조건에서 현행 미재현으로 판정했다. 1519에서 메타 정보창 재부착 순환 종료를 고쳤고 두 창의 좌우 옵션·정렬·제외 추가/제거를 완료했다. 1520에서 원격 애시드 바리케이드 회전을 두 무작위 섬에서 확인해 NB15도 현행 미재현으로 판정했다(제품1519 유지). 1521에서 실제 벌프 Pickup의 양쪽 Form 일치를 확인했으나 Drop 때 원격 SP가200씩 늘어나는 불일치를 재현했다. 1522에서 지급 억제를 삭제 플래그에 보존하도록 수정해 실제 두 번 Drop 뒤 양쪽1600SP 유지·집중659/659·정상 종료0을 확인했다. 1523에서 미푸시6커밋을 취소·합쳐 다시 커밋하고 근거 ZIP6개를 로컬 extracted로 옮겼다(내용 불변·Git 제외). 1524에서 실제 Fort1/2 적재·Begin0 구간의 호스트 상실과 기본 Fort 보존을 관측했다. 승/패/랭크는0이라 비영 통계 Fort 재검증이 남는다. 1525는 사용자 지정 단가 커밋 재검토로 불필요한 ProductUnitCosts.h를 제거하고 기존 TYPE cost 리소스로 이관했다. 새 ZIP2,139항목·개발/배포 생산 경계12회가 통과했다. 1526에서 비영 통계의 부분 적재 상실 뒤 재실행0을 재현하고 시작 완료 전 복구 게시를 차단했다. 새 프로필의 양쪽 상실·재읽기와 집중209/209는 통과했다. 정상 시작 대조는 호스트만 저장됐고 상대는 미관측이라 전체 실패다. 1527에서 복구 안내 조회를 독립 출력으로 분리해 기존 두 프로필의 현재 통계 보존·원본 복구 파일 불변·집중193/193을 확인했다. 1528에서 Native Ready/Begin/활동 방송을 현재 연결 표로 연결해 양쪽 시작·heartbeat·저장/재읽기와 부분 적재 상실 보존을 확인했다. CP-MPBUG-4/NB30 선행을 마감했고 다음은 CP-MPBUG-5/NB34 원격 HP다. 로그인 집중의 기존2사례·4체크 실패는 CP-REG-7에 남긴다. 1529에서 압축 BYTE HP의 상위 바이트 잔존(5000 최대에서0→4864/255→5119)을 재현·수정했다. 새 HP2/2·표시5/5·실제 두 TCP 건설/유지·네 게임 종료0이며, 훨리베이스의 자연 교전 원증상은 사용자 확인으로 남긴다. 기존 건설3사례/23체크는 CP-REG-3에 유지하고 다음 자동 작업은 CP-REG-2/3/7이다. 1530은 제품1529를 유지하며 공유 Session 검사의 Template/실제 Runtime 소유자·현재 Host 자식·외부 PID 반납을 교정했다. CP-REG-2의7사례가 통과했고 남은20사례는 두 공식 집중(332/318사례)에서 각각149체크로 실패한다. 개별 비정상 종료도 제거했으며 다음은 Guide 실제 Source5사례다. 1531에서 Guide 검사의 실제 Source/전체 World owner와 미션 사이 종료 통지 소비를 연결해5사례를 마감했다. CP-REG-2는27중12마감·15남음이며 두 집중 전체는 각각15실패/144체크다. 제품1529 유지, 다음은 CP-REG-2c다. 1532에서 실제 Player 이름/Tell과 원시 저장 준비 부품의 검사 입력2건을 교정했다. CP-REG-2는27중14마감·13남음이며 두 집중 전체는 각각13실패/142체크다(제품1529 유지). 1533에서 원본 대상색 변환의 옛 소스색 기대와 생산 타이머 설정 장치를 교정해10사례를 마감했다. 독립 기대는 동결 원문104표면과 일치했고 저수준46/46·두 전체333/319의 각각3실패/3체크를 확인했다. CP-REG-2는27중24마감·3남음(제품1529 유지)이다. 1534에서 다이스·윈드 타워의 원시 저장 입력/실제 로컬 전송2사례를 마감했다. 두 전체333/319는 각각전진 배치1실패/1체크이며 CP-REG-2는27중26마감·1남음(제품1529 유지)이다. 1535에서 전진 공략 검사의 실제 연결 공간과 추가 공급을 준비해 신전HP5000→0/flags3을 재현했다. 제품1529 유지·임시 진단 제거 후 월드333/Guide319 전체 실패0, CP-REG-2 최초27사례를 모두 마감했다. 다음은 CP-REG-3/7이다. 1536에서 Pop 송신 장치를 연결해 사제9·프레임1·다이스1의 기존 단언까지 통과했다. 제품1529 유지·현재 Pop 전체1182사례 중7실패/27체크이며 CP-REG-3은 최초19중12마감·7남음이다. 다음은 건설 데이터3사례다. 1537에서 건설 데이터의 순차 읽기/PID 대여/부모0 검사를 원문 계약으로 교정했다. 제품1529 유지·원격HP/건설18/18·Pop 전체1184중4실패/4체크이며 CP-REG-3은 최초19중15마감·4남음이다. 다음은 기타4사례다. 1538에서 Form 생성 메타데이터·Player 실제 삭제·선택 수신기 지연·CD 고정 TYPE 입력4건을 교정했다. 제품1529 유지·현재 Pop1184/1184·최초19이름 전부 통과로 CP-REG-3을 마감했으며 다음은 CP-REG-7이다. 1539에서 주 검사31건의 현행 실패를 재확인하고 로그인 전 현재 데모 게이트를 연결해 Kernel15건의 원래400프레임 검사를 통과했다. 제품1529 유지·CP-REG-7은15마감·16실패 유지이며 다음은 공유 Session 수명4건이다. 1540에서 공유 Session/선택 검사에 동일 Template owner를 결합해4건과 인접 실제 State정리1건이 통과했다. 제품1529 유지·CP-REG-7은19마감·12실패 유지이며 다음은 패킷3건이다. 1541에서 패킷3건의 옛 모드/observer 기대를 교정해 로그인19/19·서버2/2가 통과했다. 제품1529 유지·CP-REG-7은22마감·9실패 유지이며 다음은Storage2건이다. 1542에서 장기 장부/prepared·현재 Player getter의 옛 기대2건을 교정해 저장소20/20이 통과했다. 제품1529 유지·CP-REG-7은24마감·7실패 유지이며 다음은기타7건이다. 1543에서 Form 실제 입력·경로 송신 장치·커서 recorder·독립 Core 진단4건을 교정해 인접14/14가 통과했다. 제품1529 유지·CP-REG-7은28마감/3실패 유지이며 다음은 UI3건이다. 1544에서 UI 마나/별칭·NB08 목록·Present 기대3건을 교정해 최초31이름 전부·인접33/33이 통과했다. 제품1529 유지·CP-REG-7 마감, 다음1545는 기본 CTest 전체 재집계다. 1545에서 기본 CTest 전체5,494/5,494·실패0·등록/완료 전이름 순서 일치를 확인했다. 최초77실패 이름 전부 통과·제품1529 유지, 다음1546은 최종 ZIP이다. 1546에서1529와 동일 게임 소스를 재빌드해 ZIP2,139 전수/실행 뒤 설치 불변·생산6+동봉MOD2/종료0을 확인했다. 제품1546/11.01·현재 허용 자동 작업 마감, 보류/사용자 확인만 남고 다음 번호1547은 추가 지시 때 사용한다. 기존 잔여는 [0.1 작업 순서](#next-cp)와 보류 결정([0.2](#decisions))·사용자 직접 확인([0.3](#user-checks))을 따른다.

현재 상태·남은 작업·유효한 규칙만 유지한다. 정리 직전 원문 전체는 [1481 보관본](LEFT_JOBS.old.md#archive-20261220-through-1481)에, 그 앞 정리의 원문과 보관본 목록은 [7절](#refs)에 있다. 단위별 구현·검증은 각 근거 문서를 따른다. [dotnetpj](LEFT_JOBS.dotnetpj.md)·[webpj·elecpj](LEFT_JOBS.webpj.md)는 각 인계 문서가 기준이다.

**WB/EL/DN 후속 인계 등록(2026-12-21 사용자 요청).** [CPP1483~1546 반영 목록](docs/cpp-recent-changes-handoff-20261221.md)을 작성하고 각 인계의 다음 착수/기존 기능 ID/검사·배포 완료 기준에 연결했다. 실제 이식은 WB/EL-CP1546-1~3·DN-CP1546-1~3 및 기존 항목에 미완료로 유지한다. 이번은 문서만 갱신했으며 CPP제품1546·다음CPP1547, WB E2816·DN2.353 제품/검사 차수와 기존 보류는 바꾸지 않았다.

**공통 소스 배포 도구 완료(2026-12-20).** 루트 `package-source.bat`와 `tools/package-source.ps1`로 저장 디렉토리를 입력받아 네 서브프로젝트·analyzeManager·자체 도구·문서·환경 구축/빌드 스크립트·빌드 에셋을 배치한다. 원본 설치/실행 바이너리·빌드 출력·캡처·의존성 캐시를 제외하고, CD 인트로 두 개만 `assets/game-data/MOVIE`로 이관한다. 빈 입력 취소·미리 보기·대상 보호·파일별 SHA-256 완료 장부를 제공한다. Windows PowerShell 5.1 집중105단언·실제 저장소 미리보기 통과(예상250,382파일·약35.5GiB, 전체 복사는 미실행). [사용법·제외 기준·검증·기존 원본 의존 작업의 한계](docs/source-distribution.md). 게임 소스·제품·다음 CPP 단위1483은 그대로다.

<a id="now"></a>

## 0. 현재 작업판

### 0.1 현재 위치와 재개 기준

**지난 정리(1469, 2026-12-15) 뒤 완료한 것.**

| 단위 | 내용 | 근거 |
| --- | --- | --- |
| 1470~1471 | LAN 운반체의 남은 세 이동 상태를 현재 권한에, 사제 정지·도착을 현재 전투·두 운반체 TYPE·미션 억제 상태에 연결(WB E2331~E2332 반영) | [1470](docs/exe/cpp-motion-current-authority-1470-20261215.md)·[1471](docs/exe/cpp-priest-current-modes-1471-20261215.md) |
| 1472 | 사용자 제보: 향상 모드의 시작 스플래시 즉시 출력·초기 로딩 그림 보완, 설치/사용자 폴더 이동 뒤 Edit 장부 오류 교정(DN·EL 반영) | [1472](docs/exe/cpp-startup-editor-fixes-1472-20261216.md) |
| 1473~1478 | 최종 승리 → 성공 안내 확인 → 전체 화면 엔딩 → 메인 메뉴([0.15](#final-campaign-ending)) | [1478](docs/exe/cpp-final-ending-1478-20261218.md) |
| 1479~1480 | 멀티플레이어 선택 화면 Cancel의 메인 메뉴 복귀([0.16](#multiplayer-cancel-return)) | [1480](docs/exe/cpp-multiplayer-cancel-1480-20261218.md) |
| 1481 | 전체 회귀 실행·실패 기록(수정 없음) → CP-REG-1~6으로 등록 | [1481](docs/testing/cpp-regression-20261218.md) |
| 1514 | 건설 표시의 Form 생성 전 실패 반납·검사 TYPE 교정, 연결 정리 검사의 가짜 토큰 복원. 집중20/20·주 검사5,484 전체 완료(77사례·237체크 실패) | [1514](docs/testing/cpp-construction-cleanup-1514-20261221.md) |
| 1515 | 벌룬 일반 사건의 현재 Carrier 부모 계약·룬 Pop 송신 관측 교정, 건설 소유권 집중657/657 통과(제품 변경 없음) | [1515](docs/testing/cpp-regression-expectations-1515-20261221.md) |
| 1516 | 실제 R 메타맵·두 참가자 전투 방의 활성 채팅 입력 확보. 전투 시작/준비 승인 미완료, NB12 미판정 유지 | [1516](docs/testing/cpp-native-typing-1516-20261221.md) |
| 1517 | 메타 준비/Start 경계 읽기 보고·동일 PC 접속 포트 교정. 실제 양쪽 State7 진입 뒤 Core 선택 오류, 메뉴256/256 | [1517](docs/testing/cpp-native-ready-1517-20261221.md) |
| 1518 | 메타 전투의 NULL Core 대여 검사 교정·NB12 로컬 TCP 현행 미재현. 집중45/45·입력 정리·양쪽 전투14/종료0 | [1518](docs/testing/cpp-native-core-1518-20261221.md) |
| 1519 | 메타 정보창 재부착 명령 소비·좌우 옵션/정렬/제외 두 창 확인·CP-NSINFO-1 완료. 집중256/256·양쪽 종료0 | [1519](docs/testing/cpp-meta-info-1519-20261221.md) |
| 1520 | 실제 기술/생산/에너지를 준비한 두 TCP 실행에서 양쪽 두 애시드 바리케이드 회전·정상 종료0. CP-MPBUG-2/NB15 현행 미재현 | [1520](docs/testing/cpp-lan-acid-1520-20261221.md) |
| 1521 | 실제 수량/운반물 읽기 보고·벌프 채집/Pickup/Drop. NB16 현행 미재현, Drop 원격 SP200씩 증가 재현·미수정. 집중256/256 | [1521](docs/testing/cpp-lan-carrier-1521-20261221.md) |
| 1522 | Drop의 서버 지급 억제를 원격 삭제에 보존·실제 TCP Drop/Pickup 왕복 SP1600 일치. 집중659/659·정상 종료0·CP-MPBUG-3 완료 | [1522](docs/testing/cpp-lan-carrier-1522-20261221.md) |
| 1523 | 미푸시6커밋 재구성·근거 ZIP6개 로컬 이관/Git 제외·바이트 해시 보존·푸시 대상100MB 초과 없음 | [1523](docs/testing/cpp-git-evidence-relocation-1523-20261221.md) |
| 1524 | 읽기 전용 적재 개수·실제 R 준비 뒤 Fort1/2/Begin0 호스트 종료·기본 Fort 보존, NB30 비영 통계는 미판정. 메뉴256/256 | [1524](docs/testing/cpp-native-early-host-1524-20261221.md) |
| 1525 | 사용자 단가 커밋 재검토·전용 C++ 헤더 제거·기존 TYPE cost 리소스/배포에 이관. 개발/ZIP 생산 경계12회·2,139항목 검증 완료 | [1525](docs/testing/cpp-unit-cost-resources-1525-20261221.md) |
| 1526 | 비영 Fort 통계0 재현·시작 완료 전 복구 게시 차단·새 프로필 상실/재읽기 통과. 집중209/209, 정상 시작 대조는 상대 미관측으로 실패·후속4b 남음 | [1526](docs/testing/cpp-native-fort-stats-1526-20261221.md) |
| 1527 | 복구 안내 Inspect와 실제 Apply 분리·이전 통계0 프로필 두 실행의 현재 Core/복구 파일 보존·집중193/193. 상대 정상 시작은4c로 계속 미결 | [1527](docs/testing/cpp-fort-inspection-1527-20261221.md) |
| 1528 | Native Ready/Begin/활동 방송의 현재 연결 표 적용·양쪽 시작/heartbeat/저장/재읽기·부분 상실 통계 보존. CP-MPBUG-4 완료, 원문7/7·인접193/193·기존 로그인2실패 유지 | [1528](docs/testing/cpp-native-begin-1528-20261221.md) |
| 1529 | 원본에도 있는 압축 BYTE HP 상위 바이트 잔존 수정·30왕복/표시 통과·실제 두 TCP 훨리베이스 건설/유지. 교전 원증상은 사용자 확인, 기존 건설3실패 유지 | [1529](docs/testing/cpp-lan-hp-1529-20261221.md) |
| 1530 | 제품1529 유지·공유 Session 검사 소유자/반납 계약7사례 교정·개별 비정상 종료 제거. 월드332/Guide318은 각각20실패/149체크 유지 | [1530](docs/testing/cpp-session-regression-1530-20261221.md) |
| 1531 | 제품1529 유지·Guide 실제 Source/World 수명 검사5사례 교정. 월드332/Guide318 각각15실패/144체크, 기존27중12마감 | [1531](docs/testing/cpp-guide-source-1531-20261221.md) |
| 1532 | 제품1529 유지·운반체 안내/건설 이동의 실제 검사 입력2사례 교정. 월드332/Guide318 각각13실패/142체크, 기존27중14마감 | [1532](docs/testing/cpp-session-inputs-1532-20261221.md) |
| 1533 | 제품1529 유지·원본 대상색 기대/생산 설정 교정10사례. 새 기대1사례는 원문104표면 일치·저수준46/46, 월드333/Guide319 각각3실패/3체크 | [1533](docs/testing/cpp-draw-expectations-1533-20261221.md) |
| 1534 | 제품1529 유지·다이스 원시 객체/윈드 타워 준비142·실제 전송 입력2사례 교정. 월드333/Guide319 각각전진 배치1실패/1체크 | [1534](docs/testing/cpp-saved-inputs-1534-20261221.md) |
| 1535 | 제품1529 유지·전진 수동 전술의 연결 공간/공급 준비 교정·신전 자연 파괴. 월드333/Guide319 전체 실패0·CP-REG-2 최초27사례 마감 | [1535](docs/testing/cpp-forward-plan-1535-20261221.md) |
| 1536 | Pop 송신 경계 관측 연결·사제9/프레임1/다이스1 마감·전체1182사례 중7실패/27체크·제품1529 유지 | [1536](docs/testing/cpp-pop-transmission-1536-20261221.md) |
| 1537 | 건설 데이터3건의 순차 읽기/PID/부모0 검사 교정·18/18·Pop1184중4실패/4체크·제품1529 유지 | [1537](docs/testing/cpp-construction-contracts-1537-20261221.md) |
| 1538 | Pop 잔여4건 교정·전체1184/1184·CP-REG-3 최초19사례 마감·제품1529 유지 | [1538](docs/testing/cpp-pop-remainder-1538-20261221.md) |
| 1539 | CP-REG-7 현행31실패 재확인·현재 게이트 연결 순서 교정·Kernel15건400프레임 통과·16남음·제품1529 유지 | [1539](docs/testing/cpp-kernel-gate-1539-20261221.md) |
| 1540 | 공유 Session/선택 검사의 동일 Template owner 결합·4건/인접1건 통과·CP-REG-7은19마감/12남음·제품1529 유지 | [1540](docs/testing/cpp-session-owner-1540-20261221.md) |
| 1541 | 로그인 모드/mutable observer3건 교정·로그인19/19·서버2/2·CP-REG-7은22마감/9남음·제품1529 유지 | [1541](docs/testing/cpp-packet-contracts-1541-20261221.md) |
| 1542 | 장기 장부/prepared/Player getter2건 교정·저장소20/20·CP-REG-7은24마감/7남음·제품1529 유지 | [1542](docs/testing/cpp-storage-contracts-1542-20261221.md) |
| 1543 | Form/경로/커서/Core 경계4건 교정·인접14/14·CP-REG-7은28마감/3남음·제품1529 유지 | [1543](docs/testing/cpp-regression-boundaries-1543-20261221.md) |
| 1544 | UI 마나/목록/Present3건 교정·최초31이름 전부/인접33통과·CP-REG-7 마감·제품1529 유지 | [1544](docs/testing/cpp-ui-contracts-1544-20261221.md) |
| 1545 | 기본 CTest 전체5,494/5,494·0실패체크·등록/완료 이름 순서 일치·기존77이름 모두 마감 | [1545](docs/testing/cpp-regression-final-1545-20261221.md) |
| 1546 | 동일 게임 소스 재빌드·최종 ZIP2,139 전수/실행 뒤 설치 불변·생산6+MOD2/종료0·허용 자동 작업 마감 | [1546](docs/testing/cpp-final-package-1546-20261221.md) |

<a id="next-cp"></a>

**2026-12-23 재개 순서.** CP-UDPREUSE-3 로그인 → CP-UDPREUSE-4 검색 창 → CP-METARING-1 종료 경합 → 2.2a의 전투 옵션/결과·배포 프로필·번역/표시 → 관련 회귀와 최종 배포. D1/D8/D11·AI 자금 조사 별도 보류와 사용자 직접 확인은 유지한다.

**작업 순서(2026-12-21 사용자 추가 요청 반영).** 아래 항목을 다음 작업으로 먼저 진행하고, 그 뒤 기존 1~6번 순서를 잇는다. 실제 게임 실행이 필요한 검증은 AGENTS.md 예외 호스트(HJOW-Athlon 등)에서 확인 없이 진행하되 `NETSTORM_USER_DATA`를 격리한다([6절](#rules-ops) 12번).

- [x] **CP-DIFF-1~3 최신 난이도 체계 적용.** 5단계 수치·숨김/해금·저장/초기화와 다른 세 판본의 호환 계약을 반영한다. 완료 기준과 세부 순서는 [0.17](#difficulty-system-change).
- [x] **CP-FONT-1 한국어·일본어 글꼴의 weight를 일반으로 변경.** D8의 나머지 보류와 구별해 진행한다. 완료 기준은 [0.18](#font-weight-normal).
- [ ] **CP-COST-1 특정 유닛의 생산 비용 변경(추가 요청 5번).** Sun disc Thrower 300 → 200 SP, Stone Tower 400 → 300 SP. 네 판본 공통 요구와 완료 기준은 [0.19](#unit-production-cost-change).
- [x] **CP-COST-RESOURCE-1 단가 관리 원천 재검토(2026-12-21 사용자 요청,1525).** a4aca4317의 전용 헤더는 불필요해 제거했다. 기존 클론 TYPE의 cost와 일반 파일 우선 VFS를 사용하고 다른 유닛도 같은 리소스로 관리한다. 개발/압축 해제본 생산 경계12회·ZIP2,139 전수·관련 검사를 통과했다. [근거](docs/testing/cpp-unit-cost-resources-1525-20261221.md)
- [ ] **CP-AIPROD-1~2 적 AI의 스톰파워 부족 생산 조사·차단.** 사용자의 별도 진행 지시 전까지 문서 등록 상태를 유지한다. [0.20](#ai-production-funds)
- [x] **CP-METATHUNDER-1 메타맵 번개 발생 시 종료 수정(1512).** 원본대로 현재 참가자 객체를 조회한다. 집중 71/71 및 로컬 메타 창의 실제 번개 효과·정상 종료를 확인했다. [근거](docs/exe/cpp-meta-thunder-1512-20261221.md)

1. **멀티 버그 선행 판정 [CP-MPBUG-1~5](#mp-bugs).** elecpj EL-10-02~07의 착수 조건이다. 완료 기준: 항목마다 재현/미재현 판정 기록, 재현되면 수정·집중 검사. 1529까지1~4는 마감했고5의 허용 건설/수치 경로를 확인·부분 수정했다. 자연 LAN 교전/원격 HP 막대는 사용자 확인으로 남기고 다음 자동 작업은3번 회귀 실패 판정이다.
2. **메타 정보창 좌우 태그 [CP-NSINFO-1](#cp-nsinfo).** 1519 완료: 실제 두 창의 좌우 옵션·정렬·제외 추가/제거·정상 종료 확인.
3. **회귀 실패 판정 [CP-REG-1~8](#cp-reg) 완료1545.** 기존77사례 교정·판정과 현행 기본 CTest 전체5,494/5,494·0실패체크를 확인했다. 관련 집중 월드333/Guide319/Pop1184 통과는 각 단위 기록을 따른다. 선택형/GUI 전체의 새 전수 확인은 아니다.
4. **스커미시 시작 섬 후보 2건 [CP-SKM-1](#cp-skm).** 1504 완료.
5. **공통 번역 자료 [CP-LANG-6~8](#cp-lang-6) 완료1506~1508.** 독일어2건·한국어LAN27문구·우클릭 Knowledge 한 행을 공통 자료/공개 사본에 반영하고 허용 실행을 확인했다. DN 자체 화면 검증은 해당 인계의 별도 범위다.
6. **최종 배포 ZIP [CP-ZIP-1](#cp-zip) 완료1546.** 최신 재빌드·2,139항목 전수/압축 해제·실행 뒤 설치 불변·생산 경계6회/동봉MOD2개·정상 종료0을 확인했다. **현재 허용 자동 작업은 모두 마감했다.** 보류/정보 대기/0.3 직접 확인은 유지하며 추가 지시 때1547부터 재개한다.

| 구분 | 현재 기준 / 다음 행동 |
| --- | --- |
| 제품·배포 | **제품1546/11.01**: 게임 소스는1529와 동일하며 현재 의존성으로 재빌드했다([0.5](#baseline-values) 해시). 싱글31·데모3·Edit/시나리오·스커미시·LAN/Outpost·6언어·출력/FSR·QuickJS·길게누르기·최종엔딩 포함. 최신 ZIP1546은2,139항목 전수/실행 뒤 설치 불변·생산 경계6회+동봉 MOD2개 종료0. [1546](docs/testing/cpp-final-package-1546-20261221.md) |
| LAN | 상대 봇·재접속·서버 인수·추가 건설·기존 ID 복구1364~1380을 마쳤다. **D9: 원본대로 전투 중 새 ID 참가를 추가하지 않는다.** elecpj·dotnetpj의 LAN은 이 구현을 분석 기준으로 삼고, dotnetpj 배포판은 cpppj Release의 `R.exe`(11.01)를 동봉한다. [봇 안내](docs/testing/cpp-lan-opponent-guide.md)·[공통 LAN 확장](docs/netstorm-common-mod-lan-v1-20261130.md) |
| 관문·회귀 | 기존 M8/일본어 관문은 당시 범위의 기록. 1481/1514 기존 실패를 판정·교정했고1545 현행 기본 CTest5,494/5,494·0실패체크·종료0/별도 분리 전체 같은 결과다. [CP-REG](#cp-reg)·[최종 배포](#cp-zip) |
| WB | 고정 기준선1,160행·대상1,007단위(port275/session732)·partial/todo0·오류0. 미션31·데모·스커미시·6개 언어·진행 저장·최종 엔딩이 브라우저에서 동작한다. 5단계 난이도·생산 비용·적 AI 생산 자금 차단(E2817~E2854)과 CPP1546까지의 변경 판정·공유 반영(E2828~E2888)을 마쳤고, 2026-12-22 터치용 조각 회전 버튼(E2933, D11의 웹·Electron 적용)을 더했다. 정기 전체는 Node26 E2936 7,523/7,523(다음 차례까지 2단위)·Node22 E2926 7,516/7,516(주기 도래). **남음:** 공통 번역 웹 사본 재생성(WB-L13-06, DN 2.370이 공통표에 해상도 행을 더해 `check-assets` 실패)·웹 대응표 판정 필요9행(WB/EL-CP1546-5)·새 공개 자산 확인(WB/EL-CP1546-3)·DN 모딩 대조(DN 착수 뒤)·사용자 확인. [WB 인계](LEFT_JOBS.webpj.md#next-webpj)·[3.6](LEFT_JOBS.webpj.md#cpp-delta) |
| EL | 상위9/15. 개발 실행과 Windows·Linux x64 ZIP에서 싱글플레이·스커미시·Edit·내장 로컬 서버 LAN 전투/재접속·FSR·AA·로컬 MCP·최종 엔딩·멀티 취소 복귀가 동작한다. 현재 CPP 세 창의 같은 입력 LAN 시작 재생 8건이 세 역할의 상태까지 일치하고(E2895~E2924), 10차 멀티·Edit 버그 13건 판정을 마쳤으며(EL-10, E2931), 새 Windows x64 ZIP 확인(E2935)·두 실행본 LAN 확인 절차와 `options.cfg` LAN 키 연동(E2936)·WSL의 Linux x64 ZIP 재확인(E2938)을 끝냈다. 정기 전체는 Electron E2927 4,061/4,061(주기 도래). **남음:** 재접속 전체 복원(EL-9-80·81·85·11·86, 2026-12-22 사용자 요청으로 재생 도중 중단)·18차 향상된 에셋(EL-14, DN 묶음 뒤)·두 창 잔여와 메타 장면 관측·cpppj 교차 접속·두 PC/다른 GPU/ARM64/macOS·사용자 확인. [WB 인계](LEFT_JOBS.webpj.md#next-elecpj) |
| DN | **2.380(2026-12-22, 사용자 요청으로 중지).** 메뉴에서 캠페인·튜토리얼·데모·스커미시·Edit에 들어가 건설·생산·전투까지 진행할 수 있다. 2026-12-20 배포판 사용자 제보(옵션 메뉴 번역 누락·다리 건설 단축키 불능, [0.14](LEFT_JOBS.dotnetpj.md#user-reports-20261220))는 2.354에서 고쳤고, 2.370·2.377에서 새 배포 ZIP을 실제 시계·실제 OS 입력으로 cpppj 1546과 나란히 실행해 메인 메뉴 옵션·도움말 번역과 1-1의 다리 단축키를 확인했다(월드 객체 메뉴 일부·게임 중 옵션·스커미시/전투의 다리 키·C/Tab/U는 남음). 5단계 난이도·한일 일반 굵기·전체 감사·Vulkan/DirectX 12와 「그래픽 모드」 선택·생산 비용(2.355~2.371)과 CPP1546까지의 변경 판정(2.379)을 마쳤다. 로컬 멀티플레이는 일반 실행에서 두 참가자 전투 시작까지 되지만(2.380, 한 PC 시험은 임시 빌드) 로그인 안내 결함 DN-MP-13이 남았다. 자연 승리·완주 미확인, R4 2/8·R5 3/5. 마지막 정기 전체 회귀는 2.322이고 그 뒤 58단위가 밀려 있다. **다음:** DN-MP-13 → 정기 전체 회귀(시점은 사용자 확인) → 17·18차 [DN-UPTOOL·DN-ENH](LEFT_JOBS.dotnetpj.md#dotnet-asset-upscaling) → 제보 잔여·DN-ZIP·LAN 마감·나머지([순서](LEFT_JOBS.dotnetpj.md#autonomous-order)). 모딩·DLSS 4.5/FSR 3.1·AI 생산 자금 조사의 착수와 D-ENH 등 결정은 [사용자 목록](LEFT_JOBS.dotnetpj.md#user-needed). |
| 보류·사용자 확인 | CD10.72 실행 복원(D1)·한국어 선명도(D8)·조각 회전 대체(D11, cpppj 몫)는 보류다. 자연 완주·실물 LAN·물리 입력/다른 모니터·DPI/Windows11·ARM·탐색기 아이콘·출력 프레임 육안/청취·모국어 문장 교정은 [0.3](#user-checks)을 따른다. |
| 새 단위 | 자동 플레이는 [AI 검사 안내](docs/testing/cpp-autoplay-test-guide.md)를 먼저 읽고 [도구](tools/cpp_campaign_autoplay.py)를 쓴다. CP 검증을 DN/WB/EL 검증으로 세지 않는다. |

**AGENTS 변경.** 2026-12-01(`5920ad91b`~`309ffd034`) 요구는 반영했다. **2026-12-20~21 난이도 변경 `e1ddf5a36`·`e8294ff49`·`db28a249e`·`a5ddcd7b7`는 네 판본 작업으로 등록했으며 CPP 구현·허용 범위 검증을 1493에서 마쳤다([0.17](#difficulty-system-change)).** **cpppj에서 options.cfg·진행·fort/english·LAN 패킷 형식을 바꾸면 webpj([3.6](LEFT_JOBS.webpj.md#cpp-delta))와 elecpj([7절](LEFT_JOBS.webpj.md#elecpj))에도 영향을 기록하고, 공통 복원 결함을 고치면 DN·WB/EL 대응 파일의 반영 여부를 각 인계에 등록한다([6절](#rules-ops) 11번).**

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
- **DN/WB 필수 후속(2026-11-27).** 같은40단계 안내를 두 프로젝트에도 적용한다. WB는 E1386~E1389에서 완료했고(elecpj는 공유 소스로 포함) DN은 DN-TUT-1~3(1.791·2.153~2.193)과 화면비 48조합 실제 창 검사(2.332)를 마쳤고, 배포판 실행·전체화면·후반 완주 확인이 남았다. [공통 계약](docs/tutorial-objectives-porting-20261127.md)·[DN-TUT-1~4](LEFT_JOBS.dotnetpj.md#tutorial-objective-port)·[WB-TUT-1~4](LEFT_JOBS.webpj.md#tutorial-objective-port).

<a id="decisions"></a>

### 0.2 사용자 결정/정보 대기

별도 지시 전에는 아래 권고 범위를 유지한다.

| ID | 항목 | 현행 기준 / 필요한 결정 |
| --- | --- | --- |
| D1 | CD10.72 범위·CD 정책 | **CD판 실행 복원은 보류**. 재개 시 메뉴+튜토리얼 최소 범위부터 권고하며 세부 단위는 [CD-R1~R4](#cd1072-resume)다. 로컬 `CDDir`+표시 파일로 확인하며 CD 삽입 대기·온라인 검증은 복구하지 않는다. 언어 확장의 선행 작업인 CD 번역 자료 조사·재사용 계획은 이 보류와 구별한다([2.2](#language-expansion)). |
| D2 | 출력 프레임 기본/향상 | **2026-11-29 결정·네 판본 반영 완료.** 60/75/120 상한 선택을 없애고 기본(원본10.78의 대상별 출력·기본값)/향상(모든 동적 출력의 프레임 수2배·보간)으로 바꿨다. CP1390·배포1391, WB E1503·EL(기본만 사용·향상 잠금), DN 2.317(배포판 확인 남음). [공통 계약](#output-frame-quality) |
| D3 | 일본어·6개 언어 지원 | 일본어1362 AI 범위 완료를 유지한다. 독일어·프랑스어·스페인어는1392 원천 조사·1393 공통 자료/제품 구현·검증·배포1394 완료다(독일어 원본 번역 재사용, 프랑스어/스페인어 원본 시험 자료 거부). 모국어 교정·물리 IME는0.3 사용자 확인이다. [확장 근거](docs/language-expansion-20261129.md). |
| D4 | 알려진 버그12건 | NB28 설계 기준, NB01/06/13/14/19/21/25/26/27/32/33 재현 조건·올바른 동작이 필요하다. [건별 필요한 자료](docs/exe/cpp-known-bugs-status-20261111.md). |
| D5 | NB04·NB29 공식 | 현행 Even 구역 순서 섞기·6명 이후 인당 간헐천6개 증가 공식을 유지한다. 변경 목표가 주어질 때만 조정한다. |
| D6 | 스커미시 시작 섬 | 현행22개 모양 후보·사람 남쪽(소유자1)을 유지한다. 위치/모양 확장은 선택 사항이다. |
| D7 | QuickJS 모딩 | **CP-MOD-1~5 완료1396~1429, DN 단계 계획1430·제작 안내/배포1431 완료.** 공개 API/기존 입력 의미와 파일/네트워크/OS 비노출을 유지한다. DN의 이식 착수 시점은 사용자 지시를 기다린다. [모딩](#cpp-modding)·[한국어 안내](docs/modding/mod-development.ko.md)·[English](docs/modding/mod-development.en.md) |
| D8 | 한국어 글자 선명도(2026-11-23 기록, 일부 보류) | ① 전체화면 확대 방식: 현행 픽셀 중심 최근접 비정수 확대(`ScreenPresentation.cpp` `ScaleScreenPresentation`)를 유지할지, 정수 최근접 뒤 부드러운 축소(webpj `sharp`)나 8차 안티앨리어싱·FSR 경로와 묶을지. ② '고해상도 글자 층'(아래 0.7) 채택 여부와 글꼴(갈무리11 정수배 또는 Noto Sans KR 등 외곽선 글꼴; AGENTS.md 지정은 현재 갈무리11). ③ 한국어 큰 슬롯 배율을 webpj(제목 2배)와 맞출지. 이 세 가지는 결정 전 현행 유지. ①에는 DN의 전체화면 배율도 포함한다(DN은 정수 배율이라 1080p에서 1024×768이 1배, cpppj는 화면비 맞춤 — [DN 2.389](docs/dotnet-canon-2389-20261223.md)). **굵기는 2026-12-20 사용자 요청으로 한국어·일본어 모두 일반으로 확정했으며 CP-FONT-1·DN-FONT-1에서 적용한다([0.18](#font-weight-normal)).** |
| D9 | 진행 중 LAN의 새 ID 참가 | **1380 사용자 결정 완료(2026-11-27): 원본대로 유지, 새 ID 중도 참가 기능은 추가하지 않는다.** 기존 ID의 저장 복구는1375 완료이며 현재 작업 범위를 확장하지 않는다. |
| D10 | Git 제외 산출물 복원 | **해결(2026-12-03).** 새 체크아웃에 없던 디컴파일 `extracted/refined/`·Release EXE·ZIP·WB/EL/DN 산출물을 옛 위치 `I:\Workspace\git\NetstormReborn`에서 복사해 복원했고 2026-12-20에도 남아 있다. 같은 부재가 보이면 옛 위치 복사 또는 재디컴파일(`tools/ghidra/refine_all.ps1`)·재빌드로 먼저 확보한다. 복사 목록은 [1448 보관본](LEFT_JOBS.old.md#archive-20261206-through-1448) 0.2절. |
| D11 | 조각 회전 대체(2026-12-06 등록, **cpppj·dotnetpj는 보류**, webpj·elecpj는 2026-12-22 후보 R-A 회전 버튼으로 적용 E2933) | 길게 눌러 오른쪽 클릭([0.13](#long-press-right-click))에서 조각을 든 상태의 오른쪽 클릭 회전은 변환하지 않고 다른 대체 방안을 고안하기로 했다(사용자 지시). **같은 날 사용자 지시로 보류했다: 사용자가 나중에 결정해 알려 줄 때까지 방안을 고르거나 착수하지 않는다.** 후보 R-A 조각을 든 동안 회전 버튼 표시(권고)·R-B 집은 HUD 칸 다시 누르기·R-C 두 손가락 탭과, 터치에는 hover가 없어 미리보기를 목적지에 먼저 맞출 수 없다는 고려 사항은 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11)에 있다. 결정 통보 전에는 CP-LPRC-5·DN-LPRC-4·WB-LPRC-4에 착수하지 않는다. **2026-12-22: webpj·elecpj는 우측 하단 회전 버튼으로 결정·구현했다(WB E2933). cpppj·dotnetpj는 적용 지시가 없어 보류 그대로다.** |
| D12 | AI 수송 유닛의 에너지 없는 배치(2026-12-10 결정) | **에너지 검사를 추가한다 — 네 판본 완료.** 원본 `00415920`에는 검사가 없어 원본과 의도적으로 달라진다. cpppj1461·webpj/elecpj E1878~E1879·dotnetpj 2.293. 규칙은 [공통 계약 6절](docs/user-reports-sendall-ai-energy-20261210.md). |
| D13 | 사용자 실제 폴더 부수 효과(2026-12-12 등록, **2026-12-15 사용자 결정으로 정리 완료**) | 격리 없이 돈 시험이 `%USERPROFILE%\Saved Games\Netstorm`을 쓴 사고다. `options.cfg`는 게임 최초 실행 때 생기는 파일이라 남기지 않고 시험 부산물도 지웠다. 원인 시험의 격리 DN-ISO-1은 DN 2.195에서 끝났고 재발 방지는 [6절](#rules-ops) 12번이다. 2026-12-20 확인: 폴더에는 2026-12-18에 생긴 빈 `Server`·`logs` 폴더만 있다(파일 없음). 경위는 [1468 보관본](LEFT_JOBS.old.md#archive-20261215-through-1468). |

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
| 알려진 버그 | NB03/05/09/10/11/18/19/22/23 및 NB34의 실제 LAN 교전·원격 HP 막대/피해 후 회복, 그 밖의 실제 조작·장시간·MP·교전 확인. 건별 조건은 [현황표](docs/exe/cpp-known-bugs-status-20261111.md)를 따른다. |
| 난이도·스커미시 | AI 속도 체감·게임 중 변경 반영, 금지 유닛의 AI 적용·동맹/전투/승패·유닛 이름·MP 규칙 섬 배치 체감. |
| 화면·설치 | 1390 기본/향상의 원본 기준 출력·2배 보간 육안 품질/소리 동기·실제 주사율 확인([0.9](#output-frame-quality)), 실물4K/FSR(1384의1920·2560·3840 폭 네 화면비 출력 포함)·활성 전체화면·다른 모니터/DPI·앱 전환·청취, 실제 Program Files/UAC·CD·Windows11/ARM. |
| 초기 미션 진행 안내 | 1372의40단계 안내 구현·초기6미션 진입·실제 F4 단계 변경/F8/미션 전환·이탈은 확인했다. 튜토리얼 후반 포획/희생·특정 적 공격·승리의 자연 진행은 사용자 직접 확인이다. |
| 미션 흐름·관전 | 실제 승리 창의 Next Missions 버튼 클릭(1320), 테스트 자동 플레이 관전 카메라의 희생 의식 중 제단 이동·전체 자연 플레이/원본 전략 동일성(1312·1326). |
| 모딩·MOD LAN | 실물 LAN(두 PC)의 MOD 구성 일치/불일치·기존 ID 복구, 물리 입력의 모드 관리 UI 사용, KO/EN 제작 안내 문장 검수. AI가 확인한 범위(1410 실제 GUI17회·1421~1428 로컬 TCP 봇·1429/1431 압축 해제본 실행)는 [0.10](#cpp-modding)·[1431](docs/exe/cpp-mod-author-guides-1431-20261130.md)에 있다. |
| 아이콘 | cpppj 배포 ZIP 압축 해제본의 탐색기 아이콘 표시([0.8](#exe-icon)). |
| 길게 눌러 오른쪽 클릭 | 실물 터치스크린·펜의 체감, Windows 터치/펜 '길게 눌러 오른쪽 클릭' 설정 켬/끔 조합([0.13](#long-press-right-click)). AI는 마우스 물리 입력24사례(1453~1456)만 확인했다. |

<a id="stages"></a>

### 0.4 AGENTS 단계별 상태

10.78의 종전 요구 구현 마감과 전체 플레이·물리 환경 확인을 구별한다. 2026-12-20~21 AGENTS의 11차 난이도 변경은 [CP-DIFF-1~3](#difficulty-system-change)에서 반영했다. 한국어·일본어 일반 굵기도 [CP-FONT-1](#font-weight-normal)에서 반영했다.

| 단계 | 상태 | 잔여 |
| --- | --- | --- |
| 1차 10.78 복원 | 비MP 활성 범위 마감, 최초 상태 교정/검증1314 완료, 사용자 제보 복원 오류 수정1444(아크 스파이어0×0 빔), 사용자 제보 점검1458~1462(AI 배치 에너지 검사 추가는 승인된 원본과의 의도적 차이), 생산 덱 유닛24개 초과 최소2열1464~1465(승인된 의도적 차이) | 최종 미션 엔딩 CP-END-1~3 완료1476~1478([0.15](#final-campaign-ending)). 자연 완주·전체 동일성은 사용자 확인. 최신 전체34진입은1327 완료, 2026-12-18 전체 회귀 실패 판정은 [CP-REG-1~6](#cp-reg) |
| 2차 Windows10/11 | 호환 구현 마감 | 다른 모니터/DPI·Windows11/ARM 실기 |
| 3차 LAN·Outpost | 구현·정적 대조 마감, TCP 상대 봇 실행 검증1364~1370·1373~1375·1380(기존 참가자 복구까지 완료), MOD 구성 일치/불일치·기존 ID 복구 TCP 관문1411~1428 완료, UDP 첫 bind 공유1446~1447·Surrounded 중앙섬 영역 읽기 교정1448·메타 링 기본 이름 결선1456 | 멀티 버그 판정 [CP-MPBUG-1~5](#mp-bugs)·메타 태그/재부착 [CP-NSINFO-1](#cp-nsinfo)은1519 완료. D9 원본 범위 확정, 실물 LAN은 사용자 확인 |
| 4차 MCP·와이드 | 구현 마감, 1384에서 최대1280×720·800·960·1024로 변경(AGENTS `33aae129b`) | 구체적 누락 제보 시 재개 |
| 5차 사용자 홈·맵 목록 | 구현·읽기 전용 설치 확인, 최초 Edit 이관 로딩창·진행률1438~1440 완료([0.11](#edit-first-load)), 폴더 이동 뒤 Edit 장부 교정1472 | 실제 Program Files/UAC |
| 6차 한국어 | K1~K5·갈무리11 전환/상수 분리1322 완료 | 사람 검수·물리 입력·다른 DPI, 전체화면 글자 선명도는 D8 |
| 7차 오류·상세 로그 | 완료·1377 표시/Regular 문맥 보완18/18 | 던진 위치 스택 없음·ARM64 레지스터 미구현 |
| 8차 AA·FSR1.0 | 구현 마감, AA 기본OFF·FSR은1389에서 해상도별 자동ON/OFF·직접 선택 제거, 1384의 출력1920·2560·3840 폭(입력1280) | 실물4K·성능·물리 출력 |
| 9차 시나리오 편집 | S1~S4 완료 | 없음 |
| 10차 알려진 버그 | 34건 판정 마감, NB18 운반물 방어 교정1339 | D4/D5·사용자 확인 |
| 11차 난이도 | 종전 체계 구현 완료, 1312 동맹 AI 판정 보정·1383 메인 Options에서만 변경. **최신 5단계 구현·집중 검증·1-3 패배 해금/재시작1493 완료** | 실제 전투 체감·최종 미션 자연 승리는 사용자 확인 |
| 12차 스커미시 | UI·MP 규칙 월드 완료 | 시작 섬 후보 [CP-SKM-1](#cp-skm)·D6·사용자 확인 |
| 13차 기타 언어 | 일본어1362·독일어/프랑스어/스페인어1393 구현/제품 검증·배포1394 완료([CP-LANG-1~5](#language-expansion)) | 공통 번역 자료 [CP-LANG-6~8](#cp-lang-6)·사람 문장 교정·물리 입력 |
| 14차 QuickJS·모딩 | v0.18.0 정적 탑재·자체 검사·ARM64 교차 빌드 완료. CP-MOD-1~5 완료1396~1429(단일 플레이 API·관리·LAN·배포), 제작 안내1431([0.10](#cpp-modding)), MOD 공개 SP 사본 정규화1462 | ARM64 실기, 실물 LAN·문장 검수는 [0.3](#user-checks) |
| 15차 설정 초기화 | **1325 완료** | 없음. 집중6/6·실제GUI8경로, 초기화 후 정상 종료·최초 상태 재실행 및 맵/로그 보존 |
| 후순위 | 출력 프레임 기본/향상·완성 화면2배 보간1390 구현/제품 검증, 배포1391 완료([CP-FR-1~4](#output-frame-quality)) | 물리 육안/청취 확인, CD 실행 복원 보류(D1) |

<a id="baseline-values"></a>

### 0.5 기준값

| 항목 | 현재 기준 |
| --- | --- |
| **이전 완결 제품1479·다음 배포** | Release `Netstorm.exe` SHA256 `772907fac5b8c6305863f253a2c2f00c50cb17ff4837217ad638e2f8d5cb1a2a`, `R.exe` SHA256 `d0522e8e4b1e4ab539bb0bcecfb123e4f82a1a3ba287ee698e05df95a09ef482`(2026-12-18 09:56 빌드, 2026-12-20 작업 트리 실측). 최종 엔딩·멀티 취소 복귀를 포함하며 집중226/226·엔딩 실제6화면/재시작6·취소 영/한 실제 왕복 종료0. 제품1500을 포함한 새 ZIP은 1502에서 생성했다([CP-ZIP-1](#cp-zip)). [1478](docs/exe/cpp-final-ending-1478-20261218.md)·[1480](docs/exe/cpp-multiplayer-cancel-1480-20261218.md) |
| **제품1504 일부** | Release `Netstorm.exe` SHA256 `88e9552e28af8d1290222d36bf6fe5c20e81623a4fba00c9729ff58170df423f`, `R.exe` SHA256 `ddf0d4156865118f9bc72593ab40f0d56c9179b9e4b7922f30e3908b9654cf32`. 두 지면 밖 사제 시작 후보 제외·실제 스커미시 이동 확인. [1504](docs/exe/cpp-skirmish-island-1504-20261221.md) |
| **제품1512 일부** | Release `Netstorm.exe` SHA256 `976ab68306a17d971dacc8417c4a953ead9eaecdb15b6efa49512582420dc728`, `R.exe` SHA256 `5fa497179372d725f1d00b7d73c35be8bca2bb8c6f2b9e535f8ce230aaee2ea6`. 메타 번개 조회·실제 효과 및 종료 확인. [1512](docs/exe/cpp-meta-thunder-1512-20261221.md) |
| **제품1547(현행)** | State38 자기 서버 루프백 접속·실제 launch/prestarted33·집중9/9. Netstorm.exe `4980deee7bf052b697cbd428d591a8f28220e02993171965da5f1b28781cceb4`·R.exe `648f9e2447ef21b3e5e0cd962e81f8d2e23711fddf7afd9c0ec4316763b8e4c1`. 새 배포는 후속. [1547](docs/testing/cpp-local-self-connect-1547-20261223.md) |
| **제품1546(이전 배포)** | 1529와 동일 게임 소스/CMake 재빌드. Release `Netstorm.exe` SHA256 `5d5cdfd83c08c21d9365759410f6aa0d9b7b62c72b951240674cfcb41ebbf67f`, `R.exe` `351afa8e050825df1ebef0eb26898beb61d400e70dc1035c8c10ba19fe20ec94`. ZIP2,139 전수·생산6/MOD2·실행 뒤 설치 불변·종료0. [1546](docs/testing/cpp-final-package-1546-20261221.md) |
| **제품1529** | Release `Netstorm.exe` SHA256 `5b443cf48528d6407223e3b1bdd804c1be4c8d961141356812c7c0254b594d48`, `R.exe` SHA256 `e8108a877cf4dd9199fbe0823bf15eb82d2683921b06d14512c37c9096ed4263`. BYTE HP 복호의 최대HP 상위BYTE 잔존 수정·새 HP30왕복/표시·실제 양쪽 훨리베이스 건설/유지. 기존 건설3실패·자연 교전 확인은 남음. [1529](docs/testing/cpp-lan-hp-1529-20261221.md) |
| **제품1528** | Release `Netstorm.exe` SHA256 `7347a480b57088b8028daee0058cd773cd9a267fa6b97302bae9795442e201cf`, `R.exe` SHA256 `17e1dffd6db85e67eb37d18ce251dcc2f801d44b4c7662f3dc37c48aa9021e59`. Native 시작/활동 방송 수정·실제 양쪽 시작/저장/재읽기와 부분 상실 보존·원문7/7/인접193/193, 기존 로그인2실패는 CP-REG. [1528](docs/testing/cpp-native-begin-1528-20261221.md) |
| **제품1527** | Release `Netstorm.exe` SHA256 `141d52b532d9d78793437ac6bccf449d7fcb4f65237f7b2dfd2a0b581b552b89`, `R.exe` SHA256 `8a4f8c4957bac1c50f4cdfb9b52c70c6dd9adff3ee3d07b4265a3ac7f9992dbc`. 안내 조회의 현재 Fort 보존·기존 프로필 두 실행/복구 파일 불변·집중193/193. [1527](docs/testing/cpp-fort-inspection-1527-20261221.md) |
| **제품1526** | Release `Netstorm.exe` SHA256 `558e08d742b990cd9e65f500442dab7723317dd0371cace56b0a300fe96159a1`, `R.exe` SHA256 `5879d6add17939b26244651b61f23596ffd057632fcd01191b63977ca73701e4`. Native 시작 완료 전 복구 게시 차단·비영 통계 상실/재읽기 통과·집중209/209. 정상 시작 대조는 호스트만 통과·상대 미관측. [1526](docs/testing/cpp-native-fort-stats-1526-20261221.md) |
| **제품1519 일부** | Release `Netstorm.exe` SHA256 `07d8ec090d6ea4a4eb1283bfbc157c23429a1d5c07fe6902c46fa9ec4cee2197`, `R.exe` SHA256 `9886f8c05cae16e25badc82f7596490d1c4e784680741b76d082ca02332c6604`. 메타 정보창 재부착 명령 소비·집중256/256·실제 좌우 옵션/정렬/제외 두 창 동기화 및 정상 종료0. [1519](docs/testing/cpp-meta-info-1519-20261221.md) |
| **제품1518 일부** | Release `Netstorm.exe` SHA256 `a05e81b2099439df4ba9b506628b7369828a30d2d58300cf0dd97b41c87a1d63`, `R.exe` SHA256 `beb4158c1dc6134d8c8e45cd7e3360829407b1c02053f44cbe27130e615f030c`. 메타 이탈의 NULL Core 검사 교정·집중45/45·실제 입력 중 시작 양쪽 전투14/정상 종료0·NB12 현행 미재현. [1518](docs/testing/cpp-native-core-1518-20261221.md) |
| **제품1517 일부** | Release `Netstorm.exe` SHA256 `d9883e7d9d4825b05b580eb89873935a4766253ea591dc8bea0a90691a6a8b76`, `R.exe` SHA256 `82e5fc865517d00dc32741e34914190228d0b1689d807ef45f695d9af66769d5`. 메타 준비/Start의 읽기 전용 보고 추가. 메뉴256/256, 실제 State7 후 Core 선택 오류로 양쪽 종료1·NB12 미판정. [1517](docs/testing/cpp-native-ready-1517-20261221.md) |
| **제품1514 일부** | Release `Netstorm.exe` SHA256 `1eb4aa2c9179287a5f7d49d478e9c81bb86d039af32f819c45c89d633774c0dd`, `R.exe` SHA256 `329ccc0048a2cae0590f0b110b27c47eb0cf7aab7992b939041732132ec56e60`. 건설 표시의 Form 생성 전 실패를 같은 Host/Kernel에서 반납한다. 집중20/20·주 검사5,484 전체 완료(77사례·237체크 실패), 실제 게임 실행은 추가하지 않았다. [1514](docs/testing/cpp-construction-cleanup-1514-20261221.md) |
| **제품1503 일부** | Release `Netstorm.exe` SHA256 `69a4dd7f8f4c71a5f4248f86df84f6a2371d1415ccb37f6fbedbd543cd1c73f0`, `R.exe` SHA256 `4ff907cf8ec23ea00b7538f9d727983d28b48d9de417e7ea1f36115404f2a1f4`. 스커미시 `sh3_n_2` Terr4 제외·사제 이동 확인, `tnron51` 판정 남음. [1503](docs/exe/cpp-skirmish-island-1503-20261221.md) |
| **제품1500 일부** | Release `Netstorm.exe` SHA256 `66df7b304035206550f0e5533c1fcb6950508ba6edf4f9e0d831b7e8056ba82b`, `R.exe` SHA256 `29d90833a65f1911680dc40a1f92475aa4dd2019a7063c66e6bb05228a348c8c`. 메타 정보창 좌우 태그 대응 교정, 창 없는 메뉴179개·일반 LAN 두 참가자 통과. 메타 장면 클릭과 재부착은 미검증. [1500](docs/exe/cpp-nsinfo-tags-1500-20261221.md) |
| **제품1496 일부** | Release `Netstorm.exe` SHA256 `0df22b7cd7a496f2895b7ba89dc64786d8d82d4b1f5abfa41e56113e46709ecc`, `R.exe` SHA256 `9201643ba0a4783ba18a93a9e96a5e2c75135bfacb3380a2400c8973e508bf77`. 두 유닛 단가와 플레이어 경계·표시를 검증했고 AI 관련 별도 조사만 문서로 남겼다. [1496](docs/exe/cpp-production-costs-1496-20261221.md) |
| 이전 제품 해시 | 1447·1465·1468·1472의 EXE/R SHA-256은 각 근거 문서와 [1481 보관본](LEFT_JOBS.old.md#archive-20261220-through-1481) 0.5절에 있다. |
| 실행·플레이 | 10.78 메뉴·미션·스커미시 플레이 가능. CD는 메뉴만 확인했고 튜토리얼/플레이 미완료다. 전체 원본 동일성은 미확정이다. |
| ZIP·전체 검사 | **이전 ZIP1431**은 제품1428·2,136항목 전수 SHA256·한글 경로 사본 제작 예제 실제 로그/종료0·설치/보호 불변([1431](docs/exe/cpp-mod-author-guides-1431-20261130.md)). 기존1429의 MOD/off·고정/오류 복구9프로세스 관문은 별도 유지한다. 전체 관문은 **1327 M8**(제품1326: ZIP1,437항목·배포38고유경로(일반31+데모3+언어Credits3+스커미시1)·QuickJS6/6·배포1,437/보호2,808불변, 최신 선정752는751통과·NB08 검사1실패 뒤 해당1건 교정 통과, [1327](docs/exe/cpp-m8-final-gate-1327-20261122.md))과 일본어 최종 관문1362다. 최신 전체34진입은1327이며 전체 솔루션 전수 통과로 확대하지 않는다. ZIP별 경로·바이트·SHA-256과 확인 범위는 [3절](#final-gate) 표에 있다. |
| 디컴파일 | Client 양판본2026-11-03·R전용2026-11-07, 모두 **HJOW-Athlon(192.168.0.94)**. 이후 원문 변경·재디컴파일 없음. [기록](docs/exe/cpp-decompilation-20261103.md). 결과 폴더 `extracted/refined/`는 2026-12-03 새 체크아웃에 없어 옛 위치에서 복원했고2026-12-20 정리1482에서 존재를 다시 확인했다([D10](#decisions)). |
| 보호 | AGENTS.md·originals·originalCD·기존 fixture·README 개요를 보존한다. 최근 CD 사본 실행 전후 originalCD 전체 해시는 불변이었다. 비교용 10.37 자료 `original1037/`은 사용자 커밋 `e1f4d1ba5`(2026-12-03)로 저장소에서 제거됐다. 저장된 fixture를 쓰는 시험은 영향이 없으나 10.37 오라클 재생성·비교 도구(`tools/decomp_*_oracle.py`의 `original1037` 명세, `tools/compare_original1037*.py`)는 자료 없이 다시 돌릴 수 없다. 분석 결과([10.37 비교](docs/exe/original1037-comparison.md))는 유지한다. |

<a id="first-run"></a>

### 0.6 최초 실행 상태 — cpppj1314·WB·DN(2.050) 완료

사용자 커밋 `4040c1029`로 `originals/d/options.cfg`·`originals/fullscreenStateFile.dat`가 제거됐다. **원래 처음 설치 시 없는 파일이므로 복원하지 않는다.** 기존 스크린샷의 완료 기록·옛 옵션을 기본값으로 삼지 않는다. 기준은 [원본 분석](docs/exe/original-first-run-20261116.md), 완료 근거는 [cpppj1314 구현·제품 화면·검증](docs/exe/cpp-first-run-1314-20261116.md)과 [analyzeManager1317](docs/exe/analyze-manager-first-run-1317-20261117.md)이다.

- **기준 동작.** Welcome(OK) → Welcome2(Play Early Missions / Main Menu) → 메뉴. Welcome2가 열릴 때 `welcomeGiven=1`을 저장하며 최초에는 Tips로 대체하지 않는다. Struggle For Freedom은 1번만 선택 가능하고 모두 체크가 없다. 자기 `Done*`는 체크, 직전 `Done*`는 해금이다(1번은 상수1). Options는 소리·음악·바람·가장자리 스크롤·Auto-Demo·시작 팁 ON, 스피커 교환 OFF, **효과음5·음악5**, 800×600·전체화면 요청이다. 원본 캡처용1024×768을 기본값으로 가져오지 않으며 기존 사용자 설정·진행(예: 음량3·2)은 초기화하지 않는다.
- [x] **cpppj1314·analyzeManager1317.** 빈 사용자 루트/무옵션 사본의 시작 안내·잠금·옵션과 저장/재실행·전체화면 재실행을 집중48건·제품GUI13회로 확인했다. analyzeManager는 없는 `options.cfg`의 관찰 사본에만 네 화면/경로 키를 만든다(단위114통과).
- [x] **WB 적용.** webpj E616에서 반영하고 Chromium 2/2로 확인했다. [webpj 최초 실행](docs/webpj-first-run-20261116.md)
- [x] **DN 적용**(2.050) 빈 사용자 홈의 시작창·잠금/체크·Options·저장/재실행을 실제 Game에서 확인했다. [DN 인계 0.2](LEFT_JOBS.dotnetpj.md#first-run)

<a id="korean-font-change"></a>

### 0.7 한국어 글꼴 — 갈무리11: 네 판본 적용 완료(cpppj1322), 선명도 개선 D8은 보류

작은 게임 글씨에서 D2Coding이 깨져 보인다는 제보로 세 프로젝트 모두 갈무리11을 사용한다. 이 사용자 지시가 AGENTS.md의 이전 D2Coding 지정과 기존 유지/업그레이드 계획보다 우선했으며(현재 AGENTS.md도 갈무리11 지정) AGENTS.md는 수정하지 않는다.

| 대상 | 제공 파일과 상태 |
| --- | --- |
| cpppj | `fonts/Galmuri11Bitmap-Regular-2.40.4.ttf`·`fonts/Galmuri11Bitmap-Bold-2.40.4.ttf`(내부 family `Galmuri11Bitmap`)를 실행 파일 옆 `fonts/`에서 읽는다. GDI가 TTF를 등록하지 못해 `EmbeddedBitmapFont`로 외부 EBDT/EBLC를 직접 읽고, 굵은 파일에 없는 글자는 같은 일반 파일로 대체한다. 글꼴명·파일명은 `cpppj/assets/korean-font.json` → CMake 생성 상수(`kKoreanFontFamily` 등)로 파일 탐색·FontStore·배포 스크립트·ZIP 검사가 공유한다. **1322 완료**(관련47/47·실제GUI5회, 파일 바이트 내장0). [근거/화면](docs/exe/cpp-korean-galmuri-1322-20261117.md) |
| dotnetpj | 같은 두 TTF를 실행 파일 옆 `fonts/`로 배포한다(0.807). `EmbeddedBitmapFont` 판독기·혼합 판정(1.794~1.795)과 8비트 화면 출력·한국어 임무 본문(2.154·2.189~2.190)까지 마쳤다. 사람 눈의 작은 글씨 확인은 남았다. [DN 인계](LEFT_JOBS.dotnetpj.md#korean-font-change) |
| webpj | `fonts/Galmuri11.woff2`·`fonts/Galmuri11-Bold.woff2`를 `webpj/www/data/fonts/`로 복사해 FontFace에 등록한다. 굵기는 사용자 결정으로 보통체를 유지한다. elecpj는 같은 글꼴을 배포판 `fonts/`에서 읽고 일본어도 CDN 대신 로컬 Noto Sans JP를 쓴다(E1508, 2026-12-01 사용자 결정 D-EL-4·AGENTS `309ffd034`: 오프라인 실행을 위해 elecpj는 로컬 내장·CDN 대체는 webpj만). E1288에서 12px 설계 격자·4배 그리기 칸 평균으로 Canvas 번짐을 없애고 cpppj처럼 숫자·영문·공백을 원본 `.chfnt` 글리프로 그린다. [WB 인계](LEFT_JOBS.webpj.md#korean-font-change) · [E1288](docs/webpj-korean-glyph-grid-20261123.md) |
| 라이선스 | `fonts/Galmuri11-LICENSE.txt`를 각 배포판에 글꼴과 함께 포함한다. |

**WB E1288 점검의 cpppj 해당 여부(2026-11-23, 정적 대조·기존 화면 캡처, cpppj 실행 없음).** 사용자 지시로 기록만 한다([D8](#decisions)). webpj에서 고친 세 결함(11px 축소로 획 빠짐·SP 숫자 확대·Tutorial3 D1 그림 줄바꿈)은 cpppj에 없다: strike 비트맵을 정수배 복제하고(`EmbeddedBitmapFont`) Windows-1252 글자는 `EncodeBytes`→`.chfnt`로 그린다. [근거](docs/webpj-korean-glyph-grid-20261123.md)

- [ ] **전체화면 1px 획 불균일(D8 ①).** 1024×768을 1080p 등으로 픽셀 중심 최근접 비정수 확대(1.40625배, `ScreenPresentation.cpp:50` `ScaleScreenPresentation`)해 갈무리11의 1px 획·간격이 1~2px로 들쑥날쑥하다. 창 모드 1:1은 해당 없음. 완료 기준: D8에서 정한 방식으로 1080p 전체화면의 획 굵기가 고르고 기존 화면 대조 시험이 통과한다.
- [ ] **고해상도 글자 층(D8 ②, 제안).** `GumpTextDraw` 글리프 출력 훅에서 위치·코드·슬롯·색·잘림 영역과 그리기 전후 표면 픽셀을 기록하고, 표시 단계(`StretchDIBits`/`ScaleScreenPresentation`)에서 가려지지 않은 글자만 배경을 되돌린 뒤 GDI/DirectWrite로 출력 해상도 글자를 덧그린다. 논리 화면은 바뀌지 않아 대조 시험에 영향이 없고 8차 AA 옵션과 묶는 것이 자연스럽다. 완료 기준: 옵션 ON에서 한국어가 출력 해상도로 그려지고 OFF는 현행 화면과 같다.
- [ ] **webpj와의 차이(D8 ③).** 큰 슬롯 배율(cpppj strike ppem16 → 슬롯3 1배·슬롯4 3배, webpj 2배·4배)·한글 기준선(cpppj 칸 기준12줄이라 슬롯0에서 원본 기준선보다 1줄 아래, webpj 잉크 기준11줄)은 결정 대기다. 굵기 차이(cpppj 굵기700 슬롯은 굵은 갈무리, webpj 보통체)는 2026-12-20 요청으로 [CP-FONT-1](#font-weight-normal)에서 일반으로 맞춘다. 완료 기준: 배율·기준선은 결정된 쪽으로 맞추거나 차이 유지 결정을 기록하고, 굵기는 CP-FONT-1을 완료한다.

<a id="exe-icon"></a>

### 0.8 실행 파일 아이콘·favicon — cpppj1323·DN0.807·WB E894/E1446·EL E1523~E1524 적용, 탐색기 사람 확인 남음

사용자 커밋 `d047bf9a3`(cpppj·dotnetpj `Netstorm.exe`)과 `11b16b778`(webpj favicon)의 요구이며, 2026-12-01 AGENTS(`5920ad91b`)가 elecpj의 Windows `Netstorm.exe` 이름·아이콘과 favicon을 더했다. 기준은 원본 `originals/Netstorm.exe`(SHA-256 `a305414cfe0b9449…`)의 RT_GROUP_ICON **102(0x66)** 32×32·4bpp(탐색기 파일 아이콘)와 **144(0x90)** 16×16·4bpp, 언어1033이다. 원본 `R.exe`에는 아이콘이 없다. 두 이미지를 공통 [assets/Netstorm.ico](assets/Netstorm.ico)에 담았다. [추출 도구·SHA-256](docs/exe/cpp-exe-icon-1323-20261119.md)

| 대상 | 상태 |
| --- | --- |
| cpppj | `cpppj/src/app/ProductVersion.rc`에 102·144/1033을 지정하고, 창 아이콘은 `ClientMain.cpp`에서 게임 폴더의 원본 `Netstorm.exe`를 자료로 열어 같은 ID를 읽는다. Release PE 바이트 대조·Windows 추출 API·배포 `-DryRun` 통과(1323). |
| dotnetpj | 0.807에서 `Netstorm.Game`/`Netstorm.exe`의 `ApplicationIcon`으로 공통 ICO를 지정하고 EXE·ZIP의 두 원시 아이콘 바이트 일치를 확인했다. 창·작업 표시줄 아이콘은 2.050에서 붙였고 배포본 바이트를 2.327에서 다시 대조했다. 탐색기 사람 확인만 남았다. [DN 인계](LEFT_JOBS.dotnetpj.md#exe-icon) |
| webpj | E894에서 `webpj/www/favicon.ico`와 상대 경로 링크를 넣고 바이트 대조·Chromium HTTP 200·해독을 확인했다. **E1446(2026-11-27)에서 실제 Chrome 탭의 favicon 표시를 직접 시각 확인해 완료했다.** [WB favicon](docs/webpj-favicon-20261119.md)·[WB 인계](LEFT_JOBS.webpj.md#favicon) |
| elecpj | 2026-12-01 AGENTS 요구. E1523(EL-11a) 패키지의 Windows `Netstorm.exe`는 공통 [assets/Netstorm.ico](assets/Netstorm.ico)로 만들고 32·16 프레임을 PE `RT_ICON`과 바이트 대조한다. E1524(EL-11e)에서 `elecpj/app/favicon.ico`(공통 ICO·webpj favicon과 같은 SHA-256)와 `BrowserWindow.icon`을 연결해 실제 Windows 패키지 창의 `WM_GETICON` 16·32픽셀이 원본과 차이0임을 확인했다. Windows x64·ARM64 ZIP 스크립트는 E1525다(ARM64 실기 미확인). [아이콘](docs/elecpj-icons-20261201.md)·[패키징](docs/elecpj-packaging-20261201.md)·[WB 7절](LEFT_JOBS.webpj.md#elecpj) |

- [ ] **사용자 확인.** cpppj 배포 ZIP 압축 해제본의 탐색기 아이콘 표시를 확인한다(0.3).

<a id="output-frame-quality"></a>

### 0.9 출력 프레임 — 기본/향상 공통 계약(2026-11-29 사용자 결정)

**네 판본 반영 완료 — CP1390·배포1391, WB E1503(elecpj 공유, 기본만·향상 잠금), DN 2.317.** CP는 관련439검사·실제 메뉴/미션/영상/표시 전환·기준 상태/화면 대조와 ZIP1391 검증을 마쳤다([1390](docs/exe/cpp-frame-output-1390-20261129.md)·[1391](docs/exe/cpp-frame-output-package-1391-20261129.md)·[E1503](docs/webpj-frame-output-basic-20261129.md)·[DN 2.317](docs/dotnet-canon-2317-20261219.md)). 이 사용자 결정이 AGENTS.md의 이전60/120 목표와 F1~F5를 대체하며 AGENTS.md는 수정하지 않는다. DN의 향상 보간 확인 범위는 [DN 인계](LEFT_JOBS.dotnetpj.md#dotnet-output-frame-quality)를 따른다.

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
- **DN/EL 후속.** EL은 E1721에서 같은 정책(LAN 서버 UDP만 첫 bind부터 공유)을 적용했고 1447 결선의 메타 그림 삭제 대조(EL-CP1447-META)는 E1731에서 마쳤다. DN은 Client 탐색 소켓이 처음부터 공유하고(`Netstorm.Net/LocalUdpTransport.cs`) 서버는 버전 정보(11.01)를 확인한 cpppj `R.exe`를 쓰므로 UDP 코드 변경이 없으며, 2.350부터 배포판이 CP-UDPREUSE가 들어간 Release `R.exe`를 동봉한다([서버 사용법](docs/dotnet-server-usage.md)). 1447 결선의 DN 대응은 DN-CP1447-2(메타 그림 삭제, 2.265)를 마쳤고 DN-CP1447-1(compact 지연 복제)이 남았다([DN 인계](LEFT_JOBS.dotnetpj.md#now)). webpj는 LAN이 없어 해당하지 않는다.
- [x] **CP-UDPREUSE-3 Client launch 경로의 로그인 응답 대기 멈춤(2026-12-23 E2965 WB 교차 시험에서 발견).** 현재 Release `Netstorm.exe`가 검색 실패 뒤 스스로 `R.exe`를 띄우는 경로(State37→38→26→27)에서 "Challenge Server connected. Awaiting login reply."에 머물고 28·29·33으로 가지 않는다. `tools/cpp_root_discovery.py --mode launch`로 원본 사본·E1447 게임 폴더 모두 재현(`extracted/cpp-root-launch-2965`·`-2965b`, TCP 양끝은 성립), `--mode prestarted`는 통과, E1447에서는 launch도 통과했다. 같은 Client가 띄운 R.exe에 elecpj Client는 로그인·메타 진입에 성공한다. **1547 완료:** 코드 회귀가 아닌 다중 어댑터 환경 변화다. Client hostname172.30.240.1과 R의 LAN192.168.0.94가 달라 Root1Ch 서브넷 관문에서 무응답이었다. 자기 서버 접속만127.0.0.1로 바꿔 launch34·35·37·38·26·28·29·33·prestarted 발견36 모두 재통과했다. [수정/검증](docs/testing/cpp-local-self-connect-1547-20261223.md). [기록](docs/elecpj-meta-cpp-cross-2965-20261223.md)
- [ ] **CP-UDPREUSE-4 검색(State34/35) 진행 창 미표시(2026-12-23 E2968 WB 관측).** 현재 Release `Netstorm.exe`는 로컬 서버 검색 중 `Searching for local %s server.` 진행 창(Cancel 단추)을 띄우지 않는다(CLI 검색 진입 뒤 101~170프레임 화면의 같은 위치 픽셀 불변, 보고 popup 비어 있음, `extracted/cpp-search-cancel-1~3`). 37·27 단계의 진행 창(`Becoming local TCP/IP server.`·`Awaiting login reply.`)은 표시되고 그 Cancel은 State3→4로 돌아간다(`-4`). 원본은 이 문구의 번역을 가지고 있어 표시가 원본일 가능성이 높으며 elecpj는 표시한다. 완료 기준: 원본 State34 진행 창의 표시·유지 여부 판정(디컴파일 대조)과 필요 시 수정. [기록](docs/elecpj-meta-search-scene-2968-20261223.md)
- [ ] **CP-METARING-1 메타 링 참가자 상태에서 `--frames` 끝과 서버 종료가 겹치면 `CS 참가자40기록 물리 범위` 예외(2026-12-23 E2984 WB 관측, 1/5회).** 현재 Release `Netstorm.exe`가 elecpj 내장 서버 메타의 링에 참가자로 앉은 뒤, CLI `--frames` 끝(2100)과 elecpj(서버) 종료가 거의 같은 순간에 겹쳤을 때 `ClientChallengeGlobals::Participant`의 범위 검사로 종료 코드 1(`extracted/meta-ring-seat-1`, 로그 `cpp-user/logs/20261223224037.log`). 같은 조건 1회·서버 종료만(CPP는 State 3→4로 Fort 복귀) 1회·R.exe 서버에서 elecpj만 떠남 1회·CPP가 Battlemaster인 2회에서는 재현되지 않았다. 원본은 범위 밖을 그냥 읽었을 자리일 수 있다. 완료 기준: 호출 위치(어느 수신·정리 경로가 40 이상 번호를 넘기는지) 판정과 필요 시 원본 동작에 맞춘 처리. [기록](docs/elecpj-meta-ring-cpp-2984-20261223.md)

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
- **DN/WB/EL 후속.** WB-LPRC-1~3(E1906~E1921)·EL-LPRC-1·2(E1922~E1924, 메타맵 E2771) 완료, DN-LPRC-1·2와 월드 대상(1.895~1.898·2.166~2.167) 구현, DN 메타맵과 실제 터치 확인이 남았다. 조각 회전 대체 DN-LPRC-4는 D11 보류다([DN](LEFT_JOBS.dotnetpj.md#long-press-right-click)·[WB 0.10](LEFT_JOBS.webpj.md#long-press-right-click)). CP 검증을 다른 판본 검증으로 세지 않는다. WB-LPRC-4는 2026-12-22 회전 버튼(webpj·elecpj 전용, E2933)으로 끝났다.

<a id="user-reports-20261210"></a>

### 0.14 사용자 제보 점검 — 전체 보내기·AI 에너지·MOD SP 사본 (CP1458~1462·WB/EL E1875~E1880·DN 2.292~2.293 완료)

**사용자 제보(2026-12-10) — 네 판본 처리 완료(DN-MODSP-1만 DN 모딩 이식 때).** ① webpj의 "전체 보내기"(All) 무동작은 웹 이식 결함(정적 asksend 토큰 미해석)이었고 cpppj에서는 재현되지 않았다. ② 적 AI가 에너지 부족 위치에 건설하는 것은 원본에도 있는 배치 직전 재검사 누락이며, 사용자 승인으로 원본과의 의도적 차이로서 고쳤다. 조사 단서·판정 원칙·규칙은 [공통 계약](docs/user-reports-sendall-ai-energy-20261210.md), 단위별 검사 수치는 각 근거와 [1481 보관본](LEFT_JOBS.old.md#archive-20261220-through-1481) 0.14절에 있다. 원본과 같은 동작이면 임의로 고치지 않고 사용자에게 묻는다(계약 1절).

- [x] **CP-SENDALL-1(1458).** 영어/한국어 실제 메뉴에서 All/Yes 정상(775→0 SP·AI 지갑2225→3000). 복원 결함이 없어 CP-SENDALL-2(수정)는 적용하지 않았다. [근거](docs/exe/cpp-sendall-1458-20261210.md)
- [x] **CP-AIPOW-1(1459).** 원본00412b90은 최초 후보 평가 때만 에너지를 검사하고004162e0/00411a10은 배치 직전 공간만 재검사한다. 사용자 webpj 장면 전체의 자연 재현은 확정하지 않았다(사용자가 직접 확인하기로 함). [근거/한계](docs/exe/cpp-ai-energy-1459-20261210.md)
- [x] **CP-AIPOW-2(1460)·CP-AIPOW-3(1461, D12).** 배치 직전 최종 TYPE·좌표·owner의 에너지 재검사와 수송 유닛 본섬 배치 검사를 추가했다. [1460](docs/exe/cpp-ai-energy-recheck-1460-20261210.md)·[1461](docs/exe/cpp-ai-collector-energy-1461-20261210.md)
- [x] **CP-MODSP-1(1462).** 모드에 공개하는 SP 사본만 0..UINT32_MAX 정수로 바꿔 음수/소수 SP 오류를 없앴다(게임 지갑 불변). [근거](docs/exe/cpp-mod-sp-snapshot-1462-20261210.md)·[규칙 7절](docs/user-reports-sendall-ai-energy-20261210.md#mod-sp-copy)
- **다른 판본.** WB/EL은 E1875~E1880에서 완료([WB](LEFT_JOBS.webpj.md#user-reports-20261210)). DN은 전체 보내기 확인(2.292)과 AI 에너지 검사(2.293)를 마쳤고 [DN-MODSP-1](LEFT_JOBS.dotnetpj.md#user-reports-20261210)은 모딩 이식과 함께 한다.

<a id="final-campaign-ending"></a>

### 0.15 최종 미션 승리 후 엔딩 — 네 판본 공통(2026-12-18 CP1474 사용자 결정 반영)

**11.01 확정 요구 — 네 판본 구현 완료.** 사용자가 **10.78과 달라도 `Final Confrontation 승리 → 승리 메시지 확인 → 게임 화면 전체 엔딩 → 엔딩 종료 → 메인 메뉴`를 적용**하기로 결정했다(승인된 의도적 차이). 메시지 확인 전에 엔딩을 열거나 엔딩이 끝나기 전에 메인 메뉴를 표시하지 않고, 완료 저장을 보존하며, 해당 승리당 한 번만 호출한다. 일반 미션·실패·중단·재시작·스커미시/LAN에서는 호출하지 않는다. 원본의 실제 연출은 미확정이고 구현 선행 조건이 아니다. [공통 결정](docs/final-campaign-ending-1473-20261218.md)·[네 판본 계약](docs/final-campaign-ending-1101-contract.md)

- [x] **CP-END-1~3(1476~1478).** 계약 확정 → 제품 연결(집중17/17) → 영어/한국어×세 화면비 실제6화면·재시작6회·전체 픽셀 일치. 자연 최종 승리는 [0.3](#user-checks) 사용자 확인이다. [1477](docs/exe/cpp-final-ending-1477-20261218.md)·[1478](docs/exe/cpp-final-ending-1478-20261218.md)
- **다른 판본:** WB-END·EL-END는 E2797~E2799에서 완료([WB](LEFT_JOBS.webpj.md#final-campaign-ending)). DN: 2.284에서 구현했고 자연 완주 확인(DN-END-03)만 남았다 ([DN](LEFT_JOBS.dotnetpj.md#final-campaign-ending))

<a id="multiplayer-cancel-return"></a>

### 0.16 멀티플레이어 선택 화면 취소 시 메인 메뉴 복귀(CP1475 등록, 2026-12-18 사용자 제보)

**cpppj CP1479~1480·elecpj E2796·dotnetpj 2.334 완료.** 메인 메뉴 → Multiplayer → 프로토콜·플레이어 프로필 선택 화면에서 Cancel을 누르면 선택 창만 사라지고 메인 메뉴가 돌아오지 않던 제보다(webpj는 멀티플레이어가 없어 제외). 최상위 Cancel이 빈 창만 예약하던 것을 정상 메인 메뉴 상태(State3) 복귀로 바꿨다. 이름·주소·프로필 하위 입력창의 개별 취소와 연결 뒤 대기실 취소는 그대로다.

- [x] **CP-MPCANCEL-1 취소 복귀 수정(1479).** 집중226/226·실제 복귀. [근거](docs/exe/cpp-multiplayer-cancel-1479-20261218.md)
- [x] **CP-MPCANCEL-2 실제 복귀·재진입 검증(1480).** 영어/한국어 각 세 차례 왕복·Campaign/Options·하위 취소·로컬 호스트 대기실·종료0. [결과](docs/exe/cpp-multiplayer-cancel-1480-20261218.md)
- **다른 판본:** [DN-MPCANCEL-01·02](LEFT_JOBS.dotnetpj.md#multiplayer-cancel-return)·[EL-9-66·67](LEFT_JOBS.webpj.md#multiplayer-cancel-return).

<a id="difficulty-system-change"></a>

### 0.17 다음 작업 — 난이도 체계 변경(네 판본 공통, 2026-12-20 사용자 요청)

**진행 중(1483).** 다섯 단계 저장값과 AI 설정 주기·채취 수 계산을 적용하고 Release 빌드·집중 6/6을 확인했다. 선택 UI와 실제 저장·재시작·초기화 검증은 미완료다. [1483 근거](docs/exe/cpp-difficulty-ai-1483-20261221.md). 1484에서 미션 시작의 기존 기대값을 교정하고 동맹·적 분류를 포함한 창 없는 검사 17/17을 확인했다([근거](docs/testing/cpp-difficulty-mission-test-1484-20261221.md)). 1485에서 적 AI 시작 자금 가산과 테스트 인자의 다섯 난이도를 연결하고 미션 시작 포함 집중 19/19를 확인했다([근거](docs/exe/cpp-difficulty-start-money-1485-20261221.md)). 1486에서 간헐천 TYPE 비용·생성/채굴 경로를 조사했다([근거](docs/exe/cpp-difficulty-geyser-investigation-1486-20261221.md)). 이후 AGENTS `a5ddcd7b7`에서 어려움 기본량이 2500→2000으로 바뀌었으므로 1486의 2500 잔량 경계는 이전 요구 이력이다. 1487에서 해금 조건의 순수 판정·설정 키를 준비했다([근거](docs/exe/cpp-difficulty-unlock-rules-1487-20261221.md)). 1488에서 적 시작 자금 +1000/+2000·채취 +1과 쉬운 두 단계의 최소 1을 교정했다. 미션 시작 포함 집중 검사 21/21 통과([근거](docs/exe/cpp-difficulty-revised-ai-1488-20261221.md)). 1489에서 미션·스커미시의 간헐천 기본량을 연결하고 빌드·집중 검사와 실제 창 7회(캠페인5·스커미시2)를 확인했다([근거](docs/exe/cpp-difficulty-geyser-capacity-1489-20261221.md)). 1490에서 네 공식 미션의 실제 결과 섹션을 확인하고 공식 캠페인 결과·시작 난이도와 설정 저장을 연결했다. 직렬화 재읽기 포함 집중 24/24·엔딩 6/6 통과([근거](docs/exe/cpp-difficulty-unlock-save-1490-20261221.md)). 1491에서 메인 Options·스커미시 AI별 선택과 잠금 상태를 연결했다. 집중 38/38 및 저장된 해금의 실제 선택·재시작·Reset All GUI 3회가 통과했다([근거](docs/exe/cpp-difficulty-menu-unlocks-1491-20261221.md)). **1492:** 팀 전멸 사건과 스커미시 AI 설정 실제 화면을 확인했다([근거](docs/exe/cpp-difficulty-outcome-team-1492-20261221.md)). **1493:** 사용자 요청으로 아주 쉬움 해금의 실제 패배 검증은 캠페인 1-3 `SaveTheIsland`에서 아군 AI로 진행한다. 1-1 `TheWarBegins`의 아군 아주 쉬움·적 아주 어려움·시작 SP 0/50000 실행은 승패 미확정인 66000프레임 부근에서 사용자 요청으로 중단했다(`extracted/cpp-difficulty-defeat-1492/summary.json`, 강제 종료 코드 4294967295). 1-3 실행은 `extracted/cpp-difficulty-defeat-13-1492/`에 격리한다. 팀 전멸 이벤트도 패배로 취급하도록 보완했고, 원본 세 대상 미션에는 별도의 `GoodTeamDead` 창이 없어 `Failed`로 이어짐을 실제 자료로 확인했다. 1-3의 실제 `Failed` 창(22000프레임) 뒤 재시작에서 아주 쉬움만 해금됨을 확인했고 집중 검사 38/38이 통과했다([검증](docs/exe/cpp-difficulty-defeat-13-1493-20261221.md)). [공통 이식 계약](docs/difficulty-contract-20261221.md)을 DN/WB/EL 인계에 등록했다. 최종 미션 자연 승리는 사용자 확인으로 남긴다. AGENTS.md 11차의 최신 문구(`e1ddf5a36` → `e8294ff49` → `db28a249e` → `a5ddcd7b7`)를 cpppj·dotnetpj·webpj·elecpj 모두에 적용한다. 기존 난이도 구현·검증 완료 기록은 변경 전 체계의 이력이다. 기본값은 보통이며 보통의 게임 규칙은 현행을 유지한다. 아래 배율은 보통 대비 **적 AI의 다리 건설·유닛 생성 컨트롤 주기**와 스톰파워가 충분할 때 생산하는 **자원채취 유닛 수**에 적용한다.

| 난이도 | 적 AI 컨트롤 주기 | 채취 유닛 수 | 간헐천 기본 최대 SP | 적 AI 시작 SP 가산 |
| --- | --- | --- | --- | --- |
| 아주 쉬움 | 4배 | 1/2, 최소 1 | 4000 | 0 |
| 쉬움 | 2배 | 2/3, 최소 1 | 3000 | 0 |
| 보통(기본값) | 현행 | 현행 | 3000 | 0 |
| 어려움 | 현행 | 현행 + 1 | 2000 | +1000 |
| 아주 어려움 | 1/2(2배 빠름) | 현행 + 1 | 2000 | +2000 |

- **숨김·해금.** 최초에는 쉬움·보통·어려움만 선택 목록에 표시한다. `Final Confrontation`을 **보통 또는 어려움**으로 한 번이라도 클리어하면 아주 어려움을 해금한다. `The War Begins!`·`Master of Whirligigs`·`Save the Islands!` 중 하나를 **쉬움 또는 보통**으로 플레이해 패배하면 아주 쉬움을 해금한다. 두 해금은 영구 저장하되 Reset All에서 함께 초기화한다.
- **공통 확인 범위.** 메인 Options와 스커미시의 AI별 난이도 선택·실제 적용을 함께 점검한다. 기존 옵션·진행 자료의 난이도 의미를 보존하면서 새 해금 상태와 저장 형식을 네 판본에서 일치시킨다(네이티브 판본의 `options.cfg` 호환, 웹은 localStorage). 채취 유닛 수의 정수 처리도 같은 규칙으로 기록한다. 해금 조건의 미충족·다른 난이도·중단을 승리/패배로 잘못 취급하지 않는지 확인한다. **CP1485의 옛 시작 자금 가산은 CP1488에서 새 요구로 교정했다.** 실제 최종 미션 완주는 기존 사용자 확인 범위를 유지한다.

- [x] **CP-DIFF-1 수치·선택 UI 적용.** 위 5단계 계산을 적 AI와 간헐천에 연결하고 기본값·숨김 목록·스커미시 AI별 선택을 반영한다. 완료 기준: 단계별 계산·최소 1·보통 불변 및 실제 제품 호출 경로 확인.
- [x] **CP-DIFF-2 해금·저장·초기화.** 캠페인 결과와 플레이 당시 난이도로 두 해금을 판정하고 저장/재실행·Reset All·기존 설정 읽기를 연결한다. 완료 기준: 해금/비해금 조건과 영구 보존·초기화 검사.
- [x] **CP-DIFF-3 검증·다른 판본 인계.** 새 규칙의 집중 검사와 허용된 실제 화면 확인을 마치고 저장 형식·난이도 대응·검증 결과를 DN/WB/EL 인계에 반영한다. 완료 기준: [DN-DIFF-1~2](LEFT_JOBS.dotnetpj.md#next-user-requests-20261220)·[WB-DIFF-1~2·EL-DIFF-1](LEFT_JOBS.webpj.md#difficulty-system-change)가 따를 계약과 CPP 결과 기록.

<a id="font-weight-normal"></a>

### 0.18 다음 작업 — 한국어·일본어 글꼴 일반 굵기(cpppj·dotnetpj, 2026-12-20 사용자 요청)

**완료(1494~1495).** 한국어·일본어의 확장 글리프와 라틴 문자를 슬롯·스타일에 관계없이 일반 굵기400으로 바꾸고 별도 캐시를 사용한다. 집중55/55 및 한일 메뉴·도움말·브리핑·HUD·전체화면 등 실제 창10회 종료0·보호 자료 불변을 확인했다([1494](docs/exe/cpp-cjk-font-weight-1494-20261221.md)·[1495](docs/exe/cpp-cjk-regular-latin-1495-20261221.md)). 한국어·일본어를 선택한 경우 글꼴 weight를 **일반(Regular/Normal, 400)**으로 통일한다. 제목·본문·메뉴·도움말·브리핑·게임 HUD·옵션/메시지 창의 굵은 글꼴 선택과 합성 굵기를 점검한다. 다른 언어의 굵기는 유지한다. webpj·elecpj는 이미 적절한 굵기로 표시되므로 변경 대상에서 제외한다. 글꼴 파일은 계속 외부 `fonts/`를 사용한다.

- [x] **CP-FONT-1 일반 굵기 적용·확인.** 한국어 갈무리11의 굵은 파일/슬롯 선택과 일본어 가변 글꼴의 weight 지정 경로를 점검해 일반으로 맞춘다. 완료 기준: 한국어·일본어의 대표 화면을 창/전체화면에서 확인하고 다른 언어의 기존 표시와 레이아웃을 보존한다. 배율·확대 방식·고해상도 글자 층의 D8 보류와 구별한다.
- **dotnetpj 후속:** [DN-FONT-1](LEFT_JOBS.dotnetpj.md#next-user-requests-20261220). 완료(2.357: 모든 슬롯·스타일 weight 400·별도 캐시, 새 배포 ZIP의 한국어·일본어 창/전체화면 확인). 일본어 글꼴 종류의 결정(DN-LANG-3)은 별개로 남는다.

<a id="unit-production-cost-change"></a>

### 0.19 다음 작업 — 특정 유닛의 생산 비용 변경(추가 요청 5번, 네 판본 공통, 2026-12-21)

**플레이어 검증1496~1497·관리 원천 재검토1525 완료, AI 확인은 보류.** cpppj 10.78 제품의 두 단가를 TYPE 로딩에 반영하고 실제 튜토리얼 5 생산·배치 차감300/200 SP를 확인했다([근거](docs/exe/cpp-production-costs-1496-20261221.md)). 원본 자료·CD·분석용 로더는 유지한다. 1497에서 실제 생산 정보창 300/200 표시와 플레이어 부족·정확·초과 경계 6회 및 반복 검사 도구를 확인했다([근거](docs/exe/cpp-production-cost-validation-1497-20261221.md)). [다른 판본 이식 기준](docs/unit-production-cost-contract-20261221.md)을 인계했다. AI 생산 자금 관련 새 요청은 사용자가 이번에는 문서에만 반영하라고 했으므로 조사하지 않았다. cpppj·dotnetpj·webpj·elecpj 모두 다음 스톰파워 요구량을 적용한다.

| 유닛 | 기존 생산 비용 | 변경 생산 비용 |
| --- | --- | --- |
| Sun disc Thrower | 300 SP | **200 SP** |
| Stone Tower | 400 SP | **300 SP** |

- [ ] **CP-COST-1 비용 적용·검증·인계.** 제품 단가·플레이어 생산 표시/차감/경계와 다른 판본 인계는1496~1497 완료했다. **남음:** AI 생산 비용 적용 확인은 사용자 지시로 문서에만 등록한 [CP-AIPROD](#ai-production-funds)와 겹치므로 별도 진행 지시 전 보류한다. 과거 원본 400 SP에 고정된 `cpp_tutorial_five_production_smoke.py --output`은 역사 검증을 보존하며 최신 경계에는 `cpp_unit_cost_runtime_smoke.py`를 쓴다. **1525 사용자 재검토 완료:** 전용 ProductUnitCosts.h/시작 시 덮어쓰기를 제거하고 `assets/game-data/d/sunArcher.type`·`sunBlocker.type`의 기존 cost로 이관했다. 같은 일반 TYPE로 다른 유닛도 관리한다. CPP 개발/새 ZIP의 실제 경계12회, 값형/Native TYPE·배포 전수 확인. [관리 방법](docs/testing/cpp-unit-cost-resources-1525-20261221.md)
- **다른 판본의 다음 작업:** [DN-COST-1](LEFT_JOBS.dotnetpj.md#next-user-requests-20261220)·[WB-COST-1·EL-COST-1](LEFT_JOBS.webpj.md#unit-production-cost-change). CPP 제품은1496에서 적용하고 이식 기준을 등록했다. 다른 판본도 플레이어 생산의 적용·검증을 마쳤다(DN 2.365, WB/EL E2827·E2829).

<a id="ai-production-funds"></a>

### 0.20 사용자 요청 — 적 AI의 스톰파워 부족 생산 조사(네 판본 공통, 2026-12-21)

**문서 등록만 완료, 조사·구현·검증은 미착수다. 사용자의 별도 진행 지시 전에는 이 새 항목에 착수하지 않는다.** 적 인공지능이 현재 스톰파워가 부족한데도 유닛을 생산할 수 있는 경로가 있는지 cpppj·dotnetpj·webpj·elecpj 모두 조사한다. 발견하면 필요한 스톰파워가 부족할 때는 생산할 수 없도록 막는다. 기존 D12의 AI 수송 유닛 배치 위치 에너지 검사는 별개이며, 이전 완료 기록을 이 생산 자금 조사 완료로 취급하지 않는다.

- [ ] **CP-AIPROD-1 생산 경로·자금 조사.** 적 AI의 생산 결정부터 실제 생산 요청·비용 조회·잔액 확인과 차감까지 원본 디컴파일 및 제품 경로를 추적하고, 생산 대기 중 잔액 변화와 소유자별 자금도 확인해 부족한 자금으로 생산되는 경우의 재현 여부와 근거를 기록한다. 원본과 차이가 없어도 사용자의 명시 요구에 따라 필요한 경우 수정한다.
- [ ] **CP-AIPROD-2 차단·검증·인계.** 문제가 발견되면 실제 생산 시점의 해당 AI 자금과 해당 유닛의 유효 비용을 검사해 부족 시 생산·차감이 발생하지 않도록 고친다. 충분한 경우의 정상 생산·정확한 차감 및 다른 플레이어 동작을 보존한다. 완료 기준: 부족/정확히 일치/충분의 경계, 대기 중 잔액 변동, 서로 다른 AI 소유자, 수정된 실제 제품 호출 경로를 검사하고 허용 범위에서 실제 게임의 생산을 확인한다. 발견되지 않았다면 그 근거와 검사 결과를 기록한다. 결과와 계약을 다른 판본에 인계한다.
- **다른 판본:** [DN-AIPROD-1](LEFT_JOBS.dotnetpj.md#ai-production-funds)·[WB-AIPROD-1·EL-AIPROD-1](LEFT_JOBS.webpj.md#ai-production-funds). webpj·elecpj는 조사·차단을 마쳤다(E2844~E2854: 최종 배치의 현재 자기 예산 관문·업그레이드 중복 청구 차단). DN은 별도 진행 지시 전 보류다.

<a id="dist-scripts-20261223"></a>

### 0.21 다음 작업 — 판본별 배포 스크립트 3종(2026-12-23 AGENTS `d606a6e16`)

**dotnetpj 항목은 완료([2.395](docs/dotnet-canon-2395-20261223.md)), webpj·elecpj 두 항목은 문서 등록만 한 상태다.** 새 요구는 판본별 배포 스크립트이고 cpppj에는 새 요구가 없다. 루트 [`package-source.bat`](docs/source-distribution.md)는 네 서브프로젝트를 함께 배치하는 도구라서 "해당 판본의 빌드에 필요한 것만"이라는 새 요구를 채우지 않는다.

| 판본 | 요구 | 작업 ID |
| --- | --- | --- |
| dotnetpj | 소스코드 배포판 생성 스크립트 bat/sh. dotnetpj 빌드에 필요한 소스·에셋·문서만 담고 바이너리·기존 게임·다른 서브프로젝트 전용 파일은 제외 | [DN-SRCPKG-1](LEFT_JOBS.dotnetpj.md#dist-scripts-20261223) |
| webpj | 배포 ZIP 생성 스크립트 bat/sh. 저장 경로 입력과 전체/축소(번들 전 js·`debug.html` 제외) 선택 | [WB-ZIPPKG-1](LEFT_JOBS.webpj.md#dist-scripts-20261223) |
| elecpj | 소스코드 배포판 생성 스크립트 bat/sh. elecpj 빌드에 필요한 소스·에셋·문서만 담고 바이너리·기존 게임·다른 서브프로젝트 전용 파일은 제외 | [EL-SRCPKG-1](LEFT_JOBS.webpj.md#dist-scripts-20261223) |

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
| 사용자 제보1444 | 캠페인3-3 아크 스파이어가 워크샾 파괴 뒤 생긴 Dude(TYPE70)의 정상0×0 발자국을 이웃 중심 조회(`RawSquidNeighbors::ReadObject`)에서 거부하던 복원 오류 수정(하한1→0, 음수·초과·비유한 거부 유지). 실제 Vicious 3조합150초 재현/수정2/2·이웃 자료5/5·재빌드(창 없는 실제 Session/Kernel 검사). WB/EL E1611·DN1.565~1.576·실제 회귀2.223 반영. [근거](docs/arc-spire-zero-footprint-20261202.md) |
| LAN 후속1446~1447 | UDP 첫 bind 공유·strict compact 지연 복제·메타 그림 공통 삭제 결선. Release·집중13/13·실제 Native 발견/내부 서버 실행 두 Client 종료0·기존 직접 대기실 두 종료0·수정 전 R 음성 대조·보호2,816파일 불변. [1446](docs/exe/cpp-lan-udp-reuse-1446-20261205.md)·[1447](docs/exe/cpp-lan-udp-reuse-1447-20261205.md) |
| WB 대조 교정1448 | Electron E1774의 CPP 대조에서 찾은 LAN 일반 Login layout2의 Surrounded 중앙섬 읽기 실패(영역 표만 읽으면서 전체 Fort child 검사에 걸림)를 독립 `ReadFortWorldTerritory`로 교정했다. 기존 전체 child 검사·원본534입력·CD 깊이 순서 유지, Release·집중4/4·실제 CPP16사례/WB 집중20 일치(창 없는 검사). WB/EL E1774 반영, DN은 1.753부터 정적 영역 읽기라 결함 없음(base 갱신·진단 차이 대조 [DN-CP1448-1](LEFT_JOBS.dotnetpj.md#dn-cp1448-territory)). [1448](docs/exe/cpp-surrounded-territory-reader-1448-20261206.md) |
| 길게 누르기1450~1456 | 2026-12-06 사용자 요구 CP-LPRC-1~4: 판정·계약1450, 설정·메인 Options1451, 입력 변환1452, 마우스 물리 입력24사례(월드12·UI/회귀6·편집3·로컬 TCP 메타3)1453~1456. 메타 링 기본 이름 조회가 전투 AI 설치를 요구하던 복원 오류를 같은 현재 Pool/TYPE·언어/설정 치환 대여로 교정(새/기존 집중2/2·Release). DN/WB/EL 후속 등록. [0.13](#long-press-right-click)·[1456](docs/exe/cpp-long-press-meta-1456-20261207.md) |
| 사용자 제보 점검1458~1462 | 전체 보내기 점검1458(재현 안 됨·제품 변경 없음, CP-SENDALL-2 미적용), AI 에너지 원본 대조1459(원본에도 배치 직전 재검사 없음), 사용자 승인에 따른 원본과의 의도적 차이로 배치 직전 에너지 재검사1460·D12 수송 유닛 본섬 배치 에너지 검사1461, MOD 공개 SP 사본 정수화1462. 모두 Release 빌드·제품/실제 실행 종료0(실제 Session AI27중 기존 AiCarrierActions 실패1 유지). [0.14](#user-reports-20261210)·[1458](docs/exe/cpp-sendall-1458-20261210.md)·[1459](docs/exe/cpp-ai-energy-1459-20261210.md)·[1460](docs/exe/cpp-ai-energy-recheck-1460-20261210.md)·[1461](docs/exe/cpp-ai-collector-energy-1461-20261210.md)·[1462](docs/exe/cpp-mod-sp-snapshot-1462-20261210.md) |
| 생산 덱1464~1465 | 원본 x86/C++196입력·집중20/20·실제 편집5화면/일반 생산. 실제 유닛24개 초과 최소2열은 원본과의 승인된 차이이며 DN/WB/EL 후속 등록. [공통 규칙·근거](docs/production-deck-columns-20261212.md) |
| LAN 운반체1467~1471 | 운반체 송신·도착·정지·사제 이동을 복사해 둔 값이 아닌 현재 권한/모드/TYPE로 조회(실제 세 Client 원격 수입 SP+200). WB/EL E2301~E2332 반영, DN은 같은 결함 없음. [1467](docs/exe/cpp-current-carrier-sender-1467-20261215.md)·[1468](docs/exe/cpp-carrier-arrival-authority-1468-20261215.md)·[1470](docs/exe/cpp-motion-current-authority-1470-20261215.md)·[1471](docs/exe/cpp-priest-current-modes-1471-20261215.md) |
| 시작 화면·Edit 장부1472 | 향상 모드 스플래시 즉시 출력·초기 로딩 그림·폴더 이동 뒤 Edit 장부 교정. DN 2.213~2.214·EL 반영. [1472](docs/exe/cpp-startup-editor-fixes-1472-20261216.md) |
| 최종 엔딩·취소 복귀1473~1480 | [0.15](#final-campaign-ending)·[0.16](#multiplayer-cancel-return) |
| 선택 기능 | 종전 난이도·스커미시·AA/FSR·출력 프레임 기본/향상·QuickJS 엔진과 모딩 구현 완료. 최신 난이도 변경은 [CP-DIFF-1~3](#difficulty-system-change) 미착수다. CD10.72는 메뉴까지 확인 후 보류([CD-R1~R4](#cd1072-resume)). [단계별 잔여](#stages) |

<a id="bugs"></a>

### 1.1 알려진 버그

판정34건: 수정10·기반영1·미재현4·해당없음1·D4 정보 필요12·MP 미수정6이다. [NB01~34 현황표](docs/exe/cpp-known-bugs-status-20261111.md)가 근거·재현 조건의 기준이다. NB04/NB29 공식은D5, 새로운 제보는 해당 행을 다시 연다. 사용자 지시로1339에서 NB18의 잘못된 주문1 검사를 실제 운반물0x20으로 교정했고 원본과 같은 주문 보유 골렘 포획/Drop을 확인했다. [1339](docs/exe/cpp-spell-capture-1339-20261124.md) 목록 밖 사용자 제보로1444에서 아크 스파이어0×0 Dude 빔 예외(원본 결함이 아닌 복원 검증 조건 오류)를 고쳤다([1절](#done), DN1.565~1.576 반영). 1448에서는 WB E1774 대조로 찾은 Surrounded 중앙섬 영역 읽기 관문 오류(원본 결함이 아닌 복원 오류)를 고쳤다([1절](#done)). 1456에서는 길게 누르기 실제 검증 중 찾은 메타 링 기본 이름 조회 오류(전투 전용 장치 의존, 복원 오류)를 고쳤다(DN-CP1456-1·WB/EL-CP1456-1 후속).

<a id="cp-nsinfo"></a>

- [x] **CP-NSINFO-1 메타 정보창 좌우 태그/재부착(1500·1519).** 1500에서 원본 주소의 왼쪽25/오른쪽26 대응을 교정했다. 1519에서 정렬 뒤 재부착 순환 종료를 실제로 재현하고 UI 어댑터가 정상 재부착 명령을 소비하도록 고쳤다(독립 원문 반환/fixture 유지). 실제 R 메타 두 Client에서 Map Size 왼쪽 변경·색 오른쪽 변경·상대 오른쪽 추방 확인/No·정렬2→1→2·제외 TYPE71 추가/제거·옵션87BYTE 일치·양쪽 종료0, 집중256/256이다. EL은 E2779의 같은 대응이 이미 있고 DN은 DN-CP1500-1에 등록했다. [근거](docs/testing/cpp-meta-info-1519-20261221.md)

<a id="mp-bugs"></a>

**다음 작업 — 멀티 버그 선행(CP-MPBUG-1~5, 2026-12-18 사용자 요청 등록).** elecpj [EL-10-02~07](LEFT_JOBS.webpj.md#el-10b)은 cpppj에 옮길 수정 코드가 없어 먼저 cpppj에서 원인을 판정해야 한다. 지금까지는 "MP 실행 확인 시 재개"로 남겼으나, 1364~1380에서 로컬 TCP 실행이 가능해졌고 옛 MP 실행 제외는 적용하지 않는다(5절). HJOW-Athlon에서 격리 `NETSTORM_USER_DATA`로 두 실행본을 띄워 진행할 수 있다. 사용자 제한 검사(사제 포획/희생·특정 적 공격·승리)가 필요한 확인은 제외하고 남긴다. 각 항목의 공통 완료 기준은 **재현 또는 미재현의 판정 기록**이며, 재현되면 수정·집중 검사·[NB 현황표](docs/exe/cpp-known-bugs-status-20261111.md) 갱신까지 한다. 판정·수정이 끝난 항목만 대응 EL 항목의 착수 선행을 해소한다.

- [x] **CP-MPBUG-1 NB12 시작 중 입력(1518).** 실제 R 메타 두 참가자에서 활성 `BATTLE :nativepending` 입력 후 준비/Start Battle을 실행했다. 채팅 없는 대조로도 발생한 별개 Core 검사 오류를 원본 phase29/33의 NULL 계약에 맞춰 교정했다. 최종 입력 실행은 양쪽 전투 로그인14·입력 정리·정상 종료0으로 이 조건에서 현행 미재현이다. 집중45/45. 종료 시차로 재접속을 읽은 첫 실행도 원시에 보존했다. EL-10-02의 판정 선행은 해소했으며 EL의 같은 Core 검사는 EL-CP1518-1로 등록했다. [근거](docs/testing/cpp-native-core-1518-20261221.md)
- [x] **CP-MPBUG-2 NB15 원격 애시드 바리케이드 회전(1520).** 격리 Fort의 실제 GetTechnology145/76·일반 TCP 로그인·상대의 정상 송금·레인 워크샾 생산 등록·레인 제네레이터 공급을 거쳐 두 시설을 배치했다. 서로 다른 무작위 섬2회에서 양쪽 동일 SID/좌표/HP700·각 시설 프레임 변화·호스트1/1 및 원격0/0 역할·정상 종료0을 확인해 현행 미재현이다. 최종 도구는 완성 후에만 회전 표본을 수집한다. 자연 기술 획득·실물 LAN·교전은 별도다. EL-10-03의 CPP 판정 선행은 해소하며 제품1519를 유지한다. [근거](docs/testing/cpp-lan-acid-1520-20261221.md)
- [x] **CP-MPBUG-3 NB16·NB17 원격 벌프 줍기·내려놓기(1521~1522).** 실제 생산·다리 연결·채집·Pickup0x4f로 내용물/바닥 객체의 원격 반영을 확인해 두 원증상은 이 조건에서 현행 미재현이다. 1521의 별도 Drop SP 불일치는1522에서 서버 +22 지급 억제를 기존8바이트0x2e의 상위 플래그4000으로 보존해 고쳤다(11.01 의미 확장, 구형 Client 미보장). 같은 실제 TCP 왕복의 두 번 Drop에도 양쪽1600SP·같은 Form/결정, 집중659/659·양쪽 정상 종료0. 기존 원문 몸체/fixture는 유지하며 DN-CP1522-1·EL-10-05에 같은 의미의 미반영 후속을 등록했다. [근거](docs/testing/cpp-lan-carrier-1522-20261221.md) → EL-10-04/05 CPP 선행 해소
- [x] **CP-MPBUG-4 NB30 호스트 종료 시 fort 보존(1526~1528).** 1526은 시작 완료 전 불완전 복구 게시를 차단했고1527은 안내 조회를 독립 출력으로 바꿨다. 1528은 Native Ready/Begin/활동 방송을 기존 현재 Player/Registry/Source 장치로 연결했다. 최종 실제 양쪽 시작·64h 수신4/12회·976BYTE 체크포인트/디스크/재읽기 Core12·7·1 및14·5·2 일치·정상 종료0을 확인했다. 부분 Fort1/2 상실에서도 원래11·7·1 및13·5·2가 보존돼 NB30을 이 로컬 TCP 조건에서 마감한다. 원문7/7·인접193/193, 당시 로그인 기존2사례·4체크도1541에서 교정해 로그인19/19·1545 기본 전체 통과했다. EL-10-06의 CPP 판정 선행 해소, EL 자체 이식/검증은 남는다. [1528](docs/testing/cpp-native-begin-1528-20261221.md)·[1527](docs/testing/cpp-fort-inspection-1527-20261221.md)·[1526](docs/testing/cpp-native-fort-stats-1526-20261221.md)
- [ ] **CP-MPBUG-5 NB34 원격 HP 표시 — 허용 범위1529 완료, 자연 교전은 사용자 확인.** 최대HP5000의 BYTE HP0→4864/255→5119를 공통 writer/압축 수신/표시에서 재현·수정했다(원본에도 있는 결함의11.01 의도적 수정, 패킷/저장 형식 불변). 새 HP2사례30왕복·표시5사례 통과, 실제 두 TCP 실행의 훨리베이스 건설 중간값/HP200 유지·네 게임 종료0이다. 최대HP200의 원래 교전/회복 제보까지 해결했다고 보지 않으며, 원격 화면의 HP 막대 육안·자연 적 공격은0.3 사용자 확인으로 남긴다. 이 확인을 기다리며 자동 작업을 멈추지 않고 CP-REG-2/3/7을 잇는다. EL-10-07의 이식 가능한 공통 수정은 생겼으나 EL 자체 검증과 원증상 판정은 남는다. [근거](docs/testing/cpp-lan-hp-1529-20261221.md)

<a id="cp-reg"></a>

**2026-12-18 전체 회귀 실패(CP-REG, 1481에서 기록·2026-12-20 정리에서 작업으로 등록).** 제품1479(CP1480과 같은 EXE)에서 Release 빌드·모드 실제 창14/14·구름2/2·QuickJS6/6은 통과했고 아래가 실패했다. 사례 이름·수치는 [결과 JSON](docs/testing/cpp-regression-20261218-results.json), 원시 로그는 [증거 압축파일](docs/testing/cpp-regression-20261218-evidence.zip)과 `extracted/cpp-regression-20261218`(Git 제외)에 있다. 공통 규칙: 변경 전 제품에서도 같은 실패였는지([4.2 기준선](#baselines)) 먼저 대조하고, 제품 결함이면 고치고 검사 쪽 문제면 근거를 적어 기대값을 교정한다. 단언을 약화해 통과시키지 않는다.

- [x] **CP-REG-1 주 CTest 비정상 종료(1514).** 건설 표시의 검사 TYPE 표를 교정하고 제품의 Form 생성 전 예외 정리를 같은 Host/Kernel 반납으로 수정했다. 첫 재실행의 후반 종료는 `ConnectionCleanup_ClientLongTablesPreserveAddressAndCurrentValues`가 남긴 가짜 토큰이 원인이어서 검사 입력을 정상/예외 모두 복원했다. 집중20/20, 후반1,626사례 추가 종료 없음, 기본 CTest 전체5,484사례가312.52초에 정상적으로 끝나 5,407통과·77실패사례·237실패체크를 확정했다(CTest exit8, 전체 통과 아님). 보호2,817파일·실제 사용자 저장 폴더 불변. [원인·검증·남은 목록](docs/testing/cpp-construction-cleanup-1514-20261221.md)·[결과 JSON](docs/testing/cpp-construction-cleanup-1514-20261221-results.json)
- [x] **CP-REG-2 월드 생성·Guide 묶음 — 최초27사례 모두 마감(1530~1535).** 공유 수명7·Guide Source5·실제 입력2·대상색/생산 설정10·다이스/윈드 타워 입력2·전진 전술1을 검사 계약/옛 기대/입력 준비로 판정·교정했다(제품1529 유지). 최종 공식 월드333/Guide319 전체 실패0·최초27이름 모두 포함·전진 신전HP5000→0/flags3 재현을 확인했다. 이후 CP-REG-3/7도 마감했고1545 기본 CTest 전체5,494/5,494 통과했다. [종합 결과와 단계별 근거](docs/testing/cpp-forward-plan-1535-20261221.md)·[최신 결과](docs/testing/cpp-forward-plan-1535-20261221-results.json)
- [x] **CP-REG-2a 공유 수명7사례(1530).** 장기 표면의 동일 Template owner, 외부 Kernel 보존/검사 수명 안 반납, 실제 Host에 속한 소멸 관측자, 메타 삭제의 진짜 shared Runtime 공개를 연결했다. 원래 주소/세대/AI·Player·Deck/실제 삭제 단언을 유지했다.
- [x] **CP-REG-2b Guide 실제 Source5사례(1531).** 실제 Composite/Source 공개·전체 shared World owner와 미션 사이 실제 Flush/Poll 종료 통지 소비를 연결했다. 노드1/9의 Source 동일성을 추가 대조하고 기존 세 번 전환·Guide 종료 뒤 World/입력/AI 수명 단언을 유지했다. 5사례 통과·두 집중 전체에서 해당 실패 제거, NULL pin/가짜 owner 우회 없음.
- [x] **CP-REG-2c 표시/생산 등15사례 마감(1532~1535).** 실제 입력2·대상색/설정10·다이스/윈드 타워2·전진 전술1 완료. 마지막 전진 공략은 원문 주변 순회의 실제 접점과 공급 경계를 대조해 캐논 공간/추가 제네레이터를 준비했으며 게임 판정과 기존 자연 신전 파괴 단언을 유지했다. 다음 자동 작업은 CP-REG-3이다.
- [x] **CP-REG-3 Pop·사제·건설 최초19사례 모두 마감(1515·1536~1538).** 룬1·실제 Pop 송신11·건설3·기타4를 검사 장치/옛 기대/입력 준비로 판정·교정했다. 제품1529 유지·현재 Pop 전체1184/1184·최초19이름 모두 등록/실제 통과 확인. 건설/원격HP 집중18/18도1537 통과. 이후 CP-REG-7도 마감했고1545 기본 CTest 전체5,494/5,494 통과했다. [종합 판정](docs/testing/cpp-pop-remainder-1538-20261221.md)·[결과 JSON](docs/testing/cpp-pop-remainder-1538-20261221-results.json)
- [x] **CP-REG-3a 룬/건설 소유권 검사(1515).** 원래 Pop 목록의 룬1건과 소유권 대상의 ClientBalloon/룬2건은 옛 기대/송신 관측 누락을 교정해657/657·주 룬2/2 통과. [1515](docs/testing/cpp-regression-expectations-1515-20261221.md)
- [x] **CP-REG-3b 실제 Pop 송신 장치11사례(1536).** 사제9·프레임1·다이스1의 송신 SID/플래그/void 해제·CD 미송신 관측을 추가하고 기존 HP·프레임·수명·전체 삭제 단언까지 통과했다. 클라이언트 SID5 다이스 미송신과 서버 제단 송신을 원문 규칙으로 구별했다.
- [x] **CP-REG-3c 건설 데이터3사례/23체크 마감(1537).** 1031의 순차 쓰기·DWORD PID 실제 클래스 조회·부모0 공통 부착 계약과 옛 검사를 대조해 교정했다. 읽기0..30 prefix 쓰기/패킷 불변과 PATCH 부모0 반환/CD intoSid 정상 복귀 뒤 링크 기록을 추가 대조했다. 세 PE 동결5340행·실제 Host/수신/지연 완료·원격HP/막대 포함18/18, 제품 몸체/fixture 불변. [1537](docs/testing/cpp-construction-contracts-1537-20261221.md)
- [x] **CP-REG-3d 기타4사례 마감(1538).** 내장 Form 생성자 메타데이터·Player 실제 Form 삭제/부모 링크 반납·NULL 수신기와 선택된 지연 FIFO 거부·CD 변형별 고정 TYPE/각2세대 Storage 대여로 교정했다. packed count/초기 Regular/길이·예외/진단 뒤 실제 raw·공간·종속 분리 단언을 유지했다. 개별4/4와 Pop 전체1184/1184 통과. 다음은 CP-REG-7이다.
- [x] **CP-REG-4 작은 실패 셋(1501).** 검사에서 실제 채팅 Source를 공개하고 이미 구현된 메시지 종류의 오래된 미지원 입력을 교체했다. MOD 공통 원문은 Windows 체크아웃에서도 LF가 유지되도록 고정했다. 단언을 유지한 세 대상이 각각 69/69·75/75·13/13 통과했다. [판정](docs/testing/cpp-regression-small-1501-20261221.md)
- [x] **CP-REG-5 편집 창 검사(1505).** 실패 원인은 `fortSpec`이 가리키는 사본 `d/title950/TEST01.fort` 미준비였다. 도구의 `--prepare-fixture`로 격리 사본을 만들고 실제 편집·Test Battle·복귀·종료0을 확인했다. 긴 목록 스크롤 전체 검증은 이 시험 범위가 아니다. [근거](docs/testing/cpp-editor-regression-1505-20261221.md)
- [x] **CP-REG-6 ZIP 검증 도구의 미대응516개(1502).** 원천 경로와 세 생성 문서의 변환 검증을 연결했다. 최신 ZIP 2,137항목 전수 대조가 통과했고 수정 파일·생성 문서의 변조도 검출했다. [근거](docs/exe/cpp-package-1502-20261221.md)
- [x] **CP-REG-7 주 검사 추가31사례 모두 마감(1539~1544).** Kernel15·공유 Session4·패킷3·Storage2·기타 경계4·UI3를 검사 장치/옛 기대로 판정·교정했다. 제품1529 유지·최초31이름 모두 등록/실행/통과, 인접 UI33/33. 기본 CTest 전체도1545에서5,494/5,494 통과했다. [최신 판정](docs/testing/cpp-ui-contracts-1544-20261221.md)·[전후 결과](docs/testing/cpp-ui-contracts-1544-20261221-results.json)
- [x] **CP-REG-7a Kernel15사례(1539).** 같은 현재 데모 게이트를 실제 로그인 전에 연결해 원래400프레임·로컬AI·펜스/포스필드·깊이0 단언까지 통과했다. 제품1529 유지.
- [x] **CP-REG-7b 공유 Session 수명4사례(1540).** GameWorldSelectionGlobals1·ProcessHostSession3에 같은 장기 표면의 동일 Template/직렬화 깊이 owner를 결합했다. 기존 실제 Client Kernel/PID 재사용·잔류 보존·부분 생성/Load 실패의 현재 바인딩만 정리·선택 전역/권한 단언을 유지해4/4, 인접 실제 State 정리1/1 통과. 제품1529 유지. [1540](docs/testing/cpp-session-owner-1540-20261221.md)
- [x] **CP-REG-7c 패킷3사례(1541).** 구현된 simulconnect/전투섬 선택과 가변 mutable/fixed 방향전용 observer 등록의 옛 기대를 교정했다. 실제 부분효과/Ready bytes·수신방향무변경·송신길이WORD/나머지불변·선택진단누락거부를 유지/추가하고 로그인19/19·서버2/2 통과. 1528의 기존 로그인2사례/4체크도 제거됐다. 원본48/157/187 입력과 제품1529 불변. [1541](docs/testing/cpp-packet-contracts-1541-20261221.md)
- [x] **CP-REG-7d Storage2사례(1542).** 1175의 장기 공통 장부와 prepared 보존·같은 Player 현재 getter 재사용 계약으로 옛 지역 기대를 교정했다. 모든 장기 값/주소·일반fresh/Native255분리·실제Player base재할당/Append·중복Bind거부/반복Reuse보존을 확인해2건 및 저장소전체20/20 통과. 제품1529 유지. [1542](docs/testing/cpp-storage-contracts-1542-20261221.md)
- [x] **CP-REG-7e 기타 경계4사례(1543).** Form 생성자 입력·실제 Pop 송신 장치·구현된 recorder·독립 Session 진단으로 교정했다. 원래 부분효과/링크/기술 선행저장 단언을 유지하고 인접14/14 통과. [1543](docs/testing/cpp-regression-boundaries-1543-20261221.md)
- [x] **CP-REG-7f UI3사례(1544).** CPP1335의 마나25 보충/별칭·NB08 전체 목록 삽입·Present 표식 소비로 옛 기대를 교정했다. 보호 CD25레코드/앞8그림·원문picture138/메타128행·물리 잔류·실제 Present1회 대조, 인접33/33 통과. [1544](docs/testing/cpp-ui-contracts-1544-20261221.md)
- [x] **CP-REG-8 현재 기본 CTest 전체 재집계(1545).** 실제 등록/완료5,494이름의 순서까지 일치·5,494/5,494통과·실패 체크0·CTest 종료0. 최초77실패 이름 모두 같은 전수 실행에서 통과, 보호2,817·사용자 폴더·제품 불변. focused131/GUI전체/자연플레이의 새 전수 확인은 아니다. [1545](docs/testing/cpp-regression-final-1545-20261221.md)·[결과](docs/testing/cpp-regression-final-1545-20261221-results.json)

<a id="cp-zip"></a>

- [x] **CP-ZIP-1 최종 배포 ZIP(1546).** 동일 게임 소스를 최신 의존성으로 재빌드한 제품1546/11.01, ZIP2,139항목 전수/압축 해제/실행 뒤 설치 전파일 불변. 생산 자금 경계6회·동봉 관찰MOD2개·실제 게임8/8 종료0·CLI/QuickJS6/6. 보호2,817·실제 사용자 폴더·보존한6ZIP 불변. [최신 ZIP/해시](docs/testing/cpp-final-package-1546-20261221.md)·[결과](docs/testing/cpp-final-package-1546-20261221-results.json)

<a id="cp-skm"></a>

- [x] **CP-SKM-1 스커미시 시작 섬 후보 2건(1503~1504).** `sh3_n_2`·`tnron51` 각 4번 영역에서 사제의 지면 밖 생성과 지면 방향 이동 불능을 실제 확인해 후보와 재생성 규칙에서 제외했다. 대조 섬과 수정 제품의 실제 사제 이동·종료0, 스커미시 검사 13/13·후보표 재생성 일치를 확인했다. [1503](docs/exe/cpp-skirmish-island-1503-20261221.md) · [1504](docs/exe/cpp-skirmish-island-1504-20261221.md) · [WB 인계](LEFT_JOBS.webpj.md#wb-skm)

<a id="lang"></a>

## 2. 언어 지원 — 총6개 언어 구현·검증

### 2.1 일본어 본문 번역(D3) 완료 범위

일본어 UI(509키+보완23키)·공식43본문·도움말128고유 주제/138앵커를1333~1361에 번역하고 최종 관문1362(용어 대조·언어52/채팅6검사·ZIP1,480항목·압축 해제본 실제GUI2회)를 통과했다. 새 본문은 `assets/lang/japanese/d/`(UTF-8 BOM)에 두며 없는 파일은 영어 대체를 유지한다. 단위 기준은 [번역판](docs/exe/cpp-japanese-translation-20261123.md), 묶음 요약은 [1절](#done)이다. 1340~1362 세부 단위 체크와 단위 공통 완료 기준은 [1370 보관본](LEFT_JOBS.old.md#archive-20261126-through-1370) 2절에 있다.

- 남은 것: 사람 문장·라이선스 저작권 줄 검수와 물리 IME([0.3](#user-checks)). 독일어·프랑스어·스페인어는 아래1392~1394 완료 근거를 따르며, webpj·dotnetpj의13차 반영은 각 인계 문서를 따른다.

<a id="language-expansion"></a>

### 2.2 6개 언어 공통 자료 — CP1392~1394·WB E1504 완료, DN 2.316 연결·번역 누락 남음(2026-11-29 사용자 결정)

cpppj·webpj·dotnetpj의 지원 목표는 **영어·한국어·일본어·독일어·프랑스어·스페인어**다. cpppj가 원천 조사(1392)·공통 자료/제품 연결(1393)·배포(1394)를, webpj가 E1504를, dotnetpj가 2.316에서 연결했다(번역 누락 [DN-OPTTR-1](LEFT_JOBS.dotnetpj.md#user-reports-20261220) 남음). 2026-12-20에는 LAN 전용27문구를 네 언어(일본어·독일어·프랑스어·스페인어) 공통 자료에 더했다(E2807). AGENTS.md는 수정하지 않는다. [원천·구현·검증](docs/language-expansion-20261129.md)·[조사 JSON](docs/language-source-audit-20261129.json)

- **원천 판정.** `originalCD`(10.72)·`originals`(10.78)의 TAFF 전수와 느슨한 파일·PE 리소스를 실행 없이 조사했다. 독일어는 실제 번역이 있어 현행10.78 대응 문구를 우선 재사용했고, 프랑스어·스페인어의 config/xlat는 게임과 무관한 시험 자료라 재사용을 거부한 뒤 번역했다. 한국어·일본어는 원본 자료가 없어 기존 공통 번역을 유지한다. 언어 선택지나 파일 존재만으로 번역 완료를 판정하지 않는다.
- **공통 자료.** `assets/lang/{german,french,spanish}/`에 언어별 공식43본문(합129)·UI579키·문장 캐시(`phrases.json`)·출처(`provenance.json`)가 있고 용어 교정은 `assets/lang/european-overrides.json`이다. 새 번역은 기계 번역 뒤 주요 용어를 교정한 것이며 사람 문장 교정 완료가 아니다. 번역 서비스 접속은 개발 도구의 `--translate`뿐이고 게임 실행에는 새 외부 접속이 없다. 재생성 명령은 근거 문서를 따른다.
- **세 프로젝트가 지킬 계약.** 기존 언어 번호(영어0/1·프랑스어2·독일어3·스페인어4·일본어5·한국어7)와 기존 설정을 보존한다. 공식 번들이 원본 TAFF의 유럽어 시험/구판 본문보다 우선하고, 누락 파일/키는 영어 대체를 유지하되 영어 대체를 번역 완료로 세지 않는다. 대본의 명령·초기값·진행 조건·치환자·그림·링크는 현행10.78 기준을 보존하며 CD판 대본을 통째로 이식하지 않는다. 11.01 추가 문구(Options·Credits/About·난이도·스커미시·Reset All·출력 모드·튜토리얼 조건 안내39키)도 공통 자료를 쓴다.
- **글꼴.** 독일어·프랑스어·스페인어의 악센트·ß·œ·ñ·¿·¡는 원본 비트맵 글꼴의 모든 사용 슬롯에 그림이 있어 그대로 쓴다. 한국어 갈무리11·일본어 글꼴 정책은 유지하며 CP/DN은 실행 파일 옆 외부 `fonts/`, WB는 제공 WOFF2 또는 WOFF2가 없는 글꼴의 Google Fonts CDN 규칙을 따른다(AGENTS `309ffd034` 뒤에도 2026-12-02 사용자 결정으로 유지). EL은 오프라인 실행을 위해 모든 글꼴을 배포판 `fonts/`에 내장하고 CDN을 쓰지 않는다(2026-12-01 사용자 결정 WB D-EL-4, AGENTS 공통 글꼴 줄도 `309ffd034`에서 같은 내용으로 바뀜).
- **2026-12-19 교정.** 스페인어 `Quit`의 `Dejar de fumar`(금연하다)를 `Salir`로 고쳤다(`european-overrides.json`의 낱말·전투 중 종료 문장·제목 보정 `bodyFixes`, `tools/build_european_languages.py --write`와 `webpj/tools/prepare-assets.js`로 재생성).

<a id="cp-lang-6"></a>

- [x] **CP-LANG-6 독일어 오역 2건(1506).** `Quit`·저장 없이 종료 확인을 교정하고 공통 자료·웹 공개 사본을 재생성했다. 자산·웹/Electron 관련 검사와 공유 경계가 통과했다. [근거](docs/language-german-quit-1506-20261221.md)
- [x] **CP-LANG-7 LAN 전용27문구 한국어 추가(1507).** 웹 표와 같은 값을 공통표에 추가하고 한국어·독일어 실제 TCP 두 참가자의 LAN 선택·대기실·정상 종료를 확인했다. 공통·웹 27개 값 일치 검사와 cpppj 언어 검사 통과. dotnetpj 별도 화면은 미실행이다. [근거](docs/language-korean-lan-1507-20261221.md)
- [x] **CP-LANG-8 우클릭 메뉴의 `View Netstorm Knowledge`(1508).** 다섯 언어 공통표와 웹/Electron 공개 자료에 추가하고 한국어 실제 사제 우클릭 메뉴 및 각 언어 자산을 확인했다. dotnetpj 화면 검증은 별도 인계. [근거](docs/language-knowledge-menu-1508-20261221.md)
- **남은 것.** 모국어 문장 교정·물리 입력([0.3](#user-checks))이다. DN은2.316에서 6개 언어를 연결했고, 배포판 제보의 메인 옵션 메뉴 번역 누락은 2.354에서 고쳐 2.370·2.377 배포 ZIP으로 확인했다. 워크샾·유닛·다리 우클릭 메뉴와 게임 중 옵션은 남았다([DN-OPTTR-1](LEFT_JOBS.dotnetpj.md#user-reports-20261220)). DN 2.370이 공통표에 해상도 메뉴 행을 더했지만 웹 공개 사본을 다시 만들지 않아 `npm --prefix webpj run check-assets`가 실패한다(WB-L13-06).

### 2.2a 공통 번역·표시에서 본 문제(DN 2.387, 2026-12-23)

- [ ] **프랑스어 음량 항목 번역.** `assets/lang/french/phrases.json`의 `Volume 1`~`Volume 5`가 `Tome 1`~`Tome 5`(책의 권)다. 완료 기준: 음량을 뜻하는 말로 고치고 생성물(`xlat.french`)과 세 구현의 검사를 맞춘다.
- [ ] **cpppj 1546의 해상도 목록 `×`.** 한국어·일본어 배포판에서 `640 ? 480`처럼 나온다. 완료 기준: 현재 소스로 확인해 `×`가 보이게 하거나 이미 고쳐졌음을 기록한다.
- [ ] **캠페인 선택 창의 잘린 안내문(DN 2.388 확인).** 한국어에서 "어느 부분을 플레이하시겠…"의 끝이 창 너비에 잘린다(DN·cpppj 같음). 완료 기준: 문장이 모두 보이게 하거나 줄을 바꾸고 다섯 언어를 확인한다.
- [ ] **스커미시 시작 창의 영어(DN 2.388 확인).** 한국어에서도 `Skirmish`·`1 AI`·`Go!`가 영어다(DN·cpppj 같음). 완료 기준: 번역 대상으로 정하면 공통 자료에 더하고, 영어를 유지하면 그 결정을 기록한다.
- [ ] **cpppj 전투 방 `Game Options` 머리글의 `50%`(DN 2.392, 2026-12-23).** `client/MenuGumpControls.cpp`의 `NoArguments`는 문자열 끝의 홀로 남은 `%`에서 예외를 낸다. 전투 옵션 메뉴의 현재값 `Kill Reward 50%`가 비활성 항목이라 이 경로를 지날 것으로 보인다(코드 확인만, 실행 안 함). DN은 원본 `vsprintf`처럼 버리도록 고쳤다. 완료 기준: cpppj에서 실행해 확인하고 같은 방식으로 고친다.
- [ ] **cpppj 전투 결과 창의 `Continue`(DN 2.393, 2026-12-23).** `tell.english` `BattleOver1`~`6`의 `GoMultiplayer,1` 이름이 `client/UberGump.cpp` `DialogScriptCode`에 없어 단추를 눌러도 아무 일도 없을 것으로 보인다(코드 확인만, 실행 안 함). 원본 명령 표의 번호는 `0x020000c4`다. 완료 기준: cpppj에서 확인하고 옵션 `Connect`와 같은 경로에 잇는다.
- [ ] **cpppj 배포판의 개발 환경 저장 게임(DN 2.393, 2026-12-23).** `package-cpppj.ps1`이 `originals/d`를 그대로 담아 `MyOnlineGame.fort`가 배포된다. 모든 설치본의 이름·Fort ID가 같아져 LAN의 두 번째 사람이 거절된다(DN 개발 빌드에서 재현). 완료 기준: 원본 파일은 두고 배포 목록에서만 뺀 뒤 첫 실행의 이름 입력을 확인한다. [2.393](docs/dotnet-canon-2393-20261223.md)

### 2.3 cpppj 단위 — CP-LANG-1~5(1392~1394 완료)

CP-LANG-1 CD 번역 현황 조사(1392), CP-LANG-2 재사용 자료 확정·CP-LANG-3 누락 번역·CP-LANG-4 제품 연결(1393), CP-LANG-5 검증·배포·인계(제품1393·배포1394)를 모두 마쳤다. 단위별 완료 기준과 착수 전 공통 계획 원문은 [1394 보관본](LEFT_JOBS.old.md#archive-20261129-through-1394) 2.2~2.3절에 있다. [WB-LANG-1~4](LEFT_JOBS.webpj.md#web-language-expansion)는 E1504에서 완료했고 DN은2.316에서 연결했다(번역 누락 수정 남음).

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
| 1502(이전) | 제품1500 | `cpp-package-1502.zip` 209,710,144 / `ba7f2de163ef8dff640eb22becedfdff9bc2671cf826ac3a8d3e6cc97f294bdb`(2,137항목, `extracted/` 아래) | 전수 원천 대조·압축 해제·튜토리얼 4진입/정상 종료0. [1502](docs/exe/cpp-package-1502-20261221.md) |
| **1546(최신)** | 제품1546(1529 동일 소스 재빌드) | `cpp-final-package-1546/NetstormReborn-11.01-cpppj-1546.zip` 210,075,779 / `3b744799191aea44b2253342a9f0adaf1c60c9bb305823edac704a050cdeb206`(2,139항목, `extracted/` 아래) | 전수/압축 해제/실행 뒤 설치 불변·생산6/MOD2·종료0. [1546](docs/testing/cpp-final-package-1546-20261221.md) |
| 1525(이전) | 제품1525 | `cpp-unit-cost-resources-1525/NetstormReborn-cpppj-1525.zip` 209,713,693 / `63f25494d95050e2a3ece11cca805a5fd7ed0e4f270915779145fa6db2d0dea3`(2,139항목, `extracted/` 아래) | 전수 원천/압축 해제·두 TYPE 동봉·생산 경계6회/정상 종료0. [1525](docs/testing/cpp-unit-cost-resources-1525-20261221.md) |
| **1431(이전)** | 제품1428·MOD 제작 안내/예제 | `cpp-mod-guides-1431/NetstormReborn-11.01-cpppj-final.zip` 208,012,387 / `d5e4d7b85c0d65d13f2940667af3ce298f43850f27ec552362c4008c84aa53cc`(2,136항목) | 전수 크기/SHA256·동봉 안내 링크20·한글 경로 사본 hello 실제 VM/세션·tick 로그/종료0·설치/보호 불변. 기존1429 LAN/off 관문 유지. [1431](docs/exe/cpp-mod-author-guides-1431-20261130.md) |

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

### 4.2 과거 실패와 현행 기준선 — 실행 범위를 구별한다

| 대상 | 마지막 확인 기준 |
| --- | --- |
| mission_entry(1320) | **전체119/119 통과**(1316 Template owner 교정115건 + 1320 flush·종료 수신/호출 수명4건). [근거](docs/exe/cpp-mission-transition-1320-20261117.md). |
| pop_context(1321) | **선정325: 324통과·1실패 → 일반 Sprite `0050cc08` 지원 기대값 교정 후 통과.** fixture988파일 불변. 전체1175건/옛 실패24건 재집계는 아니다. [근거](docs/exe/cpp-pop-test-baseline-1321-20261117.md). |
| world_generation(1319) | **제네레이터1/1·SharedKernel4/4 통과**(그림자 대상색 인자·외부 Client 프로세스 정리 가정 교정). AiCarrierActions 옛 실패는 제외 범위. 전체 통과로 확대하지 않는다. [근거](docs/exe/cpp-world-test-contracts-1319-20261117.md). |
| guide_fort_request(1324) | 선정89: 최초87통과·2실패 → 표본 복사/State6 오류 문자열 계약 반영 뒤 89/89(1327 재확인). |
| file_directory(1318) | **전체18/18 통과**(실제 존재조회37칸 소비 반영). [근거](docs/exe/cpp-startup-name-test-1318-20261117.md). |
| menu_session·main_popup·file(1324·1331) | 최초 menu4·file5 실패 → 교정 후 최신 menu194/194·popup79/79·file390 중389(NB08 1실패 → 교정 후 통과, 1327). 과거 전체 실패수와 구별한다. 1331 메뉴 확장256 중254통과·포획 안내2예외 → 검사 장치 교정 후 관련3/3 통과(전체 재실행 아님). [1331](docs/exe/cpp-carrier-notice-tests-1331-20261123.md). |
| 실제 미션 하네스 | 옛 AGENTS 해시 때문에 passed:false 기록이 있다. 실행/종료 결과와 보호 해시를 따로 확인한다. |
| 전체 회귀(1481) | 2026-12-18 제품1479: 주 CTest `0xc0000409` 중단, 집중131개 중124개 통과·7개 실패, GUI12/13, ZIP 원천 대조 미대응516. 집중131개·GUI 묶음의 최근 전체 실행이며, 주 검사 최신 결과는 아래1514다. 실패는 [CP-REG](#cp-reg)에서 판정한다. [1481](docs/testing/cpp-regression-20261218.md) |
| 주 CTest 전체(1514) | 2026-12-21 제품1514: 중단 없이5,484사례 완료, 5,407통과·77실패사례·237실패체크(312.52초, CTest exit8). 1513에서 중단 전 완료했던1,950사례의 판정은 동일하다. 잔여는 CP-REG-2/3의46사례와 CP-REG-7의31사례다. [1514](docs/testing/cpp-construction-cleanup-1514-20261221.md) |
| **주 CTest 전체(1545, 현행)** | **5,494/5,494통과·0실패체크·CTest 종료0**. 실제 등록/완료 이름 순서 일치·최초77이름 전부 포함/통과. 제품1529 유지, 위1514의 과거 실패는 모두 마감했다. focused131/GUI전체 재실행은 아니다. [1545](docs/testing/cpp-regression-final-1545-20261221.md) |

변경 전과 같은 실패인지 실제 기준선으로 비교한다. 과거 세부 로그·수치는 보관본4.2에 있다.

<a id="rules-verify"></a>

## 5. 검증 제외·남은 한계

- **실행 범위.** HJOW-Athlon은 AGENTS.md의 게임 실행 확인 예외 호스트다. 1389~1480에서 메뉴·도움말·미션 진입·영상·모드 관리·로컬 TCP 봇·최초 Edit·길게 누르기 물리 입력·생산 덱·최종 엔딩·멀티 취소를 실제 창으로 확인했고, 자연 완주·실제 두 PC·장시간 플레이는 하지 않았다. 단위별 실행 범위와 한계는 각 근거 문서와 [1481 보관본](LEFT_JOBS.old.md#archive-20261220-through-1481) 5절에 있다. 과거 허용을 근거로 검증 범위를 넓히지 않는다.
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
9. 현행 지시가 옛 보고서의 "다음"보다 우선한다. 남은 CPP 작업은 [0.1 작업 순서](#next-cp) 하나만 기준으로 삼고, 새 사용자 요구는 그 목록과 해당 절에 완료 기준이 있는 `[ ]`로 등록한다. D9 원본 범위 유지·D1/D8/D11 보류와 사용자 확인은 유지한다. DN/WB/EL 후속은 각 인계의 재개 순서를 따른다.
10. **LEFT_JOBS 정리 요청 시**(AGENTS.md `1fc63cb1a`): 정리 직전 원문 전체를 [LEFT_JOBS.old.md](LEFT_JOBS.old.md) 끝에 앵커·SHA-256과 함께 보관한 뒤 만료·상세 불필요 내용은 요약만 남기고, 완료됐는데 미표시인 항목을 점검하며, 너무 큰 작업 단위는 완료 기준이 있는 세부 단위로 나눈다.
11. **공통 복원 결함 수정**(예: 1444)은 같은 대응 파일을 가진 DN(`dotnetpj/PORT_MAP.tsv`)·WB/EL(`webpj/PORT_MAP.tsv`·`elecpj/PORT_MAP.tsv`)의 반영 여부를 커밋 전에 확인하고, 미반영이면 해당 인계에 완료 기준이 있는 `[ ]` 항목으로 등록한다. 2026-12-03 정리1445에서 CP1444의 DN 미반영이 인계에 없던 것을 찾아 추가한 규칙이다.
12. **실제 게임 실행(GUI·`--run`·UI 스크립트·자동 플레이)은 `NETSTORM_USER_DATA`를 `extracted/` 아래 별도 경로로 먼저 지정**해 사용자 실제 `%USERPROFILE%\Saved Games\Netstorm`을 쓰지 않는다. WB/EL이 cpppj를 비교 기준으로 실행할 때도 같다. 2026-12-12 정리1466에서 WB E2050의 격리 누락([D13](#decisions))을 보고 추가한 규칙이다. 자동 시험도 사용자 실제 폴더를 쓰면 안 된다(DN Client 정기 회귀의 같은 사고는 [DN-ISO-1](LEFT_JOBS.dotnetpj.md#dn-iso-1)로 격리했다, 2.195).
13. **비교 근거 자료의 Git 보관(2026-12-21 사용자 요청).** 사진·영상·원시 압축은 `extracted/evidence/cpppj/` 등 Git 제외 로컬 경로에 보존하고, Git에는 설명/결과 JSON 등 텍스트만 남긴다. 이미 있는 원시 파일은 삭제하지 않으며 이동 시 크기/SHA-256을 대조한다. `*.zip` 무시 규칙을 `git add -f`로 우회하지 않는다. 커밋 전 새 파일과 미푸시 이력에100MB 초과 blob이 없는지 확인한다. 에셋은 이 비교 근거 정책과 구별하되 GitHub 크기 제한은 그대로 적용한다.

14. **병행 세션 포트 충돌(2026-12-23 사용자 지시).** DN·EL이 별도 세션에서 실행 중이다. 포트 충돌은 제품 결함으로 단정하지 않고 다른 포트로 최대3회 재시도한다. 타 세션 프로세스/서버를 종료하지 않는다.

```powershell
cmake --build cpppj/build --config Release --target NetstormCpp NetstormRoot --parallel 4 -- /p:UseMultiToolTask=true /p:MultiProcMaxCount=4 /p:EnforceProcessCountAcrossBuilds=true
```

<a id="refs"></a>

## 7. 근거·보관

**2026-12-20 정리(문서 정리1482, 17차).** [1481 전문](LEFT_JOBS.old.md#archive-20261220-through-1481)을 보관했다. ① 머리에 쌓인 CP1472~1481 단위 문단·2026-12-15 네 판본 중지 문단·제품 번호 나열 줄, 0.1의 CP1467~1471/WB E2334 문단과 WB·EL·DN 장문 행, 0.5 이전 제품 행, 0.14~0.16의 완료 항목 세부, 5절 단위별 실행 범위를 요약·이관했다. ② 낡은 상태를 고쳤다: 제품1478/1472 → 1479, "CP-MPCANCEL 진행 중" → 완료, DN의 출력 프레임·6개 언어·글꼴·AI 에너지·시험 격리 "미구현" → 구현, 다음 단위1478/1470 → 1483. ③ 본문 중간이나 머리에만 적혀 있던 일을 작업으로 등록했다: CP-REG-1~6(1481 회귀 실패)·CP-ZIP-1·CP-SKM-1·CP-NSINFO-1·CP-LANG-6~8, 그리고 작업 순서 하나([0.1](#next-cp)).

**보관본(최신순).** 모두 정리 직전 문서 전체를 원문 바이트로 보존했으며 기존 보관본은 수정하지 않았다.

- [1481 정리 전 보관본](LEFT_JOBS.old.md#archive-20261220-through-1481): 머리의 CP1472~1481 단위 문단과 2026-12-15 중지 문단, 0.1의 CP1467~1471·WB E2303~E2334 경과·제품 범위 문단, WB/EL·DN 행의 E2334·2.194 기준 서술, 0.5 이전 제품1447·1465·1468·1472 행(EXE SHA-256), 0.14 CP1458~1462 검사 수치, 0.15·0.16의 원래 완료 기준, 5절1447·1458~1465 실행 범위, 7절의1469·1466 정리 기록.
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

주요 기준: [SOURCE_MAP](cpppj/SOURCE_MAP.md)·[디컴파일 신뢰도](docs/exe/decompile-reliability.md)·[제품](docs/exe/cpp-product-1101-20261101.md)·[미션 대응](docs/gameplay/demo-campaign-map.md)·[MCP/session dump](docs/exe/cpp-session-state-dump-20261109.md). DN/WB 요청·상태는 각 인계 문서를 따른다. AGENTS.md는 수정하지 않으며 현행1~15차·DN4~18차·WB4~15차·EL4~15차와 DN 18차 범위는 각 프로젝트에서 유지한다(2026-12-22 `d8598ed8a`의 17·18차는 [DN 3.6](LEFT_JOBS.dotnetpj.md#dotnet-asset-upscaling)·[EL-14](LEFT_JOBS.webpj.md#el-14)·[계획](docs/enhanced-assets-plan-20261222.md), webpj 제외).
