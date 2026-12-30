# 원본 클라이언트 폴더(assert 문자열의 ".\")의 모듈
# (ClientMain·UserInput·Gump 계열·Screen·Renderer·Sound·State·Mission 등)
# 다시 만든 파일을 아래 목록에 더한다. 파일 이름은 SOURCE_MAP.md 의 "cpppj 경로"를 따른다.
target_sources(netstorm PRIVATE ModInputBoundary.cpp ModInputBoundary.h) # 공통 모드의 값 사본/출력을 원래 입력 FIFO에 검증해 넣는다.
target_sources(netstorm PRIVATE ModSessionRunner.cpp ModSessionRunner.h) # 미션별 VM/사건 phase/다음 입력 예약과 시계 보유를 소유한다.
target_sources(netstorm PRIVATE ClientMods.cpp ClientMods.h) # 같은 실제 Client/Session 값과 원래 입력/시계 경계를 연결한다.
target_sources(netstorm PRIVATE ClientModManager.cpp ClientModManager.h) # Options 관리와 비실행 저장/다음 미션 설정을 연결한다.
target_sources(netstorm PRIVATE ModLanAdmission.cpp ModLanAdmission.h) # 원본 TCP/type1 전의 분리된 MOD 합의와 부분 송수신 상태다.
target_sources(netstorm PRIVATE ModLanSnapshot.cpp ModLanSnapshot.h) # 대기실의 검증 원문/신뢰 자료를 게임 요청까지 고정한다.
target_sources(netstorm PRIVATE ModLanBattle.cpp ModLanBattle.h) # 실제 게임의 합의 seed/역할/로컬 오류 수명만 소유한다.
target_sources(netstorm PRIVATE ModGameClock.cpp ModGameClock.h) # Native 역행 보정을 MOD 세션의 단조 공개 시각과 분리한다.
target_link_libraries(netstorm PUBLIC comdlg32) # 명시 파일 가져오기에 Windows 기본 파일 선택기를 사용한다.
target_sources(netstorm PRIVATE
    ResetAllSettings.cpp ResetAllSettings.h # 15차: 사용자 설정·진행의 명시 파일 초기화와 안전 경계다.
    NativeConstructionPacketReceivers.cpp NativeConstructionPacketReceivers.h #같은 실제 건설계8F의 장기 기본표와 Native Session 대여다.
    NativeLoginPacketReceivers.cpp NativeLoginPacketReceivers.h #실제 Login/연결15행과 기존67h·Chat의 같은 F 대여다.
    NativeGameplayPacketReceivers.cpp NativeGameplayPacketReceivers.h #남은26F의 같은 본문과 Native 대여다.
    NativeCarrierPacketReceivers.cpp NativeCarrierPacketReceivers.h #동맹/Carrier/의식15F의 같은 본문과 현재 Session 대여다.
    ClientConstructionGem.cpp #같은장기Deck/제외목록/난수와실제오벨리스크보상을연결한다.
    ClientConstructionRegions.cpp #같은섬/Player/투표/도장과신전부모를World없이공유한다.
    ClientConstructionRandomPlacement.cpp #실제단일난수배치와오벨리스크배치부모를장기로공유한다.
    ClientConstructionPlacement.cpp #같은실제장기상태로완전한게임MayPlace를구성한다.
    RawSurfaceAssetDeletion.cpp AssetDeletionVtables.inc #실제83VT의Pre/Post/부모통지를같은장기삭제몸체에연결한다.
    RawSurfaceAssetNotice.cpp #실제세홈통지는장기같은Host의현재필드와기존본문을공유한다.
    RawSurfaceFrameRegular.cpp #두실제프레임Regular와현재TYPE방향/클러스터수를World없이공유한다.
    RawSurfaceBomb.cpp # 공통 주문 Regular의 같은 장기 본문/현재 전역과 실제 큰 후단을 공유한다.
    RawSurfaceContent.cpp # 같은 Content 정렬/Regular/수명과 현재 전역·장치를 장기 공유한다.
    RawSurfaceDepend.cpp # 같은 현재 공장/TYPE·감시 쌍·가상 통지와 삭제를 장기 Storage에 연결한다.
    RawSurfaceGump.cpp # 실제 UI 등록표/owner 수명과 같은 현재 공장/가상 삭제를 장기 Gump에 연결한다.
    RawSurfaceIce.cpp #같은현재TYPE/Host/물리로전체아이스파괴와성장을World없이연결한다.
    RawSurfaceFence.cpp #같은현재TYPE/Player/Host로전체펜스이웃/표식/연결선/재생성/수명을공유한다.
    RawSurfaceBalloon.cpp # 실제 그림자·현재 TYPE·Carrier 부모와 Cloud Floater 주기를 같은 장기 저장소에 연결한다.
    RawSurfaceRegistryDeletion.cpp # 현재 Player 기록과 거주 구역·Dude 목록의 실제 고유 삭제를 장기 저장소에 연결한다.
    RawSurfacePriestDeletion.cpp # 사제 전처리와 현재 TYPE/역할의 실제 보호막 조회를 장기로 공유한다.
    RawSurfaceDaisDeletion.cpp # 다이스/제단 네 고유 삭제를 실제 현재 Player·역할·공통 부모에 장기로 연결한다.
    NativeFortSnapshot.cpp NativeFortSnapshot.h NativeFortPreparation.cpp NativeFortPreparation.h # 같은 장기 저장소에 Fort 저장과 진입 준비를 연결한다.
    NativeFortSaveVirtual.cpp NativeFortSaveVirtual.h #같은 장기 물리의 저장/보상 가상 조회를 실제 호출자가 공유한다.
    ClientChatPacketReceiver.cpp ClientChatPacketReceiver.h #현재 Client의41h 장기 중계와 현재 Chat 수신을 연결한다.
    ClientMetaPacketReceivers.cpp ClientMetaPacketReceivers.h #장기 Client의 Meta 8F·현재 표시/NSInfo를 공통 기본표에 설치한다.
    ClientPacketSources.cpp ClientPacketSources.h # actual connection/device/network와 선택Metaowner를 Runtime 없이 인계한다.
    NativeShapeFile.cpp NativeShapeFile.h # 실제SHP의같은map/view와자산수명을연결한다.
    ReadOnlyFileMap.cpp ReadOnlyFileMap.h # 원문 SHP의 직접 읽기전용 파일 매핑 부모다.
    NativeFontCacheFile.cpp NativeFontCacheFile.h # 현재 FontStore의 ACP/VFS·순차 캐시 저장을 연결한다.
    FontCacheFile.cpp FontCacheFile.h # 글꼴 캐시의 순차 읽기/쓰기와 부분 설치·File 정리 부모다.
    XlatFileRead.cpp XlatFileRead.h # 같은7칸 설치/정규화 File 수명과 닫은 뒤 기존 파서를 연결한다.
    PaletteFileRead.cpp PaletteFileRead.h # 현재 FILE과 직접 팔레트 쓰기를 같은 Screen 적용 수명에 연결한다.
    ObjectOwnerCommands.cpp ObjectOwnerCommands.h # 일반 SetOwner와 편집 우클릭의 실제 Player Core 선택이다.
    # 모든 Template reader와 새 맵 초기화가 같은 Client 수명의 이름표를 빌린다.
    ClientTemplateSectionNames.cpp ClientTemplateSectionNames.h
    TitleBitmapLifetime.cpp TitleBitmapLifetime.h ClientTitleBitmaps.cpp ClientTitleBitmaps.h # startup42의같은8칸/WM_PAINT/표시·반납이다.
    # 신규 manager의 실제 할당/생성/작업 파일/소멸/초기화 장치를 연결한다.
    NewFortManagerDevices.cpp NewFortManagerDevices.h
    EditorIslandDialog.cpp EditorIslandDialog.h EditorIslandDrag.cpp EditorIslandDrag.h # 실제 섬 추가 명령과 전용 창 드래그 입력이다.
    EditorIslandBitmap.cpp EditorIslandBitmap.h # 실제 Context/Growth/로컬 난수와 보호 SHP0 텍스처를 연결한다.
    RawImage.cpp RawImage.h # 실제 bitmap 소비/crop/동적 VFX 인코딩과 Image 복사/소멸이다.
    MetaImageGump.cpp MetaImageGump.h # 동적 Image 전용 생성/크기/부착/출력이다.
    MetaImageList.cpp MetaImageList.h # 실제21칸 후보의 배치/적중/선택/삭제다.
    EditorIslandLayout.cpp EditorIslandLayout.h # 섬 추가 창의 현재 자식 배치/격자 미리보기다.
    EmbeddedTell.cpp EmbeddedTell.h # 섬 추가 창에 붙는 원본 HtmlBody 설명 조회/serial 반환이다.
    EditorIslandWindow.h # 같은 실제 창 필드와 Client/Session 장치의 수명 계약이다.
    # State 부모의 실제 AI/Deck/Kernel 증빙을 Core0 뒤 Session 반납으로 연결한다.
    ClientStateRuntimeRetirement.cpp ClientStateRuntimeRetirement.h
    ClientStateWorldCleanup.cpp ClientStateWorldCleanup.h
    # 기존 Editor checkpoint 이후의 실제 State/입력 고리와 장치 순서를 연결한다.
    ExistingEditorAfterCheckpoint.cpp ExistingEditorAfterCheckpoint.h
    # 실제게임메뉴부모·명령ID와Tell지역param파서를같은Client/Session에연결한다.
    RawGameMenuBar.cpp RawGameMenuBar.h RawGameMenus.cpp RawGameMenus.h
    GameMenuCommands.cpp GameMenuCommands.h TellParameters.cpp TellParameters.h
    GameMenuActions.cpp GameMenuActions.h MessageGump.cpp MessageGump.h
    ViewKeyInput.cpp ViewKeyInput.h # 원본 F2/F3의 정지 전후 표시 효과와 실제 큐다.
    GifScreenshot.cpp GifScreenshot.h # Shift F7의 원문 번호/설정/잠금과8비트 GIF 저장이다.
    DialogExitCommand.cpp DialogExitCommand.h
    # 원본 창 경계의 Alt/Ctrl 폴링과 재진입 좌우 release 보정을 같은 입력 큐에 연결한다.
    GumpPointerBoundary.cpp GumpPointerBoundary.h
    MissionLoadingMessage.cpp MissionLoadingMessage.h
    # 원본 HUD의 divider 생성·슬레이브 재배치·지도 영역과 공통 입력 드래그 본체다.
    HudDock.cpp HudDock.h HudDividerInput.cpp HudDividerInput.h
    # 현재 미션 F8/First의 같은 입력 큐와 원본 안내 재표시를 연결한다.
    MissionGuideInput.cpp MissionGuideInput.h
    FinalCampaignEnding.cpp FinalCampaignEnding.h # 승인된 최종 승리 전용 그림/입력 수명이다.
    DifficultyUnlockPersistence.cpp DifficultyUnlockPersistence.h # 공식 결과를 사용자 해금 설정에 연결한다.
    # 실제 Guide 순번과 월드 진입 Pause/얇은 가상 단계를 현재 Client 수명에 연결한다.
    MissionLifecycle.cpp MissionLifecycle.h
    TutorialInit.cpp TutorialInit.h
    MissionFortRequest.cpp MissionFortRequest.h
    CampaignTemplateStorage.cpp CampaignTemplateStorage.h
    FortTypeConversionStorage.cpp FortTypeConversionStorage.h
    SoloMapCatalog.cpp SoloMapCatalog.h
    TellMapMenus.cpp TellMapMenus.h
    EditorFiles.cpp EditorFiles.h
    # 현재 Fort 설정 경로를 같은 보호된 작업본 파일 장치에 연결한다.
    EditorFortFileDevices.cpp EditorFortFileDevices.h
    # 실제 Chat 할당과 현재 CoreData/캐시의 주소 수명을 서로 분리해 소유한다.
    ClientChatManagerGlobals.cpp ClientChatManagerGlobals.h
    ClientCoreDataGlobals.cpp ClientCoreDataGlobals.h
    # 실제 Guide의 시작/분기/재시작/종료 교체와 원본 제어 사건을 연결한다.
    GuideMissionTransitions.cpp GuideMissionTransitions.h
    # 실제 초기화의 기술 허용 목록을 건설/생산의 동일 금지 표에 적용한다.
    MissionTechnology.cpp MissionTechnology.h
    # 전체 지식 창과 Factory가 같은 원본 행/CRT 정렬을 사용하고 실제 메뉴 카드를 작성한다.
    KnowledgeSort.cpp KnowledgeSort.h RawKnowledgeMenu.cpp RawKnowledgeMenu.h
    ThemeTechnologyCommand.cpp ThemeTechnologyCommand.h
    DialogCommandLifetime.cpp DialogCommandLifetime.h
    # 실제 Client 수명의 원본 100기록 채팅 채널을 공유한다.
    RawChatChannels.cpp RawChatChannels.h
    ChatRecipients.cpp ChatRecipients.h # Console/Chat의 같은 원문 대상 이름 검사다. 송수신은 하지 않는다.
    DialogBodyLayout.cpp DialogBodyLayout.h
    RawCampaignLifetimeBindings.cpp RawCampaignLifetimeBindings.h
    HtmlTextParser.cpp HtmlTextParser.h
    HtmlConditionEffect.cpp HtmlConditionEffect.h
    ScriptCommand.cpp ScriptCommand.h
    MessageBoard.cpp MessageBoard.h WarningMessages.cpp WarningMessages.h
    ClientAudio.cpp
    RawCampaignArcherBindings.cpp RawCampaignArcherBindings.h
    RawCampaignHitBindings.cpp RawCampaignHitBindings.h
    RawCampaignSession.cpp RawCampaignSession.h
    RawCampaignConstructionBindings.cpp RawCampaignConstructionBindings.h
    # 같은 Player/Factory 목록과 실제 Deck으로 생산 가능 항목을 재계산한다.
    RawCampaignProductionBindings.cpp RawCampaignProductionBindings.h
    # 실제 미션 Start의 같은 Script/Player/SP/기술/AI 설정을 연결한다.
    RawCampaignMissionStartBindings.cpp RawCampaignMissionStartBindings.h
    # 테스트 전용 캠페인 자동 플레이(--test-* 명령줄 옵션: 아군 AI·아군/적 난이도·시작 SP)다(2026-11-14 추가).
    CampaignTestPlay.cpp CampaignTestPlay.h
    # 테스트 전용 관전 카메라 판단기(전투/희생 의식 위치로 화면 이동)다(2026-11-14 추가).
    CampaignTestSpectator.cpp CampaignTestSpectator.h
    # Early1의 같은 실제 프레임/입력/장부와 안내 정지를 연결한다.
    RawCampaignTutorialOneBindings.cpp RawCampaignTutorialOneBindings.h
    CampaignClientServices.cpp CampaignClientServices.h
    ClientAudio.h
    ClientMain.cpp
    ClientMain.h
    VFXDraw.cpp VFXDraw.h
    VFXTransform.cpp VFXTransform.h
    Screen.cpp Screen.h
    PaletteColors.cpp PaletteColors.h
    PaletteFlash.cpp PaletteFlash.h
    ThunderProcess.cpp ThunderProcess.h
    GameAssets.cpp GameAssets.h
    AiTypeRequiredEnergy.cpp AiTypeRequiredEnergy.h
    PriestPlacementAssets.cpp PriestPlacementAssets.h
    Mission.cpp Mission.h
    WindowTitle.cpp WindowTitle.h
    CameraHome.cpp CameraHome.h
    InputEvent.cpp InputEvent.h
    Renderer.cpp Renderer.h
    DrawSort.cpp DrawSort.h
    DrawSubmission.cpp DrawSubmission.h
    SquidRenderer.cpp SquidRenderer.h
    ConstructionVisualRenderer.cpp ConstructionVisualRenderer.h
    BitmapFont.cpp BitmapFont.h
    Cursor.cpp Cursor.h
    GifImage.cpp GifImage.h
    GifFileRead.cpp GifFileRead.h # Native GIF의 정확한 입력/치수/Decode-before-close 부모다.
    DialogScript.cpp DialogScript.h
    Gump.cpp Gump.h
    RawButtonControls.cpp RawButtonControls.h
    GumpCollection.cpp GumpCollection.h
    GumpDraw.cpp GumpDraw.h
    GumpCreate.cpp GumpCreate.h
    GumpTree.cpp GumpTree.h
    GumpLifetime.cpp GumpLifetime.h
    GumpEvents.cpp GumpEvents.h
    GumpInput.cpp GumpInput.h
    GumpFrame.cpp GumpFrame.h
    ButtonGump.cpp ButtonGump.h
    StoneButtonGump.cpp StoneButtonGump.h
    GumpBackgroundCreate.cpp GumpBackgroundCreate.h
    GumpBackgroundDraw.cpp GumpBackgroundDraw.h
    GumpHelp.cpp GumpHelp.h
    GumpText.cpp GumpText.h
    GumpTextDraw.cpp GumpTextDraw.h
    MenuGump.cpp MenuGump.h
    MenuGumpLayout.cpp MenuGumpLayout.h
    GumpDecoration.cpp GumpDecoration.h
    MenuGumpWidgets.cpp MenuGumpWidgets.h
    RawPriestMenu.cpp RawPriestMenu.h
    RawObjectMenu.cpp RawObjectMenu.h
    RawCarrierMenu.cpp RawCarrierMenu.h
    RawPlayerMenu.cpp RawPlayerMenu.h
    GumpFormBinding.cpp GumpFormBinding.h
    MenuGumpInput.cpp MenuGumpInput.h
    MenuGumpDraw.cpp MenuGumpDraw.h
    MenuGumpControls.cpp MenuGumpControls.h
    StyleText.cpp StyleText.h
    StyleTextMarkup.cpp StyleTextMarkup.h
    StyleTextBuffer.cpp StyleTextBuffer.h
    TextGump.cpp TextGump.h
    ScrollGump.cpp ScrollGump.h
    VFXLine.cpp VFXLine.h
    ScrollGumpWidgets.cpp ScrollGumpWidgets.h
    ScrollingTextGumpWidgets.cpp ScrollingTextGumpWidgets.h
    ScrollingTextGumpMarkup.cpp ScrollingTextGumpMarkup.h
    Markup.cpp Markup.h
    TileGroupCollection.cpp TileGroupCollection.h
    ObjectCollection.cpp ObjectCollection.h
    PreviewCollection.cpp PreviewCollection.h
    PreviewDraw.cpp PreviewDraw.h
    SpriteDraw.cpp SpriteDraw.h
    GumpVisual.cpp GumpVisual.h
    GumpBackground.cpp GumpBackground.h
    PaletteShade.cpp PaletteShade.h
    State.cpp State.h
    UberGump.cpp UberGump.h
    UberRootGump.cpp UberRootGump.h
    GameWorld.cpp GameWorld.h
    RawSurfaceWorld.cpp RawSurfaceWorld.h
    RawSurfaceStorage.cpp
    RawSurfaceLifetime.cpp #같은 현재 표면/다리 가상 삭제와 실제 큰 효과의 짧은 대여다.
    RawSurfaceDamageable.cpp #같은 장기 피해가능 객체와 간헐천 전/후처리의 실제 owner다.
    RawSurfaceDeletion.cpp #같은 현재 장기 공통 삭제와 실제 UI/소리/AI를 연결한다.
    RawSurfaceReward.cpp #같은 장기 HP/보상과 실제 SP·현재 모드 장치를 공유한다.
    ClientGameplayGlobals.cpp ClientGameplayGlobals.h ProductionControlContext.h
    ClientConstructionGlobals.cpp ClientConstructionGlobals.h ClientConstructionDevices.cpp #같은 장기 건설 본체/현재 Client 장치를 World 없이 연결한다.
    ClientNsInfoGlobals.cpp ClientNsInfoGlobals.h RawNsInfoContext.h
    HudNsInfo.cpp HudNsInfo.h HudNsInfoCreate.cpp HudNsInfoCreate.h
    ChatWindow.cpp ChatWindow.h HudChatGeometry.cpp HudChatGeometry.h
    ChatNameCompletion.cpp ChatNameCompletion.h
    TextEntryGump.cpp TextEntryGump.h TextEntryBuffer.cpp TextEntryBuffer.h
    RawTerrainWorldBinding.cpp RawTerrainWorldBinding.h
    RawNormalTerrainWorldBinding.cpp RawNormalTerrainWorldBinding.h
    RawFortWorldLoadBinding.cpp RawFortWorldLoadBinding.h
    RawShapeToBuffer.cpp RawShapeToBuffer.h
    RawObjectHit.cpp RawObjectHit.h
    # 같은 raw 피해객체와 실제 SHP에서 Burning 프레임의 최초 이미지를 얻는다.
    BurningFrameCapture.cpp BurningFrameCapture.h
    RawPriestWorldBindings.cpp RawPriestWorldBindings.h
    # 실제 Player 신전 기록과 같은 Core의 자산/사제 경로를 공유하는 캠페인 연결부다.
    RawCampaignAssetBindings.cpp RawCampaignAssetBindings.h
    RawCampaignOwnership.cpp RawCampaignOwnership.h
    RawCampaignWorldRuntime.cpp RawCampaignWorldRuntime.h
    RawCampaignPathBindings.cpp RawCampaignPathBindings.h
    RawCampaignMotionBindings.cpp RawCampaignMotionBindings.h
    RawCampaignGunQueries.cpp RawCampaignGunQueries.h
    UserInput.cpp UserInput.h
    Sound.cpp Sound.h
    SoundDevice.cpp SoundDevice.h
    SoundMusic.cpp SoundMusic.h
    SoundMusicFile.cpp SoundMusicFile.h
    SoundMusicSelection.cpp SoundMusicSelection.h
    SoundMusicRuntime.cpp SoundMusicRuntime.h
    SoundSceneMusic.cpp SoundSceneMusic.h
    SceneMusicWorld.cpp SceneMusicWorld.h # 장면 음악이 곡을 고를 때 묻는 희생 의식·대기실 조회다.
    SoundProcess.cpp SoundProcess.h
    RawCursorDrop.cpp RawCursorDrop.h
    RawCursorReturnPiece.cpp RawCursorReturnPiece.h
)
# 원본처럼 Win32 GDI·멀티미디어 타이머를 직접 쓴다(Screen·ClientMain).
# 시작 로딩의 실제 Windows 합성 표시 완료를 기다리는 DwmFlush를 연결한다.
target_link_libraries(netstorm PUBLIC user32 gdi32 winmm dwmapi)

