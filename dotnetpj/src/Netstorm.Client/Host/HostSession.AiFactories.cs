using System.Buffers.Binary;
using Netstorm.Core.Original;

// AI 시설 생산이 실제 Player·내용물·같은 풀을 사용하도록 연결하는 네임스페이스다.
namespace Netstorm.Client.Host;

/// <summary>실제 시설 생산과 미처리·업그레이드 큐를 세션에 연결한다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 본체·풀·TYPE·내용물 상태를 빌리는 AI 시설 본체다.</summary>
    private RawAiFactoryProduction? _aiFactories;

    /// <summary>조립된 시설 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiFactoryProduction AiFactories => _aiFactories ?? throw new InvalidOperationException("AI 시설 생산 미연결");

    /// <summary>현재 Player 기술 부모·실제 생산 등록·시설 가상 레벨을 연결한다.</summary>
    /// <remarks>근거: cpppj/src/client/RawCampaignSession.cpp의 AiFactoryProductionHooks 조립이다.
    /// 2026-11-20 0.665에서 추가했다. 업그레이드 요청·완료는 후속 실제 본체에 연결한다.</remarks>
    private void BuildAiFactoryDevice(IReadOnlyList<OriginalTypeRecord> types, RawPlayerWorld player, RawAiStrategySetup strategy)
    {
        if (_aiFactories is not null)
        {
            throw new InvalidOperationException("AI 시설 생산 장치 중복 연결");
        }
        ContainedFinderState finder = _aiFinderState ?? throw new InvalidOperationException("AI 시설 내용물 조회 미연결");
        _aiFactories = new RawAiFactoryProduction(AiBrainMemory, Pool, types, finder,
            new AiFactoryProductionGlobals
            {
                Now = () => ProcessTime.Value,
                InvalidGraph = () => TerrainBookkeeping.InvalidGraph,
            },
            new AiFactoryProductionHooks
            {
                Technology = owner =>
                {
                    uint parent = player.Technology(unchecked((int)owner));
                    if (parent > ushort.MaxValue || parent >= (uint)Pool.Capacity)
                    {
                        throw new ArgumentOutOfRangeException(nameof(owner), "AI 시설 생산 현재 기술부모 SID 범위");
                    }
                    return (int)parent;
                },
                Product = strategy.FindProduct,
                AddProduct = strategy.AddProduct,
                Level = parent =>
                {
                    ReadOnlySpan<byte> raw = Pool.Slot(parent);
                    uint table = BinaryPrimitives.ReadUInt32LittleEndian(raw);
                    if (table != 0x509148u && table != 0x509210u)
                    {
                        throw new InvalidOperationException("AI 시설 가상 level80 미지원 실제 표");
                    }
                    return (uint)(raw[RawSidPool.StateOffset] >> 5);
                },
                MayUpgrade = MayAiUpgradeFactory,
                Upgrade = parent => WorldFactoryUpgradeCommand.Request(parent),
                Demo = () => _aiDemo() != 0,
                Log = (brain, action, type) => _aiRuntimeLogs.Add(brain + ":factory:" + action + ":" + type),
            });
    }

    /// <summary>대기 시설을 지금 업그레이드해도 되는지 실제 수신과 같은 비용으로 확인한다. 데모는 항상 허용한다.</summary>
    /// <param name="brain">현재 AI 본체다.</param>
    /// <param name="parent">업그레이드할 시설 SID다.</param>
    /// <returns>진행 중이 아니고 지갑이 비용 이상이면 참이다.</returns>
    /// <remarks>원본의 고정 예산 1200은 시설 비용보다 작을 수 있어 지갑이 음수가 됐다. 2026-12-24 2.450에서 DN-AIPROD-1로 추가했다.</remarks>
    private bool MayAiUpgradeFactory(uint brain, int parent)
    {
        if (_aiDemo() != 0)
        {
            return true;
        }
        int cost = AiUpgradeCost(parent);
        return !WorldFactoryUpgrade.IsUpgrading(parent) && (cost <= 0 || AiBrainWallet(brain) >= cost);
    }

    /// <summary>시설 TYPE의 현재 업그레이드 비용이다. 요청 수신이 차감하는 값과 같다.</summary>
    private int AiUpgradeCost(int parent) => (_fortHp ?? throw new InvalidOperationException("AI 시설 업그레이드 실제 비용 미연결"))
        .TypeCostUnits(Pool.Slot(parent)[RawSidPool.TypeOffset]);

    /// <summary>AI 본체의 부호 있는 현재 지갑을 읽는다.</summary>
    private int AiBrainWallet(uint brain) => BinaryPrimitives.ReadInt32LittleEndian(AiBrainMemory.Bytes(brain).AsSpan(0x2d8, 4));

    /// <summary>AI 시설의 업그레이드 수신을 비용·중복 관문에 통과시킨 뒤 원래 수신에 넘긴다.</summary>
    /// <param name="packet">업그레이드 요청 원문이다.</param>
    /// <remarks>사람 소유·데모·챌린지와 원본이 무시하는 요청은 원래 수신을 그대로 쓴다.
    /// 근거: webpj raw-campaign-session-factories.js #receiveUpgrade(E2850). 2026-12-24 2.450에서 DN-AIPROD-1로 추가했다.</remarks>
    private void ReceiveFactoryUpgrade(ReadOnlyMemory<byte> packet)
    {
        ReadOnlySpan<byte> bytes = packet.Span;
        if (bytes.Length >= 8 && bytes[6] == 0 && bytes[7] == 1 && !OwnerMode.Challenge && _aiDemo() == 0)
        {
            int parent = BinaryPrimitives.ReadUInt16LittleEndian(bytes.Slice(4, 2));
            ReadOnlySpan<byte> raw = Pool.Slot(parent);
            int owner = raw[34];
            IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("AI 시설 업그레이드 현재 TYPE 미연결");
            uint type = raw[RawSidPool.TypeOffset];
            bool factory = type < (uint)types.Count && (types[(int)type].Flags2 & 0x4000u) != 0;
            uint brain = owner is > 0 and < 9 ? BinaryPrimitives.ReadUInt32LittleEndian(PlayerRecords.AsSpan(owner * 0xb4 + 0xb0)) : 0;
            if ((raw[RawSidPool.StateOffset] & 3) == 0 && factory && brain != 0)
            {
                if (PlayerProcesses.FindEvent(parent, 3) is not null)
                {
                    return; // 이미 진행 중인 업그레이드의 재수신은 비용을 다시 받지 않는다.
                }
                int cost = AiUpgradeCost(parent);
                if (cost > 0 && AiBrainWallet(brain) < cost)
                {
                    // 거절한 요청이 남긴 20초 예약을 모두 치운다.
                    while (PlayerProcesses.FindEvent(parent, 4) is { } pending)
                    {
                        PlayerProcesses.Kill(pending, 0);
                    }
                    AiFactories.DeferUpgrade(brain, parent);
                    return;
                }
            }
        }
        WorldFactoryUpgradeCommand.Receive(packet);
    }

    /// <summary>현재 owner1..8의 실제 brain에 시설 관리를 실행한다. brain 부재는 효과 없이 거짓이다.</summary>
    /// <remarks>근거: cpppj RawCampaignSession.cpp의 ManageAiFactories다. 전체 매 프레임 순서는 후속에서 연결한다.</remarks>
    public bool ManageAiFactories(uint owner)
    {
        if (owner < 1 || owner > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(owner), "AI 시설 생산 소유자는 1..8이어야 합니다.");
        }
        if (!AiBrains.TryGetValue(owner, out uint brain))
        {
            return false;
        }
        AiFactories.Manage(brain);
        return true;
    }
}
