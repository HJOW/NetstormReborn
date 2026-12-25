# CP1578 — 희생 입력·제단 Form 순회·사제 해방 배치의 복원 누락 수정

작업 PC와 마지막 디컴파일 PC는 모두 **HJOW-Athlon**이다. 기존 `extracted/refined/originals/Netstorm.c`를 읽었고 원문 변경·재디컴파일은 하지 않았다.

## 수정과 원본 근거

- **CP-DAIS-EARLY-1.** `RawCampaignCarrierInput.inc`의 일반 전투 `earlySacrifice`가 무조건 예외를 던졌다. 원문 `00447a50`은 `missionPost`(`00594fa4`)가 0일 때 벽시각(`00460d70`)을 먼저 읽고, 현재 `captureEnd`(`005c8618`)보다 이르면 대기시킨다. 추가 개발자 우회 식의 `0054dbbc`는 디컴파일 전체 검색에서 시작 설정의 0 쓰기와 이 읽기만 있었다. 현재 제품에 활성 우회 writer가 없으므로 일반 전투의 유효 조건은 `wall < captureEnd`다. `CarrierSacrificeTooEarly`를 이 순서로 연결했고, 앞선 `RawCarrierInput::Commit`의 로컬/원격 `EarlySacrifice` 안내와 기한 이후 정상 요청·보상 메뉴 경로를 보존했다.
- **CP-DAISFORM-1.** 원문 `0044afd0`은 필터 표 `00503ac4`를 사용하는 `004b1b80` 순회로 제단 자식 중 process만 얻는다. `004b1bf0`의 조건은 `9 < type < signed(ProcessTypeEnd)`이며, 바깥 순회는 TYPE 69까지다. 복원 `RawDaisDeletion::FinishForms`는 메뉴·숫자·내용물 Form의 TYPE 10 미만을 만나면 예외를 던졌다. 원문과 같이 이런 Form을 건너뛰고 실제 Regular/Shared의 사건 24만 완료하도록 고쳤다. 순환/물리 범위 손상과 실제 Kernel process 누락은 계속 오류로 판정한다.
- **사제 해방 배치.** `RawPriestWorldBindings::Spawn`은 시작 칸의 spot이 0이 아닐 때 `RawPriestPlacement`를 요구하지만 제품 Session이 `BindPlacement`를 부르지 않았다. 원문 `0049b510` 계열의 기존 사제 전용 모양→지형→기하→충돌→미리보기→배치 모듈을 같은 Pool/Hash/TYPE/표면 지도에 연결했다. 일반 Canon 배치와 미리보기·충돌·모양 전역을 공유하고 사제 전용 지역 누적 배열만 별도로 소유한다. 각 나선 후보 전에 현재 로컬 Player·서버/무시 genus·패턴 TYPE·noIsland TYPE을 읽는다. 일반 Canon의 최종 지면 허용 조건으로 사제 조건을 대신하지 않는다. Native와 독립 typed Session 모두 연결하며 원본과 fixture는 바꾸지 않았다. 이 조합은 webpj E1269의 복원 조합과 같은 경계다.

## 추가한 검사

- `CarrierInput_EarlySacrificeUsesCurrentWallDeadline`: 캠페인 시계 미조회, 대전 기한 전/정확/후·0 기한, clock 효과 뒤 기한 변경, 도달한 장치 누락 오류.
- `ClientDais_FinishFormsSkipsUiAndContents`: 실제 Regular24 두 개·다른 사건23과 메뉴/비용/내용물 Form을 같은 제단에 연결해 두 완료만 관측하고 정확 상한·음수 상한·0 상한에서는 모두 건너뛰는지 확인한다.
- `CampaignPriest_ReleasedPlacementUsesActualWorld`: 실제 1-1 월드를 읽어 기존 사제에서 가장 가까운 `spot&0x10` 금지 칸을 시작점으로 고르고 같은 `Spawn`으로 새 사제를 만든다. 현재 목록/원래 소유자/정상 Pop/다른 좌표·원래 금지 비트 없는 칸 선택을 확인한다. 포획 상태나 성공 좌표를 주입하지 않는다.

첫 시험에서 기존 사제 좌표와 새 좌표가 달라야 한다는 단언이 실패했다. 원문 `0044b2e0`은 spot이 0이 아니어도 배치 검사가 참이고 `spot&0x10`이 없으면 원래 좌표를 허용하므로 이 입력의 다른 좌표 기대가 잘못됐다. 기대를 없애지 않고 실제 저장 월드의 금지 칸에서 시작하도록 입력을 교정했다.

제단 첫 집중 시험은 `Factory.AttachForm`에 TYPE6 내용을 넣은 준비 단계에서 원문 `Squid.cpp:992 getType()!=contentFormType` 진단으로 실패했다. 공통 Form 부착의 의도된 원문 거부이며 FinishForms에 이르지 않았다. 실제 내용물의 TYPE75/flags20 필드를 준비하고 별도 정렬 가상 몸체인 `ContentFormHost.Attach`로 시험 입력을 교정했다. 진단을 끄거나 기대를 완화하지 않았고 제품 코드는 바꾸지 않았다. 최초 로그는 `extracted/cpp-resume-final-1580/dais-final.log`에 남긴다.

Release 주 시험/독립 netstorm_construction_owner_tests 빌드 종료0 뒤 CarrierInput2/2·사제 해방1/1·제단 Form1/1, 합계4/4가 통과했다. 원시 로그는 extracted/cpp-resume-final-1580/에 보존했다. 실제 LAN의 사람 포획·희생·자연 사제 구출 장면을 이 단위 검사로 확인했다고 보지 않는다. 이 세 수정은 원본 복원 누락의 교정이며 LAN 패킷·설정·저장 형식 변경은 없다.

## 다른 판본

사제 배치와 제단 Form 필터는 DN 2.468/2.472 및 webpj E1269/E3024에 같은 목적의 수정이 있다. 희생 기한은 DN `CarrierInputGuards.ResolveEarlySacrifice`, webpj `sacrificeTooEarly`가 현재 벽시각과 같은 기한을 사용한다. 타 판본 파일이나 인계는 이번 단위에서 수정하지 않았다.

실제 LAN에서 잡은 사제의 기한 전 안내·기한 후 보상 메뉴와 자연 희생/해방 장면은 사용자 직접 확인으로 남긴다. 자동으로 허용된 구현·단위 검증은 마감했으며 전체 주 CTest와 배포는 CP1580에서 확정한다.