# 실제 입자 색 할당/인접 메모리와 같은 캠페인의 Renderer/VFX 출력을 연결한다.
target_sources(netstorm PRIVATE ParticlePaletteMemory.cpp ParticlePaletteMemory.h RawCampaignParticles.cpp RawCampaignParticles.h)
# 실제 소유자 색표/색 변환 RLE를 같은 캡처 저장소에 연결한다.
target_sources(netstorm PRIVATE OwnerColorMaps.h OwnerColorMaps.cpp VFXMappedDraw.h VFXMappedDraw.cpp)
target_sources(netstorm PRIVATE OwnerColorTableState.h OwnerColorTableState.cpp) # 원문43bc40/43be30과 단일 현재 owner 표다.
# 사제 건설 선택과 내려놓기의 취득/취소·임시 객체 수명을 공유한다.
target_sources(netstorm PRIVATE RawCursorLifecycle.h RawCursorLifecycle.cpp)
target_sources(netstorm PRIVATE RawCursorPlacement.h RawCursorPlacement.cpp)
target_sources(netstorm PRIVATE RawCursorPreviews.h RawCursorPreviews.cpp)
target_sources(netstorm PRIVATE RawCursorPosition.h RawCursorPosition.cpp)
# 같은 실제 Client Gump 트리에 메뉴·장식·제목·Slider를 조립한다.
target_sources(netstorm PRIVATE RawMenuControls.h RawMenuControls.cpp)

