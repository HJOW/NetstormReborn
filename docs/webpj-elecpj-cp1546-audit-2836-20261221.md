# CPP1483~1546의 WB·EL 소비 분류(E2836)

WB/EL-CP1546-1의 최근 변경 분류·누락 확인을 완료했다. CPP 최신 실행 기준1546과 [공통 인계](cpp-recent-changes-handoff-20261221.md)의 묶음을 현행 소스/소비 ID에 연결했다. 이 문서는 남은 구현·검사·실제 실행을 완료 처리하지 않는다. 웹 고정 기준선1313과 미대조 행 base는 유지한다. ①은 제품 영향 없음/추가 이식 없음, ②는 반영 대상, ③은 해당 소비 단계의 후속 처리다.

| CPP 범위 | 웹 판정 / Electron 판정 | 현행 소비자·판정과 잔여 |
| --- | --- | --- |
| 1483~1493 난이도 | ② 완료 / ② 완료 | `ai-difficulty.js`·`difficulty-option.js`·Session/Guide·공개 설정과 EL native 파일/옵션. E2817~E2821의 수치·해금·저장/Reset·새 ZIP 근거를 유지한다. 중복 구현하지 않는다. |
| 1494~1495 한일 보통체 | ① / ① | 이번 CPP 굵기 변경은 DN 소비 항목이다. WB/EL의 `unicode-font.js`·`platform/glyph-rasterizer.js`의 기존 일반400/굵게700·라틴 비트맵 분리와 현재 레이아웃을 유지한다. 새 글꼴 정책을 적용하지 않는다. |
| 1496~1497·1525 단가 | ② 완료 / ② 완료 | 공통 일반 TYPE → `prepare-assets.js`의 menu 묶음 → VFS/Client TYPE. E2827·E2829에서 실제 웹/새 EL ZIP의 표시·생산·정확 차감6경계를 확인했다. 가격 하드코딩 표 없음. |
| 1503~1504 시작 섬 | ② 미완료 / ② 미완료 | 공유 `skirmish-setup.js`의22후보에 `sh3_n_2`4·`tnron51`4가 여전히 있다. WB-SKM-01/WV-3에서 각 판본의 실제 생성·지면·이동을 확인해 제외/수정한다. CPP 성공을 대체 증거로 쓰지 않는다. |
| 공통1506~1508 번역 | ② 반영 유지 / ② 반영 유지 | `www/data/manifest.json`과 현재 번역 원천/공개 사본. `check-assets` 일치와 E2829 ZIP 전 자산 해시가 보존됐다. WB-L13-04와 공통 문서 근거를 유지한다. 각 언어의 새 실제 UI/사람 검수는 기존 항목에 남긴다. |
| 1500·1519 메타 태그/재부착 | ① / ① 이미 충족 | `src/editor/client-ns-input.js`는 BattleInfo의 실제 attach를 관측해 재부착했다면 입력을 소비한다(E2779). 함수 반환을 임의 변경하지 않는다. EL-9-46/51 및 EV-1·EV-5의 남은 종단 관측은 별도다. |
| 1512 메타 번개 부모 | ① / ② 미완료 | `netstorm.js::_startThunderFlash`는 challenge에서 여전히 즉시 반환한다. EL-CP1512-1에서 현재 CS 참가자+0xb8의 실제 Form을 빌려 기존 ThunderProcess 수명에 연결한다. 웹의 일반 Player+0x9c 경로는 유지한다. |
| 1514 건설 실패 정리 | ② 완료 / ② 완료 | E2835의 실제 Kernel 반납·소유권/pin·다음 생성 검사. ConstructionVisualSystem/SquidProcess 두 행만 실제 CPP 차이에 맞춰 base를 갱신했다. |
| 1518 준비 Core | ① / ② 미완료 | `general-battle-world-install.js::configureOwner`의 Player1 고정 검사가 남는다. **공유 `raw-campaign-session-tables.js::bind`도 별도로10BYTE/Player1 기본값을 강제한다.** 앞쪽만 고치면 뒤에서 NULL을 다시 거부하므로 EL-CP1518-1/EL-10-02에서 함께 대조한다. Meta 전용 `meta-world-install.preparedCore`와 typed 일반 미션 경계도 보존한다. |
| 1520 원격 애시드·1521 줍기 | ① / ③ 자체 검증 | CPP의 현행 미재현 판정이며 새 게임 수정 코드를 그대로 옮길 항목이 아니다. EL-10-03·04는 자체 통신/원격 Form·프레임을 확인한다. 1509 정적 경로에서 로컬 입력 통지와0x2d/0x2e 전파를 구별한 계약도 유지한다. |
| 1522 Drop SP 억제 전파 | ③ 비멀티 보존 / ② 미완료 | `ContentFormLifetime`은 **이미 PAID(+22)를 읽는 원문 몸체**다. 누락은 Native 송수신 어댑터다. `RawSurfaceStorage` 기본 삭제와 `RawSurfaceWorld.transmitDeletion`은 현재 flags를 그대로 보내고, Session의 `#receiveDeletedPacket`도 가상 삭제 전+22를 복원하지 않는다. EL-10-05에서 Native Content만flags40000000/WORD4000을 보존·복원하고 기존 원문 writer/수명 fixture와 비멀티를 유지한다. |
| 1526 불완전 checkpoint | ① / ② 미완료 | `general-battle-reconnect-write.js`는 현재 post/known 등 기존 writer 조건만 사용하며 실제 시작 후반 완료를 보유하는 표지가 없다. EL-CP1526-1에서 FILE 열기 전 유예와 기존 Fort/비영 통계 보존을 구현한다. phase14·소비된 Begin DWORD를 완료 표식으로 쓰지 않는다. |
| 1527 Inspect/Apply | ① / ② 미완료 | `startup-recovery-read.js`의 안내도 `ClientLanRecovery.readSaved()`를 호출한다. 그 reader는 `client-saved-state-reader.js`의 현재 Player/Core/metadata/꼬리를 쓰는 apply와 같은 장치를 사용한다. EL-CP1527-1에서 조회 출력을 독립 보관하고 실제 재접속 Apply와 분리한다. |
| 1528 Ready/Begin·활동 | ③ 공유 소비 단계 / ② 미완료 | `RawCampaignSessionLoginFront`의 타이머·서버 로그인 broadcast는 `o.tables.broadcast.send`이고, `RawCampaignSessionTables`는 별도 battlePeers 표로 RawBattleBroadcast를 만든다. 기존 `RawSurfaceStorage.broadcastAssetPacket`의 현재 Native Player/Source 경계와 구별된다. EL-CP1528-1에서 Native Ready/Begin을 연결하고64h 송신 호출자 추적·양쪽 heartbeat·저장/재읽기를 마친다. 수신 등록/연결 존재만으로 송신 완료를 주장하지 않는다. |
| 1529 BYTE HP | ② 완료 / ② 완료 | E2834에서 독립 wire·실제 decoder/공통 수신/HP 막대0·255·WORD256·최대 생략·signed WORD를 확인했다. EL-10-07의 실제 피해/회복·원격 육안은 계속 남는다. |
| 1501·1515·1530~1544 검사 교정 | ③ / ③ | 게임 규칙으로 이식하지 않는다. 1501의 `mod-api.js`·`mod-package.js` LF 보호는 현재 `.gitattributes`에 있다. 나머지 실제 owner/Source·Form·순차 쓰기·observer·장부·Present/목록은 WB/EL-CP1546-2에서 자기 검사와 대조한다. |
| 1498~1499·1502·1505·1509~1511·1513·1516~1517·1523~1524·1545~1546의 관측/도구/빌드 | ① / ① 추가 제품 이식 없음 | 준비 실패·읽기 전용 보고·시험 자료/경로·배포·전체 검사 기록을 제품 기능 수정으로 세지 않는다. 1516은 준비 입력만,1517은 읽기 전용 보고뿐임을 확인했다. 최신1546 실행 자료는 이후 실제 비교 오라클로 구별해 사용한다. |

