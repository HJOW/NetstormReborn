# 현재 작업본·설치 checkpoint와 독립 부모의 최초 관측을 공용 회귀에 포함한다.
set_source_files_properties(BaseFileSecondaryTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_TAFF_REGISTRATION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/taff-registration-x86.tsv\"")
set_source_files_properties(BaseFileReadPolicyTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_BASEFILE_READ_POLICY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/basefile-read-policy-x86.tsv\"")
set_source_files_properties(ForeignRitualRewardTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_FOREIGN_RITUAL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/foreign-ritual-reward-x86.tsv\"")
set_source_files_properties(WorldGeyserTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_WORLD_GEYSER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/world-geyser-x86.tsv\"") # 실제00486440의 최초 원문 요청/상태다.
set_source_files_properties(WorldGeyserBoundsTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_WORLD_GEYSER_BOUNDS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/world-geyser-bounds-x86.tsv\"") # 전체/분할 범위와 Player 예산의 최초 원문 출력이다.
set_source_files_properties(RetreatConfirmationTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_RETREAT_CONFIRMATION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/retreat-confirmation-x86.tsv\"") #signed 확인 관문의 최초 원문 출력만 사용한다.
set_source_files_properties(PlayerNotificationTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_PLAYER_NOTICES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-notices-x86.tsv\";NETSTORM_CORE_WEIGHT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/core-technology-weight-x86.tsv\"") #두 최초 원문 기대 파일을 공유한다.
set_source_files_properties(TechnicalHelpTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_TECHNICAL_HELP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/technical-help-x86.tsv\";NETSTORM_EXTERNAL_FILE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/external-file-x86.tsv\";NETSTORM_EXTERNAL_JOIN_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/external-file-join-x86.tsv\"")
set_source_files_properties(TechnicalHelpClientTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_TECHNICAL_PROBE=\"$<TARGET_FILE:netstorm_help_probe>\"") #같은 로컬 GUI 도우미만 실행한다.
set_source_files_properties(HelpLinkPolicyTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_HELP_LINKS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/help-links-x86.tsv\"")
# 창 없는 실제 로컬 GUI 도우미이며 게임/브라우저/외부 통신을 실행하지 않는다.
add_executable(netstorm_help_probe WIN32 ExternalHelpProbe.cpp)
netstorm_apply_compiler_options(netstorm_help_probe)
set_source_files_properties(ExternalHelpClientTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_HELP_PROBE=\"$<TARGET_FILE:netstorm_help_probe>\"")
set_source_files_properties(CheatMoneyTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CHEAT_MONEY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cheat-money-x86.tsv\"")
set_source_files_properties(RitualRefreshTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_RITUAL_REFRESH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/ritual-refresh-x86.tsv\"")
set_source_files_properties(NewTechnologyTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_NEW_TECHNOLOGY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/new-technology-x86.tsv\"")
set_source_files_properties(MovieTimerTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MOVIE_TIMER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/movie-timer-x86.tsv\"")
set_source_files_properties(MoviePlaybackTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MOVIE_PLAYBACK_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/movie-playback-x86.tsv\"")
set_source_files_properties(MovieLifecycleTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MOVIE_LIFECYCLE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/movie-lifecycle-x86.tsv\"")
# 영상 창 없이 저장소에 담은 실제 CD 영상의 프레임/오디오를 독립 해시와 대조할 진단 실행 파일이다.
add_executable(netstorm_smacker_dump SmackerDecoderDump.cpp)
target_link_libraries(netstorm_smacker_dump PRIVATE netstorm bcrypt)
netstorm_apply_compiler_options(netstorm_smacker_dump)
set_source_files_properties(SmackerDecoderTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SMACKER_DISC_ROOT=\"${CMAKE_CURRENT_SOURCE_DIR}/../assets/MOVIE\";NETSTORM_SMACKER_TEST_ROOT=\"${CMAKE_CURRENT_BINARY_DIR}/smacker-data\"")
# NTFS readonly를 확인할 사용자 임시 경로와 원본/CD 보호 루트를 해당 검사에만 공급한다.
file(TO_CMAKE_PATH "$ENV{TEMP}/netstorm-editor-file-devices" _netstorm_editor_file_device_root)
get_filename_component(_netstorm_repository_root "${CMAKE_CURRENT_SOURCE_DIR}/../.." ABSOLUTE)
set_source_files_properties(EditorFortFileDevicesTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_EDITOR_FILE_DEVICE_TEST_ROOT=\"${_netstorm_editor_file_device_root}\";NETSTORM_REPOSITORY_ROOT=\"${_netstorm_repository_root}\"")
set_source_files_properties(FortCoreWriteTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_CORE_WRITE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-core-write-x86.tsv\";NETSTORM_FORT_CORE_WRITE_EXTRA_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-core-write-extra-x86.tsv\";NETSTORM_FORT_CORE_WRITE_CALLBACKS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-core-write-callbacks-x86.tsv\"")
set_source_files_properties(StartupStateCheckTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_STARTUP_STATE_CHECK_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/startup-state-check-x86.tsv\"")
set_source_files_properties(ChatManagerPrefixTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CHAT_MANAGER_PREFIX_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/chat-manager-prefix-x86.tsv\"")
set_source_files_properties(PlayerCoreDataTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_CORE_DATA_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-core-data-x86.tsv\"")
set_source_files_properties(KencloudTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_KENCLOUD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/kencloud-v2-x86.tsv\"")
set_source_files_properties(ColorSortStartupTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_COLORSORT_STARTUP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/colorsort-startup-x86.tsv\"")
# Editor 로드/회복의 최초 독립 PE 관측을 해당 검사에만 공급한다.
set_source_files_properties(ScreenPaletteApplyTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SCREEN_PALETTE_CLEAR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/screen-palette-clear-x86.tsv\"")
set_source_files_properties(FortPaletteTransitionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_PALETTE_TRANSITION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-palette-transition-x86.tsv\"")
set_source_files_properties(FortSubscriberLoadTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_SUBSCRIBER_LOAD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-subscriber-load-x86.tsv\"")
set_source_files_properties(SubscriberIdGenerateTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SUBSCRIBER_ID_GENERATE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/subscriber-id-generate-x86.tsv\"")
set_source_files_properties(ExistingEditorInstallOuterTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_EXISTING_EDITOR_INSTALL_OUTER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/existing-editor-install-outer-x86.tsv\"")
set_source_files_properties(FortContentsLoadTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_CONTENTS_LOAD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-contents-load-x86.tsv\"")
set_source_files_properties(FortTypeNamesLoadTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_TYPE_NAMES_LOAD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-type-names-load-x86.tsv\"")
set_source_files_properties(FortTypeNamesAccessFixtureTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_TYPE_NAMES_LOAD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-type-names-load-x86.tsv\"")
set_source_files_properties(FortDeckLoadTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_DECK_LOAD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-deck-load-x86.tsv\"")
set_source_files_properties(DeckRestoreTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DECK_RESTORE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/deck-restore-x86.tsv\"")
set_source_files_properties(FortTerritoryRecoverTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_TERRITORY_RECOVER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-territory-recover-x86.tsv\"")
# 전체 저장과 Editor 기반의 독립 PE 관측을 각 검사에만 공급한다.
set_source_files_properties(FortSnapshotParentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_SNAPSHOT_PARENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-snapshot-parent-x86.tsv\"")
set_source_files_properties(FortMoneySaveTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_MONEY_SAVE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-money-save-x86.tsv\"")
set_source_files_properties(FortMissionSaveTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_MISSION_SAVE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-mission-save-x86.tsv\"")
set_source_files_properties(FortBadgesSaveTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_BADGES_SAVE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-badges-save-x86.tsv\"")
set_source_files_properties(FortBadgesGlobalsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_BADGES_GLOBALS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-badges-globals-x86.tsv\"")
set_source_files_properties(EditorPlayersTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_EDITOR_PLAYERS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/editor-players-x86.tsv\"")
set_source_files_properties(FortCurrentNameTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_CURRENT_NAME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-current-name-x86.tsv\"")
set_source_files_properties(FortNotifyTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_NOTIFY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-notify-x86.tsv\"")
# 게임메뉴부모와Tell인자의독립PE관측을해당검사에만공급한다.
set_source_files_properties(FortObjectsSaveTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_OBJECTS_PARENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-objects-parent-x86.tsv\"")
set_source_files_properties(FortRegionSaveTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_REGION_SAVE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-region-save-x86.tsv\"")
set_source_files_properties(ThemeTechnologyTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_THEME_TECHNOLOGY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/theme-technology-x86.tsv\"")
set_source_files_properties(DialogCommandLifetimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DIALOG_COMMAND_LIFETIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dialog-command-lifetime-x86.tsv\"")
set_source_files_properties(GameMenuBarTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GAME_MENU_BAR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/game-menu-bar-x86.tsv\"")
set_source_files_properties(GameMenusTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GAME_MENUS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/game-menus-x86.tsv\";NETSTORM_PLAYER_LIST_MENU_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-list-menu-x86.tsv\"")
set_source_files_properties(TellParametersTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TELL_PARAMETERS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/tell-parameters-x86.tsv\"")
set_source_files_properties(GameMenuActionsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GAME_MENU_ACTIONS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/game-menu-actions-x86.tsv\"")
set_source_files_properties(MessageGumpTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MESSAGE_GUMP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/message-gump-x86.tsv\";NETSTORM_GAME_TIME_KEY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/game-time-key-x86.tsv\";NETSTORM_GAME_TIME_MESSAGE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/game-time-message-x86.tsv\";NETSTORM_WARNING_MESSAGE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/warning-message-x86.tsv\"")
set_source_files_properties(DialogExitCommandTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DIALOG_EXIT_COMMAND_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dialog-exit-command-x86.tsv\"")
# 원본 UserInput 앞단의 입력·정적 기록·합성 release 관측을 해당 검사에만 공급한다.
set_source_files_properties(GumpPointerBoundaryTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUMP_POINTER_BOUNDARY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gump-pointer-boundary-x86.tsv\"")
# HUD 기하와 입력의 독립 원본 관측을 두 검사에만 공급한다.
set_source_files_properties(HudDockTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_HUD_DOCK_GEOMETRY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/hud-dock-geometry-x86.tsv\"")
# 전체 Uber 부모의 최초 독립 관측을 해당 검사에만 공급한다.
set_source_files_properties(UberRootGumpTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_UBER_ROOT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/uber-root-x86.tsv\"")
set_source_files_properties(HudDividerInputTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_HUD_DIVIDER_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/hud-divider-input-x86.tsv\"")
# 미션 시작 안내의 독립 원문 조립/serial 재사용 관측을 해당 검사에 공급한다.
set_source_files_properties(MissionLoadingMessageTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MISSION_LOADING_MESSAGE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mission-loading-message-x86.tsv\"")
# 단위 테스트. 외부 테스트 프레임워크 없이 TestSupport.h 의 작은 도구만 쓴다
# (첫 구성 때 인터넷에서 내려받을 것이 없다).
# 테스트 파일을 만들면 아래 목록에 더한다. 파일 안의 TEST_CASE 는 자동으로 등록된다.
# 미니맵기하의독립원본관측을해당검사에만공급한다.
set_source_files_properties(MinimapGeometryTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MINIMAP_GEOMETRY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/minimap-geometry-x86.tsv\"")
# 실제 미니맵 복사·전체 외곽선의 독립 x86 픽셀과 guard 읽기 주소를 이 검사에만 공급한다.
set_source_files_properties(MinimapBlitTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MINIMAP_BLIT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/minimap-blit-x86.tsv\"")
# 미니맵셀의독립원본전체bitmap관측을이검사에만공급한다.
set_source_files_properties(MinimapRasterTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MINIMAP_CELL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/minimap-cell-x86.tsv\"")
# 생산 단축키의 독립 원문 중 실제 키 구간에 도달한 관측을 대조한다.
set_source_files_properties(ProductionShortcutsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRODUCTION_SHORTCUTS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/production-shortcuts-x86.tsv\"")
# 객체/청크 writer의 독립 PE 관측을 해당 검사에서만 읽는다.
set_source_files_properties(FortObjectSaveTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_OBJECT_SAVE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-object-save-x86.tsv\";NETSTORM_FORT_CHUNK_SAVE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-chunk-save-x86.tsv\"")
# Territory 부모/두 getter/seed의 독립 원본 관측을 해당 검사에만 공급한다.
set_source_files_properties(FortTerritorySaveTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_TERRITORY_SAVE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-territory-save-x86.tsv\";NETSTORM_FORT_TERRITORY_QUERY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-territory-query-x86.tsv\";NETSTORM_FORT_TERRITORY_SEED_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-territory-seed-x86.tsv\"")
# 내용물 저장의 독립 원본 관측은 해당 검사에만 공급한다.
set_source_files_properties(FortContentSaveTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_CONTENT_SAVE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-content-save-x86.tsv\"")
# 원본004167a0 단계 함수의 독립 x86 관찰을 다리 진행 검사에 공급한다.
set_source_files_properties(AiBridgePathTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_AI_BRIDGE_STEP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/ai-bridge-step-x86.tsv\"")
# 실제 색 띠·CRT 정렬·팔레트 병합의 독립 원본 입력을 새 검사에서만 읽는다.
set_source_files_properties(ParticleGradientTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PARTICLE_GRADIENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/particle-gradient-x86.tsv\";NETSTORM_FIERYTAIL_LIFETIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fierytail-lifetime-x86.tsv\"")
# 실제 Fiery Tail Frame/Draw의 독립 원본 비트는 이 검사에서만 읽는다.
set_source_files_properties(FieryTailFrameTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FIERYTAIL_FRAME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fierytail-frame-x86.tsv\"")
# 실제 생성·등록·120입자 초기화·공유 색/반납 순서의 원본 관찰이다.
# 공통 RenderProcess의 실제 Form 삭제 dirty 영역을 새 통합 검사에 공급한다.
set_source_files_properties(FieryTailVisualSystemTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_RENDER_REMOVAL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/render-removal-x86.tsv\"")
set_source_files_properties(FieryTailLifetimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FIERYTAIL_LIFETIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fierytail-lifetime-x86.tsv\"")
# 실제 Draw→화면 wrapper→VFX의 전체 픽셀 원문을 새 표시 통합 검사에 공급한다.
set_source_files_properties(ParticleRenderingTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FIERYTAIL_PIXELS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fierytail-pixels-x86.tsv\"")
# 썬더의 실제 포구/종점·Missile 생성/프레임 전체 원문을 새 검사에서만 읽는다.
set_source_files_properties(ThunderMissileTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_THUNDER_MISSILE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/thunder-missile-x86.tsv\";NETSTORM_THUNDER_HIT_EVENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/thunder-hit-event-x86.tsv\";NETSTORM_MISSILE_FLOATER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/missile-floater-x86.tsv\"")
# 실제 장애물 후보 목록과 기존 Gun 통지의 독립 원본 입력이다.
set_source_files_properties(GunBlockerTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUN_BLOCKER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gun-blocker-x86.tsv\"")
# 공유 빔의 실제64BYTE/중간 상태/120입자 원문을 새 경로 검사에서만 읽는다.
set_source_files_properties(LightningPathTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_LIGHTNING_PATH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/lightning-path-x86.tsv\"")
# 공유 빔 Frame/Draw의 독립 전체 상태/출력 요청을 새 검사에서만 읽는다.
set_source_files_properties(LightningFrameTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_LIGHTNING_FRAME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/lightning-frame-x86.tsv\"")
# 공유 빔 생성/삭제의 두 정밀도 원문을 새 수명 검사에서만 읽는다.
set_source_files_properties(LightningLifetimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_LIGHTNING_LIFETIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/lightning-lifetime-x86.tsv\"")
# 반더 발사와 두 빔 wrapper의 독립 원문 전체 상태를 새 검사에서만 읽는다.
set_source_files_properties(VanderFireTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_VANDER_FIRE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/vander-fire-x86.tsv\"")
# 픽셀 파편과 플라이어 전용 Pre의 독립 원문을 각각 새 검사에 공급한다.
set_source_files_properties(ShrapnelFrameTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SHRAPNEL_FRAME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/shrapnel-frame-x86.tsv\"")
set_source_files_properties(FlyerPreDestroyTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FLYER_PREDESTROY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/flyer-predestroy-x86.tsv\"")
# 실제 연소 출력/수명과 공통 프레임gate의 독립 원문을 새 검사에만 공급한다.
set_source_files_properties(BurningLifetimeDrawTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BURNING_LIFETIME_DRAW_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/burning-lifetime-draw-x86.tsv\";NETSTORM_RENDER_FRAME_GATE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/render-frame-gate-x86.tsv\";NETSTORM_BURNING_ARCHER_CAPTURE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/burning-archer-capture-x86.tsv\"")
add_executable(netstorm_tests
    PortableStartupTests.cpp
    EditorFortFileDevicesTests.cpp CampaignExistingEditorCheckpointTests.cpp
    StartupStateCheckTests.cpp ChatManagerPrefixTests.cpp PlayerCoreDataTests.cpp
    KencloudTests.cpp ClientGameRandomOwnerTests.cpp FortCoreWriteTests.cpp
    ClientChatCoreGlobalsTests.cpp
    ColorSortStartupTests.cpp
    CampaignTemplateLoadFileTests.cpp
    ScreenPaletteApplyTests.cpp
    ExistingEditorAfterCheckpointTests.cpp
    ClientRandomGlobalsTests.cpp
    CampaignExistingEditorSubscriberTests.cpp
    FortPaletteTransitionTests.cpp
    FortTypeNamesAccessFixtureTests.cpp
    FortTypeNamesStorageAccessTests.cpp
    FortTypeConversionStorageTests.cpp
    FortContentsLoadTests.cpp
    ExistingEditorInstallOuterTests.cpp
    FortSubscriberLoadTests.cpp
    SubscriberIdGenerateTests.cpp
    CampaignExistingEditorTests.cpp
    FortTypeNamesLoadTests.cpp
    FortDeckLoadTests.cpp
    DeckRestoreTests.cpp
    FortTerritoryRecoverTests.cpp
    EditorWorldFinishTests.cpp
    CampaignFortSnapshotTests.cpp
    ClientFortFileOptionsTests.cpp
    ClientScriptMenuOptionsTests.cpp
    FortSnapshotParentTests.cpp
    FortMoneySaveTests.cpp
    FortMissionSaveTests.cpp
    FortBadgesSaveTests.cpp
    FortBadgesGlobalsTests.cpp
    EditorPlayersTests.cpp
    FortCurrentNameTests.cpp
    FortNotifyTests.cpp
    TemplateSerializationGlobalsTests.cpp
    FortObjectsSaveTests.cpp
    FortRegionSaveTests.cpp
    CampaignTemplateDynamicTests.cpp
    CampaignFortObjectsSnapshotTests.cpp
    GameMenuBarTests.cpp GameMenusTests.cpp CampaignGameMenuTests.cpp TellParametersTests.cpp
    GameMenuActionsTests.cpp MessageGumpTests.cpp
    ViewKeyInputTests.cpp
    GifScreenshotTests.cpp
    F8KeyInputTests.cpp
    BannerOptionTests.cpp
    SendMoneyInputTests.cpp
    HideBuildingsTests.cpp
    CameraViewCommandsTests.cpp CampaignViewCommandsTests.cpp
    DialogExitCommandTests.cpp
    ThemeTechnologyTests.cpp
    DialogCommandLifetimeTests.cpp
    DialogRuntimeActionTests.cpp
    CampaignThemeTechnologyTests.cpp
    GumpPointerBoundaryTests.cpp
    MissionLoadingMessageTests.cpp
    HudDockTests.cpp
    UberRootGumpTests.cpp
    HudDividerInputTests.cpp
    MinimapGeometryTests.cpp
    MinimapBlitTests.cpp
    MinimapRasterTests.cpp
    ProductionShortcutsTests.cpp
    FortTerritorySaveTests.cpp
    FortContentSaveTests.cpp
    FortObjectSaveTests.cpp
    AiBridgePathTests.cpp
    AiBridgeCandidatesTests.cpp
    AiBridgeSearchTests.cpp
    AiBridgePlanningTests.cpp
    AiBridgeStrategiesTests.cpp
    AiRuntimeTests.cpp
    KnowledgeMenuTests.cpp
    MissionTechnologyTests.cpp
    GuideTransitionTests.cpp
    MissionLifecycleTests.cpp
    TutorialInitTests.cpp
    MissionFortRequestTests.cpp
    TemplateLifetimeTests.cpp
    TemplateLoadTests.cpp
    AiWalletTests.cpp
    AiObjectNoticeTests.cpp
    AiWorldRegistrationTests.cpp
    AiPreparationTests.cpp
    AiStrategySetupTests.cpp
    AiEconomyTests.cpp
    AiDeploymentTests.cpp
    AiCollectorsTests.cpp
    AiFactoryProductionTests.cpp
    AiDrySpotsTests.cpp
    AiMovementTests.cpp
    AiResourceChoiceTests.cpp
    AiCarrierActionsTests.cpp
    AiBuildSearchTests.cpp
    AiBuildChoiceTests.cpp
    AiPriestActionsTests.cpp
    AiDropTargetsTests.cpp
    AiDropEvaluationTests.cpp
    GunGroundTargetTests.cpp
    AiDropScanTests.cpp
    AiDropSelectionTests.cpp
    AiDryGeometryTests.cpp
    AiFakeDrySpotsTests.cpp
    AiDropActionsTests.cpp
    SquidNameTests.cpp
    FactoryUpgradeCommandTests.cpp
    FactoryUpgradeTests.cpp
    FactoryInputTests.cpp
    MissionControlTests.cpp
    MissionGuideInputTests.cpp
    ObjectCommandTests.cpp
    BurningLifetimeDrawTests.cpp
    ShrapnelFrameTests.cpp
    FlyerPreDestroyTests.cpp
    VanderFireTests.cpp
    LightningLifetimeTests.cpp
    LightningVisualSystemTests.cpp
    LightningFrameTests.cpp
    LightningPathTests.cpp
    ThunderMissileTests.cpp
    GunBlockerTests.cpp
    ParticleRenderingTests.cpp
    FieryTailVisualSystemTests.cpp
    FieryTailLifetimeTests.cpp
    FieryTailFrameTests.cpp
    ParticleGradientTests.cpp
    FenceRegularTests.cpp
    FenceMarkerClearTests.cpp
    FenceCreateTests.cpp
    BuriedRegularTests.cpp
    RainAviaryProcessTests.cpp
    FlyerPostPopTests.cpp
    FlyerFrameTests.cpp
    FlyerTargetTests.cpp
    PlayerColorTests.cpp
    GraphResetTests.cpp
    GunAngleTests.cpp
    FencePostPopTests.cpp
    FenceNeighborsTests.cpp
    FenceLineTests.cpp
    SunAviaryProcessTests.cpp
    BuriedPostPopTests.cpp
    DialogBodyLayoutTests.cpp
    HtmlTextParserTests.cpp
    HtmlConditionEffectTests.cpp
    DialogConditionFlowTests.cpp
    RegionOwnerTests.cpp
    LocalGeyserTests.cpp
    MissionStartTests.cpp
    ScriptCommandTests.cpp
    PlayerTechnologyTests.cpp
    PlayerGeyserBoundsTests.cpp
    ConstructionPacketTests.cpp
    AiBrainTests.cpp
    AiBrainInitialUpdateTests.cpp
    TypeRequiredEnergyTests.cpp
    CampaignLifetimeTests.cpp
    MissionFrameGateTests.cpp
    TutorialOneTests.cpp
    TutorialTwoTests.cpp
    WarningTests.cpp
    PriestMenuTests.cpp
    PlayerParticipationTests.cpp
    RainDrawTests.cpp
    FenceTargetTests.cpp
    CampaignNoticeTests.cpp
    FormPacketTests.cpp
    CampaignWorldRuntimeTests.cpp
    CampaignMotionTests.cpp
    CampaignFrameTests.cpp
    CampaignTargetTests.cpp
    CampaignFireTests.cpp
    CampaignHitTests.cpp
    CampaignSeedTests.cpp
    CampaignSessionTests.cpp
    CampaignConstructionTests.cpp
    ChatChannelsTests.cpp
    LocalMissionTransportTests.cpp
    EditorLocalTransportTests.cpp # Editor의 실제 음수 sender/큐/폴링 중단/상대 종료와 현재 수신 BYTE를 검사한다.
    MissionGuideTests.cpp
    PriestParticipationTests.cpp
    TutorialLaterTests.cpp
    MissionLoginTests.cpp
    MissionLoginTimerTests.cpp
    MissionClientPacketsTests.cpp
    MissionServerPacketsTests.cpp
    MissionBattleOptionsTests.cpp
    ProductionDeckTests.cpp
    FortImagePacketsTests.cpp
    MissionSettingsPacketTests.cpp
    LocalMissionStateTests.cpp
    CampaignMissionStartTests.cpp
    VortexPreDestroyTests.cpp
    BattleBroadcastTests.cpp
    WindowTitleTests.cpp
    CameraHomeTests.cpp
    ProjectileGeometryTests.cpp
    DiscRegularTests.cpp
    CampaignNativeFrameTests.cpp
    VortexDisplayTests.cpp
    CampaignInstallSupport.h
    VortexOwnerTests.cpp
    # 준비된 원본 관찰과 실제 캠페인 부모·Player 예약·Burning 프레임을 대조한다.
    CampaignWorldLoadTests.cpp
    PlayerRegularTests.cpp
    BurningFrameTests.cpp
    ProcessRetakeTests.cpp
    FortObjectLoadTests.cpp
    FortFinishOwnerTests.cpp
    GunProcessTests.cpp
    RawPathRuntimeTests.cpp
    RawPathSearchTests.cpp
    FactoryPostPopTests.cpp
    MetadisplayDirtyTests.cpp
    RawPathDataTests.cpp
    GunTargetTests.cpp
    RawPathStartTests.cpp
    GunAnimationTests.cpp
    AssetRegularTests.cpp
    RegionPaintTests.cpp
    MissileTests.cpp
    GunHitTests.cpp
    VortexAscendTests.cpp
    GeyserMinedTests.cpp
    PriestDamageTests.cpp
    PathCleanupTests.cpp
    TerrainStampTests.cpp
    PriestRitualActionsTests.cpp
    ArcherMissileTests.cpp
    ArcherAnimationTests.cpp
    CrossbowAnimationTests.cpp
    CannonFireTests.cpp
    CrossbowMissileTests.cpp
    CampaignDamageTests.cpp
    AiDamageTests.cpp
    IslandRuntimeTests.cpp
    TerrainWorldBindingTests.cpp
    TempleRitualTests.cpp
    TerrainContextTests.cpp
    RunePostPopTests.cpp
    IslandQueriesTests.cpp
    DamageableHitTests.cpp
    FarmClusterTests.cpp
    TerrainGrowthTests.cpp
    TerrainArchHelpersTests.cpp
    GunImpactTests.cpp
    SquidDefenseTests.cpp
    NormalTerrainWorldBindingTests.cpp
    VortexIslandBindingTests.cpp
    ArcherTypeDataTests.cpp
    DaisRegularTests.cpp
    AltarSacrificeTests.cpp
    IslandBuilderTests.cpp
    FortMoneyLoadTests.cpp
    DudeNoticeTests.cpp
    DaisLifecycleTests.cpp
    DaisProgressTests.cpp
    DamageablePostDestroyTests.cpp
    BurningVisualTests.cpp
    BurningParticleTests.cpp
    DamageablePostDestroyHostTests.cpp
    FortMetaLoadTests.cpp
    DudeTaskTests.cpp
    DaisContentNoticeTests.cpp
    DaisRitualConsumerTests.cpp
    DudeSpawnTests.cpp
    DudeDropTests.cpp
    DudeSpawnSupport.h
    FortWorldLoadTests.cpp
    FortWorldLoadBindingTests.cpp
    GraphFormsTests.cpp
    DaisBridgeTests.cpp
    BurningSourcesTests.cpp
    ShapeToBufferTests.cpp
    DudeSpaceTests.cpp DudeSpaceSupport.h
    GeyserAiRegistrationTests.cpp
    PriestHaltTests.cpp
    CarrierArrivalTests.cpp CarrierArrivalSupport.h
    PriestPathArrivalHostTests.cpp
    PlayerWorldTests.cpp
    RawButtonControlsTests.cpp
    GumpResetTests.cpp
    MissionOutcomeTests.cpp
    ContentLifetimeTests.cpp
    FormLifecycleTests.cpp
    TileGroupCollectionTests.cpp
    ObjectCollectionTests.cpp
    PreviewCollectionTests.cpp
    PreviewDrawTests.cpp
    SpriteDrawTests.cpp
    GumpCollectionTests.cpp
    GumpDrawTests.cpp
    GumpCreateTests.cpp
    GumpTreeTests.cpp
    GumpLifetimeTests.cpp
    GumpEventsTests.cpp
    GumpInputTests.cpp
    GumpFrameTests.cpp
    MenuGumpTests.cpp
    ButtonGumpTests.cpp
    GumpTextTests.cpp
    GumpGlyphTests.cpp
    DrawSubmissionTests.cpp
    DrawSortTests.cpp
    RenderCollectionTests.cpp
    ConstructionVisualSystemTests.cpp
    ConstructionLifetimeTests.cpp
    ConstructionFrameTests.cpp
    ConstructionVisualTests.cpp
    ContainedLookupTests.cpp
    ProcessFormTests.cpp
    ProcessTransmitTests.cpp
    FormTakeTests.cpp
    ConstructionTimeTests.cpp
    ConstructionDataTests.cpp
    ConstructionProcessTests.cpp
    ConstructionBuilderTests.cpp
    PriestLookupTests.cpp
    ConstructionEffectsTests.cpp
    ReturnPieceTests.cpp
    CursorDropTests.cpp
    TestMain.cpp
    TestSupport.h
    ClientMainTests.cpp
    RecoveryTests.cpp
    OracleTests.cpp
    AssetTests.cpp
    TypeHotspotTests.cpp
    CanonTypeDecoderTests.cpp
    CanonPixelShapeTests.cpp
    CanonPlacementGeometryTests.cpp
    CanonPlacementTests.cpp
    CanonPlacementPreviewTests.cpp
    CanonPlacementCollisionTests.cpp
    CanonPlacementTerrainTests.cpp
    CanonPlacementPermissionTests.cpp
    PlayerPlacementAnchorTests.cpp
    CanonPlacementSurroundingTests.cpp
    CanonPlacementRelationsTests.cpp
    CanonMayPlaceTests.cpp
    OutpostLifecycleTests.cpp
    RegionOwnershipTests.cpp
    ConstructionPlaceTests.cpp
    ConstructionConfirmTests.cpp
    ConstructionClearTests.cpp
    ConstructionNoticeTests.cpp
    ConstructionRequestTests.cpp
    ConstructionLocalTests.cpp
    PriestShieldTests.cpp
    PriestPostPopTailTests.cpp
    PriestFallTests.cpp
    CarrierCheckTests.cpp
    FrameAdvanceTests.cpp
    ForcefieldLifecycleTests.cpp
    SoundProcessTests.cpp
    SoundPlayTests.cpp
    SoundDeviceTests.cpp
    SoundControlTests.cpp
    SoundMusicTests.cpp
    SoundMusicStreamTests.cpp
    SoundMusicOpenTests.cpp
    SoundMusicSelectionTests.cpp
    SoundMusicRuntimeTests.cpp
    SoundSceneMusicTests.cpp
    ClientAudioTests.cpp
    PriestPopTests.cpp
    ConfigOracleTests.cpp
    ConfigInterfaceTests.cpp
    FortTests.cpp
    ScreenTests.cpp
    PaletteFlashTests.cpp
    PaletteColorsTests.cpp
    GumpVisualTests.cpp
    GumpBackgroundTests.cpp
    GumpBackgroundDrawTests.cpp
    TerritoryTests.cpp
    RendererTests.cpp
    MenuTests.cpp
    WorldTests.cpp
    RawSurfaceWorldTests.cpp
    RawSurfaceStorageTests.cpp
    RawPriestWorldBindingsTests.cpp
    SpRotateTests.cpp
    SpStoreNoticeTests.cpp
    AssetPostPopTests.cpp
    BuildingSpaceTests.cpp
    ConstructionArrivalTests.cpp
    BridgeTests.cpp
    BridgeDecayTests.cpp
    BridgeLifecycleTests.cpp
    BridgeEventTests.cpp
    RawSceneSupport.h
    ConstructionSupport.h
    BridgeConnectTests.cpp
    IslandLifecycleTests.cpp
    IslandPostPopTests.cpp
    SurfaceLifecycleTests.cpp
    SurfaceLifecycleInspect.h
    SetFrameTests.cpp
    PathAnimationTests.cpp
    FrameDisplayTests.cpp
    OwnerTests.cpp
    PriestOwnerTests.cpp
    PriestPostPopTests.cpp
    CarrierPostPopTests.cpp
    CarrierPreDestroyTests.cpp
    DamageablePreDestroyTests.cpp
    DamageableReleaseTests.cpp
    PriestSpawnTests.cpp
    PriestPlacementTests.cpp
    PriestPlacementPreviewTests.cpp
    PriestPlacementCollisionTests.cpp
    PriestPlacementGeometryTests.cpp
    PriestPlacementShapeTests.cpp
    PriestPlacementTerrainTests.cpp
    PriestStateTests.cpp
    PriestRegenTests.cpp
    PriestPreDestroyTests.cpp
    PriestForcefieldTests.cpp
    RawFinderTests.cpp
    NeighborTests.cpp
    RawDestroyTests.cpp
    DestroyDispatchTests.cpp
    DestroyLifecycleTests.cpp
    DestroyGraphTests.cpp
    RewardTests.cpp
    ProcessTests.cpp
    SurfaceTests.cpp
    HashTests.cpp
    SpatialTests.cpp
    SidTests.cpp
    CreationTests.cpp
    UnpopTests.cpp
    PopTests.cpp
    DisplayTests.cpp
    PostPopTests.cpp
    GraphTests.cpp
    RawGraphTests.cpp
)
netstorm_apply_compiler_options(netstorm_tests)
target_link_libraries(netstorm_tests PRIVATE netstorm)
# 전체 경로 작성기/Client 고리를 큰 전체 검사와 별도로 같은 제품 라이브러리에 연결한다(727).
target_sources(netstorm_tests PRIVATE FileNameTests.cpp)
set_source_files_properties(FileNameTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_FILE_NAME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/file-name-formatter-x86.tsv\"")
add_executable(netstorm_file_name_tests FocusedTestMain.cpp FileNameTests.cpp StaticStringsTests.cpp)
target_link_libraries(netstorm_file_name_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_file_name_tests)
target_sources(netstorm_tests PRIVATE BaseFileSecondaryTests.cpp BaseFileReadPolicyTests.cpp) #전체 대상에도 같은 독립 PE 회귀를 등록한다.
# 공통 VFS 헤더 변경 시 관련 검사만 같은 새 제품 라이브러리로 링크하는 집중 대상이다.
add_executable(netstorm_file_tests FocusedTestMain.cpp BaseFileSecondaryTests.cpp BaseFileReadPolicyTests.cpp RecoveryTests.cpp MenuTests.cpp TechnicalHelpTests.cpp)
target_link_libraries(netstorm_file_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_file_tests)
# 실제 편집 파일/이관/현재 경로를 게임 창 없이 검사하는 집중 대상이다.
add_executable(netstorm_editor_file_tests FocusedTestMain.cpp EditorMapCatalogFilesTests.cpp EditorFortFileDevicesTests.cpp EditorUnicodeFilesTests.cpp)
target_link_libraries(netstorm_editor_file_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_editor_file_tests)
target_sources(netstorm_tests PRIVATE EditorUnicodeFilesTests.cpp) # 주 회귀에도 같은 Unicode 실제 파일 검사를 등록한다.
# 원본 파일·Python·Ghidra 없이도 기계어 기대값 회귀 검사를 실행한다.
target_compile_definitions(netstorm_tests PRIVATE
    NETSTORM_ORACLE_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/original-x86.tsv"
    NETSTORM_GRAPHICS_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/graphics-x86.tsv"
    NETSTORM_CONFIG_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/config-x86.tsv"
    NETSTORM_OPTIONS_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/options-x86.tsv"
    NETSTORM_RENDERER_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/renderer-x86.tsv"
    NETSTORM_BRIDGE_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridge-x86.tsv"
    NETSTORM_BRIDGEDECAY_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridgedecay-x86.tsv"
    NETSTORM_BRIDGEEFFECTS_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridgeeffects-x86.tsv"
    NETSTORM_BRIDGEEVENT_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridgeevent-x86.tsv"
    NETSTORM_BRIDGECONNECT_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridgeconnect-x86.tsv"
    NETSTORM_SETFRAME_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/setframe-x86.tsv"
    NETSTORM_PATHANIMATION_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/pathanimation-x86.tsv"
    NETSTORM_ISLANDLIFECYCLE_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/islandlifecycle-x86.tsv"
    NETSTORM_ISLANDPOSTPOP_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/islandpostpop-x86.tsv"
    NETSTORM_OWNER_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/owner-x86.tsv"
    NETSTORM_PRIESTOWNER_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestowner-x86.tsv"
    NETSTORM_PRIESTPOSTPOP_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestpostpop-x86.tsv"
    NETSTORM_CARRIERPOSTPOP_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrierpostpop-x86.tsv"
    NETSTORM_PRIESTSTATE_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/prieststate-x86.tsv"
    NETSTORM_RAWFINDER_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/rawfinder-x86.tsv"
    NETSTORM_NEIGHBOR_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/neighbor-x86.tsv"
    NETSTORM_DESTROY_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/destroy-x86.tsv"
    NETSTORM_DESTROYLIFECYCLE_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/destroylifecycle-x86.tsv"
    NETSTORM_DESTROYGRAPH_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/destroygraph-x86.tsv"
    NETSTORM_REWARD_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/reward-x86.tsv"
    NETSTORM_PROCESS_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/process-x86.tsv"
    NETSTORM_SURFACE_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/surface-x86.tsv"
    NETSTORM_HASH_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/hash-x86.tsv"
    NETSTORM_SPATIAL_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/spatial-x86.tsv"
    NETSTORM_SID_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/sid-x86.tsv"
    NETSTORM_CREATION_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/creation-x86.tsv"
    NETSTORM_DERIVED_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/derived-x86.tsv"
    NETSTORM_UNPOP_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/unpop-x86.tsv"
    NETSTORM_UNPOP_VTABLE_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/unpop-vtables.tsv"
    NETSTORM_POP_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/pop-x86.tsv"
    NETSTORM_POP_VTABLE_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/pop-vtables.tsv"
    NETSTORM_DISPLAY_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/display-x86.tsv"
    NETSTORM_POSTPOP_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/postpop-x86.tsv"
    NETSTORM_BRIDGEPOSTPOP_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridgepostpop-x86.tsv"
    NETSTORM_GRAPH_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/graph-x86.tsv"
    NETSTORM_RAWGRAPH_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/rawgraph-x86.tsv"
    NETSTORM_REGIONGRAPH_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/regiongraph-x86.tsv"
    NETSTORM_GRAPHREMOVE_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/graphremove-x86.tsv"
    NETSTORM_GRAPHLOOKUP_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/graphlookup-x86.tsv"
    NETSTORM_GRAPHREBUILD_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/graphrebuild-x86.tsv"
    NETSTORM_GRAPHRECOVERY_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/graphrecovery-x86.tsv"
    NETSTORM_CONSTRUCTOR_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructors-x86.tsv")

# ctest 에 실행 파일 하나를 테스트 하나로 등록한다. 실패한 검사가 있으면 종료 코드가 1 이다.
# 새 회복 fixture는 해당 소스에만 지정해 기존 검사 전체의 재컴파일을 줄인다.
set_source_files_properties(PriestRegenTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTREGEN_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestregen-x86.tsv\"")
# 사제 삭제 준비의 독립 fixture는 해당 검사 소스에만 지정한다.
set_source_files_properties(PriestPreDestroyTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTDESTROY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestdestroy-x86.tsv\"")
# 실제 보호막 조회와 삭제 준비의 독립 fixture는 해당 검사에만 지정한다.
set_source_files_properties(PriestForcefieldTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTFORCEFIELD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestforcefield-x86.tsv\"")
add_test(NAME netstorm_tests COMMAND netstorm_tests)
# 원본 돌 버튼의 전체 생성/그리기 관찰은 새 검사 소스에서만 읽는다.
set_source_files_properties(GumpVisualTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUMPVISUAL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gumpvisual-x86.tsv\"")
# 원본 전체 ColorSort/명암 생성/질감 배경의 독립 관찰을 이 검사에만 지정한다.
set_source_files_properties(GumpBackgroundTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUMPBACKGROUND_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gumpbackground-x86.tsv\"")
# Carrier/실제 contained 조회의 독립 fixture는 해당 검사 소스에만 지정한다.
set_source_files_properties(CarrierPreDestroyTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIERPREDESTROY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrierpredestroy-x86.tsv\"")
# Damageable 소리 접두/실제 종속 순회의 독립 fixture를 해당 검사에만 지정한다.
set_source_files_properties(DamageablePreDestroyTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DAMAGEABLEPREDESTROY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/damageablepredestroy-x86.tsv\"")

# 실제 종속 해방과 WORD 복사의 독립 fixture는 해당 검사에만 지정한다.
set_source_files_properties(DamageableReleaseTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DAMAGEABLERELEASE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/damageablerelease-x86.tsv\"")

# 사제 나선 탐색·생성/활성화의 독립 fixture는 해당 검사에만 지정한다.
set_source_files_properties(PriestSpawnTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTSPAWN_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestspawn-x86.tsv\"")

# 사제 배치 접두의 실제 기계어 관찰은 해당 검사 소스에만 지정한다.
set_source_files_properties(PriestPlacementTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTPLACEMENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestplacement-x86.tsv\"")

# 사제 배치 미리보기의 실제 지도/관계 관찰은 해당 검사 소스에만 지정한다.
set_source_files_properties(PriestPlacementPreviewTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTPREVIEW_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestpreview-x86.tsv\"")

# 사제 충돌 후보의 독립 원본 관찰 fixture 경로다.
set_source_files_properties(PriestPlacementCollisionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTCOLLISION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestcollision-x86.tsv\"")

# 비패턴 사제 모양의 독립 원본 관찰 fixture 경로다.
set_source_files_properties(PriestPlacementGeometryTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTGEOMETRY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestgeometry-x86.tsv\"")

# 비패턴 사제 픽셀 모양의 독립 원본 관찰 fixture 경로다.
set_source_files_properties(PriestPlacementShapeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTSHAPE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestshape-x86.tsv\"")

# 일반 사제 지형/지역 조회의 독립 원본 관찰 fixture 경로다.
set_source_files_properties(PriestPlacementTerrainTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTTERRAIN_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestterrain-x86.tsv\"")
# 타입 기준점의 실제 속성/ftol 관찰 fixture를 해당 검사에만 지정한다.
set_source_files_properties(TypeHotspotTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TYPEHOTSPOT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/typehotspot-x86.tsv\"")
# 타입별 패턴 생성/전체 순회의 독립 원본 fixture는 해당 검사 소스에만 지정한다.
set_source_files_properties(CanonTypeDecoderTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CANONTYPE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/canontype-x86.tsv\"")

# 일반/패턴 픽셀 모양의 독립 기계어 관찰 경로다.
set_source_files_properties(CanonPixelShapeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CANONSHAPE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/canonshape-x86.tsv\"")

# 일반/패턴 전체 배치 모양의 독립 원본 관찰 경로다.
set_source_files_properties(CanonPlacementGeometryTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CANONGEOMETRY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/canongeometry-x86.tsv\"")

# 일반 배치 접두의 별도 패턴 인자/원본 전역 관찰 경로다.
set_source_files_properties(CanonPlacementTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CANONPLACEMENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/canonplacement-x86.tsv\"")
# 일반 타입/별도 패턴 인자의 미리보기 관찰은 기존 사제 fixture와 분리한다.
target_compile_definitions(netstorm_tests PRIVATE
    "NETSTORM_CANONPREVIEW_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/canonpreview-x86.tsv\"")
# 일반 후보의 실제 중간 구간 관찰은 새 검사 소스에서만 읽는다.
set_source_files_properties(CanonPlacementCollisionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CANONCOLLISION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/canoncollision-x86.tsv\"")
# 일반 후보 지형/초기 권한/최종 지면 누적의 독립 원본 구간을 재생한다.
set_source_files_properties(CanonPlacementTerrainTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CANONTERRAIN_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/canonterrain-x86.tsv\"")
# 후보 권한/방향 소유 관계의 독립 원본 관찰을 해당 검사 소스에서만 읽는다.
set_source_files_properties(CanonPlacementPermissionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CANONPERMISSION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/canonpermission-x86.tsv\"")
# Player 기준점/거리/그래프/종속의 실제 함수 관찰은 해당 검사 소스에서만 읽는다.
set_source_files_properties(PlayerPlacementAnchorTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYERANCHOR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/playeranchor-x86.tsv\"")
# 모양 표면 finder/주변 권한 구간의 독립 원본 관찰을 해당 검사 소스에서만 읽는다.
set_source_files_properties(CanonPlacementSurroundingTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CANONSURROUNDING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/canonsurrounding-x86.tsv\"")
# 최종 표면 관계/특수 지역/실제 반환 구간의 독립 관찰을 해당 검사 소스에서만 읽는다.
set_source_files_properties(CanonPlacementRelationsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CANONRELATIONS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/canonrelations-x86.tsv\"")
# 전체 MayPlace 정상 반환의 독립 관찰을 새 파이프라인 검사에서만 읽는다.
set_source_files_properties(CanonMayPlaceTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CANONMAYPLACE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/canonmayplace-x86.tsv\"")
# outpost의 두 별도 목록 수명 접두 관찰을 새 검사 소스에서만 읽는다.
set_source_files_properties(OutpostLifecycleTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_OUTPOSTLIFECYCLE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/outpostlifecycle-x86.tsv\"")
# 지역 소유 투표 전체 wrapper의 독립 기계어 관찰 경로다.
set_source_files_properties(RegionOwnershipTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_REGIONOWNERSHIP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/regionownership-x86.tsv\"")
# 건설 배치 실행·비용 부족 처리·환불/취소 통지의 독립 원본 관찰이다.
set_source_files_properties(ConstructionPlaceTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONSTRUCTIONPLACE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructionplace-x86.tsv\"")
# 서버 건설 확정 전체 몸체의 독립 원본 관찰이다.
set_source_files_properties(ConstructionConfirmTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONSTRUCTIONCONFIRM_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructionconfirm-x86.tsv\"")
# 로컬 예측 조각 정리 전체 몸체의 독립 원본 관찰이다.
set_source_files_properties(ConstructionClearTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONSTRUCTIONCLEAR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructionclear-x86.tsv\"")
# 사제 보호막 전체 생성 wrapper의 독립 원본 관찰이다.
set_source_files_properties(PriestShieldTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTSHIELD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestshield-x86.tsv\"")
# 사제 postPop 전체 wrapper의 독립 원본 관찰 경로다.
set_source_files_properties(PriestPostPopTailTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTPOSTPOPTAIL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestpostpoptail-x86.tsv\"")

# 원본 낙하 요청/0x25b 관찰을 일반 C++ 검사에서 재생할 경로다.
set_source_files_properties(PriestFallTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTFALL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestfall-x86.tsv\"")

# Carrier 지면 조회/사제 가상 낙하의 독립 원본 관찰을 재생할 경로다.
set_source_files_properties(CarrierCheckTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIERCHECK_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carriercheck-x86.tsv\"")

# 실제 프레임 진행/지정/글자 구간 생성의 독립 원본 관찰을 재생할 경로다.
set_source_files_properties(FrameAdvanceTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FRAMEADVANCE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/frameadvance-x86.tsv\"")

# 실제 공통 Pop/Activate→사제 postPop의 독립 원본 관찰을 재생한다.
set_source_files_properties(PriestPopTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTPOP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestpop-x86.tsv\"")

# 보호막 전용 postPop/Regular/일반 타입 finder의 독립 원본 관찰이다.
set_source_files_properties(ForcefieldLifecycleTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORCEFIELDPOSTPOP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/forcefieldpostpop-x86.tsv\"")

# 소리 프로세스/이름 표의 독립 원본 관찰을 재생한다.
set_source_files_properties(SoundProcessTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SOUNDPROCESS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/soundprocess-x86.tsv\"")

# 소리 재생 계층(전역/위치 재생·정지·화면 위치 계산)의 독립 원본 관찰을 재생한다.
set_source_files_properties(SoundPlayTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SOUNDPLAY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/soundplay-x86.tsv\"")

# 실제 Winmm 읽기를 세 PE의 독립 WAVE 관찰과 대조한다. 장치를 열지 않는다.
set_source_files_properties(SoundDeviceTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SOUNDDEVICE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/sounddevice-x86.tsv\"")

# 소리 제어 여섯 몸체의 독립 원본 관찰이다. CTest는 장치/PE/Python 실행 없이 저장한 결과를 대조한다.
set_source_files_properties(SoundControlTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SOUNDCONTROL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/soundcontrol-x86.tsv\"")

# 실제 음악 채널/공유 음소거 명령 관찰이다. 테스트는 파일/장치/스레드를 열지 않는다.
set_source_files_properties(SoundMusicTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MUSICCONTROL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/musiccontrol-x86.tsv\"")

# 실제 음악 버퍼 생성/채우기의 독립 관찰이다. 기본 검사는 장치/스레드를 실행하지 않는다.
set_source_files_properties(SoundMusicStreamTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MUSICSTREAM_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/musicstream-x86.tsv\"")

# 실제 음악 파일 열기/길이/공개 시작의 두 x87 관찰을 이 검사에만 지정한다.
set_source_files_properties(SoundMusicOpenTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MUSICOPEN_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/musicopen-x86.tsv\"")
# 상위 음악 옵션/선택의 독립 기계어 관찰이다. 기본 C++ 검사는 게임/Python을 실행하지 않는다.
set_source_files_properties(SoundMusicSelectionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MUSICSELECTION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/musicselection-x86.tsv\"")
# 두 음악 채널/worker 초기화·종료의 독립 기계어 관찰이다. 실제 Windows worker 검사는 원본/장치를 열지 않는다.
set_source_files_properties(SoundMusicRuntimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MUSICRUNTIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/musicruntime-x86.tsv\"")

# 장면별 음악 감독(곡 요청·다음 곡·프레임·시작·날씨)의 독립 원본 관찰을 재생한다.
set_source_files_properties(SoundSceneMusicTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SCENEMUSIC_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/scenemusic-x86.tsv\"")

# 팔레트 색 검색의 세 실제 PE 관찰이다. 기본 CTest는 원본/창/장치를 실행하지 않고 저장한 관찰을 비교한다.
set_source_files_properties(ScreenTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PALETTECOLOR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/palettecolor-x86.tsv\"")

# 번개 생성/초기화/진행/중단의 실제 x86 관찰 파일을 새 검사에만 전달한다.
set_source_files_properties(PaletteFlashTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PALETTEFLASH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/paletteflash-x86.tsv\"")

# 전체 파일 팔레트 로더/색 표의 독립 x86 관찰이다. CTest는 원본/장치를 실행하지 않는다.
set_source_files_properties(PaletteColorsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PALETTECOLORS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/palettecolors-x86.tsv\"")

# 건설 배치 통지 처리기의 독립 원본 관찰이다. CTest는 원본 게임/Python을 실행하지 않는다.
set_source_files_properties(ConstructionNoticeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONSTRUCTIONNOTICE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructionnotice-x86.tsv\"")

# 서버 건설 요청 전체의 독립 원본 관찰이다. CTest는 실제 게임/Python을 실행하지 않는다.
set_source_files_properties(ConstructionRequestTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONSTRUCTIONREQUEST_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructionrequest-x86.tsv\"")

# 로컬 건설 배치 전체의 저장 PE 관찰이다. CTest는 원본 게임/Python을 실행하지 않는다.
set_source_files_properties(ConstructionLocalTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONSTRUCTIONLOCAL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructionlocal-x86.tsv\"")

# 커서 내려놓기의 세 실제 PE 관찰이다. 기본 검사는 게임/창/Python을 실행하지 않는다.
set_source_files_properties(CursorDropTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CURSORDROP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cursordrop-x86.tsv\"")

# 생산 칸 반환/contained 생성의 세 실제 PE 관찰이다. 기본 검사는 게임/Python을 실행하지 않는다.
set_source_files_properties(ReturnPieceTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_RETURNPIECE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/returnpiece-x86.tsv\"")

# 건설 밀어내기/섬 정리의 독립 PE 관찰이다. 기본 검사는 실제 게임/Python을 실행하지 않는다.
set_source_files_properties(ConstructionEffectsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONSTRUCTIONEFFECTS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructioneffects-x86.tsv\"")

# 소유 사제 조회 전체의 세 PE 관찰이다. CTest는 원본 게임/Python을 실행하지 않는다.
set_source_files_properties(PriestLookupTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTLOOKUP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestlookup-x86.tsv\"")

# 건설 생성/이동 전체와 공급원 소비의 독립 관찰은 해당 검사에만 지정한다.
set_source_files_properties(ConstructionBuilderTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONSTRUCTIONBUILDER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructionbuilder-x86.tsv\";NETSTORM_CONSTRUCTIONTIMER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructiontimer-x86.tsv\"")

# 건설 프로세스 시작/진행/완료의 독립 PE 관찰이다. CTest는 원본 게임/Python을 실행하지 않는다.
set_source_files_properties(ConstructionProcessTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONSTRUCTIONPROCESS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructionprocess-x86.tsv\"")

# 끝 시각 재설정 전체의 세 PE 관찰은 실제 host 연결 검사에서만 읽는다.
set_source_files_properties(ConstructionTimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONSTRUCTIONTIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructiontime-x86.tsv\"")

# 건설 상태의 독립 원본 패킷/필드 관찰만 읽으며 원본 게임을 실행하지 않는다.
set_source_files_properties(ConstructionDataTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONSTRUCTIONDATA_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructiondata-x86.tsv\"")

# 지정 free form/즉시 단일 분배의 저장 PE 관찰만 읽으며 실제 게임을 실행하지 않는다.
set_source_files_properties(ProcessFormTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PROCESSFORM_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/processform-x86.tsv\"")
set_source_files_properties(ProcessTransmitTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PROCESSTRANSMIT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/processtransmit-x86.tsv\"")
set_source_files_properties(FortObjectLoadTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORTOBJECTLOAD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fortobjectload-x86.tsv\"")
set_source_files_properties(FortFinishOwnerTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORTFINISHOWNER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fortfinishowner-x86.tsv\"")
set_source_files_properties(GunProcessTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUNPROCESS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gunprocess-x86.tsv\"")
set_source_files_properties(RawPathRuntimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PATHRUNTIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/pathruntime-x86.tsv\"")
set_source_files_properties(RawPathSearchTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PATHSEARCH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/pathsearch-x86.tsv\";NETSTORM_PATHINIT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/pathinit-x86.tsv\"")

# 내장 Form/공통 Unpop/풀 재확보의 두 실제 PE 600개 저장 관찰을 직접 대조한다.
set_source_files_properties(FormTakeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORMTAKE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/formtake-x86.tsv\"")

# 종속 조회/삭제의 저장 PE 관찰만 읽으며 실제 게임/Python은 실행하지 않는다.
set_source_files_properties(ContainedLookupTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONTAINED_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/contained-x86.tsv\"")

# 건설 표시 생성/초기화의 저장 PE 관찰만 읽으며 게임/Python은 실행하지 않는다.
set_source_files_properties(ConstructionVisualTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONSTRUCTIONVISUAL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructionvisual-x86.tsv\"")

# 건설 프레임 전체 몸체의 저장 PE 관찰만 읽고 실제 게임/장치를 실행하지 않는다.
set_source_files_properties(ConstructionFrameTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONSTRUCTIONFRAME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructionframe-x86.tsv\"")

# 표시 등록/소멸자의 독립 PE 관찰만 읽으며 원본 게임/장치는 실행하지 않는다.
set_source_files_properties(ConstructionLifetimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONSTRUCTIONLIFETIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructionlifetime-x86.tsv\"")

# 가시 표시 수집/환산/정렬 비교의 독립 PE 관찰을 새 검사에서만 읽는다.
set_source_files_properties(RenderCollectionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_RENDERCOLLECTION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/rendercollection-x86.tsv\"")

# 원본 CRT의 판본별 동률/교환 관찰을 새 검사에서만 읽는다.
set_source_files_properties(DrawSortTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DRAWSORT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/drawsort-x86.tsv\"")

# 공통 표시 병합/분배의 상위 Renderer 독립 관찰이다. CTest는 원본 게임/Python/장치를 실행하지 않는다.
set_source_files_properties(DrawSubmissionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DRAWSUBMISSION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/drawsubmission-x86.tsv\"")
# UI 트리/좌표의 독립 원본 기계어 관찰이다.
target_compile_definitions(netstorm_tests PRIVATE
    "NETSTORM_GUMPCOLLECTION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gumpcollection-x86.tsv\"")

# 실제 건설 프로세스 제출 순서도 같은 독립 동률 관찰과 비교한다.
set_source_files_properties(ConstructionVisualSystemTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DRAWSORT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/drawsort-x86.tsv\"")

# 행별 지면/다리 묶음의 실제 PE 관찰은 이 검사 소스에서만 읽는다.
set_source_files_properties(TileGroupCollectionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TILEGROUP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/tilegroup-x86.tsv\"")

# 일반 자산/그림자의 실제 PE 관찰은 이 검사 소스에서만 읽는다.
set_source_files_properties(ObjectCollectionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_OBJECTCOLLECTION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/objectcollection-x86.tsv\"")

# 커서 미리보기의 부분 출력/두 레이어와 준비된 SP 읽기 실제 관찰이다.
set_source_files_properties(PreviewCollectionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PREVIEWCOLLECTION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/previewcollection-x86.tsv\"")

# 미리보기 Draw의 전체 분기/격자/색 표/문구 배치 관찰이다.
set_source_files_properties(PreviewDrawTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PREVIEWDRAW_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/previewdraw-x86.tsv\"")

# 일반 sprite Draw의 세 판본별 전체 기계어 관찰이다.
set_source_files_properties(SpriteDrawTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SPRITEDRAW_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/spritedraw-x86.tsv\"")

# Gump Draw의 전체 클립 보호/가상 호출 관찰은 이 검사 소스에서만 읽는다.
set_source_files_properties(GumpDrawTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUMPDRAW_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gumpdraw-x86.tsv\"")

# 기본/루트 생성의 전체 바이트와 1000개 등록 칸 관찰은 이 검사 소스에서만 읽는다.
set_source_files_properties(GumpCreateTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUMPCREATE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gumpcreate-x86.tsv\"")

# Gump 트리 전체 바이트/콜백 당시 상태는 이 검사 소스에서만 읽는다.
set_source_files_properties(GumpTreeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUMPTREE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gumptree-x86.tsv\"")

# 지연 삭제/기본 소멸자의 전체 표/노드/콜백 상태를 이 검사 소스에서만 읽는다.
set_source_files_properties(GumpLifetimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUMPLIFETIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gumplifetime-x86.tsv\"")

# 커서 선택/필터/가상 이벤트 당시 전체 노드·전역의 실제 관찰이다.
set_source_files_properties(GumpEventsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUMPEVENTS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gumpevents-x86.tsv\"")

# 입력 캡처/dialog/overlay의 실제 전체 표·노드·전역·콜백 기록이다.
set_source_files_properties(GumpInputTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUMPINPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gumpinput-x86.tsv\"")

# 실제 세 PE의 통지/idle/재그리기 전체 몸체와 콜백 당시 전체 상태를 저장한 관찰이다.
set_source_files_properties(GumpFrameTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUMPFRAME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gumpframe-x86.tsv\"")

# 전체 버튼 노드/표/콜백과 실제 Gump 하위 몸체를 관찰한 세 PE의 전수 입력이다.
set_source_files_properties(ButtonGumpTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BUTTONGUMP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/buttongump-x86.tsv\";NETSTORM_BUTTONGUMP_PATCH_CASES=252;NETSTORM_BUTTONGUMP_CD_CASES=245")

# 원본 폭 표/논리 높이와 직접/기본 Gump 위임의 독립 PE 출력이다. 게임/원본 자산은 실행하지 않는다.
set_source_files_properties(GumpTextTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUMPTEXT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gumptext-x86.tsv\"")

# 실제 세 PE의 글리프/색/로그 호출 관찰이다. 기본 CTest는 원본 게임/Python/창을 실행하지 않는다.
set_source_files_properties(GumpGlyphTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUMPGLYPH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gumpglyph-x86.tsv\"")

# 전체 배경 Draw/CRT/소프트웨어 fill의 세 실제 PE 관찰이다. 기본 검사는 게임/원본/Python을 실행하지 않는다.
set_source_files_properties(GumpBackgroundDrawTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUMPBACKGROUNDDRAW_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gumpbackgrounddraw-x86.tsv\"")

# 실제 두 PE의 메뉴 크기/확장/스택 콜백 당시 상태를 이 검사 소스에서만 읽는다.
set_source_files_properties(MenuGumpTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MENUGUMP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/menugump-x86.tsv\"")

# 감시 중첩 삭제/Content 정렬·피해의 두 PE 독립 출력이며 기본 CTest는 게임/원본/창을 실행하지 않는다.
set_source_files_properties(FormLifecycleTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORMLIFECYCLE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/formlifecycle-x86.tsv\";NETSTORM_FORMLIFECYCLE_CASES=456")

# 실제 두 PE의 너겟 preDestroy/구조 연결·전체 상태 관찰이다. 기본 검사는 원본 게임/창을 실행하지 않는다.
set_source_files_properties(ContentLifetimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONTENTLIFETIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/contentlifetime-x86.tsv\"")

# 지정 ProcessForm 재수신의 실제 두 PE 관찰 입력이다.
set_source_files_properties(ProcessRetakeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PROCESSRETAKE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/processretake-x86.tsv\"")

# UI 정리/루트 교체와 실제 사제 상태 기반 승패의 두 PE 관찰 입력이다.
set_source_files_properties(GumpResetTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_UIRESET_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/uireset-x86.tsv\"")
set_source_files_properties(MissionOutcomeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MISSIONOUTCOME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/missionoutcome-x86.tsv\"")
set_source_files_properties(RawButtonControlsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_RAWBUTTON_VISUAL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gumpvisual-x86.tsv\"")

# SP 저장 비트의 실제 회전과 lazy 초기화가 남긴 10.78 PE 독립 출력이다.
set_source_files_properties(SpRotateTests.cpp SpStoreNoticeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SPROTATE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/sprotate-x86.tsv\"")

# 건물 가상 postPop과 일반 Pop/Unpop 옆면의 독립 원본 관찰이다.
set_source_files_properties(AssetPostPopTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_ASSETPOSTPOP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/assetpostpop-x86.tsv\";NETSTORM_ASSETPLAYER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/asset-player-x86.tsv\"")
# Factory/아비어리의 실제 일반 finder·프레임 구간·목록 등록 관찰이다.
set_source_files_properties(FactoryPostPopTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FACTORYPOSTPOP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/factorypostpop-x86.tsv\"")
# 미니맵 큐의 고유 등록·카메라 비교·전체/부분 갱신 실제 PE 관찰이다.
set_source_files_properties(MetadisplayDirtyTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_METADISPLAYDIRTY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/metadisplaydirty-x86.tsv\"")
# 실제 서버 Path 공유 버퍼와 두 판본 Prepare 속도 전달 관찰이다.
set_source_files_properties(RawPathDataTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PATHDATA_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/pathdata-x86.tsv\";NETSTORM_PATHPREPARE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/pathprepare-x86.tsv\"")
# 실제 Gun 표적 finder·각도·MayShoot 두 판본 관찰이다.
set_source_files_properties(GunTargetTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUNTARGET_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/guntarget-x86.tsv\"")
set_source_files_properties(BuildingSpaceTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BUILDINGSPACE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/buildingspace-x86.tsv\"")

# 사제 월드의 실제 타입별 이동 Process selector와 전역 입력의 독립 원본 관찰이다.
set_source_files_properties(RawPriestWorldBindingsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTWORLDEVENTS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestworldevents-x86.tsv\"")

# 건설 운반 객체 도착의 실제 finder/시작/예측 대기/자기 삭제 두 PE 관찰이다.
set_source_files_properties(ConstructionArrivalTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONSTRUCTIONARRIVAL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructionarrival-x86.tsv\"")

# 실제 사제 경로 시작/프로세스 종류 선택과 Gun 애니메이션 및 자산 Handle의 독립 PE 관찰이다.
set_source_files_properties(RawPathStartTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PATHSTART_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/pathstart-x86.tsv\";NETSTORM_PATHPROCESSTYPE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/pathprocesstype-x86.tsv\"")
set_source_files_properties(GunAnimationTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUNANIMATION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gunanimation-x86.tsv\"")
set_source_files_properties(AssetRegularTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_ASSETREGULAR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/assetregular-x86.tsv\"")
set_source_files_properties(RegionPaintTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_REGIONPAINT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/regionpaint-x86.tsv\"")

# 썬 캐논 투사체 생성/비행·직접 피해 시각과 신전 Ascend 정리의 실제 두 PE 입력이다.
set_source_files_properties(MissileTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUNMISSILE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gunmissile-x86.tsv\"")
set_source_files_properties(GunHitTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUNHIT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gunhit-x86.tsv\"")
set_source_files_properties(VortexAscendTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_VORTEXASCEND_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/vortexascend-x86.tsv\"")

# 실제 채집 패킷·사제 피격과 기존 HP 전환/피해 효과 판정의 양판본 원본 입력이다.
set_source_files_properties(GeyserMinedTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GEYSERMINED_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/geysermined-x86.tsv\"")
set_source_files_properties(PriestDamageTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTDAMAGE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestdamage-x86.tsv\"")

# 실제 경로 해제의 두 판본 차이와 초기 지형의 독립 CRT/공유 후보 선택을 대조한다.
set_source_files_properties(PathCleanupTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PATHCLEANUP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/pathcleanup-x86.tsv\"")
set_source_files_properties(TerrainStampTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TERRAINSTAMP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/terrainstamp-x86.tsv\"")

# 신전이 요청하는 실제 사제 K~P 첫 프레임과604 SharedRegular 예약 wrapper의 양판본 입력이다.
set_source_files_properties(PriestRitualActionsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTRITUALACTIONS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestritualactions-x86.tsv\"")

# 썬 디스크 발사기71의 별도1888개 투사체 입력이며 이전 썬 캐논296개와 합치지 않는다.
set_source_files_properties(ArcherMissileTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_ARCHERMISSILE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/archermissile-x86.tsv\"")

# 실제 썬 디스크 발사기 애니메이션과 mutable100개 섬 레코드의 양판본 독립 입력이다.
set_source_files_properties(ArcherAnimationTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUNARCHER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gunarcher-x86.tsv\"")
set_source_files_properties(IslandRuntimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_ISLANDRUNTIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/islandruntime-x86.tsv\"")
set_source_files_properties(VortexOwnerTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_VORTEXOWNER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/vortex-owner-x86.tsv\"")

# 실제 신전 의식 상위와 초기 지형 constructor/경계문자의 정상·assert 결과다.
set_source_files_properties(TempleRitualTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TEMPLERITUAL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/templeritual-x86.tsv\"")
set_source_files_properties(TerrainContextTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TERRAINCONTEXT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/terraincontext-x86.tsv\"")

# 실제Rune 파생Pop/건설시작과7/10/25초의정상출력은상위Temple 요청대조와별도입력이다.
set_source_files_properties(RunePostPopTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_RUNEPOSTPOP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/runepostpop-x86.tsv\"")

# 실제 현재 섬 검색·일반 피해·군집 단일배치·초기 성장의 고유 양판본 입력이다.
set_source_files_properties(IslandQueriesTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_ISLANDQUERIES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/islandqueries-x86.tsv\"")
set_source_files_properties(DamageableHitTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DAMAGEABLEHIT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/damageablehit-x86.tsv\"")
set_source_files_properties(FarmClusterTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FARMCLUSTER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/farmcluster-x86.tsv\"")
set_source_files_properties(TerrainGrowthTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TERRAINGROWTH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/terraingrowth-x86.tsv\"")
# 군도 공유 helper의 독립 PE 관측을 해당 검사에만 공급한다.
set_source_files_properties(TerrainArchHelpersTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TERRAIN_ARCH_HELPERS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/terrain-arch-helpers-x86.tsv\"")

# 실제 충돌/기본방어 입력과 기존Ascend Count40개의 live3204바이트 재사용 검사다.
set_source_files_properties(GunImpactTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUNIMPACT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gunimpact-x86.tsv\"")
set_source_files_properties(SquidDefenseTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SQUIDDEFENSE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/squiddefense-x86.tsv\"")
set_source_files_properties(VortexIslandBindingTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_VORTEXASCEND_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/vortexascend-x86.tsv\"")

# 실제썬디스크TYPE/좁은의식·Altar후속/초기섬배치·SP전수입력의단위11 검사다.
set_source_files_properties(ArcherTypeDataTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_ARCHERTYPE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/archertype-x86.tsv\"")
set_source_files_properties(DaisRegularTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DAISREGULAR_CORE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/daisregular-core-x86.tsv\"")
set_source_files_properties(AltarSacrificeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_ALTARSACRIFICE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/altarsacrifice-x86.tsv\"")
set_source_files_properties(IslandBuilderTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_ISLANDBUILDER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/islandbuilder-x86.tsv\"")
set_source_files_properties(FortMoneyLoadTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORTMONEY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fortmoney-x86.tsv\"")
# 실제피해반응/현재Regular 재설정·대피의414고유입력이다.
set_source_files_properties(DudeNoticeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DUDENOTICE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dudenotice-x86.tsv\"")

# 실제 수명·상위 의식·피해 후처리·Burning 생성/입자의 별도 고유 원본 입력이다.
set_source_files_properties(DaisLifecycleTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DAISLIFECYCLE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/daislifecycle-current-x86.tsv\"")
set_source_files_properties(DaisProgressTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DAISPROGRESS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/daisprogress-x86.tsv\"")
set_source_files_properties(DamageablePostDestroyTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DAMAGEABLEPOSTDESTROY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/damageablepostdestroy-x86.tsv\"")
set_source_files_properties(BurningVisualTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BURNINGPROCESS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/burningprocess-constructor-x86.tsv\"")
set_source_files_properties(BurningParticleTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BURNINGPARTICLE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/burningparticle-x86.tsv\"")

# 실제 작업 설정/저장 후처리와 포획부착의 독립 원본 및 같은 Host 소비자를 대조한다.
set_source_files_properties(FortMetaLoadTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORTMETA_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fortmeta-x86.tsv\"")
set_source_files_properties(DudeTaskTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DUDETASK_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dudetask-x86.tsv\"")
set_source_files_properties(DaisContentNoticeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DAISCONTENTNOTICE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/daiscontentnotice-x86.tsv\"")

# 실제 Dude 생성/전체 Fort 부모 및 내부 Form 그래프의 독립 원본 결과다.
set_source_files_properties(DudeSpawnTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DUDESPAWN_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dudespawn-x86.tsv\"")
set_source_files_properties(FortWorldLoadTests.cpp FortWorldLoadBindingTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORTWORLDLOAD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fortworldload-x86.tsv\"")
set_source_files_properties(GraphFormsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GRAPHFORMS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/graphforms-x86.tsv\"")

# 의식 단계에서 실제 Bridge/Path 준비와 같은 Host 소비자를 대조한다.
set_source_files_properties(DaisBridgeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DAISBRIDGE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/daisbridge-x86.tsv\"")

# 실제 Dude 드롭 부모와 같은 생성/Host/Task 연결의 독립308행이다.
set_source_files_properties(DudeDropTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DUDEDROP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dudedrop-x86.tsv\"")

# 실제 Player와 도착 처리·픽셀 캡처의 단위14 원본 자료를 각 검사에만 공급한다.
set_source_files_properties(BurningSourcesTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BURNINGSOURCES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/burningsources-x86.tsv\"")
set_source_files_properties(ShapeToBufferTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SHAPETOBUFFER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/shape-to-buffer-x86.tsv\"")
set_source_files_properties(DudeSpaceTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DUDESPACE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dude-space-x86.tsv\"")
set_source_files_properties(GeyserAiRegistrationTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GEYSER_AI_REGISTRATION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/geyser-ai-registration-x86.tsv\"")
set_source_files_properties(PriestHaltTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTHALT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priesthalt-x86.tsv\"")
set_source_files_properties(CarrierArrivalTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIERARRIVAL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrierarrival-x86.tsv\"")
set_source_files_properties(PlayerWorldTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_WORLD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-world-x86.tsv\"")
# 각 새 검사에서 독립 원본 fixture를 읽도록 해당 번역단위에만 경로를 지정한다.
set_source_files_properties(CampaignWorldLoadTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CAMPAIGN_WORLDLOAD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/campaign-worldload-x86.tsv\"")
set_source_files_properties(PlayerRegularTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_REGULAR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-regular-x86.tsv\"")
set_source_files_properties(BurningFrameTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BURNINGFRAME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/burningframe-x86.tsv\"")

# 새 현재 방향/Factory 독립 원본 입력은 해당 번역단위에서만 읽는다.
set_source_files_properties(CampaignNativeFrameTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CAMPAIGN_FRAME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/campaign-frame-x86.tsv\"")

# 현재 ProcessForm 가상34의 독립 PE 입력을 해당 소비자에만 제공한다.
set_source_files_properties(CampaignTargetTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUN_DEPEND_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gun-depend-x86.tsv\"")

# 새 신전 활성 표시의 독립 native 변경표를 해당 검사에서만 읽는다.
set_source_files_properties(VortexDisplayTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_VORTEX_DISPLAY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/vortex-display-x86.tsv\"")

# 포구/충돌 상자와 썬 캐논 방향 일치/불일치 사정선의 독립 원본 입력이다.
set_source_files_properties(ProjectileGeometryTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PROJECTILE_GEOM_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/projectile-geom-x86.tsv\";NETSTORM_CANNON_RAYEND_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cannon-rayend-x86.tsv\"")

# 썬 디스크 예약 Handle의 독립 요청/반환 입력이다.
set_source_files_properties(DiscRegularTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DISC_REGULAR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/disc-regular-x86.tsv\"")

# 실제 총→사제 호출 사슬의 별도 독립 원본 입력이다.
set_source_files_properties(CampaignHitTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CAMPAIGN_HIT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/campaign-hit-x86.tsv\"")

# 실제 생산 초기화에 필요한 원본 CRT/게임 시드의 별도 입력이다.
set_source_files_properties(CampaignSeedTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CAMPAIGN_SEED_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/campaign-seed-x86.tsv\"")

# 실제 Player9 송신 분배의 독립 원본 입력이다.
set_source_files_properties(BattleBroadcastTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BATTLE_BCAST_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/battle-bcast-x86.tsv\";NETSTORM_FLYER_COMMAND_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/flyer-command-x86.tsv\"")

# 현재 호스트에서 관찰한 두 판본의 창 제목 선택/설정 인자 자료다.
set_source_files_properties(WindowTitleTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_WINDOW_TITLE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/window-title-x86.tsv\"")

# 초기 시야/실제 x87 중심 변환의 두 판본 독립 관찰이다.
set_source_files_properties(CameraHomeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CAMERA_HOME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/camera-home-x86.tsv\";NETSTORM_VIEWSPOT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/viewspot-x86.tsv\"")
  set_source_files_properties(FormPacketTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORM_PACKET_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/form-packet-x86.tsv\"")

# 실제 PATCH Player 피해 래퍼의 AI 호출 경계 관찰이다.
set_source_files_properties(CampaignNoticeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_DAMAGE_NOTICE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-damage-notice-x86.tsv\"")

# 실제 PATCH fencemark 전체 표적/교차/포구의 원본 관찰이다.
set_source_files_properties(FenceTargetTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FENCE_TARGET_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fence-target-x86.tsv\"")

# 원본 레인 신전 가상 Draw의 두 판본 호출 순서다.
set_source_files_properties(RainDrawTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_RAIN_DRAW_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/rain-draw-x86.tsv\"")

# 원본 메시지 표/기한/idle의 명시 경계 관찰이다.
set_source_files_properties(WarningTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_WARNINGS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/warnings-x86.tsv\"")

# 실제 PATCH 사제 메뉴/선택 관문의 독립 기계어 관찰을 전수 재생한다.
set_source_files_properties(PriestMenuTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIESTMENU_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestmenu-x86.tsv\"")

# 실제 Player 로그인/동맹/brain필드수명의고유기계어관찰을전수대조한다.
set_source_files_properties(PlayerParticipationTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_PARTICIPATION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-participation-x86.tsv\"")

# 실제 미션 공통 게이트와 Early1/Totalmade의 독립 원본 입력 경로다.
set_source_files_properties(MissionFrameGateTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MISSIONFRAME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/missionframe-x86.tsv\"")
set_source_files_properties(TutorialOneTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TUTORIAL_ONE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/tutorial-one-x86.tsv\"")

# 공통 게이트와 같은 상태에서 실행하는 실제 Tutorial2의 독립 원본 입력이다.
set_source_files_properties(TutorialTwoTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TUTORIALTWO_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/tutorial-two-x86.tsv\"")

# 실제 두 PE의 지면 소유자/float snap/CRT 독립 입력이다.
set_source_files_properties(RegionOwnerTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_REGION_OWNER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/region-owner-x86.tsv\"")

# 실제 로컬 간헐천 생성/난수/최근 목록의 독립 원본 입력이다.
set_source_files_properties(LocalGeyserTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_LOCALGEYSER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/local-geyser-x86.tsv\";NETSTORM_GEYSER_PLACEMENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/geyser-placement-x86.tsv\"")

# 실제 미션 시작/AI 설정의 독립 원본 결과다.
set_source_files_properties(MissionStartTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MISSION_START_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mission-start-x86.tsv\"")
# 미션 Start/AI 설정의 순수 효과와 원문 fixture만 검사하고 실제 AI/전투/통신을 실행하지 않는다.
add_executable(netstorm_cd_mission_start_tests FocusedTestMain.cpp MissionStartTests.cpp)
target_link_libraries(netstorm_cd_mission_start_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_cd_mission_start_tests)

# 두 실제 PE의 기본 HTML 본문 변환을 독립 입력으로 재생한다.
set_source_files_properties(HtmlTextParserTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_HTMLTEXT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/htmltext-x86.tsv\"")

# 실제 토큰/인라인 명령/Config/문자열80칸 고리를 대조한다.
set_source_files_properties(ScriptCommandTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SCRIPT_COMMAND_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/script-command-x86.tsv\"")

# 실제 Player 기술 제거/생성/목록을 대조한다.
set_source_files_properties(PlayerTechnologyTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_TECHNOLOGY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-technology-x86.tsv\"")

# 실제 Player 간헐천 배치 사각형과 패턴/회전을 대조한다.
set_source_files_properties(PlayerGeyserBoundsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_GEYSER_BOUNDS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-geyser-bounds-x86.tsv\"")

# 실제 건설 패킷의 전체512바이트/가변길이를 대조한다.
set_source_files_properties(ConstructionPacketTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONSTRUCTION_PACKET_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/construction-packet-x86.tsv\"")

# 실제 AI 생성자/소멸자의 전체 소유 저장소를 대조한다.
set_source_files_properties(AiBrainTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_AI_BRAIN_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/ai-brain-x86.tsv\"")

# 실제 Player 내용물 통지와 같은 세션 공통 삭제를 대조한다.
set_source_files_properties(CampaignLifetimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_CONTENT_NOTICE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-content-notice-x86.tsv\"")

# 실제 AI 초기갱신 원문을 대조한다.
set_source_files_properties(AiBrainInitialUpdateTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_AI_INITIAL_UPDATE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/ai-initial-update-x86.tsv\"")

# 실제 TYPE mana 후처리와 같은 보호 자산 188개 공급을 대조한다.
set_source_files_properties(TypeRequiredEnergyTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TYPE_ENERGY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/type-required-energy-x86.tsv\"")

# 실제 채팅 기록과 단독 미션 전송의 독립 기계어 관찰 경로다.
set_source_files_properties(ChatChannelsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CHAT_CHANNELS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/chat-channels-x86.tsv\"")
set_source_files_properties(LocalMissionTransportTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_LOCAL_MISSION_TRANSPORT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/local-mission-transport-x86.tsv\"")

# 실제 Guide/Advance와 포획된 사제를 포함한 참여 상태의 독립 원본 기대값이다.
set_source_files_properties(MissionGuideTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MISSION_GUIDE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mission-guide-x86.tsv\"")
set_source_files_properties(PriestParticipationTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIEST_PARTICIPATION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priest-participation-x86.tsv\"")
set_source_files_properties(TutorialLaterTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TUTORIAL_LATER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/tutorial-later-x86.tsv\"")
set_source_files_properties(MissionLoginTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MISSION_LOGIN_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mission-login-x86.tsv\"")
set_source_files_properties(MissionLoginTimerTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MISSION_LOGIN_TIMER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mission-login-timer-x86.tsv\"")
set_source_files_properties(MissionClientPacketsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MISSION_CLIENT_PACKETS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mission-client-packets-x86.tsv\"")
set_source_files_properties(MissionServerPacketsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MISSION_SERVER_PACKETS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mission-server-packets-x86.tsv\"")

# 실제 옵션과 현재 생산 Deck/Factory 재계산의 독립 원본 기대값이다.
set_source_files_properties(MissionBattleOptionsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MISSION_BATTLE_OPTIONS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mission-battle-options-x86.tsv\";NETSTORM_MISSION_OPTION_RESET_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mission-option-reset-x86.tsv\"")
# CD/패치 미션 옵션 초기화만 이름 필터로 실행할 수 있는 집중 대상을 만든다. 다른 전투·MP 검사를 자동 실행하지 않는다.
add_executable(netstorm_mission_option_reset_tests FocusedTestMain.cpp MissionBattleOptionsTests.cpp)
target_link_libraries(netstorm_mission_option_reset_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_mission_option_reset_tests)
# CD Player의 순수 초기화·장기 소유자·메뉴 SID 진단을 비MP 이름 필터로 검증한다.
add_executable(netstorm_cd_player_startup_tests FocusedTestMain.cpp PlayerInitializationTests.cpp ClientPlayerRecordsTests.cpp CdBattleCompletionTests.cpp)
target_link_libraries(netstorm_cd_player_startup_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_cd_player_startup_tests)
target_sources(netstorm_tests PRIVATE CdBattleCompletionTests.cpp)
set_source_files_properties(ProductionDeckTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRODUCTION_DECK_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/production-deck-x86.tsv\";NETSTORM_PRODUCTION_REFRESH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/production-refresh-x86.tsv\"")
set_source_files_properties(FortImagePacketsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_IMAGE_PACKETS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-image-packets-x86.tsv\"")
set_source_files_properties(MissionSettingsPacketTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MISSION_SETTINGS_PACKET_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mission-settings-packet-x86.tsv\"")
set_source_files_properties(LocalMissionStateTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_LOCAL_MISSION_STATE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/local-mission-state-x86.tsv\"")
set_source_files_properties(VortexPreDestroyTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_VORTEX_PRE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/vortex-pre-x86.tsv\"")

# buried의 현재 QA/개별 할당/예약 순서를 원본 기계어 결과와 대조한다.
set_source_files_properties(BuriedPostPopTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BURIED_POSTPOP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/buried-postpop-x86.tsv\"")

# 썬 아비어리의 네 원문 범위를 독립 기계어 기대값으로 대조한다.
set_source_files_properties(SunAviaryProcessTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SUN_AVIARY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/sun-aviary-x86.tsv\"")

# 펜스 접두/이웃/검색점은 서로 다른 원문 관찰 자료로 대조한다.
set_source_files_properties(FencePostPopTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FENCE_POSTPOP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fence-postpop-x86.tsv\"")
set_source_files_properties(FenceNeighborsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FENCE_NEIGHBORS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fence-neighbors-x86.tsv\"")
set_source_files_properties(FenceLineTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FENCE_LINE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fence-line-x86.tsv\"")

# Gunanim 프레임→방향은 실제 원본 함수 반환값과 대조한다.
set_source_files_properties(GunAngleTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUN_ANGLE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gun-angle-x86.tsv\"")

# 원본 Graph 초기화는 전체255행의 바이트 보존과 대조한다.
set_source_files_properties(GraphResetTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GRAPH_RESET_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/graph-reset-x86.tsv\"")

# 실제 색 표/섬 프레임 요청은 원본216개 독립 입력과 대조한다.
set_source_files_properties(PlayerColorTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_COLOR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-color-x86.tsv\"")

# 별도 원본 Rain 생성/후처리/Frame/writer의1602개 전체 출력이다.
set_source_files_properties(RainAviaryProcessTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_RAIN_AVIARY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/rain-aviary-x86.tsv\"")

# 실제 오벨리스크 Handle의 전체 바이트/반환/난수/표시 순서를 대조한다.
set_source_files_properties(BuriedRegularTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BURIED_REGULAR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/buried-regular-x86.tsv\"")

# 썬 바리케이드의 실제 제어/재조회/선택 효과 순서를 독립 원본과 대조한다.
set_source_files_properties(FenceRegularTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FENCE_REGULAR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fence-regular-x86.tsv\";NETSTORM_FENCE_EVENT3_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fence-event3-x86.tsv\"")

# 실제 일반 finder와 끝점 태그의 원본 삭제 선택을 비교한다.
set_source_files_properties(FenceMarkerClearTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FENCE_MARKER_CLEAR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fence-marker-clear-x86.tsv\"")

# 실제 표식/포스필드/재생성의 독립 원본 전체 결과를 비교한다.
set_source_files_properties(FenceCreateTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FENCE_CREATE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fence-create-x86.tsv\"")

set_source_files_properties(FlyerPostPopTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FLYER_POSTPOP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/flyer-postpop-x86.tsv\"")

set_source_files_properties(FlyerFrameTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FLYER_FRAME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/flyer-frame-x86.tsv\"")

set_source_files_properties(FlyerTargetTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FLYER_TARGET_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/flyer-target-x86.tsv\"")

set_source_files_properties(CrossbowAnimationTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CROSSBOW_ANIMATION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/crossbow-animation-x86.tsv\"")

set_source_files_properties(CannonFireTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CANNON_FIRE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cannon-fire-x86.tsv\"")

# 실제 크로스보우 포구·생성·방향·비행의 독립 원본 결과다.
set_source_files_properties(CrossbowMissileTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CROSSBOW_MISSILE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/crossbow-missile-x86.tsv\"")

# 썬더 캐논의 실제 가상 피해·방어/HP/권한·섬 경고를 독립 원본과 대조한다.
set_source_files_properties(CampaignDamageTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CAMPAIGN_DAMAGE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/campaign-damage-x86.tsv\"")

# 실제 AI 피해 목록의 전체 본체/네 backing/효과 순서를 독립 원본과 대조한다.
set_source_files_properties(AiDamageTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_AI_DAMAGE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/ai-damage-x86.tsv\"")

# 실제9개 소유자 색표와 보호 SHP의 mapped 캡처 전체 원문이다.
target_sources(netstorm_tests PRIVATE OwnerCaptureTests.cpp)
# 실제 파편 생성/준비/반납의 전체 원문이다.
target_sources(netstorm_tests PRIVATE ShrapnelLifetimeTests.cpp)
# 비행 사망 뒤 홈 풀의 실제 상태/난수/지연 원문이다.
target_sources(netstorm_tests PRIVATE RainHomeNoticeTests.cpp)
set_source_files_properties(RainHomeNoticeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_RAIN_HOME_NOTICE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/rain-home-notice-x86.tsv\"")
set_source_files_properties(ShrapnelLifetimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SHRAPNEL_LIFETIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/shrapnel-lifetime-x86.tsv\"")
set_source_files_properties(OwnerCaptureTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_OWNER_CAPTURE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/owner-capture-x86.tsv\"")
# 실제 제단90프레임/전체 색표·추가 그림 비트의 독립 원본 픽셀이다.
set_property(SOURCE OwnerCaptureTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_ALTAR_CAPTURE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/altar-capture-x86.tsv\"")

# 실제 커서 취득/취소/임시 삭제의 전체 원문과 보호 자산 연결을 비교한다.
target_sources(netstorm_tests PRIVATE CursorLifecycleTests.cpp)
target_sources(netstorm_tests PRIVATE CursorPlacementTests.cpp)
target_sources(netstorm_tests PRIVATE CursorPreviewTests.cpp)
target_sources(netstorm_tests PRIVATE CursorPositionTests.cpp CursorPreviewSupport.h)
set_source_files_properties(CursorPositionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CURSOR_POSITION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cursor-position-x86.tsv\"")
set_source_files_properties(CursorPreviewTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CURSOR_PREVIEWS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cursor-previews-x86.tsv\"")
set_source_files_properties(CursorPlacementTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CURSOR_PLACEMENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cursor-placement-x86.tsv\"")
set_source_files_properties(CursorLifecycleTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CURSOR_LIFECYCLE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cursor-lifecycle-x86.tsv\"")
# 실제 Client 공통 트리의 원본 메뉴 입력/제목/하위 메뉴/픽셀과 삭제를 검사한다.
target_sources(netstorm_tests PRIVATE RawMenuControlsTests.cpp)
# 실제 두 PE의 객체·Damageable·회수 메뉴 전체 효과를 비교한다.
target_sources(netstorm_tests PRIVATE ObjectMenuTests.cpp)
set_source_files_properties(ObjectMenuTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_OBJECT_MENU_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/object-menu-x86.tsv\"")
# 두 판본 Carrier의 실제 운반물/주문 메뉴 전체 원문이다.
target_sources(netstorm_tests PRIVATE CarrierMenuTests.cpp)
set_source_files_properties(CarrierMenuTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIER_MENU_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-menu-x86.tsv\"")
# 실제 Player 식별자/네 getter/객체 메뉴DWORD의 독립 원문이다.
target_sources(netstorm_tests PRIVATE PlayerIdentityTests.cpp)
set_source_files_properties(PlayerIdentityTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_IDENTITY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-identity-x86.tsv\"")
# 실제 PATCH Player 메뉴 전체의 반환/정적 버퍼/효과 원문이다.
target_sources(netstorm_tests PRIVATE PlayerMenuTests.cpp)
set_source_files_properties(PlayerMenuTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_MENU_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-menu-x86.tsv\"")

# 실제 운반물 위치/전체 발자국 탐색과 기본53비트 절삭의 독립 원문이다.
target_sources(netstorm_tests PRIVATE CarrierDropPointTests.cpp)
set_source_files_properties(CarrierDropPointTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIER_DROP_POINT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-drop-point-x86.tsv\"")

# 실제 Carrier 부모 통지 전체의 독립 관측이다.
target_sources(netstorm_tests PRIVATE CarrierContentNoticeTests.cpp)
set_source_files_properties(CarrierContentNoticeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIER_CONTENT_NOTICE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-content-notice-x86.tsv\"")

# 실제 커서 마나 생성·프레임·이벤트·소멸의 독립 원문이다.
target_sources(netstorm_tests PRIVATE CursorManaTests.cpp)
set_source_files_properties(CursorManaTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CURSOR_MANA_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cursor-mana-x86.tsv\"")

# 실제 마나88/8c의 부분 변경 영역 표를 같은 검사에 공급한다.
set_property(SOURCE CursorManaTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_CURSOR_MANA_DISPLAY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cursor-mana-display-x86.tsv\"")

# 실제 사정거리 생성·직선/원형 프레임·통지·소멸의 독립 원문이다.
target_sources(netstorm_tests PRIVATE CursorRangeTests.cpp)
set_source_files_properties(CursorRangeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CURSOR_RANGE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cursor-range-x86.tsv\"")

# 실제 펜스 정리/이웃 갱신/전처리의 전체 원문이다.
target_sources(netstorm_tests PRIVATE FenceLifetimeTests.cpp)
set_source_files_properties(FenceLifetimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FENCE_LIFETIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fence-lifetime-x86.tsv\"")

# 실제 원문 반환/문자열/공유 공급 목록의 전체 결과를 대조한다.
target_sources(netstorm_tests PRIVATE EnergySupplyTests.cpp)
set_source_files_properties(EnergySupplyTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_ENERGY_SUPPLY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/energy-supply-x86.tsv\"")

set_property(SOURCE EnergySupplyTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_ENERGY_PROVIDER_VTABLES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/energy-provider-vtables.tsv\"")

# 실제 공급원 정렬/연속 소비의 전체 원문을 대조한다.
target_sources(netstorm_tests PRIVATE EnergySortTests.cpp)
set_source_files_properties(EnergySortTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_ENERGY_SORT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/energy-sort-x86.tsv\"")

# 실제 비행39와 마나 볼트 도착의 독립 원본 관측 자료다.
set_property(SOURCE RawPathRuntimeTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_FLYPATH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/flypath-x86.tsv\"")
set_property(SOURCE ConstructionArrivalTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_MANA_BOLT_ARRIVAL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mana-bolt-arrival-x86.tsv\"")

# 실제 마나 볼트105의 별도 부분 표시 관측이다.
set_property(SOURCE CursorManaTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_MANA_BOLT_DISPLAY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mana-bolt-display-x86.tsv\"")

# 실제 마나 볼트 Regular/투영/역투영의 독립 관측이다.
target_sources(netstorm_tests PRIVATE ManaBoltRegularTests.cpp)
set_source_files_properties(ManaBoltRegularTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MANA_BOLT_REGULAR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mana-bolt-regular-x86.tsv\"")

# 실제 사각형 가장자리/Graph/재귀의 독립 원본 관측이다.
target_sources(netstorm_tests PRIVATE BoardApproachTests.cpp)
set_source_files_properties(BoardApproachTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BOARD_APPROACH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/board-approach-x86.tsv\"")

# 실제 Player 초기화가 확보한9개 공장 목록 크기다.
set_property(SOURCE CampaignSessionTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_FACTORY_INIT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-factory-init-x86.tsv\"")

# 실제25바이트 요청과 서버 수신의 두 정밀도 원본 자료다.
target_sources(netstorm_tests PRIVATE ConstructionCommandTests.cpp)
set_source_files_properties(ConstructionCommandTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONSTRUCTION_COMMAND_WRITE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/construction-command-write-x86.tsv\";NETSTORM_CONSTRUCTION_COMMAND_RECEIVE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/construction-command-receive-x86.tsv\"")

# 실제 커서 파괴/불법/글자 그림자 색표의 전체 원본 출력이다.
target_sources(netstorm_tests PRIVATE PreviewColorMapsTests.cpp)
set_source_files_properties(PreviewColorMapsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PREVIEW_COLORS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/preview-colors-x86.tsv\"")

# 실제 CRT 기본 정밀도의 소유자 HSL 전용5종과64비트 별도 관측이다.
set_property(SOURCE PreviewColorMapsTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_OWNER_HSL_COLORS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/owner-hsl-colors-x86.tsv\"")

# 실제 잠금/해제/회전의 두 정밀도 원본289행이다.
target_sources(netstorm_tests PRIVATE CursorActionsTests.cpp)
set_source_files_properties(CursorActionsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CURSOR_ACTIONS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cursor-actions-x86.tsv\"")

# 커서의 실제 최상위 선택/재귀 수신/현재 부모 조회 경계를 검사한다.
target_sources(netstorm_tests PRIVATE RawButtonCursorBoundaryTests.cpp)
target_sources(netstorm_tests PRIVATE CampaignCursorClientEffectsTests.cpp)

# 같은 세션의 사제/Carrier/회수/객체/Player 메뉴 체인과 실제 정수 명령을 검사한다.
target_sources(netstorm_tests PRIVATE CampaignObjectMenuTests.cpp)

# 원본 강조/마우스 초기화의178입력을 두 정밀도의 격리 실행과 대조한다.
target_sources(netstorm_tests PRIVATE UserHighlightTests.cpp)
set_source_files_properties(UserHighlightTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_USER_HIGHLIGHT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/user-highlight-x86.tsv\"")

# 공통 객체 메뉴Open/위치의실제PE788입력과미연결경계를검사한다.
target_sources(netstorm_tests PRIVATE ObjectMenuOpenTests.cpp)

# 객체메뉴의4인자제목/현재경고와실제원본문자열helper를재생한다.
target_sources(netstorm_tests PRIVATE ObjectMenuInfoTests.cpp)

# 여덟 파생 우클릭 작성기의 실제 원문1024입력과 재진입 효과 순서를 대조한다.
target_sources(netstorm_tests PRIVATE ObjectMenuVariantsTests.cpp)
set_source_files_properties(ObjectMenuVariantsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_OBJECT_MENU_VARIANTS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/object-menu-variants-x86.tsv\"")

# 세 인자 선택과 짧은 메뉴 입구의 독립 PE 관찰을 대조한다.
target_sources(netstorm_tests PRIVATE UserSelectionTests.cpp)
set_source_files_properties(UserSelectionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_USER_SELECTION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/user-selection-x86.tsv\"")

# 객체 선택 효과의83VT/전체BYTE와 생성 입구 원문을 재생한다.
target_sources(netstorm_tests PRIVATE SquidSelectionTests.cpp)
set_source_files_properties(SquidSelectionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SQUID_SELECTION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/squid-selection-x86.tsv\"")

# 실제 내용물 표시 타이머의 원문957행과 같은 Host 삭제 수명이다.
target_sources(netstorm_tests PRIVATE ContentPreviewProcessTests.cpp)
set_source_files_properties(ContentPreviewProcessTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CONTENT_PREVIEW_PROCESS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/content-preview-process-x86.tsv\"")

# Carrier의 실제837입력과83VT의 보호PE 슬롯이다.
target_sources(netstorm_tests PRIVATE CarrierRegularTests.cpp)
set_source_files_properties(CarrierRegularTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIER_REGULAR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-regular-x86.tsv\";NETSTORM_CARRIER_REGULAR_VTABLES=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-regular-vtables.tsv\"")

# 너겟의실제288개독립입력이다.
target_sources(netstorm_tests PRIVATE NuggetPostPopTests.cpp)
set_source_files_properties(NuggetPostPopTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_NUGGET_POSTPOP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/nugget-postpop-x86.tsv\"")

# 너겟Regular의실제9019개독립입력이다.
target_sources(netstorm_tests PRIVATE NuggetRegularTests.cpp)
set_source_files_properties(NuggetRegularTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_NUGGET_REGULAR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/nugget-regular-x86.tsv\"")

# 캐리어 낙하/해방의 독립 PE 원문을 재생한다.
target_sources(netstorm_tests PRIVATE CarrierFallingTests.cpp)
set_source_files_properties(CarrierFallingTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIER_FALLING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-falling-x86.tsv\";NETSTORM_CARRIER_FALLING_VTABLES=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-falling-vtables.tsv\"")

# 실제 자연 낙하 시작/Carrier task의 독립 원문이다.
target_sources(netstorm_tests PRIVATE CarrierFallStartTests.cpp)
set_source_files_properties(CarrierFallStartTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIER_FALL_START_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-fall-start-x86.tsv\";NETSTORM_WORM_PATH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/worm-path-x86.tsv\";NETSTORM_WORM_PATH_VTABLES=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/worm-path-vtables.tsv\"")

# 너겟 전달의 독립 PE 원문1110개를 재생한다.
target_sources(netstorm_tests PRIVATE CarrierTransferTests.cpp)
set_source_files_properties(CarrierTransferTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIER_TRANSFER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-transfer-x86.tsv\"")

# 운반 대상과 일반 접근점의 독립 원문2245개다.
target_sources(netstorm_tests PRIVATE CarrierTargetTests.cpp)
set_source_files_properties(CarrierTargetTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIER_TARGET_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-target-x86.tsv\";NETSTORM_CARRIER_TARGET_HARDWARE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-target-hardware.tsv\"")

# 골렘 후보의 실제 주소 비교/정렬 호출 전체를 재생한다.
target_sources(netstorm_tests PRIVATE CarrierCandidateSortTests.cpp)
set_source_files_properties(CarrierCandidateSortTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIER_CANDIDATE_SORT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-candidate-sort-x86.tsv\"")

# 골렘의 후보 수집·거리·원본 정렬·실제 Prepare 독립 원문이다.
target_sources(netstorm_tests PRIVATE CarrierChoiceTests.cpp)
set_source_files_properties(CarrierChoiceTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIER_CHOICE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-choice-x86.tsv\"")

# 전체 원본 Halt 안의 운반 대상 재확인4801행을 대조한다.
target_sources(netstorm_tests PRIVATE PathRetargetTests.cpp)
set_source_files_properties(PathRetargetTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PATH_RETARGET_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/path-retarget-x86.tsv\"")

# 실제 헤더/송신/로컬 수신의 보호PE864행이다.
target_sources(netstorm_tests PRIVATE CarrierMiningTests.cpp)
set_source_files_properties(CarrierMiningTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIER_MINING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-mining-x86.tsv\"")

# 간헐천의 고유 전처리/후처리와 실제 중복 제거2016행이다.
target_sources(netstorm_tests PRIVATE GeyserLifetimeTests.cpp)
set_source_files_properties(GeyserLifetimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GEYSER_LIFETIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/geyser-lifetime-x86.tsv\"")

# 실제 회피1807입력의 깊이/좌표/시각/효과와 전체raw다.
target_sources(netstorm_tests PRIVATE CarrierEscapeTests.cpp)
set_source_files_properties(CarrierEscapeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIER_ESCAPE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-escape-x86.tsv\"")

# 실제 크랩 포획/수신 원문과 같은 전체 효과를 대조한다.
target_sources(netstorm_tests PRIVATE CarrierStealTests.cpp)
set_source_files_properties(CarrierStealTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIER_STEAL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-steal-x86.tsv\"")

# 일반포획의실제요청/서버/종속finder 원문을대조한다.
target_sources(netstorm_tests PRIVATE CarrierPickupTests.cpp)
target_sources(netstorm_tests PRIVATE CarrierDropTests.cpp)
target_sources(netstorm_tests PRIVATE BombActivationTests.cpp)
target_sources(netstorm_tests PRIVATE BombRegularTests.cpp)
target_sources(netstorm_tests PRIVATE BombEffectTests.cpp)
target_sources(netstorm_tests PRIVATE BombTargetsTests.cpp)
target_sources(netstorm_tests PRIVATE BombBlastTests.cpp)
target_sources(netstorm_tests PRIVATE BombStrikeTests.cpp)
set_source_files_properties(CarrierPickupTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIER_PICKUP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-pickup-x86.tsv\"")

# 독립원문의 오벨리스크 보상·변환·Deck 추첨을 검증한다.
target_sources(netstorm_tests PRIVATE GemRewardTests.cpp)
set_source_files_properties(GemRewardTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GEM_REWARD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gem-reward-x86.tsv\"")

# 직접좌표빔/화면wrapper/지연소리의독립원문을대조한다.
target_sources(netstorm_tests PRIVATE LightningScreenTests.cpp)
set_source_files_properties(LightningScreenTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_LIGHTNING_SCREEN_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/lightning-screen-x86.tsv\";NETSTORM_BOMB_PREDESTROY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bomb-predestroy-x86.tsv\"")

# 반복 보상 보충 부모와 실제 Canon의 독립 원문을 검증한다.
target_sources(netstorm_tests PRIVATE NuggetReplenishTests.cpp)
set_source_files_properties(NuggetReplenishTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_NUGGET_REPLENISH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/nugget-replenish-x86.tsv\"")

# 벌룬42와 그림자 후처리의 새 독립 원문을 대조한다.
target_sources(netstorm_tests PRIVATE BalloonPathTests.cpp)
target_sources(netstorm_tests PRIVATE BulfPathTests.cpp)
set_source_files_properties(BalloonPathTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BALLOON_PATH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/balloon-path-x86.tsv\";NETSTORM_BALLOON_BODY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/balloon-body-x86.tsv\";NETSTORM_BALLOON_BODY_HEIGHT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/balloon-body-height-x86.tsv\"")

# 독립 원본40h 이동 요청과 수신 결과를 대조한다.
target_sources(netstorm_tests PRIVATE CarrierMoveTests.cpp)
set_source_files_properties(CarrierMoveTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CARRIER_MOVE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-move-x86.tsv\"")

# Early Mission 로그인에서실제짧은State 확장의독립원문을검증한다.
target_sources(netstorm_tests PRIVATE PlayerStateExpandTests.cpp)
set_source_files_properties(PlayerStateExpandTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_STATE_EXPAND_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-state-expand-x86.tsv\"")

target_sources(netstorm_tests PRIVATE CarrierInputTests.cpp)
target_compile_definitions(netstorm_tests PRIVATE NETSTORM_CARRIER_INPUT_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrier-input-x86.tsv")

# 동맹 수신 원문은 해당 검사 소스만 다시 컴파일하도록 개별 정의로 연결한다.
set_property(SOURCE PlayerParticipationTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_ALLIANCE_PACKET_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-alliance-packet-x86.tsv\"")

# 독립 비용 표시 원문은 이 소스에만 경로를 공급한다.
target_sources(netstorm_tests PRIVATE FloatingSpGumpTests.cpp)
set_source_files_properties(FloatingSpGumpTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FLOATING_SP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/floating-sp-x86.tsv\"")

# Factory의 실제 가상 그림/전체 RLE 원문은 해당 캡처 검사에만 공급한다.
set_property(SOURCE ShapeToBufferTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_FACTORY_CAPTURE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/factory-capture-x86.tsv\"")

# 일반 자산의 독립 원본 세 색표를 이 검사 소스에만 연결한다.
target_sources(netstorm_tests PRIVATE SpriteColorMapsTests.cpp)
set_source_files_properties(SpriteColorMapsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SPRITE_COLORS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/sprite-colors-x86.tsv\"")

# Factory 전체 메뉴와 마나 문자열의 독립 원문을 이 검사 소스에만 연결한다.
target_sources(netstorm_tests PRIVATE FactoryMenuTests.cpp)
set_source_files_properties(FactoryMenuTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FACTORY_MENU_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/factory-menu-x86.tsv\"")

# 원본 연구216행을 새 몸체와 대조하며 기대값을 생성하지 않는다.
target_sources(netstorm_tests PRIVATE FactoryResearchTests.cpp)
set_source_files_properties(FactoryResearchTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FACTORY_RESEARCH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/factory-research-x86.tsv\"")

# 독립 플레어139행의 전체 슬롯·난수·효과·반환을 대조한다.
target_sources(netstorm_tests PRIVATE FlareTests.cpp)
set_source_files_properties(FlareTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FLARE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/flare-x86.tsv\"")

# 독립 원본98행의 전체 생산 내용물 동기화 호출을 대조한다.
target_sources(netstorm_tests PRIVATE ProductionSyncTests.cpp)
set_source_files_properties(ProductionSyncTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRODUCTION_SYNC_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/production-sync-x86.tsv\"")

# 독립 원본170행의 격자/항목 전체 바이트와 실제 공통 트리 수명을 대조한다.
target_sources(netstorm_tests PRIVATE InventoryGumpTests.cpp)
set_source_files_properties(InventoryGumpTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_INVENTORY_GRID_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/inventory-grid-x86.tsv\";NETSTORM_INVENTORY_DECK_COLUMNS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/inventory-deck-columns-1464-x86.tsv\"")

# 이미지 Gump의 독립 원본221행과 실제 자산 픽셀/적중을 대조한다.
target_sources(netstorm_tests PRIVATE ImageGumpTests.cpp)
set_source_files_properties(ImageGumpTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_INVENTORY_IMAGE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/inventory-image-x86.tsv\"")

# 독립 원본132행과 실제 패턴·그림 자식·클릭 SID를 대조한다.
target_sources(netstorm_tests PRIVATE InventoryItemGumpTests.cpp)
set_source_files_properties(InventoryItemGumpTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_INVENTORY_ITEM_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/inventory-item-x86.tsv\"")

# 실제 생산 아이콘 두 색표와 생성 직후 격자 부모0을 검사한다.
target_sources(netstorm_tests PRIVATE ProductionColorMapsTests.cpp)
set_source_files_properties(ProductionColorMapsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRODUCTION_COLORS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/production-colors-x86.tsv\"")

# 독립 원본86입력의 전체 생산 상태와 효과 순서를 검사한다.
target_sources(netstorm_tests PRIVATE ProductionMaintenanceTests.cpp)
set_source_files_properties(ProductionMaintenanceTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRODUCTION_IDLE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/production-idle-x86.tsv\"")

# 실제0/0 커서 미리보기의 원본 발자국 경계 관측도 같은 검사에 연결한다.
set_property(SOURCE ProductionMaintenanceTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_NEIGHBOR_BOUNDARY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/neighbor-boundary-x86.tsv\"")

# 다리 wrapper와 보호60프레임/9색 캡처의 독립 원본 전체를 대조한다.
target_sources(netstorm_tests PRIVATE BridgeCollapseTests.cpp)
set_source_files_properties(BridgeCollapseTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BRIDGE_COLLAPSE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridge-collapse-x86.tsv\"")

# 실제 extra2의 가상 기본/추가 그림과 전체600개 캡처 원문도 같은 검사에 공급한다.
set_property(SOURCE BridgeCollapseTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_BRIDGE_EXTRA_CAPTURE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridge-extra-capture-x86.tsv\"")

# 동결한 실제 생산 실패 안내126입력을 대조한다.
target_sources(netstorm_tests PRIVATE ProductionHintGumpTests.cpp)
set_source_files_properties(ProductionHintGumpTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRODUCTION_HINT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/production-hint-x86.tsv\"")

# 두 독립 원본의 생산 정보3888입력을 대조한다.
target_sources(netstorm_tests PRIVATE InventoryAboutMenuTests.cpp)
set_source_files_properties(InventoryAboutMenuTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_INVENTORY_ABOUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/inventory-about-x86.tsv\";NETSTORM_INVENTORY_ABOUT_CLASS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/inventory-about-class-x86.tsv\"")

# 새 C++ 전 동결한 실제 Quick Help 요청985행을 대조한다.
target_sources(netstorm_tests PRIVATE QuickHelpRequestTests.cpp)
target_sources(netstorm_tests PRIVATE QuickHelpControlTests.cpp)
target_sources(netstorm_tests PRIVATE QuickHelpHtmlTests.cpp)
target_sources(netstorm_tests PRIVATE QuickHelpWindowTests.cpp)
set_source_files_properties(QuickHelpWindowTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_QUICK_HELP_WINDOW_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/quick-help-window-x86.tsv\";NETSTORM_QUICK_HELP_WINDOW_PATHS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/quick-help-window-paths-x86.tsv\"")
set_source_files_properties(QuickHelpHtmlTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_QUICK_HELP_HTML_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/quick-help-html-x86.tsv\";NETSTORM_QUICK_HELP_HTML_NESTED_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/quick-help-html-nested-x86.tsv\"")
set_source_files_properties(QuickHelpControlTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_QUICK_HELP_CONTROL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/quick-help-control-x86.tsv\"")
set_source_files_properties(QuickHelpRequestTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_QUICK_HELP_REQUEST_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/quick-help-request-x86.tsv\"")

# 새 C++ 전에 동결한 실제 신전/윈드 타워432입력을 현재 같은 월드 자료로 대조한다.
target_sources(netstorm_tests PRIVATE SpecialDamageTests.cpp)
set_source_files_properties(SpecialDamageTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SPECIAL_DAMAGE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/special-damage-x86.tsv\"")

# 훨리기그의 실제136바이트 생성/홈/소리/그림자391입력을 대조한다.
target_sources(netstorm_tests PRIVATE SunFlyerPostPopTests.cpp)
set_source_files_properties(SunFlyerPostPopTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SUN_FLYER_POSTPOP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/sun-flyer-postpop-x86.tsv\"")

# 제품 전 동결한 전용 비행/폭탄/통지/장식/종료/빈 표적410행이다.
target_sources(netstorm_tests PRIVATE SunFlyerFrameTests.cpp)
set_source_files_properties(SunFlyerFrameTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SUN_FLYER_FRAME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/sun-flyer-frame-x86.tsv\"")

# 템플 기본 프레임/전용Draw의 제품 전 실제264입력을 대조한다.
target_sources(netstorm_tests PRIVATE TempleDrawTests.cpp)
target_compile_definitions(netstorm_tests PRIVATE
    "NETSTORM_TEMPLE_DRAW_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/temple-draw-x86.tsv\"")

# 실제 Session 파편 이미지 전체를 새 원본 캡처와 대조한다. 다른 검사 정의는 바꾸지 않는다.
set_property(SOURCE CampaignSessionTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_TEMPLE_CAPTURE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/temple-capture-x86.tsv\"")

# 실제83VT의 공통 Handle/HP 분배 데이터를 새 통합 검사에만 공급한다.
set_property(SOURCE CampaignSessionTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_DAMAGEABLE_REGULAR_TABLES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/damageable-regular-tables-x86.tsv\"")

# 세 제네레이터의 실제 전체 캡처180입력은 해당 세션 검사에만 공급한다.
set_property(SOURCE CampaignSessionTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_GENERATOR_CAPTURE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/generator-capture-x86.tsv\"")

# 전진 공략의 수동 UI/생산 명령 입력이다. 원본 함수 기대값 fixture와 구별한다.
set_property(SOURCE CampaignSessionTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_FORWARD_BATTLE_PLAN=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/campaign-forward-battle-plan.tsv\"")

# 타워의 실제 전체 캡처120입력을 같은 세션의 생성 결과와 대조한다.
set_property(SOURCE CampaignSessionTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_BLOCKER_CAPTURE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/blocker-capture-x86.tsv\"")

# 사제 희생 wrapper의 독립128입력은 이 검사에서만 읽는다.
target_sources(netstorm_tests PRIVATE PriestSacrificeRequestTests.cpp)
set_source_files_properties(PriestSacrificeRequestTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIEST_SACRIFICE_REQUEST_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priest-sacrifice-request-x86.tsv\"")

# 실제 보호 SHP의 의식 목표점 원문을 같은 Session 조회 검사에서만 읽는다.
set_property(SOURCE CampaignSessionTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_RITUAL_SHAPE_OFFSETS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/ritual-shape-offsets-x86.tsv\"")

# 사제604의 독립 원본1050입력을 이 검사에서만 읽는다.
target_sources(netstorm_tests PRIVATE PriestRitualFrameTests.cpp)
set_source_files_properties(PriestRitualFrameTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PRIEST_RITUAL_FRAME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priest-ritual-frame-x86.tsv\"")

# 독립 원본의 회수 요청/54h 송수신3458입력을 같은 실제 몸체와 대조한다.
target_sources(netstorm_tests PRIVATE SalvageCommandTests.cpp)
set_source_files_properties(SalvageCommandTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SALVAGE_COMMAND_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/salvage-command-x86.tsv\"")

# 다이스 별도 TYPE의 독립 원본768입력과 미연결 문맥을 검사한다.
target_sources(netstorm_tests PRIVATE DaisDrawTests.cpp)
set_source_files_properties(DaisDrawTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DAIS_DRAW_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dais-draw-x86.tsv\"")

# Dude 정지/도착/지면/삭제 후처리의 독립 원본410입력이다.
target_sources(netstorm_tests PRIVATE DudeBehaviorTests.cpp)
set_source_files_properties(DudeBehaviorTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DUDE_BEHAVIOR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dude-behavior-x86.tsv\"")

# Dude24 생성자의 독립 원문과 실제 공유 가상 슬롯을 읽는다.
target_sources(netstorm_tests PRIVATE DudePathTests.cpp)
set_source_files_properties(DudePathTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DUDE_PATH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dude-path-x86.tsv\";NETSTORM_DUDE_PATH_VTABLES=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dude-path-vtables.tsv\"")

# 발자국0의 독립 일반 탐색480입력과 실제 경로 실패640입력을 공급한다.
target_sources(netstorm_tests PRIVATE DudeFootprintTests.cpp)
set_source_files_properties(DudeFootprintTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DUDE_FOOTPRINT_FIND=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dude-footprint-find-x86.tsv\";NETSTORM_DUDE_FOOTPRINT_FAIL=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dude-footprint-fail-x86.tsv\"")

# Dude 정기/하위 처리1597개와 정적 초기화3개의 독립 원문이다.
target_sources(netstorm_tests PRIVATE DudeRegularTests.cpp)
set_source_files_properties(DudeRegularTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DUDE_REGULAR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dude-regular-x86.tsv\"")
# First/현재 안내 함수와 제한된 F8 내부 분기의 최초 원문만 새 검사에 공급한다.
set_source_files_properties(MissionGuideInputTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MISSION_FIRST_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mission-first-x86.tsv\";NETSTORM_MISSION_COMMON_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mission-common-x86.tsv\"")
# 실제 Abort 사건과 세 제어 이름/토큰/큐의 최초 원문을 새 검사에서만 읽는다.
set_source_files_properties(MissionControlTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MISSION_ABORT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mission-abort-x86.tsv\"")
# 실제 Guide/얇은 단계/진입 Pause의 최초 전체 상태를 새 수명 검사에서 읽는다.
set_source_files_properties(MissionLifecycleTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MISSION_LIFECYCLE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mission-lifecycle-x86.tsv\"")
# 실제 Tutorial Init 전체 제어/정규화/옵션과 큰 효과 순서의 최초 원문이다.
set_source_files_properties(TutorialInitTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TUTORIAL_INIT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/tutorial-init-x86.tsv\"")
# 실제004b51e0의 전체144BYTE/Zone512·복제86BYTE 원문을 새 요청 검사에만 공급한다.
set_source_files_properties(MissionFortRequestTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MISSION_FORT_REQUEST_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mission-fort-request-x86.tsv\"")
# 실제 Template9 정리/단일 반납/초기화의 독립240개 전체 헤더·경계 원문이다.
set_source_files_properties(TemplateLifetimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TEMPLATE_LIFETIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/template-lifetime-v2-x86.tsv\"")
# 실제 Guide 교체와 새 제어 이름의 독립 원문을 이 검사에만 공급한다.
set_source_files_properties(GuideTransitionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GUIDE_TRANSITIONS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/guide-transitions-x86.tsv\"")
# 실제 미션 기술 허용 목록/표 쓰기의 최초 원문을 이 검사에만 공급한다.
set_source_files_properties(MissionTechnologyTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MISSION_TECHNOLOGY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mission-technology-x86.tsv\"")
# 원본 전체 지식 창25입력의 최초 결과를 이 검사에만 공급한다.
set_source_files_properties(KnowledgeMenuTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_KNOWLEDGE_MENU_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/knowledge-menu-x86.tsv\"")
# 실제 DataManager/섹션 소멸의 독립392입력과 저장소 반납을 컴파일한다.
target_sources(netstorm_tests PRIVATE DataManagerLifetimeTests.cpp)
set_source_files_properties(DataManagerLifetimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DATAMANAGER_LIFETIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/datamanager-lifetime-x86.tsv\"")

# 현재 DataManager 검색/선택의 최초864입력과 실제 Player State 선택을 컴파일한다.
target_sources(netstorm_tests PRIVATE DataManagerSelectionTests.cpp)
set_source_files_properties(DataManagerSelectionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DATAMANAGER_SELECTION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/datamanager-selection-x86.tsv\"")

# 빈 State의 원본 부모2560입력과 실제 섹션 재생성/버퍼 공유를 컴파일한다.
target_sources(netstorm_tests PRIVATE PlayerStateInitializationTests.cpp)
set_source_files_properties(PlayerStateInitializationTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_STATE_INITIALIZATION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-state-initialization-x86.tsv\"")

# 중첩 하위까지 실행한 MemStream/DataManager의 최초404행을 같은 공통 몸체에 대조한다.
target_sources(netstorm_tests PRIVATE DataManagerStreamsTests.cpp)
set_source_files_properties(DataManagerStreamsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DATAMANAGER_STREAMS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/datamanager-streams-x86.tsv\"")

# 원본 최소 확장/생성/이름 교체와 모든 하위를 관측한 최초286행을 대조한다.
target_sources(netstorm_tests PRIVATE DataManagerResizeTests.cpp)
set_source_files_properties(DataManagerResizeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DATAMANAGER_RESIZE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/datamanager-resize-x86.tsv\"")

# 생성/복제·대입 부모와 전체 실제16384BYTE의 최초220행을 컴파일한다.
target_sources(netstorm_tests PRIVATE DataManagerCreateTests.cpp)
set_source_files_properties(DataManagerCreateTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DATAMANAGER_CREATE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/datamanager-create-x86.tsv\"")

# 파일 이미지의 최초144행과 목표11파일의 실제 새 목록 연결을 컴파일한다.
target_sources(netstorm_tests PRIVATE DataManagerReadTests.cpp)
set_source_files_properties(DataManagerReadTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DATAMANAGER_READ_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/datamanager-read-x86.tsv\"")
# 원본 단독/편집 맵 목록의 전체캐시와행표시를독립관측과대조한다.
target_sources(netstorm_tests PRIVATE SoloMapListTests.cpp)
# 실제 디스크/TAFF Fort와 같은 Template/State 수명의 목록 연결을 검사한다.
target_sources(netstorm_tests PRIVATE SoloMapCatalogTests.cpp)
# Tell 맵 목록 부모의 실제 기본블록 원문과 현재 메타 호출 시점을 대조한다.
target_sources(netstorm_tests PRIVATE FortSelectionTests.cpp)
# TypeNames/Deck snapshot의 독립 기계어와 실제 명시 stream 수명을 확인한다.
target_sources(netstorm_tests PRIVATE FortSnapshotBasicsTests.cpp)
set_source_files_properties(FortSnapshotBasicsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_SNAPSHOT_BASICS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-snapshot-basics-x86.tsv\"")
set_source_files_properties(FortSelectionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_SELECTION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-selection-x86.tsv\"")
target_sources(netstorm_tests PRIVATE TellMapMenusTests.cpp)
set_source_files_properties(TellMapMenusTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TELL_MAP_MENUS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/tell-map-menus-x86.tsv\"")
# 실제 저장 부모의 현재 관문과 두 가상 파일명 조회를 독립 관측에 대조한다.
target_sources(netstorm_tests PRIVATE DataManagerFileSaveTests.cpp)
# 실제 작업본의 Notify/직렬화/파일 쓰기/재읽기와 원본 보호를 확인한다.
target_sources(netstorm_tests PRIVATE EditorFilesTests.cpp)
# 데빌메이커 전용80BYTE 생성/송수신을 독립 원본 관찰로 대조한다.
target_sources(netstorm_tests PRIVATE WindAviaryStateTests.cpp)
# 원본 생산 상태의 독립1639행을 대조한다.
target_sources(netstorm_tests PRIVATE WindAviaryProcessTests.cpp)
set_source_files_properties(WindAviaryProcessTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_WIND_AVIARY_FRAME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/wind-aviary-frame-x86.tsv\"")
# 클라우드 플로터 전용 후처리/Regular의 독립88행을 대조한다.
target_sources(netstorm_tests PRIVATE CloudFloaterTests.cpp)
# 더스트 데빌의334입력원본관측과동일공간해시를대조한다.
target_sources(netstorm_tests PRIVATE WindFlyerTests.cpp)
set_source_files_properties(CloudFloaterTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CLOUD_FLOATER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cloud-floater-x86.tsv\"")
set_source_files_properties(DataManagerFileSaveTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DATAMANAGER_FILE_SAVE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/datamanager-file-save-x86.tsv\"")

# Walker38의 실제 전체 프레임과 자기 삭제 경계를 검증한다.
target_sources(netstorm_tests PRIVATE WalkerPathTests.cpp)

# 아크 스파이어 다섯 몸체와 정수 근처 경계의 독립 원문을 대조한다.
target_sources(netstorm_tests PRIVATE ArcSpireTests.cpp)
# 원본 분해의84바이트 상태와 같은 장치의 전체 픽셀을 대조한다.
target_sources(netstorm_tests PRIVATE DissolveFrameTests.cpp)
set_source_files_properties(DissolveFrameTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DISSOLVE_FRAME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dissolve-frame-x86.tsv\"")
# 원본 생성/등록/캡처/반납과 콜백 뒤 현재 부모를 대조한다.
target_sources(netstorm_tests PRIVATE DissolveLifetimeTests.cpp)
target_sources(netstorm_tests PRIVATE DissolveVisualSystemTests.cpp)
# 애시드 포획 수신/헤더의 최초1017행을 비트 그대로 대조한다.
target_sources(netstorm_tests PRIVATE AcidZapTests.cpp)
target_sources(netstorm_tests PRIVATE AcidFenceTests.cpp)
target_sources(netstorm_tests PRIVATE IceTowerTests.cpp)
target_sources(netstorm_tests PRIVATE BulwarkHitTests.cpp)
target_sources(netstorm_tests PRIVATE WindAviaryDestroyTests.cpp)
target_sources(netstorm_tests PRIVATE BombEffectTimerTests.cpp)
target_sources(netstorm_tests PRIVATE PriestPrayerTests.cpp)
target_sources(netstorm_tests PRIVATE BombTimerPacketTests.cpp)
target_sources(netstorm_tests PRIVATE BombStatusTests.cpp)
target_sources(netstorm_tests PRIVATE WindSpellTests.cpp)
set_source_files_properties(AcidZapTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_ACID_ZAP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/acid-zap-x86.tsv\"")
# 훨리기그의기존원문410행과별도전체DWORD경계30행을같이사용한다.
set_property(SOURCE SunFlyerFrameTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_SUN_FLYER_CLEAR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/sun-flyer-clear-x86.tsv\"")
set_source_files_properties(DissolveLifetimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DISSOLVE_LIFETIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dissolve-lifetime-x86.tsv\"")

target_sources(netstorm_tests PRIVATE PriestPanicTests.cpp ForeignRitualRewardTests.cpp) #비로컬 보상의 독립 PE와 실제 SP/Core 경계도 등록한다.

# 원문 최초 관측과 실제 Client 소유자를 구별해 신규34검사를 같은 실행 파일에 등록한다.
target_sources(netstorm_tests PRIVATE ColorSortFixedInputTests.cpp StateWorldCleanupTests.cpp
    SavedStateReadTests.cpp DotCommandRegisterTests.cpp ClientDotCommandGlobalsTests.cpp
    FortSpWriteTests.cpp PlayerCoreRefreshTests.cpp ColorMapCacheTests.cpp
    ClientChatCoreOwnersTests.cpp ClientFortCoreSeedTests.cpp ClientDotCommandOwnerTests.cpp)
# 각 원문 검사에는 최초 fixture의 실제 절대 경로만 전달한다.
set_source_files_properties(ColorSortFixedInputTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_COLORSORT_FIXED_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/colorsort-fixed-input-x86.tsv\"")
set_source_files_properties(StateWorldCleanupTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_STATE_WORLD_CLEANUP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/state-world-cleanup-x86.tsv\"")
set_source_files_properties(SavedStateReadTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SAVED_STATE_READ_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/saved-state-read-x86.tsv\"")
set_source_files_properties(DotCommandRegisterTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DOT_COMMAND_REGISTER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dot-command-register-x86.tsv\";NETSTORM_DOT_COMMAND_REGISTER_V2_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dot-command-register-v2-x86.tsv\"")
set_source_files_properties(ClientDotCommandGlobalsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DOT_COMMAND_STATIC_IMAGE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dot-command-static-image.hex\"")
set_source_files_properties(FortSpWriteTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORT_SP_WRITE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-sp-write-x86.tsv\"")
set_source_files_properties(PlayerCoreRefreshTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_CORE_REFRESH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-core-refresh-x86.tsv\";NETSTORM_PLAYER_CORE_REFRESH_GUARD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-core-refresh-guard-x86.tsv\"")
set_source_files_properties(ColorMapCacheTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_COLOR_MAP_CACHE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/colorsort-cache-parent-x86.tsv\"")

# 세션 전환의 개별 원문과 실제 장기 소유자·커서 서비스에 신규22검사를 등록한다.
target_sources(netstorm_tests PRIVATE GameClockResetTests.cpp ClockSyncResetTests.cpp
    PlayerCoreRecordsTests.cpp ClientCoreRecordsStorageTests.cpp PlayerLinksCleanupTests.cpp
    MetaZoneCleanupTests.cpp ProductionDeckReleaseTests.cpp SessionCursorColorInputTests.cpp)
# 최초 Native 자료를 새로 작성하지 않고 공용 검사에 같은 경로를 전달한다.
set_source_files_properties(GameClockResetTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GAME_CLOCK_RESET_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/game-clock-reset-x86.tsv\"")
set_source_files_properties(ClockSyncResetTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CLOCK_SYNC_RESET_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/clock-sync-reset-x86.tsv\"")
set_source_files_properties(PlayerCoreRecordsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_CORE_RECORDS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-core-records-x86.tsv\"")
set_source_files_properties(PlayerLinksCleanupTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_LINKS_CLEANUP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-links-cleanup-x86.tsv\"")
set_source_files_properties(MetaZoneCleanupTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_META_ZONE_CLEANUP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/meta-zone-cleanup-x86.tsv\"")
# 기술 비트의 원문 숫자 변환과 보호 TYPE 전체188필드를 별도2검사로 대조한다.
target_sources(netstorm_tests PRIVATE TypeTechBitTests.cpp)
set_source_files_properties(TypeTechBitTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TYPE_TECH_BIT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/type-tech-bit-x86.tsv\";NETSTORM_TYPE_TECH_BIT_ASSETS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/type-tech-bit-assets-x86.tsv\";NETSTORM_TYPE_TECH_BIT_ORIGINALS=\"${CMAKE_CURRENT_SOURCE_DIR}/../../assets/game-data\"")

# 같은 Core/Subscriber/색상 소유자의 실제 접합과 보존된 원문 관측을 함께 검사한다.
target_sources(netstorm_tests PRIVATE SessionPlayerCoreRefreshTests.cpp ClientLocalStateGlobalsTests.cpp SubscriberGlobalsTests.cpp
    ClientSubscriberGlobalsTests.cpp ColorSortPrimaryTests.cpp ClientColorSortPrimaryTests.cpp)
# 원본 State 부모가 같은 실제 Client 전역을 읽고 쓰는 주소·폭·재조회 경계를 검사한다.
target_sources(netstorm_tests PRIVATE ClientStateWorldGlobalsTests.cpp)
set_source_files_properties(SubscriberGlobalsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SUBSCRIBER_LIFETIME_EDGES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/subscriber-lifetime-edges-v2-x86.tsv\"")
set_source_files_properties(ColorSortPrimaryTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_COLORSORT_PRIMARY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/colorsort-primary-x86.tsv\"")
# State 정리의 점유 Chat 행 전체 반납을 최초216행의 독립 PE 관측과 대조한다.
target_sources(netstorm_tests PRIVATE ChatStateClearTests.cpp)
set_source_files_properties(ChatStateClearTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CHAT_STATE_CLEAR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/chat-state-clear-x86.tsv\"")
# 원문202행의 전체 물리/순서와 실제 Core 선택 해제 후 재할당 수명을 대조한다.
target_sources(netstorm_tests PRIVATE PlayerInitializationTests.cpp)
# 실제 Client Player/factory 소유자와 raw 헤더/재대여/초기화 실패를 검사한다.
target_sources(netstorm_tests PRIVATE ClientPlayerRecordsTests.cpp)
# 이전 중단 자료의 Native310/170행과 실제 전체 자식·공통 수명/그리기를 등록한다.
target_sources(netstorm_tests PRIVATE HudNsInfoTests.cpp HudNsInfoCreateTests.cpp NsInfoClientTests.cpp)
# 준비 자료의 실제 Chat/Console/편집 버퍼/부착 Native 관측을 공통 검사에 등록한다.
target_sources(netstorm_tests PRIVATE ChatWindowTests.cpp HudChatGeometryTests.cpp TextEntryGumpTests.cpp TextEntryBufferTests.cpp)
# 실제 물리/공통 등록표/글꼴·픽셀/교체 수명의 결합을 별도로 검사한다.
target_sources(netstorm_tests PRIVATE TextEntryClientTests.cpp)
# 실제 Client 전역과 전체 Chat 공장/공유 로그/메뉴/픽셀/동시 수명을 검사한다.
target_sources(netstorm_tests PRIVATE ChatWindowClientTests.cpp)
target_sources(netstorm_tests PRIVATE ChatInputTests.cpp) #Enter/전환/프레임말 원문378행의독립관측을검사한다.
target_sources(netstorm_tests PRIVATE ChatNameCompletionTests.cpp) #원문자동완성189행의물리상태와순환을검사한다.
set_source_files_properties(ChatNameCompletionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CHAT_NAME_COMPLETION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/chat-completion-x86.tsv\"")
set_source_files_properties(ChatInputTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CHAT_INPUT_KEY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/chat-input-key-x86.tsv\";NETSTORM_CHAT_INPUT_TOGGLE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/chat-input-toggle-x86.tsv\"")
target_sources(netstorm_tests PRIVATE ChatRecipientsTests.cpp) # 원문 이름 검사 부모의 실제350관측을 독립 대조한다.
set_source_files_properties(ChatRecipientsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CHAT_RECIPIENTS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/chat-recipients-x86.tsv\";NETSTORM_CHAT_RECIPIENT_IDENTITY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/chat-recipient-identity-x86.tsv\"")
set_source_files_properties(ChatWindowClientTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CHAT_CALLBACKS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/chat-callbacks-x86.tsv\";NETSTORM_CHAT_INPUT_RECIPIENTS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/chat-input-recipients-x86.tsv\"")
set_source_files_properties(ChatWindowTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CHAT_WINDOW_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/chat-window-x86.tsv\"")
set_source_files_properties(HudChatGeometryTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_HUD_CHAT_GEOMETRY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/hud-chat-geometry-x86.tsv\"")
set_source_files_properties(TextEntryGumpTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TEXT_ENTRY_GUMP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/text-entry-gump-x86.tsv\"")
set_source_files_properties(TextEntryBufferTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TEXT_ENTRY_BUFFER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/text-entry-buffer-x86.tsv\"")
set_source_files_properties(HudNsInfoTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_HUD_NSINFO_ATTACH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/hud-nsinfo-attach-x86.tsv\"")
set_source_files_properties(HudNsInfoCreateTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_HUD_NSINFO_CREATE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/hud-nsinfo-create-x86.tsv\"")
# Session 없는 실제 생산 생성/공통 수명과 현재 전역 대여를 검사한다.
target_sources(netstorm_tests PRIVATE ProductionInitialContextTests.cpp)
set_source_files_properties(PlayerInitializationTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PLAYER_INITIALIZATION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-initialization-x86.tsv\"")

# 원문 GIF 창308행과 실제 보호 GIF 전체/공통 입력·픽셀·수명을 같은 검사기에 등록한다.
target_sources(netstorm_tests PRIVATE BackgroundGifGumpTests.cpp BackgroundGifClientTests.cpp)
set_source_files_properties(BackgroundGifGumpTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BACKGROUND_GIF_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/background-gif-gump-x86.tsv\"")
set_source_files_properties(BackgroundGifClientTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BACKGROUND_GIF_ASSETS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/background-gif-assets-x86.tsv\";NETSTORM_BACKGROUND_GIF_VARIANTS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/background-gif-variants-x86.tsv\"")

# HTML 부모의 독립 원문250행과 실제 Client/제어/본문/공통 수명을 등록한다.
target_sources(netstorm_tests PRIVATE HtmlWindowGumpTests.cpp HtmlWindowClientTests.cpp)
set_source_files_properties(HtmlWindowGumpTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_HTML_WINDOW_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/html-window-gump-x86.tsv\";NETSTORM_HTML_WINDOW_IDLE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/html-window-idle-v2-x86.tsv\";NETSTORM_HTML_WINDOW_ROWS=338")

# 원문 전체 Fit/_ftol160행의 실제 객체/메뉴/장치 순서를 대조한다.
target_sources(netstorm_tests PRIVATE HtmlWindowFitTests.cpp)
target_sources(netstorm_tests PRIVATE HtmlWindowFitClientTests.cpp) # 실제 글꼴/메뉴/픽셀·교체 결합을 확인한다.
set_source_files_properties(HtmlWindowFitTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_HTML_WINDOW_FIT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/html-window-fit-x86.tsv\"")

# 실제 원문 전체 메타128행의 물리 버퍼/현재 필드/장치 순서를 대조한다.
target_sources(netstorm_tests PRIVATE HtmlWindowMetadataTests.cpp)
target_sources(netstorm_tests PRIVATE HtmlWindowMetadataClientTests.cpp) # 실제 공통 UI/고리/타이머/보호 맵 목록 연결을 확인한다.

# 전체 HTML 공장106행의 현재 부모/전역·두 번 파서·빈 본문·모달/반환 순서를 등록한다.
target_sources(netstorm_tests PRIVATE HtmlWindowFactoryTests.cpp)
target_sources(netstorm_tests PRIVATE HtmlWindowFactoryClientTests.cpp) # 실제 Config/두 번 파서·링크/모달/긴 본문·픽셀 접합이다.
set_source_files_properties(HtmlWindowFactoryTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_HTML_FACTORY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/html-window-factory-x86.tsv\"")
set_source_files_properties(HtmlWindowMetadataTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_HTML_METADATA_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/html-window-metadata-x86.tsv\"")
target_sources(netstorm_tests PRIVATE TellSectionTests.cpp) # 현재 Tell 이름과 등록 객체·미션·새 tell 섹션 조회를 검증한다.
set_source_files_properties(TellSectionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TELL_SECTION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/tell-section-x86.tsv\"")
target_sources(netstorm_tests PRIVATE TellFileMenusTests.cpp) # 실제 @/# 원문과 같은 Config 수명·고리/행을 확인한다.
target_sources(netstorm_tests PRIVATE FortCurrentNameDevicesTests.cpp) # 실제 Client 이름/목록 dirty·manager·Notify/저장·보호 파일 장치를 함께 확인한다.
target_sources(netstorm_tests PRIVATE ClientChatRuntimeTests.cpp) # 실제 Chat 시작/명령표/현재 설정/Core와 보호·현재 icon 개수를 함께 대조한다.
target_sources(netstorm_tests PRIVATE StaticStringsTests.cpp) # 원본204관측과 실제 Client 고리/번역/서식 수명을 확인한다.
target_sources(netstorm_tests PRIVATE ClientPlayerRuntimeTests.cpp) # 실제 공통 Player/장기 Core/재할당 선행과 초기화 기록 대여 수명을 확인한다.
target_sources(netstorm_tests PRIVATE ClientSpGlobalsTests.cpp) # 실제 SP48관측과 공통 시작/Session 반납 뒤의 같은 SP/난수/추적 수명이다.
target_sources(netstorm_tests PRIVATE ClientKencloudGlobalsTests.cpp) # 실제 구름 물리/VFS/옵션·부분 효과와 전체 부모 접합을 확인한다.
target_sources(netstorm_tests PRIVATE KencloudRenderTests.cpp) # 제품 전 고정 Native944행과 자연 생략/인접 alias/부분 효과다.
set_source_files_properties(KencloudRenderTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_KENCLOUD_RENDER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/kencloud-render-x86.tsv\"")
add_executable(netstorm_cloud_probe KencloudClientProbe.cpp) # 실제 GUI 장치 실행은 명시 CLI로만 하며 일반 CTest에 자동 실행하지 않는다.
netstorm_apply_compiler_options(netstorm_cloud_probe)
target_link_libraries(netstorm_cloud_probe PRIVATE netstorm)
add_executable(netstorm_cloud_render_probe KencloudRenderClientProbe.cpp) # 실제 Screen 픽셀 장치는 명시 실행하며 일반 CTest에서 창을 열지 않는다.
netstorm_apply_compiler_options(netstorm_cloud_render_probe)
target_link_libraries(netstorm_cloud_render_probe PRIVATE netstorm)
set_source_files_properties(ClientSpGlobalsTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SP_INITIALIZATION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/sp-initialization-x86.tsv\"")
set_source_files_properties(StaticStringsTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_STATIC_STRINGS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/static-string-runtime-x86.tsv\"")
set_source_files_properties(TellFileMenusTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TELL_FILE_MENUS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/tell-file-menus-x86.tsv\";NETSTORM_TELL_INLINE_LIST_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/tell-inline-list-x86.tsv\";NETSTORM_TELL_INLINE_ERRORS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/tell-inline-errors-x86.tsv\"")
# 실제 활동 수신/Client·Session 접합과 Client9 존재 수명을 서로 다른 검사에서 확인한다.
target_sources(netstorm_tests PRIVATE ConnectionActivityTests.cpp ConnectionActivitySessionTests.cpp ConnectionActivityTransportTests.cpp)

# 새 기대값은 보호 PE/x86 에뮬레이터의 독립 관측16행이다.
set_source_files_properties(CameraViewTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CAMERA_VIEW_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/camera-view-x86.tsv\"")
target_sources(netstorm_tests PRIVATE CameraViewTests.cpp)

# Native 단일 Clear 잔류와 실제 Client/Session 교체의 Host·시각 수명을 검사한다.
target_sources(netstorm_tests PRIVATE ProcessHostStorageTests.cpp ProcessHostSessionTests.cpp)
#443의장기커서상태/DWORD폭/실제Cancel꼬리검사다.
target_sources(netstorm_tests PRIVATE ClientCursorGlobalsTests.cpp)
# 원문 PE에서 먼저 고정한 마커·Zone과 실제 Client 정리 저장소를 대조한다.
target_sources(netstorm_tests PRIVATE StateStorageCleanupTests.cpp)
# 원본 실제 Pool 부모·하위 Reset·삭제80DWORD와 장기 실패점을 대조한다.
target_sources(netstorm_tests PRIVATE SquidPoolResetTests.cpp)
#전체Deck명령부모·실제입력관문의독립CPU관측과실제Session연결을대조한다.
target_sources(netstorm_tests PRIVATE FullDeckCommandTests.cpp)

# 최초 Native66관측과 같은 장기 SID/count 소비자를 검증한다.
target_sources(netstorm_tests PRIVATE StateSidListsTests.cpp)

# SP 표시 부모의 최초 Native120관측과 실제 UI 대여 경계다.
target_sources(netstorm_tests PRIVATE StormPowerRefreshTests.cpp)
target_sources(netstorm_tests PRIVATE ConnectionCleanupTests.cpp) # 원문580관측과 실제 Client/Editor 반환을 검사한다.
target_sources(netstorm_tests PRIVATE ConnectionRegistrationTests.cpp) #원문288관측과 실제 장기 표/양끝/재배치를 검사한다.
target_sources(netstorm_tests PRIVATE MissionBackgroundLifetimeTests.cpp) #실제 같은 HTML 배경의 시작 첫BYTE와 연속 미션 보존을 검사한다.
target_sources(netstorm_tests PRIVATE StateBridgeResetTests.cpp) #Native64관측과 실제 World 앞/뒤의 현재 색 표·스캔 초기화를 검사한다.
target_sources(netstorm_tests PRIVATE RawBridgeDecayScanTests.cpp) #현재 주기/실제 슬롯/각 칸 catch를 독립 원문73행과 대조한다.
target_sources(netstorm_tests PRIVATE BridgeCarrierRetreatTests.cpp) #실제 finder/Graph와 중첩 대피의 원문258입력을 검증한다.
set_source_files_properties(BridgeCarrierRetreatTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_BRIDGE_CARRIER_RETREAT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridge-carrier-retreat-x86.tsv\"")
set_source_files_properties(RawBridgeDecayScanTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_BRIDGE_DECAY_SCAN_RUNTIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridge-decay-scan-runtime-x86.tsv\"")

# 원문 두 PE의 섬 배치 검사와 현재 임시 지도 불변을 독립 fixture로 재생한다.
target_sources(netstorm_tests PRIVATE IslandPlacementTests.cpp)
set_source_files_properties(IslandPlacementTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_ISLAND_PLACEMENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/island-placement-x86.tsv\"")

# 독립 원문30행과 전체 풀·공유 난수·현재 실제 Session 소비자를 대조한다.
target_sources(netstorm_tests PRIVATE RawBridgeEditorTests.cpp)
set_source_files_properties(RawBridgeEditorTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_EDITOR_BRIDGES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/editor-bridges-x86.tsv\";NETSTORM_EDITOR_BRIDGE_ONE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/editor-bridge-one-x86.tsv\"")

# 원본 State3 분기와 실제 설정·편집 저장·모달 입력·장기 덱 경계를 같은 제품에 검증한다.
target_sources(netstorm_tests PRIVATE NativeMainMenuStateTests.cpp NativeMainMenuStateNativeTests.cpp ClientMainMenuGlobalsTests.cpp
    EditorSaveGoMainTests.cpp ClientProductionSyncTests.cpp SaveFortNameDialogTests.cpp TellTipTests.cpp)
target_sources(netstorm_tests PRIVATE SavedStateFilesTests.cpp) # 원문 오류 표와 한글 임시 파일/State3 정리의 실제 연결을 확인한다.
set_source_files_properties(SavedStateFilesTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SAVED_STATE_FILE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/saved-state-file-x86.tsv\"")
set_source_files_properties(EditorSaveGoMainTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_EDITOR_SAVE_GO_MAIN_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/editor-save-go-main-x86.tsv\"")
set_source_files_properties(SaveFortNameDialogTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SAVE_FORT_NAME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/save-fort-name-x86.tsv\"")
set_source_files_properties(TellTipTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_TELL_TIP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/tell-tip-x86.tsv\"")

# 작업본의 실제 파일 재조회/보호 경계와 독립 clipboard880관측을 같은 제품에서 검증한다.
target_sources(netstorm_tests PRIVATE EditorMapCatalogFilesTests.cpp TextClipboardTests.cpp)
target_sources(netstorm_tests PRIVATE EditorAtomicWriteTests.cpp)

# 보호 원본의 실제 토글 마커와 공통 메뉴 픽셀을 대조한다.
target_sources(netstorm_tests PRIVATE MenuCheckMarkerTests.cpp)

# 원문 NewFort1400행과 실제 manager/작업 파일의 보호·수명을 함께 검증한다.
target_sources(netstorm_tests PRIVATE NewFortTests.cpp NewFortManagerDevicesTests.cpp)
set_source_files_properties(NewFortTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_NEW_FORT_MANAGER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/new-fort-manager-x86.tsv\";NETSTORM_NEW_FORT_DATA_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/new-fort-data-x86.tsv\";NETSTORM_NEW_FORT_MISSING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/new-fort-missing-x86.tsv\";NETSTORM_NEW_FORT_MISSING_BITS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/new-fort-missing-bits-x86.tsv\"")

# 독립 원본 Subscriber 90관측과 공유 이름표/빈 manager 76관측 및 실제 저장소 수명을 대조한다.
target_sources(netstorm_tests PRIVATE FortSubscriberWriteTests.cpp DataManagerInitializeTests.cpp)
set_source_files_properties(FortSubscriberWriteTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_FORT_SUBSCRIBER_WRITE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-subscriber-write-x86.tsv\"")
set_source_files_properties(DataManagerInitializeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DATA_MANAGER_INITIALIZE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/data-manager-initialize-x86.tsv\";NETSTORM_TEMPLATE_SECTION_NAMES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/template-section-names-x86.tsv\"")
set_source_files_properties(TextClipboardTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_TEXT_CLIPBOARD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/text-clipboard-x86.tsv\"")

# 독립 원본 population118행/drag40행과 실제 Editor 섬 배치·충돌 거부를 검증한다.
target_sources(netstorm_tests PRIVATE IslandPopulationTests.cpp EditorIslandDragTests.cpp)
set_source_files_properties(IslandPopulationTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_ISLAND_POPULATION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/island-population-x86.tsv\"")
set_source_files_properties(EditorIslandDragTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_EDITOR_ISLAND_DRAG_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/editor-island-drag-x86.tsv\"")

# 실제 보호 texture/RLE를 실행한 Native Bitmap28행과 같은 Client 장기 분류를 비교한다.
target_sources(netstorm_tests PRIVATE IslandBitmapTests.cpp)
set_source_files_properties(IslandBitmapTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_ISLAND_BITMAP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/island-bitmap-x86.tsv\";NETSTORM_ISLAND_BITMAP_PARENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/island-bitmap-parent-x86.tsv\"")

# 섬 추가 중 수신자0 삭제 보상도 원본 float/ftol 비트로 처리하는지 독립 관측과 대조한다.
target_sources(netstorm_tests PRIVATE RewardSpBitsTests.cpp)
set_source_files_properties(RewardSpBitsTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SP_ADD_BITS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/sp-add-bits-x86.tsv\"")

# 원본 Image crop/실제 VFX 인코더/복사/이중 소멸의 전체 바이트를 재생한다.
target_sources(netstorm_tests PRIVATE EditorImageTests.cpp)
set_source_files_properties(EditorImageTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_EDITOR_IMAGE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/editor-image-x86.tsv\"")

# 원본 MetaImage326행과 실제 공통 트리/픽셀/비소유 수명을 검증한다.
target_sources(netstorm_tests PRIVATE MetaImageGumpTests.cpp)
set_source_files_properties(MetaImageGumpTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_META_IMAGE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/meta-image-x86.tsv\"")

# 실제 목록/MetaImage 자식의 전체 tail/기하/효과 순서를 재생한다.
target_sources(netstorm_tests PRIVATE MetaImageListTests.cpp)
set_source_files_properties(MetaImageListTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_META_IMAGE_LIST_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/meta-image-list-x86.tsv\"")

# 실제 섬 추가 창의 배치/드래그 격자·색상·효과 순서를 원문 관측과 비교한다.
target_sources(netstorm_tests PRIVATE EditorIslandLayoutTests.cpp)
set_source_files_properties(EditorIslandLayoutTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_EDITOR_ISLAND_LAYOUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/editor-island-layout-x86.tsv\"")

# 원본 내장 설명의 조회/부모 설치와 실제 Config 수명을 재생한다.
target_sources(netstorm_tests PRIVATE EmbeddedTellTests.cpp)
set_source_files_properties(EmbeddedTellTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_EMBEDDED_TELL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/embedded-tell-x86.tsv\"")

# 실제 일반 입력/Guide174행과 편집 테스트 메뉴·부분 실패를 재생한다.
target_sources(netstorm_tests PRIVATE EditorTestBattleTests.cpp)
set_source_files_properties(EditorTestBattleTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_EDITOR_TEST_BATTLE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/editor-test-battle-x86.tsv\"")

# 실제 작업 namespace/미션 source 수명과 언어 script/선택 Fort의 같은 읽기를 검증한다.
target_sources(netstorm_tests PRIVATE MissionFileSourceTests.cpp)
target_sources(netstorm_tests PRIVATE MissionFortSelectionTests.cpp) # 파일 선택과 실제 읽기의 시점/경로/source 수명을 검증한다.

# 기존 Session helper를 빌리는 실제 로그인 작업본 재로드/소유 수명/실패 검사를 IDE에도 표시한다.
target_sources(netstorm_tests PRIVATE CampaignMissionReloadSourceTests.inc)

# 실제 Init/State의 이전 Session 반납과 새 Guide 요청 보존을 검사한다.
target_sources(netstorm_tests PRIVATE CampaignGuideWorldLifetimeTests.inc)

# 실제 미션 파일의 바이트/경로와 논리 이름을 같은 로그인에 전달하는지 검사한다.
target_sources(netstorm_tests PRIVATE CampaignMissionFortPathTests.inc)

# 보호PE에서 독립 관찰한 아이스80BYTE 발사와 공통 부모를 대조한다.
target_sources(netstorm_tests PRIVATE IceCannonFireTests.cpp)
target_compile_definitions(netstorm_tests PRIVATE NETSTORM_ICE_CANNON_FIRE_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/ice-cannon-fire-x86.tsv")

# 초기 아이스 투사체의 실제128BYTE/세 슬롯/포구·사정선과 파생 충돌 호출을 대조한다.
target_sources(netstorm_tests PRIVATE IceMissileInitialTests.cpp)
set_source_files_properties(IceMissileInitialTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_ICE_MISSILE_INITIAL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/ice-missile-initial-x86.tsv\"")

# 원문 반사점/난수/선택/후속 인자를 파일 전용 정의로 대조한다.
target_sources(netstorm_tests PRIVATE IceRicochetTests.cpp)
set_source_files_properties(IceRicochetTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_ICE_RICOCHET_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/ice-ricochet-x86.tsv\";NETSTORM_ICE_RICOCHET_SCRATCH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/ice-ricochet-scratch-x86.tsv\"")

# 원본 반사탄의 전체 필드/수명·피해·효과 순서를 독립 행에 대조한다.
target_sources(netstorm_tests PRIVATE IceReflectedTests.cpp)
set_source_files_properties(IceReflectedTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_ICE_REFLECTED_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/ice-reflected-x86.tsv\"")

# 원문 냉각 연기의 전체 생성·입자/프레임·색/선·반납을 파일 전용 정의로 대조한다.
target_sources(netstorm_tests PRIVATE SmokeEffectTests.cpp)
set_source_files_properties(SmokeEffectTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SMOKE_EFFECT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/smoke-effect-x86.tsv\"")
target_sources(netstorm_tests PRIVATE SmokeVisualSystemTests.cpp) # 실제21 Host/공통 목록·자기 삭제·생성 실패 정리를 검증한다.

# 실제 두 판본의 섬 설명 자료와 원문 섹션/HTML을 파일 전용 정의로 대조한다.
target_sources(netstorm_tests PRIVATE EmbeddedIslandTextTests.cpp)
set_source_files_properties(EmbeddedIslandTextTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_EMBEDDED_ISLAND_TEXT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/embedded-island-text-x86.tsv\"")

target_sources(netstorm_tests PRIVATE ScreenPresentationTests.cpp) # Windows10/11 호환 화면비/실제 DIB 행과 입력 변환이다.

target_sources(netstorm_tests PRIVATE EdgeScrollTests.cpp) # 실제 원문 입력/FTOL/목표의 독립 관찰을 대조한다.
set_source_files_properties(EdgeScrollTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_EDGE_SCROLL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/edge-scroll-x86.tsv\"")

# 보호 원문 Present 말미/실제 FTOL의 독립 결과를 파일 전용 정의로 재생한다.
target_sources(netstorm_tests PRIVATE CameraPresentTests.cpp)
set_source_files_properties(CameraPresentTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CAMERA_PRESENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/camera-present-x86.tsv\"")

# 실제 카메라 적용의 두64BYTE·표·효과를 파일 전용 정의로 대조한다.
target_sources(netstorm_tests PRIVATE CameraCommitTests.cpp)
set_source_files_properties(CameraCommitTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CAMERA_COMMIT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/camera-commit-x86.tsv\"")

target_sources(netstorm_tests PRIVATE ScreenScrollTests.cpp) # 실제 DIB 겹침/행/padding과 Renderer 후처리 저장소를 검사한다.
set_source_files_properties(ScreenScrollTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SCREEN_SCROLL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/screen-scroll-x86.tsv\"") # 실제357회 원문 픽셀을 파일 전용 정의로 읽는다.

# 기존 Burning gold를 유지하고 투명 모서리의 두 판본 읽기 순서만 별도 관측에 대조한다.
target_sources(netstorm_tests PRIVATE BurningSourcesCornerTests.cpp)
set_source_files_properties(BurningSourcesCornerTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_BURNING_CORNER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/burning-sources-corner-x86.tsv\"")

# 기존 Path/FlyPath 정의를 유지하고 가상 ProcessFinder의 독립 관측만 추가한다.
set_property(SOURCE RawPathRuntimeTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_PROCESS_REMOVAL_FILTER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/process-removal-filter-x86.tsv\"")

# 실제 타입 변경/비석·주문 입력의 독립 원문 전체바이트를 재생한다.
target_sources(netstorm_tests PRIVATE ObjectOwnerCommandsTests.cpp)
set_source_files_properties(ObjectOwnerCommandsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_OBJECT_OWNER_COMMAND_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/object-owner-command-x86.tsv\"")
target_sources(netstorm_tests PRIVATE ObjectConversionTests.cpp)
set_source_files_properties(ObjectConversionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SQUID_RETYPE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/squid-retype-x86.tsv\";NETSTORM_OBJECT_CONVERSION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/object-conversion-x86.tsv\"")

# 독립 Meltdown 기계어의 전체 요청/피해/패킷을 제품에 재생한다.
target_sources(netstorm_tests PRIVATE MeltdownTests.cpp)
set_source_files_properties(MeltdownTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MELTDOWN_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/meltdown-x86.tsv\"")

# 실제 일반 입력의 Detonate 미시전 경로와 부모0반환을 대조한다.
target_sources(netstorm_tests PRIVATE DetonateInputTests.cpp)
set_source_files_properties(DetonateInputTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_DETONATE_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/detonate-input-x86.tsv\"")
# 합성 후보의 원문1092조건과 가상 hit 호출 순서를 보존한다.
target_sources(netstorm_tests PRIVATE UserPickTests.cpp)
set_source_files_properties(UserPickTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_USER_PICK_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/user-pick-x86.tsv\"")

# 독립498000원문의고정캡처/실제슬롯호출순서를재생한다.
target_sources(netstorm_tests PRIVATE ObjectHitTests.cpp)
set_source_files_properties(ObjectHitTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_OBJECT_HIT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/object-hit-x86.tsv\"")

# 비용 생략/0의 실제 두 판본 후처리를 기존 원문과 분리해 검증한다.
target_sources(netstorm_tests PRIVATE TypeDefaultCostTests.cpp)
set_source_files_properties(TypeDefaultCostTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_TYPE_DEFAULT_COST_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/type-default-cost-x86.tsv\"")

# 일반 F2/F3 표시 키의 독립310입력과 실제 큐 관측을 해당 검사에만 공급한다.
set_source_files_properties(ViewKeyInputTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_VIEW_KEY_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/view-key-input-x86.tsv\"")

# F8의 Guide/Gump/console 뒤558개 독립 입력과 현재 모드 읽기를 비교한다.
set_source_files_properties(F8KeyInputTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_F8_KEY_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/f8-key-input-x86.tsv\"")

# 배너 설정/최초 표 등록2066입력과 Shift 없는 F7의208입력은 각 독립 원문 관측이다.
set_source_files_properties(BannerOptionTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BANNER_OPTION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/banner-option-x86.tsv\";NETSTORM_BANNER_KEY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/banner-key-x86.tsv\"")

# 원본 송금 분기의 금액/현재 대상/AI 및 연결 플래그를 독립 관측한 입력이다.
set_source_files_properties(SendMoneyInputTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SEND_MONEY_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/send-money-input-x86.tsv\"")
# Shift F7 원문167관측 중 제품에 연결한135입력의 독립 fixture다.
set_source_files_properties(GifScreenshotTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SCREENSHOT_KEY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/screenshot-key-x86.tsv\"")

# 독립 원문 프로세스 진단 바이트와 현재 슬롯/부모 재조회를 검증한다.
target_sources(netstorm_tests PRIVATE ProcessSummaryTests.cpp)
set_source_files_properties(ProcessSummaryTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_PROCESS_SUMMARY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/process-summary-x86.tsv\"")
set_property(SOURCE ProcessSummaryTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS "NETSTORM_CD_PROCESS_SUMMARY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cd-process-summary-x86.tsv\"") # CD의독립20행/NULL CRT와부모캐시를같은부품으로대조한다(974).

# 객체 trace의 전체 순회/서식 기록은 원본 x86이 생성한 고정 기대값과 비교한다.
target_sources(netstorm_tests PRIVATE ObjectTraceTests.cpp)
set_source_files_properties(ObjectTraceTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_OBJECT_TRACE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/object-trace-x86.tsv\"")

# 객체 공통/내장Form의 서식 바이트와 파생 필드 재조회 시점을 원문으로 대조한다.
target_sources(netstorm_tests PRIVATE ObjectTraceFieldsTests.cpp)
set_source_files_properties(ObjectTraceFieldsTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_OBJECT_TRACE_FIELDS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/object-trace-fields-x86.tsv\"")

# Main/Task의 원문 현재 필드/숫자 인자와87개 실제 가상 분배표를 대조한다.
target_sources(netstorm_tests PRIVATE ObjectTraceMainTests.cpp)

# 로그의필터/마크업/개행/현재공유상태와중첩호출을원문으로대조한다.
target_sources(netstorm_tests PRIVATE TraceLogTests.cpp)

# 실제객체덤프/파일후처리와typed EH범위 및격리디스크장치를대조한다.
target_sources(netstorm_tests PRIVATE ObjectDumpTests.cpp)
target_sources(netstorm_tests PRIVATE ThunderProcessTests.cpp) # 실제 번개 Form/부모/Kernel의 결합 수명을 검증한다.
target_sources(netstorm_tests PRIVATE ClientDiagnosticsTests.cpp) # 실제 원문 개발자 F7과 현재 물리/모드 참조를 검증한다.
target_sources(netstorm_tests PRIVATE ClientOptionsFileTests.cpp) # 기존 바이트를 유지하며 유니코드 설치 경로만 호환 저장한다.
set_source_files_properties(ClientDiagnosticsTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SCREENSHOT_KEY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/screenshot-key-x86.tsv\"")
set_source_files_properties(ObjectDumpTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_OBJECT_DUMP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/object-dump-x86.tsv\";NETSTORM_OBJECT_DUMP_WORK=\"${CMAKE_SOURCE_DIR}/../extracted/cpp-object-dump-558-20261029\"")
set_source_files_properties(TraceLogTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_TRACE_LOG_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/trace-log-x86.tsv\"")
target_sources(netstorm_tests PRIVATE NativeIntroStateTests.cpp) # 새 설치의 원문39~41/전체 상태 복사/메뉴 복귀를 검증한다.
target_sources(netstorm_tests PRIVATE TraceChatTests.cpp) # 진단→Chat의 원문 전체 문맥/현재자식/부분효과를 대조한다.

target_sources(netstorm_tests PRIVATE DotCommandDispatchTests.cpp) # 실제 분배/Regexp512행의 전체 표·입력·콜백 뒤 현재 상태를 대조한다.
set_source_files_properties(DotCommandDispatchTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_DOT_COMMAND_DISPATCH_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dot-command-dispatch-x86.tsv\"")

target_sources(netstorm_tests PRIVATE ChatSubmitTests.cpp) # 실제 제출/수신자 추가의 원문 전체 물리와 실제 소유자의 확장·반납을 대조한다.
set_source_files_properties(ChatSubmitTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CHAT_SUBMIT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/chat-submit-x86.tsv\"")
target_sources(netstorm_tests PRIVATE ChatFormatTests.cpp) # 서식 명령 원문372행의 전체 manager/공통 캡처와 부분 중단을 대조한다.
set_source_files_properties(ChatFormatTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CHAT_FORMAT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/chat-format-x86.tsv\"")
target_sources(netstorm_tests PRIVATE ChatMessageTests.cpp) # 일반 본문 조합 원문524행의 전체 manager/입력·지역·부분 중단을 대조한다.
target_sources(netstorm_tests PRIVATE ChatPacketTests.cpp) # 단독 송신/길이 observer 원문256행과 실제 수신자 확장/반납을 대조한다.
target_sources(netstorm_tests PRIVATE ChatReceiveTests.cpp) # 일반 수신 원문238행과 wrapper/장치 누락의 부분효과를 대조한다.
target_sources(netstorm_tests PRIVATE ChatRelayTests.cpp) # 단독 중계 원문132행의 전체 패킷/현재 마스크를 대조한다.
target_sources(netstorm_tests PRIVATE BattleLeaveTests.cpp) # 원문16행과 실제 로컬52h 송수신/다음State3 예약을 대조한다.
target_sources(netstorm_tests PRIVATE SmackerDecoderTests.cpp) # 실제 CD 디코더의 규격/프레임/실패/한글 경로를 확인한다.
target_sources(netstorm_tests PRIVATE MoviePlaybackTests.cpp) # 실제 원문 영상 입력/팔레트/idle의 최초 관측을 대조한다.
target_sources(netstorm_tests PRIVATE MovieTimerTests.cpp) # 실제 SDK의 최초14개 영상 시계 관측을 비교한다.
target_sources(netstorm_tests PRIVATE MovieLifecycleTests.cpp) # 실제 원문 영상 시작/종료/표시의 최초 관측을 대조한다.
set_source_files_properties(BattleLeaveTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_BATTLE_LEAVE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/battle-leave-x86.tsv\";NETSTORM_BATTLE_ABORT_STATE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/battle-abort-state-x86.tsv\"")
set_source_files_properties(ChatRelayTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CHAT_RELAY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/chat-relay-x86.tsv\"")
set_source_files_properties(ChatReceiveTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CHAT_RECEIVE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/chat-receive-x86.tsv\"")
set_source_files_properties(ChatPacketTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CHAT_PACKET_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/chat-packet-x86.tsv\"")
set_source_files_properties(ChatMessageTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CHAT_MESSAGE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/chat-message-x86.tsv\"")
set_source_files_properties(TraceChatTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_TRACE_CHAT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/trace-chat-x86.tsv\"")
set_source_files_properties(NativeIntroStateTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_NATIVE_INTRO_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/native-intro-state-x86.tsv\"")
set_source_files_properties(ObjectTraceMainTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_OBJECT_TRACE_MAIN_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/object-trace-main-x86.tsv\";NETSTORM_OBJECT_TRACE_VTABLE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/object-trace-vtables-x86.tsv\";NETSTORM_OBJECT_TRACE_COORDINATE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/object-trace-coordinate-x86.tsv\"")

# 실제 원본 CD 탐색15개와 긴 Unicode 경로를 비교한다.
target_sources(netstorm_tests PRIVATE CdDirectoryTests.cpp)
set_source_files_properties(CdDirectoryTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CD_DIRECTORY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cd-directory-x86.tsv\"")
# 기술 획득45개 원문 관측의 호출 순서와 부분 설정을 비교한다.
target_sources(netstorm_tests PRIVATE NewTechnologyTests.cpp)
# 로컬 의식 완료의 두 현재 owner 읽기와 실제 세 자식 순서를 비교한다.
target_sources(netstorm_tests PRIVATE RitualRefreshTests.cpp)
# 원문 SP 메뉴 명령의 관문/인수 변환144개를 비교한다.
target_sources(netstorm_tests PRIVATE CheatMoneyTests.cpp)
# 원문 링크 정책과 실제 Windows Unicode 프로세스 전달을 확인한다.
target_sources(netstorm_tests PRIVATE HelpLinkPolicyTests.cpp ExternalHelpClientTests.cpp)
add_dependencies(netstorm_tests netstorm_help_probe)
target_sources(netstorm_tests PRIVATE TechnicalHelpTests.cpp TechnicalHelpClientTests.cpp) #가용성/실행·파일 선택/조합 및 현재 Client를 검증한다.
target_sources(netstorm_tests PRIVATE PlayerNotificationTests.cpp) #프레임말 대기 결과/별도Core합계와 부분 쓰기를 검증한다.
target_sources(netstorm_tests PRIVATE RetreatConfirmationTests.cpp) #실제 확인 요청/뗌/양수 분배 경계를 검증한다.
target_sources(netstorm_tests PRIVATE WorldGeyserBoundsTests.cpp) # 실제 x87 범위/예산의 독립820행과 선택된 하위를 검사한다.
target_sources(netstorm_tests PRIVATE WorldGeyserTests.cpp) # 부모의 실제354행과 선택된 하위/부분 효과다.
# 원문 Alt/가운데 입력259개와 현재 callback/목표 지연을 비교한다.
target_sources(netstorm_tests PRIVATE CameraPanTests.cpp)
set_source_files_properties(CameraPanTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CAMERA_PAN_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/camera-pan-x86.tsv\"")

# Renderer 앞단의 원문720행과 선택된 장치/부분 실패를 검증한다.
target_sources(netstorm_tests PRIVATE RendererPreludeTests.cpp)
set_source_files_properties(RendererPreludeTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_RENDERER_PRELUDE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/renderer-prelude-x86.tsv\"")

# 별도 구름4칸/dirty별 배경 선택의 원문695행과 장기 전역/앞단 공유를 검증한다.
target_sources(netstorm_tests PRIVATE RendererCloudTests.cpp)
set_source_files_properties(RendererCloudTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_RENDERER_CLOUDS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/renderer-clouds-x86.tsv\"")

# 실제 Native Frame 수집/배경/월드/UI 순서와 signed 현재 저장소/dirty reset을 검증한다.
target_sources(netstorm_tests PRIVATE RendererFrameTests.cpp)
set_source_files_properties(RendererFrameTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_RENDERER_PROJECTION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/renderer-projection-x86.tsv\"")

# 원문 기본 Gump 갱신/지도 clamp의 전체1,474행과 현재 장치 읽기 순서를 검사한다.
target_sources(netstorm_tests PRIVATE GumpRedrawTests.cpp)
set_source_files_properties(GumpRedrawTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_GUMP_REDRAW_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gump-redraw-x86.tsv\"")

# 원문 장식/메뉴 행1,152개 요청·캐시·투영 관측을 실제 파생 본체와 대조한다.
target_sources(netstorm_tests PRIVATE GumpDerivedRedrawTests.cpp)
set_source_files_properties(GumpDerivedRedrawTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_GUMP_DERIVED_REDRAW_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gump-derived-redraw-x86.tsv\"")

# 실제 PE756개의 마나 추가 그림/현재 SHP 읽기를 C++와 대조한다.
target_sources(netstorm_tests PRIVATE ManaAdditionalTests.cpp)
set_source_files_properties(ManaAdditionalTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MANA_ADDITIONAL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mana-additional-x86.tsv\"")

# 원문1728개 배율/추상색 요청과 실제 공통 Native 픽셀을 대조한다.
target_sources(netstorm_tests PRIVATE AuxiliaryDrawTests.cpp)
set_source_files_properties(AuxiliaryDrawTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_AUXILIARY_DRAW_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/auxiliary-draw-x86.tsv\"")

# 실제 원본 전체 VFX/RLE의240개 독립 표면을 복원 픽셀과 대조한다.
target_sources(netstorm_tests PRIVATE ScaledPixelsTests.cpp)
set_source_files_properties(ScaledPixelsTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SCALED_PIXELS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/scaled-pixels-x86.tsv\"")

# 원문110개 점멸/Idle표/기본 dirty와 전체 파생 노드를 대조한다.
target_sources(netstorm_tests PRIVATE InventoryBlinkTests.cpp)
set_source_files_properties(InventoryBlinkTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_INVENTORY_BLINK_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/inventory-blink-x86.tsv\"")

# 실제 메뉴/Session 연결만 같은 제품 라이브러리에 링크하며 원하는 부분 이름으로 선택 실행한다.
add_executable(netstorm_menu_session_tests FocusedTestMain.cpp CampaignObjectMenuTests.cpp)
target_link_libraries(netstorm_menu_session_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_menu_session_tests)
# 제품의 편집 전용 CHEAT 노출을 원문 작성기 자체와 구별하며 기존 양판본/파생 fixture도 집중 실행할 수 있게 한다(725).
target_sources(netstorm_menu_session_tests PRIVATE ObjectMenuTests.cpp ObjectMenuVariantsTests.cpp)
get_target_property(_netstorm_menu_session_definitions netstorm_tests COMPILE_DEFINITIONS) # 기존 공용 fixture 경로를 같은 값으로 빌린다.
target_compile_definitions(netstorm_menu_session_tests PRIVATE ${_netstorm_menu_session_definitions})

# 전체 레거시 검사 재컴파일 없이 송금 입력·확인 창의 원본 관측과 경계를 선택 실행한다.
add_executable(netstorm_send_money_tests FocusedTestMain.cpp SendMoneyInputTests.cpp MoneyConfirmCheckingTests.cpp)
target_link_libraries(netstorm_send_money_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_send_money_tests)
target_compile_definitions(netstorm_send_money_tests PRIVATE ${_netstorm_menu_session_definitions})

# 저장 후보의 공급 소실과 기존 에너지/AI 배치 경계를 전체 레거시 재컴파일 없이 검사한다.
add_executable(netstorm_ai_energy_report_tests FocusedTestMain.cpp AiDropActionsTests.cpp EnergySupplyTests.cpp AiCollectorsTests.cpp)
target_link_libraries(netstorm_ai_energy_report_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_ai_energy_report_tests)
target_compile_definitions(netstorm_ai_energy_report_tests PRIVATE ${_netstorm_menu_session_definitions})

# 카메라/시차의 출력 요청과 실제 부분 그리기를 같은 제품 라이브러리로 대조한다.
target_sources(netstorm_tests PRIVATE RendererPresentationTests.cpp)
set_source_files_properties(RendererPresentationTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_RENDERER_PRESENT_DIRTY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/renderer-present-dirty-x86.tsv\"")
add_executable(netstorm_renderer_presentation_tests FocusedTestMain.cpp RendererPresentationTests.cpp RendererTests.cpp
    RendererFrameTests.cpp RendererPreludeTests.cpp RendererCloudTests.cpp CameraCommitTests.cpp CameraPresentTests.cpp)
target_link_libraries(netstorm_renderer_presentation_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_renderer_presentation_tests)
target_compile_definitions(netstorm_renderer_presentation_tests PRIVATE ${_netstorm_menu_session_definitions})

# 초기 점 명령과 실제 Client/Chat/번개의 필요한 필터만 창 없이 선택 실행한다.
target_sources(netstorm_tests PRIVATE IssueCommandsTests.cpp)
set_source_files_properties(IssueCommandsTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_ISSUE_COMMANDS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/issue-commands-x86.tsv\"")
add_executable(netstorm_issue_commands_tests FocusedTestMain.cpp IssueCommandsTests.cpp ChatWindowClientTests.cpp ThunderProcessTests.cpp ClientChatRuntimeTests.cpp)
# 같은 전체 HUD/Chat의 화면 재배치와 기존 원문 도킹 대조를 창 없이 선택 실행한다.
target_sources(netstorm_issue_commands_tests PRIVATE ProductionInitialContextTests.cpp HudDockTests.cpp)
# 전체 Chat 부모의 기존 원문 관측도 같은 선택 실행 대상에서 재대조한다.
target_sources(netstorm_issue_commands_tests PRIVATE ChatWindowTests.cpp)
target_link_libraries(netstorm_issue_commands_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_issue_commands_tests)
target_compile_definitions(netstorm_issue_commands_tests PRIVATE ${_netstorm_menu_session_definitions})

# 게임/통신 없이 실제 Session 세계 생성과 기존 원문 부모/범위만 선택 실행한다.
add_executable(netstorm_world_generation_tests FocusedTestMain.cpp CampaignSessionTests.cpp WorldGeyserTests.cpp WorldGeyserBoundsTests.cpp)
target_link_libraries(netstorm_world_generation_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_world_generation_tests)
target_compile_definitions(netstorm_world_generation_tests PRIVATE ${_netstorm_menu_session_definitions})

# 창 없이 두 판본 사제 정지·경로 정리와 실제 사제 도착의 현재 권한을 집중 검사한다.
add_executable(netstorm_motion_authority_tests FocusedTestMain.cpp PriestHaltTests.cpp PathCleanupTests.cpp PriestPathArrivalHostTests.cpp)
target_link_libraries(netstorm_motion_authority_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_motion_authority_tests)

# 창 없이 같은 두 판본 Native 입력으로 현재 운반체 도착 권한과 기존 조회를 집중 재생한다.
add_executable(netstorm_carrier_authority_tests FocusedTestMain.cpp CarrierArrivalTests.cpp)
target_link_libraries(netstorm_carrier_authority_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_carrier_authority_tests)

# 게임을 띄우지 않고 실제 BaseFile/객체 덤프 디스크 장치를 함께 확인한다.
target_sources(netstorm_tests PRIVATE BaseFileIOTests.cpp)
set_source_files_properties(BaseFileIOTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_BASEFILE_IO_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/basefile-io-x86.tsv\";NETSTORM_BASEFILE_IO_WORK=\"${CMAKE_SOURCE_DIR}/../extracted/cpp-basefile-io-651-disk\"")
add_executable(netstorm_basefile_io_tests FocusedTestMain.cpp BaseFileIOTests.cpp ObjectDumpTests.cpp)
target_link_libraries(netstorm_basefile_io_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_basefile_io_tests)
target_compile_definitions(netstorm_basefile_io_tests PRIVATE ${_netstorm_menu_session_definitions})

# 같은 실제 파일 라이브러리로 새 읽기/키와 기존 조회·암호 쓰기를 한 번에 확인한다.
target_sources(netstorm_tests PRIVATE BaseFileReadKeyTests.cpp)
set_source_files_properties(BaseFileReadKeyTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_BASEFILE_READ_KEY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/basefile-read-key-x86.tsv\";NETSTORM_BASEFILE_READ_KEY_WORK=\"${CMAKE_SOURCE_DIR}/../extracted/cpp-basefile-read-key-652-disk\"")
add_executable(netstorm_basefile_read_key_tests FocusedTestMain.cpp BaseFileReadKeyTests.cpp BaseFileIOTests.cpp BaseFileSecondaryTests.cpp BaseFileReadPolicyTests.cpp RecoveryTests.cpp)
target_link_libraries(netstorm_basefile_read_key_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_basefile_read_key_tests)
target_compile_definitions(netstorm_basefile_read_key_tests PRIVATE ${_netstorm_menu_session_definitions})

# 기본 이름 선택과 실제 작업 파일/Session 설치를 창 없이 대조한다.
target_sources(netstorm_tests PRIVATE EditorDefaultNameTests.cpp)
set_source_files_properties(EditorDefaultNameTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_EDITOR_DEFAULT_NAME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/editor-default-name-x86.tsv\"")
# 기존 비MP 공통 삭제의 독립 PE 재생과 현재 전역 관문을 작은 대상으로 검증한다.
# 공유 삭제의 실제 Native/typed 원문 격자와 현재 전역만 검사하며 MP/패킷/통신은 실행하지 않는다.
add_executable(netstorm_damageable_lifetime_tests FocusedTestMain.cpp DamageablePreDestroyTests.cpp DamageableReleaseTests.cpp DamageablePostDestroyTests.cpp GeyserLifetimeTests.cpp)
target_link_libraries(netstorm_damageable_lifetime_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_damageable_lifetime_tests)
target_compile_definitions(netstorm_damageable_lifetime_tests PRIVATE NETSTORM_DAMAGEABLEPREDESTROY_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/damageablepredestroy-x86.tsv" NETSTORM_DAMAGEABLERELEASE_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/damageablerelease-x86.tsv" NETSTORM_DAMAGEABLEPOSTDESTROY_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/damageablepostdestroy-x86.tsv" NETSTORM_GEYSER_LIFETIME_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/geyser-lifetime-x86.tsv")
add_executable(netstorm_common_deletion_tests FocusedTestMain.cpp DestroyLifecycleTests.cpp DestroyGraphTests.cpp ClientPlayerRecordsTests.cpp)
target_link_libraries(netstorm_common_deletion_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_common_deletion_tests)
target_compile_definitions(netstorm_common_deletion_tests PRIVATE NETSTORM_DESTROYLIFECYCLE_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/destroylifecycle-x86.tsv" NETSTORM_DESTROYGRAPH_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/destroygraph-x86.tsv")
add_executable(netstorm_editor_default_name_tests FocusedTestMain.cpp AiWalletTests.cpp RewardTests.cpp EditorDefaultNameTests.cpp ExistingEditorInstallOuterTests.cpp CampaignExistingEditorCheckpointTests.cpp FortCurrentNameTests.cpp)
target_link_libraries(netstorm_editor_default_name_tests PRIVATE netstorm)
target_compile_definitions(netstorm_editor_default_name_tests PRIVATE NETSTORM_REWARD_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/reward-x86.tsv") #기존 비MP 보상 PE fixture만 현재 집중 대상에서 재사용한다.
netstorm_apply_compiler_options(netstorm_editor_default_name_tests)
target_compile_definitions(netstorm_editor_default_name_tests PRIVATE ${_netstorm_menu_session_definitions})

# CD 루트/캐시와 같은 State7 필드 및 기존 디렉터리 탐색을 게임 없이 함께 확인한다.
target_sources(netstorm_tests PRIVATE CdPresenceTests.cpp)
set_source_files_properties(CdPresenceTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CD_PRESENCE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cd-presence-x86.tsv\"")
add_executable(netstorm_cd_presence_tests FocusedTestMain.cpp CdPresenceTests.cpp CdDirectoryTests.cpp LocalMissionStateTests.cpp)
target_link_libraries(netstorm_cd_presence_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_cd_presence_tests)
target_compile_definitions(netstorm_cd_presence_tests PRIVATE ${_netstorm_menu_session_definitions})

# 실제 Client 시작 기록/로컬 미션 진입과 기존 CD/카메라 원문만 골라 검사한다.
add_executable(netstorm_mission_entry_tests FocusedTestMain.cpp ClientLocalStateGlobalsTests.cpp CdPresenceTests.cpp CameraViewTests.cpp GumpInputTests.cpp FortPaletteTransitionTests.cpp LocalMissionStateTests.cpp MissionFrameGateTests.cpp MissionLifecycleTests.cpp NativeMainMenuStateTests.cpp NativeMainMenuStateNativeTests.cpp)
target_sources(netstorm_tests PRIVATE MissionConnectionFlushTests.cpp) # 비MP 미션 교체에서 이전 Source 노드의 실제 flush·종료 수신과 호출 수명을 확인한다.
target_sources(netstorm_mission_entry_tests PRIVATE MissionConnectionFlushTests.cpp)
target_link_libraries(netstorm_mission_entry_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_mission_entry_tests)
target_compile_definitions(netstorm_mission_entry_tests PRIVATE ${_netstorm_menu_session_definitions})

# 실제 Editor 객체 스트림과 기존 값형 로더를 같은 보호 기대값으로 대조한다.
target_sources(netstorm_editor_default_name_tests PRIVATE FortObjectLoadTests.cpp)

# 실제 캠페인 진입과 같은 새 Objects 스트림의 기존 독립 관측을 함께 대조한다.
target_sources(netstorm_mission_entry_tests PRIVATE FortObjectLoadTests.cpp)

# 최초 로그인 파일 선택/지역 이미지/권한을 같은 실제 제품 라이브러리에서 검사한다.
target_sources(netstorm_tests PRIVATE CampaignTemplateLoginImageTests.cpp BaseFileReadOnlyTests.cpp)
target_sources(netstorm_mission_entry_tests PRIVATE MissionFortSelectionTests.cpp CampaignTemplateLoginImageTests.cpp BaseFileReadOnlyTests.cpp)

# 지역 Template 덤프의 원문 current/로그와 실제 Client FILE/필터 연결을 함께 확인한다.
target_sources(netstorm_tests PRIVATE DataManagerDumpTests.cpp TemplateDiagnosticClientTests.cpp)
target_sources(netstorm_mission_entry_tests PRIVATE DataManagerDumpTests.cpp TemplateDiagnosticClientTests.cpp)

# 실제 Template 저장의 비절삭/생성/보호 경계를 기존 편집 파일 회귀와 함께 확인한다.
target_sources(netstorm_tests PRIVATE EditorFileWriterTests.cpp)
target_sources(netstorm_editor_file_tests PRIVATE EditorFileWriterTests.cpp EditorFilesTests.cpp)

# 실제 Movie writer가 공통 수집 머리와 Renderer 앞단을 바꾸는지 같은 트리에서 확인한다.
target_sources(netstorm_renderer_presentation_tests PRIVATE RawMenuControlsTests.cpp CampaignExistingEditorCheckpointTests.cpp) # 공통 메뉴의 Editor 섬 창 보조 함수는 이 번역 단위의 실제 설치 helper를 사용한다.

# 실제 Guide 소멸과 기존 교체·AI·입력 수명을 같은 제품 라이브러리에서 확인한다.
target_sources(netstorm_tests PRIVATE TutorialMissionReleaseTests.cpp MissionRestrictionGlobalsTests.cpp)
add_executable(netstorm_guide_release_tests FocusedTestMain.cpp TutorialMissionReleaseTests.cpp MissionRestrictionGlobalsTests.cpp
    CampaignSessionTests.cpp GuideTransitionTests.cpp MissionLifecycleTests.cpp PlayerParticipationTests.cpp MissionStartTests.cpp CampaignGameMenuTests.cpp)
target_link_libraries(netstorm_guide_release_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_guide_release_tests)
target_compile_definitions(netstorm_guide_release_tests PRIVATE ${_netstorm_menu_session_definitions})

# 현재 snapshot/지도 영역을 읽는 실제 위치 음향과 기존 원문 재생을 함께 확인한다.
target_sources(netstorm_tests PRIVATE SoundCurrentViewTests.cpp ClientSoundViewTests.cpp)
add_executable(netstorm_sound_current_view_tests FocusedTestMain.cpp SoundCurrentViewTests.cpp ClientSoundViewTests.cpp
    SoundPlayTests.cpp SoundControlTests.cpp ClientAudioTests.cpp)
target_link_libraries(netstorm_sound_current_view_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_sound_current_view_tests)
target_compile_definitions(netstorm_sound_current_view_tests PRIVATE ${_netstorm_menu_session_definitions})

# 곡 만료의 현재 전투 조회와 기존 세 판본 음악 관측을 장치/게임 실행 없이 함께 확인한다.
target_sources(netstorm_tests PRIVATE SceneMusicCurrentBattleTests.cpp)
add_executable(netstorm_scene_current_battle_tests FocusedTestMain.cpp SceneMusicCurrentBattleTests.cpp SoundSceneMusicTests.cpp ClientAudioTests.cpp)
target_link_libraries(netstorm_scene_current_battle_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_scene_current_battle_tests)
target_compile_definitions(netstorm_scene_current_battle_tests PRIVATE ${_netstorm_menu_session_definitions})

# 장면 음악이 묻는 희생 의식·대기실 조회를 원본 관측과 실제 자산으로 확인한다.
set_source_files_properties(SceneMusicWorldTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SCENE_WORLD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/scene-world-queries-x86.tsv\"")
target_sources(netstorm_tests PRIVATE SceneMusicWorldTests.cpp)
add_executable(netstorm_scene_music_world_tests EXCLUDE_FROM_ALL FocusedTestMain.cpp SceneMusicWorldTests.cpp SceneMusicCurrentBattleTests.cpp SoundSceneMusicTests.cpp)
target_link_libraries(netstorm_scene_music_world_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_scene_music_world_tests)

# 실제 매핑 오류1224의 설정 저장과 기존 인코딩/changed 수명을 게임 실행 없이 검사한다.
target_sources(netstorm_tests PRIVATE ClientOptionsDiskTests.cpp)
add_executable(netstorm_options_disk_tests FocusedTestMain.cpp ClientOptionsDiskTests.cpp ClientOptionsFileTests.cpp)
target_link_libraries(netstorm_options_disk_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_options_disk_tests)

# 대본 ViewSpot의 원본 인자 해석과 즉시 이동 부모를 초기 시야 검사와 함께 게임 실행 없이 검사한다(단위676).
add_executable(netstorm_viewspot_tests FocusedTestMain.cpp CameraHomeTests.cpp)
target_link_libraries(netstorm_viewspot_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_viewspot_tests)

# 실제 커서 반환의 현재 옵션 연결과 기존 세 판본 PE 입력을 게임 실행 없이 확인한다(단위677).
add_executable(netstorm_return_options_tests FocusedTestMain.cpp ReturnPieceTests.cpp SessionCursorReturnOptionsTests.cpp)
target_link_libraries(netstorm_return_options_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_return_options_tests)
target_compile_definitions(netstorm_return_options_tests PRIVATE ${_netstorm_menu_session_definitions})
target_sources(netstorm_tests PRIVATE SessionCursorReturnOptionsTests.cpp)

# 대상 변환의 원문296표면과 기존 소스 배율/정렬/수집/색표/본체를 함께 확인한다(단위678).
target_sources(netstorm_tests PRIVATE TranslatedPixelsTests.cpp)
set_source_files_properties(TranslatedPixelsTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_TRANSLATED_PIXELS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/translated-pixels-x86.tsv\"")
add_executable(netstorm_translated_pixels_tests FocusedTestMain.cpp TranslatedPixelsTests.cpp ScaledPixelsTests.cpp SpriteDrawTests.cpp
    SpriteColorMapsTests.cpp DrawSortTests.cpp ObjectCollectionTests.cpp)
target_link_libraries(netstorm_translated_pixels_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_translated_pixels_tests)
target_compile_definitions(netstorm_translated_pixels_tests PRIVATE ${_netstorm_menu_session_definitions})

# 원문 MoveDialog의73입력과 기존 공통 트리의 Attach/Push/제한을 함께 확인한다(단위680).
target_sources(netstorm_tests PRIVATE MoveDialogTests.cpp)
set_source_files_properties(MoveDialogTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MOVE_DIALOG_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/move-dialog-x86.tsv\"")
add_executable(netstorm_move_dialog_tests FocusedTestMain.cpp MoveDialogTests.cpp GumpTreeTests.cpp)
target_link_libraries(netstorm_move_dialog_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_move_dialog_tests)
target_compile_definitions(netstorm_move_dialog_tests PRIVATE ${_netstorm_menu_session_definitions})

# 원문 PlaySound48행과 기존 일반 명령/전체덱/SP/대본 큐의 관련 검사만 실행한다(단위682).
target_sources(netstorm_tests PRIVATE ScriptPresentationBindingsTests.cpp)
set_source_files_properties(ScriptPresentationBindingsTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SCRIPT_SOUND_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/script-sound-x86.tsv\"")
add_executable(netstorm_script_bindings_tests FocusedTestMain.cpp ScriptPresentationBindingsTests.cpp GameMenuActionsTests.cpp
    CheatMoneyTests.cpp FullDeckCommandTests.cpp ScriptCommandTests.cpp)
target_link_libraries(netstorm_script_bindings_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_script_bindings_tests)
target_compile_definitions(netstorm_script_bindings_tests PRIVATE ${_netstorm_menu_session_definitions})

# 원문 기술 지급 입력48행/기존 부모45사례와 관련 대본·SP·일반 메뉴만 확인한다(단위683).
target_sources(netstorm_tests PRIVATE GetTechnologyInputTests.cpp)
set_source_files_properties(GetTechnologyInputTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_GET_TECHNOLOGY_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/get-technology-input-x86.tsv\"")
add_executable(netstorm_get_technology_tests FocusedTestMain.cpp GetTechnologyInputTests.cpp NewTechnologyTests.cpp
    CheatMoneyTests.cpp GameMenuActionsTests.cpp ScriptPresentationBindingsTests.cpp)
target_link_libraries(netstorm_get_technology_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_get_technology_tests)
target_compile_definitions(netstorm_get_technology_tests PRIVATE ${_netstorm_menu_session_definitions})

# 서비스 종료한 인터넷 검증 제외 정책과 기존 원문82관측/메뉴 전역만 확인한다(단위684).
add_executable(netstorm_retired_validation_tests FocusedTestMain.cpp NativeMainMenuStateTests.cpp NativeMainMenuStateNativeTests.cpp ClientMainMenuGlobalsTests.cpp)
target_link_libraries(netstorm_retired_validation_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_retired_validation_tests)
target_compile_definitions(netstorm_retired_validation_tests PRIVATE ${_netstorm_menu_session_definitions})

# 제품 표시/추가 Credits는 실제 GUI에서 확인하고 기존 Tell·HTML 메타·제목·설정 경로를 집중 회귀한다(단위685).
add_executable(netstorm_product_ui_tests FocusedTestMain.cpp TellSectionTests.cpp TellParametersTests.cpp HtmlWindowMetadataTests.cpp WindowTitleTests.cpp ConfigInterfaceTests.cpp)
target_link_libraries(netstorm_product_ui_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_product_ui_tests)
target_compile_definitions(netstorm_product_ui_tests PRIVATE ${_netstorm_menu_session_definitions})

# 메뉴 없는 시나리오 객체 입력480관측과 기존 공통 몸체/변환/Detonate/큐만 회귀한다(단위686).
target_sources(netstorm_tests PRIVATE ScenarioObjectInputTests.cpp)
set_source_files_properties(ScenarioObjectInputTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SCENARIO_OBJECT_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/scenario-object-input-x86.tsv\"")
add_executable(netstorm_scenario_object_tests FocusedTestMain.cpp ScenarioObjectInputTests.cpp ObjectCommandTests.cpp ObjectConversionTests.cpp
    MeltdownTests.cpp DetonateInputTests.cpp ScriptCommandTests.cpp)
target_link_libraries(netstorm_scenario_object_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_scenario_object_tests)
target_compile_definitions(netstorm_scenario_object_tests PRIVATE ${_netstorm_menu_session_definitions})

# 송금 여섯 이름과 기존888입력/대본 큐/공통 객체 이름만 집중 회귀한다(단위687).
add_executable(netstorm_scenario_money_tests FocusedTestMain.cpp SendMoneyInputTests.cpp ScriptCommandTests.cpp ScenarioObjectInputTests.cpp)
target_link_libraries(netstorm_scenario_money_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_scenario_money_tests)
target_compile_definitions(netstorm_scenario_money_tests PRIVATE ${_netstorm_menu_session_definitions})

# 일반 표시 명령576관측·연기 실제 수명·기존 번개 화면 생성만 집중 대조한다(단위688).
target_sources(netstorm_tests PRIVATE ScenarioEffectInputTests.cpp)
set_source_files_properties(ScenarioEffectInputTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SCENARIO_EFFECT_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/scenario-effect-input-x86.tsv\"")
add_executable(netstorm_scenario_effect_tests FocusedTestMain.cpp ScenarioEffectInputTests.cpp SmokeEffectTests.cpp SmokeVisualSystemTests.cpp
    LightningScreenTests.cpp LightningLifetimeTests.cpp LightningVisualSystemTests.cpp)
target_link_libraries(netstorm_scenario_effect_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_scenario_effect_tests)
target_compile_definitions(netstorm_scenario_effect_tests PRIVATE ${_netstorm_menu_session_definitions})

# AddRandom 일반 입력/부모와 기존 난수 배치·섬 검색만 집중 회귀한다(단위689).
target_sources(netstorm_tests PRIVATE AddRandomCommandTests.cpp)
set_source_files_properties(AddRandomCommandTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_ADD_RANDOM_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/add-random-input-x86.tsv\";NETSTORM_ADD_RANDOM_PARENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/add-random-parent-x86.tsv\"")
add_executable(netstorm_add_random_tests FocusedTestMain.cpp AddRandomCommandTests.cpp FortFinishOwnerTests.cpp IslandQueriesTests.cpp)
target_link_libraries(netstorm_add_random_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_add_random_tests)
target_compile_definitions(netstorm_add_random_tests PRIVATE ${_netstorm_menu_session_definitions})

# DestroyAt의독립세계층과기존대본토큰/큐만집중대조한다(단위690).
target_sources(netstorm_tests PRIVATE DestroyAtTests.cpp)
set_source_files_properties(DestroyAtTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DESTROY_AT_PARSE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/destroy-at-parse-x86.tsv\";NETSTORM_DESTROY_AT_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/destroy-at-input-x86.tsv\";NETSTORM_DESTROY_AT_PARENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/destroy-at-parent-x86.tsv\"")
add_executable(netstorm_destroy_at_tests FocusedTestMain.cpp DestroyAtTests.cpp ScriptCommandTests.cpp)
target_link_libraries(netstorm_destroy_at_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_destroy_at_tests)
target_compile_definitions(netstorm_destroy_at_tests PRIVATE ${_netstorm_menu_session_definitions})

# 실제1-1의Pop겹침입력과기존두판본공간원문검사를선택실행한다(단위691).
set_property(SOURCE CampaignSessionTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_POP89_CONTEXT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/pop89-context-x86.tsv\"")
add_executable(netstorm_pop_context_tests FocusedTestMain.cpp PopTests.cpp)
target_link_libraries(netstorm_pop_context_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_pop_context_tests)
target_compile_definitions(netstorm_pop_context_tests PRIVATE
    NETSTORM_POP_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/pop-x86.tsv"
    NETSTORM_POP_VTABLE_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/pop-vtables.tsv") # 기존공간검사의독립기대값도같은경로로읽는다.

# URL일반입력96행과기존링크정책만집중대조하며실제트리는기존Renderer대상에서선택한다(단위692).
target_sources(netstorm_tests PRIVATE UrlInputTests.cpp)
set_source_files_properties(UrlInputTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_URL_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/url-input-x86.tsv\"")
add_executable(netstorm_url_input_tests FocusedTestMain.cpp UrlInputTests.cpp HelpLinkPolicyTests.cpp)
target_link_libraries(netstorm_url_input_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_url_input_tests)

# 연속화면저장의원문세부모174입력만집중대조한다. 실제Client/파일접합은다음단위다(693).
target_sources(netstorm_tests PRIVATE CaptureSequenceTests.cpp)
set_source_files_properties(CaptureSequenceTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CAPTURE_SEQUENCE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/capture-sequence-x86.tsv\"")
add_executable(netstorm_capture_sequence_tests FocusedTestMain.cpp CaptureSequenceTests.cpp)
target_link_libraries(netstorm_capture_sequence_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_capture_sequence_tests)

# 원문8비트BMP336입력·실제파일과기존연속저장174입력을한제품라이브러리에서집중대조한다(694).
target_sources(netstorm_tests PRIVATE IndexedBitmapTests.cpp)
set_source_files_properties(IndexedBitmapTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_INDEXED_BITMAP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/indexed-bitmap-x86.tsv\"")
add_executable(netstorm_indexed_bitmap_tests FocusedTestMain.cpp IndexedBitmapTests.cpp CaptureSequenceTests.cpp)
target_link_libraries(netstorm_indexed_bitmap_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_indexed_bitmap_tests)

# Capture입력/실제Client owner와앞서통과한화면/BMP/공유고리만검사한다(695).
target_sources(netstorm_tests PRIVATE CaptureInputTests.cpp)
set_source_files_properties(CaptureInputTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CAPTURE_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/capture-input-x86.tsv\"")
add_executable(netstorm_capture_client_tests FocusedTestMain.cpp CaptureInputTests.cpp IndexedBitmapTests.cpp CaptureSequenceTests.cpp StaticStringsTests.cpp)
target_link_libraries(netstorm_capture_client_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_capture_client_tests)

# RecheckCD 일반 입력의 원문332입력과 실제 등록 표 조회/Client owner만 집중 검사한다(696).
target_sources(netstorm_tests PRIVATE RecheckCdInputTests.cpp)
set_source_files_properties(RecheckCdInputTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_RECHECK_CD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/recheck-cd-x86.tsv\"")
add_executable(netstorm_recheck_cd_tests FocusedTestMain.cpp RecheckCdInputTests.cpp)
target_link_libraries(netstorm_recheck_cd_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_recheck_cd_tests)

# 메인 Help/Options의 실제 공통 팝업과 기존 원문 메뉴/입력만 집중 검사한다(697).
add_executable(netstorm_main_popup_tests FocusedTestMain.cpp RawMenuControlsTests.cpp CampaignExistingEditorCheckpointTests.cpp GameMenusTests.cpp GameMenuActionsTests.cpp)
# 실제 가로막대 결합 검사와 함께 기존 원문 전체 부모/누락 경계를 선택 실행한다.
target_sources(netstorm_main_popup_tests PRIVATE GameMenuBarTests.cpp)
# 중첩 모달과 부분 생성 실패를 실제 전체 HTML 공장 및 기존 원문 부모로 대조한다.
target_sources(netstorm_main_popup_tests PRIVATE HtmlWindowFactoryClientTests.cpp HtmlWindowFactoryTests.cpp GumpInputTests.cpp GumpLifetimeTests.cpp)
target_link_libraries(netstorm_main_popup_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_main_popup_tests)

# Intro 감지/파일 존재/실제 Client owner·입력과 기존 Native 영상 상태 부모를 집중 검사한다(699).
target_sources(netstorm_tests PRIVATE IntroMenuTests.cpp)
add_executable(netstorm_intro_menu_tests FocusedTestMain.cpp IntroMenuTests.cpp NativeIntroStateTests.cpp)
target_link_libraries(netstorm_intro_menu_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_intro_menu_tests)

# 실제 메인 활동의1944 원문 관측·부분 효과·현재 Client 옵션을 집중 검사한다(700).
target_sources(netstorm_tests PRIVATE MainMenuActivityTests.cpp)
add_executable(netstorm_main_activity_tests FocusedTestMain.cpp MainMenuActivityTests.cpp)
target_link_libraries(netstorm_main_activity_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_main_activity_tests)

# Shift 다중 선택/그룹 이동과 기존 단일 선택·같은 Client owner의 집중 검증이다(701).
target_sources(netstorm_tests PRIVATE MultipleSelectionTests.cpp)
add_executable(netstorm_multiple_selection_tests FocusedTestMain.cpp MultipleSelectionTests.cpp UserSelectionTests.cpp)
target_link_libraries(netstorm_multiple_selection_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_multiple_selection_tests)

# N 키 검색 부모와 기존 다중/단일 선택의 실제 접합을 좁게 확인한다(702).
target_sources(netstorm_tests PRIVATE NextUnitSelectionTests.cpp)
add_executable(netstorm_next_unit_selection_tests FocusedTestMain.cpp NextUnitSelectionTests.cpp MultipleSelectionTests.cpp UserSelectionTests.cpp)
target_link_libraries(netstorm_next_unit_selection_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_next_unit_selection_tests)

# P/R 부분 분기·누적 DWORD/큐와 기존 선택 부모를 함께 확인한다(703).
target_sources(netstorm_tests PRIVATE PriestSelectionShortcutTests.cpp)
add_executable(netstorm_priest_selection_shortcut_tests FocusedTestMain.cpp PriestSelectionShortcutTests.cpp NextUnitSelectionTests.cpp MultipleSelectionTests.cpp UserSelectionTests.cpp)
target_link_libraries(netstorm_priest_selection_shortcut_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_priest_selection_shortcut_tests)

# 선택 키의 실제 입력 부모·기존 N/P/R 몸체와 Guide/View 명령을 좁게 확인한다(704).
target_sources(netstorm_tests PRIVATE SelectionKeyInputTests.cpp)
add_executable(netstorm_selection_key_input_tests FocusedTestMain.cpp SelectionKeyInputTests.cpp NextUnitSelectionTests.cpp PriestSelectionShortcutTests.cpp GameMenuActionsTests.cpp TutorialOneTests.cpp)
target_link_libraries(netstorm_selection_key_input_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_selection_key_input_tests)

# F6의 실제 공통 정지/수정키 경계를 같은 선택 키 집중 대상에서 검사한다(741).
target_sources(netstorm_tests PRIVATE KnowledgeKeyInputTests.cpp)
target_sources(netstorm_selection_key_input_tests PRIVATE KnowledgeKeyInputTests.cpp)

#D/d의 원문452입력과 실제 최근 생산항목 소비·기존 생산단축키를 같은 집중 대상으로 확인한다(756).
target_sources(netstorm_tests PRIVATE RepeatItemKeyTests.cpp)
target_sources(netstorm_selection_key_input_tests PRIVATE RepeatItemKeyTests.cpp ProductionShortcutsTests.cpp InventoryItemGumpTests.cpp)
set_source_files_properties(RepeatItemKeyTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_REPEAT_ITEM_KEY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/repeat-item-key-x86.tsv\"")

#Pause 가상키의 원문246입력과 기존 일반 Pause 소비를 같은 집중 대상으로 확인한다(753).
target_sources(netstorm_tests PRIVATE PauseKeyInputTests.cpp)
target_sources(netstorm_selection_key_input_tests PRIVATE PauseKeyInputTests.cpp)
set_source_files_properties(PauseKeyInputTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_PAUSE_KEY_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/pause-key-input-x86.tsv\"")

# C/c의 원문 전체 입력 관측과 Client의 실제 회전 옵션 공유 수명을 집중 확인한다(717).
target_sources(netstorm_tests PRIVATE RotationKeyInputTests.cpp)
add_executable(netstorm_rotation_key_tests FocusedTestMain.cpp RotationKeyInputTests.cpp)
target_link_libraries(netstorm_rotation_key_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_rotation_key_tests)

# Tab 최근 건설 위치의 원문 순환/초기화와 기존 통지의 같은 Client writer를 집중 확인한다(718).
target_sources(netstorm_tests PRIVATE ConstructionHistoryKeyTests.cpp)
add_executable(netstorm_construction_history_key_tests FocusedTestMain.cpp ConstructionHistoryKeyTests.cpp ConstructionNoticeTests.cpp)
target_link_libraries(netstorm_construction_history_key_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_construction_history_key_tests)

# 별개10칸 저장 카메라의 원문1750입력·현재 Renderer·Client 수명을 집중 확인한다(719).
target_sources(netstorm_tests PRIVATE SavedCameraKeyTests.cpp)
add_executable(netstorm_saved_camera_key_tests FocusedTestMain.cpp SavedCameraKeyTests.cpp)
target_link_libraries(netstorm_saved_camera_key_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_saved_camera_key_tests)

# 공유 기술 필터/원소 목록과 실제 HTML 메타 부모의 집중 확인이다(705).
target_sources(netstorm_tests PRIVATE TechnologyListMenuTests.cpp)
add_executable(netstorm_technology_list_menu_tests FocusedTestMain.cpp TechnologyListMenuTests.cpp HtmlWindowMetadataTests.cpp)
target_link_libraries(netstorm_technology_list_menu_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_technology_list_menu_tests)

#HTML Input의일반문자/숫자원문과같은실제모달/문자수명을검사한다.MP관련기존검사는선택실행하지않는다.
target_sources(netstorm_tests PRIVATE HtmlInputDialogTests.cpp)
add_executable(netstorm_html_input_dialog_tests FocusedTestMain.cpp HtmlInputDialogTests.cpp SaveFortNameDialogTests.cpp)
target_link_libraries(netstorm_html_input_dialog_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_html_input_dialog_tests)

#원문 언어 선택/용어표 수명만 창 없이 집중 확인한다(710).
target_sources(netstorm_tests PRIVATE LanguageOptionsTests.cpp)
add_executable(netstorm_language_options_tests FocusedTestMain.cpp LanguageOptionsTests.cpp ClientSoundViewTests.cpp ClientAudioTests.cpp)
target_link_libraries(netstorm_language_options_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_language_options_tests)

#최초 다중 Xlat/원문 바이트와 언어 옵션·기존 파서 계약을 집중 확인한다(711).
target_sources(netstorm_tests PRIVATE XlatRuntimeTests.cpp)
target_sources(netstorm_tests PRIVATE XlatFileReadTests.cpp) # 현재 File/닫기 버퍼를 기존 원문 파서 회귀와 함께 검사한다(787).
add_executable(netstorm_xlat_runtime_tests FocusedTestMain.cpp XlatRuntimeTests.cpp LanguageOptionsTests.cpp RecoveryTests.cpp)
target_sources(netstorm_xlat_runtime_tests PRIVATE XlatFileReadTests.cpp)
set_source_files_properties(XlatFileReadTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_XLAT_FILE_READ_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/xlat-file-read-x86.tsv\"")
target_link_libraries(netstorm_xlat_runtime_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_xlat_runtime_tests)

#언어 요청/실제 Client 큐와 기존 Chat 알림을 비멀티 장면에서 집중 확인한다(712).
target_sources(netstorm_tests PRIVATE LanguageRequestTests.cpp)
add_executable(netstorm_language_request_tests FocusedTestMain.cpp LanguageRequestTests.cpp LanguageOptionsTests.cpp XlatRuntimeTests.cpp)
target_link_libraries(netstorm_language_request_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_language_request_tests)

#현재 Guide의 State1 조기 반환/실제 Subscriber writer와 기존 요청·Editor 외곽만 집중 확인한다(713).
target_sources(netstorm_tests PRIVATE GuideFortRequestTests.cpp)
set_source_files_properties(GuideFortRequestTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_GUIDE_FORT_REQUEST_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/guide-fort-request-x86.tsv\"")
add_executable(netstorm_guide_fort_request_tests FocusedTestMain.cpp GuideFortRequestTests.cpp MissionFortRequestTests.cpp ExistingEditorInstallOuterTests.cpp CampaignExistingEditorCheckpointTests.cpp)
target_link_libraries(netstorm_guide_fort_request_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_guide_fort_request_tests)
target_compile_definitions(netstorm_guide_fort_request_tests PRIVATE ${_netstorm_menu_session_definitions})

#DumpSquids의 원문 명시 제외48입력을 기존 표시 입력과 같은 집중 대상에 등록한다(715).
set_property(SOURCE ScenarioEffectInputTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS "NETSTORM_DUMP_SQUIDS_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/dump-squids-input-x86.tsv\"")

#실제 HTML 조회기43개와 Menu 둘째 인자/큐를 비멀티 이름에 한정해 확인한다(715).
target_sources(netstorm_tests PRIVATE HtmlScriptCommandNamesTests.cpp)
target_sources(netstorm_scenario_effect_tests PRIVATE HtmlScriptCommandNamesTests.cpp)
set_source_files_properties(HtmlScriptCommandNamesTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_HTML_SOLO_COMMAND_NAMES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/html-solo-command-names-pe.tsv\"")

# 최초 지면의 원본99cache와 두 실제 Session의 Client 공유 수명만 창/통신 없이 집중 확인한다(722).
add_executable(netstorm_terrain_cache_tests FocusedTestMain.cpp TerrainStampTests.cpp ClientRandomGlobalsTests.cpp)
target_link_libraries(netstorm_terrain_cache_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_terrain_cache_tests)

# 실제 VFS/Client/저장 상태가 공유하는 경로 고리와 기존 원문/파일 회귀만 집중 실행한다(728).
target_sources(netstorm_tests PRIVATE FilePathClientTests.cpp)
set_source_files_properties(FilePathClientTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_FILE_NAME_DEVICE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/file-name-device-x86.tsv\"")
add_executable(netstorm_file_path_client_tests FocusedTestMain.cpp FilePathClientTests.cpp FileNameTests.cpp StaticStringsTests.cpp SavedStateFilesTests.cpp BaseFileReadPolicyTests.cpp BaseFileSecondaryTests.cpp)
target_link_libraries(netstorm_file_path_client_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_file_path_client_tests)

# 옵션/캡처/CD/Help의 실제 경로 고리와 관련 파일/원문 회귀만 창 없이 집중 실행한다(729).
target_sources(netstorm_tests PRIVATE FilePathUiTests.cpp)
set_source_files_properties(FilePathUiTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_OPTIONS_PATH_PARENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/options-path-parent-x86.tsv\"")
add_executable(netstorm_file_path_ui_tests FocusedTestMain.cpp FilePathUiTests.cpp ClientOptionsFileTests.cpp ClientOptionsDiskTests.cpp CaptureInputTests.cpp CdPresenceTests.cpp CdDirectoryTests.cpp TechnicalHelpTests.cpp)
target_link_libraries(netstorm_file_path_ui_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_file_path_ui_tests)

#459b20의 실제 내부 뷰와 옵션 전체 성공 경로의 추가 고리 수명을 같은 집중 대상에 포함한다(730).
target_sources(netstorm_tests PRIVATE FileNameLeafTests.cpp)
target_sources(netstorm_file_path_ui_tests PRIVATE FileNameLeafTests.cpp)
set_source_files_properties(FileNameLeafTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_FILE_NAME_LEAF_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/file-name-leaf-x86.tsv\"")

# 설정Load의 실제FileSpec/고리·기존설정·Help 회귀를 창 없이 집중 확인한다(731).
target_sources(netstorm_tests PRIVATE ConfigPathLoadTests.cpp)
set_source_files_properties(ConfigPathLoadTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CONFIG_PATH_LOAD_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/config-path-load-x86.tsv\"")
add_executable(netstorm_config_path_load_tests FocusedTestMain.cpp ConfigPathLoadTests.cpp ConfigInterfaceTests.cpp FileNameLeafTests.cpp TechnicalHelpTests.cpp)
target_link_libraries(netstorm_config_path_load_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_config_path_load_tests)

# Startup의post-location원문전체고리와기존Load/설정/Help를창없이집중확인한다(732).
target_sources(netstorm_tests PRIVATE StartupFileNamesTests.cpp)
set_source_files_properties(StartupFileNamesTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_STARTUP_FILE_NAMES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/startup-file-names-x86.tsv\"")
add_executable(netstorm_startup_file_names_tests FocusedTestMain.cpp StartupFileNamesTests.cpp ConfigPathLoadTests.cpp ConfigInterfaceTests.cpp FileNameLeafTests.cpp TechnicalHelpTests.cpp)
target_link_libraries(netstorm_startup_file_names_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_startup_file_names_tests)

#459990의 전체 바이트와 무인자 모듈 경로/실제Client의 공유 소유권을 집중 확인한다(734).
target_sources(netstorm_tests PRIVATE FileDirectoryTests.cpp)
set_source_files_properties(FileDirectoryTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_FILE_DIRECTORY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/file-directory-x86.tsv\";NETSTORM_FILE_MODULE_DIRECTORY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/file-module-directory-x86.tsv\"")
add_executable(netstorm_file_directory_tests FocusedTestMain.cpp FileDirectoryTests.cpp PortableStartupTests.cpp FileNameTests.cpp StaticStringsTests.cpp StartupFileNamesTests.cpp)
target_link_libraries(netstorm_file_directory_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_file_directory_tests)

# 최초setup탐색의원문고리와실제가상cwd/설정reader/기본·CD목록을집중확인한다(735).
target_sources(netstorm_tests PRIVATE StartupLocationTests.cpp)
set_source_files_properties(StartupLocationTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_STARTUP_LOCATION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/startup-location-x86.tsv\"")
add_executable(netstorm_startup_location_tests FocusedTestMain.cpp StartupLocationTests.cpp FileDirectoryTests.cpp StartupFileNamesTests.cpp BaseFileSecondaryTests.cpp)
target_link_libraries(netstorm_startup_location_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_startup_location_tests)

# Startup의실제두목록/Full/검색핸들수명을이전설정/루트/등록경계와집중확인한다(736).
target_sources(netstorm_tests PRIVATE StartupArchiveFilesTests.cpp)
set_source_files_properties(StartupArchiveFilesTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_STARTUP_ARCHIVES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/startup-archives-x86.tsv\";NETSTORM_FILE_FULL_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/file-full-x86.tsv\"")
add_executable(netstorm_startup_archive_tests FocusedTestMain.cpp StartupArchiveFilesTests.cpp ConfigPathLoadTests.cpp StartupLocationTests.cpp FileDirectoryTests.cpp StartupFileNamesTests.cpp BaseFileSecondaryTests.cpp)
target_link_libraries(netstorm_startup_archive_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_startup_archive_tests)

# Client최초파일I/O와기존Startup/경로/등록회귀를같은제품라이브러리로확인한다(737).
target_sources(netstorm_tests PRIVATE StartupIoTests.cpp)
add_executable(netstorm_startup_io_tests FocusedTestMain.cpp StartupIoTests.cpp StartupArchiveFilesTests.cpp ConfigPathLoadTests.cpp StartupLocationTests.cpp FileDirectoryTests.cpp StartupFileNamesTests.cpp BaseFileSecondaryTests.cpp)
target_link_libraries(netstorm_startup_io_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_startup_io_tests)

# Edit Template의실제작업파일장치/공유고리와기존파일보호/Unicode/저장을집중확인한다(738).
target_sources(netstorm_tests PRIVATE EditorFileRingTests.cpp)
add_executable(netstorm_editor_file_ring_tests FocusedTestMain.cpp EditorFileRingTests.cpp EditorFortFileDevicesTests.cpp EditorFilesTests.cpp EditorFileWriterTests.cpp EditorUnicodeFilesTests.cpp FilePathClientTests.cpp FileNameTests.cpp StaticStringsTests.cpp SavedStateFilesTests.cpp BaseFileReadPolicyTests.cpp BaseFileSecondaryTests.cpp)
target_link_libraries(netstorm_editor_file_ring_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_editor_file_ring_tests)

# 같은 Edit 집중 대상에서 실제 저장/삭제의 공유 고리와 직접 chmod 경계를 확인한다(740).
target_sources(netstorm_tests PRIVATE EditorFileMutationRingTests.cpp)
target_sources(netstorm_editor_file_ring_tests PRIVATE EditorFileMutationRingTests.cpp)

# 기존 선택 키 집중 대상에서 Guide 앞 F12와 모드 장치 연결을 함께 확인한다(744).
target_sources(netstorm_tests PRIVATE ScreenMouseKeyTests.cpp)
target_sources(netstorm_selection_key_input_tests PRIVATE ScreenMouseKeyTests.cpp)
target_sources(netstorm_tests PRIVATE ScreenModeTransitionTests.cpp) #화면 변경 부모의 원문192입력과 명시 실패 수명이다(746).
target_sources(netstorm_selection_key_input_tests PRIVATE ScreenModeTransitionTests.cpp ScreenPresentationTests.cpp)

# 실제 비용 표시/Form 연결과 기존 파생/수집/부착/카메라 원문 관측을 같은 집중 대상에서 확인한다(745).
target_sources(netstorm_menu_session_tests PRIVATE FloatingSpGumpTests.cpp GumpCollectionTests.cpp GumpTreeTests.cpp CameraViewTests.cpp)
target_sources(netstorm_menu_session_tests PRIVATE ObjectOwnerCommandsTests.cpp) #실제 편집 소유자 연결과 기존256행 원문 관측을 함께 확인한다(747).

# 실제 편집 좌클릭 후처리와 기존 전체/개별 다리 회귀를 같은 집중 대상에서 검사한다(748).
target_sources(netstorm_menu_session_tests PRIVATE RawBridgeEditorTests.cpp)
set_property(SOURCE ObjectOwnerCommandsTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS "NETSTORM_EDITOR_PRIMARY_SELECTION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/editor-primary-selection-x86.tsv\"")
set_property(SOURCE RawBridgeEditorTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS "NETSTORM_EDITOR_BRIDGE_CYCLE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/editor-bridge-cycle-x86.tsv\"")

# 편집 취득의 원문96행/실제 입력 취소와 기존 메뉴·Session을 함께 확인한다(749). MP 모드6의 새 검사는 추가하지 않는다.
target_sources(netstorm_tests PRIVATE CursorObjectPickupTests.cpp)
target_sources(netstorm_menu_session_tests PRIVATE CursorObjectPickupTests.cpp)
set_source_files_properties(CursorObjectPickupTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CURSOR_OBJECT_PICKUP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cursor-object-pickup-x86.tsv\"")

# 우클릭 반환/음향8행과 Ctrl special 지점진단36행을 실제 메뉴 집중 대상과 함께 확인한다(750).
target_sources(netstorm_tests PRIVATE PointerMenuParentTests.cpp)
target_sources(netstorm_menu_session_tests PRIVATE PointerMenuParentTests.cpp)
set_source_files_properties(PointerMenuParentTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_POINTER_MENU_PARENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/pointer-object-menu-parent-x86.tsv\";NETSTORM_POINTER_SPECIAL_TRACE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/pointer-special-trace-x86.tsv\"")

#U/u의 독립 원문 관측과 실제 Client의 삭제 좌표/카메라 연결을 기존 집중 대상에서 확인한다(751).
target_sources(netstorm_tests PRIVATE LostPositionKeyTests.cpp LostPositionOwnerTests.cpp)
target_sources(netstorm_construction_history_key_tests PRIVATE LostPositionKeyTests.cpp)
target_sources(netstorm_menu_session_tests PRIVATE LostPositionOwnerTests.cpp)

# FileSpec 경계 변경과 실제 디스크/TAFF 맵 목록 소비자를 같은 기존 집중 대상에서 확인한다(752).
target_sources(netstorm_editor_file_tests PRIVATE SoloMapCatalogTests.cpp)

# T/t의 같은 메시지 생성/만료와 현재 미션 억제 getter를 기존 입력 집중 대상에서 확인한다(754).
target_sources(netstorm_selection_key_input_tests PRIVATE MessageGumpTests.cpp WarningTests.cpp)

# 전체 BaseFile 열기와 실제 TAFF/덤프 소비자를 기존 FILE 집중 대상에서 확인한다(757).
target_sources(netstorm_tests PRIVATE BaseFileOpenPolicyTests.cpp)
set_source_files_properties(BaseFileOpenPolicyTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_BASEFILE_OPEN_POLICY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/basefile-open-policy-x86.tsv\"")
target_sources(netstorm_basefile_io_tests PRIVATE BaseFileOpenPolicyTests.cpp)

# World/Storm 선택 지식 메뉴와 실제 원문 명령 이름/FIFO를 기존 스크립트 집중 대상에 포함한다(758).
target_sources(netstorm_tests PRIVATE KnowledgeWorldMenuTests.cpp)
target_sources(netstorm_script_bindings_tests PRIVATE KnowledgeWorldMenuTests.cpp KnowledgeMenuTests.cpp)
set_source_files_properties(KnowledgeWorldMenuTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_KNOWLEDGE_WORLD_MENU_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/knowledge-world-menu-x86.tsv\";NETSTORM_KNOWLEDGE_WORLD_NAMES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/knowledge-world-names-x86.tsv\"")

# 기존 script 집중 대상에서 원문 일반명령5개·355입력/48이름을 확인한다(760).
target_sources(netstorm_tests PRIVATE UtilityCommandInputTests.cpp)
target_sources(netstorm_script_bindings_tests PRIVATE UtilityCommandInputTests.cpp)
set_source_files_properties(UtilityCommandInputTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_UTILITY_COMMAND_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/utility-commands-x86.tsv\";NETSTORM_UTILITY_COMMAND_NAMES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/utility-command-names-x86.tsv\"")

# 비MP 설정명령238·이름30·메인루프priority96을 기존 script 집중 대상에서 확인한다(762).
target_sources(netstorm_tests PRIVATE ConfigurationCommandInputTests.cpp)
target_sources(netstorm_script_bindings_tests PRIVATE ConfigurationCommandInputTests.cpp)
set_source_files_properties(ConfigurationCommandInputTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CONFIGURATION_COMMAND_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/configuration-commands-x86.tsv\";NETSTORM_CONFIGURATION_NAMES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/configuration-command-names-x86.tsv\";NETSTORM_PRIORITY_LOOP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priority-loop-x86.tsv\"")

# 원문133행과 현재 객체덤프/File I/O를 기존 집중 대상에 연결한다(763).
target_sources(netstorm_tests PRIVATE BaseFileWholeReadTests.cpp)
set_source_files_properties(BaseFileWholeReadTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_BASEFILE_WHOLE_READ_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/basefile-whole-read-x86.tsv\"")
target_sources(netstorm_basefile_io_tests PRIVATE BaseFileWholeReadTests.cpp)

# 글꼴/음질과 실제 글리프 픽셀 회귀를 기존 집중 대상에만 추가한다(764).
target_sources(netstorm_tests PRIVATE PresentationCommandInputTests.cpp PresentationFontRenderCacheTests.cpp)
target_sources(netstorm_script_bindings_tests PRIVATE PresentationCommandInputTests.cpp PresentationFontRenderCacheTests.cpp ClientAudioTests.cpp)
# 보조 효과음 경로의 기존 디스크·검색·무장치 회귀를 새 실행 대상 없이 선택한다(785).
target_sources(netstorm_script_bindings_tests PRIVATE SoundDeviceTests.cpp)

# 존재조회/세 소비자 회귀를 기존 파일 집중대상에서 검사한다(765).
target_sources(netstorm_tests PRIVATE FileProbeTests.cpp)
set_source_files_properties(FileProbeTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_FILE_PROBE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/file-probe-consumers-x86.tsv\"")
target_sources(netstorm_file_tests PRIVATE FileProbeTests.cpp ClientKencloudGlobalsTests.cpp BackgroundGifClientTests.cpp GifScreenshotTests.cpp)

# 실제 CreateHelpList 부모/일반입력/이름/FIFO·현재 전용 Help 파일stream을 같은 기존 집중 대상에 포함한다(766).
target_sources(netstorm_tests PRIVATE QuickHelpListTests.cpp QuickHelpListIntegrationTests.cpp)
target_sources(netstorm_menu_session_tests PRIVATE QuickHelpListTests.cpp QuickHelpListIntegrationTests.cpp)
set_source_files_properties(QuickHelpListTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_QUICK_HELP_LIST_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/quick-help-list-x86.tsv\";NETSTORM_QUICK_HELP_LIST_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/quick-help-list-input-x86.tsv\";NETSTORM_QUICK_HELP_LIST_NAMES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/quick-help-list-names-x86.tsv\"")
set_source_files_properties(QuickHelpListIntegrationTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_QUICK_HELP_LIST_HTML_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/quick-help-list-html-x86.tsv\"")

# 새6개Help reader/창cache와기존snapshot I/O를같은기존파일집중대상에서검사한다(767).
target_sources(netstorm_tests PRIVATE QuickHelpFileReadTests.cpp)
set_property(SOURCE QuickHelpWindowTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS "NETSTORM_QUICK_HELP_FILE_READ_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/quick-help-file-read-x86.tsv\"")
target_sources(netstorm_file_tests PRIVATE QuickHelpFileReadTests.cpp QuickHelpWindowTests.cpp StartupIoTests.cpp)

# 실제 DrawWater 후단 finder/카메라/VFX와 일반 입력을 같은 기존 집중 대상에서 확인한다(768).
target_sources(netstorm_tests PRIVATE DrawWaterTests.cpp)
target_sources(netstorm_menu_session_tests PRIVATE DrawWaterTests.cpp)
set_source_files_properties(DrawWaterTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_DRAW_WATER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/draw-water-x86.tsv\";NETSTORM_DRAW_WATER_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/draw-water-input-x86.tsv\";NETSTORM_DRAW_WATER_NAMES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/draw-water-names-x86.tsv\"")

# 명시 DataManager reader와 기존 Template 소유자 회귀를 기존 집중 대상에 포함한다(769).
target_sources(netstorm_tests PRIVATE DataManagerLiveReadTests.cpp)
target_sources(netstorm_mission_entry_tests PRIVATE DataManagerLiveReadTests.cpp CampaignTemplateLoadFileTests.cpp)
set_source_files_properties(DataManagerLiveReadTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_DATAMANAGER_LIVE_READ_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/datamanager-live-read-x86.tsv\"")

# 기존60행은보존하고번호가겹치지않는본문예외4행을추가한다(769).
set_property(SOURCE DataManagerLiveReadTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS "NETSTORM_DATAMANAGER_LIVE_BODY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/datamanager-live-body-x86.tsv\"")

# 원문 CreateAt 입력/문자열과 실제 생성 후처리 부모를 기존 검사 타깃에서만 확인한다.
target_sources(netstorm_tests PRIVATE CreateAtTests.cpp CreateAtInputTests.cpp)
target_sources(netstorm_menu_session_tests PRIVATE CreateAtTests.cpp CreateAtInputTests.cpp)
# 생성 위치 시험을 쓰는 두 실행 파일에 같은 관측 자료의 경로를 알려 준다.
foreach(create_at_target IN ITEMS netstorm_tests netstorm_menu_session_tests)
    target_compile_definitions(${create_at_target} PRIVATE
        NETSTORM_CREATE_AT_PARENT_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/create-at-parent-x86.tsv"
        NETSTORM_CREATE_AT_INPUT_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/create-at-input-x86.tsv"
        NETSTORM_CREATE_AT_NAMES_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/create-at-names-x86.tsv")
endforeach()

target_sources(netstorm_tests PRIVATE ConfigLiveReadTests.cpp)
target_sources(netstorm_config_path_load_tests PRIVATE ConfigLiveReadTests.cpp MissionFortSelectionTests.cpp StartupIoTests.cpp)
set_source_files_properties(ConfigLiveReadTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CONFIG_LIVE_READ_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/config-live-read-x86.tsv\"")

# 원문직접writer/일반명령은기존실행대상에만추가한다(772).
target_sources(netstorm_tests PRIVATE AiCommandStateTests.cpp AiUtilityCommandInputTests.cpp)
target_sources(netstorm_script_bindings_tests PRIVATE AiCommandStateTests.cpp AiUtilityCommandInputTests.cpp)

# 새실행대상없이같은원문MakeAi/객체수명/입력과이름을기존집중대상에추가한다(773).
target_sources(netstorm_tests PRIVATE MakeAiTests.cpp MakeAiCommandInputTests.cpp)
target_sources(netstorm_script_bindings_tests PRIVATE MakeAiTests.cpp MakeAiCommandInputTests.cpp)

# ACP 글꼴 이름의 UTF-8 Config/VFS 경계를 창 없는 기존 집중 대상에서 검사한다(774).
target_sources(netstorm_tests PRIVATE FontFaceEncodingTests.cpp)
target_sources(netstorm_tests PRIVATE FontCacheFileTests.cpp) # 같은 원문 캐시 부모의 순차 I/O를 대조한다(788).
target_sources(netstorm_tests PRIVATE FontCacheNativeTests.cpp) # 실제 FontStore/VFS/생성 캐시 저장을 연결한다(789).
target_sources(netstorm_tests PRIVATE ReadOnlyFileMapTests.cpp) # 원문 직접 매핑 부모와 AMD64 핸들 폭을 대조한다(790).
target_sources(netstorm_tests PRIVATE NativeShapeFileTests.cpp) # 실제map/view와공유셰이프수명을확인한다(791).
target_sources(netstorm_file_tests PRIVATE NativeShapeFileTests.cpp AssetTests.cpp ShapeToBufferTests.cpp FontCacheNativeTests.cpp) # 기존값형/RLE·글꼴캐시회귀도같은backing변경을대조한다.
target_sources(netstorm_file_tests PRIVATE PresentationFontRenderCacheTests.cpp) # 셰이프소유변경이주소재사용의그림/글꼴캐시반납을깨뜨리지않는지확인한다.
target_compile_definitions(netstorm_file_tests PRIVATE NETSTORM_GRAPHICS_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/graphics-x86.tsv") # 기존AssetTests의동결픽셀경로를집중대상에서도그대로재사용한다.
target_sources(netstorm_file_tests PRIVATE ReadOnlyFileMapTests.cpp)
set_source_files_properties(ReadOnlyFileMapTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_READONLY_FILE_MAP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/readonly-file-map-x86.tsv\"")
target_sources(netstorm_script_bindings_tests PRIVATE FontCacheNativeTests.cpp)
target_sources(netstorm_script_bindings_tests PRIVATE FontCacheFileTests.cpp)
set_source_files_properties(FontCacheFileTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_FONT_CACHE_FILE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/font-cache-file-x86.tsv\"")
target_sources(netstorm_script_bindings_tests PRIVATE FontFaceEncodingTests.cpp)
set_source_files_properties(FontFaceEncodingTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_FONT_FACE_ENCODING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/font-face-encoding-win32.tsv\"")

# 원문조건부AI메뉴/직접진단writer의새고정관측을기존집중대상에잇는다(775).
target_sources(netstorm_tests PRIVATE AiDebugMenuTests.cpp)
target_sources(netstorm_script_bindings_tests PRIVATE AiDebugMenuTests.cpp)
set_source_files_properties(AiDebugMenuTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_AI_DEBUG_MENU_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/ai-debug-menu-x86.tsv\";NETSTORM_AI_DEBUG_INPUT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/ai-debug-input-x86.tsv\";NETSTORM_AI_DEBUG_NAMES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/ai-debug-names-x86.tsv\"")

# 775 원문Toggle이름의별도63행을기존names검사한개에추가한다.
set_property(SOURCE AiDebugMenuTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS "NETSTORM_AI_DEBUG_TOGGLE_NAMES_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/ai-debug-toggle-names-x86.tsv\"")
# 진단기계어/픽셀과기존경로공유소유를기존집중대상에서검사한다(776).
target_sources(netstorm_tests PRIVATE RendererDiagnosticsTests.cpp)
target_sources(netstorm_menu_session_tests PRIVATE RendererDiagnosticsTests.cpp RawPathSearchTests.cpp)
# TYPE의 명시 live FILE/키와 기존 snapshot 경계를 기존 파일 집중 대상에만 더한다(777).
target_sources(netstorm_tests PRIVATE TypeLiveFileReadTests.cpp)
target_sources(netstorm_file_tests PRIVATE TypeLiveFileReadTests.cpp)
set_source_files_properties(TypeLiveFileReadTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_TYPE_LIVE_READ_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/type-live-read-x86.tsv\"")
# 779의 새 순수 진단만 기존 대상에 등록하며 게임/MP/공중 행동 검사는 실행하지 않는다.
target_sources(netstorm_tests PRIVATE CheckingConsumersTests.cpp)
target_sources(netstorm_tests PRIVATE BridgeFallParentTests.cpp) # 현재다리낙하예약진단/Storage뷰를대조한다(793).
target_sources(netstorm_world_generation_tests PRIVATE BridgeFallParentTests.cpp ProcessTests.cpp)
set_source_files_properties(BridgeFallParentTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_BRIDGE_FALL_PARENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridge-fall-parent-x86.tsv\"")
target_compile_definitions(netstorm_world_generation_tests PRIVATE NETSTORM_PROCESS_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/process-x86.tsv") # 기존지연낙하자식회귀의동결입력을그대로재사용한다.
target_sources(netstorm_world_generation_tests PRIVATE CheckingConsumersTests.cpp)
# 779의기존전체/원시SID집중대상에추가하며신규target은만들지않는다.
target_sources(netstorm_tests PRIVATE SidRobustParentTests.cpp)
target_sources(netstorm_world_generation_tests PRIVATE SidRobustParentTests.cpp)
set_source_files_properties(SidRobustParentTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SID_ROBUST_PARENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/sid-robust-parent-x86.tsv\"")

# 783은현재checking접근점의순수진단만등록하며건설/이동/게임/MP는실행하지않는다.
target_sources(netstorm_tests PRIVATE BoardCheckingParentTests.cpp)
target_sources(netstorm_world_generation_tests PRIVATE BoardCheckingParentTests.cpp)
set_source_files_properties(BoardCheckingParentTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_BOARD_CHECKING_PARENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/board-checking-parent-x86.tsv\"")
# GIF 실제 파일의 입력0/정확길이/선행치수와 현재 backing FILE을 같은 기존 집중대상에 넣는다.
target_sources(netstorm_tests PRIVATE GifFileReadTests.cpp)
target_sources(netstorm_file_tests PRIVATE GifFileReadTests.cpp)
# 현재 팔레트 reader와 기존 clear 순서를 창 없는 같은 집중 대상에서 대조한다(786).
target_sources(netstorm_tests PRIVATE PaletteFileReadTests.cpp)
target_sources(netstorm_file_tests PRIVATE PaletteFileReadTests.cpp ScreenPaletteApplyTests.cpp)
set_source_files_properties(PaletteFileReadTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_PALETTE_FILE_READ_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/palette-file-read-x86.tsv\"")
set_source_files_properties(GifFileReadTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_GIF_FILE_READ_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gif-file-read-x86.tsv\"")
# 원문startup title의큰부모/반납과State42요청을기존집중대상에서확인한다.
target_sources(netstorm_tests PRIVATE TitleBitmapLifetimeTests.cpp)
target_sources(netstorm_file_tests PRIVATE TitleBitmapLifetimeTests.cpp)
set_source_files_properties(TitleBitmapLifetimeTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_TITLE_BITMAP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/title-bitmap-lifetime-x86.tsv\"")
# 다리 붕괴의 같은 현재 checking/진단 복귀를 기존 World 대상에서 원문과 대조한다(795).
target_sources(netstorm_world_generation_tests PRIVATE BridgeDecayTests.cpp)
target_compile_definitions(netstorm_world_generation_tests PRIVATE NETSTORM_BRIDGEDECAY_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridgedecay-x86.tsv")
set_source_files_properties(BridgeDecayTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_BRIDGE_DECAY_CHECKING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridge-decay-checking-x86.tsv\"")
# 현재 Gump 수명 진단은 기존 파일/UI 집중 대상과 전체 등록에만 추가한다(796).
target_sources(netstorm_tests PRIVATE GumpCheckingParentsTests.cpp)
target_sources(netstorm_file_tests PRIVATE GumpCheckingParentsTests.cpp GumpLifetimeTests.cpp RawButtonControlsTests.cpp)
set_source_files_properties(GumpCheckingParentsTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_GUMP_CHECKING_PARENTS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gump-checking-parents-x86.tsv\"")
# 실제 연결 전 연소 세 앞단의 현재 SID/진단만 기존 World 대상에서 대조한다(797).
target_sources(netstorm_tests PRIVATE BurningVictimParentTests.cpp)
target_sources(netstorm_world_generation_tests PRIVATE BurningVictimParentTests.cpp)
set_source_files_properties(BurningVictimParentTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_BURNING_VICTIM_PARENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/burning-victim-parent-x86.tsv\"")
# 실제 세 연소 소비자와 기존 전체 캡처/입자·연소점·경계 fixture를 같은 기존 집중 대상에서 실행한다(798).
target_sources(netstorm_file_tests PRIVATE BurningVictimParentTests.cpp BurningFrameTests.cpp BurningSourcesTests.cpp BurningSourcesCornerTests.cpp)
# 건설 현재 Form 진단과 전체 체인 원문을 기존 집중 대상에 추가한다(800).
target_sources(netstorm_tests PRIVATE RawFormLinkedTests.cpp)
target_sources(netstorm_file_tests PRIVATE RawFormLinkedTests.cpp ConstructionProcessTests.cpp)
set_source_files_properties(RawFormLinkedTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_FORM_LINKED_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/form-linked-parent-x86.tsv\"")
set_property(SOURCE ConstructionProcessTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS "NETSTORM_CONSTRUCTION_FORM_PARENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/construction-form-parent-x86.tsv\"")

# 커서 취소의 현재 checking/진단 복귀와 기존565행 전체 수명을 같은 집중 대상에서 확인한다.
target_sources(netstorm_file_tests PRIVATE CursorLifecycleTests.cpp)
set_property(SOURCE CursorLifecycleTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS "NETSTORM_CURSOR_CANCEL_CHECKING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cursor-cancel-checking-x86.tsv\"")

# 썬 바리케이드 타입 부모와 기존 전체 연결/정리 자식만 집중 재생한다(802).
target_sources(netstorm_tests PRIVATE FenceTypeParentTests.cpp)
target_sources(netstorm_file_tests PRIVATE FenceTypeParentTests.cpp FenceLifetimeTests.cpp FenceCreateTests.cpp)
set_source_files_properties(FenceTypeParentTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_FENCE_TYPE_PARENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fence-type-parent-x86.tsv\"")

# Gunanim 현재 checking 접두와 기존518개 유효 방향을 같은 집중 대상에서 대조한다(803).
target_sources(netstorm_file_tests PRIVATE GunAngleTests.cpp)
set_property(SOURCE GunAngleTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS "NETSTORM_GUN_FRAME_CHECKING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gun-frame-checking-x86.tsv\"")

# 현재 TYPE/로그/진단/표시 부모를 독립 fixture로 검증하며 실제 표시 연결은 후속이다(804).
target_sources(netstorm_tests PRIVATE SquidDisplayParentTests.cpp)
target_sources(netstorm_file_tests PRIVATE SquidDisplayParentTests.cpp)
set_source_files_properties(SquidDisplayParentTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SQUID_DISPLAY_PARENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/squid-display-parent-x86.tsv\"")

# 실제 표시/Client 진단 상세와 기존 양판본/부분 표시를 같은 제품 라이브러리에서 대조한다(805).
target_sources(netstorm_tests PRIVATE SquidDisplayLiveTests.cpp)
target_sources(netstorm_file_tests PRIVATE SquidDisplayLiveTests.cpp DisplayTests.cpp FrameDisplayTests.cpp VortexDisplayTests.cpp)
set_property(SOURCE SquidDisplayParentTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS "NETSTORM_SQUID_DISPLAY_NUMBER_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/squid-display-number-x86.tsv\"")
set_property(SOURCE DisplayTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS "NETSTORM_DISPLAY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/display-x86.tsv\"")

# 공통 부착 GT 진단과 기존 세 판본 트리/실제 버튼 수명을 함께 대조한다(806).
target_sources(netstorm_tests PRIVATE GumpAttachDiagnosticTests.cpp)
target_sources(netstorm_file_tests PRIVATE GumpAttachDiagnosticTests.cpp GumpTreeTests.cpp)
set_source_files_properties(GumpAttachDiagnosticTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_GUMP_ATTACH_DIAGNOSTIC_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gump-attach-diagnostic-x86.tsv\"")

# 자산 PostPop의 실제 서버/전투 상태 분리를 기존 전체 양판본 원문으로 대조한다(807).
target_sources(netstorm_file_tests PRIVATE AssetPostPopTests.cpp)
# Canon 반복자의 현재 진단·기존 양판본 순회를 전체 CTest 없이 집중 실행한다.
target_sources(netstorm_file_tests PRIVATE CanonTypeDecoderTests.cpp)

# 통지/종속 정리만 실행하는 집중 필터에 GunProcess fixture를 연결한다(808).
target_sources(netstorm_file_tests PRIVATE GunProcessTests.cpp)
set_property(SOURCE GunProcessTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS "NETSTORM_GUNPROCESS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gunprocess-x86.tsv\";NETSTORM_GUN_NOTIFY_CHECKING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/gun-notify-checking-x86.tsv\"")

# Canon 진단 owner가 건설·섬·Fort의 실제 소비자까지 전달되는 집중 검사다.
target_sources(netstorm_file_tests PRIVATE ConstructionOwnerAssetsTests.cpp ConstructionPlayerLifetimeTests.cpp ConstructionConfirmTests.cpp ConstructionPlaceTests.cpp ConstructionClearTests.cpp ConstructionLocalTests.cpp ConstructionRequestTests.cpp IslandBuilderTests.cpp FortWorldLoadTests.cpp PlayerGeyserBoundsTests.cpp CampaignWorldLoadTests.cpp)

# 같은 레벨 진단 어댑터와 Factory 표시 갱신을 기존 원본 슬롯 기대값으로 창 없이 대조한다.
target_sources(netstorm_file_tests PRIVATE CampaignMotionTests.cpp FactoryPostPopTests.cpp)

# 일반 내용물 부착의 진단 복귀와 Client 기한 수명만 선택 검사하며 실제 포획 재현은 제외한다.
target_sources(netstorm_file_tests PRIVATE ContentLifetimeTests.cpp)

# Graph 참조/SID0의 원문 진단과 실제 일반 영역 통지를 게임 없이 집중 대조한다.
target_sources(netstorm_tests PRIVATE GraphReferenceCheckingTests.cpp)
target_sources(netstorm_file_tests PRIVATE GraphReferenceCheckingTests.cpp PlayerPlacementAnchorTests.cpp RawGraphTests.cpp)
set_source_files_properties(GraphReferenceCheckingTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GRAPH_REFERENCE_CHECKING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/graph-reference-checking-x86.tsv\"")
target_compile_definitions(netstorm_file_tests PRIVATE ${_netstorm_menu_session_definitions}) # 기존 raw Graph/앵커 fixture 경로를 같은 값으로 재사용한다.

# 원문 sentinel/Free의 실제 현재행 진단 복귀를 창 없이 집중 대조한다.
target_sources(netstorm_tests PRIVATE GraphSentinelCheckingTests.cpp)
target_sources(netstorm_file_tests PRIVATE GraphSentinelCheckingTests.cpp)
set_source_files_properties(GraphSentinelCheckingTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GRAPH_SENTINEL_CHECKING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/graph-sentinel-checking-x86.tsv\"")

# flags8의 현재 지도 순회와 기존 정수 발자국/필터를 원문 기대값으로 비교한다.
target_sources(netstorm_tests PRIVATE SurfaceNeighborCurrentTests.cpp)
target_sources(netstorm_file_tests PRIVATE SurfaceNeighborCurrentTests.cpp NeighborTests.cpp)
set_source_files_properties(SurfaceNeighborCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SURFACE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/surface-x86.tsv\";NETSTORM_SURFACE_NEIGHBOR_CURRENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/surface-neighbor-current-x86.tsv\"")
set_property(SOURCE NeighborTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS "NETSTORM_NEIGHBOR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/neighbor-x86.tsv\"")

# 실제 Graph 부모와 현재 진단/로그 변경을 전체 원문 배열과 대조한다.
target_sources(netstorm_tests PRIVATE GraphLiveCheckingTests.cpp)
target_sources(netstorm_file_tests PRIVATE GraphLiveCheckingTests.cpp RawSurfaceWorldTests.cpp)
set_source_files_properties(GraphLiveCheckingTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GRAPH_LIVE_CHECKING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/graph-live-checking-x86.tsv\";NETSTORM_GRAPH_LIVE_FREE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/graph-live-free-callback-x86.tsv\"")
set_property(SOURCE RawGraphTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_GRAPH_LIVE_CHECKING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/graph-live-checking-x86.tsv\"") # 기존 영역 대조의 추가 부모 진단도 독립 원문 목록만 허용한다.

# Detach의 현재 분할/타이머/값 원천을 두 원문 전체 물리와 집중 대조한다.
target_sources(netstorm_tests PRIVATE GraphDetachLiveTests.cpp)
target_sources(netstorm_file_tests PRIVATE GraphDetachLiveTests.cpp)
set_source_files_properties(GraphDetachLiveTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GRAPH_DETACH_LIVE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/graph-detach-live-x86.tsv\"")

# 실제 각도 부모/CRT와 Storage 진단 뷰를 게임 없이 집중 비교한다.
target_sources(netstorm_tests PRIVATE BoardAngleCheckingTests.cpp)
target_sources(netstorm_file_tests PRIVATE BoardAngleCheckingTests.cpp ArcherAnimationTests.cpp GunTargetTests.cpp FenceTargetTests.cpp IceRicochetTests.cpp)
set_source_files_properties(BoardAngleCheckingTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BOARD_ANGLE_CHECKING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/board-angle-hardware-x86.tsv\"")

# 실제CPU 바람/난수와 장기 owner·기존 연소 프레임의 현재 바람 읽기를 집중 비교한다.
target_sources(netstorm_tests PRIVATE AmbientWindTests.cpp)
target_sources(netstorm_file_tests PRIVATE AmbientWindTests.cpp)
set_source_files_properties(AmbientWindTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_AMBIENT_WIND_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/ambient-wind-hardware-x86.tsv\"")

# 주변음 CPU1272행과 실제 Client/State 공유 기한을 대조한다.
target_sources(netstorm_tests PRIVATE AmbientSoundTests.cpp)
target_sources(netstorm_file_tests PRIVATE AmbientSoundTests.cpp ExistingEditorAfterCheckpointTests.cpp ClientAudioTests.cpp)
set_source_files_properties(AmbientSoundTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_AMBIENT_SOUND_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/ambient-sound-hardware-x86.tsv\"")

# 실제CPU 시간/임시서식과 현재 Client 옵션/수명을 같은 집중 대상에 연결한다.
target_sources(netstorm_tests PRIVATE MonitorTimeTests.cpp)
target_sources(netstorm_file_tests PRIVATE MonitorTimeTests.cpp)
set_source_files_properties(MonitorTimeTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MONITOR_TIME_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/monitor-time-hardware-x86.tsv\";NETSTORM_TEMPORARY_CHAT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/temporary-chat-format-hardware-x86.tsv\"")

# checking 미도달을 실제CPU 프레임/현재 Client Kernel·시각·Form 수명까지 대조한다.
target_sources(netstorm_tests PRIVATE PaletteFrameCheckingTests.cpp)
target_sources(netstorm_file_tests PRIVATE PaletteFrameCheckingTests.cpp PaletteFlashTests.cpp ThunderProcessTests.cpp)
set_source_files_properties(PaletteFrameCheckingTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PALETTE_FRAME_CHECKING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/palette-frame-hardware-x86.tsv\"")

# 연소 갱신 CPU1100행과 실제 Client/Session의 현재 checking·회복 수명을 집중 비교한다.
target_sources(netstorm_tests PRIVATE DamageableBurningCheckingTests.cpp DamageableBurningSessionTests.cpp)
target_sources(netstorm_file_tests PRIVATE DamageableBurningCheckingTests.cpp DamageableBurningSessionTests.cpp DamageableHitTests.cpp)
set_source_files_properties(DamageableBurningCheckingTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DAMAGEABLE_BURNING_CHECKING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/damageable-burning-checking-hardware-x86.tsv\"")

# 마나 등록 CPU1084행과 현재 Client/World/Session의 실제 공급원 소비자를 대조한다.
target_sources(netstorm_tests PRIVATE ManaRegistrationTests.cpp)
target_sources(netstorm_file_tests PRIVATE ManaRegistrationTests.cpp PostPopTests.cpp)
set_source_files_properties(ManaRegistrationTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MANA_REGISTRATION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/mana-registration-hardware-x86.tsv\"")

# 실제 제단 부모의 CPU1596행/현재 Client와 선택 경계만 검사한다. 포획/희생 본체는 실행하지 않는다.
target_sources(netstorm_tests PRIVATE AltarReleaseParentTests.cpp)
target_sources(netstorm_file_tests PRIVATE AltarReleaseParentTests.cpp)
set_source_files_properties(AltarReleaseParentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_ALTAR_RELEASE_PARENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/altar-release-parent-hardware-x86.tsv\"")

# 숫자 송금 확인의 비멀티 AI/미선택 CPU432행과 현재 Client 권한/진단을 대조한다.
target_sources(netstorm_tests PRIVATE MoneyConfirmCheckingTests.cpp)
target_sources(netstorm_file_tests PRIVATE MoneyConfirmCheckingTests.cpp)
set_source_files_properties(MoneyConfirmCheckingTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_MONEY_CONFIRM_CHECKING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/money-confirm-hardware-x86.tsv\"")

# 공통 Halt CPU2288행과 실제 Client/Host 삭제·기존 경로/재지정의 수명을 대조한다.
target_sources(netstorm_tests PRIVATE PathHaltCheckingTests.cpp)
target_sources(netstorm_file_tests PRIVATE PathHaltCheckingTests.cpp RawPathRuntimeTests.cpp PathRetargetTests.cpp)
set_source_files_properties(PathHaltCheckingTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PATH_HALT_CHECKING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/path-halt-parent-hardware-x86.tsv\"")

# 공통 도착의 독립CPU 관측과 실제 Host 수명을 함께 빌드한다.
target_sources(netstorm_tests PRIVATE PathArrivalCheckingTests.cpp)
target_sources(netstorm_file_tests PRIVATE PathArrivalCheckingTests.cpp)
set_source_files_properties(PathArrivalCheckingTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_PATH_ARRIVAL_CHECKING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/path-arrival-parent-hardware-x86.tsv\"")

# 원문 Unpop 부모/실제 Client World와 기존 동결 공간 fixture를 집중 검사한다.
target_sources(netstorm_tests PRIVATE SquidUnpopCheckingTests.cpp)
target_sources(netstorm_file_tests PRIVATE SquidUnpopCheckingTests.cpp UnpopTests.cpp)
set_source_files_properties(SquidUnpopCheckingTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SQUID_UNPOP_CHECKING_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/squid-unpop-parent-hardware-x86.tsv\"")
set_property(SOURCE UnpopTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_UNPOP_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/unpop-x86.tsv\""
    "NETSTORM_UNPOP_VTABLE_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/unpop-vtables.tsv\"")

# 공통 contained 해제의 명시 링크/진단/UI 큐 계약을 검사한다. 게임과 통신은 실행하지 않는다.
target_sources(netstorm_tests PRIVATE SquidContainedUnpopTests.cpp)
target_sources(netstorm_file_tests PRIVATE SquidContainedUnpopTests.cpp)

# Take 호출자 변경을 기존 생성/파생 생성자 원문 fixture와 같은 집중 대상에서 회귀한다.
target_sources(netstorm_file_tests PRIVATE CreationTests.cpp)
set_property(SOURCE CreationTests.cpp APPEND PROPERTY COMPILE_DEFINITIONS
    "NETSTORM_CREATION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/creation-x86.tsv\""
    "NETSTORM_DERIVED_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/derived-x86.tsv\""
    "NETSTORM_CONSTRUCTOR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructors-x86.tsv\"")

# 가상80의 현재 슬롯/TYPE 읽기 정의역은 효과를 실행하지 않는 전용 검사로 검증한다.
target_sources(netstorm_tests PRIVATE CurrentCountGetterTests.cpp)
target_sources(netstorm_menu_session_tests PRIVATE CurrentCountGetterTests.cpp)

# 다이스 checking의 읽기/실패 경계만 선택 실행하고 기존 의식 fixture 장치 연결도 같은 빌드에서 확인한다.
target_sources(netstorm_tests PRIVATE DaisCheckingParentsTests.cpp)
target_sources(netstorm_menu_session_tests PRIVATE DaisCheckingParentsTests.cpp TempleRitualTests.cpp DaisRegularTests.cpp AltarSacrificeTests.cpp)

# Take의 진단 복귀/상세 소유자와 기존 생성 fixture는 창·게임·통신 없이 같은 집중 대상에서 검사한다.
target_sources(netstorm_tests PRIVATE FactoryTakeDiagnosticsTests.cpp)
target_sources(netstorm_file_tests PRIVATE FactoryTakeDiagnosticsTests.cpp)

# 공통 Pop의 현재 부모와 기존 공간·후처리·프레임 원문 기대값을 게임 없이 집중 대조한다(842).
target_sources(netstorm_tests PRIVATE SquidPopParentTests.cpp SquidActivateTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE SquidPopParentTests.cpp SquidActivateTests.cpp BuildingSpaceTests.cpp PostPopTests.cpp FrameDisplayTests.cpp SetFrameTests.cpp)
target_compile_definitions(netstorm_pop_context_tests PRIVATE ${_netstorm_menu_session_definitions})

# SHP의 실제 진단/현재 TYPE와 기존 비멀티 Graph/이웃 원문 fixture를 집중 대조한다(844).
target_sources(netstorm_tests PRIVATE RiftShapeAccessTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE RiftShapeAccessTests.cpp RawGraphTests.cpp GraphLiveCheckingTests.cpp GraphDetachLiveTests.cpp NeighborTests.cpp SquidDisplayParentTests.cpp)

# 현재공통후처리/마우스재검사는비멀티명시입력과실제Session으로대조한다(845).
target_sources(netstorm_tests PRIVATE PostPopCurrentTests.cpp MouseSelectionRecheckTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE PostPopCurrentTests.cpp MouseSelectionRecheckTests.cpp)

# 두공유부모의현재TYPE/로딩/부분효과와기존세판본7344행을함께집중대조한다(846).
target_sources(netstorm_tests PRIVATE CarrierParentCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE CarrierParentCurrentTests.cpp CarrierPostPopTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE FactoryPostPopTests.cpp) # 일반 Factory만 선택 실행하며 기존 혼합 아웃포스트 검사는 실행하지 않는다.
target_sources(netstorm_pop_context_tests PRIVATE AssetPostPopTests.cpp) # 거주 구역/간헐천과 기존 비공중·비멀티 몸체만 선택 실행한다.
target_compile_definitions(netstorm_pop_context_tests PRIVATE NETSTORM_CARRIERPOSTPOP_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/carrierpostpop-x86.tsv")
set_source_files_properties(BuildingNotifyCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_BRIDGE_NOTIFY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridge-notify-x86.tsv\"") # 새 두 PE 정밀 몸체의 독립 입력/관측이다.
target_sources(netstorm_tests PRIVATE BuildingNotifyCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE BuildingNotifyCurrentTests.cpp)

# 실제 비공중 후처리의 기존 원문 자료와 썬 바리케이드 현재 물리 쓰기를 집중 대조한다(853).
target_sources(netstorm_pop_context_tests PRIVATE FencePostPopTests.cpp NuggetPostPopTests.cpp)

# 다리/보호막 접두의 선택 장치와 기존 비공중 원문 접두만 집중 선택한다(856).
target_sources(netstorm_pop_context_tests PRIVATE ForcefieldLifecycleTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE BuriedPostPopTests.cpp RunePostPopTests.cpp) # buried/Rune의 현재 접두와 기존 원문 재생만 선택 실행한다.
target_sources(netstorm_pop_context_tests PRIVATE PlayerWorldTests.cpp) # Player 현재 부모와 기존 양판본 원문/실제 Host만 선택 실행한다.
target_sources(netstorm_pop_context_tests PRIVATE DudeSpawnTests.cpp) # Dude 현재 부모/생성과 기존 양판본 원문만 선택 실행한다.
target_sources(netstorm_pop_context_tests PRIVATE FieryTailLifetimeTests.cpp ConstructionArrivalTests.cpp) # Teleport 현재 TYPE와 기존 생성자/도착 원문만 선택 실행한다.

# 섬/표면의 현재 접두와 기존 세 판본의 받침 원문만 게임 없이 집중 대조한다(861).
target_sources(netstorm_tests PRIVATE IslandCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE IslandCurrentTests.cpp IslandPostPopTests.cpp BridgeConnectTests.cpp)

# 사제 postPop의 현재 물리/signed 목록/현재 사제 TYPE·도달 장치와 기존 세 판본 접두/후반 원문만 게임 없이 집중 대조한다(862).
target_sources(netstorm_tests PRIVATE PriestPostPopCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE PriestPostPopCurrentTests.cpp PriestPostPopTests.cpp PriestPostPopTailTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE PriestPopTests.cpp PriestPathArrivalHostTests.cpp PathCleanupTests.cpp StateSidListsTests.cpp PriestLookupTests.cpp PriestPreDestroyTests.cpp PriestRegenTests.cpp) # 같은 사제 접두/후반을 쓰는 기존 Pop·경로·정리·회복 소비자 회귀만 선택 실행한다.
# 현재 TYPE 표 공유와 기존 HP/보상 원문 재생만 선택한다. 실제 포획/희생이나 게임 틱은 실행하지 않는다(단위863).
target_sources(netstorm_pop_context_tests PRIVATE RewardCurrentTypesTests.cpp RewardTests.cpp PriestStateTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE ForcefieldRegularCurrentTests.cpp) # 보호막 현재 Regular의 선택 장치와 진단 복귀만 검사한다(단위864).
target_sources(netstorm_pop_context_tests PRIVATE LoadedCostTableTests.cpp) # PATCH 별도 정수 비용 캐시와 현재 TYPE를 구별한다(단위865).
target_sources(netstorm_tests PRIVATE MissileCheckingTests.cpp)
target_sources(netstorm_tests PRIVATE RewardTypeNumberTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE RewardTypeNumberTests.cpp DamageablePostDestroyTests.cpp DamageablePostDestroyHostTests.cpp) # 현재 보상/삭제 TYPE 번호와 기존 비멀티 수치·수명만 선택 실행한다(단위869).
target_sources(netstorm_pop_context_tests PRIVATE GeyserMinedTests.cpp ContentLifetimeTests.cpp ConstructionPlaceTests.cpp PathRetargetTests.cpp) # 현재 너겟 번호의 공통 단가/비용과 기존 비멀티 부품만 선택하며 패킷/통신/의식 효과 검사는 실행하지 않는다(단위871).
target_sources(netstorm_pop_context_tests PRIVATE InventoryAboutMenuTests.cpp NuggetRegularTests.cpp) # 생산 정보 현재 번호와 너겟 실제 VT·기존 독립 수치만 선택한다(단위872).
target_sources(netstorm_pop_context_tests PRIVATE MissileCheckingTests.cpp MissileTests.cpp ArcherMissileTests.cpp CrossbowMissileTests.cpp ThunderMissileTests.cpp IceMissileInitialTests.cpp) # 비멀티 투사체의 현재 진단/Host와 기존 수치 원문만 선택 실행한다(단위867).
target_compile_definitions(netstorm_pop_context_tests PRIVATE
    NETSTORM_REWARD_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/reward-x86.tsv"
    NETSTORM_PRIESTSTATE_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/prieststate-x86.tsv")

target_sources(netstorm_pop_context_tests PRIVATE DaisLifecycleTests.cpp) # 다이스의 기존 독립 수명 접두/Player 기록만 대조하며 실제 희생/포획 몸체는 실행하지 않는다(단위873).
target_sources(netstorm_tests PRIVATE EvilRayLifetimeTests.cpp) # 원문 EvilRay의 생성/색/Stop만 격리 대조한다(880).
target_sources(netstorm_pop_context_tests PRIVATE EvilRayLifetimeTests.cpp) # 게임/공중3종/MP 전용 실행 없이 같은 제품 몸체를 검사한다(880).
target_sources(netstorm_tests PRIVATE EvilRayFrameTests.cpp) # 실제 PE 프레임/그리기 요청과 현재 진단 복귀를 격리 대조한다(881).
target_sources(netstorm_pop_context_tests PRIVATE EvilRayFrameTests.cpp) # 같은 제품 몸체의 입력/출력만 검사하고 실제 게임/Host/MP를 구동하지 않는다(881).
target_sources(netstorm_tests PRIVATE VFXEllipseTests.cpp) # 원문 타원270개 전체 화면의 독립 입력을 대조한다(882).
target_sources(netstorm_pop_context_tests PRIVATE VFXEllipseTests.cpp) # 게임/창 없이 실제 타원/퇴화 선 래스터만 실행한다(882).
target_sources(netstorm_tests PRIVATE FormConstructorTests.cpp) # 양판본 네 원문 cdecl 생성자의 단일DWORD 저장을 대조한다(884).
target_sources(netstorm_pop_context_tests PRIVATE FormConstructorTests.cpp) # 게임/할당/MP 없이 지정 물리 슬롯만 검사한다(884).

target_sources(netstorm_tests PRIVATE PathConstructorTests.cpp) # 원문 경로 cdecl32행과 실제 Session의 부착 없는 생성을 대조한다(885).
target_sources(netstorm_pop_context_tests PRIVATE PathConstructorTests.cpp) # 게임/경로 프레임/MP 없이 같은 생성 부품만 검사한다(885).

target_sources(netstorm_tests PRIVATE BombTimerConstructorTests.cpp) # 실제 기본 생성자12행과 기한0/미작성flags를 대조한다(886).
target_sources(netstorm_pop_context_tests PRIVATE BombTimerConstructorTests.cpp BombEffectTimerTests.cpp) # 비멀티 순수 생성과 기존 수치Frame만 실행하고 수신/송신은 검사하지 않는다(886).

target_sources(netstorm_pop_context_tests PRIVATE CursorManaTests.cpp CursorRangeTests.cpp) # 기존 비멀티 표시의642/593 원문 몸체만 선택 실행한다(887).

target_sources(netstorm_tests PRIVATE AssetConstructorCurrentTests.cpp) # 공중3종/Outpost를 제외한 물리 생성1036행과 진단 수명을 대조한다(888).
target_sources(netstorm_pop_context_tests PRIVATE AssetConstructorCurrentTests.cpp) # 게임/의식/MP 없이 같은 생성 원문/전체 슬롯만 실행한다(888).

target_sources(netstorm_tests PRIVATE PopWorldBoundsTests.cpp) # 원문260개 현재크기/NaN/float저장을 대조한다(889).
target_sources(netstorm_pop_context_tests PRIVATE PopWorldBoundsTests.cpp) # 게임/공중3종/MP 없이 좌표 검사와 같은 Pop 부모만 실행한다(889).

# 주문 효과 접두와 예약187 주소만 대조하며 실제 시전/포획/MP는 실행하지 않는다(단위890).
target_sources(netstorm_tests PRIVATE BombPostPopTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE BombPostPopTests.cpp)

# 공통 Regular 현재 TYPE/실제 finder와 공유 생성 접두만 검사한다(단위891).
target_sources(netstorm_tests PRIVATE RegularCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE RegularCurrentTests.cpp)

# 공유 지형의 시드/흩뿌리기와 기존 일반 지형만 검사한다. MP root/세션/패킷은 실행하지 않는다(892).
target_sources(netstorm_tests PRIVATE TerrainSeedTests.cpp)
set_source_files_properties(TerrainSeedTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_TERRAINSEED_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/terrain-seed-x86.tsv\"")
add_executable(netstorm_terrain_seed_tests FocusedTestMain.cpp TerrainSeedTests.cpp TerrainGrowthTests.cpp TerrainArchHelpersTests.cpp TerrainContextTests.cpp NormalTerrainWorldBindingTests.cpp FortWorldLoadBindingTests.cpp)
target_link_libraries(netstorm_terrain_seed_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_terrain_seed_tests)

# 기존 getter/선택·9기록·장기owner 검사만 실행한다. 새 복원/MP/패킷/통신 전용 검사는 추가하지 않는다(895).
add_executable(netstorm_core_data_tests FocusedTestMain.cpp PlayerCoreDataTests.cpp PlayerCoreRecordsTests.cpp ClientCoreRecordsStorageTests.cpp)
target_link_libraries(netstorm_core_data_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_core_data_tests)

# 공통 생성 후처리의 진단 복귀와 기존 양판본 생성 fixture만 검사한다(896).
target_sources(netstorm_tests PRIVATE FactoryPostCreateTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE FactoryPostCreateTests.cpp CreationTests.cpp)

# 간헐천 실제 부분표시/공간 재등록과 기존 일반·신전 표시만 실행한다(897).
target_sources(netstorm_tests PRIVATE GeyserPartialDisplayTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE GeyserPartialDisplayTests.cpp VortexDisplayTests.cpp DisplayTests.cpp)
set_source_files_properties(GeyserPartialDisplayTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_GEYSER_PARTIAL_DISPLAY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/geyser-partial-display-x86.tsv\"")

# 동결 지원표와 새 간헐천 override의 관계를 같은 집중 대상에서 확인한다(897).
target_sources(netstorm_pop_context_tests PRIVATE UnpopTests.cpp)

# TYPE HP 숫자/현재 공장과 기존 이동 종류 선택만 검사한다. 실제 게임/의식/MP는 실행하지 않는다(898).
target_sources(netstorm_tests PRIVATE RiftHitPointCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE RiftHitPointCurrentTests.cpp RawPathStartTests.cpp)
set_source_files_properties(RiftHitPointCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_RIFT_HIT_POINT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/rifttype-hit-points-x86.tsv\"")

# 생성 부모의 두 판본 원문과 실제 공장/현재 생성자를 집중 검사한다(899).
target_sources(netstorm_tests PRIVATE SquidCreationParentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE SquidCreationParentTests.cpp ObjectConversionTests.cpp)
set_source_files_properties(SquidCreationParentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SQUID_CREATION_PARENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/squid-creation-parent-x86.tsv\"")

# 보상 HP의 현재 진단 복귀를 기존 독립 getter 관측에 연결한다(900).
target_sources(netstorm_tests PRIVATE RewardHitPointDiagnosticsTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE RewardHitPointDiagnosticsTests.cpp)
set_source_files_properties(RewardHitPointDiagnosticsTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_REWARD_HP_DIAGNOSTIC_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/rifttype-hit-points-x86.tsv\"")

# 원문 HP 막대 부모와 기존 전체 SpriteDraw 관측을 같은 집중 대상에서 검사한다(901).
target_sources(netstorm_tests PRIVATE SpriteHitPointBarTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE SpriteHitPointBarTests.cpp SpriteDrawTests.cpp)
set_source_files_properties(SpriteHitPointBarTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SPRITE_HP_BAR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/sprite-hit-point-bar-x86.tsv\"")

# 연소점 목표/현재 HP 진단과 기존 전체 선택·제거 관측을 집중 대조한다(902).
target_sources(netstorm_tests PRIVATE BurningSourceCountCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE BurningSourceCountCurrentTests.cpp BurningSourcesTests.cpp BurningSourcesCornerTests.cpp BurningVictimParentTests.cpp)
set_source_files_properties(BurningSourceCountCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_BURNING_SOURCE_COUNT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/burning-source-count-current-x86.tsv\"")

# 회복의 현재 TYPE/읽기 순서와 초기 UI HP reader를 원문·기존소비자에 대조한다(903).
target_sources(netstorm_tests PRIVATE PriestRegenHitPointCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE PriestRegenHitPointCurrentTests.cpp QuickHelpHtmlTests.cpp QuickHelpRequestTests.cpp)
set_source_files_properties(PriestRegenHitPointCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_REGEN_HP_CURRENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priest-regen-hit-points-current-x86.tsv\";NETSTORM_UI_HP_CURRENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/rifttype-hit-points-x86.tsv\"")

# 두 판본 공통 초기화의 현재 진단/HP를 대조하며 수신/MP 검사는 실행하지 않는다(904).
target_sources(netstorm_tests PRIVATE FactoryInitializationCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE FactoryInitializationCurrentTests.cpp FactoryTakeDiagnosticsTests.cpp)
set_source_files_properties(FactoryInitializationCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FACTORY_INITIALIZATION_CURRENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/factory-initialization-current-x86.tsv\"")

# 순수 공통 Take 부모/실제 CD 진단을 대조하며 새 수신·패킷·MP 검사는 실행하지 않는다(905).
target_sources(netstorm_tests PRIVATE SquidTakeParentCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE SquidTakeParentCurrentTests.cpp)
set_source_files_properties(SquidTakeParentCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_SQUID_TAKE_CURRENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/squid-take-parent-current-x86.tsv\"")

# Form 전용 실제 Create/현재 번호를 검사하고 독립 입력에 원문 생성자 메타데이터를 제공한다(906).
target_sources(netstorm_tests PRIVATE FormCreationCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE FormCreationCurrentTests.cpp FormLifecycleTests.cpp FormTakeTests.cpp ReturnPieceTests.cpp SessionCursorReturnOptionsTests.cpp ConstructionRequestTests.cpp CursorDropTests.cpp AiBrainInitialUpdateTests.cpp DaisRitualConsumerTests.cpp PlayerTechnologyTests.cpp)
# 추가로 링크한 Dais/AI 파일은 컴파일만 확인하며 새 의식/공중/MP 전용 검사는 실행하지 않는다.

# 모든 ProcessForm 경로에 같은 현재 Create/Take를 연결하고 관련 입력 메타데이터를 컴파일한다(907).
target_sources(netstorm_tests PRIVATE ProcessCreationCurrentTests.cpp)
target_sources(netstorm_tests PRIVATE FormUnpopCurrentTests.cpp)
target_sources(netstorm_tests PRIVATE CdUnpopCurrentTests.cpp)
target_sources(netstorm_tests PRIVATE DependCreateCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE DependCreateCurrentTests.cpp ContentLifetimeTests.cpp GraphFormsTests.cpp)
set_source_files_properties(DependCreateCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_DEPEND_CREATE_CURRENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/depend-create-parent-current-x86.tsv\"")
target_sources(netstorm_pop_context_tests PRIVATE CdUnpopCurrentTests.cpp)
set_source_files_properties(CdUnpopCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_CD_UNPOP_CURRENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/cd-squid-unpop-current-hardware-x86.tsv\"")
target_sources(netstorm_pop_context_tests PRIVATE FormUnpopCurrentTests.cpp SquidContainedUnpopTests.cpp)
set_source_files_properties(FormUnpopCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    "NETSTORM_FORM_UNPOP_CURRENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/form-unpop-current-x86.tsv\"")
target_sources(netstorm_pop_context_tests PRIVATE ProcessCreationCurrentTests.cpp AltarSacrificeTests.cpp AmbientWindTests.cpp ArcherAnimationTests.cpp AssetRegularTests.cpp BoardAngleCheckingTests.cpp BridgeEventTests.cpp BridgeFallParentTests.cpp CampaignLifetimeTests.cpp CampaignTargetTests.cpp CannonFireTests.cpp CarrierCheckTests.cpp ConstructionBuilderTests.cpp ConstructionDataTests.cpp ConstructionProcessTests.cpp ConstructionTimeTests.cpp ContainedLookupTests.cpp ContentPreviewProcessTests.cpp DaisBridgeTests.cpp DaisProgressTests.cpp DaisRegularTests.cpp DissolveVisualSystemTests.cpp DudeFootprintTests.cpp DudeNoticeTests.cpp DudeTaskTests.cpp FactoryUpgradeTests.cpp FenceRegularTests.cpp FieryTailVisualSystemTests.cpp FortMoneyLoadTests.cpp FrameAdvanceTests.cpp GunAnimationTests.cpp GunImpactTests.cpp GunProcessTests.cpp IceCannonFireTests.cpp IslandLifecycleTests.cpp LightningScreenTests.cpp LightningVisualSystemTests.cpp ManaRegistrationTests.cpp PriestDamageTests.cpp PriestFallTests.cpp PriestRitualActionsTests.cpp ProcessFormTests.cpp ProcessHostStorageTests.cpp ProcessRetakeTests.cpp ProcessTests.cpp ProcessTransmitTests.cpp RawPathDataTests.cpp RawPathRuntimeTests.cpp RawPathSearchTests.cpp RawPriestWorldBindingsTests.cpp RawSurfaceWorldTests.cpp SmokeVisualSystemTests.cpp SoundPlayTests.cpp SoundProcessTests.cpp SquidDisplayLiveTests.cpp SquidUnpopCheckingTests.cpp SurfaceLifecycleTests.cpp TempleRitualTests.cpp TerrainWorldBindingTests.cpp)
# 새 의식/공중/패킷/송신/MP 검사는 실행하지 않으며 해당 파일은 입력 보충의 컴파일만 확인한다.

# 공통 부착 원문 부모와 현재 실제 소비자만 선택 실행한다(911).
target_sources(netstorm_tests PRIVATE FormAttachCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE FormAttachCurrentTests.cpp)
set_source_files_properties(FormAttachCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    NETSTORM_FORM_ATTACH_CURRENT_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/form-attach-current-x86.tsv")

# 공통 Pop 부모와 실제 비멀티 수명/깊이만 선택 실행한다(912).
target_sources(netstorm_tests PRIVATE FormPopCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE FormPopCurrentTests.cpp)
set_source_files_properties(FormPopCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    NETSTORM_FORM_POP_CURRENT_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/form-pop-current-x86.tsv")

# 객체 메뉴 삭제가 사용하는 원문 선택/별도 Clear 부모의 기존 관측을 함께 선택 실행한다(913).
target_sources(netstorm_menu_session_tests PRIVATE UserSelectionTests.cpp)

# 생산 하위 메뉴의 실제 UI와 같은 원문 작성/문자열 fixture를 선택 실행한다(915).
target_sources(netstorm_menu_session_tests PRIVATE FactoryMenuTests.cpp)

# 손상 회수의 현재 모드 연결을 기존 세 판본 보상 fixture와 함께 선택 실행한다(916).
target_sources(netstorm_menu_session_tests PRIVATE RewardTests.cpp)
target_sources(netstorm_menu_session_tests PRIVATE ObjectMenuInfoTests.cpp) # 제단 제목/상태 안내의 기존 원문 기대를 같은 집중 대상에서 확인한다(916).
target_sources(netstorm_menu_session_tests PRIVATE ObjectCommandTests.cpp) # Destroy 명령의 기존 원문 분배를 실제 전송 없이 대조한다(916).

# 전체 운반체의 실제 커서/운반물 메뉴를 기존 원문 강조·작성 fixture와 함께 선택 실행한다(917).
target_sources(netstorm_menu_session_tests PRIVATE CarrierInputTests.cpp CarrierMenuTests.cpp)

# 5차 사용자 홈 저장 정책(설정/체크포인트/전체화면 표식)을 임시 폴더에서 집중 확인한다(932).
target_sources(netstorm_tests PRIVATE UserDataRootTests.cpp)
add_executable(netstorm_user_data_root_tests FocusedTestMain.cpp UserDataRootTests.cpp)
target_link_libraries(netstorm_user_data_root_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_user_data_root_tests)

# 맵 목록 한도(무제한)와 50행 스크롤 창(934)이 기존 원문 목록 fixture·메뉴 분할 검사를 깨뜨리지 않는지 집중 확인한다.
add_executable(netstorm_solo_map_list_tests FocusedTestMain.cpp SoloMapListTests.cpp TellMapMenusTests.cpp)
target_link_libraries(netstorm_solo_map_list_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_solo_map_list_tests)

# 4차 로컬 MCP 부품(JSON, zlib/PNG)을 게임 없이 집중 확인한다(935).
target_sources(netstorm_tests PRIVATE McpPartsTests.cpp)
add_executable(netstorm_mcp_parts_tests FocusedTestMain.cpp McpPartsTests.cpp)
target_link_libraries(netstorm_mcp_parts_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_mcp_parts_tests)

# 4차 와이드 해상도 선택 목록(최대 1920x1080)의 계약을 게임 없이 확인한다(937).
target_sources(netstorm_tests PRIVATE ScreenResolutionTests.cpp)
add_executable(netstorm_screen_resolution_tests FocusedTestMain.cpp ScreenResolutionTests.cpp)
target_link_libraries(netstorm_screen_resolution_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_screen_resolution_tests)

# 6차 한국어: 한글 확장 시퀀스 부호화의 계약을 게임 없이 확인한다(938).
target_sources(netstorm_tests PRIVATE KoreanTextTests.cpp)
add_executable(netstorm_korean_text_tests FocusedTestMain.cpp KoreanTextTests.cpp)
target_sources(netstorm_korean_text_tests PRIVATE EmbeddedBitmapFontTests.cpp) # 갈무리11 원형 픽셀·두 굵기·정수 배율·손상 거부를 같은 제품 라이브러리로 검사한다.
target_sources(netstorm_tests PRIVATE EmbeddedBitmapFontTests.cpp) # 전체 검사에서도 같은 글꼴 회귀를 유지한다.
target_link_libraries(netstorm_korean_text_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_korean_text_tests)

# 7차 FSR 1.0: EASU/RCAS 상수 계산의 계약을 게임/GPU 없이 확인한다(939).
target_sources(netstorm_tests PRIVATE FsrConstantsTests.cpp GpuPresenterTests.cpp)
add_executable(netstorm_fsr_tests FocusedTestMain.cpp FsrConstantsTests.cpp GpuPresenterTests.cpp)
# 16차 FSR 3.1의 입력·지터·옵션과 실제 확대·복구를 같은 실행 파일에서 확인한다. (2026-12-31 CP1607)
target_sources(netstorm_tests PRIVATE TemporalUpscaleTests.cpp)
target_sources(netstorm_fsr_tests PRIVATE TemporalUpscaleTests.cpp)
target_link_libraries(netstorm_fsr_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_fsr_tests)

# 많은 실제 Session 검사/람다를 묶는 이 번역 단위만 MSVC COFF 섹션 한도를 확장한다(944).
if(MSVC)
    set_property(SOURCE CampaignSessionTests.cpp APPEND PROPERTY COMPILE_OPTIONS /bigobj)
endif()

# 실제 Fort 사제 부모의 독립 PE13행과 선택 실패만 기존 집중 대상에 추가한다.
target_sources(netstorm_guide_fort_request_tests PRIVATE FortPriestPreparationTests.cpp)
set_source_files_properties(FortPriestPreparationTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_FORT_PRIEST_PREPARATION_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/fort-priest-preparation-x86.tsv\"")

# missionPost1의 기존 양판본65행도 같은 집중 대상에서 회귀 대조한다.
target_sources(netstorm_guide_fort_request_tests PRIVATE CampaignWorldLoadTests.cpp)

# 실제 Native 조기 ret와 호스트 Tick의 새 예약/취소/실패 수명을 함께 대조한다.
target_sources(netstorm_mission_entry_tests PRIVATE StatePollActionTests.cpp)

# 비멀티 양수 LeaveBattle 부모의 독립22행과 기존 확인 관문을 같은 집중 대상에서 대조한다.
target_sources(netstorm_tests PRIVATE BattleLeaveReasonTests.cpp)
target_sources(netstorm_mission_entry_tests PRIVATE BattleLeaveReasonTests.cpp RetreatConfirmationTests.cpp)
set_source_files_properties(BattleLeaveReasonTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_BATTLE_LEAVE_REASON_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/battle-leave-reason-x86.tsv\"")

# 정렬 Content 부모의 실제 링크/Pop 부분 효과만 선택 실행하며 전투/포획/통신은 실행하지 않는다.
target_sources(netstorm_tests PRIVATE ContentAttachCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE ContentAttachCurrentTests.cpp)

# 서버0 Process 진단 복귀만 대조하며 신규 직렬화/MP/패킷 검사는 실행하지 않는다(959).
target_sources(netstorm_tests PRIVATE ProcessAttachCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE ProcessAttachCurrentTests.cpp)

# 신규 로컬 BaseProcess 부모의 진단/생성 부분 상태만 대조하며 새 수신/MP 검사는 실행하지 않는다(960).
target_sources(netstorm_tests PRIVATE BaseProcessAttachCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE BaseProcessAttachCurrentTests.cpp)

# 공통 Owner의 현재 값/진단과 기존 비challenge 입력만 선택 실행한다(961).
target_sources(netstorm_tests PRIVATE OwnerCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE OwnerCurrentTests.cpp OwnerTests.cpp)
target_compile_definitions(netstorm_pop_context_tests PRIVATE NETSTORM_OWNER_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/owner-x86.tsv")
set_source_files_properties(OwnerCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    NETSTORM_OWNER_CURRENT_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/owner-current-local-x86.tsv")
set_source_files_properties(BaseProcessAttachCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    NETSTORM_BASEPROCESS_ATTACH_CURRENT_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/baseprocess-attach-current-local-x86.tsv")
set_source_files_properties(ProcessAttachCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    NETSTORM_PROCESS_ATTACH_CURRENT_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/process-attach-current-local-x86.tsv")
set_source_files_properties(ContentAttachCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_CONTENT_ATTACH_CURRENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/content-attach-current-x86.tsv\"") # 최초 원문41행만 기대값으로 사용한다.

# 파생 Owner의 실제 PE128행과 현재 생산 장부/생성자 수명을 같은 집중 대상에서 대조한다(962).
target_sources(netstorm_tests PRIVATE AssetOwnerCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE AssetOwnerCurrentTests.cpp)
set_source_files_properties(AssetOwnerCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    NETSTORM_ASSET_OWNER_CURRENT_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/asset-owner-current-local-x86.tsv")

# 사제 Owner 현재 진단/부분 효과와 기존 로컬 원문을 별도 집중 대상으로 대조한다(963).
target_sources(netstorm_tests PRIVATE PriestOwnerCurrentTests.cpp)
add_executable(netstorm_priest_owner_current_tests FocusedTestMain.cpp PriestOwnerCurrentTests.cpp PriestOwnerTests.cpp AssetOwnerCurrentTests.cpp)
target_link_libraries(netstorm_priest_owner_current_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_priest_owner_current_tests)
target_compile_definitions(netstorm_priest_owner_current_tests PRIVATE NETSTORM_PRIESTOWNER_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priestowner-x86.tsv")
set_source_files_properties(PriestOwnerCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS
    NETSTORM_PRIEST_OWNER_CURRENT_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/priest-owner-current-local-x86.tsv")

# 신전 Owner 진단 접두의 두 PE96행과 기존 현재 Player/목록을 집중 대조한다(964).
target_sources(netstorm_tests PRIVATE VortexOwnerDiagnosticTests.cpp)
add_executable(netstorm_vortex_owner_diagnostic_tests FocusedTestMain.cpp VortexOwnerDiagnosticTests.cpp VortexOwnerTests.cpp)
target_link_libraries(netstorm_vortex_owner_diagnostic_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_vortex_owner_diagnostic_tests)
target_compile_definitions(netstorm_vortex_owner_diagnostic_tests PRIVATE NETSTORM_VORTEXOWNER_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/vortex-owner-x86.tsv")
set_source_files_properties(VortexOwnerDiagnosticTests.cpp PROPERTIES COMPILE_DEFINITIONS
    NETSTORM_VORTEX_OWNER_DIAGNOSTIC_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/vortex-owner-diagnostic-local-x86.tsv")

# 현재 색표 FILE/Native 부모/실제 화면 조회를 게임 실행 없이 집중 대조한다.
target_sources(netstorm_tests PRIVATE ClientColorMapFileTests.cpp)
add_executable(netstorm_colormap_file_tests FocusedTestMain.cpp ClientColorMapFileTests.cpp ColorMapCacheTests.cpp ColorSortFixedInputTests.cpp ClientColorSortPrimaryTests.cpp)
target_link_libraries(netstorm_colormap_file_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_colormap_file_tests)

# Content 현재 필드 조회가 재사용하는 공통 Form 체인의 기존 Native120/현재 물리 검사를 같은 집중 대상에 포함한다(971).
target_sources(netstorm_pop_context_tests PRIVATE RawFormLinkedTests.cpp)

# Kernel의 현재 단언/소진 접합과 기존 프로세스 요약 원문20행을 같은 집중 대상에서 선택한다(973).
target_sources(netstorm_tests PRIVATE KernelDiagnosticCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE KernelDiagnosticCurrentTests.cpp ProcessSummaryTests.cpp)

# 공통firstPop의양판본512BYTE/실제물리프로필을현재공장과집중대조한다(975).
target_sources(netstorm_tests PRIVATE FactoryFirstPopCurrentTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE FactoryFirstPopCurrentTests.cpp)
set_source_files_properties(FactoryFirstPopCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_FIRST_POP_FLAGS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/first-pop-flags-x86.tsv\"")

# 실제SID소진회수/단언복귀와World현재대여를원문전체메모리에집중대조한다(976).
target_sources(netstorm_tests PRIVATE SidAllocationRecoveryTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE SidAllocationRecoveryTests.cpp)
set_source_files_properties(SidAllocationRecoveryTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SID_ALLOCATION_RECOVERY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/sid-allocation-recovery-x86.tsv\";NETSTORM_SID_CD_ALLOCATION_RECOVERY_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/sid-cd-allocation-recovery-x86.tsv\"")
# SID 공통 부모 변경은 기존 양판본 정상 입력과 FIFO/예측 경계도 같은 집중 대상에서 확인한다.
target_sources(netstorm_pop_context_tests PRIVATE SidTests.cpp)
set_source_files_properties(SidTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SID_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/sid-x86.tsv\"")

# raw 외부 Kernel의 현재 회수 대여와 자기 소유 프로세스 반납만 창 없이 대조한다(978).
target_sources(netstorm_tests PRIVATE LegacyWorldLifetimeTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE LegacyWorldLifetimeTests.cpp)

# 실제 OS 메모리 고갈/오류창을 만들지 않고 원문 종료 순서와 handler 등록 복원을 대조한다(979).
target_sources(netstorm_tests PRIVATE AllocationFailureTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE AllocationFailureTests.cpp)

# 와이드 패널 본문 반복과 기존 원문 배경/실제 픽셀을 같은 집중 대상에서 대조한다(981).
target_sources(netstorm_tests PRIVATE GumpWidePanelTests.cpp)
target_sources(netstorm_translated_pixels_tests PRIVATE GumpWidePanelTests.cpp GumpBackgroundDrawTests.cpp GumpBackgroundTests.cpp)

# 장기 TYPE owner의 실제 이동 선택/삭제 수량만 검증하며 MP/패킷은 실행하지 않는다(1188).
target_sources(netstorm_tests PRIVATE CurrentDamageableRoleTests.cpp)
target_sources(netstorm_damageable_lifetime_tests PRIVATE CurrentDamageableRoleTests.cpp)

# 장기 표면/다리 수명의 기존 독립 PE 재생과 실제 Graph/Host 통합만 실행하며 MP/패킷은 실행하지 않는다(1189).
add_executable(netstorm_surface_lifetime_tests FocusedTestMain.cpp BridgeLifecycleTests.cpp SurfaceLifecycleTests.cpp DestroyDispatchTests.cpp IslandLifecycleTests.cpp)
target_link_libraries(netstorm_surface_lifetime_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_surface_lifetime_tests)
target_compile_definitions(netstorm_surface_lifetime_tests PRIVATE NETSTORM_BRIDGEEFFECTS_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridgeeffects-x86.tsv" NETSTORM_BRIDGEDECAY_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridgedecay-x86.tsv" NETSTORM_ISLANDLIFECYCLE_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/islandlifecycle-x86.tsv")

# 건설/간헐천의 독립 PE 및 현재 Player this/base만 실행하며 MP 프로토콜/패킷/통신 검사는 포함하지 않는다(1190).
add_executable(netstorm_construction_player_tests FocusedTestMain.cpp ConstructionPlaceTests.cpp PlayerGeyserBoundsTests.cpp LocalGeyserTests.cpp ConstructionPlayerLifetimeTests.cpp ConstructionOwnerAssetsTests.cpp)
target_link_libraries(netstorm_construction_player_tests PRIVATE netstorm)
add_executable(netstorm_construction_current_tests FocusedTestMain.cpp ConstructionCurrentStateTests.cpp ConstructionRequestTests.cpp ConstructionClearTests.cpp)
target_link_libraries(netstorm_construction_current_tests PRIVATE netstorm)
add_executable(netstorm_construction_owner_tests FocusedTestMain.cpp ConstructionOwnerStateTests.cpp CanonPlacementCollisionTests.cpp IslandRuntimeTests.cpp SurfaceAssetDeletionTests.cpp CanonMayPlaceTests.cpp FarmClusterTests.cpp FortFinishOwnerTests.cpp NormalTerrainWorldBindingTests.cpp BuriedPostPopTests.cpp BuriedRegularTests.cpp GemRewardTests.cpp ClientRegionOwnerTests.cpp VortexOwnerTests.cpp VortexPreDestroyTests.cpp RegionOwnershipTests.cpp RegionPaintTests.cpp IceTowerTests.cpp)
target_sources(netstorm_construction_owner_tests PRIVATE ConstructionVisualSystemTests.cpp) # 실제 건설 표시의 생성·삭제 수명을 전체 검사와 같은 자료로 집중 실행한다.
target_sources(netstorm_construction_owner_tests PRIVATE RiftTypeTests.cpp FenceNeighborsTests.cpp FenceLineTests.cpp FenceMarkerClearTests.cpp FenceCreateTests.cpp FenceLifetimeTests.cpp FencePostPopTests.cpp FenceRegularTests.cpp) #현재TYPE/동맹/전체펜스조립과기존비MP원문fixture를집중실행한다.
target_sources(netstorm_construction_owner_tests PRIVATE BombTargetsTests.cpp) #같은현재TYPE사거리의기존소비자를원문300입력으로대조한다.
target_sources(netstorm_construction_owner_tests PRIVATE DependCreateCurrentTests.cpp) # 기존 감시 생성의 원문1620입력과 실제 공장/현재 TYPE 계약만 실행한다.
target_sources(netstorm_construction_owner_tests PRIVATE FormTakeTests.cpp FormCreationCurrentTests.cpp MenuGumpTests.cpp) # 기존 비MP Gump 생성/Take/현재 클래스와 메뉴 원문·수명 검사만 선택한다.
target_sources(netstorm_construction_owner_tests PRIVATE LightningScreenTests.cpp) #Bomb고유전처리의기존원문96입력검사만선택실행하며다른화면/MP사례는실행하지않는다.
#같은 직접 피해 주문 본문의 기존 독립 PE1420입력만 비MP 집중 대상에서 실행한다.
target_sources(netstorm_construction_owner_tests PRIVATE BombStrikeTests.cpp)
#일반 Sprite의 원본 표시/정기와 현재 Form 갱신만 비MP로 검증한다.
target_sources(netstorm_construction_owner_tests PRIVATE SpriteRefreshTests.cpp CarrierRegularTests.cpp ContentPreviewProcessTests.cpp DecorationRegularTests.cpp) # 기존 Carrier837/타이머957 원문과 실제 Host 수명을 선택 검증한다.
target_sources(netstorm_construction_owner_tests PRIVATE BalloonPathTests.cpp) # 기존 그림자489입력/Robust 사례만 선택 실행하며 공중3종·MP 실행은 추가하지 않는다.
target_sources(netstorm_construction_owner_tests PRIVATE DudeBehaviorTests.cpp) # 기존450920을 포함한 독립 원문410입력을 같은 실제 본체와 대조한다.
target_sources(netstorm_construction_owner_tests PRIVATE PriestPreDestroyTests.cpp PriestForcefieldTests.cpp) # 사제 삭제/조회 원문 fixture와 독립 계약만 선택하며 포획/희생 플레이·MP 검사는 실행하지 않는다.
target_sources(netstorm_construction_owner_tests PRIVATE DaisLifecycleTests.cpp AltarSacrificeTests.cpp TempleRitualTests.cpp) # 기존 독립 원문/현재 Player·조회 접두만 선택하며 실제 포획/희생·MP 게임을 실행하지 않는다.
target_sources(netstorm_tests PRIVATE RiftTypeTests.cpp) #실제사거리로더검사를전체등록에도유지한다.
target_sources(netstorm_tests PRIVATE SurfaceAssetDeletionTests.cpp) #같은장기물리의비MP삭제/선택/거부를전체대상에도등록한다.
target_link_libraries(netstorm_construction_owner_tests PRIVATE netstorm)
add_executable(netstorm_carrier_replenish_tests FocusedTestMain.cpp CarrierPreDestroyTests.cpp NuggetReplenishTests.cpp)
target_link_libraries(netstorm_carrier_replenish_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_carrier_replenish_tests) #같은원문fixture의일반Carrier/보충만실행하고MP결합대상은선택하지않는다.
netstorm_apply_compiler_options(netstorm_construction_owner_tests)
target_compile_definitions(netstorm_construction_owner_tests PRIVATE NETSTORM_CANONCOLLISION_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/canoncollision-x86.tsv")
netstorm_apply_compiler_options(netstorm_construction_current_tests)
target_compile_definitions(netstorm_construction_current_tests PRIVATE NETSTORM_CONSTRUCTIONREQUEST_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructionrequest-x86.tsv" NETSTORM_CONSTRUCTIONCLEAR_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructionclear-x86.tsv")
netstorm_apply_compiler_options(netstorm_construction_player_tests)
target_compile_definitions(netstorm_construction_player_tests PRIVATE NETSTORM_CONSTRUCTIONPLACE_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/constructionplace-x86.tsv" NETSTORM_LOCALGEYSER_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/local-geyser-x86.tsv" NETSTORM_GEYSER_PLACEMENT_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/geyser-placement-x86.tsv" NETSTORM_PLAYER_GEYSER_BOUNDS_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-geyser-bounds-x86.tsv")
# 장기 다리 Regular와 공유하는 기존 양판본/10.37 원문 fixture·실제 공통 통합 사례를 같은 집중 대상에 연결한다.
target_sources(netstorm_construction_owner_tests PRIVATE BridgeEventTests.cpp)
target_compile_definitions(netstorm_construction_owner_tests PRIVATE NETSTORM_BRIDGEEVENT_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridgeevent-x86.tsv")
target_compile_definitions(netstorm_construction_owner_tests PRIVATE NETSTORM_BRIDGEDECAY_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridgedecay-x86.tsv") # 기존 다리 글자/프레임 대조가 함께 읽는 원래 자료 경로다.
target_sources(netstorm_construction_owner_tests PRIVATE GunImpactTests.cpp DiscRegularTests.cpp ArcherTypeDataTests.cpp) # 같은 실제 프레임/방향 parser의 기존 원문 fixture를 공유한다.

# 실제 Content의 기존 비MP 원문/현재값/혼합 수명 검사를 장기 owner 집중 대상에서도 빌드한다.
target_sources(netstorm_construction_owner_tests PRIVATE ContentLifetimeTests.cpp)

# 검사 전용 Session 상태 덤프의 순수 서식·분산 SP 복호·풀 해시를 확인한다(2026-11-09, webpj/dotnetpj L2·L3 대조용).
target_sources(netstorm_tests PRIVATE SessionStateDumpTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE SessionStateDumpTests.cpp)
# Client 시각 공급원의 기본 OS 시계와 검사 전용 고정 시각 모드 계약이다(2026-11-09, 결정론 대조용).
target_sources(netstorm_tests PRIVATE ClientTimeSourceTests.cpp)
target_sources(netstorm_pop_context_tests PRIVATE ClientTimeSourceTests.cpp)

# 장식462420의 독립 원본630입력과 현재 장기 HP 연결이다.
target_sources(netstorm_tests PRIVATE DecorationRegularTests.cpp)
set_source_files_properties(DecorationRegularTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_DECORATION_REGULAR_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/decoration-regular-x86.tsv\"")

# 현재 Factory 분배/장기 후처리와 기존 전체 업그레이드 본문을 비MP로 선택 검증한다.
target_sources(netstorm_tests PRIVATE FactoryRegularCurrentTests.cpp)
target_sources(netstorm_construction_owner_tests PRIVATE FactoryRegularCurrentTests.cpp FactoryUpgradeTests.cpp)
set_source_files_properties(FactoryRegularCurrentTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_FACTORY_REGULAR_CURRENT_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/factory-regular-current-x86.tsv\"")

# 거주 구역/일반 Fort Dude 부모만 집중 검증하고 MP 실행은 선택하지 않는다.
target_sources(netstorm_tests PRIVATE ResidenceRegularTests.cpp)
target_sources(netstorm_construction_owner_tests PRIVATE ResidenceRegularTests.cpp AssetRegularTests.cpp)

# 현재 Dude 정기/작업의 원문 재생만 직접 집중 대상에 포함한다.
target_sources(netstorm_construction_owner_tests PRIVATE DudeRegularTests.cpp DudeTaskTests.cpp)
target_sources(netstorm_construction_owner_tests PRIVATE FlareTests.cpp) # 보호 원문139입력과 방향60입력을 같은 Native/typed 본문으로 비교한다.
target_sources(netstorm_construction_owner_tests PRIVATE ManaBoltRegularTests.cpp ConstructionArrivalTests.cpp) # 같은 원본 정기/도착 입력만 실행하며 네트워크/직접 플레이는 실행하지 않는다.
target_sources(netstorm_construction_owner_tests PRIVATE DaisRegularTests.cpp ForcefieldLifecycleTests.cpp ForcefieldRegularCurrentTests.cpp RunePostPopTests.cpp) # 기존 독립 정기/검색 원문만 선택하며 SharedRegular 통신 실행은 추가하지 않는다.
target_sources(netstorm_construction_owner_tests PRIVATE PriestRegenTests.cpp PriestFallTests.cpp PriestPrayerTests.cpp PriestRitualFrameTests.cpp) # 비MP의 기존 원문/고유 사건 검사만 같은 집중 대상에 등록한다.

target_sources(netstorm_construction_owner_tests PRIVATE PlayerRegularTests.cpp) # 기존 MP 관련 인터페이스는 컴파일만 확인하며 새 실행 대상에는 넣지 않는다.

target_sources(netstorm_construction_owner_tests PRIVATE ArcSpireTests.cpp AcidFenceTests.cpp) # 기존 비MP 부품 원문 관측만 사용하며 소켓/MP 실행 대상을 추가하지 않는다.
target_sources(netstorm_construction_owner_tests PRIVATE SoundProcessTests.cpp) # 같은 TYPE별 소리 장부의 기존 비MP 원문 관측만 집중 실행한다.
target_sources(netstorm_construction_owner_tests PRIVATE VortexAscendTests.cpp) # 기존 상승의 순수 finder/후보/버퍼 원문만 비교하며 이탈/MP 패킷은 실행하지 않는다.

# M7.1 helpWord 캐시: NULL/빈 값/대소문자/교체 규칙을 게임 없이 확인한다(1268).
target_sources(netstorm_tests PRIVATE ClientHelpWordTests.cpp)
add_executable(netstorm_help_word_tests FocusedTestMain.cpp ClientHelpWordTests.cpp)
target_link_libraries(netstorm_help_word_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_help_word_tests)

# 7차 공통 오류 로그: 파일 이름/지연 생성/이전 활동/예외 풀이/스레드 안전을 게임 없이 확인한다(1269).
target_sources(netstorm_tests PRIVATE ErrorLogTests.cpp)
add_executable(netstorm_error_log_tests FocusedTestMain.cpp ErrorLogTests.cpp)
target_link_libraries(netstorm_error_log_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_error_log_tests)

# 한국어 입력/본문의 창 없는 검사이며 기존 원문 fixture 파일은 그대로다(K1, 1270).
target_sources(netstorm_tests PRIVATE DisplayTextInputTests.cpp KoreanResourcesIntegrationTests.cpp)
target_sources(netstorm_korean_text_tests PRIVATE DisplayTextInputTests.cpp KoreanResourcesIntegrationTests.cpp)

# S1: 시나리오 문서 모델 10개와 Editor 시나리오 통합 9개 검사다(창 없는 일반 검사, 1277).
target_sources(netstorm_tests PRIVATE ScenarioDocumentTests.cpp EditorScenarioIntegrationTests.cpp)
add_executable(netstorm_editor_scenario_tests FocusedTestMain.cpp ScenarioDocumentTests.cpp EditorScenarioIntegrationTests.cpp)
target_link_libraries(netstorm_editor_scenario_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_editor_scenario_tests)

# 22차 nsmap 문서의 표본·원본 변환 검사다(창 없는 일반 검사, 2026-12-31 CP-NSMAP-1·2).
target_sources(netstorm_tests PRIVATE NsmapDocumentTests.cpp NsmapEditTests.cpp EditorMapStoreTests.cpp UserGuideFilesTests.cpp)
add_executable(netstorm_nsmap_tests EXCLUDE_FROM_ALL FocusedTestMain.cpp NsmapDocumentTests.cpp NsmapEditTests.cpp EditorMapStoreTests.cpp UserGuideFilesTests.cpp)
target_link_libraries(netstorm_nsmap_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_nsmap_tests)

# 커스텀 맵 목록 창의 검색·페이지·문구를 세 판본의 공통 표본으로 확인한다(창 없는 일반 검사, 2027-01-01 CP1609).
target_sources(netstorm_tests PRIVATE MapListModelTests.cpp)
add_executable(netstorm_map_list_tests EXCLUDE_FROM_ALL FocusedTestMain.cpp MapListModelTests.cpp)
target_link_libraries(netstorm_map_list_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_map_list_tests)

# 10차 알려진 버그 NB01~NB34 중 작은 경계로 확인할 수 있는 교정의 회귀 검사다(창 없는 일반 검사, 1286).
target_sources(netstorm_tests PRIVATE KnownBugTests.cpp)
add_executable(netstorm_known_bug_tests FocusedTestMain.cpp KnownBugTests.cpp)
target_link_libraries(netstorm_known_bug_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_known_bug_tests)
# 11차 난이도: AI 설정 600BYTE의 쉬움/보통/어려움 배율 계산 검사(창 없는 일반 검사, 1292).
target_sources(netstorm_tests PRIVATE AiDifficultyTests.cpp)
add_executable(netstorm_ai_difficulty_tests FocusedTestMain.cpp AiDifficultyTests.cpp)
target_link_libraries(netstorm_ai_difficulty_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_ai_difficulty_tests)
# 12차 스커미시: 설정/화면/대본/맵 선택 검사(창 없는 일반 검사, 1293).
target_sources(netstorm_tests PRIVATE SkirmishSetupTests.cpp)
target_sources(netstorm_tests PRIVATE FrameInterpolationTests.cpp) # 실제 전체 화면 보간의 위치/색/수명 불변을 검사한다.
add_executable(netstorm_frame_interpolation_tests FocusedTestMain.cpp FrameInterpolationTests.cpp ../src/client/FrameInterpolation.cpp)
target_include_directories(netstorm_frame_interpolation_tests PRIVATE ../src)
netstorm_apply_compiler_options(netstorm_frame_interpolation_tests)
add_executable(netstorm_skirmish_setup_tests FocusedTestMain.cpp SkirmishSetupTests.cpp)
target_link_libraries(netstorm_skirmish_setup_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_skirmish_setup_tests)
# 11차 일본어: 가나/한자 부호화와 일본어 번역표 계약 검사(창 없는 일반 검사, 1287).
target_sources(netstorm_tests PRIVATE JapaneseTextTests.cpp)
target_sources(netstorm_korean_text_tests PRIVATE JapaneseTextTests.cpp)
# 14차 QuickJS 엔진 탑재: 엔진 생성·평가·UTF-8·예외·시간/메모리/스택 한도·외부 장치 부재·시작 자체 검사(창 없는 일반 검사, 1301).
target_sources(netstorm_tests PRIVATE ScriptEngineTests.cpp)
add_executable(netstorm_script_engine_tests FocusedTestMain.cpp ScriptEngineTests.cpp)
target_link_libraries(netstorm_script_engine_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_script_engine_tests)
# CP-MOD-1: 같은 공통 계약/CPP 대응표를 제품 선언과 실제 입력 큐에 대조한다(창 없는 집중 검사).
set_source_files_properties(ModContractTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MOD_CONTRACT_ROOT=\"${CMAKE_CURRENT_SOURCE_DIR}/../../shared/modding/v0\"")
target_sources(netstorm_tests PRIVATE ModContractTests.cpp)
add_executable(netstorm_mod_contract_tests FocusedTestMain.cpp ModContractTests.cpp)
target_link_libraries(netstorm_mod_contract_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_mod_contract_tests)
# CP-MOD-2: WB 원문/공통 입력을 실제 QuickJS에 공급하는 수명/격리/한도 집중 검사다.
set_source_files_properties(ModRuntimeTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MOD_RUNTIME_ROOT=\"${CMAKE_CURRENT_SOURCE_DIR}/../..\"")
target_sources(netstorm_tests PRIVATE ModRuntimeTests.cpp)
add_executable(netstorm_mod_runtime_tests FocusedTestMain.cpp ModRuntimeTests.cpp)
target_link_libraries(netstorm_mod_runtime_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_mod_runtime_tests)
# CP-MOD-3a: 고정 Acorn과 같은 WB 규칙을 사용하는 비실행 패키지 검증이다.
set_source_files_properties(ModPackageTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MOD_PACKAGE_ROOT=\"${CMAKE_CURRENT_SOURCE_DIR}/../..\"")
target_sources(netstorm_tests PRIVATE ModPackageTests.cpp)
add_executable(netstorm_mod_package_tests FocusedTestMain.cpp ModPackageTests.cpp)
target_link_libraries(netstorm_mod_package_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_mod_package_tests)
# CP-MOD-3a2: 임시 사용자 경로에서 실제 파일 핸들/재분석 지점/메모리 로더를 검사한다.
set_source_files_properties(ModFilesTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MOD_FILES_ROOT=\"${CMAKE_CURRENT_SOURCE_DIR}/../..\"")
target_sources(netstorm_tests PRIVATE ModFilesTests.cpp)
add_executable(netstorm_mod_files_tests FocusedTestMain.cpp ModFilesTests.cpp)
target_link_libraries(netstorm_mod_files_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_mod_files_tests)
# CP-MOD-3c: 같은 고정 JS 수학285벡터와 공통 독립 RNG를 실제 QuickJS에 대조한다.
set_source_files_properties(ModMathTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MOD_MATH_ROOT=\"${CMAKE_CURRENT_SOURCE_DIR}/../..\"")
target_sources(netstorm_tests PRIVATE ModMathTests.cpp)
add_executable(netstorm_mod_math_tests FocusedTestMain.cpp ModMathTests.cpp)
target_link_libraries(netstorm_mod_math_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_mod_math_tests)
# CP-MOD-4 입력 경계: 실제 원문 FIFO와 공통7명령/거절/원자성만 선택 실행한다.
set_source_files_properties(ModInputBoundaryTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MOD_INPUT_ROOT=\"${CMAKE_CURRENT_SOURCE_DIR}/../..\"")
target_sources(netstorm_tests PRIVATE ModInputBoundaryTests.cpp)
add_executable(netstorm_mod_input_tests FocusedTestMain.cpp ModInputBoundaryTests.cpp)
target_link_libraries(netstorm_mod_input_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_mod_input_tests)
# CP-MOD-4 사건 실행기: 같은 입력 경계와 실제 QuickJS의 수명/phase/시계 보유를 검사한다.
set_source_files_properties(ModSessionRunnerTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MOD_RUNNER_ROOT=\"${CMAKE_CURRENT_SOURCE_DIR}/../..\"")
target_sources(netstorm_tests PRIVATE ModSessionRunnerTests.cpp)
add_executable(netstorm_mod_session_tests FocusedTestMain.cpp ModSessionRunnerTests.cpp)
target_link_libraries(netstorm_mod_session_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_mod_session_tests)
# 실제 창/OS 시계/원래 입력으로 고정 probe의 미션 수명과 강제 꺼짐을 확인하는 개발 도구다.
add_executable(netstorm_mod_client_live ClientModsLive.cpp)
target_link_libraries(netstorm_mod_client_live PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_mod_client_live)
target_compile_definitions(netstorm_mod_client_live PRIVATE "NETSTORM_MOD_LIVE_ROOT=\"${CMAKE_CURRENT_SOURCE_DIR}/../..\"")
# 실제 도움말/채팅/ESC 메뉴와 AI 참가자를 원래 입력/상태 덤프로 검사하는 고정 목적 도구다.
add_executable(netstorm_mod_controls_live ClientModControlsLive.cpp)
target_link_libraries(netstorm_mod_controls_live PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_mod_controls_live)
target_compile_definitions(netstorm_mod_controls_live PRIVATE "NETSTORM_MOD_LIVE_ROOT=\"${CMAKE_CURRENT_SOURCE_DIR}/../..\"")
# JS 전용 JSON의 대리 문자 왕복과 실제 검증 패키지/모듈 실행을 검사한다.
set_source_files_properties(ScriptJsonTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_SCRIPT_JSON_ROOT=\"${CMAKE_CURRENT_SOURCE_DIR}/../..\"")
target_sources(netstorm_tests PRIVATE ScriptJsonTests.cpp)
add_executable(netstorm_script_json_tests FocusedTestMain.cpp ScriptJsonTests.cpp)
target_link_libraries(netstorm_script_json_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_script_json_tests)
# 실제 Windows 교체 실패/복구와 모드 비실행 설치·교체 경합·Reset All 저장 경계다.
set_source_files_properties(ModStoreTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MOD_STORE_ROOT=\"${CMAKE_CURRENT_SOURCE_DIR}/../..\"")
target_sources(netstorm_tests PRIVATE ModStoreTests.cpp)
add_executable(netstorm_mod_store_tests FocusedTestMain.cpp ModStoreTests.cpp)
target_link_libraries(netstorm_mod_store_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_mod_store_tests)
# 실제 Store/VM과 관리 UI의 취소/경합/오류/초기화 및 여섯 언어 표시 경계다.
set_source_files_properties(ClientModManagerTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MOD_MANAGER_ROOT=\"${CMAKE_CURRENT_SOURCE_DIR}/../..\"")
target_sources(netstorm_tests PRIVATE ClientModManagerTests.cpp)
add_executable(netstorm_mod_manager_tests FocusedTestMain.cpp ClientModManagerTests.cpp)
target_link_libraries(netstorm_mod_manager_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_mod_manager_tests)
# 독립 Python SHA-256/바이트열과 LAN 구성 상한·불일치·비정규 입력을 비교한다.
set_source_files_properties(ModLanConfigTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MOD_LAN_ROOT=\"${CMAKE_CURRENT_SOURCE_DIR}/../..\"")
target_sources(netstorm_tests PRIVATE ModLanConfigTests.cpp)
add_executable(netstorm_mod_lan_config_tests FocusedTestMain.cpp ModLanConfigTests.cpp)
target_link_libraries(netstorm_mod_lan_config_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_mod_lan_config_tests)
# 원본 네트워크 옵션의 실제 bool/정수 설정과 simul 로그인 정상 분기를 창 없이 검사한다.
target_sources(netstorm_tests PRIVATE ClientNetworkOptionsTests.cpp)
add_executable(netstorm_network_options_tests FocusedTestMain.cpp ClientNetworkOptionsTests.cpp)
target_link_libraries(netstorm_network_options_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_network_options_tests)
# 실제 MOD 대기실의 명단/시작 전 거부와 원문 인계를 창 없이 검사한다.
set_source_files_properties(ModLanLobbyTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MOD_LOBBY_ROOT=\"${CMAKE_CURRENT_SOURCE_DIR}/../..\"")
target_sources(netstorm_tests PRIVATE ModLanLobbyTests.cpp)
add_executable(netstorm_mod_lobby_tests FocusedTestMain.cpp ModLanLobbyTests.cpp)
target_link_libraries(netstorm_mod_lobby_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_mod_lobby_tests)
# MOD 제어 부분 I/O와 기존 TCP/registry의 실제 입장 순서를 창 없이 검사한다.
set_source_files_properties(ModLanAdmissionTests.cpp PROPERTIES COMPILE_DEFINITIONS "NETSTORM_MOD_ADMISSION_ROOT=\"${CMAKE_CURRENT_SOURCE_DIR}/../..\"")
target_sources(netstorm_tests PRIVATE ModLanAdmissionTests.cpp)
add_executable(netstorm_mod_lan_admission_tests FocusedTestMain.cpp ModLanAdmissionTests.cpp)
target_link_libraries(netstorm_mod_lan_admission_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_mod_lan_admission_tests)
# 실제 Options/HTML/Windows 파일 선택·설치/취소/재실행/초기화를 검사하는 고정 목적 도구다.
add_executable(netstorm_mod_management_live ClientModManagementLive.cpp)
target_link_libraries(netstorm_mod_management_live PRIVATE netstorm)
target_compile_definitions(netstorm_mod_management_live PRIVATE "NETSTORM_MOD_MANAGEMENT_ROOT=\"${CMAKE_CURRENT_SOURCE_DIR}/../..\"")
netstorm_apply_compiler_options(netstorm_mod_management_live)
# 실제 zlocal 양끝(LocalMissionTransport)을 쓰는 연결 등록/활동/전투 이탈 시험만 통합 검사 없이 선택 실행한다. 서버 끝은 Poll의 accept에서 생긴다(단위1304).
add_executable(netstorm_local_transport_tests FocusedTestMain.cpp LocalMissionTransportTests.cpp ConnectionRegistrationTests.cpp ConnectionActivityTransportTests.cpp BattleLeaveTests.cpp)
target_sources(netstorm_local_transport_tests PRIVATE ConnectionCleanupTests.cpp) # 실제 Client 종료 전 검사 토큰 반납과 기존 원문580입력 정리를 창 없이 집중 실행한다.
target_sources(netstorm_local_transport_tests PRIVATE EditorLocalTransportTests.cpp) # 일반 Fort의 Source 반납/새 TCP 재사용 경계도 같은 창 없는 집중 대상으로 검사한다(1366).
target_link_libraries(netstorm_local_transport_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_local_transport_tests)
target_compile_definitions(netstorm_local_transport_tests PRIVATE ${_netstorm_menu_session_definitions})

# 테스트 전용 캠페인 자동 플레이(--test-*: 아군 AI·아군/적 난이도·시작 SP)와 동맹 AI 난이도 판정을 실제 보호 미션 Start로 창 없이 확인한다(2026-11-14 추가).
target_sources(netstorm_tests PRIVATE CampaignTestPlayTests.cpp)
add_executable(netstorm_campaign_test_play_tests FocusedTestMain.cpp CampaignTestPlayTests.cpp AiDifficultyTests.cpp)
target_link_libraries(netstorm_campaign_test_play_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_campaign_test_play_tests)
target_compile_definitions(netstorm_campaign_test_play_tests PRIVATE ${_netstorm_menu_session_definitions})

# 15차: 사용자 설정·진행 초기화와 재시작·메뉴 확인 흐름의 창 없는 집중 검사다(1325).
target_sources(netstorm_tests PRIVATE ResetAllSettingsTests.cpp)
add_executable(netstorm_reset_all_tests FocusedTestMain.cpp ResetAllSettingsTests.cpp)
target_link_libraries(netstorm_reset_all_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_reset_all_tests)

# 채팅 채널과 현재 언어의 AI 기본 이름을 전체 검사 재컴파일 없이 검증하는 집중 대상이다(1345).
add_executable(netstorm_chat_channels_tests FocusedTestMain.cpp ChatChannelsTests.cpp)
target_link_libraries(netstorm_chat_channels_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_chat_channels_tests)

# LAN 보정의 음수 경과와 원본 시계/Archer 회귀만 창 없이 실행하는 집중 대상이다(1368).
target_sources(netstorm_tests PRIVATE CampaignClockTests.cpp)
target_sources(netstorm_tests PRIVATE GameClockEpochTests.cpp)
add_executable(netstorm_lan_clock_tests FocusedTestMain.cpp CampaignClockTests.cpp GameClockEpochTests.cpp GameClockResetTests.cpp StartupStateCheckTests.cpp ArcherAnimationTests.cpp RawSurfaceWorldTests.cpp)
target_link_libraries(netstorm_lan_clock_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_lan_clock_tests)
target_compile_definitions(netstorm_lan_clock_tests PRIVATE ${_netstorm_menu_session_definitions})

# 내려놓기의 비용/복구 저장 호출 순서와 실제 저장 경로 회귀를 창 없이 확인한다(1370).
add_executable(netstorm_cursor_drop_tests FocusedTestMain.cpp CursorDropTests.cpp SavedStateFilesTests.cpp)
target_link_libraries(netstorm_cursor_drop_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_cursor_drop_tests)

# 초기 미션 신규 안내와 기존 단계/입력 판정의 독립 원본 회귀를 창 없이 확인한다.
target_sources(netstorm_tests PRIVATE TutorialObjectiveTests.cpp)
add_executable(netstorm_tutorial_objective_tests FocusedTestMain.cpp TutorialObjectiveTests.cpp TutorialOneTests.cpp TutorialTwoTests.cpp TutorialLaterTests.cpp MissionFrameGateTests.cpp GumpEventsTests.cpp)
target_link_libraries(netstorm_tutorial_objective_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_tutorial_objective_tests)

# LAN 복구의 거주 구역 savedGame 결선과 기존 파생 후처리 원문을 창 없이 대조한다.
add_executable(netstorm_lan_residence_tests FocusedTestMain.cpp AssetPostPopTests.cpp)
target_link_libraries(netstorm_lan_residence_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_lan_residence_tests)

# 실제 원문 상세와 Regular 실패가 사용자 오류 파일에 보존되는지 창 없이 확인한다.
target_sources(netstorm_tests PRIVATE ClientErrorContextTests.cpp)
add_executable(netstorm_error_context_tests FocusedTestMain.cpp ClientErrorContextTests.cpp ErrorLogTests.cpp)
target_link_libraries(netstorm_error_context_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_error_context_tests)

# 복구 경로와 Native 저장의 실제 I/O 성공 관측을 창 없이 검사한다.
target_sources(netstorm_tests PRIVATE LanBattleRoutesTests.cpp SavedStateWriteObservationTests.cpp)
add_executable(netstorm_lan_recovery_foundation_tests FocusedTestMain.cpp LanBattleRoutesTests.cpp SavedStateWriteObservationTests.cpp)
target_link_libraries(netstorm_lan_recovery_foundation_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_lan_recovery_foundation_tests)

# 독립 Python 벡터와 현재 신뢰 Acorn으로 guest 비실행/원문 무결성을 확인한다.
target_sources(netstorm_tests PRIVATE LanRecoveryCapsuleTests.cpp)
add_executable(netstorm_lan_recovery_capsule_tests FocusedTestMain.cpp LanRecoveryCapsuleTests.cpp)
target_link_libraries(netstorm_lan_recovery_capsule_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_lan_recovery_capsule_tests)

# 실제 CRT Native writer/Win32 공유 위반/반납 세대로 파일 거래를 검사한다.
target_sources(netstorm_tests PRIVATE LanRecoveryStoreTests.cpp)
add_executable(netstorm_lan_recovery_store_tests FocusedTestMain.cpp LanRecoveryStoreTests.cpp)
target_link_libraries(netstorm_lan_recovery_store_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_lan_recovery_store_tests)

# 검증한 Native 이미지/실제 Client reader와 삭제/초기화 수명을 함께 확인한다.
target_sources(netstorm_tests PRIVATE ClientLanRecoveryTests.cpp ClientSavedStateImageTests.cpp)
add_executable(netstorm_client_lan_recovery_tests FocusedTestMain.cpp ClientLanRecoveryTests.cpp ClientSavedStateImageTests.cpp)
target_link_libraries(netstorm_client_lan_recovery_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_client_lan_recovery_tests)

# 선택 관측의 고정 메모리/실제 writer·reader/원본 다리 감소 기대값을 함께 검사한다.
target_sources(netstorm_tests PRIVATE RawBridgeObservationTests.cpp BridgeRecoveryDiagnosticsTests.cpp)
add_executable(netstorm_bridge_recovery_observation_tests FocusedTestMain.cpp RawBridgeObservationTests.cpp BridgeRecoveryDiagnosticsTests.cpp BridgeDecayTests.cpp)
target_link_libraries(netstorm_bridge_recovery_observation_tests PRIVATE netstorm)
target_compile_definitions(netstorm_bridge_recovery_observation_tests PRIVATE NETSTORM_BRIDGEDECAY_FIXTURE="${CMAKE_CURRENT_SOURCE_DIR}/fixtures/bridgedecay-x86.tsv")
netstorm_apply_compiler_options(netstorm_bridge_recovery_observation_tests)

# 고정 진단 장부와 실제 Native 큐/직접 수신/반납 보고의 경계를 검사한다.
target_sources(netstorm_tests PRIVATE PacketExecutionLedgerTests.cpp PacketExecutionIntegrationTests.cpp)
add_executable(netstorm_packet_execution_tests FocusedTestMain.cpp PacketExecutionLedgerTests.cpp PacketExecutionIntegrationTests.cpp)
target_link_libraries(netstorm_packet_execution_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_packet_execution_tests)

# 실제 Session의 MP Players 조회와 원문 메뉴/막대 관측만 별도 창 없이 검사한다.
add_executable(netstorm_campaign_game_menu_tests FocusedTestMain.cpp CampaignGameMenuTests.cpp GameMenusTests.cpp GameMenuBarTests.cpp)
target_link_libraries(netstorm_campaign_game_menu_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_campaign_game_menu_tests)
target_compile_definitions(netstorm_campaign_game_menu_tests PRIVATE ${_netstorm_menu_session_definitions})

# 원본 행을 보존하며 호환 메뉴 관측만 별도 파일에 재생성한다.
add_executable(netstorm_generate_game_menus_fixture GenerateGameMenusFixture.cpp)
target_link_libraries(netstorm_generate_game_menus_fixture PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_generate_game_menus_fixture)
target_compile_definitions(netstorm_generate_game_menus_fixture PRIVATE "NETSTORM_GAME_MENUS_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/game-menus-x86.tsv\"" "NETSTORM_PLAYER_LIST_MENU_FIXTURE=\"${CMAKE_CURRENT_SOURCE_DIR}/fixtures/player-list-menu-x86.tsv\"")

# RGB 타이틀의 색/가림/부재/출력 경계를 실제 제품 라이브러리로 검사한다.
target_sources(netstorm_main_popup_tests PRIVATE MenuTitleColorTests.cpp)
target_sources(netstorm_tests PRIVATE MenuTitleColorTests.cpp)

# 18차 「향상된 에셋 사용」의 묶음 검사와 두 배 표시층이다. (2026-12-30 CP1594)
target_sources(netstorm_main_popup_tests PRIVATE EnhancedAssetsTests.cpp)
target_sources(netstorm_tests PRIVATE EnhancedAssetsTests.cpp)

# 실제 Winsock UDP 선bind 공유·역순·TCP 충돌·실패/정상 반납을 창 없이 확인한다.
target_sources(netstorm_tests PRIVATE RootSocketDeviceTests.cpp)
add_executable(netstorm_root_socket_tests FocusedTestMain.cpp RootSocketDeviceTests.cpp)
target_link_libraries(netstorm_root_socket_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_root_socket_tests)

# 실제 로컬 Root 응답의 원문 관찰기·strict compact·지연 FIFO 통합을 확인한다.
target_sources(netstorm_tests PRIVATE RootLoginReplyDelayTests.cpp)
add_executable(netstorm_root_reply_delay_tests FocusedTestMain.cpp RootLoginReplyDelayTests.cpp)
target_link_libraries(netstorm_root_reply_delay_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_root_reply_delay_tests)

# 메타108/109/161과 기존 내용물·공통 삭제의 같은 실제 수명 몸체를 검사한다.
add_executable(netstorm_campaign_lifetime_tests FocusedTestMain.cpp CampaignLifetimeTests.cpp)
target_link_libraries(netstorm_campaign_lifetime_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_campaign_lifetime_tests)
# CP-LPRC-1: 길게 눌러 오른쪽 클릭의 설정 정규화와 보류 판정(창 없는 순수 검사, 단일 소스 직접 컴파일).
target_sources(netstorm_tests PRIVATE LongPressRightClickTests.cpp)
add_executable(netstorm_long_press_tests FocusedTestMain.cpp LongPressRightClickTests.cpp ../src/client/LongPressRightClick.cpp)
target_include_directories(netstorm_long_press_tests PRIVATE ../src)
netstorm_apply_compiler_options(netstorm_long_press_tests)
# CP-LPRC-3: 실제 UI 도움말/생산 적중과 기존 입력 원문 회귀를 창 없이 연결한다.
add_executable(netstorm_long_press_ui_tests FocusedTestMain.cpp LongPressUiTests.cpp InventoryItemGumpTests.cpp RawButtonControlsTests.cpp)
target_link_libraries(netstorm_long_press_ui_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_long_press_ui_tests)

# 생산 격자 원본 대조·다열 경계·클릭·점멸·재고를 실제 제품 라이브러리로 집중 검사한다.
add_executable(netstorm_inventory_deck_tests FocusedTestMain.cpp InventoryGumpTests.cpp InventoryItemGumpTests.cpp InventoryBlinkTests.cpp ProductionDeckTests.cpp)
target_link_libraries(netstorm_inventory_deck_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_inventory_deck_tests)

# 11.01 최종 엔딩과 기존 Guide/이탈/승패의 인접 경계를 함께 검증한다.
target_sources(netstorm_tests PRIVATE FinalCampaignEndingTests.cpp)
add_executable(netstorm_final_ending_tests FocusedTestMain.cpp FinalCampaignEndingTests.cpp MissionGuideInputTests.cpp BattleLeaveTests.cpp MissionOutcomeTests.cpp)
target_link_libraries(netstorm_final_ending_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_final_ending_tests)

# 기존 저장 API로 격리 Fort 통계 자료를 만들며 게임 배포판에는 포함하지 않는다.
add_executable(netstorm_fort_stats_fixture FortStatsFixture.cpp)
target_link_libraries(netstorm_fort_stats_fixture PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_fort_stats_fixture)

# 로그인/Ready/Begin/방송의 독립 원문 관측을 창 없이 집중 대조한다.
add_executable(netstorm_login_start_tests FocusedTestMain.cpp MissionLoginTests.cpp MissionLoginTimerTests.cpp MissionClientPacketsTests.cpp BattleBroadcastTests.cpp)
target_link_libraries(netstorm_login_start_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_login_start_tests)

# 원격 HP의 공통/압축 송수신과 실제 표시·건설 자료를 창 없이 대조한다.
target_sources(netstorm_tests PRIVATE RemoteHitPointTests.cpp)
add_executable(netstorm_remote_hp_tests FocusedTestMain.cpp RemoteHitPointTests.cpp SpriteHitPointBarTests.cpp ConstructionDataTests.cpp)
target_link_libraries(netstorm_remote_hp_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_remote_hp_tests)

# 메타 링 master 상실의 실제 CS/State33과 복구·서버 종료 경계를 검사한다.
target_sources(netstorm_tests PRIVATE NativeMetaMasterLossTests.cpp)
add_executable(netstorm_meta_master_loss_tests FocusedTestMain.cpp NativeMetaMasterLossTests.cpp)
target_link_libraries(netstorm_meta_master_loss_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_meta_master_loss_tests)

# 도움말과 팁의 표시 사본 정책을 실제 파일 경계에서 확인한다.
target_sources(netstorm_tests PRIVATE RetiredSiteTextTests.cpp)
target_sources(netstorm_file_tests PRIVATE RetiredSiteTextTests.cpp)

# 사용자 직접 서버 접속의 엄격한 입력 경계는 원문 서버 목록 검사와 구별한다.
target_sources(netstorm_tests PRIVATE MultiplayerServerAddressTests.cpp)
add_executable(netstorm_multiplayer_address_tests FocusedTestMain.cpp MultiplayerServerAddressTests.cpp)
target_link_libraries(netstorm_multiplayer_address_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_multiplayer_address_tests)

# 명시 원격 R 설정의 수락/로그인 경계와 기존 실제 WinSock 동작을 함께 확인한다.
target_sources(netstorm_tests PRIVATE RootRemotePeerTests.cpp)
add_executable(netstorm_root_remote_tests FocusedTestMain.cpp RootRemotePeerTests.cpp RootSocketDeviceTests.cpp)
target_link_libraries(netstorm_root_remote_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_root_remote_tests)

# 메타에 늦게 도착한 27h의 원문 server0 접두와 실제 연결 반납 순서를 확인한다.
target_sources(netstorm_tests PRIVATE NativeLoginPreludeTests.cpp NativeMetaLoginBarrierTests.cpp)
add_executable(netstorm_native_login_prelude_tests FocusedTestMain.cpp NativeLoginPreludeTests.cpp NativeMetaLoginBarrierTests.cpp)
target_link_libraries(netstorm_native_login_prelude_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_native_login_prelude_tests)

# LAN 희생 후반의 원문 인자/현재 랭크 순서와 실제 Session 기술 재구성을 확인한다.
target_sources(netstorm_tests PRIVATE DaisMultiplayerTests.cpp)
add_executable(netstorm_dais_multiplayer_tests FocusedTestMain.cpp DaisMultiplayerTests.cpp SessionPlayerCoreRefreshTests.cpp DaisRegularTests.cpp DaisProgressTests.cpp AltarSacrificeTests.cpp RitualRefreshTests.cpp ForeignRitualRewardTests.cpp DaisRitualConsumerTests.cpp)
target_link_libraries(netstorm_dais_multiplayer_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_dais_multiplayer_tests)
# 20차 개선 AI(CP-AI20): 순수 전략 계산과 연결 계층의 집중 검사다(2026-12-24 추가).
target_sources(netstorm_tests PRIVATE AiImprovedStrategyTests.cpp AiPriestSafetyTests.cpp)
add_executable(netstorm_ai_improved_tests FocusedTestMain.cpp AiImprovedStrategyTests.cpp AiPriestSafetyTests.cpp AiDropTargetsTests.cpp AiDropSelectionTests.cpp AiBridgeStrategiesTests.cpp AiDropActionsTests.cpp AiDropScanTests.cpp AiDropEvaluationTests.cpp AiBridgePathTests.cpp AiStrategySetupTests.cpp AiPreparationTests.cpp AiRuntimeTests.cpp)
target_link_libraries(netstorm_ai_improved_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_ai_improved_tests)
# 21차 캠페인의 자료·웨이브·문구·겉모습 규칙과 같은 검사만 담은 작은 실행 파일이다. (2026-12-30 CP1595)
target_sources(netstorm_tests PRIVATE KeepIslandTests.cpp KeepIslandSessionTests.cpp)
add_executable(netstorm_keep_island_tests EXCLUDE_FROM_ALL FocusedTestMain.cpp KeepIslandTests.cpp KeepIslandSessionTests.cpp)
target_link_libraries(netstorm_keep_island_tests PRIVATE netstorm)
netstorm_apply_compiler_options(netstorm_keep_island_tests)