# 실제 운반물 위치와 발자국 탐색을 같은 메뉴/배치 파이프라인에 연결한다.
target_sources(netstorm PRIVATE RawCarrierDropPoint.h RawCarrierDropPoint.cpp)
# 실제 폭발 효과를 같은 월드의 기존 피해/지면/다리 처리기에 연결한다.
target_sources(netstorm PRIVATE RawBombBlastBindings.h RawBombBlastBindings.cpp)

# 공통 객체 메뉴 Open과 원본의 객체 중심 위치 계산을 연결한다.
target_sources(netstorm PRIVATE RawObjectMenuOpen.h RawObjectMenuOpen.cpp)

# 원본객체메뉴의4인자제목/현재상태정보를복원한다.
target_sources(netstorm PRIVATE RawObjectMenuInfo.h RawObjectMenuInfo.cpp)

# 실제 객체 메뉴의 원본 VT 슬롯과 Client/Session/입력 연결을 사용한다.
target_sources(netstorm PRIVATE RawObjectMenuSlots.h RawObjectMenuSlots.cpp ObjectMenuSlots.inc CampaignObjectMenuClient.h CampaignObjectMenuClient.cpp)
target_sources(netstorm PRIVATE RawObjectMenuVariants.h RawObjectMenuVariants.cpp) # 실제 여덟 파생 우클릭 작성기다.

