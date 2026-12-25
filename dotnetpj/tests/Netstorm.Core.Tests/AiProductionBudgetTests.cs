using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// AI 스톰파워가 부족할 때 제품 전용 예산 관문이 상태를 바꾸지 않는지 검사하는 네임스페이스다.
namespace Netstorm.Core.Tests;

/// <summary>배치·업그레이드 예산 관문의 경계와 원본 기본 경로를 함께 확인한다.</summary>
/// <remarks>2026-12-24 2.450에서 DN-AIPROD-1로 추가했다. 웹 E2845·E2849와 같은 계약이다.</remarks>
public sealed class AiProductionBudgetTests
{
    /// <summary>배치할 시설 TYPE 번호다.</summary>
    private const uint Type = 133;

    /// <summary>지갑이 비용보다 1 적을 때만 생산 조각·차감·요청이 모두 그대로인지 확인한다.</summary>
    /// <param name="cost">TYPE 비용이다.</param>
    /// <param name="wallet">배치 직전 지갑이다.</param>
    /// <param name="enabled">제품 예산 관문의 설치 여부다. 설치하지 않으면 원본처럼 검사 없이 배치한다.</param>
    /// <param name="placed">배치되어야 하면 참이다.</param>
    [Theory]
    [InlineData(200f, 199, true, false)]
    [InlineData(200f, 200, true, true)]
    [InlineData(200f, 201, true, true)]
    [InlineData(300f, 299, true, false)]
    [InlineData(300f, 300, true, true)]
    [InlineData(200f, -50, true, false)]
    [InlineData(0f, -50, true, false)]
    [InlineData(0f, 0, true, true)]
    [InlineData(200f, 199, false, true)]
    public void PlacementGateKeepsStateWhenShort(float cost, int wallet, bool enabled, bool placed)
    {
        var pool = new RawSidPool(32768, true, null, OriginalEdition.Patch1078);
        var memory = new RawAiBrainMemory(0x45000000, bytes => bytes.Clear());
        OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        types[Type].Cost = cost;
        types[Type].Flags2 = 0x4200;
        uint brain = memory.Allocate(RawAiBrainConstructor.BytesCount);
        BinaryPrimitives.WriteInt32LittleEndian(memory.Bytes(brain).AsSpan(0x2d8), wallet);
        byte[] before = memory.Bytes(brain).ToArray();
        int looked = 0;
        int requests = 0;
        var create = new RawContainedCreate(pool, new ContainedCreateState(), new ContainedCreateHooks
        {
            Create = (_, _) => throw new InvalidOperationException("검사 외 내용물 생성"),
            NotifySurface = _ => throw new InvalidOperationException("검사 외 표면 통지"),
            Attach = (_, _, _) => throw new InvalidOperationException("검사 외 부착"),
        });
        var deployment = new RawAiDeployment(memory, pool, types, create,
            new AiDeploymentGlobals { Authority = () => true, MoveLocalBuilder = _ => { }, Now = () => 5.0 },
            new AiDeploymentHooks
            {
                Product = (_, _) => { looked++; return 0; },
                Request = _ => requests++,
                Demo = () => false,
                CanSpend = enabled
                    ? (token, type) =>
                    {
                        Assert.Equal((brain, Type), (token, type));
                        return BinaryPrimitives.ReadInt32LittleEndian(memory.Bytes(token).AsSpan(0x2d8)) >= (int)cost;
                    }
                    : null,
            });
        Assert.Equal(placed, deployment.Place(brain, Type, 1, 2, 0, 0));
        Assert.Equal(placed ? 1 : 0, looked);
        Assert.Equal(placed ? 1 : 0, requests);
        if (placed)
        {
            Assert.Equal(wallet - (int)cost, BinaryPrimitives.ReadInt32LittleEndian(memory.Bytes(brain).AsSpan(0x2d8)));
        }
        else
        {
            Assert.Equal(before, memory.Bytes(brain).ToArray());
        }
    }

