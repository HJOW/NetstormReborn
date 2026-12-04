using Netstorm.Core.Original;

// 기존 Fort의 실제 Objects/Money/Badges/Technology를 같은 Session/Client 수명에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>같은 실제 모듈·selector·현재 Technology stream 수명을 보유하는 네 자식 입구다. 생성은 적재를 실행하지 않는다.</summary>
public sealed class HostExistingFortChildren
{
    /// <summary>World가 제공한 같은 Pool의 Objects 로더를 현재 stream reader에 연결한다.</summary>
    private readonly Action<uint> _objects;
    /// <summary>현재 모드/Template를 선택한 뒤 실제 Money 본체를 실행한다.</summary>
    private readonly Action<uint> _money;
    /// <summary>현재 고정this의 Badges를 같은 장기 장부에 읽는다.</summary>
    private readonly Action<uint> _badges;
    /// <summary>현재 Technology의 원문 부모/stream/변환표/실제 UI 순서를 실행한다.</summary>
    private readonly Action<uint> _technology;
    /// <summary>같은 Pool을 공유하는 다른 Session의 자식 혼합을 거부할 실제 owner다.</summary>
    internal HostSession Owner { get; }
    /// <summary>네 자식이 조립될 때 빌린 실제 Object 로더다.</summary>
    internal RawFortObjectLoad ObjectLoader { get; }
    /// <summary>현재 Session/Object와 네 실제 자식 수명을 함께 보유한다.</summary>
    internal HostExistingFortChildren(HostSession owner, RawFortObjectLoad loader, Action<uint> objects, Action<uint> money, Action<uint> badges, Action<uint> technology)
    {
        Owner = owner; ObjectLoader = loader; _objects = objects; _money = money; _badges = badges; _technology = technology;
    }
    /// <summary>고정 슬롯의 실제 원시 Objects를 읽는다.</summary>
    public void LoadObjects(uint slot) => _objects(slot);
    /// <summary>고정 슬롯의 실제 Money를 읽는다.</summary>
    public void LoadMoney(uint slot) => _money(slot);
    /// <summary>고정 슬롯의 실제 Badges를 읽는다.</summary>
    public void LoadBadges(uint slot) => _badges(slot);
    /// <summary>고정 슬롯의 실제 Technology를 읽고 선택된 랭크 UI를 갱신한다.</summary>
    public void LoadTechnology(uint slot) => _technology(slot);
    /// <summary>지형/Graph/현재 Template 장치를 보존하고 네 자식만 실제 입구로 바꾼다. World 적재·완료 표시는 실행하지 않는다.</summary>
    public FortWorldLoadHooks Bind(FortWorldLoadHooks source)
    {
        ArgumentNullException.ThrowIfNull(source); FortWorldLoadHooks result = source.Clone();
        result.Objects = (_, slot) => LoadObjects(slot); result.Money = (_, slot) => LoadMoney(slot);
        result.Badges = (_, slot) => LoadBadges(slot); result.Technology = (_, slot) => LoadTechnology(slot);
        return result;
    }
}

/// <summary>CPP MakeExistingFortChildren의 같은 모듈/현재 selector/stream 수명 조립이다.</summary>
public sealed partial class HostSession
{
    /// <summary>두 실제 로더와 closure가 함께 보유할 현재 고정this/Technology 반환 stream이다.</summary>
    private sealed class ExistingFortChildState
    {
        /// <summary>Money wrapper 직전에 현재 savedGame/known/difficulty/manager를 동기화한다.</summary>
        public readonly FortMoneyState Money = new();
        /// <summary>Meta wrapper 경계의 현재 고정this/owner/변환표 존재다.</summary>
        public readonly FortMetaLoadState Meta = new();
        /// <summary>고정this 선택이며 다른 자식의 현재 owner와 구별한다.</summary>
        public uint Slot;
        /// <summary>TypeNames가 manager.current를 바꿔도 유지하는 실제 Technology 반환 수명이다.</summary>
        public TemplateWriteStream Technology;
    }