# 원본 비용 표시를 같은 TextGump/게임 시계/등록표에 연결한다.
target_sources(netstorm PRIVATE FloatingSpGump.h FloatingSpGump.cpp)

# 실제 생산 격자와 내용물 항목의 원본 생성/배치/통지를 복원한다.
target_sources(netstorm PRIVATE InventoryGump.h InventoryGump.cpp)

# 생산 아이콘의 실제 SHP Gump와 VFX 출력/투명 적중을 연결한다.
target_sources(netstorm PRIVATE ImageGump.h ImageGump.cpp)

# 실제 생산 내용물 항목의 자식 배치·입력·장식·비용을 복원한다.
target_sources(netstorm PRIVATE InventoryItemGump.h InventoryItemGump.cpp)

# 같은 생산 실패 안내 파생을 공통 Gump 트리에 연결한다.
target_sources(netstorm PRIVATE ProductionHintGump.h ProductionHintGump.cpp)

# 실제 생산 항목 우클릭 정보 작성기를 연결한다.
target_sources(netstorm PRIVATE InventoryAboutMenu.h InventoryAboutMenu.cpp)

# 실제 Quick Help 요청의 주제/이력/창·가상 부착 계층을 복원한다.
target_sources(netstorm PRIVATE QuickHelpRequest.h QuickHelpRequest.cpp)
# 실제 전용 도움말 창의 재사용·이력/팝업 상태·전체 입력 분배를 복원한다.
target_sources(netstorm PRIVATE QuickHelpControl.h QuickHelpControl.cpp)
# 실제 전용 Help의 주제/TYPE 정보·링크 저장소와 마나 그림 문자를 기존 HTML에 연결한다.
target_sources(netstorm PRIVATE QuickHelpHtml.h QuickHelpHtml.cpp HtmlLinkText.h HtmlLinkText.cpp)
# 실제 전용 Help의 전체 생성/배치/본문·그림 갱신과 HTML 부모를 같은 기존 Gump에 연결한다.
target_sources(netstorm PRIVATE QuickHelpWindow.h QuickHelpWindow.cpp HtmlBodyGump.h HtmlBodyGump.cpp)
# 실제 고정 색상 입력과 초기 say를 보존하는 같은 Client 명령 표를 등록한다.
target_sources(netstorm PRIVATE ClientColorSortInput.h ClientColorSortInput.cpp
    RawDotCommandRegister.h RawDotCommandRegister.cpp ClientDotCommandGlobals.h ClientDotCommandGlobals.cpp)