미연결/미검증 호출자는 위 표의 스커미시 후보 생성, challenge 번개의 참가자 Form 조회, 일반 World와 공유 Tables의 두 Core 검증, 두 삭제 송신기와 공통 삭제 수신의 Native 억제 복원, 저장 진입/타이머 완료, 시작 안내 reader, 로그인 방송과64h 송신이다. 이 경계를 기존 ID로 추적하며 중복 항목을 만들지 않는다.

특히 ContentFormLifetime의 PAID 판정 자체를 새로 만들거나 일반 writer/PE fixture를 수정하는 방법을 택하지 않는다. CPP1522도 Native 경계만 확장한 계약이다. 실제 두 끝 SP·정상 반납200·dead 부모·다른 클래스/CD 비적용을 EL 자체 자료로 확인해야 한다. 준비 Core는 두 검사를 모두 소비해야 하며 NULL을 Player1로 강제로 선택해 통과시키면 안 된다.

새 검증은 자산 원천/공개 사본 `check-assets`, 기존 Electron host-plan/port-map5/5와 대응표 원천 일치다(`extracted/elecpj-cp1546-audit-2836-gates.log`). 제품 코드·자산·번들·대응표 status/base 변경이나 새 실제 게임 실행은 하지 않았다. E2834/35의 실제 대응 두 묶음과 기존 완료 근거를 재사용했다.

분류는 완료했지만 CP1546-2 검사 계약과 CP1546-3 최종 관문/실제 배포 묶음은 미완료다. D11·AI 생산 자금 조사·DN 모딩 선행·사람/장치 확인은 유지한다. 비회귀 판정1단위 뒤 차수는 Electron3/3·Node26 3/4·Node22 5/8이므로 다음은 Electron 전체다.

