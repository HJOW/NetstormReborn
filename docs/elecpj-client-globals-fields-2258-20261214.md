# E2258 — 게임 보조·Client Gameplay 필드 목록

`webpj/www/core/game-aux-state.js`의 `GAME_AUX_FIELDS` 106개와 `client-gameplay-globals.js`의 `CLIENT_GAMEPLAY_FIELDS` 22개를 선언 순서대로 기록했다. 주소는 원문 식별자이며 호스트 포인터가 아니다. `Session totals`의 비용을 제외하면 기존 Session/E2246 전역 덤프에 이 필드의 전체 현재값이 직접 출력되지 않으므로 같은 입력의 후속 비교가 필요하다. C++ 접근자 이름이 같아도 실제 주소·공유 수명은 확인해야 한다. 세 별도 소유자와 배열·버퍼·범위는 [범위 판정](elecpj-client-globals-scope-2258-20261214.md)을 따른다.

## 게임 보조 필드 106개

| 필드 | 원문 주소 | 폭 | C++ 접근자 | 기능 | 판정 |
| --- | --- | --- | --- | --- | --- |
| dudeProviderIndex | 0055a4fc | i32 | DudeProviderIndex | 공급자 보행 순환 인덱스 | 실제 현재값 비교 필요 |
| ordinaryGeysers | 005950ac | u32 | OrdinaryGeysers | Start 가 moreGeysers 의 부정을 쓴다 | 실제 현재값 비교 필요 |
| geyserFrameFlag | 005950b0 | u32 | GeyserFrameFlag | 486bc0 의 미복원 프레임 입력 | 실제 현재값 비교 필요 |
| savedGeyserCount | 00595090 | u32 | SavedGeyserCount | 저장 상태 읽기 tail[0] 의 출력 저장소 | 실제 현재값 비교 필요 |
| geyserDeadline | 005950b8 | f64 | GeyserDeadline | 간헐천 게임 시각 기한 | 실제 현재값 비교 필요 |
| cleanupDeadline | 005950c0 | f64 | CleanupDeadline | 원문 정리가 쓰는 별도 기한(의미 미확정) | 실제 현재값 비교 필요 |
| secondaryGeyserDeadline | 005950c8 | f64 | SecondaryGeyserDeadline | b8 과 별개인 게임 프레임 기한 | 실제 현재값 비교 필요 |
| spellDeadline | 005950d0 | f64 | SpellDeadline | 주문 재생성의 별도 게임 시각 기한 | 실제 현재값 비교 필요 |
| incomePrimed | 00595124 | u32 | IncomePrimed | 최초 SP 기한의 지급 준비 상태 | 실제 현재값 비교 필요 |
| scheduledDrawDeadline | 00595358 | f64 | ScheduledDrawDeadline | Draw/Dais 부모가 읽는 게임 기한 | 실제 현재값 비교 필요 |
| battleFinishFrames | 0055a44c | u8 | BattleFinishFrames | 일반 전투 종료 프레임의 signed 비교·BYTE 대기 | 실제 현재값 비교 필요 |
| totalCost | 0059508c | i32 | TotalCost | Pop/삭제 장부의 signed 비용 | Session totals에서 값 대조됨 |
| resourcePool | 00595088 | i32 | ResourcePool | 보상/지역 간헐천이 공유하는 signed 자원 | 실제 현재값 비교 필요 |
| refundPercent | 005424bc | u32 | RefundPercent | 보상/로그인/전투 옵션이 공유하는 환불 비율 | 실제 현재값 비교 필요 |
| allowAnyCapture | 005453e4 | i32 | AllowAnyCapture | atol 결과와 pickup 비0 관문(raw) | 실제 현재값 비교 필요 |
| archipelago | 005c8bb0 | u32 | Archipelago | FarmCluster 군도 모드 | 실제 현재값 비교 필요 |
| terrainEnabled | 00540a2c | u32 | TerrainEnabled | 생성/Zone 보정 DWORD | 실제 현재값 비교 필요 |
| archipelagoMinimum | 0054264c | i32 | ArchipelagoMinimum | 군도 밀도 하한 | 실제 현재값 비교 필요 |
| archipelagoMaximum | 00542650 | i32 | ArchipelagoMaximum | 군도 밀도 상한 | 실제 현재값 비교 필요 |
| archipelagoPercent | 005c8bb4 | u32 | ArchipelagoPercent | 강제 군도 밀도 | 실제 현재값 비교 필요 |
| lostX | 005c848c | f32 | LostX | 공통 삭제가 소리 뒤 기록하는 최근 손실 X | 실제 현재값 비교 필요 |
| lostY | 005c8490 | f32 | LostY | 최근 손실 Y | 실제 현재값 비교 필요 |
| defaultSp | 00540bdc | i32 | DefaultSp | 기본 SP(TYPE.cost 에는 float 로 변환) | 실제 현재값 비교 필요 |
| geyserType | 00541240 | u32 | GeyserType | 현재 간헐천 TYPE | 실제 현재값 비교 필요 |
| sunArcherType | 00541174 | u32 | SunArcherType | 썬 디스크 발사기의 현재 TYPE | 실제 현재값 비교 필요 |
| sunFlyerType | 0054117c | u32 | SunFlyerType | 현재 썬 비행체 TYPE | 실제 현재값 비교 필요 |
| sunCannonType | 00541258 | u32 | SunCannonType | 썬 캐논의 현재 TYPE | 실제 현재값 비교 필요 |
| sunFenceType | 00541278 | u32 | SunFenceType | 썬 바리케이드의 현재 TYPE | 실제 현재값 비교 필요 |
| windFlyerType | 00541280 | u32 | WindFlyerType | 현재 더스트 데빌 TYPE | 실제 현재값 비교 필요 |
| gravityEffectType | 00541310 | u32 | GravityEffectType | 현재 그라비테이션 효과 TYPE | 실제 현재값 비교 필요 |
| meteorEffectType | 0054131c | u32 | MeteorEffectType | 현재 미티어 효과 TYPE | 실제 현재값 비교 필요 |
| stateNotifyType | 005411a0 | u32 | StateNotifyType | 상태 변경의 현재 표면 통지 TYPE | 실제 현재값 비교 필요 |
| windArcherType | 00541288 | u32 | WindArcherType | 크로스보우의 현재 TYPE | 실제 현재값 비교 필요 |
| rainFlyerType | 00541298 | u32 | RainFlyerType | 현재 맨 오 워 TYPE | 실제 현재값 비교 필요 |
| sunBalloonType | 00541214 | u32 | SunBalloonType | 현재 썬 풍선 TYPE | 실제 현재값 비교 필요 |
| windBalloonType | 0054128c | u32 | WindBalloonType | 현재 윈드 풍선 TYPE | 실제 현재값 비교 필요 |
| rainBalloonType | 005412a0 | u32 | RainBalloonType | 현재 레인 풍선 TYPE | 실제 현재값 비교 필요 |
| bulfType | 00541274 | u32 | BulfType | 현재 벌프 TYPE | 실제 현재값 비교 필요 |
| rainWalkerType | 005412c8 | u32 | RainWalkerType | 현재 크리스탈 크랩 TYPE | 실제 현재값 비교 필요 |
| priestForcefieldType | 005412f4 | u32 | PriestForcefieldType | 현재 사제 보호막 TYPE | 실제 현재값 비교 필요 |
| damageRegularEvent | 005326c0 | u32 | DamageRegularEvent | 피해Regular의현재사건번호 | 실제 현재값 비교 필요 |
| constructionRegularEvent | 005326c4 | u32 | ConstructionRegularEvent | 건설재시도Regular의현재사건번호 | 실제 현재값 비교 필요 |
| dudePathType | 005410d0 | u32 | DudePathType | 인간형 이동의 현재 프로세스 TYPE | 실제 현재값 비교 필요 |
| pathTraceLevel | 00540c68 | i32 | PathTraceLevel | 경로 수신의 현재 로그 수준 | 실제 현재값 비교 필요 |
| fieryTailProcessType | 0054109c | u32 | FieryTailProcessType | 불꽃 꼬리 생성자의 부착 TYPE | 실제 현재값 비교 필요 |
| streakProcessType | 005410a0 | u32 | StreakProcessType | Teleport 생성·표시 부착·도착 삭제 TYPE | 실제 현재값 비교 필요 |
| regularProcessType | 00541128 | u32 | RegularProcessType | 일반 예약(Regular) 생성과 종속 조회 TYPE | 실제 현재값 비교 필요 |
| soundProcessType | 0054112c | u32 | SoundProcessType | 소리/내용물 프로세스의 현재 부착 TYPE | 실제 현재값 비교 필요 |
| constructionProcessType | 005410e8 | u32 | ConstructionProcessType | 건설/볼텍스 프로세스의 현재 부착 TYPE | 실제 현재값 비교 필요 |
| constructionBlocked | 00558e74 | u32 | ConstructionBlocked | 현재 건설 수신 차단 DWORD | 실제 현재값 비교 필요 |
| constructionDisplaceGenus | 005325b4 | u32 | ConstructionDisplaceGenus | 건설/경로/배치가 공유하는 밀어내기 장르 | 실제 현재값 비교 필요 |
| emptyCarrierType | 00541344 | u32 | EmptyCarrierType | 파일 적재 이름표 밖의 빈 운반체 추가 TYPE | 실제 현재값 비교 필요 |
| freeTechnologyType | 005412bc | u32 | FreeTechnologyType | 현재 무료 기술 TYPE | 실제 현재값 비교 필요 |
| templeProductType | 0054126c | u32 | TempleProductType | 신전의 현재 기본 제품 TYPE | 실제 현재값 비교 필요 |
| bombFlareType | 00541200 | u32 | BombFlareType | 폭탄의 현재 방향 플레어 TYPE | 실제 현재값 비교 필요 |
| fenceMarkerType | 005411c0 | u32 | FenceMarkerType | 배리어의 현재 내부 표식 TYPE | 실제 현재값 비교 필요 |
| fenceShieldType | 00541300 | u32 | FenceShieldType | 현재 배리어 포스 필드 TYPE | 실제 현재값 비교 필요 |
| sunAviaryProcessType | 005410f0 | u32 | SunAviaryProcessType | 훨리베이스의 현재 프로세스 TYPE | 실제 현재값 비교 필요 |
| windAviaryProcessType | 0054115c | u32 | WindAviaryProcessType | 데빌메이커의 현재 프로세스 TYPE | 실제 현재값 비교 필요 |
| rainAviaryProcessType | 00541160 | u32 | RainAviaryProcessType | 맨 오 워 메이커의 현재 프로세스 TYPE | 실제 현재값 비교 필요 |
| emptyGeyserType | 005411a8 | u32 | EmptyGeyserType | 고갈된 간헐천의 현재 TYPE | 실제 현재값 비교 필요 |
| firstLocalGeyserQuantity | 00540bd4 | i32 | FirstLocalGeyserQuantity | Player1~4의 현재 지역 간헐천 요청 수 | 실제 현재값 비교 필요 |
| lastLocalGeyserQuantity | 00540bd8 | i32 | LastLocalGeyserQuantity | Player5~8의 현재 지역 간헐천 요청 수 | 실제 현재값 비교 필요 |
| islandDropBlocked | 0054db84 | u32 | IslandDropBlocked | 로딩 깊이와 별개인 섬 정리 억제 DWORD | 실제 현재값 비교 필요 |
| islandStumpType | 005411d8 | u32 | IslandStumpType | 섬 정리 때 비교하는 그루터기 역할의 현재 TYPE | 실제 현재값 비교 필요 |
| quickBuild | 0055a49c | u32 | QuickBuild | 일반 건설의 현재 즉시 완료 DWORD | 실제 현재값 비교 필요 |
| quickVortex | 0055a498 | u32 | QuickVortex | 신전 건설의 현재 즉시 완료 DWORD | 실제 현재값 비교 필요 |
| developerCombatResizeCommand | 0054288c | u32 | DeveloperCombatResizeCommand | 개발자 전투 패널 크기 변경의 현재 입력 명령 | 실제 현재값 비교 필요 |
| developerScatterRow | 005326d8 | i32 | DeveloperScatterRow | 개발자 객체 분산 생성의 현재 행 번호 | 실제 현재값 비교 필요 |
| rainCannonType | 0054125c | u32 | RainCannonType | 아이스 캐논의 현재 원문 역할 TYPE | 실제 현재값 비교 필요 |
| thunderCannonType | 00541264 | u32 | ThunderCannonType | 썬더 캐논의 현재 역할 TYPE | 실제 현재값 비교 필요 |
| puzzlePieceType | 00541204 | u32 | PuzzlePieceType | 현재 퍼즐 조각 TYPE | 실제 현재값 비교 필요 |
| windBlockerType | 00541290 | u32 | WindBlockerType | 현재 윈드 배리어 TYPE | 실제 현재값 비교 필요 |
| processFormType | 00541078 | u32 | ProcessFormType | 공통 Process 부모 Create/Take TYPE | 실제 현재값 비교 필요 |
| dependFormType | 00541074 | u32 | DependFormType | 감시 쌍 Create 와 검색 TYPE | 실제 현재값 비교 필요 |
| gumpFormType | 0054107c | u32 | Storage.containedGumpType | contained 해제 UI 검색이 종속 raw TYPE BYTE 와 비교하는 현재 Form TYPE | 실제 현재값 비교 필요 |
| contentFormType | 00541088 | u32 | Gameplay.finder.containedType | 공통 부착 꼬리 진단·contained 부모 통지의 현재 내용물 Form TYPE | 실제 현재값 비교 필요 |
| contentUnpopEvent | 005427dc | u32 | Session.contentUnpopEvent / Storage.containedUiEvent | contained 해제가 큐에 넣는 내용물 변경(UpdateContents) 사건(Player 통지 005427bc 와 별개) | 실제 현재값 비교 필요 |
| sharedRegularProcessType | 00541164 | u32 | SharedRegularProcessType | 공유 예약 TYPE(일반 예약과 별개) | 실제 현재값 비교 필요 |
| processTypeEnd | 0054116c | u32 | ProcessTypeEnd | 프로세스 TYPE 상한(원문 signed 비교, 10+53) | 실제 현재값 비교 필요 |
| evilRayProcessType | 00541098 | u32 | EvilRayProcessType | 악마 광선 생성자 부착 TYPE | 실제 현재값 비교 필요 |
| particleSource | 00595128 | u32 | ParticleSource | 현재 파편 원천 DWORD(SID 로 줄이지 않음) | 실제 현재값 비교 필요 |
| flyerProcessType | 005410ec | u32 | FlyerProcessType | 비행 프로세스 생성/홈 조회 TYPE | 실제 현재값 비교 필요 |
| gunProcessType | 005410f8 | u32 | GunProcessType | 총 프로세스 신규 생성/전체 수신 TYPE | 실제 현재값 비교 필요 |
| fireAnimationProcessType | 005410fc | u32 | FireAnimationProcessType | 발사 애니메이션 프로세스 TYPE(전체 발사 수신 부모가 조회) | 실제 현재값 비교 필요 |
| rotateAnimationProcessType | 00541100 | u32 | RotateAnimationProcessType | 회전 애니메이션 프로세스 TYPE(발사와 별개인 장기 DWORD) | 실제 현재값 비교 필요 |
| daisProcessType | 00541158 | u32 | DaisProcessType | DaisProcess 수신 부착 TYPE | 실제 현재값 비교 필요 |
| altarType | 005412e8 | u32 | AltarType | 현재 제단 TYPE | 실제 현재값 비교 필요 |
| daisType | 005412ec | u32 | DaisType | 현재 다이스 TYPE | 실제 현재값 비교 필요 |
| priestType | 005412d0 | u32 | PriestType | 현재 사제 TYPE | 실제 현재값 비교 필요 |
| fakeSurfaceType | 005412e0 | u32 | FakeSurfaceType | Create 입구 진단이 읽는 TYPE | 실제 현재값 비교 필요 |
| runeType | 005412f0 | u32 | RuneType | 현재 룬 TYPE | 실제 현재값 비교 필요 |
| rainBlockerType | 005412a4 | u32 | RainBlockerType | 현재 레인 바리케이드 TYPE | 실제 현재값 비교 필요 |
| growingRainBlockerType | 005412b0 | u32 | GrowingRainBlockerType | 성장형 레인 바리케이드 TYPE | 실제 현재값 비교 필요 |
| nuggetType | 005412c0 | u32 | NuggetType | 현재 너겟 TYPE | 실제 현재값 비교 필요 |
| verifySid | 0054d4d8 | u32 | VerifySid | 공통 객체 수신의 현재 검증 SID | 실제 현재값 비교 필요 |
| previousVerifySid | 0054d4dc | u32 | PreviousVerifySid | 객체 검증의 이전 SID 순회 위치 | 실제 현재값 비교 필요 |
| supportTypeWas | 0054d4e4 | u32 | SupportTypeWas | 받침 상세가 읽는 이전 TYPE | 실제 현재값 비교 필요 |
| firstTimerFactoryType | 005411ac | u32 | FirstTimerFactoryType | Factory 최초 event2 가 읽는 TYPE | 실제 현재값 비교 필요 |
| secondTimerFactoryType | 005411b4 | u32 | SecondTimerFactoryType | Factory 최초 event1 이 읽는 TYPE | 실제 현재값 비교 필요 |
| outpostType | 00541250 | u32 | OutpostType | Factory 프레임·연구·업그레이드의 제외 TYPE | 실제 현재값 비교 필요 |
| terrainType | 005411dc | u32 | TerrainType | 현재 지면 TYPE | 실제 현재값 비교 필요 |
| edgeFarmType | 0054123c | u32 | EdgeFarmType | 가장자리 농장 TYPE | 실제 현재값 비교 필요 |
| worldGeyserMargin | 00542654 | i32 | WorldGeyserMargin | 전체/분할 간헐천 범위의 여백 | 실제 현재값 비교 필요 |
| subscriberMarker | 005467bc | u32 | SubscriberMarker | Subscriber 별도 표시 DWORD | 실제 현재값 비교 필요 |
| priestQuarterHp | 005ca8f0 | bool | PriestQuarterHp | 사제 1/4 HP 0/1(생성·HP·연소·정리 공유) | 실제 현재값 비교 필요 |

