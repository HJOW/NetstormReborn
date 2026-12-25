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

    /// <summary>시설을 가진 플레이어의 현재 AI 본체를 찾는다.</summary>
    /// <param name="parent">시설 SID다.</param>
    /// <returns>소유자가 없거나 사람이면 0이다.</returns>
    /// <remarks>근거: cpppj 1577 RawCampaignSession.cpp의 AiOwnerToken이다. 2026-12-26 2.474에서 추가했다.</remarks>
    private uint AiOwnerToken(int parent)
    {
        int owner = Pool.Slot(parent)[34];
        if (owner == 0)
        {
            return 0;
        }
        if (owner >= 9)
        {
            throw new ArgumentOutOfRangeException(nameof(parent), "AI 생산 현재 owner 범위");
        }
        return BinaryPrimitives.ReadUInt32LittleEndian(PlayerRecords.AsSpan((owner * PlayerRecordStride) + 0xb0, 4));
    }

    /// <summary>AI 본체가 지금 이 TYPE의 비용을 낼 수 있는지 확인한다. 배치·업그레이드 직전에 부른다.</summary>
    /// <param name="brain">비용을 낼 AI 본체다.</param>
    /// <param name="type">배치하거나 업그레이드할 TYPE이다.</param>
    /// <returns>본체가 현재 그 플레이어의 것이고, 비용이 음수가 아니며, 지갑이 비용 이상이면 참이다.</returns>
    /// <remarks>근거: cpppj 1577 RawCampaignSession.cpp의 AiCanSpend다. 2026-12-26 2.474에서 추가했다.</remarks>
    private bool AiCanSpend(uint brain, uint type)
    {
        uint owner = BinaryPrimitives.ReadUInt32LittleEndian(AiBrainMemory.Bytes(brain).AsSpan(0x260, 4));
        if (owner is 0 or >= 9
            || BinaryPrimitives.ReadUInt32LittleEndian(PlayerRecords.AsSpan(((int)owner * PlayerRecordStride) + 0xb0, 4)) != brain)
        {
            return false;
        }
        int cost = (_fortHp ?? throw new InvalidOperationException("AI 생산 실제 비용 미연결")).TypeCostUnits(type);
        return cost >= 0 && AiBrainWallet(brain) >= cost;
    }

    /// <summary>대기 시설을 지금 업그레이드해도 되는지 실제 비용으로 확인한다. 시설 생산 본체가 부른다.</summary>
    /// <param name="brain">현재 AI 본체다.</param>
    /// <param name="parent">업그레이드할 시설 SID다.</param>
    /// <returns>같은 AI의 시설이고 요청 조건을 만족하면 참이다.</returns>
    /// <remarks>원본의 고정 예산 1200은 시설 비용보다 작을 수 있어 지갑이 음수가 됐다. 2026-12-24 2.450에서 DN-AIPROD-1로 추가했고,
    /// 2026-12-26 2.474에서 cpppj 1577의 canUpgrade와 맞춰 데모 예외를 없애고 소유자를 확인한다.</remarks>
    private bool MayAiUpgradeFactory(uint brain, int parent) => AiOwnerToken(parent) == brain && AiMayRequestUpgrade(parent);

    /// <summary>업그레이드 요청을 보내기 전에 AI의 자금과 진행 여부를 확인한다. 사람 시설은 항상 참이다.</summary>
    /// <param name="parent">업그레이드할 시설 SID다.</param>
    /// <remarks>근거: cpppj 1577 RawCampaignSession.cpp의 AiMayRequestUpgrade다. 2026-12-26 2.474에서 추가했다.</remarks>
    private bool AiMayRequestUpgrade(int parent)
    {
        uint brain = AiOwnerToken(parent);
        return brain == 0 || (AiCanSpend(brain, Pool.Slot(parent)[RawSidPool.TypeOffset]) && !WorldFactoryUpgrade.IsUpgrading(parent));
    }

    /// <summary>AI 본체의 부호 있는 현재 지갑을 읽는다.</summary>
    private int AiBrainWallet(uint brain) => BinaryPrimitives.ReadInt32LittleEndian(AiBrainMemory.Bytes(brain).AsSpan(0x2d8, 4));

    /// <summary>수신한 업그레이드 요청의 비용을 지금 뺄 수 있는지 확인한다. 사람 시설은 항상 참이다.</summary>
    /// <param name="parent">업그레이드할 시설 SID다.</param>
    /// <param name="cost">이번 수신이 뺄 비용이다.</param>
    /// <returns>진행 중이 아니고 지갑이 비용 이상이면 참이다. 자금 부족으로 거절하면 요청 대기를 치우고 시설을 생산 처리 목록으로 돌려놓는다.</returns>
    /// <remarks>요청과 수신 사이에 다른 지출이 있으면 여기서 거절된다. 2026-12-24 2.450에서 DN-AIPROD-1로 수신 앞에 추가했고,
    /// 2026-12-26 2.474에서 cpppj 1577의 AiMayReceiveUpgrade와 같은 위치·규칙으로 옮겼다.</remarks>
    private bool AiMayReceiveUpgrade(int parent, int cost)
    {
        uint brain = AiOwnerToken(parent);
        if (brain == 0)
        {
            return true;
        }
        if (PlayerProcesses.FindEvent(parent, 3) is not null)
        {
            return false; // 이미 진행 중인 업그레이드의 재수신은 비용을 다시 받지 않는다.
        }
        if (cost >= 0 && AiBrainWallet(brain) >= cost)
        {
            return true;
        }
        // 거절한 요청이 남긴 20초 예약을 모두 치운다.
        while (PlayerProcesses.FindEvent(parent, 4) is { } pending)
        {
            PlayerProcesses.Kill(pending, 0);
        }
        AiFactories.Upgraded(brain, parent, true);
        return false;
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