# 편집 맵의 pending 이름과 다음 State 덮어쓰기 및 전투 Fort 보존 순서다.
target_sources(netstorm PRIVATE FortSelection.h FortSelection.cpp)
# Client와 모든 Session이 같은 Subscriber 주소 및 할당 입력 장치를 빌린다.
target_sources(netstorm PRIVATE ClientSubscriberGlobals.h CurrentAllocationBytes.h)
# 실제 Player/factory 할당과 세션 고정뷰의 수명 관문을 단일 Client에 둔다.
target_sources(netstorm PRIVATE ClientPlayerRecords.h ClientPlayerRecords.cpp)

# 실제 편집 메모리와 공통 UI 조립 계층을 함께 빌드한다.
target_sources(netstorm PRIVATE TextEntryStorage.cpp TextEntryStorage.h RawTextEntryContext.h RawTextEntryControls.cpp RawTextEntryControls.h)

# 실제 Client 수명의 Chat 전역과 공통 UI 전체 공장을 빌드한다.
target_sources(netstorm PRIVATE ClientChatWindowGlobals.h RawChatWindowContext.h RawMenuChat.inc)

# 원본 Uber의 BackgroundGif 자식을 실제 공통 UI에 연결한다.
target_sources(netstorm PRIVATE BackgroundGifGump.h BackgroundGifGump.cpp RawBackgroundGifControls.h RawBackgroundGifControls.cpp)

