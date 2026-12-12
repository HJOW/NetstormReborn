# LEFT_JOBS.webpj — webpj·elecpj 현행 상태와 남은 작업

**2026-12-12 공통 사용자 결정 — 생산 덱 최소2열.** 유닛 항목 **24개 초과 시 최소2열**을 보장하며 cpppj·dotnetpj·webpj·elecpj 모두 적용한다. E2050의 원본 자동 배치 복원 뒤 추가된 의도적 차이이며, 높은 화면/작은 다리 영역의 원본 1열을 개선한다. [공통 규칙·원본 근거·완료 기준](docs/production-deck-columns-20261212.md). **cpppj는1465에서 구현·집중20/20·실제 편집5화면/일반 생산을 완료했다. 이 판본의 제품 구현·검증은 아직 미완료이며 PORT_MAP의 기존 base를 유지한다.** webpj·elecpj의 목표 중단 상태와 기존 재개 순서는 유지한다.

<a id="wb-el-deck-columns"></a>

- [ ] **WB-DECKCOL-1 공유 유닛 덱 최소2열(CP-DECKCOL-1b 후속).** 공유 `inventory-gump.js`·`client-inventory-grid.js`·`client-production-panel.js`·`client-production-assembly.js`에 24개 초과 최소2열을 적용하고 PORT_MAP의 `InventoryGump.cpp/.h`·`RawProductionControls.cpp` 대응을 재대조한다. 완료 기준: 24/25/48개·다리2/4/6·화면 높이/화면비·추가/삭제/재부착/크기 변경·실제 클릭/취득/반납/재고 정상, 0~24개·고정 다리·기존3열 이상 유지. 공유 소스 변경 시 웹·Electron 양쪽 집중/연관 검사·빌드가 필요하다. E2050 완료를 새 규칙 완료로 세지 않는다.
- [ ] **EL-DECKCOL-1 편집·일반 게임 실제 확인.** WB-DECKCOL-1의 공유 구현 뒤 Electron의 편집 전체48개와 일반 게임 덱에서 같은 규칙 및 실제 클릭/재고·다리2/4/6·재부착/크기 변경을 확인한다. cpppj 또는 웹의 통과를 Electron 완료로 세지 않는다. 별도 창 실행 확인 규칙을 적용한다.

