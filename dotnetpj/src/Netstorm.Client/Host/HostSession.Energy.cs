using Netstorm.Core.Original;
using Netstorm.Client.Mission;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

// 같은 세션 풀·TYPE·공급 목록·동맹에서 배치 에너지 판정을 실행한다.
public sealed partial class HostSession
{
    /// <summary>같은 세션 공급원·선택·동맹·반경으로 조립한 배치 에너지 본체다. 비어 있으면 미조립이다.</summary>
    private RawEnergySupply? _energySupply;
    /// <summary>실제 Native 공급 본체가 이번 세션을 빌린 상태다.</summary>
    private bool _nativeEnergyWorld;

    /// <summary>같은 세션 공급 판정의 현재 원문 전역이다.</summary>
    public EnergySupplyState EnergyState => Gameplay.Energy;

    /// <summary>커서·생산·Builder의 마지막 선택 목록이다. 수집이 30칸으로 다시 쓴다.</summary>
    public RawPostPopList EnergySelected { get; } = new() { Entries = new uint[RawEnergySupplyLimits.SourceCapacity] };

    /// <summary>실제 입력 경로가 공급 판정을 요청하는 같은 세션 에너지 본체다.</summary>
    public RawEnergySupply EnergySupply { get { if (_nativeEnergyWorld) RequireNativeEnergyWorld(); return _energySupply ?? throw new InvalidOperationException("세션 에너지 본체 미연결"); } }

    /// <summary>같은 세션 풀·공급 목록·동맹으로 배치 에너지 본체를 연결한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 188개여야 한다.</param>
    /// <param name="requirement">현재 TYPE의 실제 mana 바이트다.</param>
    /// <param name="providerEntry">현재 가상 표의 실제+a0 주소다. 비어 있으면 실제 83표 분배를 쓴다.</param>
    /// <remarks>2026-11-26 1.055에서 SL-3b 에너지 결선용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 1322행의 energySupply 조립이다. 공급 목록·동맹·반경은 실제 세션 값이며 요구 문자열은 호출자가 공급한다.</remarks>
    public void BuildEnergyDevices(IReadOnlyList<OriginalTypeRecord> types, Func<uint, string> requirement, Func<uint, uint>? providerEntry = null)
    {
        ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(requirement);
        if (_energySupply is not null) throw new InvalidOperationException("세션 에너지 장치 중복 연결");
        EnergyState.UserCheat = Gameplay.UserCheat.Value;
        _energySupply = new RawEnergySupply(Pool, types, SidLists.Providers, EnergySelected,
            Gameplay.PlayerRecords.Alliances, Gameplay.WorldCells.Value, EnergyState,
            new EnergySupplyHooks { ProviderEntry = providerEntry ?? RawEnergySupply.EnergyProviderEntry, Requirement = requirement });
    }

    /// <summary>실제 TYPE/AST와 장기 Client 상태·현재 역할 및 지도 한계를 같은 Native 공급 본체에 결합한다.</summary>
    public void BuildNativeEnergyWorldDevices(IReadOnlyList<RiftTypeDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions); RequireWorldEffectLifetime();
        if (_energySupply is not null) throw new InvalidOperationException("실제 에너지 장치 중복 연결");
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("실제 에너지 저장소 미연결");
        if (!storage.UsesNativeTransmissionDevices() || storage.Source() is not IRawSurfaceSpellAssetSource source || !ReferenceEquals(definitions, source.Definitions)) throw new ArgumentException("에너지의 같은 Native TYPE/AST 필요", nameof(definitions));
        Func<uint, string> requirement = AiTypeRequiredEnergy.BindAiTypeRequiredEnergy(storage.Types, definitions);
        var reads = new EnergySupplyReads
        {
            LifetimeCheck = RequireNativeEnergyWorld,
            Editor = () => { RequireNativeEnergyWorld(); return Gameplay.World.Editor; },
            Special = () => { RequireNativeEnergyWorld(); return MissionPlayer.Special; },
            Mission = () => { RequireNativeEnergyWorld(); return WorldGlobals.MissionPost ? 1u : 0u; },
            UserCheat = () => { RequireNativeEnergyWorld(); return Gameplay.UserCheat.Value; },
            MapLimit = () => { RequireNativeEnergyWorld(); return Gameplay.WorldCells.Value; },
        };
        var body = new RawEnergySupply(Pool, storage.Types, SidLists.Providers, EnergySelected, Gameplay.PlayerRecords.Alliances,
            Gameplay.WorldCells.Value, EnergyState, new() { ProviderEntry = RawEnergySupply.EnergyProviderEntry, Requirement = requirement }, reads);
        _energySupply = body; _nativeEnergyWorld = true;
    }
    /// <summary>실제 Session과 공급 본체의 현재 대여를 함께 확인한다.</summary>
    private void RequireNativeEnergyWorld()
    {
        RequireWorldEffectLifetime(); if (!_nativeEnergyWorld || _energySupply is null) throw new InvalidOperationException("실제 에너지 장치 미설치");
    }
    /// <summary>장기 Client 상태를 보존하고 이번 Native 공급 본체만 반납한다.</summary>
    private void ReleaseNativeEnergyWorld()
    {
        if (_nativeEnergyWorld) { _nativeEnergyWorld = false; _energySupply = null; }
    }

    /// <summary>실제 공급원을 모아 공급 문자를 만든다. 입력 경로의 Collect 호출자다.</summary>
    public string CollectEnergy(float x, float y, uint type, uint owner, int theme = -1) => EnergySupply.Collect(x, y, type, owner, theme);

    /// <summary>실제 공급 문자를 요구 문자에 대응시킨다. 입력 경로의 Match 호출자다.</summary>
    public uint MatchEnergy(ref string available, string required, out string remainder, int theme = -1) => EnergySupply.Match(ref available, required, out remainder, theme);

    /// <summary>실제 배치 허용을 판정한다. 입력 경로의 Evaluate 호출자다.</summary>
    public uint EvaluateEnergy(float x, float y, uint type, uint owner, out string output) => EnergySupply.Evaluate(x, y, type, owner, out output);

    /// <summary>실제 공급 목록을 앞에서부터 소비한다. 입력 경로의 TakeSource 호출자다.</summary>
    public uint TakeEnergySource() => EnergySupply.TakeSource();

    /// <summary>실제 공급원을 가까운 순으로 다시 보관한다. 입력 경로의 SortSources 호출자다.</summary>
    public void SortEnergySources(string demand, float x, float y) => EnergySupply.SortSources(demand, x, y);
}