# 같은 Client 전역과 HTML 부모의 실제 생성/본문/제어 수명을 공통 UI에 조립한다.
target_sources(netstorm PRIVATE HtmlWindowGump.cpp HtmlWindowGump.h ClientHtmlWindowGlobals.h RawHtmlWindowContext.h RawMenuHtml.inc RawMenuLoading.inc)

# 실제 HTML 전체 Fit의 폭/높이·메뉴·버튼·가상 부착을 원문 순서로 계산한다.
target_sources(netstorm PRIVATE HtmlWindowFit.cpp HtmlWindowFit.h)

# 실제 HTML 메타의9종 우선순위/원시 캡처·버퍼/현재 명령과 UI 효과를 연결한다.
target_sources(netstorm PRIVATE HtmlWindowMetadata.cpp HtmlWindowMetadata.h)
target_sources(netstorm PRIVATE HtmlWindowFactory.cpp HtmlWindowFactory.h) # 원문 전체 HTML 생성과 같은 두 번 파서·메타·모달 순서다.
target_sources(netstorm PRIVATE TellSection.cpp TellSection.h) # 현재 Tell 이름/이전 이름과 등록 객체·미션·매번 새 tell 조회다.
target_sources(netstorm PRIVATE TellFileMenus.cpp TellFileMenus.h) # 원문 @/# 파일 Config의 등록·정렬과 실제 행 작성 수명이다.

# 실제 State3와 편집 저장·이름 모달·World 없는 생산 덱·Tips 입력을 공통 Client에 연결한다.
target_sources(netstorm PRIVATE NativeMainMenuState.cpp NativeMainMenuState.h
    EditorSaveGoMain.cpp EditorSaveGoMain.h ClientProductionSync.cpp ClientProductionSync.h
    SaveFortNameDialog.cpp SaveFortNameDialog.h RawMenuSaveFort.inc TellTip.cpp TellTip.h)
target_sources(netstorm PRIVATE SavedStateFiles.cpp SavedStateFiles.h ../o/Win32FileError.cpp ../o/Win32FileError.h) # 현재 설치의 저장파일 정리와 원문 CRT 오류 매핑이다.

# 실제 편집 작업본의 목록/읽기와 공통 문자 UI의 원문 CF_TEXT 장치를 연결한다.
target_sources(netstorm PRIVATE EditorMapCatalogFiles.cpp EditorMapCatalogFiles.h TextClipboard.cpp TextClipboard.h)