## CP1530~1543 검사 교정 묶음의 JS 대조(E2923, WB/EL-CP1546-2 진행)

세 읽기 전용 조사(소스·시험 grep, 실행 없음)를 직접 근거로 확인해 묶음별로 정리했다. JS는 장치 미연결을 훅 필수 거부(`throw`)로 막는 구조라 CPP 교정의 상당수가 옛 기대 자체가 없다. 제품 소스 변경이 필요한 항목은 없다.

| 묶음 | 판정 | 근거·조치 |
| --- | --- | --- |
| 1530 Session 소유권 | 이미 충족, 전체 Session 조합만 미완 | `raw-campaign-session-load.test.mjs`(연속 Session 재대여 651행·Player 링크/Process 순서 2330행·Runtime owner 366/386행), `raw-process-host-storage.test.mjs`(외부 PID 보존), `client-gameplay-globals.test.mjs`(가짜 owner 거부). 부분 생성 실패 뒤 전체 보존과 AI→Player→Deck 순서 통합은 WB/EL-CP1530-2로 남는다 |
| 1531 Guide Source | 이미 충족 | `mission-connection-flush.test.mjs`(실제 Composite Source·종료 통지 flush), Guide 종료 뒤 World 보존(`raw-campaign-session-load.test.mjs` 701행). 창 없는 장면 항목은 해당 없음 |
| 1532 실제 입력 | 이미 충족(구성요소) | 포획 이름 NUL 앞 읽기(`raw-campaign-session-contents.test.mjs`), Tell 순서(`priest-taken-notice.test.mjs`). 운반 포획→이름→Tell 한 번에 잇는 통합은 선택 보강 |
| 1533 표시/생산 | 이미 충족 | 변환 커널 독립 기대(`vfx-transform.test.mjs`), 현재 대상색 기대(`raw-campaign-factory-display.test.mjs`), 설정 재읽기(`raw-campaign-session-cursor-front.test.mjs`), `getTeleportTechFree`(`raw-campaign-production-bindings.test.mjs`). 그림자 양성의 변경 픽셀 단언을 E2923에 더했다. 워크샾 Dead/Abstract 전체 버퍼는 선택 보강 |
| 1534 저장 입력 | **적용 필요** | ① 원시 저장 Terr 레코드(거주구역→다이스165)를 실제 로더가 첫 Pop에서 다이스·제단으로 만드는 시험, ② 윈드 타워 준비 입력→우클릭→25/29BYTE 송신→완공→4면 방어 통합 시험이 없다(방어 함수·다이스 수명은 단위 시험만). Chat 송신 관측은 E2878로 충족 |
| 1535 전진 공략 | 해당 없음 | CPP 수동 전술 검사이며 새 규칙이 아니다. JS 배치 관계/권한 시험(`canon-placement-*.test.mjs`)이 별도 소유 |
| 1536 Pop 송신 | 이미 충족 | 송신 규칙(`squid-pop.test.mjs` 545행), 훅 필수 거부(`squid-pop.js` 183행). 사제 월드의 서버 SID 송신 기록 단언을 E2923에 더했다. CD 독립 항목은 10.72라 해당 없음 |
| 1538 나머지 4건 | 이미 충족/해당 없음 | 내장 Form 생성자 메타데이터(`damageable-post-destroy.test.mjs`), 패킷 분배 거부(`raw-packet-dispatch.test.mjs`). Kernel.Clear 뒤 PID 조회는 JS `clear`가 슬롯마다 `remove`라 사각이 없다 |
| 1539 로그인 전 게이트 | 이미 충족(구조) | `missionOutcome.demo`가 호출 때마다 현재 gate를 읽는다(`netstorm.js` 1483행, `campaign-request-frame.test.mjs` 335행). 400프레임 C++ 하네스 15사례는 JS 대응 없음 |
| 1540 공유 수명 | 이미 충족, 일부 WB/EL-CP1530-2 | 한 Template owner·SoundList 부분 생성 반납(`raw-campaign-session-owners.test.mjs`). WindowTitle Load 실패 재현은 CP1530-2 |
| 1542 장기 장부 | 이미 충족 | prepared/일반 Acquire(`raw-surface-storage.test.mjs`·`surface-factory-lifetime.test.mjs`), 현재 Player getter 재사용(`client-player-records.test.mjs`). prepared 뒤 suppressed·totalCost 보존 단언은 선택 보강 |
| 1543 경계 4건 | 이미 충족 | PathAnimation의 최초 Pop 송신 1회·pf40 재등록 무송신 단언을 E2923에 더했다. 나머지는 `fort-meta-load`·`campaign-cursor-client-effects`·`campaign-core-write` 시험이 소유 |

남은 필수: 1534의 두 통합 시험(①·②)과 WB/EL-CP1530-2. 이 둘이 끝나야 WB/EL-CP1546-2를 완료로 센다.
