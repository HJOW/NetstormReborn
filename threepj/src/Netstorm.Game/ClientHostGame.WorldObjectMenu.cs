// 원문 우클릭 월드 객체 메뉴 관문과 열기를 실제 Game 장치에 연결한다.
using System.Buffers.Binary;
using System.Text;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

// 실제 월드 우클릭 Pick 관문과 열기다. 2026-12-14 R6-G5c1에서 추가했다.
public sealed partial class ClientHostGame
{
    /// <summary>메뉴에서 선택한 사제 건설을 같은 실제 Session의 미리보기 커서로 넘긴다. 메뉴가 닫힌 뒤에도 같은 세션 수명을 공유한다.</summary>
    /// <remarks>사용법은 메뉴 명령 입력에서 원문 0x02000060 사건을 받았을 때 호출한다. 근거: cpppj src/client/CampaignObjectMenuClient.cpp 183~194행의 사제 건설 분기다. 2026-12-14 R6-G5c2b2에서 추가했다.</remarks>
    private RawWorldPriestMenu? _worldPriestMenu;
    /// <summary>메뉴에서 선택한 공장 항목을 같은 실제 Session에서 연다. 메뉴가 닫힌 뒤에도 같은 세션 수명을 공유한다.</summary>
    /// <remarks>2026-12-14 R6-G5c2b3에서 추가했다.</remarks>
    private RawWorldFactoryMenu? _worldFactoryMenu;
    /// <summary>오른쪽 누름을 원문 순서대로 분배하고 메뉴용 SID를 조회한다.</summary>
    /// <param name="input">공통 GUI와 활성 커서가 소비하지 않은 현재 입력이다.</param>
    /// <returns>우클릭을 소비했으면 참이다.</returns>
    /// <remarks>사용법은 활성 커서 내려놓기 뒤·저장 카메라 앞에 호출한다. 근거: cpppj src/client/UserInput.cpp 28~33행(뗌·정지·활성 커서 선행)과 64~70행(오른쪽 갈래)이다. 입력 모드가 0이 아니면 강조 초기화와 선택 초기화를 수행한다. 취득이 있으면 편집 모드에서만 선택과 따라가기를 수행하고 SID를 돌려준다. 비어 있으면 도전이 아니거나 PlayerKnown이 0일 때 선택을 초기화한다. 메뉴 열기는 2.161 R6-G5c2a에서 이었다(파생 항목은 c2b).</remarks>
    private bool HandleNativeWorldObjectMenu(InputEvent input)
    {
        if (!RawWorldRightClick.IsRightPress(input)) return false;
        HostSession? session = _missionSession;
        if (session is null || session.PlayerRecordViewsReleased || session.OwnerMode.Challenge) return false;
        if (_nativeLoadingActive) return false;
        if (!session.NativeLoaded && (_missionRuntime is null || _missionRuntime.Released || !ReferenceEquals(_missionRuntime.Session, session))) return false;
        var tree = (_mainMenu ?? throw new InvalidOperationException("월드 우클릭의 실제 Gump 트리 없음")).Tree;
        // 열린 메뉴 개수가 아니라 누른 지점의 Gump로 거른다. 바깥 누름이 방금 닫은 팝업은 죽음 표시가 있어 제외되므로
        // 가로 메뉴나 다른 객체 메뉴가 열려 있어도 새 객체 메뉴가 열린다(cpppj UberGump.cpp 2009~2012행, 2026-12-22 2.377).
        if (tree.LifeState.CurrentDialog != 0 || tree.LifeState.Focus != 0
            || tree.Events.PickTopLevel(new ScreenPoint(input.X, input.Y)) != 0
            || NativeArrowHelpOpen() || (_nativeChatGeometry?.InputVisible() ?? 0) != 0) return false;
        if (_clientClock.Clock.IsPaused()) return true;
        var storage = _surfaceGlobals.Storage;
        if (!session.HasActiveSelection) _ = EnsureNativeUserSelection(session, storage.Types, storage);
        var highlight = _nativeUserHighlight ?? throw new InvalidOperationException("월드 우클릭의 실제 선택 강조 없음");
        var hooks = new RawWorldRightClickHooks
        {
            InputMode = () => session.Gameplay.Selection.Mode.Value,
            Special = () => session.Gameplay.Player.Special,
            Editor = () => session.Gameplay.World.Editor,
            Challenge = () => session.OwnerMode.Challenge ? 1u : 0u,
            PlayerKnown = () => session.MissionPlayer.PlayerKnown,
            Pick = (x, y, force) => unchecked((uint)PickNativeMissionWorldObject(x, y, force)),
            Highlight = mode => highlight.Highlight(mode),
            Select = (sid, force, activate) => session.SelectViaActiveSelection(sid, force, activate),
            Follow = sid => session.FollowObjectOwner(sid),
        };
        uint picked = RawWorldRightClick.Dispatch(input, hooks);
        if (picked != 0) _ = OpenNativeWorldObjectMenu(session, unchecked((int)picked), input);
        return true;
    }