# 원본 편집 테스트의 저장/Guide 교체/복귀 예약 순서를 같은 미션 수명 하위와 조립한다.
target_sources(netstorm PRIVATE EditorTestBattle.cpp EditorTestBattle.h)

# 송금 메뉴와 원본 숫자 창이 같은 현재 SP/AI 지갑/입력 순서를 사용한다.
target_sources(netstorm PRIVATE SendMoneyInput.cpp SendMoneyInput.h)

# 같은실제로그버퍼/스트림을출력콜백뒤다시조회하는원문몸체다.
target_sources(netstorm PRIVATE RawTraceLog.cpp RawTraceLog.h)

# 객체덤프의같은현재trace/슬롯과두파일단계의정상/typed복귀순서다.
target_sources(netstorm PRIVATE RawObjectDump.cpp RawObjectDump.h)

# 같은파일의wt출력→바이너리재쓰기와실제CRT로그장치를제공한다.
target_sources(netstorm PRIVATE ObjectDumpDisk.cpp ObjectDumpDisk.h)
target_sources(netstorm PRIVATE ClientDiagnostics.cpp ClientDiagnostics.h) # 실제 Client/선택/F7에 같은 진단 부품을 연결한다.
target_sources(netstorm PRIVATE ClientOptionsFile.cpp ClientOptionsFile.h) # 원문 설정 바이트와 UTF-8 설치 경로의 호환 저장을 분리한다.
target_sources(netstorm PRIVATE ClientOptionsDisk.cpp ClientOptionsDisk.h ClientOptionsSaveIO.h ClientColorMapFile.cpp) # 실제 설정 저장 경계와 사용자Cache의 원문9색표 파일 수명을 연결한다.
target_sources(netstorm PRIVATE NativeIntroState.cpp NativeIntroState.h) # 새 설치도 원문 State39/40/41을 거쳐 메뉴에 도달한다.
target_sources(netstorm PRIVATE NativeMetaState.cpp NativeMetaState.h SystemNewsTime.cpp SystemNewsTime.h) # State19 부모와 실제 서버별 뉴스 시각/수신 HTML을 복원한다.
target_sources(netstorm PRIVATE FortCoreDataLoad.cpp FortCoreDataLoad.h UberMeta.inc) #메타와 Session의 같은 Core 읽기/실제 State19 장치를 연결한다.
target_sources(netstorm PRIVATE RootServerEndpoint.cpp RootServerEndpoint.h MetaConnectionRuntime.cpp MetaConnectionRuntime.h) #서버 행/포트·실제 TCP10/11과 연결20~27/16h·1ch를 연결한다.
target_sources(netstorm PRIVATE TraceChat.cpp TraceChat.h) # 실제 공유 로그의 원문 Chat 전달 관문/문맥을 연결한다.

target_sources(netstorm PRIVATE RawDotCommandDispatch.cpp RawDotCommandDispatch.h) # 로컬 점 명령의 고정 문법/현재 표/콜백 뒤 검색 상태를 복원한다.

target_sources(netstorm PRIVATE RawChatSubmit.cpp RawChatSubmit.h) # 대상/본문 해석과 실제 수신자 배열의 중복·32슬롯 확장을 복원한다.
target_sources(netstorm PRIVATE RawChatFormat.cpp RawChatFormat.h) # 원문 format/back/front의 검색·80BYTE 캡처·manager/Config 쓰기를 복원한다.
target_sources(netstorm PRIVATE RawChatMessage.cpp RawChatMessage.h) # 일반 본문의 채널/이름/대상/스타일 조합과 say/wrapper를 원문 순서로 복원한다.

target_sources(netstorm PRIVATE CampaignGuideRelease.cpp CampaignGuideRelease.h) # 실제 Guide 소멸은 World·입력 수명과 분리해 같은 AI/Config 부모를 사용한다.
target_sources(netstorm PRIVATE IntroMenu.cpp IntroMenu.h) # 시작 파일 감지·PlayIntro 이름/일반 입력이 기존 Native39/40/41에 연결된다.
target_sources(netstorm PRIVATE MainMenuActivity.cpp MainMenuActivity.h) # 실제 메인 부모의 현재 모달·활동 기한과 자동 데모를 연결한다.
target_sources(netstorm PRIVATE ClientUserSelectionGlobals.cpp) # 실제 Shift 다중 선택의 고정30슬롯 목록 추가/제거를 연결한다.
target_sources(netstorm PRIVATE NextUnitSelection.cpp NextUnitSelection.h) # N/Shift+N의 실제 순환 검색·선택·카메라 이동 부모를 연결한다.
target_sources(netstorm PRIVATE PriestSelectionShortcut.cpp PriestSelectionShortcut.h) # P/R의 실제 참여 조회·선택과 반복 View 명령을 연결한다.
target_sources(netstorm PRIVATE SelectionKeyInput.cpp SelectionKeyInput.h) # H/F4/F5 일반 View 큐·Ctrl F5/N·P/R의 공통 정지 관문을 연결한다.
target_sources(netstorm PRIVATE TechnologyListMenu.cpp TechnologyListMenu.h) # HTML 원소별 기술 목록과 전체 목록의 공통 필터/고정40칸 수집을 연결한다.
target_sources(netstorm PRIVATE StartupFiles.cpp StartupFiles.h) # 원문6후보setup탐색과같은고리/실제시작VFS루트를연결한다.

