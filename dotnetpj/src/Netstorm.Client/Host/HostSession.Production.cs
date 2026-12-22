using System.Buffers.Binary;
using Netstorm.Client.Gump;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using TotalMadeView = Netstorm.Core.Simulation.TotalMade;

// 같은 실제 내용물·Player·장부·Deck·연구와 외부 UI/설정/운반 장치를 연결한다.
namespace Netstorm.Client.Host;

/// <summary>생산 계산을 대신하지 않는 실제 외부 UI·설정·입력·로그·송신 장치다.</summary>
public sealed class CampaignProductionDevices
{
    /// <summary>현재 실제 getTeleportTechFree 설정을 조회한다.</summary>
    public Func<string, int>? ConfigInt { get; set; }
    /// <summary>현재 DWORD 등록ID의 실제 Gump를 조회한다.</summary>
    public Func<uint, uint>? Gump { get; set; }
    /// <summary>선택된 실제 Gump 가상+28을 호출한다.</summary>
    public Action<uint, uint, uint, uint>? Handle { get; set; }
    /// <summary>종속 해제의 실제 UI 명령을 원문 입력 큐에 넣는다.</summary>
    public Action<uint, uint, uint>? Command { get; set; }
    /// <summary>실제 종류/문장을 보존하는 로그다.</summary>
    public Action<uint, string>? Log { get; set; }
    /// <summary>선택된 연구 요청의 실제 채널9 운반이다. 미설치는 입력 호출 위치에서 거부한다.</summary>
    public Action<uint, ReadOnlyMemory<byte>>? Send { get; set; }
    /// <summary>선택된 researchHelp 절의 실제 모드별 도움말 UI다.</summary>
    public Action<string, uint>? ResearchHelp { get; set; }
    /// <summary>같은 Carrier의 실제 번개/음향/예약/공간 장치다.미설치 효과는 선택 시 실패한다.</summary>
    public CarrierContentNoticeHooks? CarrierContent { get; set; }
    /// <summary>사제 포획 안내의 실제 벽시각·이름·음향·Tell이다. 참여 갱신은 세션이 연결한다.</summary>
    public PriestTakenNoticeHooks? PriestTaken { get; set; }
    /// <summary>같은 실제 Session 커서 부모의 Cancel이다. 설치 전 호출은 별도 관문이 거부한다.</summary>
    public Action? CancelCursor { get; set; }
}