    /// <summary>같은 실제 미션 Session의 객체 메뉴를 열고 수락 값을 돌려준다.</summary>
    /// <param name="session">같은 실제 Game에 공개된 현재 미션 Session이다.</param>
    /// <param name="sid">열 대상 객체 SID다.</param>
    /// <param name="evt">이번 입력 사건이다.</param>
    /// <returns>cpp 원문 가상+ac의 실제 반환값이다. 메뉴를 열면 비영이다.</returns>
    /// <remarks>사용법은 우클릭 Pick 뒤에 호출한다. 원문 `UberGump::OpenObjectMenu`(1575행)의 실제 객체 확인과 `CampaignObjectMenuClient::Open`의 슬롯 분배·`RawObjectMenuOpen`의 공통 열기·위치·음향을 같은 DN 장치에 연결한다. 근거: cpppj src/client/UberGump.cpp 1575행·src/client/CampaignObjectMenuClient.cpp 128~142행·src/client/RawObjectMenuOpen.cpp 9~12행이다. 2026-12-14 R6-G5c2a에서 추가했다.</remarks>
    public uint OpenNativeWorldObjectMenu(HostSession session, int sid, InputEvent evt)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (sid <= 0 || sid >= session.Pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "월드 객체 메뉴의 실제 SID 물리 범위");
        if (!ReferenceEquals(session, _gameplay.RequireSession())) throw new InvalidOperationException("월드 객체 메뉴의 실제 현재 Runtime 미공개");
        HostStartupScene startup = _startup ?? throw new InvalidOperationException("월드 객체 메뉴의 실제 시작 장치 없음");
        HostHtmlMenus menus = _htmlMenus ?? throw new InvalidOperationException("월드 객체 메뉴의 실제 메뉴 없음");
        HostMissionAudio audio = _missionAudio ?? throw new InvalidOperationException("월드 객체 메뉴의 실제 미션 음향 없음");
        var storage = _surfaceGlobals.Storage;
        if (!ReferenceEquals(session.Pool, storage.Pool) || !storage.UsesNativeTransmissionDevices())
            throw new InvalidOperationException("월드 객체 메뉴의 같은 실제 Native 풀 필요");
        ReadOnlySpan<byte> raw = session.Pool.Slot(sid);
        uint vtable = BinaryPrimitives.ReadUInt32LittleEndian(raw);
        WorldObjectMenuSlot slot = RawWorldObjectMenuSlots.ForVtable(vtable);
        if (slot.Open is 0x004789b0u or 0x00479390u) throw new InvalidOperationException("월드 객체 메뉴의 메타 VT 미지원(R6-G5c2b)");
        if (!session.HasActiveSelection) _ = EnsureNativeUserSelection(session, storage.Types, storage);
        session.EnablePreparedMissionGameMenus();
        var definitions = (storage.Source() as IRawSurfaceSpellAssetSource)?.Definitions
            ?? throw new InvalidOperationException("월드 객체 메뉴의 실제 TYPE 정의 없음");
        var types = storage.Types;
        // 원문 바이트 문자열을 해독해 현재 언어로 번역한다.
        string TranslateBytes(string value) => TranslateNativeChatText(ExtendedText.DecodeDisplayText(Encoding.Latin1.GetBytes(value)));
        // 원문 객체·운반체·사제·공장 메뉴는 서식 키를 먼저 현재 언어로 번역한 뒤 인자를 채운다. 2026-12-22 DN-OPTTR-1-02에서 추가했다.
        string FormatMenu(string pattern, IReadOnlyList<PriestMenuArgument> arguments) => PlayerMenuText.Format(TranslateBytes(pattern), arguments);
        uint accepted = 0;
        uint attachedRoot = 0;
        menus.OpenAttached(() =>
        {
            var virtuals = new NativeFortSaveVirtual(_surfaceGlobals);
            var info = session.MakeObjectMenuInfo(definitions, new ObjectMenuInfoHooks
            {
                Count = target => virtuals.Level(unchecked((uint)target)),
                Description = type => type < (uint)types.Count ? TranslateNativeChatText(types[(int)type].Description) : throw new ArgumentOutOfRangeException(nameof(type), "월드 객체 메뉴의 실제 TYPE 범위"),
                OwnerName = owner => (_nativeChatIdentity ?? throw new InvalidOperationException("월드 객체 메뉴의 실제 소유자 이름 없음")).NameForOwner(owner),
                Translate = TranslateBytes,
                Substitute = value => Encoding.Latin1.GetString(ExtendedText.EncodeDisplayText(startup.Configuration.SubstituteLocal(ExtendedText.DecodeDisplayText(Encoding.Latin1.GetBytes(value))))),
                Print = PlayerMenuText.Format,
                Title = value => menus.Controls.AddTitle(Encoding.Latin1.GetBytes(value)),
                Header = value => menus.Controls.AddHeader(Encoding.Latin1.GetBytes(value)),
            });
            var objectState = new WorldObjectMenuState();
            var worldObject = new RawWorldObjectMenu(session.Pool, types, objectState, new WorldObjectMenuHooks
            {
                HasHitPoints = target => session.Reward.HasHitPoints(target),
                Count = target => virtuals.Level(unchecked((uint)target)),
                SalvageRefund = (target, type, count) => session.Reward.SalvageRefund(target, type, unchecked((int)count)),
                // 21차 캠페인의 유닛 업그레이드 행이다. 워크샾의 업그레이드 행과 같은 문구이며 돈이 모자라면 값만 빨갛다. 다른 미션에서는 아무것도 넣지 않는다. 2026-12-29 DN 2.505(DN-KYIS-08)
                ExtraItem = target =>
                {
                    if (KeepIslandText.UpgradeItem(target, session.KeepIslandUpgrades?.State(target)) is not { } row) return;
                    menus.Controls.AddText(Encoding.Latin1.GetBytes(FormatMenu("Upgrade costs %s%d~[IfortGump.3]", [row.Affordable ? "" : "~r", row.Cost])), objectState.TellCommand, _scriptStrings.Store(row.Target), true, true, false);
                },
                Format = FormatMenu,
                ItemCount = () => menus.Menu.ItemCount(),
                Separator = () => menus.Controls.AddSeparator(),
                Item = (label, command, parameter) =>
                {
                    uint encoded = parameter is WorldObjectMenuParameter.Number number ? number.Value : _scriptStrings.Store(((WorldObjectMenuParameter.Text)parameter).Value);
                    menus.Controls.AddText(Encoding.Latin1.GetBytes(label), command, encoded, true, true, false);
                },
                Submenu = (label, child) => menus.Controls.AddSubmenu(Encoding.Latin1.GetBytes(label), child, true, false),
                SetConfig = (key, value) => startup.Configuration.Set(key, value),
                OwnerSubscriber = owner => new RawPlayerIdentity(OriginalEdition.Patch1078, session.PlayerRecords, [], _chatGlobals.Records, new PlayerIdentityReads
                {
                    Address = () => _gameplay.LocalAddress.Value,
                    UnknownName = () => "SOMEONE",
                    LocalOwner = () => session.MissionPlayer.BattleOwner,
                    Subscriber = () => (session.Gameplay.Subscribers ?? throw new InvalidOperationException("월드 객체 메뉴의 실제 구독자 없음")).MySubscriber.Value,
                    Name = () =>
                    {
                        int end = Array.IndexOf(session.HandleBuffer, (byte)0);
                        return end >= 0 ? Encoding.Latin1.GetString(session.HandleBuffer, 0, end) : throw new InvalidOperationException("월드 객체 메뉴의 현재 이름 NUL 없음");
                    },
                    Battle = () => session.OwnerMode.Battle,
                    Editor = () => session.Gameplay.World.Editor != 0,
                    Metamap = () => session.OwnerMode.Challenge,
                }).SubscriberForOwner(owner),
                PlayerMenu = (subscriber, _, _) => BuildNativePlayerMenu(subscriber),
            });
            objectState.LocalOwnerRead = () => session.MissionPlayer.BattleOwner;
            objectState.EditorRead = () => session.Gameplay.World.Editor != 0;
            objectState.SpecialRead = () => session.Gameplay.World.Editor != 0 && session.Gameplay.Player.Special != 0;
            objectState.ChargeBlockedRead = () => session.Gameplay.World.MissionPost;
            objectState.DenySalvageRead = () => unchecked((uint)session.Gameplay.DenySalvageBox.Value);
            objectState.HelpWordRead = () => _localState.HelpWord.Value;
            uint menuLocalOwner = session.MissionPlayer.BattleOwner;
            bool menuEditor = session.Gameplay.World.Editor != 0;
            var carrierState = new WorldCarrierMenuState
            {
                LocalOwner = menuLocalOwner,
                Editor = menuEditor,
                LocalOwnerRead = () => session.MissionPlayer.BattleOwner,
                EditorRead = () => session.Gameplay.World.Editor != 0,
                MapSize = session.Gameplay.WorldCells.Value,
                PriestType = session.Gameplay.Player.PlayerType,
            };
            var carrierMenu = new RawWorldCarrierMenu(session.Pool, types, session.ProductionFinder, carrierState, new WorldCarrierMenuHooks
            {
                GroundImmobile = target => session.PriestWorld.PriestState.GroundImmobile(target),
                MovementType = type => session.PriestWorld.MovementProcessType(type),
                FindPath = (target, type) => new RawContainedLookup(session.Pool, (form, flags) => session.DestroyWorldObject(form, flags)).Find(target, type, 0, false),
                // 경로 활성은 cpp BindCarrierMenuWorld처럼 같은 Form의 실제 프로세스 존재다. 내려놓기 위치는 cpp BindCarrierMenuDropPoint처럼 같은 Session 위치 본체다.
                // (2026-12-24 DN 2.427 DN-CP1522-1-02: 결정을 실은 벌프 우클릭이 미연결 예외로 종료하던 것을 고쳤다.)
                PathActive = path => session.PlayerProcesses.FromForm(path) is not null,
                DropPoint = (target, type) => { (float x, float y) = session.FindWorldCarrierDropPoint(target, type); return [x, y]; },
                Description = type => type < (uint)types.Count ? TranslateNativeChatText(types[(int)type].Description) : throw new ArgumentOutOfRangeException(nameof(type), "월드 운반체 실제 TYPE 범위"),
                Format = FormatMenu,
                Header = value => menus.Controls.AddHeader(Encoding.Latin1.GetBytes(value)),
                Item = (label, command, parameter, enabled) => menus.Controls.AddText(Encoding.Latin1.GetBytes(label), command, parameter, true, enabled, false),
                DamageableMenu = target => worldObject.OpenDamageable(target),
                HasEvent = (target, ev) => session.PlayerProcesses.FindEvent(target, ev) is not null,
                PatchCost = type => session.Reward.TypeCostUnits(type),
                Money = owner => BitConverter.UInt32BitsToSingle(session.Sp.Get(owner)),
            });
            var priestState = new WorldPriestMenuState
            {
                LocalOwner = menuLocalOwner,
                Special = menuEditor && session.Gameplay.Player.Special != 0,
                Editor = menuEditor,
                ChargeBlocked = session.Gameplay.World.MissionPost,
                LocalOwnerRead = () => session.MissionPlayer.BattleOwner,
                WorkshopModeRead = () => session.OwnerMode.Battle,
                EditorRead = () => session.Gameplay.World.Editor != 0,
                ChargeBlockedRead = () => session.Gameplay.World.MissionPost,
            };
            var priestMenu = new RawWorldPriestMenu(session.Pool, types, session.WorldFrames, session.PlayerRecords,
                _surfaceGlobals.Construction.ConstructionExcludedTypes, session.ProductionFinder, priestState, new WorldPriestMenuHooks
            {
                HasEvent = (target, ev) => session.PlayerProcesses.FindEvent(target, ev) is not null,
                Immobile = target => session.PriestWorld.PriestState.GroundImmobile(target),
                CurrentTechnology = () => session.PlayerWorld.CurrentTechnology(),
                ContainedType = (parent, mask, type) =>
                {
                    int found = session.PriestWorld.Carrier.FindContained(parent, mask, type, 0);
                    return found != 0 ? BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(found)[18..]) : 0u;
                },
                Allowed = type => session.WorldProduction.Allowed(unchecked((int)type)),
                Cost = type => session.Reward.TypeCostUnits(type),
                Money = owner => BitConverter.UInt32BitsToSingle(session.Sp.Get(owner)),
                Description = type => type < (uint)types.Count ? TranslateNativeChatText(types[(int)type].Description) : throw new ArgumentOutOfRangeException(nameof(type), "월드 사제 실제 TYPE 범위"),
                Format = FormatMenu,
                BeginFancy = () => menus.Widgets.BeginFancy(),
                BeginVertical = () => menus.Widgets.BeginVertical(0),
                Title = value => menus.Controls.AddTitle(Encoding.Latin1.GetBytes(value)),
                TakeMenu = () => menus.Menu.TakeCurrent(),
                Submenu = (label, child, enabled) => menus.Controls.AddSubmenu(Encoding.Latin1.GetBytes(label), child, enabled, false),
                Item = (label, command, parameter, enabled) => menus.Controls.AddText(Encoding.Latin1.GetBytes(label), command, parameter, true, enabled, false),
                BaseMenu = target => carrierMenu.Open(target),
                Tell = key => (_menuInput ?? throw new InvalidOperationException("월드 사제 메뉴의 실제 Tell 미연결")).ShowTell(key),
                CreatePreview = (parent, type) => session.WorldContentCreate.Create(parent, type, 0, 0x20, 0x10, 0),
                TakePreview = (form, flags) => session.TakeCursor(form, flags),
                Separator = () => menus.Controls.AddSeparator(),
            });
            _worldPriestMenu = priestMenu;
            var factoryState = new WorldFactoryMenuState();
            var factoryMenu = new RawWorldFactoryMenu(session.Pool, types, session.ProductionFinder, _surfaceGlobals.Construction.ConstructionExcludedTypes, factoryState, new WorldFactoryMenuHooks
            {
                LocalOwner = () => session.MissionPlayer.BattleOwner,
                Editor = () => session.Gameplay.World.Editor != 0,
                TechnologyType = (parent, index) =>
                {
                    int found = session.PriestWorld.Carrier.FindContained(parent, 4, 0, index);
                    return found != 0 ? BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(found)[18..]) : 0u;
                },
                Capacity = target => session.WorldProduction.FactoryCapacity(target),
                Level = target => unchecked((int)virtuals.Level(unchecked((uint)target))),
                Allowed = type => session.WorldProduction.Allowed(unchecked((int)type)),
                InProduction = type => session.WorldProduction.Contains(type),
                Cost = type => session.Reward.TypeCostUnits(type),
                Money = owner => BitConverter.UInt32BitsToSingle(session.Sp.Get(owner)),
                Description = type => type < (uint)types.Count ? TranslateNativeChatText(types[(int)type].Description) : throw new ArgumentOutOfRangeException(nameof(type), "월드 공장 실제 TYPE 범위"),
                Mana = AiTypeRequiredEnergy.BindAiTypeRequiredEnergy(types, definitions),
                HelpWord = () => _localState.HelpWord.Value ?? throw new InvalidOperationException("월드 공장 메뉴의 실제 도움말 없음"),
                Format = FormatMenu,
                BeginFancy = () => menus.Widgets.BeginFancy(),
                Title = value => menus.Controls.AddTitle(Encoding.Latin1.GetBytes(value)),
                Header = value => menus.Controls.AddHeader(Encoding.Latin1.GetBytes(value)),
                TakeMenu = () => menus.Menu.TakeCurrent(),
                Submenu = (label, child) => menus.Controls.AddSubmenu(Encoding.Latin1.GetBytes(label), child, true, false),
                Item = (label, command, parameter, include, enabled) =>
                {
                    uint encoded = parameter is WorldObjectMenuParameter.Number number ? number.Value : _scriptStrings.Store(((WorldObjectMenuParameter.Text)parameter).Value);
                    menus.Controls.AddText(Encoding.Latin1.GetBytes(label), command, encoded, include, enabled, false);
                },
                CurrentTechnology = () => session.PlayerWorld.CurrentTechnology(),
                BaseMenu = target => worldObject.OpenDamageable(target),
            });
            _worldFactoryMenu = factoryMenu;
            var variants = new RawWorldObjectMenuVariants(session.Pool, new WorldObjectMenuVariantHooks
            {
                Global = address => address switch
                {
                    0x594fa4u => session.Gameplay.World.MissionPost ? 1u : 0u,
                    0x5c85a4u => session.Gameplay.World.Editor,
                    0x55a480u => session.Gameplay.Player.Special,
                    0x540c70u => session.MissionPlayer.BattleOwner,
                    _ => WorldObjectMenuVariantCommands.CommandValue(address) ?? throw new InvalidOperationException("월드 객체 메뉴의 실제 파생 전역 미연결(R6-G5c2b)"),
                },
                LocalOwner = () => session.MissionPlayer.BattleOwner,
                MaximumHp = target => session.Reward.MaxHitPoints(target),
                EventZero = target => session.PlayerProcesses.FindEvent(target, 0) is not null,
                // cpp RawCampaignSession 6343행처럼 대상 SID의 소유자 Player 행 +0xb0 DWORD(brain)를 본다. (2026-12-24 DN 2.429: 인자를 소유자로 오해해 항상 거짓이던 것을 바로잡았다.)
                HasBrain = target =>
                {
                    uint owner = session.Pool.Slot(target)[34];
                    if (owner >= 9) throw new ArgumentOutOfRangeException(nameof(target), "신전 메뉴 Player 범위");
                    return owner != 0 && BinaryPrimitives.ReadUInt32LittleEndian(session.PlayerRecords.AsSpan(checked((int)owner * 180 + 0xb0), 4)) != 0;
                },
                // 원문 413dd0 AI 디버그 메뉴다. showSoftAsserts가 0이면 효과 없이 돌아간다(cpp OpenAiDebugMenu). 2026-12-24 DN 2.429에서 이었다.
                AiMenu = owner => RawAiDebugMenu.Open(owner, new AiDebugMenuReads
                {
                    Checking = () => unchecked((uint)_gameplay.AiDebug.Checking.Value),
                    Player = number => session.PlayerRecords.AsMemory(checked((int)number * 180), 180),
                    Body = token => session.AiBrainMemory.Bytes(token),
                    Debug = address => _gameplay.AiDebug.Word(address),
                    Command = address => address switch
                    {
                        0x542a34u => AiDebugCommandInput.AiReportingCommand,
                        0x542a38u => AiDebugCommandInput.DebugSwitchCommand,
                        0x5428d8u => 0x2000078u,
                        _ => throw new ArgumentOutOfRangeException(nameof(address), "AI 메뉴 명령 전역 범위"),
                    },
                }, new AiDebugMenuHooks
                {
                    Format = (_, pattern, arguments) => FormatMenu(pattern, arguments),
                    Header = value => menus.Controls.AddHeader(Encoding.Latin1.GetBytes(value)),
                    Checked = (check, label, command, parameter, include, enabled) => menus.Controls.AddChecked(check, Encoding.Latin1.GetBytes(label), command, parameter, include, enabled),
                    Begin = _ => menus.Widgets.BeginVertical(0),
                    Take = () => menus.Menu.TakeCurrent(),
                    Submenu = (label, child, enabled, check) => menus.Controls.AddSubmenu(Encoding.Latin1.GetBytes(label), child, enabled, check),
                }),
                Count = target => virtuals.Level(unchecked((uint)target)),
                Translate = TranslateBytes,
                HelpWord = () => _localState.HelpWord.Value ?? throw new InvalidOperationException("월드 객체 메뉴의 실제 도움말 없음"),
                Format = (pattern, value) => PlayerMenuText.Format(pattern, [value]),
                Header = value => menus.Controls.AddHeader(Encoding.Latin1.GetBytes(value)),
                Item = (label, command, parameter, include, enabled) => menus.Controls.AddText(Encoding.Latin1.GetBytes(label), command, parameter, include, enabled, false),
                Separator = () => menus.Controls.AddSeparator(),
                Object = target => worldObject.Open(target),
                Damageable = target => worldObject.OpenDamageable(target),
                Salvage = (target, type, count) => worldObject.AddSalvage(target, type, count),
            });
            var opener = new RawWorldObjectMenuOpen(session.Pool, types, new WorldObjectMenuOpenHooks
            {
                Altar = target => FindNativeAltarOnDais(session, target),
                Delegate = (altar, evt2) => OpenNativeWorldObjectMenu(session, altar, evt2),
                BeginFancy = () => menus.Widgets.BeginFancy(),
                Summary = target => info.Summary(target),
                Populate = target => DispatchWorldObjectMenuPopulate(session, target, slot.Populate, worldObject, variants, priestMenu, carrierMenu, factoryMenu),
                Project = (x, y) => { ScreenPoint projected = RawCameraView.Project(session.Gameplay.Camera.Snapshot, x, y); return new int[] { projected.X, projected.Y }; },
                Content = target => session.PriestWorld.Carrier.FindContained(target, 1, 0, 0),
                Range = kind => kind < (uint)types.Count ? types[(int)kind].Range : throw new ArgumentOutOfRangeException(nameof(kind), "월드 객체 메뉴의 실제 TYPE 범위"),
                MenuWidth = () =>
                {
                    uint token = menus.Menu.Current();
                    var node = menus.Tree.Node(token) as MenuGumpNode ?? throw new InvalidOperationException("월드 객체 메뉴의 실제 current 없음");
                    return node.BaseWidth;
                },
                ScreenWidth = () => _driver.Screen.Width,
                Attach = (target, x, y) =>
                {
                    // 메뉴를 객체에 잇는다. 메뉴가 열린 동안 객체가 사라지면 메뉴도 닫힌다. 2026-12-25 DN 2.472에서 고쳤다(그전에는 화면에만 붙였다).
                    attachedRoot = menus.Menu.Current();
                    menus.Menu.AttachObjectCurrent(unchecked((uint)target), x, y);
                    _menuDirty = true;
                },
            });
            accepted = RawWorldObjectMenuOpen.OpenWithSound(() => DispatchWorldObjectMenuOpen(session, slot, opener, sid, evt), name => audio.PlayGlobal(name));
            return attachedRoot;
        }, () => _menuDirty = true);
        return accepted;
    }

    /// <summary>같은 슬롯 분배로 선택·공통·공장 열기를 실행한다.</summary>
    private uint DispatchWorldObjectMenuOpen(HostSession session, WorldObjectMenuSlot slot, RawWorldObjectMenuOpen opener, int sid, InputEvent evt)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(opener);
        switch (slot.Open)
        {
            case 0x004adb30u: return opener.Open(sid, evt);
            case 0x004754b0u: return opener.OpenFactory(sid, evt);
            case 0x004268c0u:
            case 0x00492080u:
                // 원문은 +40 하위 비트가 선 객체의 선택을 바꾸지 않고 메뉴만 연다. 2026-12-27 2.485 DN-EXP-I-14
                if ((session.Pool.Slot(sid)[40] & 1) == 0) _ = session.SelectViaActiveSelection(unchecked((uint)sid), 0, 0);
                return opener.Open(sid, evt);
            case 0x0041e660u:
                if ((session.Pool.Slot(sid)[40] & 1) == 0) _ = session.SelectViaActiveSelection(unchecked((uint)sid), 0, 1);
                return opener.Open(sid, evt);
            default: throw new InvalidOperationException("월드 객체 메뉴의 실제 파생 열기 미연결(R6-G5c2b2)");
        }
    }

    /// <summary>같은 populate(+a8) 분배로 파생 항목을 작성한다.</summary>
    /// <param name="session">같은 실제 Game에 공개된 현재 미션 Session이다.</param>
    /// <param name="sid">파생 항목을 작성할 객체 SID다.</param>
    /// <param name="body">원문 populate(+a8) 주소다.</param>
    /// <param name="worldObject">같은 실제 공통 객체 메뉴다.</param>
    /// <param name="variants">같은 실제 파생 메뉴다.</param>
    /// <param name="priest">같은 실제 사제 메뉴다.</param>
    /// <param name="carrier">같은 실제 운반체 메뉴다.</param>
    /// <param name="factory">같은 실제 공장 메뉴다.</param>
    /// <remarks>사용법은 공통 열기의 Populate 갈고리에서 호출한다. 근거: cpppj src/client/CampaignObjectMenuClient.cpp 94~107행의 분배다. 2026-12-14 R6-G5c2b1에서 추가했고 2.163~2.164에서 사제·운반체·공장을 이었다.</remarks>
    private void DispatchWorldObjectMenuPopulate(HostSession session, int sid, uint body, RawWorldObjectMenu worldObject, RawWorldObjectMenuVariants variants, RawWorldPriestMenu priest, RawWorldCarrierMenu carrier, RawWorldFactoryMenu factory)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(worldObject);
        ArgumentNullException.ThrowIfNull(variants); ArgumentNullException.ThrowIfNull(priest);
        ArgumentNullException.ThrowIfNull(carrier); ArgumentNullException.ThrowIfNull(factory);
        switch (body)
        {
            case 0x004b1270u: worldObject.Open(sid); return;
            case 0x0044cbd0u: worldObject.OpenDamageable(sid); return;
            case 0x00494870u: priest.Open(sid); return;
            case 0x004288f0u: carrier.Open(sid); return;
            case 0x00454c00u: factory.Open(sid); return;
            default: variants.Open(sid, body); return;
        }
    }

    /// <summary>미션 월드에 커서와 마나·사정거리 표시 장치가 없으면 같은 Runtime에 설치한다.</summary>
    /// <param name="session">현재 Game이 공개한 미션 또는 편집 세션이다.</param>
    /// <remarks>사용법은 커서를 처음 잡는 사용자 입력(사제 건설 메뉴·생산 덱 항목) 앞에서 부른다. 근거: cpppj는 적재 때 설치하지만
    /// DN 미션 월드는 늦게 준비한다. 사원 미리보기는 마나·사정거리 표시 프로세스도 요구한다(R6-G5c2b4).
    /// 덱 항목 선택에서 설치가 빠져 게임이 종료되던 결함을 고치려고 2026-12-19 2.297에서 공통 함수로 뽑았다.</remarks>
    private void EnsureNativeMissionCursor(HostSession session)
    {
        if (!session.HasCursorRuntimeForState)
        {
            var storage = _surfaceGlobals.Storage;
            if (!session.HasActiveSelection) _ = EnsureNativeUserSelection(session, storage.Types, storage);
            PrepareNativeCursorWorld();
        }
        try { _ = session.WorldCursorMana; }
        catch (InvalidOperationException) { session.BuildCursorManaWorldDevices(); }
        try { _ = session.WorldCursorRange; }
        catch (InvalidOperationException) { session.BuildCursorRangeWorldDevices((color, text) => WriteNativeDiagnosticLog(unchecked((int)color), text)); }
    }

    /// <summary>같은 메뉴 명령 입력의 사제 건설을 실제 미리보기 커서로 넘긴다.</summary>
    /// <param name="input">일반 Gump가 소비하지 않은 현재 입력이다.</param>
    /// <returns>사제 건설 명령을 소비했으면 참이다.</returns>
    /// <remarks>사용법은 월드 우클릭 관문과 같은 입력 꼬리에 연결한다. 근거: cpppj src/client/UserInput.cpp의 일반 입력 꼬리와 src/client/CampaignObjectMenuClient.cpp 183~194행의 `Command` 분기다. 인자 y의 상위 WORD가 TYPE, 하위 WORD가 사제 SID다. 2026-12-14 R6-G5c2b2에서 추가했다. 미션 월드는 커서 장치가 늦게 준비되므로 `HasCursorRuntimeForState`가 거짓이면 같은 미션 Runtime으로 준비한다(R6-G5c2b4).</remarks>
    private bool HandleNativePriestBuildCommand(InputEvent input)
    {
        if ((input.Code & 0x03ffffffu) != 0x02000060u || (input.Code & InputCode.Release) != 0) return false;
        HostSession? session = _missionSession;
        if (session is null || session.PlayerRecordViewsReleased || session.OwnerMode.Challenge) return false;
        if (_nativeLoadingActive) return false;
        if (_worldPriestMenu is null) return false;
        EnsureNativeMissionCursor(session);
        uint parameter = unchecked((uint)input.Y);
        uint type = parameter >> 16; int priest = unchecked((int)(parameter & 0xffffu));
        _ = _worldPriestMenu.SelectBuild(type, priest);
        return true;
    }

    /// <summary>객체 메뉴의 연구·업그레이드·회수·사제 기도·운반체 투하/시전 명령을 실행한다.</summary>
    /// <param name="input">일반 Gump가 소비하지 않은 현재 입력이다. y의 하위 WORD가 대상 SID, 연구는 상위 WORD가 TYPE이다.</param>
    /// <returns>객체 명령을 소비했으면 참이다.</returns>
    /// <remarks>2026-12-19 2.301에서 워크샾 명령용으로 추가하고 2.302에서 회수·기도·투하를 합쳤다. 본체는 이미 이식돼 있었지만 메뉴 선택을 받는 곳이 없었다.
    /// 근거: cpppj CampaignObjectMenuClient.cpp의 Command 분기다.</remarks>
    private bool HandleNativeObjectCommand(InputEvent input)
    {
        uint command = input.Code & 0x03ffffffu;
        bool factoryCommand = command is RawFactoryInput.ResearchCommand or RawFactoryInput.UpgradeCommand;
        bool salvage = command == 0x0200005du, pray = command == 0x030000deu, carrier = command is 0x0300011au or 0x03000076u;
        bool vortex = command is 0x0300006fu or 0x0300007cu or 0x030000a7u;
        if (!(factoryCommand || salvage || pray || carrier || vortex) || (input.Code & InputCode.Release) != 0) return false;
        HostSession? session = _missionSession;
        if (session is null || session.PlayerRecordViewsReleased || session.OwnerMode.Challenge || _nativeLoadingActive) return false;
        uint parameter = unchecked((uint)input.Y);
        int target = unchecked((int)(parameter & 0xffffu));
        // 메뉴를 연 뒤 대상이 사라졌으면 명령을 버린다.
        if (target <= 0 || target >= session.Pool.Capacity || (session.Pool.Slot(target)[11] & 3) != 0) return true;
        if (salvage) { session.RequestWorldSalvage(parameter); return true; }
        // 신전 명령은 낮은 WORD가 신전, 높은 WORD가 확인 인자다. (2026-12-23 DN 2.400)
        if (vortex) { _ = session.CommandWorldVortex(target, input.Code, unchecked((ushort)(parameter >> 16))); return true; }
        if (pray) { _ = session.CommandWorldPriest(target, input.Code, parameter); return true; }
        if (carrier) { _ = session.CommandWorldCarrierDrop(target, input.Code, target); return true; }
        if (!session.WorldResearch.HandlesNotice(target)) return true;
        int factory = target;
        var factoryInput = new RawFactoryInput(session.Pool, new FactoryInputState
        {
            Editor = () => session.Gameplay.World.Editor, LocalOwner = () => session.MissionPlayer.BattleOwner,
        }, new FactoryInputHooks
        {
            Cost = type => session.Reward.TypeCostUnits(type),
            Money = owner => BitConverter.UInt32BitsToSingle(session.Sp.Get(owner)),
            Upgrading = parent => session.WorldFactoryUpgrade.IsUpgrading(parent),
            Request = parent => session.WorldFactoryUpgradeCommand.Request(parent),
            Tell = key => (_menuInput ?? throw new InvalidOperationException("Factory 메뉴의 실제 Tell 미연결")).ShowTell(key),
            Research = (parent, code, packed) => session.WorldResearch.Input(parent, code, packed),
        });
        return factoryInput.Input(factory, input.Code, parameter);
    }

    /// <summary>현재 미션 지도 안의 화면점에 있는 객체를 원본 후보 순서와 픽셀 판정으로 고른다.</summary>
    /// <param name="x">현재 논리 화면의 가로 좌표다.</param>
    /// <param name="y">현재 논리 화면의 세로 좌표다.</param>
    /// <param name="force">원본의 비선택·추상 관문 우회 값이다.</param>
    /// <returns>실제 현재 객체 SID 또는 0이다.</returns>
    /// <remarks>사용법은 메뉴 경로 미션의 우클릭 관문에서 호출한다. 원문 GameWorld::Pick와 같은 finder·투명 픽셀·현재 카메라를 사용한다. 근거: cpppj src/client/GameWorld.cpp 480행의 Pick다. 편집 Pick(공개 NativeLoaded)과 달리 메뉴 미션은 현재 Runtime 공개를 요구한다. 2026-12-14 R6-G5c1에서 추가했다.</remarks>
    public int PickNativeMissionWorldObject(int x, int y, uint force = 0)
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("미션 화면 선택의 실제 Session 없음");
        if (!ReferenceEquals(session, _gameplay.RequireSession())) throw new InvalidOperationException("미션 화면 선택의 실제 현재 Runtime 미공개");
        if (session.OwnerMode.Challenge) throw new InvalidOperationException("미션 화면 선택의 도전 모드 거부");
        using var pin = _gameplay.PinCurrentRuntime(session);
        ScreenRect view = NativeMapView();
        if (x < view.Left || y < view.Top || x >= view.Right || y >= view.Bottom) return 0;
        var storage = _surfaceGlobals.Storage;
        var renderer = _worldSprites ?? throw new InvalidOperationException("미션 화면 선택의 실제 월드 출력기 없음");
        if (!ReferenceEquals(session.Pool, storage.Pool) || !storage.UsesNativeTransmissionDevices())
            throw new InvalidOperationException("미션 화면 선택의 같은 실제 Native 풀 필요");
        var finder = new RawSquidFinder(session.Pool, storage.Hash, storage.Types);
        var neighbors = new RawSquidNeighbors(session.Pool, storage.Hash, storage.Spots, storage.Types, new RiftFrameCodeTables(session.WorldFrames));
        neighbors.BindCurrentTypes(storage.Types);
        var aim = new WorldAim(this, session, storage.Types, x, y);
        var hooks = new UserPickHooks
        {
            Paused = () => _clientClock.Clock.IsPaused() ? 1u : 0,
            LocalOwner = () => session.MissionPlayer.BattleOwner,
            Metamap = () => storage.OwnerMode.Challenge ? 1u : 0,
            HideBuildings = () => session.Gameplay.HideBuildings.Value,
            Project = (screenX, screenY) =>
            {
                if (aim.Point is { } middle) return new(middle.X, middle.Y);
                var point = RawCameraView.ScreenToWorld(session.Gameplay.Camera.Snapshot, screenX, screenY);
                return new(point.X, point.Y);
            },
            Begin = (point, radiusX, radiusY) =>
            {
                var snapped = RawCarrierDropPoint.Snap((point.X, point.Y));
                int centerX = unchecked((int)snapped.X), centerY = unchecked((int)snapped.Y);
                return unchecked((uint)finder.Begin(new(unchecked(centerX - radiusX), unchecked(centerY - radiusY),
                    unchecked(centerX + radiusX), unchecked(centerY + radiusY))));
            },
            Next = () => unchecked((uint)finder.Next()),
            Center = sid => { float[] center = neighbors.Center(sid); return new(center[0], center[1]); },
            Hit = (sid, screenX, screenY) => aim.Active ? aim.Hits(sid) : renderer.Hit(sid, screenX, screenY, session.Gameplay.Camera.Snapshot, session.MissionPlayer.BattleOwner),
        };
        return new RawUserPick(session.Pool, storage.Types, hooks).Pick(x, y, force);
    }

    /// <summary>받침(Dais) 객체의 중심 ±3칸에서 현재 제단 TYPE(GameAux 제단 TYPE)인 첫 객체 SID를 찾는다. 받침 자신은 고르지 않는다. 없으면 0이다.</summary>
    /// <param name="session">현재 월드 세션이다.</param>
    /// <param name="dais">받침 SID다.</param>
    /// <returns>같은 자리 제단 SID 또는 0.</returns>
    /// <remarks>사용법은 객체 메뉴 열기와 좌클릭 선택이 받침을 제단으로 넘길 때 부른다(cpp RawCampaignSession의 두 altar 훅, `world.Find(x,y,AltarType)`).
    /// 2026-12-24 DN 2.429에서 메뉴 열기의 본문을 옮겨 선택 경로와 함께 쓰게 했고, 제단 판정을 flags2 0x400000에서 cpp와 같은 정확한 제단 TYPE으로 바꿨다(받침이 같은 플래그면 선택 반복이 끝나지 않았다).</remarks>
    private int FindNativeAltarOnDais(HostSession session, int dais)
    {
        var storage = _surfaceGlobals.Storage;
        var altarNeighbors = new RawSquidNeighbors(session.Pool, storage.Hash, storage.Spots, storage.Types, new RiftFrameCodeTables(session.WorldFrames));
        altarNeighbors.BindCurrentTypes(storage.Types);
        float[] center = altarNeighbors.Center(dais);
        var finder = new RawSquidFinder(session.Pool, storage.Hash, storage.Types);
        int snappedX = unchecked((int)center[0]);
        int snappedY = unchecked((int)center[1]);
        // 받침 둘레의 객체 가운데 제단 TYPE을 찾는다.
        for (int found = finder.Begin(new SquidSearchArea(unchecked(snappedX - 3), unchecked(snappedY - 3), unchecked(snappedX + 3), unchecked(snappedY + 3)), 1); found != 0; found = finder.Next())
        {
            uint type = session.Pool.Slot(found)[10];
            if (found != dais && type == session.GameAux.AltarTypeBox.Value) return found;
        }
        return 0;
    }
}