target_sources(netstorm PRIVATE ScreenMouseKey.cpp ScreenMouseKey.h) # Guide/Gump 앞 F12를 현재 Windows 호환 화면 장치에 연결한다.

target_sources(netstorm PRIVATE PauseKeyInput.cpp PauseKeyInput.h) #Pause 가상키의 정지 앞 일반명령 예약을 연결한다(753).

target_sources(netstorm PRIVATE GameTimeDisplay.cpp GameTimeDisplay.h) #T/t와 로그인에서 같은 CRT 시계/시간 표시 전역을 공유한다(754).

target_sources(netstorm PRIVATE UtilityCommandInput.cpp UtilityCommandInput.h) #원문비멀티일반명령5개를기존부모에연결한다(760).

# 현재 설정 일반명령을 기존 palette/State/스레드 부모에 연결한다(762).
target_sources(netstorm PRIVATE ConfigurationCommandInput.cpp ConfigurationCommandInput.h)

# 현재 글꼴/음질 명령과 기존 Client 장치 부모를 연결한다(764).
target_sources(netstorm PRIVATE PresentationCommandInput.cpp PresentationCommandInput.h)

# CreateHelpList의 같은 전용 Help/CRT writer다(766).
target_sources(netstorm PRIVATE QuickHelpList.cpp QuickHelpList.h HelpListDisk.cpp HelpListDisk.h)

# 후단 진단 계산과 현재 화면 장치의 접합이다(768).
target_sources(netstorm PRIVATE DrawWater.cpp DrawWater.h)

# 일반 CreateAt의 현재 문자열 토큰/모드와 Runtime 생성 부모를 연결한다(770).
target_sources(netstorm PRIVATE CreateAtInput.h CreateAtInput.cpp)

# 원문 ACP 글꼴 이름을 현재 UTF-8 Config/디스크에만 변환한다(774).
target_sources(netstorm PRIVATE FontFaceEncoding.h FontFaceEncoding.cpp)

# 선택적AI메뉴/일반진단입력은같은현재Player와Client수명전역을공유한다(775).
target_sources(netstorm PRIVATE ClientAiDebugGlobals.h RawAiDebugMenu.cpp RawAiDebugMenu.h AiDebugCommandInput.cpp AiDebugCommandInput.h)
# 명시특수전역의네후단을실제현재물리에연결한다(776).
target_sources(netstorm PRIVATE RendererDiagnostics.cpp RendererDiagnostics.h)

# 현재의 벽시각/Chat 임시서식을 같은 Client 시간 알림에 연결한다.
target_sources(netstorm PRIVATE RawMonitorTime.h RawMonitorTime.cpp)

# 신전 가상 명령의 확인WORD와 일반 Descend의 서버/지역 검증을 실제 입력에 연결한다.
target_sources(netstorm PRIVATE VortexCommandInput.h VortexCommandInput.cpp)

# 메타 서비스의 같은 CS 포인터/실제 할당/좌표를 Client 수명으로 소유한다.
target_sources(netstorm PRIVATE ClientChallengeGlobals.h ClientChallengeGlobals.cpp)

# 개발자 전용 참가 입력은 같은 현재 전역/1bh 직접 본문을 공유한다.
target_sources(netstorm PRIVATE NativeJoinTestBattle.h NativeJoinTestBattle.cpp)

# MOD 유무와 독립인 참가자별 광고 포트는 원문 복구 후보 선택 뒤에만 적용한다.
target_sources(netstorm PRIVATE LanBattleRoutes.h LanBattleRoutes.cpp)

# 원본 저장과 별개인 고정 guest/seed/오류/경로 자료를 제한된 정규 이진 형식으로 검증한다.
target_sources(netstorm PRIVATE LanRecoveryCapsule.h LanRecoveryCapsule.cpp)

# 실제 Native976B 저장의 pending/완료 세대와 원문 자료를 사용자 경로에서 결합한다.
target_sources(netstorm PRIVATE LanRecoveryStore.h LanRecoveryStore.cpp)

# 실제 저장 사본의 검증/일반 전투 인계와 Client별 lease 수명을 연결한다.
target_sources(netstorm PRIVATE ClientLanRecovery.h ClientLanRecovery.cpp)

# 실제 다리 복구 관측의 순수 JSON 사본과 명시 SID 설정을 MCP에 제공한다.
target_sources(netstorm PRIVATE BridgeRecoveryDiagnostics.h BridgeRecoveryDiagnostics.cpp)

# 메뉴 타이틀의 고해상도 RGB를 기존 UI 가림/출력에 연결한다.
target_sources(netstorm PRIVATE MenuTitleColor.h MenuTitleColor.cpp)
# 18차 「향상된 에셋 사용」의 묶음 읽기와 두 배 표시층이다. (2026-12-30 CP1594)
target_sources(netstorm PRIVATE EnhancedAssets.h EnhancedAssets.cpp EnhancedLayer.h EnhancedLayer.cpp)
# 21차 캠페인 "Twisted Tide"의 자료·웨이브·월드·업그레이드·문구·겉모습이다. (2026-12-30 CP1595)
target_sources(netstorm PRIVATE KeepIslandStages.cpp KeepIslandWaves.cpp KeepIslandWorld.cpp KeepIslandUpgrades.cpp KeepIslandText.cpp KeepIslandDistortion.cpp)