**2026-12-12 사용자 요청으로 목표 일시 중지.** E2051에서 웹 Node26·Node22 정기 전체 회귀를 순차 완료했다(각 7,338/7,338·실패/취소/건너뜀/todo 0; 로그 `extracted/e2051-web-node26.log`·`extracted/e2051-web-node22.log`). 게임/별도 창 실행과 제품 코드 변경은 없다. E2050의 덱 다열·편집 다리 슬롯 수정과 원본/cpppj/웹/Electron 비교는 [근거](docs/webpj-production-grid-columns-2050-20261212.md)에 있다. 재개 시 Electron 정기 전체 E2052부터 실행하고, WB-DECKCOL-1·EL-DECKCOL-1을 이어 진행한 뒤 아래 LAN 전체 C++ 장면·EL-8b4d 삭제 재열기 등 남은 작업을 진행한다. cpppj 자체 후속은 [CP-DECKCOL-1](LEFT_JOBS.md#now)에 등록했다. cpppj 첫 비교에서 실제 사용자 CustomMaps에 434개가 이관됐으며 기존 자료와 구분할 수 없어 삭제하지 않았다.

**2026-12-12 E2020 완료.** 새 Windows x64 배포 ZIP을 두 곳에 풀어 실제 사제 한 명, 호스트 인수·시작 질문 Yes·원격 복구와 서버 객체 230개를 확인했다([근거](docs/elecpj-packaged-resume-2020-20261212.md)). 두 생존 창 정상 종료와 포트 반납도 통과했다.

**2026-12-12 E2006 완료.** 세 Client 초기 관측의 서버 해시 링크 차이 14행에 대해 실제 C++ 버킷 계산과 JS를 대조했다([근거](docs/elecpj-three-client-hash-links-2006-20261212.md)). 전체 체인·생성 순서와 C++ 전체 장면은 남는다.

**2026-12-12 E2005 완료.** 실제 세 Client의 초기 안정 구간에서 두 독립 실행의 전체 할당 슬롯을 보존하고 SID 영역·50바이트 차이를 분리했다([근거](docs/elecpj-three-client-initial-pools-2005-20261212.md)). 동일 조건 CPP 전체 장면 비교는 남는다.

**2026-12-12 E2004 완료.** E2003 수정 후 x64 배포본 두 창에서 시험 준비한 아군의 Heal 효과와 양쪽 HP 12→31을 확인했다([근거](docs/elecpj-packaged-heal-2004-20261212.md)). Electron 전체 3,239/3,239 통과. 주문 자연 획득은 남는다.

**2026-12-12 E2003 완료.** 시험용으로 피해를 준비한 아군 유닛의 Heal 효과와 양쪽 HP 12→31을 실제 두 창에서 확인하고 Native 주문 후단의 권한 갱신을 수정했다([근거](docs/elecpj-lan-heal-2003-20261212.md)). 웹 Node26·22 전체 각 7,333/7,333 통과. 자연 획득과 수정 후 새 배포본은 남는다.

**2026-12-12 E2002 완료.** 수정 후 새 x64 배포 ZIP을 두 폴더에 풀어 실제 양방향 이동·생산·완공 및 시험용 주문 시전·SP 동기화를 확인했다([근거](docs/elecpj-packaged-lan-gameplay-2002-20261212.md)). 주문 자연 획득·치유 효과와 실제 다른 PC 간 검사는 남는다.

**2026-12-12 E2001 완료.** 시험용 Heal 보유 사제의 실제 메뉴 시전에서 양쪽 서버 주문 객체·SP 일치를 확인하고 Runtime pin 누락을 수정했다([근거](docs/elecpj-lan-spell-2001-20261212.md)). Electron 전체 3,239/3,239 통과. 자연 획득·치유 효과·새 배포본은 남는다.

**2026-12-12 E2000 완료.** Player 메뉴가 localhost·현재 PC 이름을 제한된 IPC로 해석하고 알 수 없는 이름은 주소 없음으로 처리한다. 실제 두 창에서 플랫폼 경로를 확인했다([근거](docs/elecpj-player-local-name-2000-20261212.md)). 다른 LAN PC 이름·실제 메뉴 입력은 남는다.

**2026-12-12 E1999 완료.** 개발 두 창의 호스트·피어가 각각 실제 생산물을 배치해 양쪽 완공·SP·상대 화면과 각 HUD를 두 차례 확인했다([근거](docs/elecpj-lan-both-production-1999-20261212.md)). 정기 웹 Node26 전체 7,332/7,332 통과. 주문·수정 후 배포본은 남는다.

**2026-12-12 E1998 완료.** 두 창에서 호스트 생산물을 실제로 배치해 양쪽 SID·위치·SP와 상대 화면 적중을 확인하고 Native 삭제기의 분리로 반복되던 진단을 수정했다([근거](docs/elecpj-lan-production-placement-1998-20261212.md)). Electron 전체 3,236/3,236 통과. 완공·피어 생산·주문·배포본은 남는다.

**2026-12-12 E1997 완료.** 개발 두 창에서 호스트 신전·작업장 완공과 SP 일치, 실제 생산 메뉴 선택 후 생산 Deck 등록과 대기 해제된 재고 Form을 확인했다([근거](docs/elecpj-lan-production-1997-20261212.md)). 생산물 배치·상대 반영·주문·수정 후 배포본은 남는다.

**2026-12-12 E1996 완료.** 피어 사제 메뉴의 숫자 LAN 주소 해석을 연결하고 개발 두 창에서 호스트·피어 각 신전 건설과 상대 완공·SP 일치를 확인했다([근거](docs/elecpj-lan-peer-construction-1996-20261212.md)). 이름 주소 해석과 생산·주문·수정 후 배포본은 남는다.

**2026-12-12 E1995 완료.** 실제 개발 두 창에서 신전 건설·상대 복제·완료와 양쪽 SP 일치를 두 차례 확인했다([근거](docs/elecpj-lan-construction-1995-20261212.md)). Native Pop/PostPop 분리·SP 갱신·전투 배치 후 재접속 저장 연결을 수정했다. 최종 Electron 전체 3,235/3,235·웹 Node26/22 각 7,332/7,332 통과. 피어 건설·생산·배포본은 남는다.

**2026-12-12 E1994 완료.** 개발 두 창에서 실제 미니맵으로 상대 섬을 찾아 양방향 사제 이동의 원격 화면·SID 적중을 확인했다([근거](docs/elecpj-lan-remote-view-1994-20261212.md)). 정기 Electron 전체 3,234/3,234 통과. 건설·생산·주문과 수정 후 배포본 검사는 남는다.

**2026-12-12 E1993 완료.** 실제 개발 두 창의 양방향 사제 이동에서 남은 로그인 표시기와 이동 송신 미연결을 수정하고 서버 40h·양쪽 좌표 일치를 확인했다([근거](docs/elecpj-lan-movement-1993-20261212.md)). 원격 화면·건설·생산과 수정 후 배포본 검사는 남는다.

**2026-12-12 E1992 완료.** 새 Windows x64 ZIP을 서로 다른 두 폴더에 풀어 실제 두 창의 LAN Start·HUD·저장·정상 종료·TCP 포트 반납을 두 차례 확인했다([근거](docs/elecpj-packaged-lan-start-1992-20261212.md)). 개발·배포 두 창 Start 기준을 닫았다. 예전 종료 지연은 재현되지 않아 원인 감사는 남긴다.

**2026-12-12 E1991 완료.** 실제 두 Electron 창의 LAN 시작에서 비동기 Poll 재진입과 시각 동기화 역행 오류를 발견·수정했고, 독립 프로필 두 창의 Ready·HUD·저장·정상 종료·TCP 포트 반납을 세 차례 확인했다([근거](docs/elecpj-lan-start-frame-1991-20261212.md)). 순차 Electron 전체 3,232/3,232·웹 전체 7,332/7,332 통과. 배포판·전투 패킷·재접속은 별도 잔여다.

**2026-12-12 E1990 완료.** 실제 CPP·Electron Client의 복구 정상·불일치·강제 차단 27건에서 Native reader 결과와 Player/Core·전투 사본을 교차했다([근거](docs/elecpj-recovery-client-cross-1990-20261212.md)). Node26·22 각 전체 통과·Electron lint·웹 전체 7,331/7,331 통과. 실제 두 창 LAN과 전체 월드 보존은 별도 잔여다.

**2026-12-12 E1989 완료.** 실제 CPP와 Electron의 일반·빈 LAN·MOD LAN 기록을 양방향으로 읽고 Native·캡슐 전체와 다섯 차단 사례를 비교했다([근거](docs/elecpj-recovery-record-cross-1989-20261212.md)). Node26·22 각각 전체 교차 통과·Electron lint 통과. Client의 현재 전투/경로 판정 교차는 남는다.

**2026-12-12 E1988 완료.** CPP와 Electron의 복구 캡슐 네 독립 벡터 바이트·17개 변조·모든 잘린 접두를 같은 입력으로 대조했다([근거](docs/elecpj-recovery-capsule-cross-1988-20261212.md)). Node26·22 각 2/2·CPP 8/8·Electron lint, 새 벡터 추가 전 Electron 전체 3,229/3,229 통과. `.lan`·Client 읽기 교차는 남는다.

**2026-12-12 E1987 완료.** 복구 거절·저장 실패의 실제 오류 로그 누락을 수정하고 CPP 복구 세 파일 쌍을 판정했다([근거](docs/elecpj-lan-recovery-audit-1987-20261212.md)). Node26·22 관련 각 57/57·빌드 후 제품 31/31·CPP 37/37·Electron build/lint/경계/대응표·웹 Node22 전체 7,331/7,331 통과. 실제 두 창·전체 복원은 별도 잔여다.

**2026-12-12 E1986 완료.** 실제 원격 재입장의 난수 9,124호출을 기록해 각 반환·상태를 같은 입력의 C++ 본문과 전수 비교했다([근거](docs/elecpj-reconnect-random-trace-1986-20261212.md)). Node26·22 회귀 각 1/1·C++ 9,124/9,124·Electron lint·웹 전체 7,331/7,331 통과. C++ 전체 장면의 독립 호출 순서·예측 지형 비교는 남는다.

**2026-12-12 E1985 완료.** 실제 재접속 중 새 거주 구역의 +42 값이 저장 게임 C++ 후처리 계산과 일치함을 확인했다([근거](docs/elecpj-reconnect-residence-1985-20261212.md)). Node26·22 각 1/1·웹 관련 38/38·Electron lint, 단언 추가 전 Electron 전체 3,225/3,225 통과. 예측 지형·게임 난수와 다른 서버 내부값 비교는 남는다.

**2026-12-12 E1984 완료.** 실제 세 Client 직접 TCP 재접속의 소켓 요청을 관찰해 UDP bind가 없는 범위를 확인했다([근거](docs/elecpj-reconnect-socket-scope-1984-20261212.md)). Node26·22 집중 각 1/1·재접속 파일 23/23·별도 실제 UDP/복합 전송 15/15·Electron lint 통과. 메타 UDP 상속 통합 수명은 남는다.

**2026-12-12 E1983 완료.** 세 Client 재접속의 비영 전투 seed 입력이 실제 LoginBegin 패킷과 원격 Client 전역에 전달됨을 확인했다([근거](docs/elecpj-reconnect-battle-seed-1983-20261212.md)). Node26·22 각 1/1·웹 원본 기반 패킷 24/24·Electron lint 통과. 게임 난수·예측 지형과 서버 내부값은 남는다.

**2026-12-12 E1982 완료.** 세 Client 재입장 전후 각 생존 Client의 지형 변형 99개 캐시 주소·값을 확인했다([근거](docs/elecpj-reconnect-terrain-cache-1982-20261212.md)). Node26·22 집중 각 1/1·웹 전체 7,331/7,331·Electron 전체 3,225/3,225·Electron lint 통과. 예측 프레임·게임 난수와 서버 내부값의 동일 조건 비교는 남는다.

**2026-12-12 E1981 완료.** 세 Client 원격 복구의 실제 압축 객체 writer와 수신 본문이 처리한 SID·순서를 회귀 검사로 비교했다([근거](docs/elecpj-three-client-sync-wire-1981-20261212.md)). Node26 2회·Node22 1회 각 1/1·Electron lint 통과. 예측 영역과 서버 영역의 50BYTE 차이·비영 seed 원본 비교는 남는다.

**2026-12-12 E1980 완료.** 세 Client 선출·원격 입장 뒤 실제 점유 TCP를 확인하고 전체 종료 후 대기실·세 게임 포트를 다시 bind했다([근거](docs/elecpj-three-client-ports-1980-20261212.md)). Node26·22 각 1/1·Electron lint 통과. UDP·다른 비동기 수명과 원격 객체/seed 차이는 남는다.

**2026-12-12 E1979 완료.** 세 Client 선출·원격 재입장 전후 양쪽의 아홉 소유자 SP 원본 비트와 각 게임 시각 보존을 확인했다([근거](docs/elecpj-three-client-funds-1979-20261212.md)). Electron 전체 3,225/3,225·웹 Node22 전체 7,331/7,331 이후 보조 루프 변경과 새 단언은 별도 집중 검증. 제품의 동기 Poll 안전성에 관한 당시 판단은 E1991 실제 창 관측으로 정정했다. 전체 객체 차이는 남는다.

**2026-12-12 E1978 완료.** 세 Native Client의 실제 호스트 종료 뒤 서버 선출·새 World 원격 입장과 이전 World 반납을 정식 회귀로 확인했다([근거](docs/elecpj-three-client-election-1978-20261212.md)). Node26·22 각 2/2·Electron lint·웹 Node26 전체 7,331/7,331 통과. 객체 전체·SP·난수·포트 보존은 남는다.

**2026-12-12 E1977 완료.** 세 Native Client의 초기 전투 완료와 서버 SID TYPE/소유자/좌표·실제 양끝 FIFO 안정 구간을 회귀 검사로 보존했다([근거](docs/elecpj-three-client-initial-1977-20261212.md)). Node26 재접속 22/22·새 검사 Node22 1/1. 세 Client 원격 재입장에서 실제 선출/phase14 복귀는 관측했으나 원격 풀 전체 50BYTE 차이가 남아 복원 완료로 처리하지 않는다.

**2026-12-12 E1976 완료.** 안정된 실제 두 Native Client의 초기 전투에서 3F·간헐천과 공유 서버 SID의 TYPE/소유자/좌표, 양끝 지연 FIFO를 확인했다([근거](docs/elecpj-native-begin-two-clients-1976-20261212.md)). Electron 전체 3,223/3,223·최종 두 Client Node26·22 각 1/1·CPP 중앙섬/완료 연관 31/31 통과. 동일 조건 CPP 전체 비교와 기존 세 Client 풀 차이는 남는다.

**2026-12-12 E1975 완료.** Native Session이 같은 전송의 Carrier 15F를 원본 순서대로 대여하고 guard·실제 Fort/LAN 배송·반납을 검증했다([근거](docs/webpj-native-carrier-session-lease-1975-20261212.md)). 제품 Node26·22 관련 각 15/15·최종 실제 Session 각 1/1·typed 수신 3/3·양쪽 lint/build·번들 일치 통과. 다음은 초기 배치 실물이다.

**2026-12-12 E1974 완료.** Native LAN·Fort 전송 공장이 같은 Carrier 15F를 설치하고 전송 서비스에 대여 입구를 제공한다([근거](docs/elecpj-native-carrier-factories-1974-20261212.md)). 웹 전체 7,331/7,331·제품 관련 20/20·Node22 제품 14/14·웹 5/5·양쪽 lint/build 통과. Session 등록·guard와 실제 배송은 남는다.

**2026-12-12 E1973 완료.** Carrier 15개의 고정 진입값을 실제 Session 동맹·운반·주문·의식 본문에 연결했다([근거](docs/webpj-native-carrier-session-body-1973-20261212.md)). Electron 전체 3,221/3,221·고정/제품 Node26·22 각 7/7·기존 typed 실제 수신 3/3·양쪽 lint/build·번들 일치 통과. 제품 전송 설치·대여는 남는다.

**2026-12-12 E1972 완료.** Carrier 15종의 고정 F·관찰기·메타데이터와 현재 Runtime pin을 구현했다([근거](docs/elecpj-native-carrier-receivers-1972-20261212.md)). Node26 관련 15/15·Node22 집중 6/6·Electron lint/build 통과. 실제 Session 본문과 제품 전송 연결은 남는다.

**2026-12-12 E1971 완료.** Native Session의 너겟 보충과 무작위 배치 호출을 같은 장기 본체로 연결했다([근거](docs/webpj-construction-session-replenish-1971-20261212.md)). Node22 웹 전체 7,330/7,330·웹 관련 50/50·제품 Node26·22 각 16/16·양쪽 lint/build 통과. 다음은 Carrier 고정 수신기 15종이다.

**2026-12-12 E1970 완료.** Native Session의 게임 배치 상태·기준점·추가 목록과 실제 판정기를 같은 장기 소유자에 연결했다([근거](docs/webpj-construction-session-placement-1970-20261212.md)). 웹 전체 7,330/7,330·Electron 전체 3,214/3,214·Node22 웹 관련 56/56·제품 관련 16/16·양쪽 lint/build 통과. Session의 너겟 보충·무작위 배치 호출 전환은 남는다.

**2026-12-12 E1969 완료.** Native Session은 같은 물리·게임·기록기 소유자를 World 대여 전에 검증하고 제품은 같은 기록기를 전달한다([근거](docs/webpj-construction-native-guard-1969-20261212.md)). 웹 관련 59/59·Node22 21/21·제품/고정 수신기 17/17·Node22 제품 12/12·고정 수신기 5/5·양쪽 lint/build·번들 일치 통과. 원본 대조 중 발견한 Session 배치·보충의 장기 본체 미연결은 다음 작업이다.

**2026-12-12 E1968 완료.** 정상 State 정리 뒤 같은 제품 Client의 후속 World가 장기 건설 본체를 다시 대여하고 반납한다([근거](docs/webpj-construction-session-reuse-1968-20261212.md)). Node26·22 최종 집중 각 3/3·제품 관련 18/18·Node22 관련 12/12·Electron lint 통과. 후속 World는 설치 전이며 제품 선행 guard가 남는다.

**2026-12-12 E1967 완료.** Native 장기 건설의 네 Canon 소비자가 교체된 현재 진단 장치를 조회한다([근거](docs/webpj-construction-current-diagnostics-1967-20261212.md)). Electron 전체 3,213/3,213·웹 관련 Node26·22 각 38/38·제품 관련 Node26 13/13·Node22 11/11과 양쪽 lint/build 통과. 실제 후속 Session 교체와 제품 선행 guard는 남는다.

**2026-12-12 E1966 완료.** Native 제품 Session이 같은 장기 건설 상태·본체를 사용하고 Runtime을 자동 대여·반납한다([근거](docs/webpj-construction-session-auto-1966-20261212.md)). 웹 전체 7,330/7,330·관련 53/53·제품 관련 17/17 및 양쪽 lint/build 통과. 세션 교체 실물·진단 현재 조회와 제품 선행 guard는 남는다.

**2026-12-12 E1965 완료.** 제품 Native 저장소의 보상·너겟 보충 콜백을 같은 장기 owner로 전환했다([근거](docs/webpj-product-reward-replenish-1965-20261212.md)). 웹 연관 37/37·제품 연관 Node26·22 각 10/10 및 양쪽 lint/build 통과. Session Runtime 자동 대여와 선행 guard는 남는다.

**2026-12-12 E1964 완료.** 제품 Native Session이 장기 보상 본체와 저장소 Buried 후처리를 공유한다([근거](docs/webpj-construction-session-gems-1964-20261212.md)). 웹 연관 34/34·제품 연관 Node26·22 각 15/15·Electron 전체 3,212/3,212 및 양쪽 lint/build 통과. 제품 보상·보충 콜백과 Session Runtime 자동 대여는 남는다.

**2026-12-12 E1963 완료.** 제품 Native 저장소의 신전·영역 콜백을 같은 장기 owner로 전환했다([근거](docs/webpj-product-vortex-devices-1963-20261212.md)). Node22 웹 전체 7,330/7,330·웹 연관 36/36·제품 연관 Node26·22 각 6/6 및 양쪽 lint/build 통과. 보상·보충과 Session Runtime 자동 대여는 남는다.

**2026-12-12 E1962 완료.** 제품 Native Session의 섬 실행기와 소유권 분배를 같은 장기 본체로 연결했다([근거](docs/webpj-construction-session-ownership-1962-20261212.md)). 웹 전체 7,330/7,330·연관 57/57·제품 연관 Node26·22 각 11/11 및 양쪽 lint/build 통과. 제품 저장소 콜백 전환과 Runtime 자동 대여는 남는다.

**2026-12-12 E1961 완료.** 제품 Session이 같은 장기 건설 상태를 빌리고 owner 일치를 확인한다([근거](docs/webpj-construction-session-shared-state-1961-20261212.md)). 웹 연관 52/52·Node22 제품 연관 11/11·Electron 전체 3,211/3,211 및 양쪽 lint/build 통과. 저장소 소비 콜백 전환과 Session Runtime 자동 대여는 남는다.

**2026-12-12 E1960 완료.** 장기 Client owner가 현재 권한·모드·Bounds·여백으로 너겟 보충을 수행한다([근거](docs/webpj-construction-nugget-replenish-1960-20261212.md)). 웹 집중·연관 30/30·Node22 27/27·Electron 연관 2/2 및 양쪽 lint/build 통과. 제품 저장소 콜백 전환과 Session 자동 대여는 남는다.

**2026-12-12 E1959 완료.** 너겟 보충이 모드 관문 뒤 현재 Bounds getter를 선택하도록 했다([근거](docs/webpj-nugget-replenish-current-bounds-1959-20261212.md)). 웹 집중·연관 29/29·Node22 3/3·Electron 연관 2/2 및 양쪽 lint/build 통과. 장기 owner의 보충 부모와 제품 콜백 전환은 남는다.

**2026-12-12 E1958 완료.** Native 제품 초기화에서 같은 장기 건설 owner를 준비하고 최종 종료 때 장치를 반납한다([근거](docs/webpj-construction-product-owner-1958-20261212.md)). 웹 전체 7,328/7,328·Electron 전체 3,210/3,210 및 집중 검사·양쪽 lint/build 통과. 저장소 소비 콜백 전환과 Session 자동 대여는 남는다.

**2026-12-12 E1957 완료.** 제품 장기 건설 설정·시계·화면·생산·Tell 장치 팩토리를 구현했다([근거](docs/webpj-construction-product-devices-1957-20261212.md)). 제품 집중 Node26·22 각 7/7·웹 Native 26/26·대응표 9/9 및 양쪽 lint/build 통과. 제품 owner와 실제 Session 자동 결선은 남는다.

**2026-12-12 E1956 완료.** 실제 저장소에 신전 상승·소유자·삭제·영역 소비 장치를 연결했다([근거](docs/webpj-construction-vortex-devices-1956-20261212.md)). 집중·연관 35/35·Node22 26/26·Electron 연관 7/7 및 양쪽 lint/build 통과. 제품 자동 설치·Session 대여는 남는다.

**2026-12-12 E1955 완료.** 장기 신전 상승 본체를 실제 섬·난수·가상 삭제에 연결했다([근거](docs/webpj-construction-vortex-ascend-1955-20261212.md)). 집중 각 27/27·Electron 전체 3,208/3,208·Node22 전체 7,327/7,327 및 양쪽 lint/build 통과. 저장소 소비 장치와 제품 자동 설치는 남는다.

**2026-12-11 E1954 완료.** 장기 신전 삭제 전처리를 실제 섬·영역·Damageable·생산 장치와 현재 Player에 연결했다([근거](docs/webpj-construction-vortex-pre-1954-20261211.md)). 웹 전체 7,326/7,326과 집중·연관 28/28·Node22 24/24·Electron 연관 7/7 및 양쪽 lint/build 통과. 신전 상승과 제품 자동 설치는 남는다.

**2026-12-11 E1953 완료.** 신전 삭제 전처리가 현재 Player getter를 실제 선택 위치마다 읽도록 확장했다([근거](docs/webpj-vortex-pre-current-player-1953-20261211.md)). 집중·연관 30/30·Node22 7/7·Electron 연관 2/2 및 양쪽 lint/build 통과. 장기 삭제 전처리와 상승 결선은 남는다.

**2026-12-11 E1952 완료.** 장기 신전 owner를 실제 섬·영역·현재 Player·생산 및 진단 장치에 결선했다([근거](docs/webpj-construction-vortex-owner-1952-20261211.md)). 집중·연관 28/28·Node22 23/23·Electron 전체 3,208/3,208 및 양쪽 lint/build 통과. 신전 삭제 전처리·상승과 제품 자동 설치는 남는다.

**2026-12-11 E1951 완료.** 신전 소유자 본체가 고정 Player 기록 외에 현재 기록 조회기를 지연 선택하도록 확장했다([근거](docs/webpj-vortex-current-player-1951-20261211.md)). 원본 864입력 포함 집중 37/37·Node22 15/15·Electron 연관 2/2 및 양쪽 lint/build 통과. 장기 신전 owner 조립·제품 결선은 남는다.

**2026-12-11 E1950 완료.** 같은 Native 표면·전초기지/신전 목록·난수로 실제 지역 도장과 투표를 결선했다([근거](docs/webpj-construction-region-vote-1950-20261211.md)). 집중·연관 42/42·Electron 연관 2/2·웹 전체 7,322/7,322 및 양쪽 lint/build 통과. 장기 신전·제품 자동 연결은 남는다.

**2026-12-11 E1949 완료.** 현재 Native 표면의 장기 지역 번호 조회와 원본 좌표 편향을 연결했다([근거](docs/webpj-construction-island-number-1949-20261211.md)). 집중·연관 31/31과 Electron 전체 3,208/3,208, 양쪽 lint/build 통과. 실제 도장·투표 및 신전 연결은 남는다.

**2026-12-11 E1948 완료.** 같은 redraw·미니맵·현재 Player와 Native 섬 실행기를 장기 영역 전역에 연결했다([근거](docs/webpj-construction-island-owner-1948-20261211.md)). 집중·연관 50/50·Node22 집중 20/20·Electron 연관 2/2 및 양쪽 lint/build 통과. 영역 도장/투표 본체·신전 상승과 제품 자동 설치는 남는다.

**2026-12-11 E1947 완료.** 같은 Native 저장소에서 오벨리스크 공개의 실제 생성·Pop·기존 객체 삭제를 확인했다([근거](docs/webpj-construction-gem-reveal-1947-20261211.md)). 집중·연관 검사와 Node22 전체 7,319/7,319 통과. 제품 자동 설치·영역·승천은 남는다.

**2026-12-11 E1946 완료.** 장기 오벨리스크 보상 본체의 실제 난수·제외 목록·현재 장치·진단·생성 경계를 결선했다([근거](docs/webpj-construction-gem-owner-1946-20261211.md)). 집중·연관 27/27, 웹 전체 7,318/7,318·Electron 전체 3,208/3,208 통과. 실제 공개·삭제와 제품 자동 설치·영역·승천은 남는다.

**2026-12-11 E1945 완료.** 실제 전투 너겟 반복 부모를 현재 시각·지역 seed와 같은 장기 단일 배치에 결선했다([근거](docs/webpj-construction-battle-nuggets-1945-20261211.md)). 집중 검사 24/24·Electron 연관 2/2 및 양쪽 lint/build 통과. 제품 자동 설치·보상·영역·상승은 남는다.

**2026-12-11 E1944 완료.** 같은 Native 저장소·현재 섬 owner·실제 Factory/Pop을 단일 난수 배치에 결선했다([근거](docs/webpj-construction-random-single-1944-20261211.md)). 웹 집중·연관 32/32·Electron 연관 2/2 및 양쪽 lint/build 통과. 너겟 반복 부모·보상·영역·승천과 제품 자동 설치는 남는다.

**2026-12-11 E1943 완료.** 실제 Client 난수와 장기 단일 배치·섬 후처리·보상 전역을 결합하고 World 반납 뒤 유지와 난수 불변을 확인했다([근거](docs/webpj-construction-random-owner-1943-20261211.md)). Electron 전체 3,208/3,208 통과. 실제 소비자 연결은 남는다.

**2026-12-11 E1942 완료.** 장기 건설 요청의 전체 MayPlace에 현재 Player·동맹·섬·TYPE과 공유 충돌 전역을 연결하고 간헐천의 섬 배열 조회 오류를 교정했다([근거](docs/webpj-construction-placement-request-1942-20261211.md)). 집중·연관 검사와 양쪽 빌드 및 Node26 전체 7,314/7,314가 통과했다. 장기 무작위·보상·영역·승천과 제품 자동 대여는 남는다.

**2026-12-11 E1941 완료.** Native 장기 배치 상태와 전체 판정기를 실제 저장소·게임 전역에 결합하고 World 반납 뒤 같은 소유권을 검증했다([근거](docs/webpj-construction-placement-owner-1941-20261211.md)). 현재 Player·동맹·섬 기록을 공급하는 MayPlace 호출과 건설 본체 연결, 무작위·보상·영역·승천 및 제품 자동 대여는 남는다.

**2026-12-11 E1940 작업 후 사용자 요청으로 일시 중지.** 실제 Native Client Session의 효과와 전체 Runtime pin을 같은 장기 건설 owner에 명시 대여하고 Session 종료·State 증빙 반납을 검증했다([근거](docs/webpj-construction-session-runtime-1940-20261211.md)). 제품 기본 경로는 아직 장기 owner를 생성하거나 자동 설치하지 않는다. 재개 시 i3a2b3a4의 장기 MayPlace·배치/무작위/보상/영역/승천을 먼저 진행하고, 이어 실제 Session 자동 대여·제품 선행 guard와 남은 LAN 복원 작업을 이어간다. 사용자 제한(포획/희생·특정 적 공격·승리 재현은 1-1~1-5·스커미시에서 아군 AI만, 다른 스테이지는 사용자 확인)과 D11 보류는 유지한다.

**2026-12-11 E1939 i3a2b3a3b1 완료.** 장기 건설 본체의 큰 효과를 현재 약한 Runtime에서 선택하고 실제 저장소·단독 장면에서 pin/반납을 검증했다([근거](docs/webpj-construction-runtime-body-1939-20261211.md)). 실제 Session·제품 결선은 남는다.

**2026-12-11 E1938 i3a2b3a3a 완료.** Native 건설 Runtime의 독립 약한 대여·호출 중 pin·반납/재결합 경계를 검증했다([근거](docs/webpj-construction-runtime-lease-1938-20261211.md)). 본체 효과·제품 연결은 남는다.

**2026-12-11 E1937 i3a2b3a2b2b2b 완료.** Native 장기 건설 확정이 같은 Client 기록기 playing과 현재 weak context를 사용한다([근거](docs/webpj-construction-replay-owner-1937-20261211.md)). Runtime 대여·배치 파이프라인·제품 결선은 남는다.

**2026-12-11 E1936 i3a2b3a2b2b2a 완료.** Native 장기 본체의 PlayerBounds가 실제 모드·미션·옵션·TYPE·방향표를 현재 값으로 읽도록 했다([근거](docs/webpj-construction-bounds-owner-1936-20261211.md)). 기록기·Runtime·제품 결선은 남는다.

**2026-12-11 E1935 i3a2b3a2b2b1 완료.** Native 건설 권한·배치·통지·간헐천 전역을 장기 owner에 결합하고 Canon 진단의 checking 형식 오류를 수정했다([근거](docs/webpj-construction-global-binding-1935-20261211.md)). 기록기·Bounds·Runtime·제품 결선은 남는다.

**2026-12-11 E1934 i3a2b3a2b2a 완료.** 실제 Native 저장소·Client의 패턴 여덟 TYPE과 요청·정리 전역을 장기 건설 상태에 결합했다([근거](docs/webpj-construction-pattern-binding-1934-20261211.md)). 나머지 상태·Runtime·제품 결선은 남는다.

**2026-12-11 E1933 i3a2b3a2b1 완료.** 건설 요청·정리가 원본 효과 뒤 현재 전역과 decoder 패턴을 선택하도록 했다([근거](docs/webpj-construction-current-globals-1933-20261211.md)). 실제 장기 Client 전역 결선은 남는다.

**2026-12-11 E1932 i3a2b3a2a 완료.** 건설 패턴의 퍼즐 조각·윈드 배리어 TYPE을 장기 GameAux에 추가해 보호 PE·대여/reset을 확인했다([근거](docs/webpj-construction-type-globals-1932-20261211.md)). 장기 건설 상태로의 참조 연결은 남는다.

**2026-12-11 E1931 i3a2b3a1 완료.** Native 장기 건설 Client 장치의 결합·교체·반납을 구현하고 실제 본체에서 선택 및 반납을 검증했다([근거](docs/webpj-construction-devices-1931-20261211.md)). 약한 Runtime·장기 전역·제품 결선은 남는다.

**2026-12-11 E1930 i3a2b2b2 완료.** 동일 Native 저장소와 backing의 장기 건설 본체를 한 번 구성하고 World 반납 뒤 같은 본체의 실제 확정·통지를 검증했다([근거](docs/webpj-construction-body-owner-1930-20261211.md)). 장기 상태/장치·제품 결선은 i3a2b3에 남는다.

**2026-12-11 E1929 i3a2b2b2b1 완료.** CPP 장기 건설 backing의 실제 SP·Player·옵션 소유자 정체성을 검증한다. Node26 30/30·Node22 2/2·C++1/1 통과([검증](docs/webpj-construction-backing-1929-20261211.md)). 건설 본체 생성·제품 연결은 남는다.

**2026-12-11 E1928 i3a2b2b2a 완료.** 실제 Native 건설 바인딩을 World·Player 할당 전 구성하고 짧은 World 반납 뒤 같은 본체로 받침9개·0x3f 통지를 실행했다. Node26 16/16·Node22 3/3·C++1/1·Electron 전체3,206/3,206 통과([검증](docs/webpj-native-construction-no-world-1928-20261211.md)). C++ 장기 소유자 생성·재사용 및 제품 결선은 남는다.

**2026-12-11 E1927 i3a2b2b1 완료.** 건설 본체의 Runtime 현재 Player 조회를 비용·Bounds·로컬 간헐천에 연결하고 선택 레코드의 지역 조회 뒤 보존을 확인했다. Node26 관련45/45와 새 비용3/3·Node22 13/13·Electron 재접속20/20 통과([검증](docs/webpj-construction-runtime-players-1927-20261211.md)). 다음은 World 없는 실제 장기 본체의 확정/통지 검증이다.

**2026-12-11 E1926 i3a2b2a 완료.** Player Bounds 지연 조회와 진단 중 선택 레코드 보존을 C++·원본439행으로 확인했다. C++6/6·Node26 관련33/33·Node22 7/7·웹 Node26 전체7,294/7,294 통과([검증](docs/webpj-geyser-current-player-1926-20261211.md)). 다음은 i3a2b2b World 없는 Native 본체와 지연 경로 결선이다.

**2026-12-11 E1925 i3a2b2a1 완료.** 건설 비용 부족 처리의 현재 Player base 선택과 콜백 뒤 선택 기록 보존을 C++과 대조했다. 원본1,778행 포함 Node26·22 각8/8, 바인딩/번들13/13, Electron 전체3,206/3,206 통과([검증](docs/webpj-construction-current-player-1925-20261211.md)). 다음은 Player 간헐천 Bounds 조회·선택 기록이다. 장기 Native 본체에는 아직 연결하지 않았다.

**2026-12-11 E1924 EL-LPRC-2a 완료.** Electron 실제 편집 창에서 사제·워크숍·다리·생산 항목의 우클릭/마우스·터치 길게 누르기 메뉴가 같고 사용자 사본이 유지됐다. 직접 큐는 E1923에 완료했다([검증](docs/elecpj-long-press-editor-1924-20261211.md)). 메타맵 2b는 선행 구현 뒤 확인하며, 다음은 Native 건설 복원이다.

**2026-12-11 E1923 EL-LPRC-2a1 완료.** 편집 이름 창·로그인 표시기의 직접 큐가 길게 누르기를 거치지 않음을 확인하고, 로그인 표시기가 수정 키 3개를 항상 켜던 오류를 고쳤다. 집중16/16·웹 Node22 전체7,288/7,288 통과([검증](docs/elecpj-long-press-direct-queue-1923-20261211.md)). 다음은 실제 편집 창 대상 비교 2a2다.

**2026-12-11 E1922 EL-LPRC-1 완료.** C++·Electron 설정 파일 양방향 호환, 미지 키 보존과 실제 창 Reset All 뒤 종료·재실행을 확인했다. 선택 전 원문/부재를 보존하고 현재 기본값의 직접 선택은 저장하도록 교정했다. Electron 전체3,204/3,204·웹 Node26 전체7,288/7,288 통과([검증](docs/elecpj-long-press-options-1922-20261211.md)). 다음은 EL-LPRC-2a다.

**2026-12-11 E1921 WB-LPRC-3 완료.** 실제 월드 생성 경로로 배치한 스톰 크리스탈까지 웹 대상별 입력 비교를 닫았다([E1921](docs/webpj-long-press-crystal-1921-20261211.md)). 자연 생성·실물 터치 확인은 별도다. 다음은 EL-LPRC-1이다.

**이전 완료(E1920).** 실제 지형 에지 팜의 세 입력 결과가 같다([E1920](docs/webpj-long-press-edge-farm-1920-20261211.md)). 스톰 크리스탈 1종이 남았다.

**이전 완료(E1919).** 실제 캠페인 제단·비석의 세 입력 비교와 Electron 전체3,201/3,201을 마쳤다([E1919](docs/webpj-long-press-altar-obelisk-1919-20261211.md)). 에지 팜·스톰 크리스탈이 남았다.

**이전 완료(E1918).** 신전·워크샾·간헐천의 세 실제 입력 비교와 웹 Node26 전체7,288/7,288을 마쳤다([E1918](docs/webpj-long-press-world-1918-20261211.md)). 에지 팜·제단·비석·크리스탈이 남았다.

**이전 완료(E1917).** 유닛·제네레이터·다리의 실제 우클릭과 마우스/터치 길게 누르기가 같은 SID·메뉴를 연다([E1917](docs/webpj-long-press-world-1917-20261211.md)). 나머지 일곱 월드 대상이 남았다.

**이전 완료(E1916).** Electron 전체 첫 실행 3,200/3,201 실패를 추적해 두 Fort와 실제 큐·월드 안정 관측을 검사 준비에 추가했다. 기존 보존 조건을 유지한 관련20/20·최종 전체3,201/3,201 통과([E1916](docs/elecpj-reconnect-fort-settle-1916-20261211.md)). 제품 두 창의 Fort 준비 순서는 EL-9e4d에서 별도 확인한다. 다음은 WB-LPRC-3b2c다.

**이전 완료(E1915).** Chat Helper와 짧은 클릭·이동 취소·기능 끔 실제 입력을 검증했다. 웹 Node22 전체7,288/7,288 통과([E1915](docs/webpj-long-press-chat-regression-1915-20261211.md)). 남은 월드 객체를 이어간다.

**이전 완료(E1914).** 예산·생산 항목의 실제 우클릭과 마우스/터치 길게 누르기 결과가 같다. 웹 Node26 전체7,288/7,288 통과([E1914](docs/webpj-long-press-ui-1914-20261211.md)). Chat Helper와 나머지 월드·회귀를 이어간다.

**이전 완료(E1913).** 사제·거주 구역 우클릭과 마우스/터치 길게 누르기의 SID·명령·문구가 같다. Electron 전체3,201/3,201 통과([E1913](docs/webpj-long-press-world-1913-20261211.md)). 나머지 3b 대상을 이어간다.

**이전 완료(E1912).** 모바일 시작 클릭 교정·터치 검증(E1911)에 이어 기존 입력과 허용 L2/L3를 재검증했다([E1911](docs/webpj-long-press-mobile-1911-20261211.md) · [E1912](docs/webpj-long-press-regression-1912-20261211.md)). 다음은 WB-LPRC-3b 대상별 비교다. 아래 E1910은 이전 중지 시점의 기록이다.

**이전 중지 기록(E1910).** WB-LPRC-1 설정/메뉴(E1906~E1907), 2a 상태기계/물리 허브·2b 실제 대상/폴링(E1908~E1910)을 구현·단위 검증했다([E1910 검증·인수인계](docs/webpj-long-press-input-1910-20261211.md)). Electron 전체3,201/3,201·웹 Node26 전체7,287/7,287·최종 집중110/110·Node22 집중28/28 통과. 실제 게임/별도 창은 이번 작업에서 실행하지 않았다. **재개 시 다음은 E1911 WB-LPRC-2c 모바일 기본 동작**이며 이어3a 기존/L2/L3 허용 범위·3b 실제 대상별 비교 →EL-LPRC-1·2a를 진행한 뒤 `EL-9e3c1i3a2b2` 현재 Player/Native 건설 본체로 돌아간다. 다음 정기는 Electron E1913·웹 Node26 E1914·웹 Node22 E1915다. 공격/포획·희생·승리 자동 재현은 캠페인1-1~1-5·스커미시에서 아군 AI로만 진행하고 그 외 해당 목표는 사용자 확인으로 남긴다. 단순 진입·대기·생산·건설은 허용한다. D11 보류와 실물/사람 검수의 별도 기준을 유지한다.

webpj·elecpj의 현재 상태·남은 작업·유효한 결정을 기록한다. 두 프로젝트의 커밋 코드는 WB다. 단위별 구현·검증은 `docs/webpj-*.md`·`docs/elecpj-*.md`와 각 [웹 대응표](webpj/PORT_MAP.tsv)·[Electron 대응표](elecpj/PORT_MAP.tsv)를 따른다. 정리 전 전문은 [E1905 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1905)과 그 앞 날짜별 보관본에 보존했다. 공통·cpppj는 [LEFT_JOBS.md](LEFT_JOBS.md), dotnetpj는 [LEFT_JOBS.dotnetpj.md](LEFT_JOBS.dotnetpj.md)가 기준이다.

**읽는 순서:** 0.1 현재 값·다음 작업 → [7절 Electron 진행판](#elecpj) → 3.1 웹 잔여 확인 → 0.5 작업 절차. 진행 요약은 각 프로젝트의 실행·플레이 가능 여부와 원본과의 동일성을 구분한다.

## 0. 한눈에 보기

### 0.1 현재 값 (2026-12-12 E2020)

**추가 완료(E1941):** Native 장기 배치 상태·기준점·목록과 전체 판정기의 소유권을 연결했다. 실제 요청 결선은 후속이다([근거](docs/webpj-construction-placement-owner-1941-20261211.md)).

**추가 완료(E1940):** 실제 Native Client Session에 건설 Runtime을 명시 대여하고 pin·Session 종료/State 반납을 검증했다([근거](docs/webpj-construction-session-runtime-1940-20261211.md)). 자동 설치·장기 MayPlace·제품 선행 guard는 남는다.

**추가 완료(E1939):** 장기 건설 본체의 큰 효과를 현재 Runtime에 연결했다([근거](docs/webpj-construction-runtime-body-1939-20261211.md)). 실제 Session 대여·MayPlace·제품 결선은 남는다.

**추가 완료(E1938):** Native 건설 Runtime의 독립 약한 대여·pin·반납/재결합을 검증했다([근거](docs/webpj-construction-runtime-lease-1938-20261211.md)). 실제 본체 효과·제품 연결은 남는다.

**추가 완료(E1937):** Native 장기 건설 기록기 playing·현재 weak context를 같은 본체에 결합했다([근거](docs/webpj-construction-replay-owner-1937-20261211.md)). Runtime·배치 파이프라인·제품 연결은 남는다.

**추가 완료(E1936):** Native 장기 PlayerBounds가 실제 옵션·미션·방향·TYPE을 읽도록 결합했다([근거](docs/webpj-construction-bounds-owner-1936-20261211.md)). 기록기·Runtime·제품 연결은 남는다.

**추가 완료(E1935):** Native 건설의 권한·배치·통지·간헐천 전역과 Canon 현재 진단을 같은 장기 owner에 결합했다([근거](docs/webpj-construction-global-binding-1935-20261211.md)). 기록기·Bounds·Runtime·제품 연결은 남는다.

**추가 완료(E1934):** Native 패턴8TYPE과 요청·정리 전역을 같은 실제 owner에 결합했다([근거](docs/webpj-construction-pattern-binding-1934-20261211.md)). 나머지 상태·Runtime·제품 연결은 남는다.

**추가 완료(E1933):** 건설 요청·정리의 현재 패턴·TYPE/마스크 선택 시점을 CPP와 맞췄다([근거](docs/webpj-construction-current-globals-1933-20261211.md)). 실제 장기 전역 결선은 남는다.

**추가 완료(E1932):** 건설 패턴의 두 원본 TYPE을 장기 GameAux에 추가하고 보호 PE·대여/reset을 확인했다([근거](docs/webpj-construction-type-globals-1932-20261211.md)). 건설 상태 결선은 남는다.

**추가 완료(E1931):** 장기 Client 장치의 필수 결합·현재 선택·교체·반납을 확인했다([근거](docs/webpj-construction-devices-1931-20261211.md)). Runtime 대여·장기 전역·제품 연결은 남는다.

**추가 완료(E1930):** 장기 본체의 구성·재시도·동일 객체 재사용과 World 반납 뒤 실제 확정/통지를 확인했다([근거](docs/webpj-construction-body-owner-1930-20261211.md)). 장기 상태/장치·제품 연결은 미완료다.

**추가 완료(E1929):** 장기 backing의 실제 소유자 정체성을 확인했다([근거](docs/webpj-construction-backing-1929-20261211.md)). 본체 생성·제품 결선은 남는다.

**추가 완료(E1928):** i3a2b2b2a 실제 Native 바인딩을 World/Player 전에 만들고 World 반납 뒤 같은 본체의 받침9개·통지와 동일 저장소를 검증했다([근거](docs/webpj-native-construction-no-world-1928-20261211.md)). 장기 소유자 결선은 b2b2b에 남는다.

**추가 완료(E1927):** i3a2b2b1 Runtime 현재 Player 지연 조회·간헐천 선택 record 결선을 확인했다([근거](docs/webpj-construction-runtime-players-1927-20261211.md)). World 없는 장기 본체와 제품 연결은 남는다.

**추가 완료(E1926):** i3a2b2a2 Player Bounds의 지연 조회·선택 기록 보존과 원본439행 세 경로를 검증해 부모 b2a를 완료했다([근거](docs/webpj-geyser-current-player-1926-20261211.md)). Native 본체 결선은 b2b에 남는다.

**추가 완료(E1925):** i3a2b2a1 건설 비용의 현재 Player 선택·선택 기록 보존을 구현했다([근거](docs/webpj-construction-current-player-1925-20261211.md)). Bounds 조회·Native 본체 결선은 남는다.

**추가 완료(E1924):** EL-LPRC-2a2 실제 Electron 편집 창의 세 객체·생산 메뉴를 세 입력으로 비교하고 터치 신뢰·파일 보존·오류0을 확인해 부모2a를 완료했다([근거](docs/elecpj-long-press-editor-1924-20261211.md)). 2b는 메타 선행 뒤다.

**추가 완료(E1923):** EL-LPRC-2a1 직접 입력 큐 검증과 로그인 표시기 수정 키 교정, 집중16/16·웹 Node22 전체7,288/7,288을 마쳤다([근거](docs/elecpj-long-press-direct-queue-1923-20261211.md)). 실제 편집 창 세 객체와 생산 도움말은 2a2에 남는다.

**추가 완료(E1922):** EL-LPRC-1 설정 양방향 교차, 실제 창 초기화/재실행 2개 언어, 선택 전 원문 보존·기본값 선택 저장을 검증했다([근거](docs/elecpj-long-press-options-1922-20261211.md)). 다음은 EL-LPRC-2a 편집기·직접 큐다.

**추가 완료(E1921):** 크리스탈 실제 월드 객체의 세 입력 Chromium 1/1, 월드12종·UI3종·회귀3종과 기존 L2/L3 허용 범위를 확인해 WB-LPRC-3을 완료했다([근거](docs/webpj-long-press-crystal-1921-20261211.md)). 크리스탈은 테스트가 배치했으며 자연 생성/실물 터치 확인이 아니다. 다음은 EL-LPRC-1이다.

**추가 완료(E1920):** WB-LPRC-3b2c2b2a 에지 팜 세 입력·기존 유닛/제네레이터/다리 Chromium 1/1 통과([근거](docs/webpj-long-press-edge-farm-1920-20261211.md)). 월드12종 중11종 완료, 크리스탈이 남았다.

**추가 완료(E1919):** WB-LPRC-3b2c2b1 제단·비석의 실제 입력 Chromium 2/2, Electron 전체3,201/3,201 통과([근거](docs/webpj-long-press-altar-obelisk-1919-20261211.md)). 월드12종 중10종 완료.

**추가 완료(E1918):** WB-LPRC-3b2c2a 신전·워크샾·간헐천과 기존 월드/회귀 Chromium 6/6, 웹 Node26 전체7,288/7,288 통과([근거](docs/webpj-long-press-world-1918-20261211.md)). 월드12종 중8종 완료.

**추가 완료(E1917):** WB-LPRC-3b2c1 유닛·제네레이터·다리 실제 입력과 기존 월드/회귀 전체5/5 통과([근거](docs/webpj-long-press-world-1917-20261211.md)). 월드12종 중5종을 확인했고 나머지7종을 이어간다.

**추가 완료(E1916):** Electron 재접속 보존 검사의 초기 수신 경합을 실제 Fort 두 개·양쪽 FIFO·월드 안정 관측으로 분리했다. 첫 전체3,200/3,201 실패 후 반복12/12·관련20/20·최종 전체3,201/3,201 통과([근거](docs/elecpj-reconnect-fort-settle-1916-20261211.md)). 두 창 Fort 준비 순서는 EL-9e4d에 남긴다.

**추가 완료(E1915):** WB-LPRC-3b2b Chat Helper·짧은 클릭·이동 취소·기능 끔을 포함한 Chromium 7/7, Node22 전체7,288/7,288 통과([근거](docs/webpj-long-press-chat-regression-1915-20261211.md)). 다음은 나머지 월드 객체다.

**추가 완료(E1914):** WB-LPRC-3b2a 예산·생산 항목 우클릭/마우스·터치 길게 누르기 2/2, 웹 Node26 전체7,288/7,288 통과([근거](docs/webpj-long-press-ui-1914-20261211.md)). 다음은 Chat Helper와 나머지 월드·회귀다.

**추가 완료(E1913):** WB-LPRC-3b1 사제·거주 구역 실제 우클릭/마우스·터치 길게 누르기 1/1 및 Electron 전체3,201/3,201 통과([근거](docs/webpj-long-press-world-1913-20261211.md)). 다음은 나머지 월드·UI·회귀 3b2다.

**추가 완료(E1912):** WB-LPRC-3a 입력·설정 집중30/30(이전 관련57/57), 기존 메뉴·L2 9/9, 허용 AI·튜토리얼 L3 5/5, 캠페인16개 시작·대기16/16 통과([근거](docs/webpj-long-press-regression-1912-20261211.md)). 다음은 3b 대상별 Playwright이며 정기 Electron 전체는 E1913이다.

**추가 완료(E1911):** WB-LPRC-2c와 부모2를 완료했다. Chromium 터치 시작의 click `isPrimary=false` 결함을 주 포인터 ID로 교정하고 Canvas 선택·iOS 콜아웃 억제를 명시했다. 터치 Playwright 1/1·웹 집중57/57·Electron9/9·양쪽 lint/build 및 대응표/경계 통과. iOS 실기기 확인은 M5에 남는다([근거](docs/webpj-long-press-mobile-1911-20261211.md)). 다음은 WB-LPRC-3a다.

**추가 완료(E1906~E1910):** WB-LPRC-1 설정 저장/백업/Reset·메인 Options/정확 Tell·6개 언어7키, 2a 순수/물리 상태기계·문맥 취소와 2b 실제 UI/월드 대상·폴링을 연결했다. 최종 집중110/110·Node22 집중28/28·Electron 연관7/7·번들/분리3/3·양쪽 lint/build·대응표/경계와 Electron 전체3,201/3,201·웹 Node26 전체7,287/7,287 통과. WebMCP 합성 DOM과 직접 큐는 변환하지 않으며 실제 입력 단계에서 상태/패킷/Guide 뒤 기한을 확인한다. 당시의 미완료 경계는 [E1910 인수인계](docs/webpj-long-press-input-1910-20261211.md)에 있으며 모바일2c는 이후 E1911에서 완료했다.

**LAN 현재 위치(2026-12-12 E1987).** 재접속 제품 배선 `EL-9e3c1` a~h와 전체 복원 i1~i3a2b1(E1901~E1905), i3a2b2a 비용·Bounds 현재 Player 선택(E1925~E1926), b2b1 Runtime 지연 Player 결선(E1927), b2b2a World 없는 실제 본체의 확정/통지(E1928)를 마쳤다. b2b2b1 backing 소유자 정체성(E1929)과 b2b2b2 장기 본체의 생성·재사용(E1930)을 마쳤다. i3a2b3a1 Client 장치 결합·반납(E1931)도 마쳤다. i3a2b3a2a 건설 패턴 TYPE 전역(E1932)을 추가했다. i3a2b3a2b1 요청·정리 현재 전역 선택(E1933)을 마쳤다. i3a2b3a2b2a 패턴·요청 전역 결합(E1934)을 마쳤다. i3a2b3a2b2b1 권한·배치·통지·간헐천 전역(E1935)을 결합했다. i3a2b3a2b2b2a 장기 Bounds(E1936)를 결합했다. i3a2b3a2b2b2b 기록기 결합(E1937)도 마쳤다. i3a2b3a3a 독립 Runtime 대여(E1938)를 마쳤다. i3a2b3a3b1 본체 효과 연결(E1939)을 마쳤다. i3a2b3a3b2a 실제 Session의 명시 대여(E1940)를 마쳤다. i3a2b3a4a·b 장기 배치 소유권과 요청 결선(E1941~E1942)을 마쳤다. i3a2b3a4c1 난수 소유권(E1943)과 c2a 단일 배치(E1944)와 c2b 너겟 반복(E1945)을 마쳤다. c3a 보상 본체(E1946)와 c3b 실제 공개·삭제(E1947)를 마쳤다. c3c1 영역 전역·섬 실행기(E1948)를 마쳤다. c3c2a 지역 조회(E1949)와 c3c2b 도장/투표(E1950)를 마쳤다. c3c3a 신전의 현재 Player 조회(E1951)를 마쳤다. c3c3b 신전 owner(E1952)를 마쳤다. c3c3c1 삭제 전처리 현재 Player 조회(E1953)와 c3c3c2 장기 삭제 전처리(E1954)와 c3c3c3a 상승 본체(E1955)와 c3c3c3b 저장소 소비 장치(E1956)를 마쳤다. 제품 장치 팩토리 b3a3b2b1(E1957)과 제품 owner 준비 b3a3b2b2a(E1958)와 보충 Bounds getter b3a3b2b2b1(E1959)과 장기 보충 부모 b3a3b2b2b2(E1960)와 제품 Session 상태 공유 b3a3b2b2b3a(E1961)와 Session 섬·소유권 b3a3b2b2b3b1(E1962)과 제품 신전·영역 콜백 b3a3b2b2b3b2a(E1963)와 Session 보상 본체 b3a3b2b2b3b2b1(E1964)과 제품 보상·보충 콜백 b3a3b2b2b3b2b2(E1965)를 마쳤다. b3a3b2b3a Session 자동 대여와 건설 상태 공유(E1966)를 마쳤다. b3a3b2b3b1 현재 진단 조회(E1967)를 마쳤다. b3a3b2b3b2 실제 후속 Session 재대여(E1968)를 마쳤다. 제품 선행 guard(E1969)를 마쳤다. Session 배치 상태·판정기 i3a2b3a4d1(E1970)을 마쳤다. Session 너겟 보충·무작위 배치 i3a2b3a4d2(E1971)를 마쳤다. i3a2c1 Carrier15F 장기 수신기(E1972)를 마쳤다. i3a2c2 Session 고정 본문(E1973)을 마쳤다. i3a2c3a 제품 전송 공장(E1974)을 마쳤다. i3a2c3b Session 대여·guard·배송(E1975)을 마쳤다. i3a2d1 두 Client 초기 배치(E1976), i3a3a 세 Client 초기 비교(E1977), i3a3b 선출·원격 입장(E1978), i3a3c1 SP·시각(E1979), i3a3c3a TCP 포트 반납(E1980), i3a3c2a 압축 객체 실제 배송(E1981), i3a3c2b1 지형 캐시 보존(E1982), i3a3c2c1 비영 전투 seed 패킷(E1983), i3a3c3b1 직접 TCP 소켓 범위(E1984), i3a3c2b2a 거주 구역 후처리(E1985), i3a3c2c2a 실제 난수 호출의 C++ 본문 대조(E1986)를 마쳤다. 다음 i3a2d2 동일 조건 CPP 비교·세 Client 풀 차이 → i3a3c 세 Client 상태 보존 → i3b 고정 MOD/거절 → i3c 대응표 판정 순이다. 2026-12-05~11 사용자 목표 재개 기간(E1760~E1905, E1852~E1854 번호는 쓰지 않음)의 묶음별 범위는 2절, 완료/남음은 아래 ‘현재 LAN 경계’와 7.4절 EL-9, 정리 전 단위 문단은 [E1905 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1905)에 있다. [세션 반납 E1887](docs/elecpj-recovery-retire-1887-20261211.md) · [입력 뒤 감시 E1900](docs/elecpj-health-frame-1900-20261211.md) · [63h 복원 E1902](docs/elecpj-reconnect-receive-1902-20261211.md) · [건설 저장소 E1905](docs/elecpj-native-construction-storage-1905-20261211.md). 지난 정리 뒤 E1887~E1905는 아래 네 주제다.

| 주제 | 단위 | 연결·확인한 것 | 남은 것 |
| --- | --- | --- | --- |
| 세션 반납·출하 복구 장치 EL-9e3c1d·e | E1887~E1890 | CPP `RetireRecovery`의 실제 Session 반납·늦은 게시 거부, 메인 복구 서비스·제한 IPC·Node 비노출 렌더러 대리와 Native reader의 Ordinary 저장/읽기/삭제, Reset All 반납·잠금과 빌드 창 실물 | 두 창 관측(EL-9e3c2) |
| 복구 캡처·LAN MOD 수명 EL-9e3c1f | E1891~E1896 | 캡처/refresh IPC·신뢰 검증, 실제 전투 lease 캡처(routes·MOD·battleId·seed), LAN MOD 고정 실행·오류 통지(미니맵 임시 배치 교정 포함), State7 End 장벽·메뉴 복귀 Dispose(State4 VM 유지)·최종 Quit/Reset All 반납 순서 | 없음(고정 MOD 복원 확인은 i3b) |
| 일반 재접속 입력·감시 EL-9e3c1g·h | E1897~E1900 | StateReconnect/ForceServerDeath reload 구분, 실제 Client 장치·시작 질문 HTML Yes의 같은 큐, 복구 실패 Return의 `FinalizeBattleLeave`·미션 인수 제외, 입력 뒤 감시 1회·로그인 타이머 1회 | 결과 Fort 안내 배치(EL-8b3a2f)·저장 있는 Yes 복귀(EL-8b3a2b2c) |
| 전체 복원 EL-9e3c1i 앞부분 | E1901~E1905 | 서버 인수 OS 대기, 63h 환불·결과17/18·전투14 복원, 장기 시간 수신기(경계57파일/15파일), Native 건설8F·받침9개3fh 왕복과 Electron 분할 행(227행), 건설 장기 저장소 뷰·현재 Player 전송 버퍼 공유 교정 | i3a2b2~d·i3a3·i3b·i3c(7.4절) |

| 프로젝트 | 실행·플레이 | 원본과의 동일성·남은 확인 |
| --- | --- | --- |
| webpj | 클릭 시작·메뉴·설정·도움말·6개 언어, 일반31·데모3경로 진입과 스커미시가 동작한다. 생산·건설·주문·게임 메뉴·승패 흐름·진행 저장을 연결했다. | 고정 기준선의 이식 대상 partial/todo0. L2 세 화면비와 허용된 L3를 대조했다. 캠페인 목표 수행 전반의 동일성·소리 청취·물리 환경·사람 문장 검수는 미완료다. |
| elecpj | 개발 실행과 Windows x64 ZIP에서 메뉴·미션·파일 저장·정상 종료, 해상도/전체화면이 동작한다. Edit·Test Battle 왕복·시나리오 편집, 내장 로컬 서버와 메인 Multiplayer의 LAN 대기실 입장/취소를 실제 두 창으로 연결했다. 대기실 Start 뒤 State7~10·두 월드 Ready·양쪽 완료는 한 프로세스의 두 제품 Client로 확인했다(E1849, 실제 두 창 Start·전투는 미확인). | 게임 코어는 웹 판정을 공유한다. 파일·패킷·저장/메뉴 장치는 CPP 관측과 대조했다. LAN은 E1763~E1905에서 일반 전투 시작·Native 장기 송신과 제품 기본값 켜기·MOD 전투·저장/복구 거래·재접속 후보 선택/읽기/요청 인계와 재접속 제품 배선 a~h(State15 인수·원격 요청/거절·세션 반납·출하 복구 장치·복구 캡처/MOD 수명·일반 입력·입력 뒤 감시)까지 모듈·한 프로세스 제품 Client 단위로 CPP와 대조·연결했다(아래 ‘현재 LAN 경계’). 재접속 전체 복원(EL-9e3c1i, i1~i3a2b1 완료)·메타 Source/장면·실제 두 창 Start/전투, Electron 창의 CPP L2 직접 픽셀 대조와 자연 완주는 남았다. |

- **사용자 실제 완주(webpj):** 캠페인1-1~1-6·2-1~2-5·3-1·**3-3·3-4(2026-12-07 사용자 보고: 완주, 문제 없음)**, 사제 훈련 ‘비밀’ 제외8개. 자연 완주 보고는 L3/L4b 오라클 일치나 재실행 후 저장 확인으로 합산하지 않는다. [보고](docs/webpj-manual-play-results-20261201.md) · [사제 훈련 기록 보완](docs/webpj-priest-training-progress-20261201.md)
- **동일성 기준:** Tutorial1 Load/Start의 시드·덤프·논리 화면, 일반31미션 시작5/30/120프레임, 캠페인16개 브리핑/시작/대기1200프레임을 대조했다. L2는 4:3·16:9·16:10에서 화면 차이0픽셀, 덤프 허용 차이는 `sp 1`·`player:*`다. 과거 M1 메뉴는 E1541 확대 전 표시 조건으로 비교한다(3.3절). Tutorial4 `a220` 생산 하위 메뉴의 알려진8,656픽셀 차이는 유지한다.
- **현재 LAN 경계(7.4절 EL-9):** 모듈 port·CPP/Node 대조, 한 프로세스 두 제품 Client 검사(E1842·E1849)와 실제 창의 제품 GUI 완료(E1762·E1787)를 구분한다. [두 앱 입장](docs/elecpj-multiplayer-menu-1762-20261205.md) · [메뉴 Start](docs/elecpj-general-battle-menu-start-1787-20261206.md) · [기본값 켜기](docs/elecpj-native-default-on-1847-20261209.md) · [두 앱 Start](docs/elecpj-two-app-start-1849-20261209.md)
  - 완료: EL-9a 서버·EL-9b 전송/수명·대기실(EL-9c4a·b1·b2)부터 일반 전투 시작(EL-9e1a·b·d·e와 e1c의 앞단·Fort 로그인·Native 장기 송신/제품 활성화·두 World Ready, E1763~E1849), 제품 입력 caller(c2c4b, E1856), 저장(EL-9e2a·b·c1·c2·c3a~d, E1780~E1781·E1857~E1859·E1868~E1870), 복구 모듈·재접속 결정/인계(EL-9e3a·b, E1860~E1863·E1871~E1873)·재접속 제품 배선 a~h(EL-9e3c1a~h, E1874·E1885~E1900)와 전체 복원 i의 i1·i2·i3a1·i3a2a·i3a2b1(E1901~E1905)까지 — 묶음별 범위는2절 표, 체크는7.4절에 있다.
  - 남음: 전체 복원 나머지(EL-9e3c1i3a2b2~d·i3a3·i3b·i3c)·실제 두 창(EL-9e3c2, Yes 복귀 포함) → 메타 Source(c1b)·메타 장면(EL-9d)·메타 기본 이름(WB/EL-CP1456-1) → 실제 두 창 Start·전투(EL-9e4) → 실제 검색 두 앱 마감(c3a2/c3a3)·실물/교차 검증(EL-9g). 제품 Native 잔여(할당 덤프·Tell·메뉴 SP 표시, EL-9e1c3b3b2b3c~d)도 남았다. Session 지역 수신기 guard e는 E1969·E1975 완료.

| 기준 값 | 최신 근거 |
| --- | --- |
| cpppj | 제품1462 `8d4f81b65`(길게 누르기 CP-LPRC-1~4·메타 기본 이름 결선은 1450~1456, 사용자 제보 대응은 1458~1462); 최신 ZIP1431은 제품1428이라 이후 수정 미포함. 웹 고정 기준선은 제품1313 `225553df`다. CP1447 변경3행은 E1731, CP1448 영역 reader/Session2행은 E1774에서 판정 완료, CP1450~1456의 남은 판정 필요1행(당초9행)은 WB-LPRC·WB/EL-CP1456-1 후속이고, CP1458~1462는 E1875~E1880에서 반영했다(3.4·3.6절). |
| 웹 대응표 | 1,160행, 대상1,007단위(port275·session732), partial/todo0·오류0(2026-12-11 E1905 뒤 정리에서 `port-map` exit0 재확인). 제외153행은 Electron 범위로 추적한다. 기준선 뒤 CPP 변경의 판정 필요1행(E1907 메뉴1행·E1909 조회5행·E1910 입력2행 소비)·대응표 밖51파일은3.6절에 있다. |
| Electron 대응표 | 228행: port120·adapt25·partial12·todo58·skip12·-1(E1871 `RawBattleReconnect` todo→port, E1873 `UberReconnect.inc` todo→partial). root57은 port45·adapt12로 완료. E1904 NativeConstruction 분할1행 port를 추가했다. 원천 일치(2026-12-11 E1905 뒤 정리 재확인). 단계 상위 체크는5/14다. |
| 번들·자료 | 웹 커밋 번들6,124,651바이트(E1975 최종 재빌드, Git 추적, 한도 9.9MB 통과). Electron 작업 트리 번들7,584,850바이트(E1975 최종 빌드, Git 제외 — 실제 창 시험 전 다시 빌드). 공개 자산510파일, 웹 fixture manifest1,346항목(기존1,340+비교 입력6). |
| 공유 경계 | 57파일·직접 throw28곳/15파일(E1903이 시간 응답 주소 오류를 Front에서 시계 공장으로 옮김). 웹은 Electron 전용 모듈을 import하지 않는다. |

| 최신 검증 | 결과 | 다음 정기 차수 |
| --- | --- | --- |
| 두 Client 초기 배치 E1976 | Electron 전체 3,223/3,223·최종 두 Client Node26·22 각 1/1·CPP 중앙섬/완료 연관 31/31·Electron lint | i3a2d1 완료, 동일 조건 CPP·세 Client 풀 비교 남음 |
| Carrier Session 대여 E1975 | 제품 Node26·22 관련 각 15/15·최종 실제 Session 각 1/1·typed 수신 3/3·양쪽 lint/build·번들 일치·대응표/경계 | i3a2c 및 수신기 guard 완료, 초기 배치 실물 남음 |
| Carrier 전송 공장 E1974 | 웹 전체 7,331/7,331·제품 관련 20/20·Node22 제품 14/14·웹 5/5·양쪽 lint/build·대응표/경계 | i3a2c3a 완료, Session 등록·guard·배송 남음 |
| Carrier Session 고정 본문 E1973 | Electron 전체 3,221/3,221·고정/제품 Node26·22 각 7/7·typed 실제 수신 3/3·양쪽 lint/build·번들 일치·대응표/경계 | i3a2c2 완료, 제품 설치·대여는 남음 |
| Carrier 고정 수신기 E1972 | Node26 관련 15/15·Node22 집중 6/6·Electron lint/build·대응표/경계 | i3a2c1 완료, Session 본문·제품 설치/대여는 남음 |
| Native Session 보충 연결 E1971 | Node22 웹 전체 7,330/7,330·웹 관련 50/50·제품 Node26·22 각 16/16·양쪽 lint/build·대응표/경계 | b3a4d2 완료, 다음 Carrier 15F |
| Native Session 배치 공유 E1970 | 웹 전체 7,330/7,330·Electron 전체 3,214/3,214·Node22 웹 관련 56/56·제품 관련 16/16·양쪽 lint/build·대응표/경계 | b3a4d1 완료, Session 너겟 보충·무작위 배치는 남음 |
| 건설 Native 선행 guard E1969 | 웹 관련 59/59·Node22 21/21·제품/수신기 17/17·Node22 제품 12/12·수신기 5/5·양쪽 lint/build·번들 일치·대응표/경계 | b3a3b2b3c·b3b 건설 갈래 완료, Session 배치/보충 결선은 남음 |
| 건설 Session 재대여 E1968 | 최종 Node26·22 집중 각 3/3·제품 관련 18/18·Node22 관련 12/12·Electron lint | b3a3b2b3b2 완료, 제품 guard는 남음 |
| 건설 Canon 현재 진단 E1967 | Electron 전체 3,213/3,213·웹 관련 Node26·22 각 38/38·제품 관련 Node26 13/13·Node22 11/11·양쪽 lint/build·대응표/경계 | b3a3b2b3b1 완료, Session 교체·guard는 남음 |
| Session 건설 자동 대여 E1966 | 웹 전체 7,330/7,330·관련 53/53·제품 관련 17/17·양쪽 lint/build·대응표/경계 | b3a3b2b3a 완료, 진단 현재 조회·세션 교체 및 guard는 남음 |
| 제품 보상·보충 콜백 E1965 | 웹 연관 37/37·제품 연관 Node26·22 각 10/10·양쪽 lint/build·대응표/경계 | i3a2b3a3b2b2b3b2b2 완료, Session 자동 대여는 남음 |
| 제품 Session 보상 본체 E1964 | 웹 연관 34/34·제품 연관 Node26·22 각 15/15·양쪽 lint/build·대응표/경계 | i3a2b3a3b2b2b3b2b1 완료, 제품 보상·보충 콜백은 남음 |
| 제품 신전·영역 콜백 E1963 | 웹 연관 36/36·제품 연관 6/6·양쪽 lint/build·대응표/경계 | i3a2b3a3b2b2b3b2a 완료, 보상·보충 콜백은 남음 |
| 제품 Session 섬·소유권 E1962 | 웹 연관 57/57·제품 연관 Node26·22 각 11/11·양쪽 lint/build·대응표/경계 | i3a2b3a3b2b2b3b1 완료, 제품 콜백 전환은 남음 |
| 제품 Session 장기 상태 E1961 | 웹 집중·연관 52/52·제품 집중 Node26·22 각 11/11·양쪽 lint/build·대응표/경계 | i3a2b3a3b2b2b3a 완료, 소비 콜백과 Runtime 대여는 남음 |
| Native 장기 너겟 보충 E1960 | 웹 집중·연관 30/30·Node22 27/27·Electron 연관 2/2·양쪽 lint/build·대응표/경계 | i3a2b3a3b2b2b2 완료, 제품 소비 전환은 남음 |
| 너겟 보충 현재 Bounds E1959 | 웹 집중·연관 29/29·Node22 3/3·Electron 연관 2/2·양쪽 lint/build·대응표/경계 | i3a2b3a3b2b2b1 완료, 장기 보충 부모는 남음 |
| 제품 장기 건설 owner E1958 | 제품 집중 Node26·22 각 8/8·웹 Native 26/26·양쪽 lint/build·대응표/경계 | i3a2b3a3b2b2a 완료, 소비 전환·Session 대여는 남음 |
| 제품 건설 장치 E1957 | Electron 제품 설치 집중 Node26·22 각 7/7·웹 Native 26/26·양쪽 lint/build·대응표/경계 | i3a2b3a3b2b1 완료, 제품 자동 설치·Session 대여는 남음 |
| Native 신전 소비 장치 E1956 | 웹 집중·연관 35/35·Node22 26/26·Electron 연관 7/7·양쪽 lint/build·대응표/경계 | i3a2b3a4c3c3c3b 완료, 제품 자동 설치는 남음 |
| Native 신전 상승 본체 E1955 | Node26·Node22 집중 각 27/27·양쪽 lint/build·대응표/경계 | i3a2b3a4c3c3c3a 완료, 저장소 소비 장치는 남음 |
| Native 신전 삭제 전처리 E1954 | 웹 집중·연관 28/28·Node22 24/24·Electron 연관 7/7·양쪽 lint/build·대응표/경계 | i3a2b3a4c3c3c2 완료, 상승 본체는 남음 |
| 신전 삭제 현재 Player E1953 | 웹 집중·연관 30/30·Node22 7/7·Electron 연관 2/2·양쪽 lint/build·대응표/경계 | i3a2b3a4c3c3c1 완료, 장기 삭제/상승 본체는 남음 |
| Native 신전 owner E1952 | 웹 집중·연관 28/28·Node22 23/23·양쪽 lint/build·대응표/경계 | i3a2b3a4c3c3b 완료, 삭제 전처리·상승·제품 연결은 남음 |
| 신전 현재 Player E1951 | 웹 집중·연관 37/37·Node22 15/15·Electron 연관 2/2·양쪽 lint/build·대응표/경계 | i3a2b3a4c3c3a 완료, 장기 신전 owner 결선은 남음 |
| Native 영역 도장·투표 E1950 | 웹 집중·연관 42/42·Electron 연관 2/2·양쪽 lint/build·대응표/경계 | i3a2b3a4c3c2 완료, 신전 및 제품 연결은 남음 |
| Native 섬 지역 조회 E1949 | 웹 집중·연관 31/31·양쪽 lint/build·대응표/경계 | i3a2b3a4c3c2a 완료, 도장/투표·신전 연결은 남음 |
| Native 영역·섬 전역 E1948 | 웹 집중·연관 50/50·Node22 20/20·Electron 연관 2/2·양쪽 lint/build·대응표/경계 | i3a2b3a4c3c1 완료, 실제 도장/투표·신전 상승은 남음 |
| Native 보상 공개 E1947 | 웹 집중 19/19·연관 9/9·Electron 연관 2/2·양쪽 lint·대응표/경계 | i3a2b3a4c3b 완료, 제품 자동 설치·영역·승천은 남음 |
| Native 오벨리스크 보상 E1946 | 웹 집중·연관 27/27·양쪽 lint/build·대응표/경계 | i3a2b3a4c3a 완료, 실제 공개·삭제 확인은 남음 |
| Native 전투 너겟 배치 E1945 | 웹 집중·연관 24/24·Electron 연관 2/2·양쪽 lint/build·대응표/경계 | i3a2b3a4c2 완료, 제품 자동 설치·보상·영역·상승은 남음 |
| Native 단일 난수 배치 E1944 | 웹 집중·연관 32/32·Electron 연관 2/2·양쪽 lint/build·대응표/경계 | i3a2b3a4c2a 완료, 너겟 반복 부모는 남음 |
| Native 난수 소유권 E1943 | 웹 집중 15/15·Farm/지형 연관 16/16·양쪽 lint/build·대응표/경계 | i3a2b3a4c1 완료, 실제 배치·보상 소비자 결선은 남음 |
| Native 건설 배치 요청 E1942 | 웹 집중·연관 28/28·Electron 연관 2/2·양쪽 lint/build·대응표/경계 | i3a2b3a4b 완료, 무작위·보상·영역·승천과 제품 자동 대여는 남음 |
| Native 배치 소유권 E1941 | 웹 집중·연관 27/27·Electron 연관 2/2·양쪽 lint/build·대응표/경계 | i3a2b3a4a 완료, 실제 현재 전역 공급·건설 요청 결선은 남음 |
| 실제 Session Runtime 명시 대여 E1940 | Node26/22 각41/41·실제 Native Session 양쪽 각2/2·C++1/1 | b3a3b2a 완료, 제품 자동 대여·MayPlace는 남음 |
| 건설 본체 Runtime 효과 E1939 | C++1/1·Node26/22 각27/27, 단독 본체의 선택·pin·반납 | b3a3b1 완료, 실제 Session·제품 연결은 남음 |
| 건설 Runtime 대여 E1938 | C++1/1·Node26/22 각13/13, 선택 pin·반납/재결합 | b3a3a 완료, 본체 효과·제품 연결은 남음 |
| Native 기록기 결합 E1937 | C++1/1·Node26/22 각30/30, 실제 확정·weak context 교체 | b3a2b2b2b 완료, Runtime·제품 결선은 남음 |
| Native 장기 Bounds E1936 | C++1/1·Node26/22 각18/18·Electron 34/34, 원본439행·현재 옵션/방향 | b3a2b2b2a 완료, 기록기·Runtime·제품 결선은 남음 |
| Native 건설 전역 결합 E1935 | C++2/2·Node26/22 각44/44·Electron 42/42, 실제 Canon 진단/받침 | b3a2b2b1 완료, 기록기·Bounds·Runtime·제품 결선은 남음 |
| Native 패턴 전역 결합 E1934 | C++1/1·Node26/22 각21/21, World/Player 없는 현재 값 | b3a2b2a 완료, 나머지 상태·Runtime·제품 결선은 남음 |
| 건설 현재 전역 선택 E1933 | C++2/2·Node26/22 각26/26·Electron 8/8, 원본1,236행 | b3a2b1 완료, 실제 장기 전역 결선은 남음 |
| 건설 TYPE 전역 E1932 | C++1/1·Node26 30/30·Node22 30/30·Electron 42/42, 보호 PE·대여/reset | b3a2a 완료, 건설 상태 결선은 남음 |
| 장기 Client 장치 E1931 | C++1/1·Node26 7/7·Node22 7/7, 현재 장치 교체·반납 | b3a1 완료, Runtime/전역·제품 결선은 남음 |
| 장기 본체 E1930 | C++1/1·Node26 6/6·Node22 6/6, World 반납 뒤 실제 확정 | b2b2b2 완료, 장기 상태/장치·제품 결선은 남음 |
| 장기 backing E1929 | C++1/1·Node26 30/30·Node22 2/2, SP·Player·옵션 소유자 정체성 | b2b2b1 완료, 본체·제품 결선은 남음 |
| World 없는 건설 E1928 | C++1/1·Node26 16/16·Node22 3/3, 실제 Native 9개 받침·통지 | b2b2a 완료, 장기 소유자는 남음 |
| Runtime Player 결선 E1927 | Node26 관련45/45·추가3/3·Node22 13/13·Electron 재접속20/20·번들 일치1/1 | i3a2b2b1 완료, World 없는 실제 본체는 남음 |
| Bounds 현재 Player E1926 | CPP6/6·Node26 관련33/33·Node22 7/7·건설/저장소20/20 | i3a2b2a 완료, Native 본체 결선 남음 |
| 건설 현재 Player E1925 | CPP 1/1·Node26/22 각8/8·기존 바인딩/저장소/번들13/13 | i3a2b2a1 완료, Bounds·Native 결선 남음 |
| 편집 창 E1924 | 사제·워크숍·다리·생산 메뉴 우클릭/마우스·신뢰 터치 길게 누르기, 파일 보존·직접 큐2/2 | EL-LPRC-2a 완료, 2b는 메타 선행 뒤 |
| 직접 큐 E1923 | 로그인·편집 이름의 즉시 왼쪽 큐 및 수정 키, Node26 집중16/16·Node22 새 검사2/2 | EL-LPRC-2a1 완료, 실제 창 2a2 다음 |
| 설정 교차 호환 E1922 | 실제 C++ ↔ Electron 파일·선택 전 보존·쓰기 실패 재시도, 실제 창 초기화/재실행 영어·한국어 통과 | EL-LPRC-1 완료, 2a 편집기·직접 큐 다음 |
| 크리스탈 E1921 | 실제 월드에 테스트 배치한 객체 세 입력 Chromium 1/1 | WB-LPRC-3b·3 완료, 자연 생성/실물 터치 별도 |
| 에지 팜 E1920 | 실제 지형의 세 입력과 기존 월드 사례 Chromium 1/1 | WB-LPRC-3b2c2b2a 완료, 크리스탈 남음 |
| 제단·비석 E1919 | 두 캠페인 실제 세 입력 비교 Chromium 2/2 | WB-LPRC-3b2c2b1 완료, 에지 팜·크리스탈 남음 |
| 신전·워크샾·간헐천 E1918 | 세 대상과 기존 월드/회귀 Chromium 6/6 | WB-LPRC-3b2c2a 완료, 나머지4종 |
| 추가 월드 입력 E1917 | 유닛·제네레이터·다리와 기존 월드/회귀 Chromium 5/5 | WB-LPRC-3b2c1 완료, 나머지7종 |
| 재접속 검사 경합 E1916 | 최초 전체 실패1 → 실제 Fort/큐 안정 뒤 보존12/12·관련20/20·최종 전체3,201/3,201 | 테스트 준비만 변경. 제품 두 창 준비 순서는 EL-9e4d |
| Chat·입력 회귀 E1915 | Chat Helper와 짧은 클릭·이동 취소·꺼짐 포함 Chromium 7/7 | WB-LPRC-3b2b 완료, 나머지 월드 객체 |
| UI 입력 E1914 | 예산·생산 항목 우클릭/마우스·터치 길게 누르기 2/2 | WB-LPRC-3b2a 완료, Chat Helper와 나머지 대상 |
| 월드 입력 E1913 | 사제·거주 구역 우클릭/마우스·터치 길게 누르기 1/1 | WB-LPRC-3b1 완료, 나머지 3b2 |
| 기존 회귀·기준선 E1912 | 웹 집중30/30·기존57/57·메뉴/L2 9/9·허용 L3 5/5·캠페인 대기16/16 | WB-LPRC-3a 완료. 제한된 후반 목표는 사용자 확인 |
| 모바일 터치 E1911 | Chromium 터치 1/1·웹 집중57/57·Electron9/9·양쪽 lint/build·대응표/경계 통과 | WB-LPRC-2c·부모2 완료, 3a부터 진행 |
| 길게 누르기 물리/폴링 E1910 | 최종 집중110/110·Node22 집중28/28·Electron 연관7/7·번들/분리3/3·양쪽 lint/build·대응표/경계·아래 정기 전체 | WB-LPRC-2a2/2b2와 부모2a/2b 완료. 다음2c·실제 GUI 후속 |
| 길게 누르기 실제 대상 조회 E1909 | 집중39/39·Node22 39/39·UI/생산/메뉴 연관70/70·Electron7/7·대응표7/7·번들/분리3/3·양쪽 lint/build·경계 | WB-LPRC-2b1 완료. 물리/폴링은E1910 완료, 실제 GUI는 후속 |
| 길게 누르기 순수 상태기계 E1908 | 웹 집중32/32·Node22 새12/12·Electron 연관7/7·분리2/2·양쪽 lint/build·대응표/경계 | WB-LPRC-2a1 완료. 실제 조회E1909·물리/폴링E1910 완료 |
| 길게 누르기 옵션 E1907 | 집중47/47·최종 옵션4/4·Node22 한국어/옵션23/23·Electron 연관7/7·Native 준비4/4/Node22 4/4·Return1/1/Node22 1/1·양쪽 lint/build·대응표/경계 | WB-LPRC-1b/1 완료. 실제 입력 변환은 후속 |
| 길게 누르기 설정 E1906 | 새 설정/백업/Reset 집중20/20·Node22 새 설정5/5·Electron 연관7/7·popup 연관19/19·양쪽 lint/build·번들 일치/분리3/3·대응표/경계 | WB-LPRC-1a 완료. Options는 E1907 완료, 실제 입력 변환은 후속 |
| Native 건설 저장소 E1905 | 저장소/typed25/25·Node22 25/25·제품 위임12/12·설치6/6/Node22 6/6·실제 인수/복원/받침3/3·빌드 후 Node22 받침1/1·최종 웹 번들1/1·양쪽 lint/build·대응표/경계 | i3a2b1 완료. 현재 Player/Native 본체·전역은 남음; 선행 길게 누르기 작업을 진행 중 |
| E1887~E1904 집중 검사 | 단위마다 집중/연관·Node22 집중·양쪽 lint/build·웹 번들 일치·대응표/경계 통과. 단위별 수치는 단위 문서와 [E1905 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1905) 0.1 표 | a~h·i1·i2·i3a1·i3a2a 완료 |
| Electron 전체 E2049 | 3,264/3,264 | 225,941.625ms·실패/취소/skip/todo0. E2022 첫 실행 LAN 시험 실패는 이후 단독과 정기 전체 실행에서 통과했다. 다음 정기 E2052. |
| 웹 Node26 E2051, v26.13.0 | 7,338/7,338 | 190,797.1522ms·실패/취소/skip/todo0. 다음 정기 E2055(4단위 주기). |
| 웹 Node22 E2051, v22.23.5 | 7,338/7,338 | 223,627.3097ms·실패/취소/skip/todo0. 다음 정기 E2059(8단위 주기). |
| 고정 시각 L2/L3 E1876·E1881~E1884 | E1876 고정 시각 Chromium 24통과·33건너뜀·9실패(작업 전 소스와 같은 수치) → 9건을 원인/허용 범위 집중 재생으로 마감(AI1/1·대기4/4·Tutorial2·3 2/2·Tutorial6 2/2) | 전 구간 재실행 아님 |

위 최신 Node 전체 검사는 실패·취소·미실행·todo0이다. 실패한 첫 실행은 정기 완료로 합산하지 않고 전체 회귀 중에는 번들을 빌드하지 않는다(E1825 Electron 첫 실행2,060/2,089·E1889 첫 실행3건 실패·E1895 첫 실행2,791개 시점 중단 사례). 실패 첫 실행·부하 관측 이력은 [E1863 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261209-through-wb04-e1863)과 그 앞 보관본의 0.1절에 있다. 최신 집중 검사와 범위를 혼동하지 않는다.

<a id="next"></a>

#### 다음 작업

**사용자 제보·L3 후속(E1875~E1884, [0.11](#user-reports-20261210))은 끝났다**(제보 장면은 2026-12-11 사용자가 웹에서 직접 확인하기로 함). 재접속 제품 배선 a~h도 E1874·E1885~E1900에서 끝났다. **2026-12-11 사용자 결정으로 길게 눌러 오른쪽 클릭을 바로 다음 작업으로 앞당겼고**(아래 1), i 전체 상태 복원의 남은 세부(아래 2)는 그 뒤에 잇는다.

1. **길게 눌러 오른쪽 클릭 [WB-LPRC-1~3·EL-LPRC-1~2](#long-press-right-click)(다음 E번호 E2052, WB-LPRC-1~3·EL-LPRC-1·2a 완료).** 선행 CP-LPRC-1~4는 1450~1456에서 끝났고 확정값과 대응 위치는 [공통 계약](docs/long-press-right-click-20261206.md) 2.4~2.7·3절이다. 공유 웹 소스를 바꾸므로 단위마다 webpj·elecpj 양쪽 검사와 번들 재생성(0.5절)을 지킨다.
   1. **웹 순서:** WB-LPRC-1a 설정 정의·저장(E1906 완료) → 1b 메인 Options·라벨(E1907 완료, 묶음 A 소비·한국어7키) → 2a1 순수 상태기계(E1908 완료) → 2b1 실제 대상 조회(E1909 완료) → 2a2/2b2 물리 허브·문맥 취소·폴링(E1910 완료, 묶음 B 소비) → 2c 모바일 기본 동작(E1911 완료) → 3a 기존 회귀·기준선(E1912 완료) → 3b1 사제·거주 구역(E1913 완료) → 3b2a 예산·생산 항목(E1914 완료) → 3b2b Chat Helper·입력 회귀(E1915 완료) → 3b2c1 유닛·제네레이터·다리(E1917 완료) → 3b2c2a 신전·워크샾·간헐천(E1918 완료) → 3b2c2b1 제단·비석(E1919 완료) → 3b2c2b2a 에지 팜(E1920 완료) → 3b2c2b2b 스톰 크리스탈(E1921 완료). 남은 판정 필요1행(CP1450~1456)은 해당 단위에서 판정해 대응표 base를 올린다.
   2. **Electron 순서:** EL-LPRC-1 `options.cfg` 교차 호환(E1922), EL-LPRC-2a1 직접 큐(E1923)·2a2 실제 편집 창(E1924) 완료. EL-LPRC-2b 메타맵은 선행(EL-9d3a·WB/EL-CP1456-1)이 남아 아래 2-4 메타 장면 때 닫는다. WB-LPRC-4는 D11 보류를 유지한다.
   3. **정기 회귀:** 최신 결과와 다음 차수는 0.1 표를 따른다. 공유 소스 변경이라 Electron·웹 두 쪽 정기를 건너뛰지 않는다.
2. **재개 순서 — `EL-9e3c1i3a2d2` 동일 조건 CPP·예측 지형 비교부터 이어 하기(위 1 뒤).** 선행 제품 배선·Native 건설/Carrier와 두 Client 초기 관측 및 세 Client 선출·부분 보존을 마쳤다.
   1. **정기 회귀:** Electron E2049(3,264/3,264)·웹 Node26/Node22 E2051(각 7,338/7,338) 완료. 다음은 Electron E2052이다(0.1 표).
   2. `EL-9e3c1i` 전체 복원 — i1(E1901)·i2(E1902)·i3a1(E1903)·i3a2a(E1904)·i3a2b1(E1905)·i3a2b2a(E1925~E1926)·b2b1(E1927)·b2b2a(E1928)·b2b2b1(E1929)·b2b2b2(E1930)·b3a1(E1931)·b3a2a(E1932)·b3a2b1(E1933)·b3a2b2a(E1934)·b3a2b2b1(E1935)·b3a2b2b2a(E1936)·b3a2b2b2b(E1937)·b3a3a(E1938)·b3a3b1(E1939)·b3a3b2a(E1940)·b3a4a(E1941)·b3a4b(E1942)·b3a4c1(E1943)·b3a4c2a(E1944)·b3a4c2b(E1945)·b3a4c3a(E1946)·b3a4c3b(E1947)·b3a4c3c1(E1948)·b3a4c3c2a(E1949)·b3a4c3c2b(E1950)·b3a4c3c3a(E1951)·b3a4c3c3b(E1952)·b3a4c3c3c1(E1953)·b3a4c3c3c2(E1954)·b3a4c3c3c3a(E1955)·b3a4c3c3c3b(E1956) 완료. b3a3b2b1(E1957)·b3a3b2b2a(E1958)·b3a3b2b2b1(E1959)·b3a3b2b2b2(E1960)·b3a3b2b2b3a(E1961)·b3a3b2b2b3b1(E1962)·b3a3b2b2b3b2a(E1963)·b3a3b2b2b3b2b1(E1964)·b3a3b2b2b3b2b2(E1965) 완료. b3a3b2b3a 실제 Session 자동 대여(E1966) 완료. b3a3b2b3b1 진단 현재 조회(E1967) 완료. b3a3b2b3b2 실제 세션 재대여(E1968) 완료. b3a3b2b3c·b3b 제품 선행 guard(E1969) 완료. b3a4d1 Session 배치 장기 본체 결선(E1970) 완료. b3a4d2 Session 너겟 보충·무작위 배치(E1971) 완료. i3a2c1 Carrier 15F 장기 수신기(E1972) 완료. i3a2c2 Session 본문(E1973) 완료. i3a2c3a 제품 공장(E1974) 완료. i3a2c3b Session 대여·guard·배송(E1975) 완료. i3a2d1 두 Client 초기 배치(E1976), i3a3a 초기 비교(E1977), i3a3b 선출·입장(E1978) 완료. 다음 i3a2d2 동일 조건 CPP 비교·세 Client 풀 차이 → i3a3c 세 Client 상태 보존 → i3b 고정 MOD/거절 → i3c 대응표 판정. 체크·완료 기준은7.4절 같은 ID.
   3. `EL-9e3c2` 실제 개발/배포 두 창(a·b, Yes 복귀 EL-8b3a2b2c와 EL-9e2c3 두 앱 관측 포함).
   4. 메타 Source `EL-9e1c1b`(b1·b2)와 메타 장면 `EL-9d`(d1a→d1b→d1c→d2→d3). 메타 입력의 선행인 메타 기본 이름 [WB/EL-CP1456-1](#cpp-delta)을 함께 닫는다.
   5. 실제 두 창 Start·전투 `EL-9e4` — 개발·배포 Start a/b와 `EL-9c4b3`은 E1991~E1992 완료. 전투 패킷 c와 Fort 순서 d는 남는다. 제품 Native 잔여 `EL-9e1c3b3b2b3c~e`는 해당 소비자(Tell UI·메뉴 SP·건설 전역)와 함께 닫는다.
3. **이후 LAN:** 검색34/35 재송신·만료의 실제 두 앱 검증(c3a2/c3a3)과 접속 인계 마감(EL-9c3c4c·EL-9e1c2c4c)을 닫는다. EL-9f 행별 판정·EL-9g 실물 검증(g1 사용자 확인·g2 CPP 교차, 복구 자료 교차는 E1988~E1990 완료)은 각 소비자와 함께 진행한다.
4. **후속:** EL-5a1b 종료 지연 감사, EL-8 남은 편집 확인(새 맵 조작 b4d·편집 중 건설 b3b2·결과 Fort 안내 배치 b3a2f; Yes 복귀는 위 EL-9e3c, LAN 기록 정리는 E1870 완료) → EL-6 → EL-7 → EL-10 → EL-11c/d → EL-13. 보안 EL-12는 단계마다 확인한다. 2026-12-11 사용자 결정으로 등록한 Electron 실제 창 싱글플레이 승리·진행 저장 확인 [EL-SPV-1](#el-single-play-check)은 이 후속 묶음 맨 앞에서 한다(LAN 마감을 기다리지 않음).
5. **대기:** M4 남은 자연 완주·한국어/신규3개 언어 사람 검수, M5 물리 모니터·와이드 육안/청취, DN MOD-2~4 결과 대조, 원본 알려진 버그14건의 재현 자료. 새 근거 없이 완료 처리하지 않는다.

**재개 시 유지할 조건**

- 실제 공격·사제 포획/희생·승리 자동 재현은 캠페인1-1~1-5·스커미시에서 아군 AI로 진행할 수 있다. 그 외 스테이지의 해당 검사는 사용자 직접 플레이로 남긴다. 단순 진입·일정 시간 대기·생산·건설 검사는 진행한다.
- Git 상태·현재 테스트/커밋 번호·자료 경로를 다시 확인한다. 원본/CD·기존 fixture·다른 채팅 DN 변경은 보존하고 push하지 않는다. `extracted/`·`webpj/extracted/`의 조사 자료·오라클은 Git 제외로 유지한다. 디스크 부족과 자료 복원은 E1663~E1664에서 해결됐으며 과거 여유 공간을 현재 값으로 사용하지 않는다.
- 실제 OS 완료·소유권·종료를 확인하고 임의 성공값/flag로 대체하지 않는다. 다른 채팅의 TCP 점유 충돌은 OS 오류/점유 상태를 기록한 뒤 새 임시 포트로 재시험하며 그 채팅 프로세스는 종료하지 않는다.
- 전체 회귀와 실제 창 검사는 순차 실행한다. 호스트 번들을 읽는 집중 검사도 renderer build의 clean과 순차 실행한다(E1890의 모듈 부재2건 교정). 집중/연관·lint는 변경 단위마다, 정기 전체는 Electron3단위·웹 Node26 4단위/Node22 8단위 주기(0.5절)다. 중단/실패 검사를 정기 통과로 합산하지 않는다.
- `thewarbegins.fort`는 캠페인1-1이고 `tutorial1`의 Fort는 `BridgeTheGap`이다. [식별 근거](docs/webpj-session-login-shipped-forts-20261118.md)

<a id="e951-e1081"></a>

#### 완료 이력 요약

전체 단계 요약은2절, Electron 완료 묶음은7.4절, 단위별 근거와 재개/중지·회귀 차수 이력은 날짜별 보관본의 0.1·7.4절에 있다: [E1905](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1905)(E1887~E1905)·[E1886](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1886)(E1874~E1886, 0.11 체크 원문)·[E1873](LEFT_JOBS.webpj.old.md#archive-webpj-20261209-through-wb04-e1873)(E1864~E1873, 중단 작업 EL-9e3c1 두 문단)·[E1863](LEFT_JOBS.webpj.old.md#archive-webpj-20261209-through-wb04-e1863)(E1829~E1863)·[E1828](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1828)(E1825~E1828)·[E1824](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1824)(E1820~E1824)·[E1819](LEFT_JOBS.webpj.old.md#archive-webpj-20261207-through-wb04-e1819)(E1817~E1819)·[E1816](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1816)(E1773~E1816)·[E1772](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1772)(E1760~E1772)·[E1759](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759)(그 이전). 각 보관본에는 그때 완료 줄로 옮긴 `[x]` 세부 원문도 있고, 이전 보관본은 같은 문서의 날짜별 앵커에서 이어진다.

### 0.2 webpj 단계 진행판

`n/m`은 보관된 완료 항목을 포함한 상위 체크 수다. 2026-12-11 E1905 뒤 정리 재검사에서도 고정 기준선 `225553df` 대상의 partial/todo는 **0단위 / 0줄**이다(대응표 오류0, 3.6절). 기준선 이후 CPP 변경은3.6절에서 따로 판정하며, CP1450~1456의 판정 필요9행은 WB-LPRC·WB/EL-CP1456-1 후속으로 묶어 예비 판정했다(3.6절). 튜토리얼 조건 안내·출력 프레임·모딩과 길게 눌러 오른쪽 클릭([0.10](#long-press-right-click), 선행 CP 완료·설정/메뉴·입력 구현 완료·GUI 후속)은 이식 대상 밖 추가 기능이다. Electron은 [7.3절](#elecpj-board)을 따른다.

| 순서 | 단계 | 체크·상태 | 남은 단위 / 줄 | 남은 상위 체크(3.1) |
| --- | --- | --- | --- | --- |
| 1~3 | M1·월드 선행 부품 | 완료 | — | — |
| 4 | 4-A 자료·4-B 적재·4-C 전송·4-R 재기준선 | 완료 | — | — |
| 4 | **4-D Session 조립·Tutorial1 Load/Start** | **85/85, L2·Tutorial 자동 검사 허용 범위 닫음** | 0 / 0 | 건너뛴 공격·포획·희생·승리는 사용자 확인 |
| 5 | 5-A 렌더러·Draw | 46/46 | 0 / 0 | — |
| 5 | 5-B 카메라·HUD·미니맵·커서 | 13/13 | 0 / 0 | — |
| 5 | 5-C 화면 허브·미션 진입 | 6/6 | 0 / 0 | — |
| 6 | 입력·게임 메뉴·경제·건설 | 10/10 | 0 / 0 | — |
| 7 | 전투·의식·AI | 7/7 | 0 / 0 | — |
| 8 | 미션 수명·대본·오디오·도움말 | 8/9 → M4 | 0 / 0 | M4 |
| 9 | 표시 품질·브라우저/OS·배포 | 자동 검증·WB-FR-1~3 완료, 물리 확인 미완료 | 0 / 0 | M5(3.2절) |
| 10 | AGENTS 후순위 웹 요구 | 3.7절(5·7·11·12·15차와 13차6개 언어 구현·자동 검증 끝, 8·9차 웹 제외 → elecpj) | 0 / 0 | 4차 와이드 종합(=M5-c)·6차 한국어 사람 검수·10차 자료 미확정14건·13차 신규3개 언어 사람 확인·14차 DN 적합성 대조 |
| **합계** | | | **0 / 0** | **1**(3.1절 M4; M5·3.7절 남은 일은 위 두 행) |

### 0.3 이식량

고정 기준선 `225553df`의 대상1,007단위는 **port 이상1,007(100%; port275·session732), partial/todo0**이다(2026-12-11 E1905 뒤 재확인). 제외153단위(멀티73·Edit42·호스트37·구판1)를 합쳐 대응표는1,160행이다. 제외153단위와 cpppj root57단위·LAN 분할17단위(`UberReconnect.inc`·`ClientCampaignTransport.cpp`·`NativeLoginPacketReceivers.cpp`·`NativeGameplayPacketReceivers.cpp`·`NativeConstructionPacketReceivers.cpp`·`RawSurfaceStorage.cpp`·`RawProcessHostStorage.cpp`·`SquidFormDispatch.cpp`·`RawSquidDestroy.cpp`·`RawSurfaceReward.cpp`·`RawSurfaceDepend.cpp`·`RawSurfaceGump.cpp`·`RawSurfaceContent.cpp`·`GumpFormHost.cpp`·`DependFormHost.cpp`·`ContentFormLifetime.cpp`·`SquidDestroyLifecycle.cpp`)는 Electron 대응표227행으로 추적한다. `session`은 Tutorial1 4:3 130프레임 V8 커버리지에서 행의 웹 모듈이 모두 실행된 판정이고 오라클 일치의 의미는 아니다(`oracle`0). [판정 근거](docs/webpj-port-map-session-20261123.md)

| 범위 | port / 대상 | partial | todo |
| --- | --- | --- | --- |
| `o/` 월드·규칙 | 573 / 573 | 0 | 0 |
| `client/` 세션·UI·표시 | 433 / 433 | 0 | 0 |
| `zacket/` 내부 미션 전송 | 1 / 1 | 0 | 0 |

### 0.4 기준선과 자료

- **이식 기준선**은 cpppj 제품1313(11.01) `225553df`다. 이후 변경은3.6절에서 판정한다. CP1384 오라클(`3f12a2bd4`, `webpj/tests/fixtures/cpppj/resolution-1280-20261128/`)은E1488에서 추가했다. 별도 빌드는 HJOW-Athlon의 `extracted/webpj-oracle/225553df/Netstorm.exe`에 있다(SHA-256 `5b52d96d…b77eb46`, Git 제외; 옛 위치 복원 뒤2026-12-04 E1663에서 해시와 고정 시각 검사를 확인했다).
- **자료 추적**은 [PORT_MAP.tsv](webpj/PORT_MAP.tsv)와 [fixture manifest](webpj/tests/fixtures/manifest.json) 1,346항목(구 AI 비교 입력6 포함)을 기준으로 한다. 이식 자료는 cpppj 소스·fixture·문서를 사용한다. elecpj의 cpppj 이식 단위는 [elecpj/PORT_MAP.tsv](elecpj/PORT_MAP.tsv)가 추적한다.

### 0.5 단위 착수와 종료

1. AGENTS.md와 공통·dotnetpj·이 문서를 읽고 Git 상태·원격 변경을 확인한다. 같은 작업 트리의 다른 세션 변경을 고려해 파일명을 지정해 stage한다.
2. `webpj/www`에 모듈을 새로 추가/분리했으면 Electron 작업 중에도 웹 대응표의 모듈 완전성을 집중 검사한다(E1792의 E1789 동맹 모듈 누락 교정). webpj는 대응표 검사와 기준선 뒤 변경을, elecpj는 `npm --prefix elecpj run port-map`·`run boundaries`를 확인한다. 경계 표지/오류가 있는 웹 소스가 바뀌면 판정 후 `node elecpj/tools/feature-boundaries.mjs --write`로 목록/정규화 해시를 갱신한다. 3.1절·7.4절의 순서와 선행 조건에 맞춰 기준선 cpppj 코드, 기존 시험, fixture, 단위 문서를 읽는다. 큰 단위는 공개 API 경계로 나눈다.
3. 원본/클론·오라클 수집·별도 창 실행(**elecpj 창 실행 포함**)에는 AGENTS.md의 확인·예외 규칙을 적용한다. webpj·elecpj 이식에는 디컴파일 소스 분석이 필요 없다.
4. 단위 문서에 근거 커밋·fixture/오라클·검사·실패와 교정·미연결 경계를 기록한다. 대응표(webpj는 web·base·status·메모, elecpj는 elec·base·status·note)와 해당 manifest를 갱신한다. 현행 인계에는 현재 값·다음 작업·검증과 해당 체크만 갱신하고 완료 항목 상세는 정리 때 이관한다.
5. 각 작업 단위마다 집중 검사와 연관 검사를 수행한다. 실제 창 도구와 무거운 전체 회귀도 서로 순차 실행한다(E1696). **elecpj를 바꾸거나 공유 소스를 바꾼 단위는 집중·연관 검사와 lint를 통과시키며, Electron 전체는 완료 단위3회당1회만 수행한다(2026-12-04 사용자 지시). 최신 결과와 다음 정기 차수는 0.1절 표에서만 갱신한다. 실패 재시험은 별도 정기 회차로 합산하지 않는다.** HJOW-Athlon에서는 완료된 작업 단위 4회마다 Node v26 전체 회귀를, 8회마다 Node v22 전체 회귀를 순차로 수행한다(동시 실행 금지). 다른 PC에서는 사용 가능한 최신 Node로 4회마다 전체 회귀를 수행하되, DESKTOP-HJOW처럼 10분 넘게 걸리는 전체 회귀가 어려운 PC에서는 다음 단위로 넘긴다는 기록을 남긴다. 신호 NaN 비트 대조 시험은 맨 위에 `import './nan-exact.mjs'`를 둔다(2026-11-19 사용자 지시).
6. `webpj/www` 소스를 바꾼 단위는 `npm --prefix webpj run lint`를 통과시킨 뒤 `npm --prefix webpj run build`로 번들(`www/dist/netstorm.bundle.js`)을 다시 만들어 함께 stage한다(번들 Git 추적, `tests/bundle-fresh.test.mjs`). 공유 소스를 바꿨다면 `npm --prefix elecpj run build`도 성공해야 한다(elecpj 번들은 Git 제외). 완료 후 당일 최대 번호를 확인하고 `YYYYMMDD-NN WB 요약`으로 로컬 커밋한다. 기존 커밋의 공동 작성자 표기와 AGENTS.md의 push 금지 규칙을 따른다.

### 0.6 제품 공통 요구

11.01 표기·Credits 세 번째 항목과 HJOW/AI 문구·`Copyright 2026 HJOW`, 시작 클릭 화면, 공개 루트 내 실행 자산, 외부 접속 문서화·유효성 검사 비활성화, 15차 Reset All(E863), 설정·진행 JSON 복사/불러오기(E1487)를 반영했다. Credits AI 문구는 사용자가 다시 지시할 때 수정한다. [제품 11.01](docs/webpj-product-1101-20261105.md) · [외부 접속](docs/webpj-external-access-20261105.md) · [초기화](docs/webpj-reset-all-20261119.md) · [JSON](docs/game-user-followups-20261128.md)

<a id="favicon"></a>

- **favicon(완료, E1446·E1524):** 실제 Chrome 탭의 원본 아이콘을 시각 확인했고 웹/공통 ICO 바이트 동일과 원본 PE 동일성(E894)을 유지한다. [웹 근거](docs/webpj-favicon-20261119.md). elecpj도 원본 ICO를 favicon·Windows 창에 연결했고 실제 응답 바이트·창16/32픽셀 차이0·제목 표시줄을 확인했다([EL-11e](docs/elecpj-icons-20261201.md)). 실행 파일 PE 아이콘은E1523 EL-11a다.

<a id="about-version"></a>

- **About ▸ 버전 창 Copyright(완료, E1289):** `NetStorm 11.01 Patch by HJOW.`와 `Copyright 2026 HJOW`를 한 번만 넣었다(cpppj 1330과 같음). [근거](docs/webpj-about-version-copyright-20261123.md)

<a id="korean-font-change"></a>

### 0.7 한국어 갈무리11

제공된 일반·굵은 WOFF2와 라이선스를 공개 데이터에 넣어 로딩·Canvas·자료 준비가 같은 글꼴 설정을 공유한다(E896, [구현·검증](docs/webpj-korean-galmuri11-20261117.md)). 12px 설계 격자, 숫자·영문·공백은 원본 비트맵 글리프, 한글 기준선 `max(원본, 배율×11)`, 굵은 글꼴에 없는 8,271자는 일반 갈무리11 대체, 게임 안 글자는 브라우저 글꼴 설정과 무관한 고정 크기다(E1244·E1254·E1259~E1261·E1288, [12px 격자](docs/webpj-korean-glyph-grid-20261123.md)). 전역 번역 누락 재점검은 E1485에서 했다(사람 문장 검수 완료를 뜻하지 않음, [근거](docs/webpj-global-korean-audit-20261128.md)).

- **사용자 결정:** 굵기는 보통체 유지(2026-11-23), 고해상도 글자 층 미도입(2026-11-24). cpppj와 다르게 둔 점은 근거 문서에 있다. elecpj는 같은 코드·같은 글꼴 파일을 쓰되 글꼴을 배포판 `fonts` 폴더에서 읽으며, 일본어도 웹의 Google Fonts 대신 로컬 `fonts/NotoSansJP-VariableFont_wght.ttf`를 쓴다(E1508, AGENTS elecpj 항목과 `309ffd034` 공통 글꼴 줄, 7.5절 D-EL-4).

<a id="tutorial-objective-port"></a>

### 0.8 사용자 추가 요구 — 튜토리얼 다음 단계 조건 안내

**완료(WB-TUT-1~4, E1386~E1389).** 공식 Tutorial1~6/40단계의 다음 조건을 우측 하단에 표시하며 진행/승패를 바꾸지 않는다. 39키는 6개 언어 모두에 있다. 후반 목표 수행은 사용자 확인으로 남긴다. [공통 계약](docs/tutorial-objectives-porting-20261127.md) · [검증](docs/webpj-tutorial-objective-verification-20261127.md)

<a id="web-output-frame-quality"></a>

### 0.9 출력 프레임 — 기본만 사용·향상 잠금(WB-FR-1~3)

**완료(E1503).** 메인/ESC Options의 숫자 FPS 선택을 **기본/향상**으로 바꿨다. 기본이 유일한 유효 모드이며 원본10.78 내부75 기준 일정을 유지하고, 향상은 잠금 문구와 비활성 행으로 표시한다(설정·백업·직접 Tell 우회 차단). 물리 주사율별 결과는 M5-a다. [공통 계약](LEFT_JOBS.md#output-frame-quality) · [구현/검증](docs/webpj-frame-output-basic-20261129.md)

<a id="long-press-right-click"></a>

### 0.10 사용자 추가 요구 — 길게 눌러 오른쪽 클릭(WB-LPRC-1~4·EL-LPRC-1~2, 2026-12-06 등록·선행 CP 완료·2026-12-11 사용자 결정으로 바로 다음 작업)

**2026-12-06 사용자 요청(네 판본 공통).** 오른쪽 버튼을 쓸 수 없는 환경(터치스크린, 제스처 지원 브라우저 등)을 위해 왼쪽 버튼을 오래 누르면 오른쪽 버튼과 똑같이 처리한다. 기본 켜짐, 기준 기본1.5초·0.5초 단위1.0~3.0초이며 설정은 메인 메뉴 Options에만 둔다(게임 중 Options 제외). 대상은 ① 월드(편집 포함, elecpj는 메타맵도) 객체 ② UI 오른쪽 클릭(버튼 도움말·생산 메뉴 아이콘 정보 등)이다. ③ 조각을 든 상태의 회전은 변환하지 않으며, 그 대체 방안은 사용자가 나중에 결정해 알려 줄 때까지 보류한다(D11, [LEFT_JOBS.md 0.2](LEFT_JOBS.md#decisions)). 오른쪽 대상 위 왼쪽 누름은 판정 동안 보류했다가 뗄 때 실행한다(사용자 수용). 확정값(키 `longPressRightClick`·`longPressRightClickMs`·이동 허용치8논리픽셀 등)과 대응 위치는 [공통 계약](docs/long-press-right-click-20261206.md) 2.4~2.7·3절에 있다. cpppj가 [CP-LPRC-1~4](LEFT_JOBS.md#long-press-right-click)를1450~1456에 완료해 **선행이 충족**됐다(CP-LPRC-5는 D11 보류). **2026-12-11 사용자 결정으로 웹/Electron의 바로 다음 작업이다**(순서는 [0.1 다음 작업 1](#next)). 공유 소스를 바꾸므로 webpj·elecpj 양쪽 검사를 통과해야 한다.

- **웹 현황(2026-12-11 E1921).** 설정/메인 Options·6개 언어는 E1906~E1907, 순수 상태기계·실제 UI/월드 조회와 물리 Pointer Events/폴링·문맥 취소는 E1908~E1910에서 구현·단위 검증했다. 물리 누름만 변환하며 WebMCP 합성 DOM/직접 큐는 보존한다. 모바일 기본 동작2c는 Chromium 터치 에뮬레이션에서 검증했다(E1911). 기존 L2/L3의 사용자 허용 범위는 E1912, 대상별 Playwright3b는 E1913~E1921에 검증했다. 크리스탈은 테스트가 배치했으며 자연 생성과 실물 터치는 남았다.

- [x] **WB-LPRC-1 설정·메인 Options(선행 CP-LPRC-2 완료1451).** 완료 기준: 아래 1a·1b.
  - [x] WB-LPRC-1a 설정 정의·저장(E1906 완료, [검증](docs/webpj-long-press-settings-1906-20261211.md)) — `SETTING_DEFINITIONS`에 두 키(기본1·1500, 계약 2.4·2.6 정규화). 완료 기준: 누락·잘못된 값 → 기본값, localStorage 저장·재방문 유지, 설정 JSON 복사/불러오기 허용(옛 JSON은 기본값), Reset All 뒤 기본값 단위 검사.
  - [x] WB-LPRC-1b 메인 Options·라벨(E1907 완료, [검증](docs/webpj-long-press-options-1907-20261211.md)) — `buildOptionsItems`에 계약 2.5절의 토글1행·시간 하위 메뉴5행을 넣고 선택했을 때만 저장하며, 게임 중 `ui/raw-game-menus.js`에는 넣지 않는다. 한국어 라벨7키를 `webpj/translations/xlat.korean`에 더한다. 완료 기준: 6개 언어 라벨 표시·ESC Options 미노출 검사와 `check-assets` 통과.
- [x] **WB-LPRC-2 Pointer Events 변환(선행 CP-LPRC-3 완료1452).** 계약 2.2·2.6의 보류·(가)~(다)를 `_onPointerDown/Up/Cancel` 층에 구현한다. 완료 기준: 아래 2a~2c.
  - [x] WB-LPRC-2a 상태기계 — 보류(최초 좌표·수정 키·기한 고정)와 짧게 뗌/이동 취소(8논리픽셀)/만료, 기한은 프레임 루프에서 확인, 두 번째 손가락(`isPrimary` 아님) 무시·`pointercancel`=(나), 문맥 변경(모달·팝업·정지·창 크기/DPI·포커스) 취소. 완료 기준: CP 순수17사례 대응 단위 검사, 꺼짐일 때 사건열 불변·짧은 클릭 결과 동일·시간 경계.
    - [x] WB-LPRC-2a1 순수 공개 API — CPP1452의 사실 판정·보류/취소/만료·폴링 값 변환과 순수17사례 대응을 옮긴다. DOM·시계·게임 장치는 호출자가 제공한다(E1908 완료, [검증](docs/webpj-long-press-tracker-1908-20261211.md)).
    - [x] WB-LPRC-2a2 물리 허브(E1910 완료, [검증](docs/webpj-long-press-input-1910-20261211.md)) — 실제 Pointer Events·단조 벽시계·프레임/뗌 경계·문맥 취소와 두 번째 손가락 무시를 연결한다. 실제 대상 조회2b1을 선행하고 실제 폴링2b2를 같은 단위에서 연결해 큐/폴링을 일치시킨다.
  - [x] WB-LPRC-2b 폴링·대상 — `recordMouseDown`·`pointer.buttons` 폴링을 큐 상태와 맞춰 변환 전후 왼쪽 누름을 숨기고, 월드/UI 대상(자식 우선·생산 이미지·오른쪽 태그 글자)과 제외(계약 UI 제외·조각 상태·elecpj 직접 큐 사건)를 판정한다. 완료 기준: CP 실제 UI12사례 대응 단위 검사, 조회가 입력/명령을 실행하지 않음.
    - [x] WB-LPRC-2b1 실제 대상 조회(E1909 완료, [검증](docs/webpj-long-press-targets-1909-20261211.md)) — 같은 Client Gump 노드/생산 이미지/오른쪽 태그·현재 월드 Pick을 입력 실행 없이 읽고 CPP 실제 UI12사례에 대응한다. 순수2a1 뒤 물리2a2 전에 진행한다.
    - [x] WB-LPRC-2b2 실제 폴링(E1910 완료, [검증](docs/webpj-long-press-input-1910-20261211.md)) — 보류/변환 동안 왼쪽 Down·pressedSince를 소비하고 숨긴다. 직접 큐 사건은 변환하지 않으며 실제 물리2a2와 함께 연결·검증한다.
  - [x] WB-LPRC-2c 모바일 기본 동작(E1911, [검증](docs/webpj-long-press-mobile-1911-20261211.md)) — 문맥 메뉴·선택·확대경·iOS 콜아웃을 측정하고 필요하면 Canvas에 `-webkit-touch-callout: none`·`user-select: none`을 적용한다(계약 2.3). 완료 기준: Playwright `hasTouch` 길게 누르기에서 기본 동작 없음.
- [x] **WB-LPRC-3 검증(E1921, [기록](docs/webpj-long-press-crystal-1921-20261211.md)).** 완료 기준: 아래 3a·3b. 실물 모바일·터치는 M5 사용자 확인이다.
  - [x] WB-LPRC-3a 기존 회귀·기준선(E1912, [검증](docs/webpj-long-press-regression-1912-20261211.md)) — 단위(`browser-mouse-events`·`browser-input-poll`·`gump-pointer-boundary`·`campaign-user-input-*`·`button-gump`·`client-object-menu-open`·`settings-transfer`·`reset-all`)·e2e(`mission-unit-menu`·`budget-help`·`mission-rotation-key`·`object-menu-variants`) 통과, 고정 시각 L2/L3 기준선 불변·lint·번들 재생성. 완료 기준: 통과 기록.
  - [x] WB-LPRC-3b 대상별 Playwright — 마우스 누르고 기다리기와 `hasTouch` 터치 길게 누르기로 계약 2.7절 대상 중 웹에서 도달하는 월드 종류(에지 팜 포함)·UI3종(생산 메뉴 도움말 포함)·회귀3종을 물리 우클릭 결과와 비교한다. 완료 기준: 대상별 메뉴/도움말 일치 기록.
    - [x] WB-LPRC-3b1 사제·거주 구역(E1913, [검증](docs/webpj-long-press-world-1913-20261211.md)) — 실제 Pick SID와 메뉴 명령·문구를 오른쪽/마우스 길게/터치 길게 비교했다.
    - [x] WB-LPRC-3b2 나머지 월드·UI·회귀 — 실제 입력으로 남은 대상과 짧은 클릭·이동 취소·꺼짐을 대조한다.
      - [x] WB-LPRC-3b2a 예산·생산 항목(E1914, [검증](docs/webpj-long-press-ui-1914-20261211.md)) — 우클릭과 마우스·터치 길게 누르기 정보 메뉴를 비교했다.
      - [x] WB-LPRC-3b2b Chat Helper·입력 회귀(E1915, [검증](docs/webpj-long-press-chat-regression-1915-20261211.md)) — 도움말과 짧은 클릭·이동 취소·꺼짐을 실제 입력으로 비교했다.
      - [x] WB-LPRC-3b2c 나머지 월드 객체 — 웹 도달 대상과 에지 팜의 우클릭/마우스·터치 길게 누르기를 비교한다.
        - [x] WB-LPRC-3b2c1 유닛·제네레이터·다리(E1917, [검증](docs/webpj-long-press-world-1917-20261211.md)) — 현재 Pick SID·메뉴 명령/문구를 세 입력에서 비교했다.
        - [x] WB-LPRC-3b2c2 나머지 일곱 월드 대상 — 실제 미션/허용 스커미시에서 세 입력을 대조한다.
          - [x] WB-LPRC-3b2c2a 신전·워크샾·간헐천(E1918, [검증](docs/webpj-long-press-world-1918-20261211.md)).
          - [x] WB-LPRC-3b2c2b 에지 팜·제단·비석·크리스탈 — 실제 접근 경로를 마련해 세 입력을 대조한다.
            - [x] WB-LPRC-3b2c2b1 제단·비석(E1919, [검증](docs/webpj-long-press-altar-obelisk-1919-20261211.md)) — 의식·희생 없이 실제 객체 메뉴를 대조했다.
            - [x] WB-LPRC-3b2c2b2 에지 팜·스톰 크리스탈 — 실제 접근 경로를 마련해 세 입력을 대조한다.
              - [x] WB-LPRC-3b2c2b2a 에지 팜(E1920, [검증](docs/webpj-long-press-edge-farm-1920-20261211.md)).
              - [x] WB-LPRC-3b2c2b2b 스톰 크리스탈(E1921, [검증](docs/webpj-long-press-crystal-1921-20261211.md)) — 실제 월드 생성 경로로 테스트 배치해 세 입력을 대조했다. 자연 생성은 별도 확인이다.
- [ ] **WB-LPRC-4 조각 회전 대체(D11 보류 — 사용자 결정 통보·CP-LPRC-5 뒤).** 완료 기준은 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11)과 같다(elecpj는 공유 소스로 포함).
- [x] **EL-LPRC-1 `options.cfg` 교차 호환(E1922).** 실제 cpppj 코드와 두 설정 양방향 파일·모르는 키/선택 전 원문 보존·실제 창 Reset All 뒤 종료/재실행 기본값을 확인했다([검증](docs/elecpj-long-press-options-1922-20261211.md)).
- [ ] **EL-LPRC-2 Electron 전용 경로(WB-LPRC-2 뒤).** 완료 기준: 아래 2a·2b(Electron 집중 검사와 실제 창, 별도 창 실행 확인 규칙).
  - [x] EL-LPRC-2a 편집기·직접 큐(E1923~E1924) — 편집기 오른쪽 클릭과 직접 큐 집중 검사·실제 창 확인을 마쳤다.
    - [x] EL-LPRC-2a1 직접 큐(E1923) — 로그인 표시기·편집 이름 창의 원래 왼쪽 사건과 물리 변환기 독립성을 검사하고 로그인 수정 키 판독을 교정했다([검증](docs/elecpj-long-press-direct-queue-1923-20261211.md)).
    - [x] EL-LPRC-2a2 실제 편집 창(E1924) — 계약 2.7절 편집3종(사제·워크숍·다리)의 객체 메뉴와 생산 정보 메뉴를 우클릭·마우스/터치 길게 누르기로 비교했다([검증](docs/elecpj-long-press-editor-1924-20261211.md)).
  - [ ] EL-LPRC-2b 메타맵(EL-9d3a·WB/EL-CP1456-1 뒤) — 계약 2.7절 메타3종(바다 항해·챌린지 링·참가자 섬). 완료 기준: 실제 로컬 TCP 메타의 메뉴/명령 일치 기록.

<a id="user-reports-20261210"></a>

### 0.11 사용자 제보 2건 — 전체 보내기·AI 에너지 부족 위치 건설 (WB·EL, 2026-12-10 등록, E1875~E1884 완료)

**2026-12-10 사용자 제보(webpj에서 확인)와 결과.** ① 다른 플레이어에게 스톰파워를 보내는 메뉴 중 "전체 보내기"(All)가 동작하지 않았다. ② 적 인공지능이 에너지 공급원(제네레이터·신전 등)이 부족한 위치에도 건설했다. 코드 경로·재현 틀·완료 기준은 [공통 계약](docs/user-reports-sendall-ai-energy-20261210.md)을 따른다. cpppj 쪽은 [CP-SENDALL·CP-AIPOW·CP-MODSP-1](LEFT_JOBS.md#user-reports-20261210)(CP1458~1462 완료), dotnetpj는 [DN-SENDALL-1·DN-AIPOW-1](LEFT_JOBS.dotnetpj.md#user-reports-20261210)(DN 맨 뒤)이다. 체크별 원래 범위·완료 기준 원문은 [E1886 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1886) 0.11절에 있다.

- 완료: WB-SENDALL-1·WB-SENDALL-2(E1875; 계약 2.2 후보1~4가 아니라 미션 All 항목의 `Tell` 인자인 정적 토큰 `0x005cad98`을 웹이 해석하지 않아 확인 창이 열리지 않은 **웹 이식 결함**, cpppj `SendMoneyInput.cpp`는 [CP1458](docs/exe/cpp-sendall-1458-20261210.md) 정상, 영어/한국어 TheWarBegins·스커미시 e2e, 사람 대상은 패킷 단위 검사까지) · WB-AIPOW-1·WB-AIPOW-2(E1876; 부족 배치 원인은 ① 저장 후보 실행의 재검사 누락(원본 동작, [CP1459](docs/exe/cpp-ai-energy-1459-20261210.md) 확인 뒤 사용자 승인으로 CP1460과 같은 최종 TYPE·좌표·owner 재검사를 `raw-ai-drop-actions.js`·공유 Session에 반영) ② 수송 유닛 본섬 임의 배치의 미검사(`windWalker`, D12)) · WB-AIPOW-3(E1878; CP1461·D12 `raw-ai-collectors.js` `placeInHome` 공급 검사를 `energySupply.evaluate`에 결선, 실제 웹206.25게임초 부족 배치0/12) · WB-MODSP-1(E1880; AI SP 음수일 때 매 프레임 `ModError`이던 `modding/mod-game-host.js` 공개 SP 사본만 CP1462처럼 `trunc(clamp(raw,0,4294967295))`로 정규화, 웹/EL MOD 켬/미설치 네 실행 각125게임초 오류0, [공통7절](docs/user-reports-sendall-ai-energy-20261210.md#mod-sp-copy)) · WB-L3-1(E1876에서 발견한 고정 시각 L3 기존 실패9건 `l3-campaign1-4-wait`·`2-2-wait`·`2-4-wait`·`3-4-wait`·`campaign1-1-ai`·`tutorial2`·`tutorial3`·`tutorial6-crossbow-build`·`tutorial6-crossbow-production`: WB-L3-1a AI E1881(첫 깨짐 E1436 `3330028db`)·WB-L3-1b 대기4건 E1882·WB-L3-1c Tutorial2·3 E1883·WB-L3-1d Tutorial6 E1884, 2절·0.1 표) · EL-SENDALL-1·EL-AIPOW-1(E1877; Electron 실제 창 스커미시 All 아니오/예 정상·AI 배치137건 중 저장 후보 경로 부족0) · EL-AIPOW-2(E1879; 실제 창206.25게임초 부족0/12·Electron 전체3,114/3,114). [전체 보내기](docs/webpj-sendall-static-token-1875-20261210.md) · [저장 후보](docs/webpj-ai-energy-recheck-1876-20261210.md) · [수송 유닛](docs/webpj-ai-collector-energy-1878-20261210.md) · [MOD SP](docs/webpj-mod-sp-copy-1880-20261210.md) · [Electron 확인](docs/elecpj-user-reports-1877-20261210.md) · [Electron 수송 유닛](docs/elecpj-ai-collector-energy-1879-20261210.md)
- 남은 한계: 사용자 제보 장면 자체는 재현하지 않았다(E1876 기록). 2026-12-11 사용자가 웹에서 직접 확인하기로 했다(결과를 받으면 새 단위로 판정한다). CP1460·1461 에너지 검사로 AI 결정론 결과가 원본과 달라지는 것은 승인된 차이로 기록한다(공통 계약). WB-L3-1에서 자동 재생하지 않은 튜토리얼 후반(공격/포획·희생·승리)은 3.1절 M4 사용자 확인이다.

## 1. 범위와 유지되는 결정

- **범위.** webpj는 일반 31경로와 데모 3경로를 대상으로 한다. 단독 미션의 같은 프로세스 안 내부 전송·패킷·Login·Zone·서버/클라이언트는 포함한다. LAN TCP·멀티플레이 UI·재접속/메타, 공식 검증 서버, Edit·커스텀 맵·User Made Campaigns, 설치/CD·Quit, 옵션 해상도/전체화면은 웹 범위에서 제외하며, 그중 AGENTS가 정한 것은 elecpj가 맡는다(7절). 스커미시의 MP 시작 규칙과 Outpost는 12차에 포함한다.
- **이식.** cpppj의 파일과 API 경계, 부작용과 호출 순서, 정수 폭과 저장 시 정밀도, 난수 소비를 보존한다. 단독에서 도달하는지 확인해 웹 제외 분기에는 명시 오류를 유지한다(EL-2c 확장 지점도 미등록이면 같은 오류라 웹 동작은 그대로). 현재 단계가 직접 요구하는 부품만 앞당긴다.
- **웹 구조.** `netstorm.js`가 앱 수명을 맡는다. 모든 스크립트는 webpack 번들 하나(`www/dist/netstorm.bundle.js`, 진입 `www/bootstrap.js`)로 묶어 `index.html`이 그것만 불러온다(번들 Git 추적, `www` 폴더를 그대로 배포). 번들 없는 디버그 페이지는 `www/debug.html`이다. 코어를 DOM·Canvas·Web Audio에서 분리하고 8비트 논리 화면과 최종 표시를 구분한다. **`webpj/www`는 elecpj를 import하지 않는다**(`webpj/tests/elecpj-separation.test.mjs`).
- **시간·입력·수명.** 시작 입력에서 오디오를 활성화한다. 탭이 숨으면 진행을 멈추고 복귀 시 시계를 다시 잡는다. `requestAnimationFrame`은 표시 기회다. 가장자리 스크롤은 활성 미션과 게임 영역 안의 포인터에서 동작한다.
- **자산·설정·언어.** `assets/game-data`·`fonts`·`webpj/translations`에서 `webpj/www/data`를 준비하며 느슨한 파일→TAFF 조회 순서를 유지한다. 버전 있는 `netstorm.settings`·`netstorm.progress` JSON은 localStorage에 두며 오류 시에도 계속할 수 있게 한다. 언어별 누락은 영어로 대체하고(6개 언어) 미션 문구는 cpppj 확정본을 기본으로 삼는다.
- **외부 링크.** Tell/도움말의 `http:`·`https:`·`mailto:` 링크는 새 탭/창으로 열고 다른 주소의 제외 사유는 console에 기록한다(elecpj는 같은 세 프로토콜만 OS 기본 프로그램으로 연다). [외부 접속 7절](docs/webpj-external-access-20261105.md)
- **사용자 확인 범위.** 실제 승리·저장은 1-1·1-2·1-5·스커미시가 자동 확인으로 완료다. 캠페인1-1~1-6·2-1~2-5·3-1·3-3·3-4(3-3·3-4는 2026-12-07 사용자 보고)와 사제 훈련 ‘비밀’ 제외 8개는 사용자 실제 완주로 확인했다. 캠페인3-2·3-5·사제 훈련 ‘비밀’과 튜토리얼 후반의 공격·포획·희생·승리는 사용자 직접 확인으로 남긴다. 후속 검증에서는 단순 진입/대기/생산/건설을 진행하고, 허용된 캠페인1-1~1-5·스커미시에서만 아군 AI를 쓸 수 있다. 전체 외관/음향 동일성과 한국어 사람 검수는 별도 사용자 확인 범위다.
- **보호·분담.** AGENTS.md·원본/CD·기존 fixture·공통 인계·dotnetpj 파일을 보존한다. cpppj 동시 작업은 사용자의 목표 지시를 기준으로 하며 별도 언급이 없으면 필요한 cpppj 수정이 가능하다. README 공통 상태는 일괄 갱신 때 반영한다. 새 문서와 코드는 UTF-8, 새 코드의 한국어 주석은 설명·사용법을 먼저 쓰고 추가·수정 시점과 이유를 뒤에 쓴다(elecpj 포함).

## 2. 완료 범위 요약

| 범위 | 확인한 결과 |
| --- | --- |
| WB00~WB04-D5c | 시작·메뉴·설정/진행·도움말·언어/제품 표기, 자산/TAFF/Fort 조회, SID·난수·Kernel·Form/Process 공통층. [기반과 단위 링크](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801) |
| E1~E328 | 월드 규칙 부품, 자료·타입 표, Fort·지형·섬과 단독 미션 전송 앞단. [순서 3 및 4-A~4-C](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801) |
| E329~E632 | 이동·비행·전투·의식 선행 부품, 렌더러·Gump·카메라/HUD, 제품 1313으로 재기준선, typed Session 생성자. [선행 부품과 재기준선](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801) |
| E633~E801 | typed `Load()`·Login/Ready·Start, 출하 스크립트 32종의 Fort 로그인, 사제·골렘·벌룬 이동과 워크샾 완공, Session 카메라·입자·튜토리얼 게이트, World 입력. [typed Load](docs/webpj-session-load-20261118.md) · [Start](docs/webpj-session-mission-start-20261118.md) |
| E802~E950 | 입력 클릭·GameWorld 프레임·운반 유닛 도착·워크샾 완공, Session 덤프와 오라클 시나리오, 앱 Guide·State7·Gump 루트·팔레트·입력 큐·TextEntry/IME·갈무리11, Reset All, 하위 경로 배포. [E1081 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261120-through-wb04-e1081) |
| E951~E1339 | 미션 앱 프레임·브라우저 입력/카메라, 31개 미션·데모·스커미시, 생산·건설·객체/게임 메뉴·승패 흐름·도움말, 한국어, HUD 도킹·채팅 창, partial 34→0행(E1328), 고정 시각 L2·Tutorial1~3 L3, webpack 번들. [E1380 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380) |
| E1340~E1505 | Tutorial5·6 허용 구간·캠페인16개 L3, WebMCP·튜토리얼 조건 안내·자동 허용 승리·스커미시/Outpost·모딩·6개 언어·출력 프레임·사제 훈련 완료 기록. [보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) |
| E1506~E1602 | Electron EL-0~4·EL-5 기본 기능·Windows 패키징/아이콘, Edit 진입·저장·CPP 양방향 열기·편집 입력. [계획](docs/elecpj-plan-20261201.md) · [교차 열기](docs/elecpj-fort-cpp-cross-20261202.md) |
| E1603~E1721 | 타이틀 RGB·아크 스파이어 예외, Edit 로딩/섬/지형·Test Battle·시나리오·특별 복귀, EL-9a 서버·EL-9b 전송/수명, 종료 진단·검색/내부 서버/36·38 접속. [보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1721) |
| E1722~E1762 | 검색34/35 장치·OS 공통 서버 존재·비동기 프레임/수신·로그인20~27·CS/이미지·FortDescend 선행·LAN 옵션(~E1741), NoWorld 전체 Native 저장·현재 이름·Fort/서버 선택·State6·Connect0 예약(~E1757), 대기실 wire/광고·실제 TCP/MOD 합의 백엔드·LAN 선택/주소 복귀·대기실 화면/owner·한 번 next7/Zone 예약·메인 Multiplayer 두 앱 입장/취소(~E1762). [프레임/수신](docs/elecpj-native-frame-receive-1733-20261205.md) · [전체 저장](docs/elecpj-native-fort-snapshot-1754-20261205.md) · [실제 TCP](docs/elecpj-lan-battle-lobby-1759-20261205.md) · [두 앱 입장](docs/elecpj-multiplayer-menu-1762-20261205.md) |
| E1763~E1776 | 일반 전투 시작 앞단: 완료 규칙·상태 시작 수신/소유 복제, State7 캡처/저장·World/owner, Login 후반/공통 Begin·비동기 State7, 자기/원격 Fort 수신, 참가자·중앙섬·Surrounded 섬(실제72h metadata·전체 월드, CP1448 reader 관문 교정), 같은 Native Client의 FortDescend 전체 저장, Native Join 직접1bh·선행 저장 입력 API. 제품 Start caller·State7 World 소비는 E1787, 제품 입력 caller(c4b2)는 E1856. [완료 규칙](docs/elecpj-ordinary-battle-start-1763-20261205.md) · [공통 Begin](docs/elecpj-general-battle-login-front-1768-20261205.md) · [중앙섬](docs/elecpj-general-battle-central-island-1773-20261206.md) · [Join](docs/elecpj-native-join-test-battle-1776-20261206.md) |
| E1777~E1787 | 일반 완료 타이머·Session 전송 대여/준비·State7/8 비동기 부모, 재접속 원문 writer/사용자 File(EL-9e2a/b), Client/World 전송 공장·제품 준비 API·HTML 로그인 창·Ready/HUD/정상 종료·Canvas/Gump 입력·Cancel/메뉴 Start 자동 소비(c2d 마감). 두 앱 Start/왕복은 E1842·E1849(한 프로세스 두 Client), 실제 두 창은 EL-9e4다. [준비 API](docs/elecpj-netstorm-general-battle-start-1783-20261206.md) · [Ready](docs/elecpj-general-battle-ready-1785-20261206.md) · [메뉴 Start](docs/elecpj-general-battle-menu-start-1787-20261206.md) |
| E1788~E1796 | 비동기 접속 재시도, Native 로그인14F/15행·관측 소스 바이트 보존, 메타/Client67h·HUD 부분 실패 반납, 제품 기본표/Front 대여, 원격 Fort 경로, Gameplay26F 수신. 두 Ready는 E1842에서 닫았다. [재시도](docs/elecpj-lan-login-retry-1788-20261206.md) · [로그인 수신](docs/elecpj-native-login-receivers-1789-20261206.md) · [Gameplay26F](docs/elecpj-native-gameplay-receivers-1796-20261206.md) |
| E1797~E1837 | Native 장기 mutable 송신 장치: 최초 송신 장치·ProcessForm 머리/writer·Host 기본 전송/owner·83VT 자산 삭제/통지(E1797~E1819), 장기 Form 부모 ProcessFormDispatch·DependForms·GumpForms·ContentForms(E1820~E1823), 기본 Regular 87/87VT(E1824~E1832), 현재 World 소비15종(E1833~E1834), private writer(E1835), Client 장기3장치(E1836), Native Session 결선4곳(E1837). [송신 장치](docs/elecpj-native-squid-transmission-1797-20261206.md) · [자산 삭제](docs/elecpj-asset-deletion-1819-20261207.md) · [기본 Regular](docs/elecpj-default-regular-1824-20261207.md) · [현재 World 소비](docs/elecpj-world-native-runtime-1833-20261209.md) · [Session 결선](docs/elecpj-native-session-bindings-1837-20261209.md) |
| E1838~E1849 | 제품 Native 활성화: 설치 계약24종(E1838)·제품 결선 훅/LAN 게이팅(E1839)·수신기 guard(E1840)·실제 루프백7Ah/Login 관측(E1841)·두 World·Ready(E1842)·Session/건설 위임(E1843~E1846)·기본값 켜기와 직렬화 전역 교정(E1847), MOD 전투(E1848), 두 앱 Start 제품 기준(E1849, 한 프로세스 두 Client). 할당 덤프·Tell·메뉴 SP 표시·Session 지역 guard와 실제 두 창은 남았다. [설치 계약](docs/elecpj-native-client-install-1838-20261209.md) · [두 World·Ready](docs/elecpj-two-world-ready-1842-20261209.md) · [최종 위임](docs/elecpj-final-delegation-1846-20261209.md) · [기본값 켜기](docs/elecpj-native-default-on-1847-20261209.md) · [MOD 전투](docs/elecpj-mod-lan-battle-1848-20261209.md) · [두 앱 Start](docs/elecpj-two-app-start-1849-20261209.md) |
| E1850~E1863 | 정기 전체 회귀(Electron E1850 3,004·웹 Node26 E1851/Node22 E1855 각7,188), 제품 입력 caller JoinTestBattle·ViewMeta(E1856), 전투 주기 저장(E1857)·선택 관찰/guard(E1858)·서버 장애 저장(E1859), 복구 캡슐 NSLCAP01(E1860)·저장소 파일 거래(E1861)·세션 묶음(E1862)·읽기 판정 ClientLanRecovery(E1863). E1852~E1854 번호는 쓰지 않았다. [입력 caller](docs/elecpj-product-test-battle-input-1856-20261209.md) · [주기 저장](docs/elecpj-battle-reconnect-save-cycle-1857-20261209.md) · [세션 묶음](docs/elecpj-lan-recovery-session-1862-20261209.md) |
| E1864~E1873 | 선행 교정 웹 대응표·번들(E1864), 정기 전체 회귀(Electron E1865 3,065·웹 Node26 E1866/Node22 E1867 각7,188), checkpoint 거래(복구 owner E1868·저장 hooks E1869·삭제 거래 E1870, 출하 렌더러는 Legacy), 재접속 결정/인계(후보 선택 E1871·시작 읽기/실패 안내 E1872·요청 인계 E1873). 이어진 EL-9e3c1 일부는 `322d1a9c6`(형식 밖 커밋)에 있다. [선행 교정](docs/webpj-portmap-bundle-1864-20261209.md) · [삭제 거래](docs/elecpj-saved-state-delete-transaction-1870-20261209.md) · [후보 선택](docs/elecpj-battle-reconnect-logic-1871-20261209.md) · [요청 인계](docs/elecpj-battle-reconnect-request-1873-20261209.md) |
| E1874·E1885~E1886 | EL-9e3c1a~c 재접속 제품 배선: State15 서버 인수(웹 Login `takeServer`(CPP TakeServer 상당)·Session `takeServerForState`·제품 `clearStatus`(MessageBoard remove), 주입 `takeServerRun` 삭제, E1874)·원격 요청의 실제 대기실 반납·next36DWORD/Zone 보존 뒤 공통 호스트 큐 게시와 다음 Tick의 State7/8·문자열 TCP 연결(E1885)·읽기/부팅/Fort 설치 거절의 같은 큐 게시·실패1회 소비와 다음 Tick 메뉴 안내(E1886). [State15](docs/elecpj-state15-session-takeover-1874-20261209.md) · [원격 게시](docs/elecpj-reconnect-post-1885-20261210.md) · [거절 Tell](docs/elecpj-reconnect-failure-1886-20261210.md) |
| E1875~E1880 | 사용자 제보 2건·D12·MOD SP(0.11): 전체 보내기 정적 asksend 토큰(E1875)·AI 저장 후보 배치 직전 에너지 재검사(E1876)·Electron 실제 창 확인(E1877)·수송 유닛 본섬 에너지 검사(웹 E1878·Electron E1879)·MOD 공개 SP 사본 정규화(E1880). [전체 보내기](docs/webpj-sendall-static-token-1875-20261210.md) · [수송 유닛](docs/webpj-ai-collector-energy-1878-20261210.md) · [MOD SP](docs/webpj-mod-sp-copy-1880-20261210.md) |
| E1881~E1884 | WB-L3-1 고정 시각 L3 기존 실패9건: AI1·대기4건의 첫 깨짐 E1436(구 CPP1370 AI 정책 비교 입력5모듈 분리)·Tutorial2/3 E1336 마나 UI·Tutorial6 E1385 입자/E1487 가격 표시 경계를 역사 커밋 쌍으로 확정하고 비교 조건·허용 재생 구간을 고정했다. 제품/기존 CPP 자료 불변. [AI](docs/webpj-l3-ai-legacy-policy-1881-20261210.md) · [대기](docs/webpj-l3-wait-policy-1882-20261210.md) · [튜토리얼](docs/webpj-l3-tutorial-policy-1883-20261210.md) · [Tutorial6](docs/webpj-l3-crossbow-policy-1884-20261210.md) |
| E1887~E1900 | EL-9e3c1d~h 재접속 제품 배선: 세션 반납(E1887)·출하 복구 장치(E1888~E1890)·복구 캡처(E1891~E1892)·LAN MOD 실행/종료 수명(E1893~E1896)·일반 재접속 입력과 복구 실패 Return 이탈(E1897~E1899)·입력 뒤 감시 Poll(E1900). [반납](docs/elecpj-recovery-retire-1887-20261211.md) · [출하 IPC](docs/elecpj-remote-recovery-1889-20261211.md) · [MOD 수명](docs/elecpj-mod-leave-lifetime-1895-20261211.md) · [감시](docs/elecpj-health-frame-1900-20261211.md) |
| E1901~E1905 | EL-9e3c1i 전체 복원 앞부분: 서버 인수 OS 대기(E1901)·63h 수신 복원/전투14(E1902)·장기 시간 수신기(E1903)·Native 건설8F/받침9개 TCP 왕복(E1904)·건설 장기 저장소 뷰(E1905). [OS 인수](docs/elecpj-recovery-os-order-1901-20261211.md) · [63h 복원](docs/elecpj-reconnect-receive-1902-20261211.md) · [시간 수신](docs/elecpj-clock-receiver-1903-20261211.md) · [저장소 뷰](docs/elecpj-native-construction-storage-1905-20261211.md) |

## 3. webpj 남은 작업과 실행 순서

### 3.0 개발 방식

Tutorial1 하나를 Load→Start→표시→입력→진행까지 먼저 확인하고 전체 34경로로 넓혔다. cpppj 클래스 단위로 기존 시험을 옮기고 원본 x86 fixture를 직접 읽는다. 플랫폼 경계는 대응표의 `adapt`로 판정한다. 생성 표는 생성 도구의 `--check`로 대조한다.

### 3.1 단계별 항목 목록

단계 안에서 선행 조건을 따라 위에서부터 진행한다. 막힌 사유를 기록하고 다음 항목으로 간다. 여러 독립 작업을 묶은 항목은 `- [ ]` 세부 단위로 나누고 세부마다 완료 기준을 적는다(세부 단위는 머리 수에 넣지 않는다).

**완료한 단계(머리 수에 포함).** 항목별 완료 체크와 근거 원문은 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 3.1절과 그 앞 보관본([E1329](LEFT_JOBS.webpj.old.md#archive-webpj-20261124-through-wb04-e1329)·[E1336](LEFT_JOBS.webpj.old.md#archive-webpj-20261125-through-wb04-e1336)·[E1288](LEFT_JOBS.webpj.old.md#archive-webpj-20261123-through-wb04-e1288)·[E1166](LEFT_JOBS.webpj.old.md#archive-webpj-20261121-through-wb04-e1166)·[E801](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801))에 있다.

| 단계 | 체크 | 닫은 내용 | 대표 근거 |
| --- | --- | --- | --- |
| 4-D Session 조립·Tutorial1 Load/Start | 85/85 | 4D-1~4D-10(외곽·Load·Login·전송·카메라/프레임·수명·GameWorld·ClientMain·RawSurface·Native 분기·덤프/오라클·L2 판정 E1283), 4D-4b Tutorial 자동 검사 허용 범위(E1304~E1346) | [고정 시각](docs/webpj-fixed-time-mode-20261123.md) · [Tutorial6](docs/webpj-l3-tutorial6-crossbow-build-20261126.md) |
| 5-A 렌더러·Draw | 46/46 | 미션 화면 출력 순서·Kencloud(E1298), 파편·건물·골렘 캡처와 EvilRay·연소·섬 투하(E1316) | [Kencloud](docs/webpj-menu-kencloud-20261124.md) · [섬 투하](docs/webpj-drop-island-session-20261124.md) |
| 5-B 카메라·HUD·미니맵 | 13/13 | UberHud(E1255)·미니맵(E1248)·생산 컨트롤(E1257)·커서와 가장자리 스크롤 L3(E1366) | [가장자리 스크롤](docs/webpj-l3-campaign-edge-scroll-20261126.md) |
| 5-C 화면 허브·미션 진입 | 6/6 | Uber 허브·미션 진입·허브 fixture·타이틀 상태·메뉴 컨트롤(E1325)·M2/L4a(E1323) | [메뉴 컨트롤](docs/webpj-menu-controls-close-20261123.md) |
| 6 입력·게임 메뉴·경제·건설 | 10/10 | 입력 본체·게임 메뉴·공장/지식·객체 우클릭·방향키·ESC 한국어·건설/생산/경제·M3/L3·사제/운반/경로(E1367) | [L3](docs/webpj-l3-tutorial1-20261123.md) |
| 7 전투·의식·AI | 7/7 | 파괴·주문 효과·의식·AI 잔여·전용 시험·주문/포획·전투 바인딩(E1385)·AI 세션 결선(E1370) | [전투 바인딩](docs/webpj-construction-memory-input-20261127.md) · [AI](docs/webpj-campaign-ai-telemetry-20261126.md) |

#### 8 미션 수명·안내·대본·소리·채팅·도움말 (8/9)

완료한 체크: 대본·대화창(E1263)·소리 본체(E1261)·음악(E1258)·글자·설정·그림(E1261)·적응 fixture(E1263)·도움말·Tell(E1197~E1240)·동영상(E1202 웹 제외)·미션 수명(E1085~E1161). 실제 청취 판정은 사용자 확인 범위이다.

- [ ] **M4** — 일반 31 + 데모 3경로의 진입·진행·저장과 한국어 미션 문구를 확인한다. 자연 완주는 1절의 사용자 확인 범위다.
  - 완료: 31개 미션 연속 시작(E1121·E1157), 장시간 진행과 서비스 연결(E1122~E1124·E1158), 데모 진행·재시작(E1125), 시계 정지 누수(E1132~E1133), 몽키 시험(E1128·E1134·E1165), 승패 뒤 흐름과 진행 저장·다음 미션 해제(E1152·E1161), 한국어31미션 첫 안내 줄폭(E1430). [모든 미션 시작](docs/webpj-all-missions-start-20261120.md) · [승패 흐름](docs/webpj-mission-outcome-flow-20261121.md)
  - [ ] 자연 승패 진행 저장·자연 완주
    - [x] 자동 승리·저장 — 1-1·1-2·1-5(E1394·E1369·E1371), 스커미시(E1439).
    - [x] 사용자 실제 완주 — 캠페인1-1~1-6(2026-11-29), 1-3~1-6·2-1~2-3(2026-12-01), **2-4·2-5·3-1(2026-12-02 사용자 보고, E1550)**, **3-3·3-4(2026-12-07 사용자 보고: 웹에서 직접 플레이해 완주했고 문제가 없었다)**. 이번 추가 보고에는 재실행 후 저장·오라클 대조 결과가 없다. 1-3/1-4 자동 미승리 관측은 보존한다. [보고](docs/webpj-manual-play-results-20261201.md) · [자동 관찰](docs/webpj-supported-autoplay-pause-20261129.md)
    - [ ] 튜토리얼 후반 — 자동 재생에서 뺀 공격·포획·희생·승리 구간. 완료 기준: 아래 미션별 완료 창·다음 미션 해제 기록.
      - [ ] Tutorial2·3 — E1883이 고정 시각 L3 재생을 Tutorial2 4900·Tutorial3 3000프레임까지로 줄여, Tutorial2 4920 이후 회수·5400 승리와 Tutorial3 3150 이후 적 섬 무기 배치·공격·포획·승리·Tutorial4 해제를 사용자 직접 확인으로 넘겼다([범위표](docs/webpj-l3-tutorial-policy-1883-20261210.md)). 완료 기준: 두 미션의 완료 창·다음 미션 해제 기록.
      - [ ] Tutorial4~6 — Tutorial4 E1·Tutorial5 D·Tutorial6 E 이후의 공격·포획·희생·승리(E1884 Tutorial6 L3는 건설6100·생산5600까지). 완료 기준: 세 미션의 완료 창·다음 미션 해제 기록.
    - [ ] 캠페인3-2·3-5 — 완료 기준: 남은 미션별 승패·저장·다음 미션 해제 기록. (3-3·3-4는 2026-12-07 사용자 보고로 완주·문제 없음 확인; 이 보고에도 재실행 후 저장·오라클 대조 결과는 없다.)
    - [ ] 사제 훈련(Priest Training) — 완료 기준: 9개 미션의 진행·완료 기록.
      - [x] ‘비밀’을 뺀 8개 스테이지 자연 완주(2026-12-01 사용자 보고).
      - [x] 1·2단계 성공 기록 보완(E1505) — 첫 단계 일반 포획 분기의 기록 누락을 재현해 공식 완료 키를 명시했고, 두 번째 단계는 기존 대본 기록이 정상임을 확인했다. 영어/한국어 실제 판정·Tell·목록 재진입·새로고침 Chromium5/5. [근거](docs/webpj-priest-training-progress-20261201.md)
      - [ ] 마지막 ‘비밀’ 스테이지 — 완료 기준: 자연 완주·완료 기록 확인.
  - [ ] 한국어 전체 확인 — 사람 검수(3.7절 6차)와 미션 본문 줄 나눔. 완료 기준: 사용자 검수 결과가 기록되고 지적 사항이 반영된다.
    - [ ] 중간 안내 실제 화면 — 완료 기준: 안내별 화면 확인 기록.
    - [ ] 문장·용어 사람 검수 — 완료 기준: 지적 목록과 반영 단위가 기록된다(자동 점검 E1430·E1462·E1485는 완료).

### 3.2 실행 순서와 남은 마일스톤

M1 → 4-D L2 → M2 → M3 → M4 → M5 순으로 진행했다. 9단계(M5)는 원본 시계를 유지하며 [기본 출력·향상 잠금](#web-output-frame-quality), 성능·메모리, 브라우저/GUI Linux와 정적 배포를 검증한다. 숫자 60/120 선택 검증은 2026-11-29 사용자 결정으로 대체했다.

**M5 완료(자동 검증 범위):** 네 브라우저 하위 경로 배포·새로고침·캐시(E945·E1395·E1394), Linux GUI 세 화면비·저장·모드(E1397·E1402·E1468·E1484), 시계·메모리(E1403·E1404·E1435), 와이드 승리·화면비 복귀·성능 52.6~54.9FPS·고DPI·1280 논리 상한(E1443·E1449~E1462·E1488). 원문은 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 3.2절.

**M5 남음(물리 환경·사람 확인):**
- [ ] M5-a 물리 주사율별 기본 표시 — 실제 60/120Hz 등 모니터에서 기본 모드의 표시·게임/음향 속도를 측정하고 향상이 잠겨 있는지 확인한다. 완료 기준: 물리 표시 환경의 측정 기록(원격 32Hz·headless·Xvfb 결과로 대체하지 않음, E1460).
- [ ] M5-b 물리 모니터 이동·OS 배율 변경 — 완료 기준: 사용자 확인 기록(E1461·E1462는 브라우저 배율 변경까지).
- [ ] M5-c 와이드 전투 종합 확인 — 완료 기준: 아래 둘의 사용자 확인 기록.
  - [ ] M5-c1 와이드 전투 육안 — 모든 교전의 16:9 표시.
  - [ ] M5-c2 효과음·음악·위치음향 청취.
- 보존한 한계: E1468 반복 debug 탐색의 60초 실패 2건은 원인 미확정 관측 한계로 남긴다.

### 3.3 cpppj 오라클 사용법

- **같은 조건.** 자료 해시·언어·화면 크기·옵션·시드·프레임과 입력을 맞춘다. 기준선 실행 파일은 0.4절의 별도 빌드를 쓴다. 독립 `NETSTORM_USER_DATA`와 `--mute-audio`로 소리 장치 상태를 보존한다.
- **수집·비교.** `tools/cpp-oracle.mjs` 시나리오에서 `--ui-script`의 `snapshot`·`report`·`session-dump`를 수집하고 `tools/screen-compare.mjs`로 논리 화면을 비교한다. 웹은 고정 시각 모드(`?fixed=25`, `stepFixedFrames`)로 같은 프레임을 만든다. L2는 `e2e/fixed-time.spec.js`, L3는 `e2e/l3-*.spec.js`와 공통 틀 `e2e/l3-common.js`·`tools/l3-collect.mjs`이며 웹 입력은 클릭 N+1·키 N−1 프레임에 넣는다. [오라클 비교](docs/webpj-cpp-oracle-20261107.md) · [덤프·고정 시각](docs/exe/cpp-session-state-dump-20261109.md) · [난수 추적](docs/webpj-state-install-rng-20261123.md)
- **실행·추적.** 창을 띄우는 수집은 AGENTS.md의 확인과 호스트 예외를 적용한다. 결과·cpppj 커밋·EXE SHA-256·명령줄을 manifest에 남긴다.

과거 M1 원래크기 비교에는 `screen-compare.mjs --historical-title-size`를 명시한다(E1544). 기본 headless/제품은 E1541 높이 확대를 유지하며 과거 그림의 일치를 현행 확대 메뉴 전체 동일성으로 세지 않는다. [사용법·검증](docs/webpj-historical-menu-oracle-20261202.md)

### 3.4 cpppj 현황과 기준선 관계

cpppj는 제품1465·최신 ZIP1431(제품1428)이고 웹 기준선은 제품1313 `225553df`다. 전역 기준선/오라클은 유지하며 행별 base로 판정한다(3.6절). [공통 인계](LEFT_JOBS.md)

- **CP1450~1456 길게 누르기·메타 기본 이름:** CP-LPRC-1~4(설정/메뉴·입력 변환·실제 입력24사례)와 CP1456 `RawCampaignSession::ObjectBaseName` 결선 교정이다. 당초 판정 필요9행 중 남은1행의 묶음별 판정은3.6절, 구현은 [0.10](#long-press-right-click) WB/EL-LPRC와3.6절 WB/EL-CP1456-1이 맡는다. CP1451은 `prepare-assets`로 `webpj/www/data`의 번역 사본4개·manifest도 갱신했다(웹 코드 무변경). [CP 계약](docs/long-press-right-click-20261206.md)
- **CP1458~1462 사용자 제보 대응(E1875~E1880 반영):** 전체 보내기 원본 대조1458(cpppj 정상, 웹은 정적 토큰 미해석 결함)·AI 저장 후보 원본 대조1459/최종 배치 에너지 재검사1460·수송 유닛 본섬 배치 에너지1461(D12)·MOD 공개 SP 사본 정규화1462다. 1458·1459는 `cpppj/src` 변경이 없다. 대응표 판정은 3.6절, 결과는 [0.11](#user-reports-20261210)에 있다. [공통 계약](docs/user-reports-sendall-ai-energy-20261210.md)
- **CP1448 영역 읽기 관문(E1774):** Surrounded가 영역 표만 읽으면서 전체 Fort child를 요구하던 오류를 독립 reader(웹 `readFortWorldTerritory`)로 교정했다. `RawFortWorldLoad.cpp`·`RawCampaignSession.cpp`2행 base를 `36f16c42a`로 올렸다(웹②/EL②; `RawCampaignSession.cpp`는 CP1456으로 다시 판정 필요). 두 앱 Start 제품 기준은 E1849(한 프로세스 두 Client)에서 닫았고 실제 두 창은 EL-9e4에 남는다. [CPP 근거](docs/exe/cpp-surrounded-territory-reader-1448-20261206.md)
- CP1446~1447의 UDP 첫 bind 공유·strict compact 지연·메타 삭제 교정이 끝났다. E1731에서 웹/Electron 영향 판정을 마쳤으며 실제 교차 접속은 수정된 R.exe/Netstorm.exe로 EL-9g2에서 확인한다. [CPP 근거](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)
- CP1433~1444의 사제 훈련 완료 키·타이틀 높이/RGB·Edit 첫 이관 로딩·아크 스파이어 예외와 앞선 모딩/언어/출력 판정의 경과는 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.4·3.6절에 있다. LAN 모딩/복구 변경은 Electron EL-9의 입력으로 남긴다.

### 3.5 사용자 확인과 결정 대기

**남은 사용자 확인.** 자동 검사 결과로 완료 처리하지 않는다.
- **자연 완주·실제 사제 포획/희생·공격·승리:** 3.1절 M4 하위 체크를 따른다. 단순 진입/첫 안내는 모든 캠페인에 허용한다.
- **미션 문장:** 한국어는 cpppj K1~K5 확정본이 기본이며 사람 확인은 M4 ‘한국어 전체 확인’, 독일어·프랑스어·스페인어는 3.9절이 맡는다.
- **와이드·물리 표시·청취:** M5-a~c(3.2절). WebMCP는 E1372에서 Document API 지원 Chromium156의 실제 입력·캡처·소리 포함 녹화까지 완료했다([사용법](docs/webpj-webmcp-20261126.md)).
- [ ] 도움말·안내 마나 아이콘(E1336) 육안 대조 — 완료 기준: 원본 F1·정보 패널과 웹 화면의 비교 결과가 기록된다.
- [ ] 시작 화면 안정화(E1300·E1308)의 배포본 처음 방문 — 완료 기준: 배포 주소 첫 방문의 확인 기록이 있다.

**유지되는 사용자 결정.** 채팅 로그는 앱 수명 동안 유지하고 DestroyPatch 진단 뒤 계속한다. 일반 프레임 예외는 기록 후 다음 프레임으로 진행하며, 검사 helper는 실제 Session AI를 활성화한다. 16:10 논리 상한1280×800·글자 보통체/고정 격자·출력 기본/향상 잠금·6개 언어를 유지한다. 메인 메뉴 타이틀은 원래 비율로 화면 높이에 맞춰 중앙에 그리고 시작 화면도 같은 배경을 쓴다([E1541](docs/main-menu-full-height-20261201.md)). Electron의 즉시 해상도 적용·MCP 대안 등은7.5절을 따른다. 예전 자동 플레이 제한/관측은 [보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.5절에 남기고, 후속 자동 검증 허용 범위는0.1의 최신 지시(캠페인1-1~1-5·스커미시)를 적용한다.

**결정 완료 — webpj 글꼴 문구는 현행 유지(AGENTS `309ffd034`, 2026-12-02 사용자 결정).** 공통 글꼴 줄이 ‘webpj, elecpj는 woff2 파일이 없는 글꼴은 Google Fonts CDN’에서 ‘webpj는 Google Fonts CDN을 대신 이용, elecpj는 fonts의 웹폰트’로 바뀌었다. 현재 webpj는 갈무리11 woff2(일반·굵은)를 공개 데이터 `www/data/fonts`에서 제공하고 일본어 Noto Sans JP만 CDN(`www/assets/japanese-asset-config.js`)을 쓴다. 2026-12-02 사용자 결정으로 이 현행(갈무리11 woff2 직접 제공·일본어 CDN)을 유지하며 변경 단위를 열지 않는다.

<a id="cpp-delta"></a>

CP1444 아크 스파이어0×0 중심 예외는 E1611에서 공유 코어에 반영했다. 웹/Electron은 적용 완료이며 DN은 현행 DN 인계의 후속 확인을 따른다. [근거](docs/arc-spire-zero-footprint-20261202.md)

### 3.6 cpppj 변경 재반영

- **E1878 에너지 변경 판정 보완:** CP1460(`c079c3601`) 저장 후보는 E1876 이식을 재대조해 `RawAiDropActions` 행 base를 보완했다. CP1461(`bd0661f36`) 수집자 본섬 공급 검사는 이번 공유 구현과 함께 `RawAiCollectors` 행 base를 올렸다(각 웹②·EL②). `RawCampaignSession`의 두 에너지 결선도 ②로 기록했으나 CP1456 메타 기본 이름이 미완료여서 해당 행 base는 유지한다. CP1462 MOD 공개 SP는 WB-MODSP-1(E1880)에서 공유 호스트 사본(`www/modding/mod-game-host.js`)으로 반영·검증했다(CPP `ClientMods.cpp`·새 `ModStormPower.h`는 대응표 밖). CP1458·1459는 `cpppj/src` 변경이 없다.

- [ ] **WB/EL-CP1456-1 메타 객체 기본 이름 결선.** CP1456 실제 TCP 메타맵에서 챌린지 링 우클릭이 전투 AI 전용 이름 장치 미설치로 종료됐다. 웹 공유 `raw-campaign-session-ai-actions.js::objectBaseName`에도 같은 `owner.objectNames` 관문이 있고 장치는 `raw-campaign-session-motion-runtime.js`의 전투 이동 설치 때만 생긴다. 웹에는 메타맵이 없지만 공유 기본 이름 API는 반영 대상이며, Electron `ClientMetaObjectInput.cpp` 대응은 todo라 EL-9d 자연 메타 입력 연결의 선행이다. 완료 기준: 같은 실제 Pool/TYPE·현재 언어/번역/설정 치환으로 전투 AI/Factory 레벨 없이 기본 이름을 조회하고 80BYTE 경계·현재 장치 변경/예외를 집중 검사한다. 기존 웹 이름 동작을 보존하고 웹/EL 판정·대응표를 갱신하며 실제 Electron 메타 우클릭 확인은 EL-9d에 남긴다. [CP 수정·검증](docs/exe/cpp-long-press-meta-1456-20261207.md)
  - [x] WB-CP1456-1a 공유 기본 이름 API — 실제 Session 풀·현재 이름 장치를 전투 설치 전 조회하고 80BYTE 경계·장치 변경/예외와 기존 이름 경로를 검사했다. 웹·EL② 및 CP1461 base 반영(E2011; [근거](docs/webpj-meta-object-base-name-2011-20261212.md)).
  - [ ] EL-CP1456-1b 실제 메타 우클릭 — EL-9d3a(`ClientMetaObjectInput`) 이식 뒤 Electron 실제 메타 챌린지 링 우클릭을 확인한다. 완료 기준: 정상 메뉴·Client 종료0 기록.

대응표 검사에서 행 base 이후 변경을 확인한다. ① 웹 영향 없음, ② 웹 재반영, ③ 해당 소비 단계에서 처리로 판정하고, 근거를 대응표와 단위 문서에 기록한다. **elecpj 신설 뒤로는 같은 행에 elecpj 판정을 따로 남긴다**: 웹에서 ①인 LAN·Edit 변경도 elecpj에는 반영 대상일 수 있으므로, elecpj 판정은 해당 EL 단계(LAN은 EL-9f, Edit은 EL-8)의 단위 문서에 적는다.
- **2026-12-11 E1905 뒤 정리 재검사(오류0):** 웹1,160행·port275/session732·partial/todo0·오류0(`port-map` exit0)이다. 웹 소스 마지막 변경은 E1905 `31024faa3`(번들 같은 커밋; E1887~E1905의 웹 소스 변경13커밋 모두 번들 동반)이다. base 이후 변경의 판정 필요9행은 모두 CP1450~1456 묶음이며 아래처럼 예비 판정한다(행 판정·base 갱신은 해당 단위에서 한다). 그중 `RawCampaignSession.cpp`는 base 뒤 CP1456·1460·1461 3커밋이 있고, 1460·1461 에너지 결선은 E1876·E1878에서 ②로 반영했으나 CP1456 판정까지 base를 유지한다. CP1460·1461의 `RawAiDropActions`·`RawAiCollectors` 행은 base를 `c079c3601`·`bd0661f36`으로 올려 판정 필요가 없다. 제외 분류 ① 자동5행(`EditorMapCatalogFiles`·`SoloMapCatalog`·`RawPacketDelay`·`RawRootLoginReply`·`ClientMetaPointerInput`), 대응표 밖51파일(CP1462 `ModStormPower.h` 추가)이며 `cpppj/src/app/main.cpp`·`CMakeLists.txt`는 대응표 대상 밖이다. Electron227행(E1904 NativeConstruction 분할 행 추가)은 원천과 일치하고(E1871 `RawBattleReconnect`·E1873 `UberReconnect.inc` 행의 base `97c6d36c6`·`452b8a9d4` 뒤 CPP 변경 없음), E1886 뒤 `cpppj/src` 변경은 없고(CP1460~1462 7파일에 Electron 행이 없음은 E1886 뒤 정리에서 확인), 기준선 뒤 변경 파일 중 Electron 행은 `ClientMetaPointerInput`(mp todo, EL-9d3a·EL-LPRC-2b)뿐이다. Electron 도구는 base 신선도를 검사하지 않으므로 새 CPP 변경은 이렇게 따로 감사한다.
  - 묶음 A — CP-LPRC-2 설정·메뉴(`b72689dfc`): `RawGameMenus.cpp`·`UberGump.cpp`(B와 공통). E1907②: WB-LPRC-1b에서 설정·메뉴/정확 Tell을 소비했고 RawGameMenus base를 올렸다. UberGump는 B의 입력이 남아 base를 유지한다. E1907 당시 판정 필요는8행이었다.
  - 묶음 B — CP-LPRC-3 입력 변환·UI 대상(`8b3b49574`): `ClientMain.cpp`(adapt)·`InventoryItemGump.cpp`·`RawButtonControls.cpp`·`RawMenuControls.cpp`·`RawProductionControls.cpp`·`ScrollingTextGumpWidgets.cpp`·`UberGump.cpp`. E1909②: InventoryItemGump·RawButtonControls·RawMenuControls·RawProductionControls·ScrollingTextGumpWidgets의 조회5행을 소비했다. ClientMain 물리 입력과 UberGump의 문맥/입력 호출2행도E1910②로 소비했다. 남은 판정 필요는 묶음C RawCampaignSession 한 행이다. Electron 메타 전용 선행/실물은EL-LPRC-2 후속이다.
  - 묶음 C — CP1456 메타 기본 이름(`d00b85970`): `RawCampaignSession.cpp`. 예비②: WB-CP1456-1a(같은 행의 CP1460·1461 에너지 결선은 E1876·E1878에서 ② 반영).
- **이전 재검사:** E1819 단위(웹7행·Electron Storage1행 근거 추가)와 2026-12-06 E1816 뒤 정리(CP1448 E1774 반영)의 전문은 [E1819 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261207-through-wb04-e1819) 3.6절에 있다.
- **CP1447 판정 완료(E1731):** `ClientCampaignTransport` 웹①·EL②(기존 strict compact 보정), `RawCampaignLifetimeBindings` 웹①·EL②(기존 E1215 같은 VT50c9f0 공통 삭제), `RawCampaignSession` 웹②·EL②(공유 상세 진단). 세 행 base를 `798369eb4`로 올렸다. 실제 메타 장면·교차 접속/종료는 EL-9d/g에 남긴다. [행별 근거](docs/webpj-cpp1447-audit-1731-20261205.md)
- **대응표 밖51파일:** 모드 단독/관리11(CP1462 `ModStormPower.h` 포함)·LAN14·진단8·기존 판정14·메뉴 RGB2·길게 누르기2파일(`LongPressRightClick.cpp`·`.h`, CP1450~1452)이다. LAN14파일(7쌍)은 `ModLanSnapshot`·`ModLanAdmission`·`ModLanBattle`·`LanBattleRoutes`·`LanRecoveryCapsule`·`LanRecoveryStore`·`ClientLanRecovery`이며 EL-9f2에서 완료/미완료를 구분한다. 다음 재기준선 전까지 기존 완료율 분모에 섞지 않는다.
- E1511의20행/제외13행, 메뉴/로딩/언어/출력 등의 지난 판정과 E1721 시점 대표 cpp/헤더 base 표기 차이는 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.6절과 [기존 근거](docs/webpj-cpp-delta-20261201.md)에 보존했다.

### 3.7 AGENTS 후순위 요구(4~15차)의 웹 처리

elecpj의 차수별 적용(AGENTS elecpj 항목)은 [7.1절](#elecpj)에 있다.

| 차수 | webpj 상태와 남은 일 |
| --- | --- |
| 4 | 논리 화면은 화면비별 최대 1280×720·800·960·1024이고 더 큰 창은 CSS/DPR 확대(E1488, FSR 웹 제외). 카메라·HUD 13/13(E1366)과 WebMCP(E1372) 완료. 와이드 전투 종합 확인은 M5-c. [해상도](docs/resolution-policy-1280-20261128.md) |
| 5 | localStorage 설정·진행 저장·오류 대응·Reset All 완료. 실제 승리의 완료값 저장·새로고침·다음 미션 해제(E1394·E1369·E1371)와 사제 훈련 완료 키 보완(E1505) 확인. |
| 6 | 메뉴·Tell·도움말·대본·게임 안 문구·글자 품질·M2 오라클·첫 안내 줄폭·고DPI·전역 누락 점검(E1485)까지 구현. 중간 안내 실제 화면과 사람 검수가 남았다(M4). |
| 7 | 초기화·적재·프레임·이벤트·화면 관찰·오디오 오류를 console에 보고하고 프레임 예외 뒤 계속 진행(E862·E944·E1338). 남은 일 없음. |
| 8·9 | 웹 범위 제외(AA/FSR, Edit 시나리오 편집) → elecpj EL-6·EL-8. |
| 10 | NB 34개 대조(E1455): 웹 수정 7·자료 필요 10·미재현 4·웹 제외 13. 자료 미확정 14건은 사용자 제보/재현 자료 범위, 웹 제외 13건 중 멀티·Edit 관련은 elecpj EL-10. [개별 판정](docs/webpj-known-bugs-scope-audit-20261127.md) |
| 11 | 쉬움/보통/어려움 계산·연결·Options·실제 예약 배율(E1418)·채취 유닛 절반(E1436) 완료, 미션 중 변경 차단(E1487). [난이도](docs/webpj-skirmish-difficulty-20261121.md) |
| 12 | 스커미시 UI·무작위 섬·간헐천·AI 진행·패배·아군 AI 승리(E1439)·Outpost 연결(E1434·E1447·E1448) 완료. [규칙](docs/webpj-skirmish-setup-20261120.md) · [Outpost](docs/webpj-outpost-construction-close-20261127.md) |
| 13 | 6개 언어 구현·브라우저 검증 완료(E1410·E1412·E1504). 모국어 문장 교정은 3.9절 사람 확인. |
| 14 | QuickJS 불필요. webpj가 공통 모드 API 기준 구현이다(아래). |
| 15 | Reset All 확인 창·확정 가드와 모드 저장 키 삭제(E863·E1251·E1480·E1483), JSON 두 행(E1487) 완료. |

<a id="modding-api"></a>

- **14차 모딩 API 기준 구현(2026-11-28 사용자 결정).** WB가 공통 명세를 주도한다. [공통 API v0.1.0](docs/netstorm-common-mod-api-v0-20261128.md)·[이름/한도](shared/modding/v0/contract.json)·[선언 스키마](shared/modding/v0/manifest.schema.json)·[예제](shared/modding/v0/examples/session-observer.nsmod.json). WB 쪽 공개 계약·이름 정렬·모드 로드·관리 화면은 E1471~E1483에서 끝났다([근거](docs/webpj-mod-session-math-20261128.md) · [사용법](docs/webpj-mod-options-20261128.md)). cpppj는 CP-MOD-1~5를 끝냈고([LEFT_JOBS.md 0.10](LEFT_JOBS.md#cpp-modding)), DN은 MOD-1만 완료했다([DN 3.1](LEFT_JOBS.dotnetpj.md#dotnet-modding)). CP1431의 `tools/validate_mod_package.mjs`는 WB `www/modding/mod-package.js`의 `readModPackage`를 직접 import하므로 그 API를 바꿀 때 함께 확인한다. elecpj는 같은 모드 실행기(sandbox iframe·Worker)를 쓰며 Node API를 노출하지 않는다.
  - [ ] **공통 적합성 시험** — 같은 모드 스크립트를 webpj와 dotnetpj·cpppj에서 돌려 결과를 비교한다. 완료 기준: WB 시험 통과와 DN MOD-4·CP-MOD-4 대조 결과 일치.
    - [x] WB 쪽 — 공통 입력·순수 API(E1471), Chromium/Firefox 격리 5경계(E1478), 실제 Session 사건/장벽과 고정 JS 수학 285벡터(E1480). [적합성 입력](shared/modding/v0/conformance/README.md)
    - [x] CPP–WB 대조 — CP1397·1401·1407 일치, 계약 판정을 남길 차이 없음.
    - [ ] DN 결과 수집 — DN MOD-2~4 구현으로 같은 패키지·정규화 입력의 결과를 낸다(DN 인계 담당). 완료 기준: DN 결과가 공통 형식으로 남는다.
    - [ ] DN–WB 대조 — 완료 기준: 정규화 출력·RNG·수학 비트가 일치하고, 차이가 있으면 계약 문서에 판정을 남긴다.

### 3.8 원본 관측 연결 이월

완료: 입력·장치(E1269)·렌더러·음악(E1263)·채팅 허브(E1169~E1175)·점 명령/HTML(E1192, HTML `$Input=`은 웹 범위 밖). 원문은 [E1336 보관본 3.8절](LEFT_JOBS.webpj.old.md#archive-webpj-20261125-through-wb04-e1336). [원본 fixture 감사](docs/webpj-fixture-audit-20261115.md)

<a id="web-language-expansion"></a>

### 3.9 13차 언어 확장 — WB-LANG-1~4(E1504)

**구현·자동 검증 완료.** 영어·한국어·일본어·독일어·프랑스어·스페인어 6개 언어를 지원하며, CP1392~1394의 원천 조사·공통 확정본을 `webpj/www` 공개 자산으로 썼다. 선택·자동 감지·저장, 메뉴/Tell·도움말·미션·11.01 UI·조건 안내39키, 악센트·합자 등 원본 비트맵 글리프를 확인했다. [웹 결과](docs/webpj-six-languages-20261129.md) · [공통 원천](docs/language-expansion-20261129.md)

- [ ] **신규3개 언어 사람 확인** — 모국어 문장 교정과 중간 안내·자연 플레이 화면. 영어 대체나 CP/DN 검증으로 대신하지 않는다. 완료 기준: 언어별 검수 결과와 지적 반영 단위가 기록된다.
  - [ ] 독일어
  - [ ] 프랑스어
  - [ ] 스페인어

## 4. 남은 차이와 검증 한계

영역별 서술 원문은 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 4절에 있다.

| 영역 | 남은 확인 |
| --- | --- |
| 지도·지형 | 회전2/3의 실제 원본 저장 사례는 자료가 없어 미입증(합성 검사는 별도). [근거](docs/webpj-terrain-residual-audit-20261128.md) |
| edgeFarm·보상/SP | 원격5a·보상 선택 UI는 웹 제외, 청취와 자연 의식/플레이는 사람 확인. [근거](docs/webpj-reward-sp-residual-audit-20261128.md) |
| 메뉴·입력 | 원본 와이드 위치·물리 OS 커서/터치 육안은 사용자 범위. [근거](docs/webpj-menu-help-residual-audit-20261128.md) |
| 도움말·Tell | mana8~11 원본 F1·정보 패널 외관 육안(3.5절). 특수 목록/다열은 웹 제외/한 열 적응 유지. |
| 소리·환경 | 실제 OS 모니터 이동·청취/위치음향과 사용자 문장 검수(M5·M4). |
| Credits | 영어 AI 문구 `OpenAI Codex, ChatGPT and Anthropic Claude Code`와 한국어 문구는 사용자 수정 지시까지 유지. 수정 시 `www/assets/product.js`와 `tests/product.test.mjs`를 함께 갱신한다. |

## 5. 검증과 완료 판정

| 단계 | 판정 |
| --- | --- |
| L1 모듈 | 원본 10.78 x86 fixture와 cpppj 검사로 반환값·슬롯·정수/float/double 비트·부작용·난수 순서를 대조한다. 체크섬 비교와 바이트 비교를 구분한다. |
| L2 시작 상태 | 같은 Fort·언어·옵션·시드 및 Load/Start 시점의 Session 덤프와 논리 화면을 비교한다. |
| L3 입력 진행 | 같은 프레임·입력 단계표의 상태·보고서·화면을 비교한다. 표시 주사율·비동기 자산 로딩과 게임 시계/난수를 분리한다. |
| L4 화면·소리 | L4a는 논리 화면과 cpppj snapshot, L4b는 소리 시점·곡 선택과 MCP 녹화를 비교한다. 전체 외관과 청취는 사용자 확인 범위다. |
| L5 자연 플레이 | 사용자가 자연 승패 → 새 완료값 저장 → 새로고침/재실행 → 다음 미션 해제를 확인한다. |

실제 브라우저·OS·논리/물리 해상도·DPI·음향/저장 환경과 검사 범위를 기록한다. 원본 fixture를 덮어쓰지 않고 미연결 장치, 웹 적응과 누락 fixture를 단위 문서에 남긴다. elecpj도 같은 단계를 쓰며, 게임 코어 동일성은 webpj 판정을 공유하고 elecpj 전용 기능(Edit·LAN·파일 저장)은 cpppj와의 파일·패킷 왕복으로 판정한다.

## 6. 작업 명령과 참고

```powershell
npm --prefix webpj start
npm --prefix webpj test
node webpj/tools/port-map.mjs
node webpj/tools/fixture-manifest.mjs
node webpj/tools/headless.mjs --scenarios webpj/tests/fixtures/cpppj/m1-scenarios.json --out <폴더>
node webpj/tools/screen-compare.mjs --diff <폴더>
npm --prefix webpj run check-assets
npm --prefix webpj run lint
npm --prefix webpj run build
npm --prefix webpj run test:e2e
# elecpj (webpj 의존성 설치가 선행 조건)
npm --prefix elecpj install
npm --prefix elecpj run build
npm --prefix elecpj test
npm --prefix elecpj run lint
npm --prefix elecpj run port-map
npm --prefix elecpj start   # 실제 창 — AGENTS 실행 확인 규칙 대상
npm --prefix elecpj run boundaries
npm --prefix elecpj run test:shell   # 실제 창 검사(test:quit·test:display·tools/smoke-*.mjs도) — 같은 확인 규칙
```

- 개발 서버는 `http://localhost:9803/`이다. `?map=savetheisland&mute&lang=ko&aspect=4:3`는 규칙 없는 개발용 미리보기다.
- 필요한 항목만 `node webpj/tools/fixture-manifest.mjs --write --only <아이디,아이디>`로 갱신한다. 자산 변경 시 `npm --prefix webpj run prepare-assets`를 쓴다.
- Node v22는 HJOW-Athlon의 webpj 폴더에서 `& "C:\Program Files\nodejs22\node.exe" --test "tests/*.test.mjs"`로 순차 실행한다.
- `webpj/node_modules`가 오래되면(예: 2026-11-28 추가된 `ses`·`@stdlib/*`·`@endo/*` 누락) webpj·elecpj 빌드가 모두 실패한다. `npm --prefix webpj install`로 잠금 파일 기준 의존성을 맞춘다(E1506에서 DESKTOP-HJOW 보충).
- [이식 대응표 사용법](docs/webpj-port-map-20261106.md) · [실행 자산](docs/runtime-resources.md) · [형식 목록](docs/formats/README.md) · [공유 명칭](assets/unit-names.korean.json) · [cpppj 소스 지도](cpppj/SOURCE_MAP.md) · [외부 접속 정책](docs/webpj-external-access-20261105.md) · [elecpj README](elecpj/README.md)

<a id="elecpj"></a>

## 7. elecpj — Electron 판 (2026-12-01 신설)

webpj 소스를 공유하고 웹에서 뺀 커스텀 맵(Edit)·LAN 멀티플레이·게임 종료·해상도/전체화면·파일 저장·로그·업스케일링을 더한 데스크톱 판이다. 대상은 Windows(x86-64·ARM64)·리눅스(x86-64·ARM64)·맥(애플실리콘)이다. 요구 사항 원문은 AGENTS.md elecpj 항목(`5920ad91b` 신설, `3d4fe4701`·`29286ba26`·`309ffd034` 보완), 설계 근거·위험·검증은 [elecpj 계획](docs/elecpj-plan-20261201.md), 폴더와 명령은 [elecpj/README.md](elecpj/README.md)에 있다.

### 7.1 AGENTS 요구 요약

- **공유·분리:** webpj 소스를 공유한다. 전용 소스·빌드 산출물은 `elecpj/`에 두고, `webpj/www`에는 elecpj 코드를 두지 않으며 webpj 배포물에 포함하지 않는다. 공유 소스 수정은 양쪽 검사를 모두 통과해야 하고 webpj 동작이 바뀌면 안 된다. Edit·멀티는 cpppj를 분석해 이식한다(디컴파일 불필요).
- **차수별 적용:** 4차 로컬 MCP는 webpj의 WebMCP 방식을 쓰고 electron-mcp-server 사용을 검토한다(`29286ba26`; WebMCP 미지원 시 사용은 사용자 지시로 확정, D-EL-3). 와이드 해상도는 cpppj와 같다. 5·7·9·15차는 cpppj 방식(설정·진행·커스텀 맵·로그 파일 저장, 초기화 후 종료)이고 리눅스·맥은 `$HOME/.netstorm`, Windows는 cpppj와 같은 경로라 같은 파일(options.cfg·커스텀 맵 등)을 cpppj와 같은 형식으로 읽고 쓴다. 8차는 FSR 1.0(WebGL2 등 셰이더 이식) 또는 준하는 업스케일링으로 기본 꺼짐·옵션 선택이며, 해상도 목록은 cpppj와 같다(실질 최대 1280×720·800·960·1024, 1920×1080·2560×1440·3840×2160 선택 시 실질 1280×720을 자동 업스케일). 안티앨리어싱은 후순위. 10차는 멀티·Edit 관련 버그 포함. 14차는 webpj JS 모드 API(QuickJS 없음). 그 밖의 webpj 기능(6·11·12·13차 포함)은 모두 포함.
- **화면·글꼴·아이콘:** “클릭하여 시작” 화면은 유지한다. 글꼴은 CDN 없이 배포판 `fonts`(맥 `Netstorm.app/Contents/Resources/fonts`)만 쓴다(AGENTS `309ffd034` 공통 글꼴 줄도 같은 내용: webpj는 Google Fonts CDN, elecpj는 fonts의 웹폰트, 7.5절 D-EL-4). 원본 실행 파일 아이콘을 favicon으로 탑재한다(`3d4fe4701`).
- **멀티:** TCP/IP 로컬 네트워크만. 로컬 서버(cpppj `R.exe`)도 elecpj 안에 구현해 모든 OS에서 별도 실행 파일 없이 연다. TCP가 어려울 때만 대체 통신(외부 서버 없이 로컬 네트워크, elecpj끼리).
- **보안·외부 접속:** 자동 업데이트·충돌 보고 업로드 등 외부 접속 기능을 쓰지 않고, 렌더러·모드 실행 환경에 Node.js API를 직접 노출하지 않는다. 로컬 서버 접속 외 외부 접속 기능은 문서화한다(공통 규칙, EL-12c).
- **배포:** Windows bat, 리눅스·맥 sh. 매개변수·저장 위치 입력·빈 값 취소·압축 해제 후 실행 규칙은 cpppj/dotnetpj와 같다. 맥 스크립트는 macOS에서 실행하고 공증 없이 ad-hoc 서명. Windows 실행 파일은 `Netstorm.exe`, 아이콘은 원본과 같다. 버전 표기 11.01.
- **실행 확인:** elecpj를 실제 창으로 띄우는 시험은 AGENTS “별도 창이 뜨는 작업” 확인 규칙을 적용한다.
- **공통 규칙(`3d4fe4701`):** 새 코드 주석 규칙, 작업 전 이 문서 읽기, 진행 요약(실행·플레이/동일성), 디컴파일 분석 불필요가 elecpj에도 적용된다.

### 7.2 구조와 공유 원칙(EL-0, E1506)

- `elecpj/main`(메인 프로세스: 창·앱 전용 주소 `netstorm-app://game/`·권한/외부 링크 정책·파일 저장/로그·종료/화면 IPC·Edit 장치, 내장 Root worker/존재 조회·LAN TCP/UDP MessagePort 세션·서버 목록/패킷 기록; Electron 프로필은 사용자 루트의 `ElectronProfile`), `elecpj/preload`(sandbox, `window.netstormHost`의 제한된 info/종료·storage/colorCache/log·display/screenMode·editorCatalog/editorFiles/savedState·rootServers/packetRecord/lan/localRoot·resetAll API 공개), `elecpj/src`(렌더러 진입 `bootstrap-electron.js`가 `webpj/www/netstorm.js`를 import, `platform/`·`host/`·`editor/`·`network/`·`root/` 이식 모듈), `elecpj/app`(index.html·Git 제외 dist), `elecpj/tests`, `elecpj/tools`(대응표 `port-map-seed.mjs`·경계·패키징·실제 창 smoke 도구)와 Windows 배포 bat 둘.
- 번들은 webpj의 webpack·Terser·ESLint 관문·모드 실행기 플러그인을 빌려 써서 webpack 인스턴스를 하나로 맞춘다. elecpj 번들은 Git에 넣지 않는다(D-EL-1).
- **elecpj 이식 대응표 227행:** mp90(웹 분할17 포함)·edit42·host37·legacy1(이식 안 함)·root57(cpppj 로컬 서버). 원천은 webpj 제외 행, webpj에서는 port지만 LAN 분기가 남은 분할 단위(`elecpj/tools/port-map-seed.mjs`의 `WEB_SPLIT_UNITS`, 출처 태그 `[web-split]`; 2026-12-04 사용자 결정으로 `UberReconnect.inc` 추가, E1773 뒤 Native 전송/수신·저장소·Form/삭제 15단위와 E1904 NativeConstruction1단위 추가), cpppj root다. 2026-12-11 E1904 집계 port119·adapt25·partial12·todo58·skip12·-1이다(E1825가 RawSurfaceDepend·Gump·Content 3행을 partial→port, E1871이 `RawBattleReconnect`를 todo→port, E1873이 `UberReconnect.inc`를 todo→partial로 판정, E1904 NativeConstruction 분할1행을 port로 추가; root57은 port45·adapt12, mp는 port38·adapt3·partial10·todo39, edit는 port36·adapt3·partial2·todo1, host는 adapt7·skip12·todo18). 원천 일치는 `npm --prefix elecpj run port-map`과 `elecpj/tests/port-map.test.mjs`가 검사한다.
- **경계 검사:** `webpj/tests/elecpj-separation.test.mjs`(webpj 전체 회귀에 포함)가 `webpj/www`의 elecpj import·require를 막고 webpj 번들 진입·출력을 고정한다.

<a id="elecpj-board"></a>

### 7.3 elecpj 단계 진행판

선행 순서: EL-1 → EL-2 → EL-3·EL-4 → EL-5 → EL-11a·b·e → EL-8 → EL-9 → EL-6 → EL-7 → EL-10 → EL-11c·d → EL-13. EL-12(보안)는 단계마다 함께 확인하고 마지막에 닫는다. 상위 체크는 **5/14**(EL-0~EL-4 완료, EL-5·EL-8·EL-9·EL-11은 세부 일부 완료, EL-12·EL-13 일부, EL-7은 대안 확정만)이다.

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| EL-0 | 계획·구조·대응표·경계 검사 | **완료(E1506)** |
| EL-1 | 실행 셸 검증(실제 창) | **완료(E1507)** |
| EL-2 | 공유 소스 확장 지점(a 플랫폼 객체·b 저장소 어댑터·c 명시 오류 지점) | **완료(E1508~1510)** |
| EL-3 | 파일 저장(5·15차) | **완료(E1512~1516, a~d)** |
| EL-4 | 로그 파일(7차) | **완료(E1517)** |
| EL-5 | 해상도·전체화면·종료 | 일부(a·b·c1·c2 기본 완료 E1519~1522, a1a 진단 기준선 E1718; a1b 종료 지연 원인·c3 물리 확인 남음) |
| EL-6 | 업스케일링(8차)·안티앨리어싱(후순위) | 미착수 |
| EL-7 | 4차 MCP(WebMCP, 미지원 시 electron-mcp-server) | 미착수·대안 확정(E1515) |
| EL-8 | Edit(5차 맵 목록·9차 시나리오) | 진행 중(목록·로딩창·편집 Session·저장/cpppj 교차·제품 진입/복귀·객체/섬/지형 편집·Test Battle 왕복·시나리오 UI E1526~E1625, 특별 복귀 E1626~E1631, 편집 Client 수명 E1717·결과별 LAN 복구 기록 삭제 E1870 완료; Yes 재접속(EL-9e3c)·결과 Fort 안내 배치(EL-8b3a2f, E1899 발견)·새 맵 조작/편집 중 건설 확인 남음) |
| EL-9 | LAN 멀티(3차·로컬 서버) | 진행 중(E1632~E1905: 서버·Client 전송/수명·대기실·일반 전투 시작·Native 장기 송신과 제품 활성화·MOD 전투·두 앱 Start(한 프로세스)·제품 입력 caller·저장(주기/관찰/장애)·checkpoint 거래·복구 모듈·재접속 결정/인계·재접속 제품 배선 a~h 완료, 묶음은0.1 ‘현재 LAN 경계’와2절; 재접속 전체 복원(EL-9e3c1i, i1~i3a2b1 완료)·실제 두 창 재접속·메타 Source/장면·실제 두 창 Start/전투·제품 Native 잔여·실제 검색 두 앱 마감·교차 검증 남음) |
| EL-10 | 10차 멀티·Edit 관련 버그 | 미착수 |
| EL-11 | 배포 스크립트·패키징 | 일부(a·b1·b2·e E1523~1525 완료, b3 ARM64 실제 실행·c·d 남음) |
| EL-12 | 보안·CSP·외부 접속 문서 | 일부(EL-0 보안 기본값, E1703 LAN 이름 조회 접속 기록) |
| EL-13 | 문서·사용법 | 일부(README·계획) |

### 7.4 단계별 체크

끝난 세부 체크의 연결·검증 전문은 날짜별 보관본 7.4절([E1905](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1905)·[E1886](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1886)·[E1873](LEFT_JOBS.webpj.old.md#archive-webpj-20261209-through-wb04-e1873)·[E1863](LEFT_JOBS.webpj.old.md#archive-webpj-20261209-through-wb04-e1863)·[E1828](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1828)·[E1824](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1824)·[E1819](LEFT_JOBS.webpj.old.md#archive-webpj-20261207-through-wb04-e1819)·[E1816](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1816)·[E1772](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1772)·[E1759](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759))에 있고, 각 보관본에는 그때 완료 줄로 옮긴 `[x]` 세부 원문이 있다. 아래에는 남은 체크/완료 기준을 유지하고, 끝난 세부는 가장 가까운 부모 아래 ‘완료:’ 줄로 모은다(2026-12-08 사용자 결정, E1828·E1863·E1873·E1886·E1905 뒤 정리에서 적용). 모듈의 port와 제품 GUI/전투 caller 완료를 구분한다.

- [x] **EL-0 계획·구조(E1506).** 메인 프로세스·preload·렌더러 진입·번들·검사·이식 대응표 210행·webpj 경계 검사. [근거](docs/elecpj-plan-20261201.md)
- [x] **EL-1 실행 셸 검증(E1507).** 실제 창 기동(1a)·로컬 자산/모드(1b)·독립 프로필과 외부 요청0(1c). [근거·한계](docs/elecpj-shell-verification-20261201.md)
- [x] **EL-2 공유 소스 확장 지점(E1508~1510).** 2a `new Netstorm({ platform })` 선언·일본어 로컬 글꼴, 2b 플랫폼 저장소 어댑터, 2c 앱별 호스트 등록소·경계 표지(당시59파일, E1598 이후 현재57)/직접 오류29곳·host37행 판정. [2a](docs/elecpj-platform-declaration-20261201.md) · [2b](docs/elecpj-storage-adapter-20261201.md) · [2c](docs/elecpj-host-boundaries-20261201.md) · [기계 목록](elecpj/HOST_BOUNDARIES.json)
- [x] **EL-3 파일 저장(5·15차, E1512~1516).** 3a 사용자 루트·읽기 전용 설치, 3b native `Saves/options.cfg`·Captures, 3c Reset All 후 종료, 3d `Cache/!color.dat`. [3a](docs/elecpj-user-data-root-20261201.md) · [3b](docs/elecpj-native-options-20261201.md) · [3c](docs/elecpj-reset-all-20261201.md) · [3d](docs/elecpj-color-cache-20261201.md)
- [x] **EL-4 로그 파일(E1517).** 사용자 `logs/`의 14자리 UTF-8 파일·최근 활동1024·원인/스택/문맥, renderer 충돌·main 예외 기록 후 종료. [근거](docs/elecpj-error-logging-20261201.md)
- [ ] **EL-5 해상도·전체화면·종료.** 완료 기준: 아래 셋 확인과 전체화면 재실행 오류 없음.
  - 완료: EL-5a 종료(E1519, Quit·창/OS 닫기 게이트, [근거](docs/elecpj-quit-20261201.md)) · EL-5b 해상도 목록(E1520, CPP 일반7항목 즉시 적용·업스케일12항목은 EL-6a3, [근거](docs/elecpj-resolution-20261201.md)).
  - [ ] **EL-5a1 창 반납 뒤 간헐 종료 지연.** E1715 첫 개발/E1717 첫 배포의30초 초과 원인은 미확정이다(E1718~E1721 실제 창에서는 재발 없음). 기한 연장·강제 종료를 성공으로 세지 않으며 다른 채팅 프로세스를 종료하지 않는다. [근거](docs/elecpj-quit-isolation-1718-20261204.md).
    - 세부 완료: EL-5a1a 진단 도구/비교 기준선(E1718) — 자기 자식 정체성 보호·실제 OS 표시 창 확인·CDP 분리 뒤 생존 관측 장치. 제품 코드/번들 변경 없음.
    - [ ] EL-5a1b 원인 확정 — 새 지연의 실제 OS 생존/창 반납·CDP 연결 해제 전후·잔류 자원으로 제품/검사 조건의 원인을 구분한다. 미재현만으로 완료하지 않으며 LAN 실물 검증 마감 전에 다시 감사한다. E1762 배포 peer 약20초 지연의 원인은 미확정; E1992 새 배포 두 차례는 양쪽 약148~182ms 종료0으로 재현되지 않았다. [기존 관측](docs/elecpj-multiplayer-menu-1762-20261205.md) · [E1992](docs/elecpj-packaged-lan-start-1992-20261212.md)
  - [ ] EL-5c 전체화면 — 전환·재실행 유지·전체화면 가장자리 스크롤·다중 모니터. 남은 것은 c3다(현재 DISPLAY1 하나).
    - 완료: EL-5c1 전환·저장(E1521, 두 Options·Alt+Enter·15초 복구·cpppj 호환 왕복·전체화면 재실행, [근거](docs/elecpj-fullscreen-transition-20261201.md)) · EL-5c2 전체화면 입력(E1522, 실제 Screen 비트·F12 원본 커서·레터박스 밖 모니터 끝 스크롤, [근거](docs/elecpj-fullscreen-input-20261201.md)).
    - [ ] EL-5c3 다중 모니터·재실행 — 완료 기준: 다른 모니터/해상도 전환 뒤 종료·재실행 오류 없음(원본 10.78의 전체화면 재실행 오류 재발 없음)과 물리 확인 기록.
- [ ] **EL-6 업스케일링(8차).**
  - [ ] EL-6a FSR 1.0 또는 준하는 방식 — WebGL2 표시 경로, EASU/RCAS 이식(MIT) 또는 대체, 기본 꺼짐, 1920/2560/3840 자동, 미지원 환경의 선택 차단. 완료 기준: 옵션·자동 전환·미지원 처리 검사와 화면 확인.
    - [ ] EL-6a1 표시 경로 — WebGL2 출력 단계와 EASU/RCAS 셰이더(MIT, cpppj `FsrConstants`·`GpuPresenter` 대응) 또는 대체. 완료 기준: 고정 화면 입력의 업스케일 출력 검사와 꺼짐 시 기존 화면 불변.
    - [ ] EL-6a2 옵션·미지원 처리 — 두 Options 메뉴의 사용 여부(기본 꺼짐)와 cpppj 호환 `fsr1` 저장(E1520은 0 고정), WebGL2 미지원 환경의 선택 차단. 완료 기준: 옵션 왕복·미지원 대역 검사.
    - [ ] EL-6a3 업스케일 해상도 — EL-5b가 잠근 1920/2560/3840폭 12항목을 열고 선택 시 실질 1280폭 논리 화면과 업스케일 자동 켜짐. 완료 기준: 실제 창 전환·저장 재실행 확인.
  - [ ] EL-6b 안티앨리어싱(후순위) — 완료 기준: 옵션(기본 꺼짐)과 화면 확인.
- [x] **EL-7 4차 MCP(WebMCP 우선, 미지원 시 electron-mcp-server).** 수정 AGENTS.md 29286ba26와 2026-12-01 사용자 지시(E1515)를 따른다. [대안 확정 근거](docs/elecpj-webmcp-fallback-20261201.md)
  - [x] EL-7a 지원 판정(E2021) — Electron 45.5.0 실제 앱에서 기본·기능 플래그를 시험했다. 기존 앱 주소는 출처 격리 부족으로 등록이 거부되고 격리 헤더를 추가한 시험 복사본도 정상 시작되지 않아 현재 구성은 미지원으로 판정했다. 범위와 별도 Electron 결함 보고는 [실험 기록](docs/elecpj-webmcp-capability-2021-20261212.md)을 따른다.
  - [x] EL-7b 연결(E2025) — [ohah/electron-mcp-server](https://github.com/ohah/electron-mcp-server) 고정 로컬 설치와 Netstorm 전용 포트·페이지 제한을 연결했다. 실제 Electron 창의 MCP 목록·상태·PNG 및 Node 격리·종료를 확인했다. 웹 계약과 녹화는 EL-7c에 남는다([사용법·검증](docs/elecpj-mcp-local-2025-20261212.md)).
    - 완료(E2022): 고정 포트의 Netstorm 게임 문서·같은 로컬 CDP WebSocket만 발견하도록 하는 독립 조회 경계와 Node26/22 집중 검사를 마련했다. 고정 서버 설치와 실제 연결은 남는다([근거](docs/elecpj-mcp-target-2022-20261212.md)).
  - [x] EL-7c 실제 검증/문서(E2028) — 실제 Electron 창에서 MCP 마우스·키 입력, PNG와 소리 포함 WebM 저장, 소리 디코딩 및 게임 반납·재초기화를 확인했다. 범용 서버 호출법과 시험 범위는 [검증 기록](docs/elecpj-mcp-recording-2028-20261212.md)을 따른다.
    - 완료(E2027): 명시 MCP 모드에서 웹 게임 도구 다섯 개를 현재 앱 수명에 연결하고, 실제 창의 상태·포인터 입력·Canvas PNG와 일반 모드 비활성을 확인했다. 실제 소리 녹화·파일은 E2028에서 확인했다([근거](docs/elecpj-mcp-agent-2027-20261212.md)).
- [ ] **EL-8 Edit(5차 맵 목록·9차).** 완료 기준: cpppj와 같은 fort/english 파일 왕복, Test Battle 진입·복귀.
  - 완료: EL-8a 맵 목록·파일(E1526~E1530; 기존 폴더와 사용자 `CustomMaps` 두 경로·무제한 목록·50행 두 열/작은 화면 스크롤·실제 영어/한국어503개 목록, a1 보호 파일 E1526·a2a 목록/메타 E1527·a2b 이관 장부 E1528·a3a 목록 IPC E1529·a3b `LoadEditable` 두 열 스크롤 E1530) · EL-8c 저장(E1602 CPP 양방향 교차, 전체7,269자산/896다리; `RawCampaignNewFort.inc` port, `NativeFortSnapshot.cpp`는 E1754에서 port, 실제 LAN/메타 caller 완료는 별도) · EL-8d Test Battle·편집 복귀(E1619~E1620, TEST01·English 없는 새 맵의 기본 English 생성·왕복/재열기) · EL-8e 시나리오 편집 UI(E1621~E1625, 초기 SP·기술·한글 AI·동맹·브리핑과 English 저장·Test Battle 반영, CPP 저장 바이트 대조) · <a id="el-edit-first-load"></a>**EL-EDLOAD 첫 Edit 목록 로딩창**(E1604~E1606, 공유 메뉴 진입점·실제 이관 계측·첫0%/4파일마다 진행률·재진입/재시작 표시, 두 열 목록은 원본 배치, [공통 계약](LEFT_JOBS.md#edit-first-load)) · EL-8f 같은 앱 재초기화의 편집 소비자 수명(E1717, 개발/새 x64의 Edit→메뉴→재초기화→Edit). [목록](docs/elecpj-editor-list-ui-20261201.md) · [교차](docs/elecpj-fort-cpp-cross-20261202.md) · [Test Battle](docs/elecpj-editor-test-battle-return-1620-20261203.md) · [시나리오](docs/elecpj-editor-scenario-product-1624-20261203.md) · [로딩창](docs/elecpj-editor-loading-1606-20261202.md) · [수명](docs/elecpj-editor-client-lifecycle-1717-20261204.md)
  - [ ] EL-8b 편집 세션 — UberEditor·RawNewFort·NewFortManagerDevices·Editor island 단위·RawIslandAdd/Placement·RawBridgeEditor. 완료 기준: 새 맵 생성과 섬·다리 배치 조작 검사.
    - 완료: 선택·신규 자료/Subscriber·stream·Fort 장치·설치/Player/WorldFinish·checkpoint(E1531~E1540) · EL-8b2 실제 파일·등록 장치(E1531~E1592; Subscriber ID/읽기/쓰기/변경·NewFortManagerDevices·EditorFortFileDevices·기존 Fort 설치 부모, 기존 맵 설치·장치 접합 E1542~E1585·새 이름 맵 E1588·Save as/메뉴 복귀 E1589~E1592). [checkpoint](docs/elecpj-session-editor-checkpoint-20261202.md) · [제품 State](docs/elecpj-editor-native-state-20261202.md) · [신규](docs/elecpj-editor-new-name-product-20261202.md)
    - [ ] EL-8b3 편집 Session·상태·입력 — UberEditor·State1/4·기존/신규 편집 월드 설치·편집 모드/팔레트/입력 연결. 완료 기준: 실제 기존 맵 열기·새 맵 진입/종료와 같은 Session 확인.
      - 제품 진입·복귀 기반의 파일 IPC/전송·수신·이름 창·메뉴막대·음악은 E1566~E1591에서 연결했다. Test Battle·섬 행동도 후속 EL-8d/8b4c에서 연결 완료했다.
      - [ ] EL-8b3a 진입·종료 — Edit 목록 선택·새 맵에서 UberEditor·State1/4로 들어가고 나온다(ReadFort/CreateNewMap 제품 연결). 완료 기준: 실제 창의 기존 맵 열기·새 맵 진입/종료.
        - 완료: 보통 기존/신규 진입·종료(E1585·E1588·E1592), checkpoint 삭제·제품 명령·시작 질문 자동 표시/창 수명(E1593~E1596). [복귀](docs/elecpj-editor-main-menu-exit-20261202.md) · [시작 질문](docs/elecpj-startup-question-product-20261202.md)
        - [ ] EL-8b3a2 선택된 특별 복귀 — 최근 유효 SavedState 질문/재접속·결과 음악/잠금·LAN 복구 거래·Tell의 다른 Fort 이어 설치/EditorPlayers·Guide 요청·실제 인트로/제목42를 연결한다. 보통 복귀에서 이 분기를 성공값으로 대체하지 않는다.
          - 완료: EL-8b3a2d 다른 Fort 이어 설치(E1627~E1628; 같은 실제 Client/Session·Player 재설치와 중복 없는 HUD/완료 공개, 자연 UI의 희귀 Tell 재현과는 구분) · EL-8b3a2e Guide 요청·제목42(E1629~E1631; 현재 Guide 소유권/State7·실제 제목42, 영상 자체는 D-EL-2 제외) · EL-8b3a2c 결과 음악/잠금·결과별 저장 파일 삭제(EL-8b3a2c1 E1626: 같은 Client의 cleanup·기한 뒤 복귀·새 전투 인계·사용자 checkpoint 삭제 · EL-8b3a2c2 E1870: LAN 복구 거래·별도 기록 삭제를 `deleteLanRecoveryCheckpoint` 거래로 묶어 Native/기록 함께 삭제·Native가 남으면 기록 보존, 2026-12-09 정리에서 `[x]` 전환; 출하 렌더러의 거래 활성화는 EL-9e3c1e에서 E1888~E1890 완료). [이어 설치](docs/elecpj-editor-continuation-1628-20261203.md) · [Guide](docs/elecpj-guide-product-1630-20261203.md) · [제목42](docs/elecpj-native-title-1631-20261203.md) · [결과 음악](docs/elecpj-native-result-music-1626-20261203.md) · [삭제 거래](docs/elecpj-saved-state-delete-transaction-1870-20261209.md)
          - [ ] EL-8b3a2b 최근 저장 질문/재접속 — 실제 사용자 reader/번역/서식/창과 명령을 연결한다. Yes 재접속은 LAN 복구 부모가 필요하다.
            - [ ] EL-8b3a2b2 질문 UI/Yes 재접속 — 실제 번역/서식/동일 Html 창을 붙이고 LAN 복구 부모를 연결한다.
              - [x] EL-8b3a2b2c Yes 재접속 — 실제 저장 상태의 시작 질문 Yes 뒤 복구 상태·전송을 개발 두 창(E2018)과 새 x64 배포 두 창(E2020)에서 확인했다([근거](docs/elecpj-packaged-resume-2020-20261212.md)).
          - [x] EL-8b3a2f 결과 Fort 안내 인라인 배치 — 실제 복구 실패 Return 뒤 State6 안내와 본문·버튼이 `MoveDialog,br`에 따라 이동한다(E2012; [근거](docs/elecpj-return-move-dialog-2012-20261212.md)). 실제 창 재접속 확인은 EL-9e3c2에 남는다.
      - [ ] EL-8b3b 편집 입력 — 편집 모드·팔레트·입력 큐 연결. 완료 기준: 같은 Session의 편집 입력 처리 검사.
        - 연결됨: 같은 World 입력/커서·팔레트 후처리(E1583)·메뉴막대 명령(E1590)·DelStateFile 같은 큐(E1594)·일반/Ctrl 좌클릭(E1598)·우클릭 객체 메뉴(E1599), 완료 EL-8b3b1 객체 취득·이동·배치(E1608~E1609; 실제 F8 취득/배치와 Save as 재열기 보존, [입력](docs/elecpj-editor-object-input-1609-20261202.md)).
        - [ ] EL-8b3b2 편집 중 건설·생산 배치 — 원본 편집 안내(`originals/d/Lg.english` ‘Using the Editor’: 사제로 신전을 짓고 왼쪽 열 유닛·간헐천·주문을 배치)의 건설 입력이 같은 편집 Session에서 동작하고 Save as 재열기로 보존되는지 확인한다. 2026-12-03 정리 때 b1이 끝나 남은 하위가 없었지만 이 입력의 실제 창 근거는 찾지 못했다. 완료 기준: 실제 창 건설·배치와 저장 재열기 기록(이미 확인한 단위가 있으면 근거 문서를 지정해 닫는다). 2026-12-03 사용자 결정으로 유지한다.
    - [ ] EL-8b4 섬·다리 조작 — Editor island UI/bitmap/drag/layout·RawIslandAdd/Placement·RawBridgeEditor. 완료 기준: 실제 새 맵의 섬/다리 배치·이동·삭제 검사.
      - 완료: 다리 품질·일반/Ctrl 좌클릭·우클릭·owner·Destroy(E1597~E1601) · EL-8b4b 개별 다리/편집 포인터·다리 외 TYPE(E1607; 실제12TYPE 메뉴·owner/삭제·저장 재열기) · EL-8b4c 섬 창/그림·드래그/드롭·추가 섬 저장·개별 지형 삭제(E1610·E1612~E1618; 섬 전체 이동/삭제는 원본에 없어 제외, 사용자 확인). [품질](docs/elecpj-editor-bridge-quality-20261202.md) · [Destroy](docs/elecpj-editor-destroy-20261202.md) · [객체 메뉴](docs/elecpj-editor-object-menus-1607-20261202.md) · [드롭](docs/elecpj-editor-island-drop-1616-20261203.md) · [저장](docs/elecpj-editor-island-save-1617-20261203.md) · [지형](docs/elecpj-editor-terrain-deletion-1618-20261203.md)
      - [ ] EL-8b4d 새 맵 조작 확인 — EL-8b4 완료 기준의 ‘실제 새 맵’ 부분이다. 섬 추가/저장(E1615~E1617)·다리 품질/Destroy·F8 이동(E1597~E1601·E1609)·지형 삭제(E1618)의 실제 창 검사는 TEST01(기존 맵)에서 했다. 완료 기준: 이름 창으로 만든 새 맵에서 섬 추가·객체 이동/삭제 뒤 Save as 재열기 보존. E2050 새 맵의 거주 구역 이동·Save as 재열기는 성공했고 삭제는 아직 미완료다([관측](docs/webpj-production-grid-columns-2050-20261212.md)). 2026-12-03 사용자 결정으로 유지한다.
- [ ] **EL-9 LAN 멀티(3차).** 완료 기준: elecpj 두 실행본의 LAN 전투(사용자 확인), cpppj와의 교차 접속은 추가 확인으로 기록.
  - 완료: EL-9a 로컬 서버(E1632~E1692; root57단위(port45·adapt12)를 보호 내부 Node worker에 이식, 개발/최종 x64 창의 기동/reset/종료·재시작·포트 반납, 별도 R.exe 없음) · EL-9b Client 전송/수명(E1693~E1716; TCP/UDP·MessagePort·Client owner/기록/지연·MOD 입장·hostname/bind·MissionNetwork·Root 로그인/서버 목록·자연 Client 생성/반납, 개발/배포 두 앱 TCP·UDP, `MetaConnectionRuntime`의 나머지 메타 본문은 partial). [앱/배포](docs/elecpj-local-root-app-1692-20261204.md) · [TCP 앱](docs/elecpj-lan-app-port-1696-20261204.md) · [UDP 앱](docs/elecpj-lan-udp-app-1708-20261204.md) · [자연 Client](docs/elecpj-natural-client-1716-20261204.md)
  - [ ] EL-9c LAN UI·로비 — UberLan·LanBattleLobby·MultiplayerOptionsWindow·RawMenuMultiplayer·NativeLocalServerLaunch·RawLocalServerDiscovery. 완료 기준: 서버 찾기·입장·로비 조작 검사.
    - 세부 완료: EL-9c1 검색 몸체/Client66h 수신(E1719, `RawLocalServerDiscovery` port·CPP51관측, [근거](docs/elecpj-local-server-discovery-1719-20261204.md)) · EL-9c2 내부 서버 시작(E1720, `NativeLocalServerLaunch` 원문 CPP18관측·`LocalServerProcess`는 보호 내부 `LocalRootService` adapt, [근거](docs/elecpj-local-server-launch-1720-20261204.md)). 메뉴/상태 부모와 State37 게임 UI는 c3에 남는다.
    - [ ] EL-9c3 원본 검색 UI/상태 — RawMenuMultiplayer·MultiplayerOptionsWindow·State34/35/36/37/38. ClientChallengeGlobals 등 실제 선행은 이식 때 세분화한다. 실제 UDP open 완료와 같은 CRT·현재 State를 연결하며 State36 이후 Meta UI는 EL-9d와 함께 마감한다. 완료 기준: 실제 메뉴 찾기·주소/포트 선택·실패 안내.
      - 완료: EL-9c3b 메뉴 선행/현재 전역(E1735~E1740; 일반 Fort 준비·장기 CS21328BYTE/스칼라·가변 배열/이미지·두 TYPE·FortDescend 준비-only를 CPP 전체 바이트·부분 실패·Client 수명으로 대조, 투영은 초기 물리까지이며 실제 투영/메타 소비자는 EL-9d). [CS](docs/elecpj-client-cs-1736-20261205.md) · [이미지](docs/elecpj-cs-images-1739-20261205.md) · [FortDescend](docs/elecpj-native-fort-preparation-1740-20261205.md)
      - [ ] EL-9c3a 실제 검색/접속 상태 부모 — State34/35/36/38과 c2의37. 완료 기준: 같은 CRT/현재 State·실제 UDP open/검색·발견/현재 로컬 IPv4 접속·실패/수명 경계 검사.
        - 완료: EL-9c3a1 발견36/로컬38의 실제 TCP11·다음/즉시26 접속과 서버 선기동 UDP 공유(E1721) · EL-9c3a4 연결/로그인(E1734; Run20~27·실제 TCP10/11·Challenge1Ch/현재 Chat/Core/언어/이름·1Dh canonical과28/12, 메타28 이후는 남음). [c3a1](docs/elecpj-local-connection-state-1721-20261204.md) · [c3a4](docs/elecpj-meta-login-1734-20261205.md)
        - [ ] EL-9c3a2 검색34/35 — 같은 Client CRT·현재 NSInfo broadcast port/두 기한·실제 UDP open/broadcast·선택한 실제 서버 존재 조회/팔레트를 연결한다. 완료 기준: 실제 Root 찾기·재송신/만료와 실패/수명 경계. 임의 존재/성공값으로 대체하지 않는다.
          - 완료 선행(E1723~E1729): 비동기 검색 몸체·CRT/NSInfo 포트·실제 UDP/팔레트·Windows Root 창/내장 worker 존재 조회·검색35 제공자·독립 프로필 OS 공통 존재 범위, 개발/배포 각 두 창의 존재 조회/반납·재시작. 실제 검색 재송신/만료 두 창과 Unix 실물 검사는 남는다. [검색](docs/elecpj-local-search-runtime-1725-20261205.md) · [최종 존재 범위](docs/elecpj-root-presence-profiles-1729-20261205.md)
        - [ ] EL-9c3a3 공통 확정/프레임 — 같은 다섯144BYTE Request/Poll/Run의 순서와 비동기 부모 재개를 실제 화면/입력에 결합한다. 완료 기준: phase/old·즉시/다음 예약·재진입/종료/재시도 검사. 이어지는 메타 상태는 EL-9d의 실제 본문과 함께 연결한다.
          - 완료 선행(E1730·E1732~E1733·E1735): 다섯144BYTE Request/Poll/Run의 비동기 확정, slot2/4 FIFO/프레임 재개·늦은 반납 거부, 자연 Client 상태 어댑터·실제 수신, 다음3/4의 일반 메뉴와 Guide7·버전 실패12 Tell. [프레임/수신](docs/elecpj-native-frame-receive-1733-20261205.md) · [메뉴/Guide](docs/elecpj-meta-state-handoff-1735-20261205.md)
          - [ ] 실제 프레임·두 창 마감 — 정상 앱 검색34/35 재송신·만료·발견/실패·중복 수신·종료/재시도를 개발/배포에서 확인한다.26 이후 메타 본문은 EL-9d와 함께 판정한다.
      - [ ] EL-9c3c 원본 옵션 메뉴 — RawMenuMultiplayer·MultiplayerOptionsWindow의 기존 Gump/정보/입력 선택을 실제 상태 부모에 연결한다. 완료 기준: 실제 메뉴 찾기·Fort/이름/서버 선택·입장/취소·실패 안내.
        - 완료: EL-9c3c1 옵션 창(E1741; 공장/getter·설정·Gump/입력·float 배치·모달/부분 생성·반납) · EL-9c3c2 전체 Native 저장 선행(E1742~E1754; 같은 Client/Template·NoWorld 저장 경로·전체 Fort/Battle/Current, NativeFortSnapshot port, World/loaded 관문 유지) · EL-9c3c3 현재 이름·Fort/서버 선택·State6(E1755~E1756; 80문자열/40입력·ReadFort/next6·Notify/파일/제목·취소/실패 재시도, 주소 입력 복귀 caller는 c4b1 E1760). [옵션 창](docs/elecpj-multiplayer-options-1741-20261205.md) · [전체 저장](docs/elecpj-native-fort-snapshot-1754-20261205.md) · [현재 이름](docs/elecpj-native-fort-current-name-1755-20261205.md) · [선택/State6](docs/elecpj-multiplayer-fort-state-1756-20261205.md)
        - [ ] EL-9c3c4 제품 메뉴/접속 인계 — c4a/b 선행 뒤 실제 메뉴·Connect/Cancel·검증/실패 안내와 FortDescend/전체 snapshot 인계를 개발/배포에서 확인한다. 메타19의 실제 장면 진입은 EL-9d와 함께 마감한다.
          - 완료: EL-9c3c4a Connect0 예약/마지막 Fort(E1757; script parser·같은 큐·모드0/현재 lastMultiplayerFort/next6·release/FIFO·경로 실패/재예약) · EL-9c3c4b 실제 메뉴/Cancel·안내(E1762; 메인 Multiplayer·Connect0/State6·이름/옵션·Connect1/Cancel·LAN 실패 안내, 개발/새 x64 배포 각 두 창의 입장/명단·취소·실패/재참가·같은 포트·종료0·외부 HTTP(S)0). [Connect0](docs/elecpj-multiplayer-connect-1757-20261205.md) · [메뉴](docs/elecpj-multiplayer-menu-1762-20261205.md)
          - [ ] EL-9c3c4c Native 접속 인계 — 실제 LAN 시작/메타 caller의 FortDescend/전체 snapshot과 개발/배포 두 앱 접속 인계를 확인한다. 메타19는 EL-9d와 함께 마감한다.
    - [ ] EL-9c4 일반 Fort 로컬 대기실 — UberLan·LanBattleLobby와 편집 메뉴 connectLan. 완료 기준: 실제 두 앱 입장·조작·시작 합의와 State7 인계. 전투/재접속은 EL-9e/g다.
      - 완료: EL-9c4a 대기실 제어(EL-9c4a1 wire/광고 경로 E1758; CPP 직접82입력의 전체 결과·예외/변경 바이트·LanBattleRoutes · EL-9c4a2 실제 TCP/MOD 합의 E1759; 별도 registry/TCP·현재 Player/Client 장부·고정 Zone/명단/광고 포트·ACK/drain·한 번 요청·거부/끊김/timeout·OS 반납, CPP loopback12사례/86상태 · 상위의 제품 두 앱 입장/준비/시작 합의는 E1849에서 한 프로세스의 두 제품 Client로 확인). [wire](docs/elecpj-lan-lobby-wire-1758-20261205.md) · [TCP/MOD](docs/elecpj-lan-battle-lobby-1759-20261205.md) · [두 앱 Start](docs/elecpj-two-app-start-1849-20261209.md)
      - [ ] EL-9c4b 대기실 화면·진입 — 셋으로 나눴고 b1·b2는 완료다(아래 완료 줄). 완료 기준: 실제 개발/배포 두 앱 로비·시작 합의·State7 인계.
        - 완료: EL-9c4b1 LAN 선택·주소 복귀(E1760; 네 Connect 단추·주소 확정/취소 복귀·옵션 독립 입력 구분·쓰기 실패 재시도·자기 창 정리) · EL-9c4b2 대기실 화면·owner 연결(E1761; Host/Join·명단/실패·Start/Cancel·Poll/ACK/drain·한 번 next7/소유 Zone 예약·MOD 고정·준비 중 취소/재시도·자기 창/소켓 OS 반납, State7 소비는 b3b/e1). [선택](docs/elecpj-lan-choice-1760-20261205.md) · [화면](docs/elecpj-lan-lobby-ui-1761-20261205.md)
        - [x] EL-9c4b3 개발/배포 두 앱 — 기존 입장·취소·실패/재시도(E1762)와 개발·배포 두 창 Start·State7 인계(E1991·E1992)를 확인했다. 종료 지연의 원인 확정은 EL-5a1b에 남는다.
          - 완료: EL-9c4b3a 입장·취소(E1762; 개발/새 x64 배포 각 두 창의 입장/명단·취소·실패/재참가·같은 포트 재사용·정상 종료0) · EL-9c4b3b Start·State7 인계(E1849; 실제 Start/ACK 뒤 State7~10·두 월드 Ready·976바이트 저장을 한 프로세스의 두 제품 Client로 확인, 게임 창 실행 없음). [입장·취소](docs/elecpj-multiplayer-menu-1762-20261205.md) · [Start](docs/elecpj-two-app-start-1849-20261209.md)
  - [ ] EL-9d 메타 장면 — Native/ClientMeta* 단위. 완료 기준: 실제 메타 장면 전환·표시·입력.
    - [ ] EL-9d1 메타 상태·화면 — 선행 관계에 따라 아래 셋으로 나눈다.
      - [ ] EL-9d1a 상태/연결 인계 — `NativeMetaState`·`NativeMetaConnectedState`와 Runtime19/28~33. 완료 기준: 현재/다음 상태·전송/owner 인계와 실패/종료 검사.
      - [ ] EL-9d1b 기하/투영 — `NativeMetaGeometry`·`NativeMetaProjection`의 실제 계산/보정. 완료 기준: CPP 좌표/float 비트·현재 CS 대조(초기 물리만으로 전체 구현 완료 처리하지 않음).
      - [ ] EL-9d1c 장면/표시 — `UberMeta.inc`·`NativeMetaScene`·`NativeMetaDisplay`. 완료 기준: 실제 장면 진입/표시·창 수명·종료 검사.
    - [ ] EL-9d2 참가자·전투 목록 — 두 수신 묶음으로 나눈다.
      - [ ] EL-9d2a 참가자 — `NativeMetaParticipant*`4와 `ClientMetaPacketReceivers`의 해당 수신. 완료 기준: 참가자 생성/이동/삭제의 현재 CS/표시 반영.
      - [ ] EL-9d2b 전투 — `NativeMetaBattle*`4·`ClientMetaBattle*`2와 해당 수신. 완료 기준: 전투 목록 생성/변경/삭제 반영과 종료 정리.
    - [ ] EL-9d3 입력·그림·항해 — 세 호출 묶음으로 나눈다.
      - [ ] EL-9d3a 입력/메뉴 — `ClientMetaObjectInput`·`ClientMetaPointerInput`·`ClientMetaPlayerMenu`·`NativeMetaObjectInput`·`NativeMetaPlayerMenu`. 완료 기준: 실제 포인터/객체/플레이어 메뉴 입력 처리.
      - [ ] EL-9d3b 그림 — `ClientMetaSprite*`2·`NativeMetaSprite*`2. 완료 기준: 현재 CS/장면의 그림 생성·갱신·삭제 대조.
      - [ ] EL-9d3c 항해/오류 — `NativeMetaSail`·`NativeMetaSailError`. 완료 기준: 목적지/항해 결과와 실패 안내의 상태·화면 검사.
    - d1~d3의 파일 배정은 착수 때 실제 호출 관계를 확인해 조정한다.
  - [ ] EL-9e 전투 시작·재접속·저장 — RawOrdinaryBattleStart·RawStateBattleStart·SavedState*(`SavedStateFiles`·`SavedStateFileWrite`)·RawSavedStateWrite·RawBattleReconnect·UberReconnect. 완료 기준: 전투 시작·재접속·상태 복구 검사.
    - [ ] EL-9e1 전투 시작 — `RawOrdinaryBattleStart`·`RawStateBattleStart`. 완료 기준: 대기실 시작 합의(EL-9c4) 뒤 일반/상태 전투 시작의 State·전송 관측이 cpppj와 같다.
      - 완료: EL-9e1a 일반 완료 규칙(E1763; `RawOrdinaryBattleStart`의 현재 Core/Player·옵션·스펠·팀 입력·부분 실패·반복 Run, CPP25사례) · EL-9e1b 상태 시작 수신(E1764; `RawStateBattleStart`1a/1b·observer의 State/패킷·실제 등록 대여/소유 복제·직접 Run, CPP56사례) · EL-9e1d MOD 전투(E1848; `ModLanBattle` 고정 구성/seed·입장 정책·오류 중지/실패 한 번 인계를 제품 전투 caller에 연결, EL-9f2c) · EL-9e1e 두 앱 시작 제품 기준(E1849; 실제 Start/ACK 뒤 State7~10 `6/0/7→8/0/9→10/0/10→14/0/0` 양쪽 동일·두 월드 Ready·976바이트 저장, 한 프로세스의 두 제품 Client라 실제 두 창은 EL-9e4). Native caller는 e1c다. [e1a](docs/elecpj-ordinary-battle-start-1763-20261205.md) · [e1b](docs/elecpj-state-battle-start-1764-20261205.md) · [e1d](docs/elecpj-mod-lan-battle-1848-20261209.md) · [e1e](docs/elecpj-two-app-start-1849-20261209.md)
      - [ ] EL-9e1c State7의 실제 World/전송 — 큰 부모를 세 호출 경계로 나눈다.
        - [ ] EL-9e1c1 캡처/정리·복원 — 실제 일반 LAN 앞단과 메타 수신 중 인계를 나누며 두 하위가 닫히면 완료한다.
          - 완료: EL-9e1c1a 일반 LAN Fort 앞단(E1765; 현재7/분모/Zone·시각/출처 캡처와 +84 재조회 복원, Native 전체 Fort 저장→실제 World/HUD·내부9/리스너 반납, 대기실 Start Poll의 새 Session 소비는 c2~c3). [근거](docs/elecpj-general-battle-prefix-1765-20261205.md)
          - [ ] EL-9e1c1b Native 메타 수신 중 인계 — 실제 Source/현재 Meta owner 일치와 callback 예외, 메타 World/표시/입력의 정리·장기 장치 인계·반납을 같은 State7 앞단에 연결한다. 값 경계의 Native token/현재 이름은 c1a 집중 검사에 포함했으며 실제 Meta 소비 완료로 세지 않는다(EL-9d/c3와 연결). 완료 기준: 실제 메타 Source/owner 일치·callback 예외·정리/인계/반납 관측이 CPP와 같다.
            - [ ] EL-9e1c1b1 메타 Source 선택 — E1856 `currentNativeBattleSource()`가 명시 오류(`Native 전투의 실제 TCP/Meta Source 미연결(EL-9d)`)로 둔 메타 분기를 CPP `UberGump::CurrentNativeBattleSource`·`EnsureMetaConnectionSource`처럼 EL-9d1a 상태/연결 인계 위에 연결한다. 완료 기준: 메타 장면의 JoinTestBattle/ViewMeta Source가 실제 Meta owner와 같고 불일치·callback 예외가 CPP와 같다.
            - [ ] EL-9e1c1b2 State7 앞단 메타 정리·인계 — 메타 World/표시/입력 정리·장기 장치 인계·반납을 EL-9d1c 장면 수명 뒤 같은 State7 앞단에 연결한다. 완료 기준: 정리/인계/반납 관측이 CPP와 같다.
        - [ ] EL-9e1c2 일반 Session — 실제 GeneralBattle 설치/Native 로그인·Fort 선택/전체 snapshot과 현재 Player/State를 연결한다. 아래 공개 경계별로 검증하며 같은 World/Template/Client의 실제 설치·로그인이 닫혀야 완료다(c3c4c 포함).
          - 완료: EL-9e1c2a World/owner 준비(E1766; 현재7·장기 Player/Core/표면/난수/SP·비미션 모드·이름, CPP24사례) · EL-9e1c2b State7 후반(b1 후반 몸체 E1767 CPP44사례·b2 공통 Begin/실제 Login E1768) · EL-9e1c2d 완료/제품 caller(E1777~E1787; d1 완료 타이머 E1777·d2a Session 전송 대여/준비 E1778·d2b1 State7/8 비동기 E1779·d2b2a Client/World 전송 공장 E1782·d2b2b1 제품 준비 API E1783·d2b2b2a HTML 로그인 창 E1784·d2b2b2b1 Ready/HUD/정상 종료 E1785·d2b2b2b2a Canvas/Gump 입력 E1786·d2b2b2b2b Cancel/메뉴 Start E1787과 상위 d2~d2b2b2b2, SaveReconnect writer/File(E1780~E1781)은 EL-9e2a/b, 실제 전송의 최종 왕복은 c3/e). [World](docs/elecpj-general-battle-world-1766-20261205.md) · [후반 몸체](docs/elecpj-general-battle-begin-1767-20261205.md) · [공통 Begin](docs/elecpj-general-battle-login-front-1768-20261205.md) · [Session 준비](docs/elecpj-general-battle-session-prepare-1778-20261206.md) · [준비 API](docs/elecpj-netstorm-general-battle-start-1783-20261206.md) · [Ready](docs/elecpj-general-battle-ready-1785-20261206.md) · [메뉴 Start](docs/elecpj-general-battle-menu-start-1787-20261206.md)
          - [ ] EL-9e1c2c Native Fort 로그인 — 아래 실제 파일/수신/전투 섬 부모를 모두 연결한다(c3c4c 포함).
            - 완료: `EL-9e1c2c1` 자기 Fort(E1769)·`EL-9e1c2c2` 원격 Fort(c2a 수신 저장소 E1770·c2b 실제 파일/일반 Login E1771)·`EL-9e1c2c3` 전투 섬(c3a 참가자 E1772·c3b1 일반 중앙섬 E1773·c3b2 Surrounded E1774, CPP1448 reader 관문 교정 뒤 전체16사례)을 CPP 사례/전체 월드와 대조했다. 제품 Start caller는 c2d에서 닫았다. [자기 Fort](docs/elecpj-general-battle-local-fort-1769-20261205.md) · [원격 Fort](docs/elecpj-general-battle-remote-fort-1771-20261205.md) · [참가자 섬](docs/elecpj-general-battle-island-1772-20261206.md) · [Surrounded](docs/elecpj-general-battle-surrounded-central-1774-20261206.md)
            - [ ] EL-9e1c2c4 FortDescend/snapshot — 실제 Native caller와 전체 snapshot/파일 저장을 연결해 기존 c3c4c를 닫는다. 완료 기준: 실제 Native caller 경로의 FortDescend/전체 snapshot·파일 저장 관측이 CPP와 같다.
              - 완료: EL-9e1c2c4a 같은 Native Client 준비/전체 저장(E1775; prepareFortDescendSnapshot의 늦은 전체 저장 선택·같은 Gump/파일 owner, CPP15사례·실제 파일) · EL-9e1c2c4b 실제 입력 caller(EL-9e1c2c4b1 Native Join/선행 저장 입력 API E1776; `NativeJoinTestBattle`의 네 이름 관문/40BYTE 지역 생성/직접1bh·testBattleInput 선행 전체 저장, CPP25사례 · EL-9e1c2c4b2 제품 입력/메타 요청 E1856; JoinTestBattle·ViewMeta를 Guide/Gump 뒤 제품 장치에 등록하고 선행 저장·이름 거부·Source 선택·서버 안내/Descend까지 연결, 실제 State 부모·메타 장면 인계는 명시 오류로 남겨 c4c/EL-9d). [근거](docs/elecpj-native-fort-descend-snapshot-1775-20261206.md) · [Join](docs/elecpj-native-join-test-battle-1776-20261206.md) · [입력 caller](docs/elecpj-product-test-battle-input-1856-20261209.md)
              - [ ] EL-9e1c2c4c 제품 접속 인계 마감 — 일반 LAN Start 쪽 전체 저장·두 앱 인계는 E1849(한 프로세스 두 Client)에서 확인했고, 메타 진입의 전체 저장과 E1856 `dispatchNativeBattleStart`가 명시 오류로 남긴 실제 State 부모 인계를 EL-9d·EL-9e4에서 확인해 기존 c3c4c를 닫는다. 완료 기준: CPP가 선택하는 실제 저장 경로와 개발/배포 관측 기록. 일반 LAN의 State7 앞단 저장은 E1765 선행이며 FortDescend 입력을 임의 추가하지 않는다.
        - [ ] EL-9e1c3 LAN 전송 — 실제 Composite/TCP/UDP·State8/9/10과 상대 패킷/Native 수신을 같은 Session에 연결한다. 완료 기준: 실제 소켓/Current Player·시드/월드와 반납 대조.
          - 완료: EL-9e1c3a 비동기 접속 재시도(E1788; 두 Client의 게임 listener 부재/실패 뒤 State9→현재8 대기→OS 완료→State8/next9와 다음 TCP9/로그인10·재진입/반납 guard) · EL-9e1c3c 실제 두 World/Ready(E1842; 같은 두 Native Client의 전체 Login·Player·시드·월드·Ready·HUD·일반 패킷과 반납, 실제 개발/배포 두 창은 EL-9e4). [근거](docs/elecpj-lan-login-retry-1788-20261206.md) · [두 World·Ready](docs/elecpj-two-world-ready-1842-20261209.md)
          - [ ] EL-9e1c3b Native 로그인 지연 수신 — 14F/15행의 고정 등록과 현재 Session/Front·runtime pin을 연결한다. 완료 기준: 실제 소켓 지연 큐에서 원래 Native 진입값/metadata·현재 본문과 부분 실패/반납이 CPP와 같다.
            - 완료: `EL-9e1c3b1` 고정14F/15행·현재 Session API(E1789; E1790은 관측 소스 바이트 보존)·`EL-9e1c3b2` 장기 Client67h(b2a 메타 CS 옵션 E1791·b2b 공통87BYTE/현재 UI E1792·b2c HUD 부분 실패 반납 E1793). 제품 기본표 자동 활성화는 b3다. [b1](docs/elecpj-native-login-receivers-1789-20261206.md) · [b2b](docs/elecpj-client-meta-battle-options-1792-20261206.md) · [b2c](docs/elecpj-hud-recreate-failure-1793-20261206.md)
            - [ ] EL-9e1c3b3 실제 Front/기본표 활성화 — b1/b2의 같은 고정 F/metadata를 현재 전송의 기본표와 Front 대여에 연결한다. 완료 기준: 실제 TCP 지연 배송·이전 lease/World 반납 뒤 현재 본문과 전체 Login/예외 수명이 유지된다.
              - 완료: EL-9e1c3b3a 제품 기본표/Front 대여(E1794; 실제 공장 Native14F/67h와 같은 F 대여 장치, 2/69·32/64 보존). [근거](docs/elecpj-native-login-product-binding-1794-20261206.md)
              - [ ] EL-9e1c3b3b 실제 TCP 지연 배송/수명 — 실제 두 Client의 Login 패킷 F 배송·현재 Runtime pin, 이전 lease/World 반납 뒤 현재 본문과 예외 수명을 확인한다. 단독 Ready/직접 F 호출을 이 완료로 합산하지 않는다.
                - 완료: EL-9e1c3b3b1 원격 Fort/TCP27h 접두(E1795; 원본 `.player0`~`.player8` 확장자와 옛C:\NS 기본 BattleFortSpec 경로를 보호 사용자 namespace에 연결). [근거](docs/elecpj-tcp-remote-fort-prefix-1795-20261206.md)
                - [ ] EL-9e1c3b3b2 Native Gameplay26F/장기 송신 — 아래 수신과 최초 Native 송신/guard를 연결한 뒤 원래 지연 큐로 전체 TCP Login/두 Ready를 재시도한다.
                  - 완료: EL-9e1c3b3b2a 수신기/현재 Session(E1796; 26F/observer·불변 코드값 진입/현재 Runtime pin·동일 F 대여, CPP216행). [근거](docs/elecpj-native-gameplay-receivers-1796-20261206.md)
                  - [ ] EL-9e1c3b3b2b Native mutable 송신 — 실제 상대7Ah가4BYTE인 읽기전용 fallback 경계를 닫는다. 선행 API/Session 연결/제품 활성화를 나누며 지연/observer 검사는 유지한다. 상대7Ah·Login 선언 길이가 CPP 관찰기 길이임(E1841)과 두 World·Ready(E1842)는 확인했고, 남은 것은 아래 b3의 제품 장치 잔여다.
                    - 완료(E1797~E1847; 단위별 연결·검증은 [E1863](LEFT_JOBS.webpj.old.md#archive-webpj-20261209-through-wb04-e1863)·[E1828](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1828)·[E1824](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1824)·[E1819](LEFT_JOBS.webpj.old.md#archive-webpj-20261207-through-wb04-e1819)·[E1816](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1816) 보관본 7.4절과 2절 E1797~E1849 행의 단위 문서, 이 줄의 정리 전 상세는 [E1873 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261209-through-wb04-e1873)): `EL-9e1c3b3b2b1` 장기 storage API/장치(최초 장치·ProcessForm 머리/writer·Host 기본 owner·83VT 자산 삭제 E1797~E1819, 장기 Form 부모 E1820~E1823, 기본 Regular 87/87VT `EL-9e1c3b3b2b1b3c2c3` E1824~E1832, 현재 World 소비15종 `EL-9e1c3b3b2b1b3c2c4` E1833~E1834, private writer `EL-9e1c3b3b2b1b3c2d` E1835, Client 장기3장치 `EL-9e1c3b3b2b1c` E1836) · `EL-9e1c3b3b2b2` Native Session 결선(a~d, E1837) · `EL-9e1c3b3b2b3a` 제품 최초 설치(`EL-9e1c3b3b2b3a1`·`a2`, E1838·E1839·E1847) · `EL-9e1c3b3b2b3b` guard·실제7Ah(E1840·E1841) · Session·건설 위임(E1843~E1846). Patch1078 `Bind*Devices`는 제품 `tryInstallProductNativeClientDevices`(`netstorm.js`, LAN 제공 때)가, Runtime 대여15종은 `RawSurfaceWorld` `bindRuntime`이 호출한다(2026-12-09 grep).
                    - [ ] EL-9e1c3b3b2b3 제품 활성화/최초 guard — 첫 Factory/Host 앞에 실제 장기 장치를 설치하고 NativeGameplay의 UsesNativeTransmissionDevices 선행 계약을 연결한다. 원래 전체 TCP 초안으로 실제7Ah와 양쪽 Login/두 Ready의 후속 경계를 확인한다. 설치(3a)·guard/7Ah(3b)·두 Ready(c3c)는 위 완료 줄에 있고, 제품 장치의 남은 미이식 오류(`productNotWired`, 메시지는 ‘3b 후속’)와 Session 지역 guard만 남는다.
                      - [ ] EL-9e1c3b3b2b3c 할당 덤프·SID 소진 Tell — 제품 `allocationDiagnostics`는 빈 덤프와 `SID소진대화상자` 미이식 오류만 둔다(E1846 남김, 제품 Tell UI 없음). 완료 기준: CPP Patch1078의 실제 Pool 덤프와 BridgesKilled Tell 대화상자와 같은 출력/창 관측.
                      - [x] EL-9e1c3b3b2b3d 메뉴 SP 표시 — Native 보상을 실제 Client 예산 Gump 갱신에 연결하고 LAN 건설 때 양쪽 소유자 SP와 호스트 HUD를 확인했다(E1995; [근거](docs/elecpj-lan-construction-1995-20261212.md)).
                      - [x] EL-9e1c3b3b2b3e Session 지역 수신기 guard — 건설 소유자 선행 guard(E1969)와 Carrier 고정 F 대여·guard(E1975)를 구현하고 Native 거절/통과와 typed 경로를 확인했다([근거](docs/webpj-native-carrier-session-lease-1975-20261212.md)).
    - [ ] EL-9e2 진행 상태 저장 — `SavedStateFiles`·`SavedStateFileWrite`·`RawSavedStateWrite`(읽기 `SavedStateFileRead`·`RawSavedStateRead`는 port). 완료 기준: 전투 중 저장 파일 바이트와 결과별 삭제/보존이 cpppj와 같다.
      - 완료: EL-9e2a 원문 writer·Session 진단(E1780; `RawSavedStateWrite`의 현재 전역·976BYTE 개별 쓰기/부분 실패·실제 SP 진단을 General Front 타이머에 연결, CPP32사례, OS File 쓰기 없음) · EL-9e2b 고정 사용자 File writer(E1781; 같은 이름 고리·사용자 Saves/!state.dat·엄격한 IPC/preload·현재 File 대여, 실제 디스크 전체/부분 실패/권한 차단, FileWrite 선택 observation/guard·checkpoint 거래는 c/3에 남아 두 대응표 행은 partial). [e2a](docs/elecpj-general-battle-reconnect-write-1780-20261206.md) · [e2b](docs/elecpj-saved-state-file-write-1781-20261206.md)
      - [ ] EL-9e2c 제품 저장 마감 — 같은 writer를 전투 주기·서버 장애/복구·checkpoint 관찰/메타데이터와 제품 부모에 연결한다. 완료 기준: 실제 전투 파일 바이트·실패별 삭제/보존/재개와 두 앱 관측이다.
        - 완료: EL-9e2c1 전투 주기 저장(E1857; E1780 writer·E1781 사용자 File을 Kernel 뒤/시간 안내 앞 10초 예약으로 제품 프레임에 연결) · EL-9e2c2 선택 관찰/guard(E1858; guard 취소·관찰 보고서·976B 규칙을 실제 파일로 대조) · EL-9e2c3a 서버 장애 저장(E1859; flags 정리와 실제 Login 재접속 저장). [주기](docs/elecpj-battle-reconnect-save-cycle-1857-20261209.md) · [관찰/guard](docs/elecpj-saved-state-observation-guard-1858-20261209.md) · [서버 장애](docs/elecpj-battle-server-failure-save-1859-20261209.md)
        - [ ] EL-9e2c3 서버 장애 저장·checkpoint 거래 — a는 위, b~d는 아래 완료 줄(E1868~E1870, 주입 공장 경로)에 있다. 출하 거래 활성화는 EL-9e3c1e(E1888~E1890)·세션 반납은 d(E1887)에서 끝났고 두 앱 관측(EL-9e3c2)만 남아 그 단위와 함께 닫는다. 완료 기준: 장애/복구 거래의 파일별 결과·재개와 두 앱 관측.
          - 완료: EL-9e2c3b Client 복구 owner(E1868; `ProductLanRecoveryOwner` 지연 생성·반납·진단 6/6) · EL-9e2c3c 저장 hooks(E1869; Login `reconnectFile`→`LanRecovery().NewSession()` hooks, pending→완료 게시·실패 보존 2/2) · EL-9e2c3d 삭제 거래(E1870; `SavedStateFiles` 삭제·Reset All과 `deleteLanRecoveryCheckpoint` 묶음 5/5, EL-8b3a2c2와 함께). [owner](docs/elecpj-lan-recovery-owner-1868-20261209.md) · [hooks](docs/elecpj-battle-reconnect-save-hooks-1869-20261209.md) · [삭제 거래](docs/elecpj-saved-state-delete-transaction-1870-20261209.md)
    - [ ] EL-9e3 재접속·LAN 복구 — a·b는 아래 완료 줄에 있고 c(제품 배선·실제 두 창, Yes 복귀 EL-8b3a2b2c 포함)가 남았다. c2 복구 기록 정리는 E1870에서 EL-8b3a2c2로 끝났다.
      - 완료: EL-9e3a 복구 자료/저장소(E1860 캡슐 NSLCAP01/v1·E1861 저장소 파일 거래·E1862 세션 묶음 `LanRecoverySession`·E1863 읽기 판정 `ClientLanRecovery`와 6개 언어 실패 안내; C++ 교차 실행은 EL-9g2c) · EL-9e3b 재접속 결정/인계(EL-9e3b1 `RawBattleReconnect` 이식 E1871 15/15·todo→port · EL-9e3b2 시작 읽기 `ClientLanRecovery.readSaved`·`ModRecoveryFailed` 안내 E1872 11/11 · EL-9e3b3 Prepared 캡슐/routes 요청·`next[31]` 해석·cold 거절 E1873 6/6, `UberReconnect.inc` todo→partial). 제품 결선은 E1868~E1873의 주입 공장 경로였고 출하 활성화는 EL-9e3c1e(E1888~E1890)에서 끝났다. [캡슐](docs/elecpj-mod-lan-recovery-capsule-1860-20261209.md) · [읽기 판정](docs/elecpj-client-lan-recovery-1863-20261209.md) · [b1](docs/elecpj-battle-reconnect-logic-1871-20261209.md) · [b2](docs/elecpj-startup-recovery-read-1872-20261209.md) · [b3](docs/elecpj-battle-reconnect-request-1873-20261209.md)
      - [ ] EL-9e3c 재접속 UI/인계 — `UberReconnect.inc` LAN 분기(웹 단독 연결 감시는 기존 port, Electron `[web-split]` 행). 완료 기준: 실제 개발/배포에서 끊김→재접속·상태 복구와 Yes 복귀 caller 연결 기록.
        - [ ] EL-9e3c1 제품 배선 — `UberReconnect.inc` LAN 분기를 제품 입력/Poll 경계(연결 감시 `PollConnectionHealth` 포함)에 잇고 Electron 대응표 행을 판정한다. 완료 기준: 한 프로세스 두 Client의 끊김→재접속·상태 복구 검사(아래 a~i, i가 최종 검사).
          - <a id="el-9e3c1-progress"></a>진행: a~h를 E1874·E1885~E1900에서 닫았다(아래 완료 줄). 2026-12-09 중단 때의 감시 조립(커밋 `322d1a9c6`)은 이제 제품에서 호출한다 — `requestLanBattleReconnect`는 일반 입력(`elecpj/src/editor/netstorm-editor-state.js:187`, E1897~E1898), `pollLanBattleReconnect`는 입력 뒤 프레임(`webpj/www/netstorm.js:4737`의 `battle.pollConnectionHealth` → 같은 editor-state `:233`, E1900)이다(2026-12-11 grep). 남은 세부는 i이고 실제 창 검사는 EL-9e3c2다.
          - 완료: EL-9e3c1a State15 인수(E1874; 웹 Login `takeServer`·Session `takeServerForState`·제품 `clearStatus`) · b 원격 요청 게시(E1885) · c 거절 Tell(E1886) · d 세션 반납(E1887; CPP `RetireRecovery`(`RawCampaignSession.cpp:6451`)→`services.recoverySession`, 독립 메타 World는 EL-9d 때 같은 계약) · e 출하 복구 장치(e1 메인 서비스 E1888·e2 제한 IPC/렌더러 대리·Native reader E1889·e3 Reset All 반납·잠금 E1890) · f 복구 캡처(f1 IPC E1891·f2 `setCapture`(CPP `UberLan.inc:111`) E1892·f3 LAN MOD 실행/종료 수명 E1893~E1896) · g 일반 입력 StateReconnect·ForceServerDeath(CPP `UberGump.cpp:1752`의 `RequestBattleReconnect`; g1 E1897·g2a 시작 질문 Yes 큐 E1898·g2b `LeaveBattle,1`의 `FinalizeBattleLeave`(`RawCampaignSession.cpp:4218`)·`!mission_` 인수 제외 E1899) · h 입력 뒤 감시 Poll(E1900; CPP `ClientMain.cpp:635`, 로그인 타이머 1회). [a](docs/elecpj-state15-session-takeover-1874-20261209.md) · [d](docs/elecpj-recovery-retire-1887-20261211.md) · [e3](docs/elecpj-recovery-reset-1890-20261211.md) · [f3](docs/elecpj-mod-final-shutdown-1896-20261211.md) · [g](docs/elecpj-leave-finalize-1899-20261211.md) · [h](docs/elecpj-health-frame-1900-20261211.md)
          - [ ] EL-9e3c1i 두 Client 검증·대응표 — 한 프로세스 두 제품 Client의 실제 끊김→인수/원격 재접속→상태 복구를 주입 관찰 장치 없이 확인하고 Electron 대응표 `UberReconnect.inc` 행(elec 칸의 `netstorm-lan-reconnect.js` 등은 E1885~E1886에서 등록, status partial 유지)을 판정한다. 완료 기준: 상위 완료 기준과 행 판정 기록.
            - 완료: i1 OS 서버 인수 대기(E1901; listener 완료 뒤 내부9/63h·State16, 미완료 작업 수명 보호) · i2 63h 수신 복원(E1902; CPP CleanupReconnectClients의 환불·count·삭제와 결과17/18, 전투14/Ready). [i1](docs/elecpj-recovery-os-order-1901-20261211.md) · [i2](docs/elecpj-reconnect-receive-1902-20261211.md)
            - [ ] i3 원격 복원·대응표 — 실제 세 Client의 호스트 끊김→선출 인수/원격 재입장→상태 복원과 MOD 고정 사본/불일치 경계, UberReconnect 행을 판정한다.
              - [ ] i3a 실제 세 Client의 일반 재접속 — 호스트 끊김 뒤 한 Client의 실제 선출 인수와 다른 Client의 원격 요청/새 World 입장, Native Ready/전투14·공유 객체/SP/seed·포트/수명 반납을 확인한다.
                - 완료: i3a1 장기 시간 수신기(E1903; 5번 수신기의 TCP 지연 큐 미결선을 CPP dataOwner/고정0x004c1f60·등록 baseline으로 교정). [근거](docs/elecpj-clock-receiver-1903-20261211.md)
                - [ ] i3a2 초기 Begin의 건설 수신기 — 5번 수정 뒤 실제3fh의 미결선 오류를 확인했다. ClientConstructionGlobals와 NativeConstruction/Carrier 수신기·Session guard(EL-9e1c3b3b2b3e)를 연결해 실제 초기 전투 완료를 진행한다.
                  - 완료: i3a2a Native 건설8F(E1904; 일반 LAN·Login 없는 Fort의8F 대여와3fh 받침9개 실물 왕복, Electron 분할 행 port). [근거](docs/elecpj-native-construction-1904-20261211.md)
                  - [ ] i3a2b ClientConstructionGlobals·Native 경로 — 장기 상태/backing/장치/Runtime·Native core/현재 Player 조회와 World 없는 본체를 연결한다. Session/ClientServices의 같은 owner 선행 거절/통과 guard는 이 실제 owner가 준비된 뒤 활성화한다. e3e 완료 기준을 함께 따른다.
                    - 완료: i3a2b1 장기 저장소 뷰(E1905; Native Source 배치 자산·13부품 Core/저장소 직접 Runtime, 제품 현재 Player 전송 버퍼 공유 교정). [근거](docs/elecpj-native-construction-storage-1905-20261211.md)
                    - [ ] i3a2b2 현재 Player·Native 본체 — 비용 처리/PlayerBounds의 현재 조회와 선택 record 보존, 간헐천 deferred 경로·World 없는 실제 본체를 연결한다. 아래 a·b로 나눴다(2026-12-11 정리).
                      - [x] i3a2b2a 현재 Player 선택·Bounds 기록(E1925~E1926) — 비용 처리와 Bounds의 현재 조회·선택 record 보존을 CPP와 맞췄다. Native 본체 결선은 b2b에 남는다.
                        - [x] i3a2b2a1 건설 비용 현재 Player(E1925) — 진입 때 현재 base를 고르고 SP 효과 뒤 같은 기록을 유지한다([검증](docs/webpj-construction-current-player-1925-20261211.md)). Native 본체 결선은 b2b에 남는다.
                        - [x] i3a2b2a2 Bounds 현재 Player·선택 기록(E1926) — CPP `RawPlayerGeyserBounds`의 deferred 조회/BoundsRecord, 진단 뒤 선택 기록과 원본439행·typed·현재 base 교체를 확인했다([검증](docs/webpj-geyser-current-player-1926-20261211.md)).
                      - [x] i3a2b2b World 없는 Native 본체 — CPP `ClientConstructionGlobals::Body`·`BindBacking`처럼 장기 본체를 구성한다. 완료 기준: World 반납 뒤 같은 장기 본체의 건설 확정/배치 통지가 CPP와 같다.
                        - [x] i3a2b2b1 Runtime 현재 Player 지연 결선(E1927) — 비용·Bounds·간헐천의 현재 조회와 선택 레코드를 연결하고 기존 typed 경로를 검증했다([근거](docs/webpj-construction-runtime-players-1927-20261211.md)).
                        - [x] i3a2b2b2 World 없는 장기 본체 — 실제 Native 저장소와 동일 본체를 World/Player 없이 만들고 World 반납 뒤 실제 확정·배치 통지를 CPP와 비교한다. 제품 전역/장치 및 Session guard는 b3에서 연결한다.
                          - [x] i3a2b2b2a Native 바인딩 실물(E1928) — World·Player 전 같은 본체 구성과 반납 뒤 실제 받침9개·통지를 확인했다([근거](docs/webpj-native-construction-no-world-1928-20261211.md)).
                          - [x] i3a2b2b2b 장기 소유자 — CPP `ClientConstructionGlobals::Body`·`BindBacking`의 동일 실제 Player/SP/옵션 소유자 검증과 본체 단일 생성·재사용을 구현하고 World 반납 뒤 같은 본체를 확인한다.
                            - [x] i3a2b2b2b1 backing(E1929) — 동일 실제 Player/SP/옵션 결합·재결합 검사와 미할당·난수 불변을 검증했다([근거](docs/webpj-construction-backing-1929-20261211.md)). 제품에는 아직 연결하지 않았다.
                            - [x] i3a2b2b2b2 장기 본체(E1930) — 동일 backing의 본체를 한 번 생성·재사용하고 World 반납 뒤 확정·통지를 확인했다([근거](docs/webpj-construction-body-owner-1930-20261211.md)). 장기 전역·장치/제품은 b3에 남는다.
                    - [ ] i3a2b3 장기 전역·장치·제품 결선 — CPP ClientConstructionGlobals의 backing/장치·약한 Runtime·배치/무작위/보상/영역/승천을 같은 owner에 연결하고 선행 Session/Services guard를 활성화한다. 아래 a·b로 나눴다(2026-12-11 정리).
                      - [ ] i3a2b3a 장기 전역·장치 — CPP `ClientConstructionGlobals::Bind`·`BindDevices`/`ReleaseDevices`·`BindRuntime`(약한 Runtime)과 배치/무작위/보상/영역/승천 상태를 같은 owner에 연결한다. 완료 기준: 결합 전 거절·장치 반납 뒤 재선택 거부·Runtime 만료 관측이 CPP와 같다.
                        - [x] i3a2b3a1 Client 장치(E1931) — 실제 Native 저장소의 필수 장치를 결합·교체·반납하고 본체의 현재 선택 및 반납 오류를 검사했다([근거](docs/webpj-construction-devices-1931-20261211.md)).
                        - [x] i3a2b3a2 장기 전역 — `Bind`의 실제 저장소·게임 공유 상태와 현재 참조를 결합한다.
                          - [x] i3a2b3a2a 건설 TYPE 전역(E1932) — GameAux의 원본 두 TYPE과 보호 PE·수명을 확인했다([근거](docs/webpj-construction-type-globals-1932-20261211.md)).
                          - [x] i3a2b3a2b 장기 건설 상태 — 저장소·게임 전역의 현재 참조와 패턴 TYPE 소비자를 연결한다.
                            - [x] i3a2b3a2b1 요청·정리 현재 전역(E1933) — 원본 효과 뒤 현재 패턴/마스크/TYPE 선택을 검증했다([근거](docs/webpj-construction-current-globals-1933-20261211.md)).
                            - [x] i3a2b3a2b2 실제 owner 결선 — 같은 Native 저장소·게임의 장기 전역을 요청·정리·확정·배치·간헐천 상태에 연결한다.
                              - [x] i3a2b3a2b2a 패턴·요청 전역(E1934) — 실제 owner의 현재 패턴8TYPE, 요청 전역과 정리 다리 TYPE을 결합했다([근거](docs/webpj-construction-pattern-binding-1934-20261211.md)).
                              - [x] i3a2b3a2b2b 나머지 상태 — 권한·서버·배치/통지·간헐천·진단과 기록기·Bounds 등 같은 장기 전역을 결합한다.
                                - [x] i3a2b3a2b2b1 공유 전역·Canon 진단(E1935) — 같은 권한/타입/이력/간헐천 및 실제 진단을 연결하고 checking 형식 오류를 수정했다([근거](docs/webpj-construction-global-binding-1935-20261211.md)).
                                - [x] i3a2b3a2b2b2 기록기·Bounds — 실제 기록기 owner 및 게임 옵션·물리의 현재 Bounds 전역을 같은 장기 본체에 결합한다.
                                  - [x] i3a2b3a2b2b2a 장기 Bounds(E1936) — 실제 옵션·모드·미션·TYPE·방향표를 장기 본체에 연결했다([근거](docs/webpj-construction-bounds-owner-1936-20261211.md)).
                                  - [x] i3a2b3a2b2b2b 기록기(E1937) — 실제 Client 기록기 playing/현재 weak context를 건설 본체에 연결하고 확정·첫 SID/반납 오류를 확인했다([근거](docs/webpj-construction-replay-owner-1937-20261211.md)).
                        - [ ] i3a2b3a3 Runtime 대여 — 실제 현재 Session 효과의 약한 결합·선택 중 pin·반납/재결합을 연결한다.
                          - [x] i3a2b3a3a 대여 경계(E1938) — 약한 등록·선택 pin·반납·재결합을 독립 검증했다([근거](docs/webpj-construction-runtime-lease-1938-20261211.md)).
                          - [ ] i3a2b3a3b 본체 효과 — 실제 장기 건설 본체의 Session 효과와 대여를 연결하고 선택·pin/반납을 CPP와 대조한다.
                            - [x] i3a2b3a3b1 본체 전달(E1939) — 단독 장기 본체의 효과 선택과 pin/반납·실제 저장소 가상 소유자 처리를 검증했다([근거](docs/webpj-construction-runtime-body-1939-20261211.md)).
                            - [ ] i3a2b3a3b2 실제 Session — 실제 Session 효과를 등록하고 전체 Runtime pin·반납·교체를 제품 owner와 연결해 검증한다.
                              - [x] i3a2b3a3b2a 실제 Session 명시 대여(E1940) — 실제 Native Client Session의 효과·pin과 종료/State 반납을 검증했다([근거](docs/webpj-construction-session-runtime-1940-20261211.md)).
                              - [x] i3a2b3a3b2b 제품 자동 대여 — 실제 장기 owner 설치·반납과 선행 guard를 연결했다(E1957~E1969).
                                - [x] i3a2b3a3b2b1 제품 건설 Client 장치 팩토리(E1957; [근거](docs/webpj-construction-product-devices-1957-20261212.md)).
                                - [x] i3a2b3a3b2b2 제품 초기화에서 같은 장기 owner와 저장소 소비 장치를 설치하고 Client 종료 때 반납한다(E1958~E1965).
                                  - [x] i3a2b3a3b2b2a 같은 장기 owner와 Client 장치를 준비하고 종료 때 반납한다(E1958; [근거](docs/webpj-construction-product-owner-1958-20261212.md)).
                                  - [x] i3a2b3a3b2b2b 저장소의 신전·영역·보상·보충 소비를 같은 장기 owner로 연결했다(E1959~E1965).
                                    - [x] i3a2b3a3b2b2b1 너겟 보충은 모드 관문 뒤 현재 장기 Bounds getter를 선택한다(E1959; [근거](docs/webpj-nugget-replenish-current-bounds-1959-20261212.md)).
                                    - [x] i3a2b3a3b2b2b2 장기 owner에서 현재 권한·모드·범위와 무작위 배치로 너겟 보충을 수행한다(E1960; [근거](docs/webpj-construction-nugget-replenish-1960-20261212.md)).
                                    - [x] i3a2b3a3b2b2b3 제품 저장소의 신전·영역·보상·보충 소비를 같은 장기 owner로 전환했다(E1961~E1965).
                                      - [x] i3a2b3a3b2b2b3a 제품 Session의 같은 장기 상태 공유와 owner 일치 검사(E1961; [근거](docs/webpj-construction-session-shared-state-1961-20261212.md)).
                                      - [x] i3a2b3a3b2b2b3b 저장소 신전·영역·보상·보충 콜백을 장기 owner로 전환했다(E1962~E1965).
                                        - [x] i3a2b3a3b2b2b3b1 제품 Native Session의 섬·소유권 본체를 같은 장기 owner로 연결한다(E1962; [근거](docs/webpj-construction-session-ownership-1962-20261212.md)).
                                        - [x] i3a2b3a3b2b2b3b2 제품 저장소의 신전·영역·보상·보충 소비 콜백을 전환했다(E1963~E1965).
                                          - [x] i3a2b3a3b2b2b3b2a 제품 저장소 신전·영역 콜백을 같은 장기 owner로 전환한다(E1963; [근거](docs/webpj-product-vortex-devices-1963-20261212.md)).
                                          - [x] i3a2b3a3b2b2b3b2b 제품 저장소 보상·보충 콜백을 같은 장기 owner로 전환했다(E1964~E1965).
                                            - [x] i3a2b3a3b2b2b3b2b1 제품 Session의 보상 본체와 Buried 후처리를 같은 장기 저장소에 연결한다(E1964; [근거](docs/webpj-construction-session-gems-1964-20261212.md)).
                                            - [x] i3a2b3a3b2b2b3b2b2 제품 보상·보충 콜백을 같은 장기 owner로 전환한다(E1965; [근거](docs/webpj-product-reward-replenish-1965-20261212.md)).
                                - [x] i3a2b3a3b2b3 실제 Session 자동 대여·교체·반납과 선행 guard를 연결했다(E1966~E1969).
                                  - [x] i3a2b3a3b2b3a 실제 Session이 장기 상태·본체를 공유하고 Runtime을 자동 대여·반납한다(E1966; [근거](docs/webpj-construction-session-auto-1966-20261212.md)).
                                  - [x] i3a2b3a3b2b3b 장기 Canon 진단의 현재 조회 및 실제 후속 Session 교체를 검증한다(E1967~E1968).
                                    - [x] i3a2b3a3b2b3b1 장기 Canon 소비자가 교체된 현재 진단 장치를 읽는다(E1967; [근거](docs/webpj-construction-current-diagnostics-1967-20261212.md)).
                                    - [x] i3a2b3a3b2b3b2 실제 후속 Session에서 같은 본체를 다시 대여하고 반납한다(E1968; [근거](docs/webpj-construction-session-reuse-1968-20261212.md)).
                                  - [x] i3a2b3a3b2b3c 제품 선행 guard와 같은 기록기 전달을 검증한다(E1969; [근거](docs/webpj-construction-native-guard-1969-20261212.md)).
                        - [x] i3a2b3a4 장기 배치/무작위/보상/영역/승천 본체·저장소와 Session 소비를 연결했다(E1941~E1971).
                          - [x] i3a2b3a4d Native Session의 게임 배치·보충이 같은 장기 본체를 사용하고 typed 경로를 유지한다(E1970~E1971).
                            - [x] i3a2b3a4d1 게임 배치 상태·기준점·추가 목록·판정기 및 현재 진단을 같은 장기 owner에 연결한다(E1970; [근거](docs/webpj-construction-session-placement-1970-20261212.md)).
                            - [x] i3a2b3a4d2 Session 너겟 보충과 무작위 배치의 실제 호출을 장기 본체로 전환한다(E1971; [근거](docs/webpj-construction-session-replenish-1971-20261212.md)).
                          - [x] i3a2b3a4a 장기 배치 소유권 — 상태·기준점·목록·전체 판정기 생성과 World 반납 뒤 유지(E1941, [근거](docs/webpj-construction-placement-owner-1941-20261211.md)).
                          - [x] i3a2b3a4b 현재 Player·동맹·섬 기록을 공급하는 전체 MayPlace 호출과 건설 본체 요청 연결(E1942, [근거](docs/webpj-construction-placement-request-1942-20261211.md)).
                          - [x] i3a2b3a4c 장기 무작위·보상·영역·승천 상태와 실제 장치 소비 경로를 CPP와 대조했다(E1943~E1956).
                            - [x] i3a2b3a4c1 난수·단일 배치·후처리·보상 전역의 장기 owner 결합(E1943, [근거](docs/webpj-construction-random-owner-1943-20261211.md)).
                            - [x] i3a2b3a4c2 실제 단일 난수·너겟 배치의 Factory/HP/지역/가상 효과와 장기 MayPlace 결선(E1944~E1945).
                              - [x] i3a2b3a4c2a 단일 난수 배치(E1944, [근거](docs/webpj-construction-random-single-1944-20261211.md)).
                              - [x] i3a2b3a4c2b 너겟 반복 부모·현재 시각/PlayerBounds와 단일 배치 결선(E1945; [근거](docs/webpj-construction-battle-nuggets-1945-20261211.md)).
                            - [x] i3a2b3a4c3 장기 보상·영역·신전 상승 상태와 실제 장치 소비 경로를 연결했다(E1946~E1956).
                              - [x] i3a2b3a4c3a 장기 보상 본체와 현재 장치(E1946, [근거](docs/webpj-construction-gem-owner-1946-20261211.md)).
                              - [x] i3a2b3a4c3b 실제 보상 공개·삭제 경로를 같은 장기 저장소에서 확인(E1947; [근거](docs/webpj-construction-gem-reveal-1947-20261211.md)).
                              - [x] i3a2b3a4c3c 장기 영역·신전 상승 상태와 실제 장치를 연결했다(E1948~E1956).
                                - [x] i3a2b3a4c3c1 redraw·지역 전역·섬 실행기(E1948; [근거](docs/webpj-construction-island-owner-1948-20261211.md)).
                                - [x] i3a2b3a4c3c2 실제 영역 getter·도장·투표를 같은 물리에 연결(E1949~E1950).
                                  - [x] i3a2b3a4c3c2a 현재 표면의 지역 번호 getter(E1949; [근거](docs/webpj-construction-island-number-1949-20261211.md)).
                                  - [x] i3a2b3a4c3c2b 같은 장기 목록·상태·난수와 실제 도장·투표 연결(E1950; [근거](docs/webpj-construction-region-vote-1950-20261211.md)).
                                - [x] i3a2b3a4c3c3 신전 소유자·삭제 전처리·상승을 같은 실제 섬/영역/난수와 연결했다(E1951~E1956).
                                  - [x] i3a2b3a4c3c3a 신전 Owner의 현재 Player getter(E1951; [근거](docs/webpj-vortex-current-player-1951-20261211.md)).
                                  - [x] i3a2b3a4c3c3b 장기 신전 Owner의 실제 섬·영역·생산·진단 연결(E1952; [근거](docs/webpj-construction-vortex-owner-1952-20261211.md)).
                                  - [x] i3a2b3a4c3c3c 신전 삭제 전처리와 상승을 같은 장기 저장소에 연결했다(E1953~E1956).
                                    - [x] i3a2b3a4c3c3c1 삭제 전처리의 현재 Player getter(E1953; [근거](docs/webpj-vortex-pre-current-player-1953-20261211.md)).
                                    - [x] i3a2b3a4c3c3c2 장기 삭제 전처리의 섬·영역·Damageable·생산을 연결했다(E1954; [근거](docs/webpj-construction-vortex-pre-1954-20261211.md)).
                                    - [x] i3a2b3a4c3c3c3 같은 장기 섬·난수·가상 삭제를 쓰는 신전 상승과 저장소 소비 장치를 연결했다(E1955~E1956).
                                      - [x] i3a2b3a4c3c3c3a 장기 신전 상승 본체의 섬·난수·가상 삭제 연결(E1955; [근거](docs/webpj-construction-vortex-ascend-1955-20261212.md)).
                                      - [x] i3a2b3a4c3c3c3b 실제 Vortex 소비 장치와 저장소를 연결하고 World 대여·반납 경계를 확인했다(E1956; [근거](docs/webpj-construction-vortex-devices-1956-20261212.md)).
                      - [x] i3a2b3b 제품 선행 guard 활성화 — Session/ClientServices 건설 bind의 같은 owner·기록기 선행 거절/통과와 typed 경로를 검증했다(E1969; [근거](docs/webpj-construction-native-guard-1969-20261212.md)). EL-9e1c3b3b2b3e의 Carrier 갈래도 E1975에서 완료했다.
                  - [x] i3a2c Native Carrier15F — 같은 현재 Runtime·고정 진입·observer/metadata·제품 공장/Session 대여와 typed 보존을 확인했다(E1972~E1975).
                    - [x] i3a2c1 원본15행 고정 F·관찰기·metadata·현재 Runtime pin과 대여 관문을 구현한다(E1972; [근거](docs/elecpj-native-carrier-receivers-1972-20261212.md)).
                    - [x] i3a2c2 실제 Session의 15개 고정 진입 본문을 연결하고 typed 행동을 보존한다(E1973; [근거](docs/webpj-native-carrier-session-body-1973-20261212.md)).
                    - [x] i3a2c3 제품 공장의 Native 설치·Session 대여·guard와 실제 배송을 검증했다(E1974~E1975).
                      - [x] i3a2c3a 제품 LAN·Fort 공장이 Carrier15F를 설치하고 같은 전송의 대여 입구를 제공한다(E1974; [근거](docs/elecpj-native-carrier-factories-1974-20261212.md)).
                      - [x] i3a2c3b Session이 Native F를 원래 순서로 대여하고 guard·실제 배송·반납을 검증한다(E1975; [근거](docs/webpj-native-carrier-session-lease-1975-20261212.md)).
                  - [ ] i3a2d 초기 배치 실물 — 현재 TYPE/옵션·유효 Fort와 실제 Begin 종료 뒤 수신 잔량/공유 전투 객체를 검증한다. E1904의 풀 총수 차이/TYPE122 건수0은 원인 미확정으로 보존하며 CPP와 대조한다.
                    - [x] i3a2d1 유효 Fort가 안정된 두 Native Client의 초기 3F·현재 간헐천·서버 SID TYPE/소유자/좌표·양끝 지연 FIFO를 확인한다(E1976; [근거](docs/elecpj-native-begin-two-clients-1976-20261212.md)).
                    - [ ] i3a2d2 동일 조건 CPP 전체 관측과 세 Client의 기존 풀 총수 차이를 대조한다. 로컬 장식·시간차와 실제 공유 객체를 근거 없이 합치지 않는다.
                      - [x] i3a2d2a 세 Client 초기 풀 전체 관측 — 독립 두 실행의 실제 50BYTE 슬롯과 영역별 차이를 보존했다(E2005; [근거](docs/elecpj-three-client-initial-pools-2005-20261212.md)).
                      - [ ] i3a2d2b 같은 조건의 CPP 전체 장면·생성 순서와 위 차이의 원인을 비교한다.
                        - [x] i3a2d2b1 서버 +4 링크 대상의 C++ 버킷 계산 — 두 관측의 14행을 실제 C++ 본문·JS와 비교했다(E2006; [근거](docs/elecpj-three-client-hash-links-2006-20261212.md)).
                        - [ ] i3a2d2b2 전체 해시 체인·종속 목록과 예측 지형 생성 순서를 같은 조건의 CPP 전체 장면에 대조한다.
                          - [x] i3a2d2b2a 서버 종속 머리 차이의 실제 ProcessForm·Kernel 내용 관측(E2007; [근거](docs/elecpj-three-client-process-2007-20261212.md)).
                          - [x] i3a2d2b2b1 종속 Regular의 실제 부착 시각과 당시 게임 시계를 두 세 Client 관측에서 확인한다(E2008; [근거](docs/elecpj-three-client-clock-2008-20261212.md)).
                          - [x] i3a2d2b2b2 관측한 30건의 부착 시각·이벤트를 같은 입력의 실제 CPP Host와 대조한다(E2009; [근거](docs/elecpj-three-client-clock-cpp-2009-20261212.md)).
                          - [ ] i3a2d2b2b3 종속 프로세스 전체 체인과 예측 지형 생성 순서를 같은 조건의 CPP 전체 장면에 대조하고 Client별 시계 차이의 원인과 영향을 확인한다.
                            - [x] i3a2d2b2b3a 전체 종속 원자료 — 여섯 실제 풀의 49머리·61자식·55프로세스를 검증하고 원래 바이트·순서를 보존했다(E2030; [근거](docs/elecpj-three-client-full-chains-2030-20261212.md)).
                            - [x] i3a2d2b2b3b 원래 종속 목록의 실제 C++ 순회 — 여섯 풀의 294머리·자식 SID/TYPE 순서가 일치했다(E2031; [근거](docs/elecpj-three-client-chains-cpp-2031-20261212.md)). 후속 삭제 효과나 전체 장면은 이 비교에 포함되지 않는다.
                            - [ ] i3a2d2b2b3c 예측 지형 생성 순서·Client별 시계 원인과 영향을 같은 조건의 C++ 전체 장면과 대조한다.
                              - [x] i3a2d2b2b3c1 부착 프레임과 실제 시간 표본 — 두 실제 세 Client의 306개 부착이 각 고정 프레임과 같고 표본 수신 전임을 확인했다(E2032; [근거](docs/elecpj-three-client-clock-trace-2032-20261212.md)). 전체 장면·장기 영향 판정은 남는다.
                              - [x] i3a2d2b2b3c2 최초 지형 캐시 관측 — 여섯 Client의 실제 CRT 생성 전후·99캐시와 예측 프레임 차이를 보존했다(E2033; [근거](docs/elecpj-three-client-terrain-init-2033-20261212.md)). 같은 입력 C++와 생성 순서는 남는다.
                              - [ ] i3a2d2b2b3c3 관측한 CRT 상태·캐시를 실제 C++ `RawTerrainStamp`와 대조하고 나머지 예측 프레임 차이를 추적한다.
                                - [x] i3a2d2b2b3c3a 실제 여섯 CRT 입력의 C++ 99캐시·종료 상태 대조(E2034; [근거](docs/elecpj-three-client-terrain-cpp-2034-20261212.md)). 합성 지도이므로 실제 프레임·전체 장면은 남는다.
                                - [ ] i3a2d2b2b3c3b 실제 CRT 재시드 호출과 남은 예측 프레임 차이를 추적한다.
                                  - [x] i3a2d2b2b3c3b1 실제 Fort 재시드·두 게임 난수 호출과 최초 캐시의 연결(E2035; [근거](docs/elecpj-three-client-terrain-reseed-2035-20261212.md)).
                                  - [ ] i3a2d2b2b3c3b2 같은 실제 입력을 C++ 재시드·난수와 대조하고 같은 캐시에서도 남는 프레임 차이를 추적한다.
                                    - [x] i3a2d2b2b3c3b2a 여섯 실제 시드·두 난수 호출·99캐시의 C++ 대조(E2036; [근거](docs/elecpj-three-client-reseed-cpp-2036-20261212.md)). 전체 Fort/맵 생성은 포함하지 않는다.
                                    - [ ] i3a2d2b2b3c3b2b 같은 캐시에서도 남는 예측 프레임 차이의 생성 입력·순서를 추적한다.
                                      - [x] i3a2d2b2b3c3b2b1 최초 생성기 호출·시점 관측(E2038; [근거](docs/elecpj-three-client-first-terrain-2038-20261212.md)). 메인 메뉴 phase3의 인스턴스이며 전투 지형 전체는 아니다.
                                      - [x] i3a2d2b2b3c3b2b2 전투 생성기의 실제 호출·난수 상태(E2039; [근거](docs/elecpj-three-client-battle-terrain-2039-20261212.md)). 같은 캐시 쌍의 한 영역에서 첫 난수 상태가 한 LCG 단계 차이 남을 관측했다.
                                      - [ ] i3a2d2b2b3c3b2b3 영역 사이 실제 난수 호출·재설정과 C++ 전체 장면을 대조한다.
                                        - [x] i3a2d2b2b3c3b2b3a 두 실행의 자기 Fort 덱 열기 난수 호출 위치와 섬 프레임 차이를 확인했다(E2041; [근거](docs/elecpj-three-client-terrain-interval-2041-20261212.md)). 긴 구간 초과 기록과 C++ 전체 순서는 남는다.
                                        - [ ] i3a2d2b2b3c3b2b3b 실제 덱 입력·호출 순서를 같은 조건의 C++ 전체 장면과 대조한다.
                                          - [x] i3a2d2b2b3c3b2b3b1 관측된 네 난수 입력의 C++ Deck Open 본문 대조(E2042; [근거](docs/elecpj-three-deck-open-cpp-2042-20261212.md)). 합성 Deck 입력이며 전체 장면은 남는다.
                                          - [ ] i3a2d2b2b3c3b2b3b2 실제 Deck 및 전체 전투 장면 순서를 대조한다.
                                            - [x] i3a2d2b2b3c3b2b3b2a 세 Client의 실제 Deck 입력과 열기 직전 난수 관측(E2044; [근거](docs/elecpj-three-client-deck-input-2044-20261212.md)). 실제 시험 덱은 항목0이다.
                                            - [ ] i3a2d2b2b3c3b2b3b2b 실제 입력의 C++ Fort Deck 로드와 전체 전투 순서를 대조한다.
                                              - [x] i3a2d2b2b3c3b2b3b2b1 실제 빈 Deck 여섯 입력의 C++ 로드 접근과 원격 네 난수 대조(E2045; [근거](docs/elecpj-three-deck-load-cpp-2045-20261212.md)). 외부 장치는 합성이며 전체 장면은 남는다.
                                              - [ ] i3a2d2b2b3c3b2b3b2b2 항목 있는 Deck·실제 전체 C++ 전투 순서를 대조한다.
                                                - [x] i3a2d2b2b3c3b2b3b2b2a 기존 TEST01 자기 Fort의 C++ 32사례 범위를 재확인했다(E2048; [근거](docs/elecpj-populated-deck-cpp-audit-2048-20261212.md)). fullDeck=1은 48항목 일치, 일반 모드 최종0으로 둘을 구분한다.
                                                - [ ] i3a2d2b2b3c3b2b3b2b2b 항목 있는 저장 Deck의 일반 로드·전체 C++ LAN 전투 순서를 같은 조건으로 대조한다.
                - [ ] i3a3 실제 선출·원격 복원 — i3a1/2 뒤 세 Client의 전투 초기화 완료부터 복구/반납까지 확인한다. 초안은 extracted/lan-battle-reconnect-three-draft-1903.mjs이며 i3a1의 새 시간 소켓 검사를 보존해 합쳐야 한다. 아래 a~c로 나눴다(2026-12-11 정리).
                  - [x] i3a3a 초기 전투 완료 비교 — 세 loginEnd, 실제 공유 서버 SID의 TYPE/소유자/좌표와 양끝 FIFO 안정, 전체 50BYTE 차이를 별도로 기록했다(E1977; [근거](docs/elecpj-three-client-initial-1977-20261212.md)). 선택 필드 비교로 전체 일치를 주장하지 않는다.
                  - [x] i3a3b 선출 인수·원격 입장 — 실제 호스트 종료 뒤 선출·다른 Client의 새 World 입장과 이전 World 반납을 확인했다(E1978; [근거](docs/elecpj-three-client-election-1978-20261212.md)).
                  - [ ] i3a3c 상태 보존·반납 — Native Ready/전투14·공유 객체/SP/seed 보존과 포트/수명 정상 반납, 위 초안을 i3a1 시간 소켓 검사와 합쳐 회귀에 넣는다. 완료 기준: 집중 검사 통과와 반납 기록.
                    - [x] i3a3c1 실제 세 Client의 재입장 전후 아홉 owner SP 원본 비트·게임 시각 보존(E1979; [근거](docs/elecpj-three-client-funds-1979-20261212.md)).
                    - [ ] i3a3c2 전체 객체 50BYTE 차이·비영 전투 seed와 게임 난수 소비를 동일 조건 CPP 및 실제 패킷과 대조한다. 원격 재입장 이후의 차이를 임의 마스킹하지 않는다.
                      - [x] i3a3c2a 실제 원격 동기화 압축 writer·정상 수신의 SID와 순서를 비교한다(E1981; [근거](docs/elecpj-three-client-sync-wire-1981-20261212.md)).
                      - [ ] i3a3c2b 예측 영역의 생성/프레임과 서버 영역 거주 구역·연결 필드의 원본 의미를 동일 조건 CPP와 비교한다.
                        - [x] i3a3c2b1 실제 재입장 뒤 Client별 지형 99개 캐시의 동일 주소·값을 확인한다(E1982; [근거](docs/elecpj-reconnect-terrain-cache-1982-20261212.md)).
                        - [ ] i3a3c2b2 게임 난수와 예측 지형 프레임·서버 거주 구역 내부값을 동일 조건 CPP와 대조한다.
                          - [x] i3a3c2b2a 실제 원격 수신으로 생성된 거주 구역의 저장 게임 +42 계산을 C++ 본문과 대조한다(E1985; [근거](docs/elecpj-reconnect-residence-1985-20261212.md)).
                          - [ ] i3a3c2b2b 예측 지형 프레임·게임 난수 및 나머지 서버 내부값을 동일 조건 CPP와 대조한다.
                      - [ ] i3a3c2c 비영 전투 seed 패킷과 게임 난수 소비/재생성을 동일 조건 CPP와 비교한다.
                        - [x] i3a3c2c1 실제 재접속 LoginBegin의 비영 전투 seed와 수신 전역을 검사한다(E1983; [근거](docs/elecpj-reconnect-battle-seed-1983-20261212.md)).
                        - [ ] i3a3c2c2 재접속의 게임 난수 소비·예측 지형 재생성을 동일 조건 CPP와 비교한다.
                          - [x] i3a3c2c2a 실제 재입장 9,124회 호출의 난수 반환·상태를 같은 입력의 C++ 본문으로 비교한다(E1986; [근거](docs/elecpj-reconnect-random-trace-1986-20261212.md)).
                          - [ ] i3a3c2c2b C++ 전체 장면이 생성하는 호출 순서·입력과 예측 지형 결과를 실제 재접속 장면에 비교한다.
                    - [ ] i3a3c3 실제 소켓 포트와 전체 수명 반납을 검증한다.
                      - [x] i3a3c3a 재입장 뒤 실제 점유 TCP와 세 Client 종료 후 대기실·게임 포트 재bind(E1980; [근거](docs/elecpj-three-client-ports-1980-20261212.md)).
                      - [ ] i3a3c3b UDP와 다른 비동기 장치의 현재 수명·반납을 확인한다.
                        - [x] i3a3c3b1 직접 TCP 세 Client 재접속에는 UDP bind가 없음을 실제 요청으로 확인하고 별도 UDP/복합 전송을 검사한다(E1984; [근거](docs/elecpj-reconnect-socket-scope-1984-20261212.md)).
                        - [ ] i3a3c3b2 메타 UDP를 상속하는 실제 복구의 비동기 수명과 반납을 확인한다.
              - [ ] i3b 고정 MOD/거절 복원 — 실제 현재 전투의 고정 사본·오류/불일치 진단과 원격 입장·복구 후 실행 수명을 확인한다. 성공 상태/준비 완료를 주입하지 않는다.
              - [ ] i3c 대응표 최종 판정 — i3a/b 결과와 상위 완료 기준을 대조하고 UberReconnect 행의 완료/잔여를 판정한다.
        - [x] EL-9e3c2 실제 개발/배포 두 창 — 끊김→인수·시작 질문 Yes·원격 재접속과 지정 객체·SP 보존을 개발(E2018)·새 x64 배포(E2020)에서 확인했다. 전체 슬롯 바이트 및 다른 PC 간 접속은 별도 범위다.
          - [x] EL-9e3c2a 개발 두 실행본 — 호스트 장애 뒤 인수·같은 사용자 자료의 시작 질문 Yes·원격 재입장·사제/SP 및 서버 객체 지정 필드 보존과 종료/포트 반납을 실제 창에서 확인했다(E2018; [근거](docs/elecpj-resume-minimap-2018-20261212.md)). 전체 슬롯 바이트 일치는 주장하지 않는다.
          - [x] EL-9e3c2b 배포 x64 두 실행본 — 새 ZIP 두 압축 해제본에서 장애·인수·Yes·원격 재접속과 지정 상태, 종료/포트 반납을 확인했다(E2020; [근거](docs/elecpj-packaged-resume-2020-20261212.md)).
    - [ ] EL-9e4 실제 두 창 Start·전투(2026-12-09 정리에서 분할) — E1849는 한 프로세스의 두 제품 Client(Node 검사)로 Start를 닫았고 게임 창은 띄우지 않았다. 완료 기준: 개발/배포 두 실행본의 Start·전투 관측 기록(별도 창 실행 확인 규칙, 공격/포획·희생·승리 검사는 사용자 제한을 따른다).
      - [x] EL-9e4a 개발 두 실행본 Start — 독립 프로필 두 창에서 대기실 Start→State7~10→두 월드 Ready·HUD·976바이트 저장·정상 종료/포트 반납을 실제로 확인했다(E1991; [근거](docs/elecpj-lan-start-frame-1991-20261212.md)). 배포판은 b에 남는다.
      - [x] EL-9e4b 배포 x64 두 실행본 Start — 새 x64 ZIP 압축 해제본 두 개로 e4a와 같은 기준을 두 차례 확인했다(E1992; [근거](docs/elecpj-packaged-lan-start-1992-20261212.md)). 종료 지연 원인 확정은 EL-5a1b에 남는다.
      - [ ] EL-9e4c 두 창 전투 패킷 왕복 — 건설·생산·주문·이동의 상대 화면 반영과 SP·HUD, 정상 종료. 완료 기준: 두 창 관측 기록(사용자 제한 검사 제외).
        - [x] EL-9e4c1 개발 두 창 양방향 사제 이동 — 서버 40h와 양쪽 SID·좌표 일치, 저장·종료·포트 반납을 확인했다(E1993; [근거](docs/elecpj-lan-movement-1993-20261212.md)). 상대 화면은 E1994 c2에서 확인했다.
        - [x] EL-9e4c2 원격 사제 화면 — 양쪽 미니맵 실제 입력 뒤 이동한 상대 SID의 화면 적중을 확인했다(E1994; [근거](docs/elecpj-lan-remote-view-1994-20261212.md)).
        - [x] EL-9e4c3 개발 두 창 호스트 신전 건설 — 실제 입력으로 같은 신전 SID·위치·완료 상태와 SP·상대 화면을 확인했다(E1995; [근거](docs/elecpj-lan-construction-1995-20261212.md)).
        - [x] EL-9e4c4 피어 신전 건설 — 실제 사제 메뉴·배치와 양쪽 동일 SID·위치·완공·SP를 확인했다(E1996; [근거](docs/elecpj-lan-peer-construction-1996-20261212.md)).
        - [ ] EL-9e4c5 생산·주문과 원격 화면·SP·HUD, 수정 후 새 배포본 재검증 — 실제 입력과 각 Client 관측을 기록한다.
          - [x] EL-9e4c5a 호스트 작업장 생산 메뉴와 사용 가능한 재고 Form — 신전·작업장 양쪽 완공 및 SP 일치, Deck 등록과 별도의 재고 출현을 확인했다(E1997; [근거](docs/elecpj-lan-production-1997-20261212.md)).
          - [x] EL-9e4c5b 호스트 생산물 배치와 상대 화면·SP — 양쪽 같은 객체와 건설 중 상태를 확인했다(E1998; [근거](docs/elecpj-lan-production-placement-1998-20261212.md)).
          - [x] EL-9e4c5c 생산물 완공·HUD와 피어 생산 — 양방향 실제 생산·배치·완공과 각 HUD·상대 화면을 확인했다(E1999; [근거](docs/elecpj-lan-both-production-1999-20261212.md)).
          - [x] EL-9e4c5d 시험용 주문의 실제 시전·전파 — Heal 보유 상태를 별도로 준비한 뒤 실제 메뉴 입력과 양쪽 주문 객체·SP를 확인했다(E2001; [근거](docs/elecpj-lan-spell-2001-20261212.md)).
          - [x] EL-9e4c5e 수정 후 새 x64 배포본 — 두 압축 해제본에서 양방향 이동·생산·완공 및 시험용 주문을 확인했다(E2002; [근거](docs/elecpj-packaged-lan-gameplay-2002-20261212.md)).
          - [x] EL-9e4c5f 시험 준비한 아군 대상의 치유 효과 — 실제 메뉴 시전 뒤 양쪽 HP 12→31을 확인했다(E2003; [근거](docs/elecpj-lan-heal-2003-20261212.md)).
          - [x] EL-9e4c5g E2003 수정 후 새 배포본 치유 — 시험 준비한 아군의 양쪽 HP 12→31을 확인했다(E2004; [근거](docs/elecpj-packaged-heal-2004-20261212.md)).
          - [ ] EL-9e4c5h 주문의 자연 획득을 확인한다.
        - [ ] EL-9e4c6 Player 메뉴 로컬 이름 주소 해석 — 숫자 LAN 주소는 E1996 완료. 다른 LAN PC 이름의 로컬 전용 해석과 실제 메뉴 입력을 확인한다.
          - [x] EL-9e4c6a localhost·현재 PC 이름과 실패 — 제한 IPC와 실제 두 창의 플랫폼 경로를 확인했다(E2000; [근거](docs/elecpj-player-local-name-2000-20261212.md)).
          - [ ] EL-9e4c6b 다른 LAN PC의 이름 해석 — 외부 DNS 접속 없이 로컬 대상만 찾고 실제 이름 입력으로 확인한다.
      - [ ] EL-9e4d 실제 두 창 Fort 준비 순서 — 한 프로세스 두 Client에서 단계14/Ready 뒤 Fort 패킷이 도착한 E1916 관측을 배포 기본 구성과 CPP에 대조한다. 완료 기준: 양쪽 Fort 적용과 실제 HUD/게임 시작 순서 및 영향·판정 기록([근거](docs/elecpj-reconnect-fort-settle-1916-20261211.md)).
  - [ ] EL-9f cpppj LAN 변경 반영 — 3.6절 LAN 10행 등의 elecpj 판정과 대응표 밖 LAN 신규 14파일. 완료 기준: 행별 elecpj 판정 기록.
    - [ ] EL-9f1 대응표 LAN 행 — E1511 LAN/TCP/재접속 10행(웹①)의 elecpj 판정을 해당 이식 단위 문서와 elecpj 대응표 note에 남긴다. 완료 기준: 10행 판정 기록.
    - [ ] EL-9f2 대응표 밖 LAN14파일(7쌍) — 완료한 선행을 아래에 명시하고 남은 전투/복구 소비자별로 닫는다.
      - 완료: EL-9f2a `ModLanSnapshot`·`ModLanAdmission`(구성/고정 사본 E1700·codec E1701·실제 TCP 정책 E1702) · EL-9f2b `LanBattleRoutes`(불변 광고 경로 E1758, E1759 실제 대기실에서도 사용) · EL-9f2c `ModLanBattle`(E1848; EL-9e1d와 함께 실제 전투 seed·입장 policy·오류 중지/실패 한 번 인계·반납 대조). [구성](docs/elecpj-mod-lan-config-1700-20261204.md) · [정책](docs/elecpj-local-tcp-admission-1702-20261204.md) · [경로](docs/elecpj-lan-lobby-wire-1758-20261205.md) · [MOD 전투](docs/elecpj-mod-lan-battle-1848-20261209.md)
      - [x] EL-9f2d `LanRecoveryCapsule`·`LanRecoveryStore`·`ClientLanRecovery` — CPP 세 파일 쌍의 Electron 대응·플랫폼 차이·검증 범위를 기록하고 복구 실패 로그 누락을 수정했다(E1987; [판정](docs/elecpj-lan-recovery-audit-1987-20261212.md)). 실제 두 창·전체 복원은 별도 항목이다.
  - [ ] EL-9g 실물 검증 — 두 실행본 LAN 전투(사용자 확인)와 cpppj 교차 접속 결과.
    - [ ] EL-9g1 두 elecpj 실행본 LAN 전투 — 완료 기준: 사용자 확인 기록.
      - [ ] EL-9g1a 확인 준비 — EL-9e4 뒤 개발/배포 실행 절차와 확인 항목(입장·Start·전투·재접속)을 단위 문서와 elecpj README에 정리한다. 완료 기준: 사용자가 따라 할 절차 문서.
      - [ ] EL-9g1b 사용자 확인 — 완료 기준: 사용자 확인 결과와 지적 반영 단위 기록.
    - [ ] EL-9g2 cpppj 교차 접속 — CP1446~1447 수정이 포함된 현재 CPP1448 R.exe/Netstorm.exe로 서버 선기동/Client 선기동 양쪽 순서를 확인한다. 완료 기준: 교차 접속 결과 기록(추가 확인). [CPP 수정](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)
      - 완료: EL-CP1447-META 메타 그림 삭제 대조(E1731; 기존 E1215 공통 삭제가 TYPE108/109/161의 VT50c9f0·Pool/SID/Pre/Post를 처리함을 확인, 실제 메타 장면/종료0은 EL-9d/g). [근거](docs/webpj-cpp1447-audit-1731-20261205.md)
      - 서버의 첫 bind 공유 정책(D-EL-6)과 과거 Windows10013/10048 관측의 전문은 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 7.4절에 있다. CPP 수정은 완료됐으며 교차 실물 검사만 남는다.
      - [ ] EL-9g2a CPP 서버 ↔ elecpj Client — CPP R.exe 선기동/Client 선기동 두 순서의 검색·입장·Start. 완료 기준: 순서별 결과 기록.
      - [ ] EL-9g2b elecpj 내장 서버 ↔ CPP Netstorm.exe — 같은 두 순서. 완료 기준: 순서별 결과 기록.
      - [x] EL-9g2c 복구 자료 C++ 교차 — 캡슐·실제 기록·Client 판정의 고정 입력 양방향 읽기/거절을 대조했다(E1988~E1990). 실제 두 창 LAN은 g2a/b에 남는다.
        - [x] EL-9g2c1 캡슐 네 독립 벡터 전체 바이트·동일 변조/접두 거절을 CPP와 Electron에서 대조한다(E1988; [근거](docs/elecpj-recovery-capsule-cross-1988-20261212.md)).
        - [x] EL-9g2c2 실제 CPP와 Electron이 만든 `.lan`·Native 묶음의 양방향 읽기와 차단 사례를 대조한다(E1989; [근거](docs/elecpj-recovery-record-cross-1989-20261212.md)).
        - [x] EL-9g2c3 실제 Client Native reader·현재 전투 불일치/거절 27건과 Player/Core·복구 사본을 CPP·Electron 대조한다(E1990; [근거](docs/elecpj-recovery-client-cross-1990-20261212.md)).
  - **아직 세부 단계에 배정하지 않은 mp todo13행(전체 mp todo39행 중, 2026-12-11 E1905 뒤 재집계에서도 같음; E1871·E1873이 재접속 2행을 판정):** `HtmlZsend`·`HudNsInfoMeta`·`HudPlayerButtonDraw`·`NativeBattleInfoInput`·`NativeBattleInfoMenus`·`NativeCameraRig`·`NativeIslandRig`·`NativeNsInfoInput`·`NativePlayerInfoInput`·`NativeSpring3d`·`RawNsInfoContext.h`·`RawBattleOptionMutation`·`RawBattleOptionText`. 착수 시 실제 호출 관계를 확인해 c~e에 배정한다.
- [ ] **EL-10 10차 멀티·Edit 관련 버그.** webpj 제외 13건의 elecpj 판정. 완료 기준: 건별 판정·수정 기록.
  - [ ] EL-10a Edit·UCM 5건(EL-8 뒤) — NB07 새 맵 이름 중복·NB08 User Made Campaign 목록·NB14 MP fort를 Edit로 여는 필터·NB24 UCM 긴 제목·NB33 아이스 타워 섬 삭제. 완료 기준: 건별 재현/수정 검사.
    - [ ] EL-10a1 NB07 새 맵 이름 중복 — E1588이 중복 이름에 NameRequired Tell을 띄우고 같은 입력 창으로 돌린다. 완료 기준: 건별 판정 기록.
    - [ ] EL-10a2 NB08 User Made Campaign 목록 — 완료 기준: 목록 표시 재현/수정 검사.
    - [ ] EL-10a3 NB14 MP fort를 Edit로 여는 필터 — 완료 기준: 목록/열기 거부 검사.
    - [ ] EL-10a4 NB24 UCM 긴 제목 — 완료 기준: 긴 제목 표시 오류 없음 검사.
    - [ ] EL-10a5 NB33 아이스 타워 섬 삭제 — 선행 EL-8b4c3은 E1618에서 원본 범위(섬 전체 삭제 없음, 개별 지형 Ctrl 우클릭 삭제)로 마감됐으므로 재현 경로를 다시 정한다. 완료 기준: 섬 삭제 재현/수정 검사.
  - [ ] EL-10b 멀티 8건(EL-9 뒤) — NB09 길드 태그 메뉴·NB12 Battlemaster 시작 중 입력·NB15~17 원격 애시드 바리케이드/벌프 줍기·내려놓기·NB30 호스트 종료 시 fort 보존·NB31 존/해상도 재시작 로그인 잔류·NB34 원격 HP 표시. 완료 기준: 건별 재현/수정 검사. [NB 판정표](docs/webpj-known-bugs-scope-audit-20261127.md)
    - [ ] EL-10b1 NB09 길드 태그 메뉴 — 완료 기준: 최대 길이를 넘는 태그 우클릭에도 오류 없음 검사.
    - [ ] EL-10b2 NB12 Battlemaster 시작 중 입력 — 완료 기준: 입력 중 시작돼도 게임에서 즉시 나가지 않음 검사.
    - [ ] EL-10b3 NB15 원격 애시드 바리케이드 회전 — 완료 기준: 원격 Client의 회전 반영 검사.
    - [ ] EL-10b4 NB16 원격 벌프 줍기 — 완료 기준: 원격 Client의 줍기 반영 검사.
    - [ ] EL-10b5 NB17 원격 벌프 내려놓기 — 완료 기준: 원격 Client의 내려놓기 반영 검사.
    - [ ] EL-10b6 NB30 호스트 종료 시 fort 보존 — 완료 기준: 모든 fort 적재 전 호스트가 끝나도 fort 자료·통계가 보존되는지 검사.
    - [ ] EL-10b7 NB31 해상도 재시작 뒤 로그인 잔류 — 공식 존은 폐기됐으므로 로컬 서버 기준으로 재현 경로를 정한다. 완료 기준: 재현/수정 검사 또는 해당 없음 판정 기록(2026-12-04 사용자 확인).
    - [ ] EL-10b8 NB34 원격 HP 표시 — 완료 기준: 원격 Client의 HP(특히 Whirlibase)가 전체로 되돌아 보이지 않음 검사.
- [ ] **EL-11 배포 스크립트·패키징.** 완료 기준: 각 ZIP 압축 해제 후 실행(대상 OS·사용자 확인).
  - 완료: EL-11a 패키징 도구·배치(E1523, 고정 도구·`Netstorm.exe` 11.01·원본 PE 아이콘·자산509개·외장 fonts·Windows x64 실제 실행) · EL-11b1 Windows x64 bat(E1525, 입력/취소·한글/공백 경로 ZIP·압축 해제 실제 실행) · EL-11b2 Windows ARM64 bat(E1525, ZIP 생성·PE0xaa64 정적 검사) · EL-11e favicon·창 아이콘(E1524, 응답 바이트 동일·창16/32픽셀 차이0). [a](docs/elecpj-packaging-20261201.md) · [b1·b2](docs/elecpj-windows-distribution-20261201.md) · [e](docs/elecpj-icons-20261201.md)
  - [ ] EL-11b Windows x64·ARM64 bat — b1·b2 완료, ARM64 실제 실행 b3는 남음.
    - [ ] EL-11b3 Windows ARM64 실제 실행 — ARM64 Windows 장치에서 ZIP 압축 해제 후 메뉴·미션·저장·정상 종료 확인.
  - [ ] EL-11c 리눅스 x64·ARM64 sh — ZIP의 `chrome-sandbox` 권한 손실·비특권 user namespace 제한 대응과 창 아이콘 실제 표시(EL-11e 후속) 포함.
    - [ ] EL-11c1 리눅스 x64 sh — 완료 기준: 매개변수·저장 위치 입력·빈 값 취소 규칙과 ZIP 생성, 압축 해제 후 실행 확인.
    - [ ] EL-11c2 리눅스 ARM64 sh — 완료 기준: ZIP 생성과 ARM64 장치 실행 확인.
    - [ ] EL-11c3 sandbox·아이콘 — ZIP의 `chrome-sandbox` 권한 손실·비특권 user namespace 제한 대응과 창 아이콘 실제 표시. 완료 기준: 압축 해제본 실행 오류 없음과 아이콘 확인.
  - [ ] EL-11d 맥 arm64 sh — macOS에서 아래 두 단위로 진행한다.
    - [ ] EL-11d1 패키징/서명 — 완료 기준: 매개변수·저장 위치 입력·빈 값 취소·ZIP 생성, ad-hoc 서명과 외장 글꼴/아이콘 경로 확인.
    - [ ] EL-11d2 압축 해제 실행 — 완료 기준: Apple Silicon에서 메뉴·미션·저장·정상 종료, 앱 아이콘 실제 표시 확인.
- [ ] **EL-12 보안·외부 접속.** CSP(모드 iframe·Worker 호환), 창 이동/새 창 차단 검증, 권한 목록, 외부 접속 문서(AGENTS 외부 접속 규칙). 완료 기준: 검사와 문서.
  - [ ] EL-12a CSP — `elecpj/app/index.html`에 모드 iframe·Worker와 호환되는 정책. 완료 기준: 모드·게임 실행 중 CSP 위반0.
  - [ ] EL-12b 탐색·권한 — `will-navigate`·`setWindowOpenHandler` 차단과 권한4종(`fullscreen`·`pointerLock`·`clipboard-read`·`clipboard-sanitized-write`)의 출처별 검사. 완료 기준: 차단/허용 시험.
  - [ ] EL-12c 외부 접속 문서 — 로컬 서버 접속 외 외부 접속 기능(세 링크 프로토콜, EL-7 CDP/MCP 로컬 한정, E1703 LAN 이름 조회의 OS resolver 사용 — [기록](docs/elecpj-lan-name-external-access-1703-20261204.md))을 문서화. 완료 기준: 문서와 정적 감사.
- [ ] **EL-13 문서·기술 도움말.** Netstorm.exe 외 실행 파일 여부·사용법, README 공통 상태(일괄 갱신 때). host판정의 TechnicalHelp2는 임의 외부 실행기 대신 앱 내부 기술 정보/도움말로 대체한다. 완료 기준: 기능·사용법·문서 갱신.
  - 완료: EL-13b elecpj README 현행화(E1722, 2026-12-05; 실제 `main/`·preload API·`src/*`·tools와 package 명령을 대조해 폴더 구조·빌드 명령·기능 경계 갱신, 현재 단계 줄은 이후 단위·README 최신화 때 갱신). [README](elecpj/README.md)
  - [ ] EL-13a 실행 파일·도구 사용법 — Netstorm.exe 외 실행 파일 유무(로컬 서버는 내장)와 `elecpj/tools` 검사 도구 사용법. 완료 기준: 사용법 문서.
  - [ ] EL-13c 기술 도움말 — host 판정의 TechnicalHelp2를 앱 내부 기술 정보/도움말로 대체. 완료 기준: 기능과 검사.
<a id="el-single-play-check"></a>
- [ ] **EL-SPV-1 Electron 실제 창 싱글플레이 승리·진행 저장 확인(2026-12-11 사용자 결정 등록, 상위 수에 세지 않음).** 게임 코어는 웹 L2·L3 판정을 공유하지만 elecpj 단위 문서는 모두 승리를 재현하지 않았고, 승리 뒤 진행이 Electron 파일 저장소(`Saves/`)에 기록되고 재실행 뒤 유지되는지 확인한 기록이 없다(E1905 뒤 정리에서 발견). 승리 자동 재현은 0.1 ‘재개 시 유지할 조건’의 허용 범위(캠페인1-1~1-5·스커미시, 아군 AI)를 따르고 배포 게임의 기본 자금·규칙은 바꾸지 않는다. 완료 기준: 아래 a·b의 실제 창 관측 기록(별도 창 실행 확인 규칙).
  - [ ] EL-SPV-1a 개발 실행본 — 웹 아군 AI 지원 경로(E1494~E1499, [지원 조건](docs/webpj-supported-autoplay-pause-20261129.md))를 Electron 실제 창 검사에 연결해 캠페인1-1을 자연 승리시키고, 완료 창 → `Saves/` 진행 기록 파일 → 앱 재실행 뒤 다음 미션 해제를 확인한다. 완료 기준: 실제 창 관측 기록과 진행 파일 내용 대조.
  - [ ] EL-SPV-1b 배포 x64 압축 해제본 — 새 x64 ZIP 압축 해제본에서 a와 같은 기준(종료 지연은 EL-5a1b 조건). 완료 기준: 실제 창 관측 기록.
- **사용자 추가 요구 EL-LPRC-1~2(2026-12-06 등록, 상위 수에 세지 않음, 2026-12-11 사용자 결정으로 바로 다음 작업).** 체크와 완료 기준은 [0.10](#long-press-right-click)에 있다. 웹 공유 입력 변환(WB-LPRC-2) 위에서 `options.cfg` 교차 호환과 편집기·메타맵 경로를 확인한다.

<a id="el-decisions"></a>

### 7.5 사용자 결정과 남은 대기

- **2026-12-11 사용자 결정 3건(E1905 뒤 정리 보고에 대한 답).** ① Electron 실제 창 싱글플레이 승리·진행 저장 확인을 [EL-SPV-1](#el-single-play-check)로 등록한다. ② EL-8b3a2b2c(저장 있는 Yes 복귀)는 별도 Node 검사 단위 없이 EL-9e3c2 실제 두 창 검사와 함께 닫는다. ③ 길게 눌러 오른쪽 클릭 WB-LPRC-1~3·EL-LPRC-1~2를 바로 다음 작업으로 한다([0.1 다음 작업 1](#next), WB-LPRC-4는 D11 보류 유지).
- **D-EL-6 확정: LAN 서버 UDP는 첫 bind부터 공유한다.** Electron E1721 정책을 유지했고 사용자 결정에 따라 CPP도 CP1446~1447에서 같게 고쳤다. 남은 것은 수정된 양쪽 실행본의 교차 실물 검사(EL-9g2)다. [완료 근거](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)
- **D-EL-7 확정(2026-12-04 사용자 결정): `UberReconnect.inc`를 elecpj 대응표에 추가했다**(`port-map-seed.mjs`의 `WEB_SPLIT_UNITS`, `[web-split]`, mp todo). LAN 재접속 분기는 EL-9e3에서 함수별로 판정한다.
- **EL-10b7 완료 기준 확정(2026-12-04 사용자 확인):** 공식 존 서버 대신 로컬 서버로 재현 경로를 정하고, "해당 없음" 판정 기록도 완료로 인정한다.
- **D-EL-1** elecpj 렌더러 번들의 Git 미추적(E1506 기본값). 추적하려면 `.gitignore`와 신선도 검사를 추가한다.
- **D-EL-2 확정(2026-12-01 사용자 결정): 인트로 영상은 당분간 제외한다.** cpppj에는 있고 webpj는 제외했다(E1202). AGENTS elecpj 항목에도 언급이 없으며, 다시 넣으라는 지시가 있을 때 재검토한다.
- **D-EL-3 확정(E1515, 2026-12-01 사용자 지시).** Electron45에서 WebMCP 미지원이면 [electron-mcp-server](https://github.com/ohah/electron-mcp-server)를 사용한다. 선택 대기를 끝냈으며 구현/검증은 EL-7a~c다. [근거](docs/elecpj-webmcp-fallback-20261201.md)
- **D-EL-4 확정: Electron 글꼴은 배포판 `fonts/`만.** AGENTS `309ffd034`와 일치하며 일본어도 로컬 TTF를 사용한다. 웹은 2026-12-02 사용자 결정으로 갈무리11 woff2 직접 제공·일본어 CDN의 현행을 유지한다(3.5절, 결정 대기 아님). 다른 OS 패키지도 같은 외장 글꼴을 동봉한다.
- **D-EL-5 첫 Edit 로딩창 우선 지시 완료(E1604~E1606).** 두 열 목록은 원본 배치다. [근거](#el-edit-first-load)
- **AGENTS 남은 줄 — 해소(2026-12-01 사용자 결정):** `3d4fe4701`로 공통 규칙 대상에 elecpj가 들어갔다. ‘Netstorm.exe 외 실행 파일 사용법’ 대상이 cpppj·dotnetpj뿐인 것은 의도다(로컬 서버를 게임에 내장해 elecpj는 별도 실행 파일을 만들지 않음). `wepbj` 오타 수정(`4b9eb5a34`)·배포 스크립트 규칙 해결 경과는 [E1828 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1828) 7.5절에 있다.
- **D11(공통, 보류, 2026-12-06): 조각 회전 대체 방안.** 길게 눌러 오른쪽 클릭에서 조각을 든 상태의 회전은 변환하지 않으며, 그 대체 방안은 사용자 지시로 보류한다. 사용자가 나중에 결정해 알려 줄 때까지 고르거나 착수하지 않는다. 후보와 권고는 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11), 결정 기록은 [LEFT_JOBS.md 0.2](LEFT_JOBS.md#decisions)에 있다.

## 8. 정리 기록

**2026-12-11 E1905 뒤 문서 정리.** AGENTS.md 정리 규칙1~3을 적용했다. 정리 전 저장소 원문 178,302바이트·SHA-256 `c9c373009038d98f8cf4e91033487998eee7849a9df5697e84101cf800b27fb6`을 [E1905 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1905)에 보존했다. 지난 정리 `993aae531` 뒤 `31024faa3`까지21커밋(WB19: E1887~E1905·20261211-05~23, E번호 공백 없음; CM1: `787dfa682` 사용자 결정 반영; DN1: `0cdb32fc4`)을 확인했다. 형식 밖 커밋과 `cpppj/src` 변경은 없고, AGENTS.md 마지막 변경은 `309ffd034`로 같아 7.1 요약은 현행과 맞다.

- **이관·요약:** 0.1의 E1887~E1905 단위 문단과 지난 주제 표3행(→ 현재 위치 문단과 주제 표4행; 지난 3행은 2절 행과 같음), 최신 검증 표의 단위별 집중 행(E1886~E1904 → 묶음 행)과 L3 행 상세, 2절 E1874~E1884 행의 회귀 수치, 0.1·7.4 머리의 보관본별 설명, 7.4 EL-9e3c1d~h·i1·i2·i3a1·i3a2a·i3a2b1의 끝난 `[x]` 세부26개(→ 가장 가까운 부모의 완료 줄), 8절 E1886 정리 기록(→ 이 기록).
- **완료 상태 점검:** `[ ]`→`[x]` 전환은 없다(EL-9e2c3·EL-9f2d·EL-8b3a2b2c·EL-8b3a2f·EL-9e1c3b3b2b3c~e는 완료 기준 미충족을 단위 문서·코드로 확인). 낡은 값 — EL-9e3c1 진행 줄의 ‘감시 조립은 제품에서 아직 호출하지 않는다’(E1897~E1900에서 연결), EL-9e2c3·EL-9e3·EL-8b3a2c·EL-9f2d의 ‘출하 활성화(EL-9e3c1e) 남음’(E1888~E1890 완료), 다음 작업1의 ‘i3a2b부터·다음 E1905’(→ i3a2b2·E1906), 기준 값의 웹 번들6,077,459→6,082,369·Electron 번들7,531,715→7,540,313바이트, 공유 경계56파일/14파일→57/15파일(E1903), 3.6 Electron226→227행을 고쳤다. 7.3 EL-8 남음에 결과 Fort 안내 배치(EL-8b3a2f), EL-8b3a2b2c에 E1898 진행을 적었다. 웹8단계8/9·Electron 상위5/14는 다시 세어 같다.
- **분할:** EL-9e3c1i3a2b2를 b2a 현재 Player 선택·Bounds 기록/b2b World 없는 Native 본체로, i3a2b3을 b3a 장기 전역·장치/b3b 제품 선행 guard로, i3a3을 a 초기 전투 완료 비교/b 선출 인수·원격 입장/c 상태 보존·반납으로 나눴다(근거: E1905 ‘중지와 재개’·E1904 ‘범위와 후속’·E1903 ‘세 Client 초안과 후속’).
- **재검사:** 웹 대응표1,160행·오류0(`port-map` exit0)·판정 필요9행·대응표 밖51파일, Electron227행 원천 일치·mp todo39(미배정13)·경계57파일·28곳/15파일, 웹 번들이 웹 소스 마지막 변경 `31024faa3`(E1905)와 같은 커밋(E1887~E1905의 웹 소스 변경13커밋 모두 번들 동반), 정기 차수(Electron E1889·E1892·E1895·E1898·E1901·E1904→E1907, Node26 E1890·E1894·E1898·E1902→E1906, Node22 E1891·E1899→E1907, 밀림 없음)를 단위 문서와 대조했다. 제품 소스/번들 변경과 게임·창 실행은 없다.

이전 정리의 상세는 [E1905 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1905) 8절과 그 앞 날짜별 보관본을 따른다.