/// <summary>RawCampaignSession.cpp의 생산/연구와 같은 현재 부모 통지를 조립한다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 같은 실제 Player의 Deck 뷰다. 장기 블록은 Gameplay가 소유한다.</summary>
    private RawProductionDeck? _worldProductionDeck;
    /// <summary>현재 장부 세 표와 장기 금지 표의 동일 뷰다.</summary>
    private TotalMadeView? _worldProductionTotals;
    /// <summary>같은 현재 Player/공장 목록/Deck을 재계산하는 본체다.</summary>
    private RawCampaignProductionBindings? _worldProduction;
    /// <summary>현재 연구 입력/수신/부모 통지 본체다.</summary>
    private RawFactoryResearch? _worldResearch;
    /// <summary>현재 같은 SP와 실제 Gump를 사용하는 Player 통지다.</summary>
    private RawPlayerContentNotice? _worldPlayerContent;
    /// <summary>현재 로딩/저장·사제 역할과 같은 Carrier 내용물 가상 통지다.</summary>
    private RawCarrierContentNotice? _worldCarrierContent;
    /// <summary>현재 실제 정렬 부착과 같은 부모 제거 통지다.</summary>
    private RawContentFormHost? _worldContentForms;
    /// <summary>같은 생산 Form과 자산 수신이 현재 UI 통지에 공유하는 실제 종속 종단이다.</summary>
    private RawSquidContainedUnpop? _worldContentDetach;
    /// <summary>같은 장기 저장소가 약하게 빌리는 현재 세션의 내용물 통지다.</summary>
    private RawSurfaceContentBindings? _nativeContentRuntime;
    /// <summary>AI와 생산이 함께 사용하는 현재 내용물 역할/권한 뷰다.</summary>
    private ContainedFinderState? _worldProductionFinder;
    /// <summary>현재 생산 Deck을 빌린다. 반납 뒤에는 기존 Player에 접근하지 않는다.</summary>
    public RawProductionDeck WorldProductionDeck => _worldProductionDeck ?? throw new InvalidOperationException("호스트 생산 Deck 미연결");
    /// <summary>같은 현재 금지 표/집계를 메뉴와 미션 소비자가 공유한다.</summary>
    public TotalMadeView WorldProductionTotals => _worldProductionTotals ?? throw new InvalidOperationException("호스트 생산 금지 표 미연결");
    /// <summary>같은 실제 생산 재계산과 슬롯 집계다.</summary>
    public RawCampaignProductionBindings WorldProduction => _worldProduction ?? throw new InvalidOperationException("호스트 생산 재계산 미연결");
    /// <summary>현재 생산/Player 부모로 기술을 표시한다. loaded/known/TYPE/phase의 새 관문을 추가하지 않는다.</summary>
    public void IndicateTechnology(uint type) => WorldProduction.IndicateTechnology(type);
    /// <summary>해당 TYPE이 생산 덱에 있는지 돌려준다. 생산을 연결하지 않은 세션(전투 방)은 거짓이다. 2026-12-23 RU-3a에서 추가했다.</summary>
    public bool IsTypeInProduction(uint type) => _worldProduction?.Contains(type) ?? false;
    /// <summary>현재 월드의 TYPE·사거리·피해 표와 자산 정의로 전용 도움말 정보를 읽는다.</summary>
    /// <param name="definitions">현재 TYPE에 대응하는 실제 자산 정의다.</param>
    /// <param name="type">현재 실제 TYPE 번호다.</param>
    /// <returns>현재 세션의 테마·비용·에너지·사거리·피해·분류다.</returns>
    public QuickHelpTypeInfo ReadCurrentQuickHelpType(IReadOnlyList<RiftTypeDefinition> definitions, uint type)
    {
        ArgumentNullException.ThrowIfNull(definitions); RequireWorldEffectLifetime();
        var types = (_surfaceStorage ?? throw new InvalidOperationException("도움말의 실제 표면 없음")).Types;
        if (type >= (uint)types.Count) throw new ArgumentOutOfRangeException(nameof(type), "도움말의 현재 TYPE 범위 오류");
        var ranges = WorldGunTargetTypes; var damage = WorldGunHitTypes;
        QuickHelpTypeInfo result = QuickHelpHtml.ReadCommonQuickHelpType(types, definitions, type);
        result.Range = ranges[(int)type].Range; result.Damage = damage[(int)type].DamagePerSecond;
        return result;
    }
    /// <summary>현재 기술·내용물·에너지·생산 덱과 금지 목록을 같은 세션 지식 화면에 연결한다.</summary>
    /// <param name="state">호출자의 실제 화면·언어 설정이다. 신전 기본 생산 타입은 현재 세션에서 읽는다.</param>
    /// <param name="display">번역과 Gump 작성에 쓰는 실제 표시 장치다.</param>
    /// <param name="definitions">현재 TYPE에 대응하는 실제 자산 정의다.</param>
    /// <param name="excluded">같은 건설 소유자의 현재 금지 타입 목록이다.</param>
    /// <returns>같은 세션 월드와 전달받은 표시 장치를 함께 빌리는 갈고리다.</returns>
    public KnowledgeMenuHooks BindKnowledgeWorldHooks(KnowledgeMenuState state, KnowledgeMenuHooks display, IReadOnlyList<RiftTypeDefinition> definitions, RawPostPopList excluded)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(display); ArgumentNullException.ThrowIfNull(definitions); ArgumentNullException.ThrowIfNull(excluded);
        RequireWorldEffectLifetime();
        var storage = _surfaceStorage ?? throw new InvalidOperationException("지식 화면의 실제 표면 없음");
        Func<uint, string> energy = AiTypeRequiredEnergy.BindAiTypeRequiredEnergy(storage.Types, definitions);
        state.TempleProduct = GameAux.TempleProductTypeBox.Value;
        return new KnowledgeMenuHooks
        {
            Blocked = () => { RequireWorldEffectLifetime(); return OwnerMode.Challenge; },
            Cancel = CancelCursor,
            CurrentTechnology = () => { RequireWorldEffectLifetime(); return PlayerWorld.CurrentTechnology(); },
            Owns = (parent, type) =>
            {
                RequireWorldEffectLifetime();
                if (parent > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(parent), "지식 화면 기술 부모 SID 범위 오류");
                return PriestWorld.Carrier.FindContained((int)parent, 4, type, 0) != 0;
            },
            Mana = type => { RequireWorldEffectLifetime(); return energy(type); },
            InProduction = type => { RequireWorldEffectLifetime(); return WorldProduction.Contains(type); },
            Excluded = type => { RequireWorldEffectLifetime(); return excluded.Items().Contains(type); },
            Description = display.Description, Translate = display.Translate, Begin = display.Begin, Node = display.Node,
            Title = display.Title, Separator = display.Separator, Item = display.Item, Attach = display.Attach,
            Push = display.Push, Pop = display.Pop, Width = display.Width, Height = display.Height,
            Position = display.Position, Mark = display.Mark,
        };
    }
    /// <summary>현재 월드 조회와 표시 장치로 선택한 원본 지식 메뉴를 작성한다.</summary>
    /// <param name="state">호출자의 실제 화면·언어 설정이다.</param>
    /// <param name="display">번역과 Gump 작성에 쓰는 실제 표시 장치다.</param>
    /// <param name="definitions">현재 TYPE에 대응하는 실제 자산 정의다.</param>
    /// <param name="excluded">같은 건설 소유자의 현재 금지 타입 목록이다.</param>
    /// <param name="kind">Storm·World·측면 중 열 화면이다.</param>
    /// <returns>생성된 같은 Gump 토큰 목록이다.</returns>
    public List<uint> ShowKnowledge(KnowledgeMenuState state, KnowledgeMenuHooks display, IReadOnlyList<RiftTypeDefinition> definitions, RawPostPopList excluded, KnowledgeMenuKind kind)
    {
        KnowledgeMenuHooks hooks = BindKnowledgeWorldHooks(state, display, definitions, excluded);
        var types = (_surfaceStorage ?? throw new InvalidOperationException("지식 화면의 실제 표면 없음")).Types;
        return kind switch
        {
            KnowledgeMenuKind.Storm => RawKnowledgeMenu.ShowKnowledgeMenu(types, state, hooks),
            KnowledgeMenuKind.World => RawKnowledgeMenu.ShowWorldKnowledgeMenu(types, state, hooks),
            KnowledgeMenuKind.Side => RawKnowledgeMenu.ShowKnowledgeSideMenu(state, hooks),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), "지식 화면 종류 오류")
        };
    }
    /// <summary>같은 실제 연구 입력/수신/부모 통지다.</summary>
    public RawFactoryResearch WorldResearch => _worldResearch ?? throw new InvalidOperationException("호스트 시설 연구 미연결");
    /// <summary>현재 같은 Carrier 내용물 본체를 실제 통지 소비자에게 빌린다.</summary>
    public RawCarrierContentNotice WorldCarrierContent => _worldCarrierContent ?? throw new InvalidOperationException("호스트 Carrier 내용물 통지 미연결");
    /// <summary>요새 적재·연구와 같은 실제 내용물 생성/정렬 부착을 월드 소비자에게 빌린다.</summary>
    public RawContainedCreate WorldContentCreate => _fortContained ?? throw new InvalidOperationException("호스트 실제 내용물 생성 미연결");
    /// <summary>설치된 같은 연구/업그레이드 수신을 실제 공유 패킷 표에 등록한다.대여/반납은 전송 owner가 맡는다.</summary>
    public void RegisterFactoryResearchCommands(Netstorm.Net.RawPacketDispatch dispatch) => Netstorm.Net.FactoryResearchRegistration.Register(dispatch, WorldResearch);
    /// <summary>생산/AI의 현재 내용물 상태를 하나만 만들고 같은 역할/권한/진단 전역을 연결한다.</summary>
    private ContainedFinderState SessionContainedFinder
    {
        get
        {
            if (_worldProductionFinder is not null) return _worldProductionFinder;
            var finder = Gameplay.ProductionFinder;
            finder.Assertion ??= static (text, file, line) => throw new InvalidOperationException($"내용물 조회 원본 진단: {text} {file}:{line}");
            _worldProductionFinder = finder; return finder;
        }
    }
    /// <summary>초기 UI와 AI/생산이 같은 실제 장기 검색 전역을 빌린다.</summary>
    public ContainedFinderState ProductionFinder => SessionContainedFinder;
    /// <summary>생산 기능 설치 전에도 같은 실제 Player와 저장소의 링크 정리 Deck을 준비한다.</summary>
    public void PrepareNativeStatePlayerLinks()
    {
        if (_worldProductionDeck is not null) return;
        _ = BindLivePlayerWorld();
        _worldProductionDeck = new RawProductionDeck(PlayerWorld, raw => raw.Clear(),
            where => throw new InvalidOperationException($"생산 Deck 원본 진단: {where}"), storage: Gameplay.ProductionDeckStorage);
    }

    /// <summary>계산/생성/삭제를 복제하지 않고 기존 실제 Player·공장·SP·현재 장부/역할에 연결한다.</summary>
    public RawCampaignProductionBindings BuildProductionWorldDevices(CampaignProductionDevices devices)
    {
        ArgumentNullException.ThrowIfNull(devices);
        if (_worldProduction is not null) throw new InvalidOperationException("호스트 생산/연구 중복 연결");
        if (devices.ConfigInt is null || devices.Gump is null || devices.Handle is null || devices.Command is null || devices.Log is null)
            throw new ArgumentException("호스트 생산 실제 설정/UI/입력/로그 장치 누락", nameof(devices));
        _ = BindLivePlayerWorld(); RawPlayerWorld player = PlayerWorld; _ = WorldFlare;
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("호스트 생산 현재 TYPE 미연결");
        RawContainedCreate create = _fortContained ?? throw new InvalidOperationException("호스트 생산 실제 내용물 생성 미연결");
        Func<string, int> config = devices.ConfigInt; Func<uint, uint> gump = devices.Gump;
        Action<uint, uint, uint, uint> handle = devices.Handle; Action<uint, uint, uint> command = devices.Command; Action<uint, string> log = devices.Log;
        Action<uint, ReadOnlyMemory<byte>>? send = devices.Send; Action<string, uint>? help = devices.ResearchHelp;
        bool ownsNewDeck = _worldProductionDeck is null;
        var deck = _worldProductionDeck ?? new RawProductionDeck(player, raw => raw.Clear(), where => throw new InvalidOperationException($"생산 Deck 원본 진단: {where}"), storage: Gameplay.ProductionDeckStorage);
        try
        {
            var totals = new TotalMadeView(types, TotalMade, Gameplay.ProductionRestrictions,
                where => throw new InvalidOperationException($"생산 집계 원본 진단: {where}"));
            ContainedFinderState finder = SessionContainedFinder;
            var carrier = new RawCarrierPreDestroy(Pool, finder, new()
            {
                ValidateDamageable = (_, _) => throw new InvalidOperationException("생산 검색의 캐리어 파괴 검사는 별도 실제 경로가 필요합니다"),
                DamageablePre = (_, _) => throw new InvalidOperationException("생산 검색의 캐리어 파괴는 별도 실제 경로가 필요합니다"),
                DependentFound = () => throw new InvalidOperationException("생산 검색의 종속 파괴 후처리는 별도 실제 경로가 필요합니다"),
            });
            var production = new RawCampaignProductionBindings(Pool, types, TerrainBookkeeping, OwnerMode, player, carrier, create, deck, totals, finder,
                new() { Mission = () => BridgeState.Mission, FullDeck = () => Gameplay.FullDeckBox.Value,
                    FreeTechnologyType = () => Gameplay.FreeTechnologyTypeBox.Value, TempleProduct = () => GameAux.TempleProductTypeBox.Value },
                new() { ConfigInt = config, ModeAssertion = () => throw new InvalidOperationException("생산 원본 진단: inFortMode || inBattleMode") });
            RawProductionSync sync = CreateProductionSync(player, deck, carrier, create, types, finder);
            var playerNotice = new RawPlayerContentNotice(Pool, new()
            {
                CursorA = () => Sp.OffsetCurrent, CursorB = () => unchecked((uint)Sp.TrackingOffsetCurrent.Value),
                ProblemCode = Gameplay.PatchDiagnostic, FallbackCode = () => Gameplay.PatchSample.Value, MoneyChecks = Gameplay.ContentMoneyChecksBox,
                BattleShown = () => MissionPlayer.PlayerKnown, LocalPlayer = () => MissionPlayer.BattleOwner,
                HasFirstSpPool = () => Sp.FirstPoolCurrent is not null, FirstPermutation = () => Sp.Permutation[0],
                GumpFormType = () => Gameplay.GumpFormTypeBox.Value, ContentEvent = () => Gameplay.ContentEventBox.Value,
            }, new() { Money = owner => BitConverter.UInt32BitsToSingle(Sp.Get(owner)), Gump = gump, Handle = handle });
            var parentNotice = new RawContentParentNotice(Pool, NotifyProductionParentContent);
            CarrierContentNoticeHooks carrierEffects = devices.CarrierContent?.Copy() ?? new();
            carrierEffects.CheckCarrier ??= parent => { _ = PriestWorld.CheckCarrier(parent); };
            carrierEffects.TypeAt ??= FindWorldTypeAt;
            var carrierNotice = new RawCarrierContentNotice(Pool, types, new()
            {
                SavedGame = () => Gameplay.SavedGameBox.Value, LoadingDepth = () => _worldLoadingDepth,
                BombBlocked = () => Gameplay.ContentBombBlockedBox.Value, LocalOwner = () => MissionPlayer.BattleOwner,
                PriestType = () => GameAux.PriestTypeBox.Value, FreeSoundBlockerType = () => GameAux.RainWalkerTypeBox.Value,
                CameraX = () => Gameplay.ContentScreenOrigin[0], CameraY = () => Gameplay.ContentScreenOrigin[1],
            }, carrierEffects);
            var contentState = new ContentFormState { ContentType = () => Gameplay.ContentFormTypeBox.Value,
                Assertion = (text, file, line) => throw new InvalidOperationException($"내용물 부착 원본 진단: {text} {file}:{line}") };
            contentState.InBattleFlag.Bind(() => OwnerMode.Battle); contentState.CheckingLinksFlag.Bind(() => AiChecking.Read() != 0);
            PriestTakenNoticeHooks? takenDevices = devices.PriestTaken;
            RawPriestTakenNotice? taken = takenDevices is null ? null : new(Pool, () => MissionPlayer.BattleOwner, Gameplay.PriestTakenDeadlines, new()
            {
                Refresh = RefreshPriestParticipation, WallSeconds = takenDevices.WallSeconds,
                Name = takenDevices.Name, Sound = takenDevices.Sound, Tell = takenDevices.Tell,
            });
            ContentPriestNotice? captured = taken is null ? null : taken.Notify;
            // Native는 같은 장기 Form/전송/Runtime pin을 빌린다. 지역 typed 모듈만 자체 Pop/Unpop을 연결한다.
            RawSurfaceStorage? nativeFormsStorage = _surfaceStorage is { } shared && shared.UsesNativeTransmissionDevices() ? shared : null;
            var forms = nativeFormsStorage?.ContentForms() ?? new RawContentFormHost(Pool, types, parentNotice.Notice, state: contentState, captured: captured);
            if (nativeFormsStorage is null) forms.BindCurrentTypes(types);
            var detach = new RawSquidContainedUnpop(Pool, new()
            {
                ContentFormType = Gameplay.ContentFormTypeBox, GumpFormType = Gameplay.GumpFormTypeBox, UiEvent = Gameplay.ContentRemovalEventBox,
                CheckingDead = new(() => AiChecking.Read()), InMetamapMode = () => OwnerMode.Challenge, Boss = () => Gameplay.Authority.Boss,
            }, new()
            {
                Parent = sid => RawContainedLink.CommonContainedParent(Pool, sid), Previous = sid => RawContainedLink.CommonContainedPrevious(Pool, sid),
                SetPrevious = (sid, previous) => RawContainedLink.CommonContainedSetPrevious(Pool, sid, previous), ParentNotice = parentNotice.Notice,
                Command = command, Assertion = contentState.Assertion,
            });
            if (nativeFormsStorage is null)
            {
                forms.Forms.BindUnpop(new() { Detach = detach.Detach, Assertion = contentState.Assertion });
                forms.BindPop((sid, flags) => _fortFactory!.PopForm(sid, flags,
                    (form, requested) => (_worldTransmission ?? throw new InvalidOperationException("내용물 Form 실제 패킷 writer 미연결")).Pop(form, requested)));
            }
            var research = new RawFactoryResearch(Pool, types, new()
            {
                LoadingDepth = () => _worldLoadingDepth, ProductionDirty = TerrainBookkeeping.ProductionDirtyBox,
                Boss = () => Gameplay.Authority.Boss, Now = () => ProcessTime.Value, OutpostType = () => Gameplay.OutpostTypeBox.Value,
            }, new()
            {
                Find = (parent, mask, kind, ordinal) => carrier.FindContained(parent, mask, kind, ordinal), Slots = parent => production.AppendFactoryProducts(parent, 0),
                Create = create.Create, Destroy = BuildSessionDestroy("연구 내용물", PlayerProcesses), Refresh = owner => { _ = production.Refresh(owner); },
                Flare = (parent, count, ev) => WorldFlare.Spawn(parent, count, ev),
                Send = (channel, packet) => (send ?? throw new InvalidOperationException("연구 실제 채널9 운반 미연결"))(channel, packet),
                Help = (section, mode) => (help ?? throw new InvalidOperationException("연구 실제 도움말 UI 미연결(R5)"))(section, mode),
                InputLog = (parent, slots) => log(5, $"{Pool.Slot(parent)[34]}: slotsRemaining/A={slots}\n"),
                UpgradeReceive = packet => WorldFactoryUpgradeCommand.Receive(packet),
                Assertion = text => throw new InvalidOperationException($"연구 원본 진단: {text}"),
            });
            // Native 저장소는 현재 세션 본체와 외곽 Runtime 및 선택된 포획 안내를 빌린다.
            if (_surfaceStorage is { } storage && storage.UsesNativeTransmissionDevices())
            {
                // 적재 중(Runtime 미공개)에는 pin 없이 실행한다. 원문에 pin 개념이 없고 적재 중 반납 경로가 없기 때문이다.
                // 근거: `RunPinnedWorldFrame`의 같은 적재 중 무pin 실행(1.040). 적재 본체가 플래그를 true로 두는
                // 동안만 생략하고, 그 밖에는 미연결이면 원문과 같이 실패한다.
                var contentRuntime = new RawSurfaceContentBindings
                {
                    Notice = NotifyProductionParentContent,
                    Captured = captured,
                    Pin = () =>
                    {
                        if (_runtimePin is not null) return PinRuntime();
                        if (WorldLoadBypassesContentPin) return null;
                        throw new InvalidOperationException("세션의 실제 Runtime 대여 미공개");
                    },
                };
                storage.BindContentRuntime(contentRuntime); _nativeContentRuntime = contentRuntime;
            }
            _worldProductionDeck = deck; _worldProductionTotals = totals; _worldProduction = production;
            _worldProductionSync = sync; _productionCancelCursor = devices.CancelCursor;
            _worldPlayerContent = playerNotice; _worldCarrierContent = carrierNotice; _worldContentForms = forms; _worldContentDetach = detach; _worldResearch = research;
            return production;
        }
        catch { if (ownsNewDeck) deck.Dispose(); throw; }
    }
    /// <summary>현재 실제 VT+24에 해당하는 연구/Mana/Player/Carrier/다이스 본체를 실행하며 빈 통지는 상위 분배기가 처리한다.</summary>
    private void NotifyProductionParentContent(int parent, int form, uint reason)
    {
        uint entry = new RawContentParentNotice(Pool).NativeEntry(parent);
        if (entry == 0x453b50) { WorldResearch.Notice(parent, form, reason); return; }
        if (entry == 0x475220) { WorldResearch.ManaNotice(parent, form, reason); return; }
        if (entry == 0x490750) { (_worldPlayerContent ?? throw new InvalidOperationException("호스트 실제 Player 내용물 통지 미연결")).Notify(parent, (uint)form, reason); return; }
        if (entry == 0x429560) { WorldCarrierContent.Notice(parent, form, reason); return; }
        if (entry == 0x449660) { (_worldDaisContent ?? throw new InvalidOperationException("호스트 실제 다이스 내용물 통지 미연결")).Notice(parent, form, reason); return; }
        throw new InvalidOperationException($"현재 내용물 부모의 실제 가상24 미연결: 0x{entry:X8}");
    }
    /// <summary>기존 생성기를 유지하며 실제 내용물 가상 부착을 현재 설치된 정렬/통지 장치로 보낸다.</summary>
    private void AttachWorldContainedForm(int form, int parent, uint flags)
    {
        if (_worldContentForms is { } forms) forms.AttachCurrent(form, parent, flags);
        else (_fortForms ?? throw new InvalidOperationException("호스트 공통 Form 부착 미연결")).Attach(form, parent, flags);
    }
    /// <summary>현재 실제 ContentForm 가상 표만 동일 원문 Unpop/부모 제거 통지로 분배한다.</summary>
    private bool TryUnpopProductionContent(int sid)
    {
        if (_worldContentForms is not { } forms || BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid)) != 0x512208) return false;
        forms.Unpop(sid); return true;
    }
    /// <summary>프로세스 정리가 끝난 뒤 같은 실제 링크 부모를 정상 반납하고 현재 장치를 놓는다.</summary>
    private void ReleaseProductionWorld()
    {
        if (_worldProductionDeck is not { } deck) return;
        if (!deck.PlayerLinksReturnedForState) deck.ReturnPlayerLinksForState(deck.CleanupPlayerLinksForState(() => PlayerRecords));
        // 다른 세션의 대여는 지우지 않고 현재 세션의 내용물 후단만 반납한다.
        if (_nativeContentRuntime is { } contentRuntime) { _surfaceStorage!.ReleaseContentRuntime(contentRuntime); _nativeContentRuntime = null; }
        deck.Dispose(); _worldProductionDeck = null; _worldProductionTotals = null; _worldProduction = null;
        _worldProductionSync = null; _productionCancelCursor = null;
        _worldResearch = null; _worldPlayerContent = null; _worldCarrierContent = null; _worldDaisContent = null; _worldContentForms = null; _worldContentDetach = null; _worldProductionFinder = null;
    }
}