    /// <summary>실제 장기 Badges/변환표와 같은 Pool의 World 로더를 빌려 기존 Fort 자식을 조립한다. 미설치 UI는 선택된 원문 위치에서 실패한다.</summary>
    public HostExistingFortChildren BuildExistingFortChildren(RawFortObjectLoad objects, FortBadgesGlobalsOwner badges,
        FortTypeConversionStorage conversion, Action? refreshSp, Action? refreshTechnologyUi)
    {
        RequireNativeFortStreamLifetime(); ArgumentNullException.ThrowIfNull(objects); ArgumentNullException.ThrowIfNull(badges); ArgumentNullException.ThrowIfNull(conversion);
        if (!ReferenceEquals(objects.Pool(), Pool)) throw new ArgumentException("기존 Editor child 실제 Pool 불일치", nameof(objects));
        var state = new ExistingFortChildState();
        SquidRewardState reward = _surfaceStorage is { } storage && storage.UsesNativeTransmissionDevices() ? storage.RewardState() : RewardState;
        var money = new RawFortMoneyLoad(Pool.Edition, reward, TerrainBookkeeping, PlayerRecords,
            () => { RequireNativeFortStreamLifetime(); return _islandLoadingDepth.Value; }, value => _islandLoadingDepth.Value = value,
            state.Money, Sp, new()
            {
                Assertion = line => throw new InvalidOperationException($"Fort Money 원문 진단:{line}"), LoadingDepthChanged = SetWorldLoadingDepth,
                RefreshSp = () => (refreshSp ?? throw new InvalidOperationException("Fort Money 실제 SP 표시갱신 미연결"))(),
            });
        var meta = new RawFortMetaLoad(Pool, badges.RecordsMemory(),
            () => { RequireNativeFortStreamLifetime(); return _islandLoadingDepth.Value; }, value => _islandLoadingDepth.Value = value,
            state.Meta, new()
            {
                Assertion = line => throw new InvalidOperationException($"Fort Meta 원문 진단:{line}"), LoadingDepthChanged = SetWorldLoadingDepth,
                TechnologyParent = () => new Sid(checked((ushort)FortContentSid(PlayerWorld.CurrentTechnology()))),
                PrepareTypeNames = () => { PrepareFortTypeNames(state.Slot, conversion); state.Meta.HasTypeConversion = conversion.Current() != 0; },
                Contents = (parent, stream, flags, relaxed) =>
                {
                    ReadFortContents(parent.Value, state.Technology, conversion, flags, relaxed ? 1u : 0u);
                    state.Meta.HasTypeConversion = conversion.Current() != 0;
                },
                ReleaseTypeConversion = () =>
                {
                    uint current = conversion.Current(); if (current != 0) conversion.Release(current);
                    conversion.Current() = 0; state.Meta.HasTypeConversion = false;
                },
                RefreshTechnologyUi = () => (refreshTechnologyUi ?? throw new InvalidOperationException("Fort 실제 Chat 랭크prefix 갱신 미연결"))(),
            });
        // 각 selector는 본문 깊이/진단보다 먼저 현재 고정this와 실제 Client 값을 읽는다.
        void SelectMeta(uint slot)
        {
            RequireNativeFortStreamLifetime();
            if (slot >= 9) throw new ArgumentOutOfRangeException(nameof(slot), "기존 Editor Meta 실제9슬롯 범위");
            state.Slot = slot; state.Meta.TemplatePresent = EditorTemplateManager(slot) != 0;
            state.Meta.TemplateSlot = unchecked((int)slot); state.Meta.LocalOwner = unchecked((int)MissionPlayer.TemplateOwner);
            state.Meta.HasTypeConversion = conversion.Current() != 0;
        }
        return new(this, objects,
            slot => ReadFortObjectStreams(objects, slot, conversion),
            slot =>
            {
                RequireNativeFortStreamLifetime(); state.Money.TemplatePresent = EditorTemplateManager(slot) != 0;
                state.Money.EconomyBlocked = Gameplay.SavedGameBox.Value; state.Money.ClientActive = MissionPlayer.PlayerKnown != 0;
                state.Money.Difficulty = BattleOptions[0x0e]; money.LoadSelected(() => Templates.SelectMoney(slot));
            },
            slot => { SelectMeta(slot); meta.LoadBadgesSelected(() => Templates.SelectBadges(state.Slot)); },
            slot =>
            {
                SelectMeta(slot);
                meta.LoadTechnologySelected(() =>
                {
                    FortMetaStream stream = Templates.SelectTechnology(state.Slot); state.Technology = Templates.CurrentWriteStream(state.Slot); return stream;
                });
            });
    }
}