## Client Gameplay 필드 22개

| 필드 | 원문 주소 | 폭 | C++ 접근자 | 기능 | 판정 |
| --- | --- | --- | --- | --- | --- |
| manaRadius | 0052f488 | f32 | ManaRadius | Client 현재값 | 실제 현재값 비교 필요 |
| fullDeck | 0054db14 | u32 | FullDeck | Client 현재값 | 실제 현재값 비교 필요 |
| fortKeepGenus | 00542640 | u32 | FortKeepGenus | Client 현재값 | 실제 현재값 비교 필요 |
| stateAuxFC4 | 00594fc4 | u32 | StateAuxFC4 | Client 현재값 | 실제 현재값 비교 필요 |
| mapRevision | 005949d4 | u32 | MapRevision | Client 현재값 | 실제 현재값 비교 필요 |
| showGameTime | 00594fc0 | u32 | ShowGameTime | Client 현재값 | 실제 현재값 비교 필요 |
| battleClockStamp | 00594fb0 | u32 | BattleClockStamp | Client 현재값 | 실제 현재값 비교 필요 |
| battleClockOrigin | 00594fb4 | u32 | BattleClockOrigin | Client 현재값 | 실제 현재값 비교 필요 |
| drawWater | 0054d930 | u32 | DrawWater | Client 현재값 | 실제 현재값 비교 필요 |
| hideBuildings | 0059a8ac | u32 | HideBuildings | Client 현재값 | 실제 현재값 비교 필요 |
| denySalvage | 00595078 | i32 | DenySalvage | Client 현재값 | 실제 현재값 비교 필요 |
| denyAscend | 0059507c | i32 | DenyAscend | Client 현재값 | 실제 현재값 비교 필요 |
| patchDiagnostic | 005318ec | u32 | PatchDiagnostic | Client 현재값 | 실제 현재값 비교 필요 |
| patchSample | 00540cb8 | u32 | PatchSample | Client 현재값 | 실제 현재값 비교 필요 |
| worldCells | 00531928 | i32 | WorldCells | Client 현재값 | 실제 현재값 비교 필요 |
| gameServerPort | 005318e8 | u32 | GameServerPort | Client 현재값 | 실제 현재값 비교 필요 |
| localAddress | 005953fc | u32 | LocalAddress | Client 현재값 | 실제 현재값 비교 필요 |
| drawHash | 0054d91c | u32 | DrawHash | Client 현재값 | 실제 현재값 비교 필요 |
| drawFire | 0054d920 | u32 | DrawFire | Client 현재값 | 실제 현재값 비교 필요 |
| drawSpot | 0054d924 | u32 | DrawSpot | Client 현재값 | 실제 현재값 비교 필요 |
| drawBoard | 0054d92c | u32 | DrawBoard | Client 현재값 | 실제 현재값 비교 필요 |
| fireMode | 00595144 | u32 | FireMode | Client 현재값 | 실제 현재값 비교 필요 |