    /// <summary>거절된 업그레이드는 대기열·기한을 유지하고, 허용되면 한 번 요청하며, 선결제 완료는 다시 빼지 않는다.</summary>
    /// <param name="wallet">시작 지갑이다.</param>
    /// <param name="gate">제품 판정의 설치 여부다. 설치하지 않으면 원본의 고정 예산 1199만 본다.</param>
    /// <param name="requested">판정이 허용할 때 요청이 나가야 하면 참이다.</param>
    /// <remarks>2026-12-26 2.474에서 제품 판정이 있으면 고정 예산을 함께 요구하지 않는지(지갑 800)와 원본 경계(1199/1200)를 더했다.</remarks>
    [Theory]
    [InlineData(5000, true, true)]
    [InlineData(800, true, true)]
    [InlineData(1199, false, false)]
    [InlineData(1200, false, true)]
    public void UpgradeGateQueueAndPaidCompletion(int wallet, bool gate, bool requested)
    {
        var pool = new RawSidPool(32768, true, null, OriginalEdition.Patch1078);
        var memory = new RawAiBrainMemory(0x45000000, bytes => bytes.Clear());
        OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        types[85].Cost = 800;
        int factory = pool.Allocate(SidAllocation.Client);
        pool.AllocatedBytes(factory).Clear();
        pool.AllocatedBytes(factory)[RawSidPool.TypeOffset] = 85;
        uint brain = memory.Allocate(RawAiBrainConstructor.BytesCount);
        // 생산·업그레이드 목록에 각각 네 칸의 실제 저장소를 연결한다.
        foreach (int list in new[] { 0x30c, 0x318 })
        {
            Write(memory, brain, list, unchecked((int)memory.Allocate(16)));
            Write(memory, brain, list + 4, 4);
        }
        Write(memory, brain, 0x294, 1);
        Write(memory, brain, 0x298, 1);
        Write(memory, brain, 0x2cc, 1);
        Write(memory, brain, 0x2d8, wallet);
        // 업그레이드 대기열에 시설 하나를 넣는다.
        Write(memory, unchecked((uint)Read(memory, brain, 0x318)), 0, factory);
        Write(memory, brain, 0x320, 1);
        bool allowed = false;
        int requests = 0;
        var production = new RawAiFactoryProduction(memory, pool, types, new ContainedFinderState(),
            new AiFactoryProductionGlobals { Now = () => 10.0, InvalidGraph = () => 0 },
            new AiFactoryProductionHooks
            {
                MayUpgrade = gate ? (token, sid) => { Assert.Equal((brain, factory), (token, sid)); return allowed; } : null,
                Upgrade = sid => { Assert.Equal(factory, sid); requests++; },
                Demo = () => false,
            });
        if (gate)
        {
            production.Manage(brain);
            Assert.Equal((0, 1, 0), (requests, Read(memory, brain, 0x320), Read(memory, brain, 0x5ac)));
            allowed = true;
        }
        production.Manage(brain);
        if (!requested)
        {
            Assert.Equal((0, 1, 0), (requests, Read(memory, brain, 0x320), Read(memory, brain, 0x5ac)));
            return;
        }
        Assert.Equal((1, 0), (requests, Read(memory, brain, 0x320)));
        Assert.NotEqual(0, Read(memory, brain, 0x5ac));
        production.Upgraded(brain, factory, true);
        Assert.Equal((1, wallet), (Read(memory, brain, 0x314), Read(memory, brain, 0x2d8)));
        production.Upgraded(brain, factory);
        Assert.Equal((2, wallet - 800), (Read(memory, brain, 0x314), Read(memory, brain, 0x2d8)));
    }

    /// <summary>AI 본체의 부호 있는 DWORD를 읽는다.</summary>
    private static int Read(RawAiBrainMemory memory, uint brain, int offset) => BinaryPrimitives.ReadInt32LittleEndian(memory.Bytes(brain).AsSpan(offset, 4));

    /// <summary>AI 본체의 부호 있는 DWORD를 쓴다.</summary>
    private static void Write(RawAiBrainMemory memory, uint brain, int offset, int value) => BinaryPrimitives.WriteInt32LittleEndian(memory.Bytes(brain).AsSpan(offset, 4), value);
}
