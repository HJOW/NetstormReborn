using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionAiRuntimeTests 형식이 있다.
namespace Netstorm.Client.Tests;

// AI 런타임 세션 결선(준비·전략·통지·등록·전체 프레임 장치와 PrepareAi·InitializeAi)을 검사하는 클래스다.
// 2026-11-19 0.650에서 R4-5 AI 런타임 결선용으로 추가했다.
// 근거: cpppj src/client/RawCampaignSession.cpp 461~462행의 PrepareAi·InitializeAi와 2831~2870행의 통지·등록 조립이다.
public sealed class HostSessionAiRuntimeTests
{
    /// <summary>실제 자료로 장면을 만든다. 적재·틱 없이 풀은 비워 둔다.</summary>
    /// <returns>세션과 같은 실제 TYPE 표다.</returns>
    private static (HostSession Session, IReadOnlyList<OriginalTypeRecord> Types) BuildScene()
    {
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        IReadOnlyList<RiftTypeDefinition> definitions = MissionFortLoad.LoadTypeDefinitions(startup.Files);
        session.FillWorldFrames(definitions);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        byte[] shpRaw = startup.Files.ReadAllBytes("d/_shapes.shp");
        var shapes = TerrainDisplayShapes.Build(definitions, new ShapeDatabase(shpRaw));
        session.BuildTerrainPopDevices(table.Types, shapes);
        session.BuildFortObjectDevices(table.Types, session.WorldFrames);
        session.BuildIslandPostPopDevices(table.Types, session.WorldFrames);
        session.BuildPlayerWorldHooks();
        session.BuildTerrainBinding(table.Types, session.TerrainDiagnostics, new IslandRuntimeHooks
        {
            SetResidenceOwner = (_, _) => { },
            Assertion = _ => { },
        });
        session.BuildRegionOwnershipDevices(table.Types, () => 1u);
        return (session, table.Types);
    }

    /// <summary>값을 리틀 엔디언으로 바이트에 쓴다. 0.650에서 추가했다.</summary>
    private static void Put(Span<byte> bytes, int offset, uint value)
    {
        // 낮은 바이트부터 네 바이트를 쓰는 반복문이다.
        for (int index = 0; index < 4; index++)
        {
            bytes[offset + index] = (byte)(value >> (index * 8));
        }
    }

    /// <summary>AI 본체를 세션 메모리에 확보하고 소유자에 등록한다. 0.650에서 추가했다.</summary>
    private static uint PrepareBrain(HostSession session, uint owner)
    {
        uint brain = session.AiBrainMemory.Allocate(RawAiBrainConstructor.BytesCount);
        session.AiBrains[owner] = brain;
        Put(session.AiBrainMemory.Bytes(brain), 0x260, owner);
        Put(session.PlayerRecords, ((int)owner * 180) + 0xb0, brain); // 제품처럼 플레이어 기록에도 본체를 등록한다(2.474).
        return brain;
    }

    /// <summary>런타임 장치가 모두 연결된다.</summary>
    [Fact]
    public void AiRuntimeDevicesAreBuilt()
    {
        (HostSession session, _) = BuildScene();
        Assert.NotNull(session.AiPreparation);
        Assert.NotNull(session.AiStrategySetup);
        Assert.NotNull(session.AiObjects);
        Assert.NotNull(session.AiWorld);
        Assert.NotNull(session.AiRuntime);
        Assert.NotNull(session.AiCollectors);
        Assert.NotNull(session.AiDrySpots);
        Assert.NotNull(session.AiCarriers);
        Assert.NotNull(session.AiPriests);
        Assert.NotNull(session.AiWallet);
        Assert.NotNull(session.AiBuildChoice);
        Assert.NotNull(session.AiResourceChoice);
        Assert.NotNull(session.AiMovement);
        Assert.Same(session.Sp, session.AiEconomy.Store);
        Assert.Same(session.Pool, session.AiFactories.Pool);
    }

    /// <summary>실제 풀의 명시 0 슬롯을 준비한다. 게임 생성 효과 대신 검사 입력을 만드는 함수다.</summary>
    private static int EmptySlot(HostSession session, byte type)
    {
        int sid = session.Pool.Allocate(SidAllocation.Client);
        session.Pool.AllocatedBytes(sid).Clear();
        session.Pool.AllocatedBytes(sid)[10] = type;
        return sid;
    }

    /// <summary>현재 Player 기술·known 내용물·시설 큐를 같은 메모리에 준비한다.</summary>
    private static (uint Brain, int Technology, int Factory) PrepareFactoryBrain(HostSession session, IReadOnlyList<OriginalTypeRecord> types, uint owner)
    {
        uint brain = PrepareBrain(session, owner);
        int technology = EmptySlot(session, 0);
        int factory = EmptySlot(session, 85);
        session.Pool.AllocatedBytes(factory)[34] = (byte)owner; // 업그레이드 판정이 시설의 실제 소유자를 읽는다(2.474).
        // 실제 연결기가 방문할 기존 기술 조각은 원본 생성자로 가상표·링크 배치를 준비한다.
        int known = new RawSquidFactory(session.Pool, types).CreateContained(2u);
        Put(session.Pool.AllocatedBytes(factory), 0, 0x509148);
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(known).Slice(18, 2), 100);
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(known).Slice(20, 2), 4);
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(technology).Slice(6, 2), (ushort)known);
        types[100].Theme = types[85].Theme;
        types[100].Flags2 &= ~0x800u;
        session.MissionPlayer.PlayerKnown = 1;
        session.MissionPlayer.BattleOwner = 1;
        Put(session.PlayerRecords, (int)owner * 180 + 0x9c, (uint)technology);
        byte[] body = session.AiBrainMemory.Bytes(brain);
        Put(body, 0x294, (uint)factory);
        Put(body, 0x298, 7);
        Put(body, 0x2cc, 1);
        Put(body, 0x2d8, 1200);
        Put(body, 0x228, BitConverter.SingleToUInt32Bits(1.25f));
        uint pending = session.AiBrainMemory.Allocate(16);
        Put(body, 0x30c, pending);
        Put(body, 0x310, 4);
        Put(body, 0x314, 1);
        Put(session.AiBrainMemory.Bytes(pending), 0, (uint)factory);
        Put(body, 0x318, session.AiBrainMemory.Allocate(16));
        Put(body, 0x31c, 4);
        session.ProcessTime.Value = 10;
        return (brain, technology, factory);
    }

    /// <summary>brain 없는 시설 관리는 실제 난수·풀을 바꾸지 않고 범위 밖 owner를 거부한다.</summary>
    [Fact]
    public void FactoriesWithoutBrainPreserveRandomAndRejectInvalidOwner()
    {
        (HostSession session, _) = BuildScene();
        uint before = session.Game.State();
        Assert.False(session.ManageAiFactories(2));
        Assert.Equal(before, session.Game.State());
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ManageAiFactories(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ManageAiFactories(9));
    }

    /// <summary>실제 전략·내용물 생성기로 생산을 넣고 비로컬 AI일 때 기술 부모에도 teleport 항목을 만든다.</summary>
    [Theory]
    [InlineData(1u, 0)]
    [InlineData(2u, 1)]
    public void FactoriesRegisterActualProductsAndDeadline(uint owner, int teleports)
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        (uint brain, int technology, int factory) = PrepareFactoryBrain(session, types, owner);
        Put(session.AiBrainMemory.Bytes(brain), 0xb00, 1);
        Assert.True(session.ManageAiFactories(owner));
        Assert.Equal(1, session.AiFactories.CountProducts(factory));
        Assert.Equal(teleports, RawContainedFinder.CountContained(session.Pool, new ContainedFinderState(), technology, 8, 100));
        byte[] body = session.AiBrainMemory.Bytes(brain);
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x314, 4)));
        Assert.Equal(11.25, BitConverter.UInt64BitsToDouble(BinaryPrimitives.ReadUInt64LittleEndian(body.AsSpan(0x5a8, 8))));
        Assert.Contains(session.AiRuntimeLogs, text => text.Contains(":factory:AddedProduct:100"));
        // 같은 시각 재호출은 생각 기한을 통과하지 못하므로 실제 생산을 중복하지 않는다.
        Assert.True(session.ManageAiFactories(owner));
        Assert.Equal(1, session.AiFactories.CountProducts(factory));
    }

    /// <summary>실제 시설 아닌 가상표를 level80으로 해석하지 않으며 큐·생산을 보존한다.</summary>
    [Fact]
    public void FactoriesRejectUnsupportedVirtualLevelBeforeAdding()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        (uint brain, _, int factory) = PrepareFactoryBrain(session, types, 2);
        Put(session.Pool.AllocatedBytes(factory), 0, 0x12345678);
        Assert.Throws<InvalidOperationException>(() => session.ManageAiFactories(2));
        Assert.Equal(0, session.AiFactories.CountProducts(factory));
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x314, 4)));
    }

    /// <summary>업그레이드 실제 요청 미연결은 명시 오류이며 대기 큐·기한을 소비하지 않는다.</summary>
    [Fact]
    public void FactoriesSelectedUpgradeKeepsQueueUntilRealCommandIsConnected()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        (uint brain, _, int factory) = PrepareFactoryBrain(session, types, 2);
        byte[] body = session.AiBrainMemory.Bytes(brain);
        Put(body, 0x314, 0);
        Put(body, 0x320, 1);
        uint queue = BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x318, 4));
        Put(session.AiBrainMemory.Bytes(queue), 0, (uint)factory);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.ManageAiFactories(2));
        Assert.Contains("업그레이드 미연결", error.Message); // 2.450부터 진행 여부 관문이 요청보다 먼저 실제 장치를 요구한다.
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x320, 4)));
        Assert.Equal(0ul, BinaryPrimitives.ReadUInt64LittleEndian(body.AsSpan(0x5a8, 8)));
    }

    /// <summary>brain 없는 수집자 관리는 실제 난수를 소비하지 않고 범위 밖 owner를 거부한다.</summary>
    [Fact]
    public void CollectorsWithoutBrainPreserveRandomAndRejectInvalidOwner()
    {
        (HostSession session, _) = BuildScene();
        uint before = session.Game.State();
        Assert.False(session.ManageAiCollectors(2));
        Assert.Equal(before, session.Game.State());
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ManageAiCollectors(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ManageAiCollectors(9));
    }

    /// <summary>신전이 없으면 수집자 본체는 어떤 하위도 호출하지 않고 몸체를 바꾸지 않는다.</summary>
    [Fact]
    public void CollectorsGateClosedSkipsAllHooks()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 2);
        uint before = session.Game.State();
        Assert.True(session.ManageAiCollectors(2));
        Assert.Equal(before, session.Game.State());
        Assert.Empty(session.AiRuntimeLogs);
        Assert.Empty(session.AiRuntimeDiagnostics);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x5a8, 8)));
    }

    /// <summary>범위 밖 소유자 조회는 원문 진단 뒤 거짓으로 빠져 비행 선택을 건너뛴다.</summary>
    [Fact]
    public void CollectorsEnemyOutOfRangeRecordsDiagnosticAndSkips()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 2);
        int enemy = session.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
        session.Pool.AllocatedBytes(enemy).Clear();
        Put(session.AiBrainMemory.Bytes(brain), 0x294, 1u);
        Put(session.AiBrainMemory.Bytes(brain), 0x298, 7u);
        Put(session.AiBrainMemory.Bytes(brain), 0x248, 0x100u);
        Put(session.AiBrainMemory.Bytes(brain), 0x38c, 0u);
        Put(session.AiBrainMemory.Bytes(brain), 0x388, 1u);
        Put(session.AiBrainMemory.Bytes(brain), 0x28c, 1u);
        Put(session.AiBrainMemory.Bytes(brain), 0x2a0, unchecked((uint)enemy));
        Put(session.AiBrainMemory.Bytes(brain), 0x5a8, 0u);
        Put(session.AiBrainMemory.Bytes(brain), 0x264, 9u);
        Put(session.AiBrainMemory.Bytes(brain), 0x2cc, 1u);
        session.ProcessTime.Value = 10;
        session.Game.SetState(1);
        Assert.True(session.ManageAiCollectors(2));
        Assert.Equal(["assert:enemyPlayerId != INVALID_PLAYER_ID"], session.AiRuntimeDiagnostics);
        // 생각 기한·난수는 원문 순서대로 한 번만 소비하고 0x2cc 차단 뒤에 멈춘다.
        Assert.Equal(65542u, session.Game.State());
    }

    /// <summary>brain이 없으면 부족 좌표 스캔은 0이고 범위 밖 owner는 거부한다.</summary>
    [Fact]
    public void DrySpotsWithoutBrainReturnZeroAndRejectInvalidOwner()
    {
        (HostSession session, _) = BuildScene();
        Assert.Equal(0u, session.RecheckAiDrySpots(2));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.RecheckAiDrySpots(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.RecheckAiDrySpots(9));
    }

    /// <summary>빈 부족 좌표 목록은 스캔 하위를 호출하지 않고 0을 돌려준다.</summary>
    [Fact]
    public void DrySpotsEmptyListScansNothing()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 2);
        Assert.Equal(0u, session.RecheckAiDrySpots(2));
        Assert.Empty(session.AiRuntimeLogs);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>부족 좌표 스캔은 실제 공급 본체로 에너지를 승인하고 명시 거부 없이 0을 돌려준다.</summary>
    /// <remarks>공급원이 비어 요구가 비면 성공해도 TYPE 0이라 0을 돌려주고, 요구가 있으면 실패로 0을 돌려준다. 두 경우 모두 명시 거부와 진단이 없다.</remarks>
    [Fact]
    public void DrySpotsEnergyUsesRealSupplyWithoutThrow()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 2);
        uint backing = session.AiBrainMemory.Allocate(12);
        Put(session.AiBrainMemory.Bytes(brain), 0xae4, backing);
        Put(session.AiBrainMemory.Bytes(brain), 0xae0, 1u);
        Put(session.AiBrainMemory.Bytes(brain), 0xae8, 0u);
        Put(session.AiBrainMemory.Bytes(brain), 0xaec, 2u);
        Assert.Equal(0u, session.RecheckAiDrySpots(2));
        Assert.Empty(session.AiRuntimeLogs);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>b00이 꺼진 부족 좌표 통지는 로그를 남기지 않고 켜지면 종류·주인·가짜 여부를 남긴다.</summary>
    [Fact]
    public void DryNoticeGateAndFormat()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 2);
        Put(session.AiBrainMemory.Bytes(brain), 0x260, 2u);
        Put(session.AiBrainMemory.Bytes(brain), 0xb00, 0u);
        session.LogAiDrySpotNote(brain, 99u, false);
        Assert.Equal(["99:AI2: Killed Dry Spot"], session.AiRuntimeLogs);
        session.LogAiDrySpotNote(brain, 99u, true);
        Assert.Equal(["99:AI2: Killed Dry Spot", "99:AI2: Killed Fake Dry Spot"], session.AiRuntimeLogs);
    }

    /// <summary>brain 목록 기록을 실제 backing에 쓴다. 운반 호출자용으로 추가했다.</summary>
    private static void WriteBrainList(HostSession session, uint brain, int at, uint[] values, uint capacity = 8)
    {
        uint pointer = session.AiBrainMemory.Allocate((int)capacity * 4);
        // 명시 입력 순서만 기록하는 반복문이다.
        for (int index = 0; index < values.Length; index++)
        {
            Put(session.AiBrainMemory.Bytes(pointer), index * 4, values[index]);
        }

        Put(session.AiBrainMemory.Bytes(brain), at, pointer);
        Put(session.AiBrainMemory.Bytes(brain), at + 4, capacity);
        Put(session.AiBrainMemory.Bytes(brain), at + 8, (uint)values.Length);
    }

    /// <summary>brain이 없으면 운반 행동은 거짓으로 돌아가고 범위 밖 owner를 거부한다.</summary>
    [Fact]
    public void CarriersWithoutBrainPreserveRandomAndRejectInvalidOwner()
    {
        (HostSession session, _) = BuildScene();
        uint before = session.Game.State();
        Assert.False(session.ManageAiCarriers(2));
        Assert.Equal(before, session.Game.State());
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ManageAiCarriers(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ManageAiCarriers(9));
    }

    /// <summary>빈 운반 목록은 어떤 하위도 호출하지 않고 몸체를 바꾸지 않는다.</summary>
    [Fact]
    public void CarriersEmptyListsDoNothing()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 2);
        uint before = session.Game.State();
        Assert.True(session.ManageAiCarriers(2));
        Assert.Equal(before, session.Game.State());
        Assert.Empty(session.AiRuntimeLogs);
        Assert.Empty(session.AiRuntimeDiagnostics);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x6d0, 4)));
    }

    /// <summary>정지 운반자에 닿으면 실제 참여 판정에서 거짓으로 빠져 조용히 끝난다.</summary>
    /// <remarks>2026-12-10 1.976에서 R6-live4c9 참여 상태 결선용으로 갱신했다. 경로 조회는 실제 이동에 위임되어 0을 돌려주고 참여 상태는 실제 적 사제 판정에서 거짓으로 빠져 수집 없이 끝난다.</remarks>
    [Fact]
    public void CarriersEnemyAvailableDelegatesAndSkips()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        uint brain = PrepareBrain(session, 2);
        int carrier = session.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
        session.Pool.AllocatedBytes(carrier).Clear();
        session.Pool.AllocatedBytes(carrier)[10] = 1;
        types[1].Flags2 &= ~0x200000u;
        WriteBrainList(session, brain, 0x2dc, [unchecked((uint)carrier)]);
        int enemy = session.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
        session.Pool.AllocatedBytes(enemy).Clear();
        Put(session.AiBrainMemory.Bytes(brain), 0x248, 0x100u);
        Put(session.AiBrainMemory.Bytes(brain), 0x388, 10u);
        Put(session.AiBrainMemory.Bytes(brain), 0x2a0, unchecked((uint)enemy));
        Put(session.AiBrainMemory.Bytes(brain), 0x264, 2u);
        Assert.True(session.ManageAiCarriers(2));
        Assert.Empty(session.AiRuntimeLogs);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>genus 조건에 맞는 TYPE을 고른다. 사제 genus가 없는 비행 TYPE 등을 고를 때 쓴다.</summary>
    /// <param name="types">같은 실제 PATCH188 TYPE 표다.</param>
    /// <param name="any">모두 있어야 하는 genus 비트다.</param>
    /// <param name="none">하나도 없어야 하는 genus 비트다.</param>
    /// <returns>조건에 맞는 첫 TYPE 번호며 없으면 -1이다.</returns>
    private static int FindCarrierType(IReadOnlyList<OriginalTypeRecord> types, uint any, uint none)
    {
        // genus 포함·제외 조건을 순서대로 검사하는 반복문이다.
        for (int index = 0; index < types.Count; index++)
        {
            if ((types[index].Flags2 & any) == any && (types[index].Flags2 & none) == 0)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>최대 HP가 있어 취약 판정이 참이 되는 TYPE을 고른다.</summary>
    /// <param name="types">같은 실제 PATCH188 TYPE 표다.</param>
    /// <returns>HP 보유 첫 TYPE 번호며 없으면 -1이다.</returns>
    private static int FindHealthyType(IReadOnlyList<OriginalTypeRecord> types)
    {
        // HP 0인 빈 TYPE을 건너뛰고 첫 실제 HP 보유 TYPE을 고르는 반복문이다.
        for (int index = 0; index < types.Count; index++)
        {
            if (types[index].MaxHitPoints >= 2)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>포획 운반자의 대상 이동은 실제 이동 본체의 대상 갈래로 넘긴다.</summary>
    /// <remarks>2026-12-10 1.979에서 R6-live4c12 운반 이동 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2972행의 carriers target 조립이다.
    /// Boss 참에서는 희생 0 대상 이동이 접근 갈래 뒤 같은 경로 전역 미설치에서 멈춘다(1.990 이동 대상 결선, 1.991 갱신).</remarks>
    [Fact]
    public void CarriersTargetDelegatesToMovement()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        uint brain = PrepareBrain(session, 2);
        int flying = FindCarrierType(types, 0x20000u, 0x200000u);
        Assert.True(flying >= 0 && flying <= 255);
        int carrier = EmptySlot(session, unchecked((byte)flying));
        WriteBrainList(session, brain, 0x2dc, [unchecked((uint)carrier)]);
        int healthy = FindHealthyType(types);
        Assert.True(healthy >= 0 && healthy <= 255);
        int enemy = EmptySlot(session, unchecked((byte)healthy));
        Put(session.AiBrainMemory.Bytes(brain), 0x248, 0x100u);
        Put(session.AiBrainMemory.Bytes(brain), 0x388, 10u);
        Put(session.AiBrainMemory.Bytes(brain), 0x264, 2u);
        Put(session.AiBrainMemory.Bytes(brain), 0x2a0, unchecked((uint)enemy));
        session.PlayerRecords[2 * 180 + 0x50] |= 0x22;
        session.ProcessTime.Value = 10;
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.ManageAiCarriers(2));
        Assert.Contains("PathStartState", error.Message);
    }

    /// <summary>너겟을 든 비서버 운반자의 포획은 실제 집기 요청으로 넘긴다.</summary>
    /// <remarks>2026-12-10 1.992에서 R6-live4c25 하역 요청 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2972행의 carriers dropRequest 조립이다.
    /// Boss 거짓에서는 실제 너겟 개수·첫 결정 뒤 같은 집기 월드 미설치에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void CarriersDropRequestDelegatesToRealCarrierDrop()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        session.Gameplay.Authority.Boss = false;
        uint brain = PrepareBrain(session, 2);
        int flying = FindCarrierType(types, 0x20000u, 0x200000u);
        Assert.True(flying >= 0 && flying <= 255);
        int carrier = EmptySlot(session, unchecked((byte)flying));
        int nugget = EmptySlot(session, 6);
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(nugget).Slice(18, 2), unchecked((ushort)session.GameAux.NuggetTypeBox.Value));
        session.Pool.AllocatedBytes(nugget)[20] |= 0x20;
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(carrier).Slice(6, 2), (ushort)nugget);
        WriteBrainList(session, brain, 0x2dc, [unchecked((uint)carrier)]);
        int healthy = FindHealthyType(types);
        Assert.True(healthy >= 0 && healthy <= 255);
        int enemy = EmptySlot(session, unchecked((byte)healthy));
        Put(session.AiBrainMemory.Bytes(brain), 0x248, 0x100u);
        Put(session.AiBrainMemory.Bytes(brain), 0x388, 10u);
        Put(session.AiBrainMemory.Bytes(brain), 0x264, 2u);
        Put(session.AiBrainMemory.Bytes(brain), 0x2a0, unchecked((uint)enemy));
        session.PlayerRecords[2 * 180 + 0x50] |= 0x22;
        session.ProcessTime.Value = 10;
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.ManageAiCarriers(2));
        Assert.Contains("Cast/Drop", error.Message);
    }

    /// <summary>비서버 배치는 실제 커서 로컬 건설로 넘긴다.</summary>
    /// <remarks>2026-12-10 1.996에서 R6-live4c29 로컬 배치 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2889행의 deployment localPlace 조립이다.
    /// 서버가 아니면 실제 전개 뒤 같은 커서 로컬 건설 미설치에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void DeploymentPlaceDelegatesToRealCursorLocal()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        session.Gameplay.Authority.Server = false;
        session.MissionPlayer.PlayerKnown = 1;
        uint brain = PrepareBrain(session, 2);
        Put(session.AiBrainMemory.Bytes(brain), 0x2d8, 1000000u); // 자금 관문을 지나 배치 갈래에 닿게 한다(2.474).
        int technology = EmptySlot(session, 1);
        Put(session.PlayerRecords, 2 * 180 + 0x9c, unchecked((uint)technology));
        int gun = -1;
        // Flags2에 제외 비트가 없는 타입을 발사기 시험 대상으로 찾는다.
        for (int index = 0; index < types.Count; index++)
        {
            if ((types[index].Flags2 & 0x70000u) == 0 && (types[index].Flags2 & 0x4200u) == 0 && (types[index].Flags2 & 0x800u) == 0)
            {
                gun = index;
                break;
            }
        }

        Assert.True(gun >= 0 && gun <= 255);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiDeployment.Place(brain, unchecked((uint)gun), 50f, 50f, 0u, 2));
        Assert.Contains("커서 로컬 건설", error.Message);
    }

    /// <summary>범위 밖 소유자의 귀환 선택은 물리 SID 검사에서 멈춘다.</summary>
    /// <remarks>2026-12-10 1.994에서 R6-live4c27 접근 귀환 선택 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3860~3866행의 귀환 선택 조립이다.
    /// 검사 장면에는 경로 월드가 없어도 소유자 범위 검사는 실제 본체에서 먼저 수행됨을 고정한다.</remarks>
    [Fact]
    public void CarrierChoiceRejectsOutOfRangeOwner()
    {
        (HostSession session, _) = BuildScene();
        int parent = EmptySlot(session, 0);
        session.Pool.AllocatedBytes(parent)[34] = 9;
        Assert.Throws<ArgumentOutOfRangeException>(() => session.AiCarrierChoice.ChooseReturn(new Sid(unchecked((ushort)parent))));
    }

    /// <summary>후보가 없어도 이동 속성은 실제 경로 메타에서 읽는다.</summary>
    /// <remarks>2026-12-10 1.994에서 R6-live4c27 접근 귀환 선택 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3860~3866행의 귀환 선택 조립이다.
    /// 검사 장면에는 경로 월드가 없으므로 빈 목록도 실제 이동 속도 조회 앞에서 같은 경로 메타 미설치에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void CarrierChoiceReadsMovementThroughRealMetadata()
    {
        (HostSession session, _) = BuildScene();
        int parent = EmptySlot(session, 0);
        session.Pool.AllocatedBytes(parent)[34] = 2;
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiCarrierChoice.ChooseReturn(new Sid(unchecked((ushort)parent))));
        Assert.Contains("BuildAiCarrierChoiceDevice", error.Message);
    }

    /// <summary>귀환점이 있으면 유효성 검사는 실제 도착 갈래로 넘긴다.</summary>
    /// <remarks>2026-12-10 1.994에서 R6-live4c27 접근 귀환 선택 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3860~3866행의 귀환 선택 조립이다.
    /// 검사 장면에는 경로 월드가 없으므로 실제 귀환점 뒤 같은 도착 갈래 미설치에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void CarrierChoiceValidatesHomeThroughRealArrival()
    {
        (HostSession session, _) = BuildScene();
        int parent = EmptySlot(session, 0);
        session.Pool.AllocatedBytes(parent)[34] = 2;
        int home = EmptySlot(session, 1);
        BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(2 * 0xb4 + 0x7c, 4), (uint)home);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiCarrierChoice.ChooseReturn(new Sid(unchecked((ushort)parent))));
        Assert.Contains("PathCarrierArrival", error.Message);
    }

    /// <summary>이동 효과의 귀환 선택은 실제 귀환 선택 본체로 넘긴다.</summary>
    /// <remarks>2026-12-10 1.995에서 R6-live4c28 접근 귀환 이동 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3870행의 effects carrier 조립이다.
    /// 검사 장면에는 경로 월드가 없으므로 빈 목록도 실제 이동 속도 조회 앞에서 같은 경로 메타 미설치에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void MotionChooseReturnDelegatesToRealChoice()
    {
        (HostSession session, _) = BuildScene();
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        HostMotionEffects effects = session.BuildMotionRootEffects(MissionFortLoad.LoadTypeDefinitions(startup.Files));
        int parent = EmptySlot(session, 133);
        session.Pool.AllocatedBytes(parent)[34] = 2;
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => effects.Carrier.ChooseReturn!(parent));
        Assert.Contains("BuildAiCarrierChoiceDevice", error.Message);
    }

    /// <summary>이동 효과의 귀환 이동은 실제 운반 대상 본체로 넘긴다.</summary>
    /// <remarks>2026-12-10 1.995에서 R6-live4c28 접근 귀환 이동 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3877행의 effects carrier 조립이다.
    /// 검사 장면에는 경로 월드가 없으므로 실제 귀환 발자국 뒤 같은 경로 시작 앞에서 실제 경로 전역 미설치에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void MotionGoReturnDelegatesToRealTarget()
    {
        (HostSession session, _) = BuildScene();
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        HostMotionEffects effects = session.BuildMotionRootEffects(MissionFortLoad.LoadTypeDefinitions(startup.Files));
        int parent = EmptySlot(session, 133);
        int place = EmptySlot(session, 133);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => effects.Carrier.GoReturn!(parent, place));
        Assert.Contains("PathStartState", error.Message);
    }

    /// <summary>이동 효과의 간헐천 이동은 실제 운반 대상 본체로 넘긴다.</summary>
    /// <remarks>2026-12-10 1.995에서 R6-live4c28 접근 귀환 이동 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3878행의 effects carrier 조립이다.
    /// 검사 장면에는 경로 월드가 없으므로 실제 간헐천 발자국 뒤 같은 경로 시작 앞에서 실제 경로 전역 미설치에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void MotionGoGeyserDelegatesToRealTarget()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        HostMotionEffects effects = session.BuildMotionRootEffects(MissionFortLoad.LoadTypeDefinitions(startup.Files));
        int geyserType = -1;
        // 간헐천 플래그를 가진 타입 번호를 찾는다.
        for (int index = 0; index < types.Count; index++)
        {
            if ((types[index].Flags2 & 0x10000000u) != 0)
            {
                geyserType = index;
                break;
            }
        }

        Assert.True(geyserType >= 0 && geyserType <= 255);
        int parent = EmptySlot(session, 133);
        int geyser = EmptySlot(session, unchecked((byte)geyserType));
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => effects.Carrier.GoGeyser!(parent, geyser));
        Assert.Contains("PathStartState", error.Message);
    }

    /// <summary>이동 효과의 포획 요청은 실제 집기 요청으로 넘긴다.</summary>
    /// <remarks>2026-12-10 1.997에서 R6-live4c30 운반 포획 요청 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3870행의 effects carrier 조립이다.
    /// 검사 장면에는 집기 월드가 없으므로 같은 운반체 집기 미설치에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void MotionPickupDelegatesToRealCarrierPickup()
    {
        (HostSession session, _) = BuildScene();
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        HostMotionEffects effects = session.BuildMotionRootEffects(MissionFortLoad.LoadTypeDefinitions(startup.Files));
        int carrier = EmptySlot(session, 133);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => effects.Carrier.Pickup!(carrier));
        Assert.Contains("집기", error.Message);
    }

    /// <summary>대상이 모두 살아 있으면 경로 재확인은 조용히 끝난다.</summary>
    /// <remarks>2026-12-10 1.999에서 R6-live4c32 경로 재확인 결선용으로 추가했다.
    /// 근거: cpppj o/RawPathRetarget.cpp의 Update다.
    /// 빈 이동 경로에서는 어떤 실제 하위도 호출하지 않음을 고정한다.</remarks>
    [Fact]
    public void MotionRetargetSkipsWithoutDeadTargets()
    {
        (HostSession session, _) = BuildScene();
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        HostMotionEffects effects = session.BuildMotionRootEffects(MissionFortLoad.LoadTypeDefinitions(startup.Files));
        var runtime = new RawPathRuntime(OriginalEdition.Patch1078);
        effects.Path.Retarget!(runtime, 0);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>죽은 귀환 대상은 실제 사제 Carrier 내용물 조회로 넘긴다.</summary>
    /// <remarks>2026-12-10 1.999에서 R6-live4c32 경로 재확인 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 3889행의 pathRetarget 조립이다.
    /// 검사 장면에는 사제 월드가 없으므로 같은 실제 사제 월드 미설치에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void MotionRetargetFindsThroughRealPriestCarrier()
    {
        (HostSession session, _) = BuildScene();
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        HostMotionEffects effects = session.BuildMotionRootEffects(MissionFortLoad.LoadTypeDefinitions(startup.Files));
        int target = EmptySlot(session, 1);
        session.Pool.AllocatedBytes(target)[11] |= 2;
        var runtime = new RawPathRuntime(OriginalEdition.Patch1078);
        runtime.SetTargets(0, unchecked((uint)target));
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => effects.Path.Retarget!(runtime, 0));
        Assert.Contains("사제 월드", error.Message);
    }

    /// <summary>전략 파인더의 사전 파괴 검증은 실제 사제 Carrier로 넘긴다.</summary>
    /// <remarks>2026-12-10 1.998에서 R6-live4c31 전략 파인더 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp의 전략 조립이 쓰는 priests Carrier 공유다.
    /// 검사 장면에는 사제 월드가 없으므로 같은 실제 사제 월드 미설치에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void StrategyFinderValidatesThroughRealPriestCarrier()
    {
        (HostSession session, _) = BuildScene();
        int target = EmptySlot(session, 133);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiStrategyFinder.Validate(target, 0));
        Assert.Contains("사제 월드", error.Message);
    }

    /// <summary>전략 파인더의 사전 파괴는 자산이 아니면 실제 하위 전에 멈춘다.</summary>
    /// <remarks>2026-12-10 1.998에서 R6-live4c31 전략 파인더 결선용으로 추가했다.
    /// 근거: cpppj o/RawCarrierPreDestroy.cpp의 Validate 게이트다.
    /// 자산 TYPE이 아니면 같은 원문 상태·타입 오류에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void StrategyFinderPreDestroyRejectsNonAsset()
    {
        (HostSession session, _) = BuildScene();
        int target = EmptySlot(session, 1);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiStrategyFinder.PreDestroy(target, 0));
        Assert.Contains("자산 상태", error.Message);
    }

    /// <summary>전략 종속 통지 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.005에서 R6-live4c38 전략 파인더 종속 통지 결선용으로 추가했다.
    /// 근거: 원본 00485e40의 인자 없는 전역 보충 부모다.
    /// 같은 세션 종속 통지 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void StrategyDependentNoticeBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildScene();
        Assert.Throws<ArgumentNullException>(() => session.BindAiStrategyDependentNotice(null!));
        session.BindAiStrategyDependentNotice(() => { });
        Assert.Throws<InvalidOperationException>(() => session.BindAiStrategyDependentNotice(() => { }));
    }

    /// <summary>전략 종속 통지는 바인딩 전에는 멈추고 바인딩 뒤에는 같은 장치에 넘어간다.</summary>
    /// <remarks>2026-12-13 2.005에서 R6-live4c38 전략 파인더 종속 통지 결선용으로 추가했다.
    /// 근거: 원본 00485e40의 인자 없는 전역 보충 부모다.
    /// 전략 파인더 갈고리와 같은 세션 진입점을 공유하므로 파인더 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void StrategyDependentNoticeUsesBoundDevice()
    {
        (HostSession session, _) = BuildScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.NotifyAiStrategyDependent());
        Assert.Contains("종속 통지", error.Message);
        int noticed = 0;
        session.BindAiStrategyDependentNotice(() => noticed++);
        session.NotifyAiStrategyDependent();
        Assert.Equal(1, noticed);
    }

    /// <summary>사제 종속 통지 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.006에서 R6-live4c39 통지 나머지 결선용으로 추가했다.
    /// 근거: 원본 00485e40의 인자 없는 전역 보충 부모다.
    /// 같은 세션 사제 종속 통지 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void PriestDependentNoticeBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildScene();
        Assert.Throws<ArgumentNullException>(() => session.BindPriestDependentNotice(null!));
        session.BindPriestDependentNotice(() => { });
        Assert.Throws<InvalidOperationException>(() => session.BindPriestDependentNotice(() => { }));
    }

    /// <summary>사제 종속 통지는 바인딩 전에는 멈추고 바인딩 뒤에는 같은 장치에 넘어간다.</summary>
    /// <remarks>2026-12-13 2.006에서 R6-live4c39 통지 나머지 결선용으로 추가했다.
    /// 근거: 원본 00485e40의 인자 없는 전역 보충 부모다.
    /// 사제 월드 갈고리와 같은 세션 진입점을 공유하므로 사제 월드 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void PriestDependentNoticeUsesBoundDevice()
    {
        (HostSession session, _) = BuildScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.NotifyPriestDependent());
        Assert.Contains("너겟 보충", error.Message);
        int noticed = 0;
        session.BindPriestDependentNotice(() => noticed++);
        session.NotifyPriestDependent();
        Assert.Equal(1, noticed);
    }

    /// <summary>이동 송신 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.007에서 R6-live4c40 이동 송신 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 2963행의 hooks send 조립이다.
    /// 같은 세션 수송 송신 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void MoveSendRequestBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildScene();
        Assert.Throws<ArgumentNullException>(() => session.BindAiMoveSendRequest(null!));
        session.BindAiMoveSendRequest((_, _) => { });
        Assert.Throws<InvalidOperationException>(() => session.BindAiMoveSendRequest((_, _) => { }));
    }

    /// <summary>이동 송신은 바인딩 전에는 멈추고 바인딩 뒤에는 같은 대상·패킷으로 넘어간다.</summary>
    /// <remarks>2026-12-13 2.007에서 R6-live4c40 이동 송신 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 2963행의 hooks send 조립이다.
    /// 이동 송신 갈고리와 같은 세션 진입점을 공유하므로 이동 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void MoveSendRequestUsesBoundDevice()
    {
        (HostSession session, _) = BuildScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.SendAiMoveRequest(9, new byte[] { 1, 2, 3 }));
        Assert.Contains("송신", error.Message);
        int actualTarget = -1;
        byte[] actualPacket = Array.Empty<byte>();
        session.BindAiMoveSendRequest((target, packet) => { actualTarget = target; actualPacket = packet; });
        byte[] packet = new byte[] { 1, 2, 3 };
        session.SendAiMoveRequest(9, packet);
        Assert.Equal(9, actualTarget);
        Assert.Equal(packet, actualPacket);
    }

    /// <summary>배치 송신 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.008에서 R6-live4c41 배치 송신 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 2889행의 deployment request 조립이다.
    /// 같은 세션 배치 송신 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void DeploySendRequestBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildScene();
        Assert.Throws<ArgumentNullException>(() => session.BindAiDeploySendRequest(null!));
        session.BindAiDeploySendRequest(_ => { });
        Assert.Throws<InvalidOperationException>(() => session.BindAiDeploySendRequest(_ => { }));
    }

    /// <summary>배치 송신은 바인딩 전에는 멈추고 바인딩 뒤에는 같은 요청으로 넘어간다.</summary>
    /// <remarks>2026-12-13 2.008에서 R6-live4c41 배치 송신 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 2889행의 deployment request 조립이다.
    /// 배치 송신 갈고리와 같은 세션 진입점을 공유하므로 전개 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void DeploySendRequestUsesBoundDevice()
    {
        (HostSession session, _) = BuildScene();
        var request = new ConstructionConfirmRequest(60u, 11f, 12f, 1u, 0u, 2u, 0u, 0u, 0u, 0u);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.SendAiDeployRequest(request));
        Assert.Contains("송신", error.Message);
        ConstructionConfirmRequest actual = default;
        session.BindAiDeploySendRequest(received => { actual = received; });
        session.SendAiDeployRequest(request);
        Assert.Equal(request, actual);
    }

    /// <summary>비서버 대상 이동은 실제 이동 본체를 거쳐 바인딩된 송신에 넘어간다.</summary>
    /// <remarks>2026-12-13 2.009에서 R6-live4c42 tick 부착 전제조건 재대조용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 2963행의 hooks send 조립이다.
    /// 2.000 고정(수송 요청에서 멈춤) 뒤 바인딩되면 발자국·접근점 뒤 같은 대상·패킷이 넘어가고 이름 단계에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void MoveSendReachesBoundDeviceThroughTarget()
    {
        (HostSession session, _) = BuildScene();
        session.Gameplay.Authority.Boss = false;
        uint brain = PrepareBrain(session, 2);
        int actor = EmptySlot(session, 133);
        int target = EmptySlot(session, 133);
        int actualTarget = -1;
        byte[] actualPacket = Array.Empty<byte>();
        session.BindAiMoveSendRequest((destination, packet) => { actualTarget = destination; actualPacket = packet; });
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiMovement.ToTarget(brain, new Sid(unchecked((ushort)actor)), new Sid(unchecked((ushort)target)), 0));
        Assert.DoesNotContain("수송 요청", error.Message);
        Assert.Equal(9, actualTarget);
        Assert.Equal(18, actualPacket.Length);
    }

    /// <summary>비서버 좌표 이동은 실제 이동 본체를 거쳐 바인딩된 송신에 넘어간다.</summary>
    /// <remarks>2026-12-13 2.009에서 R6-live4c42 tick 부착 전제조건 재대조용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 2963행의 hooks send 조립이다.
    /// 2.000 고정(수송 요청에서 멈춤) 뒤 바인딩되면 같은 대상·패킷이 넘어가고 이름 단계에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void MoveSendReachesBoundDeviceThroughPoint()
    {
        (HostSession session, _) = BuildScene();
        session.Gameplay.Authority.Boss = false;
        uint brain = PrepareBrain(session, 2);
        int actor = EmptySlot(session, 133);
        int actualTarget = -1;
        byte[] actualPacket = Array.Empty<byte>();
        session.BindAiMoveSendRequest((destination, packet) => { actualTarget = destination; actualPacket = packet; });
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiMovement.ToPoint(brain, new Sid(unchecked((ushort)actor)), new RawPathPoint(10f, 20f), 0));
        Assert.DoesNotContain("수송 요청", error.Message);
        Assert.Equal(9, actualTarget);
        Assert.Equal(18, actualPacket.Length);
    }

    /// <summary>붙잡힌 사제를 든 운반자의 좌표 이동은 실제 이동 본체의 시작 갈래로 넘긴다.</summary>
    /// <remarks>2026-12-10 1.979에서 R6-live4c12 운반 이동 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2971행의 carriers point 조립이다.
    /// Boss 참에서는 좌표 이동이 같은 종류별 시작 앞에서 실제 경로 전역 미설치에서 멈춘다(1.990 이동 시작 결선, 1.991 갱신).</remarks>
    [Fact]
    public void CarriersPointDelegatesToMovement()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        uint brain = PrepareBrain(session, 2);
        int flying = FindCarrierType(types, 0x20000u, 0x200000u);
        Assert.True(flying >= 0 && flying <= 255);
        int carrier = EmptySlot(session, unchecked((byte)flying));
        int priest = FindCarrierType(types, 0x200000u, 0u);
        Assert.True(priest >= 0 && priest <= 255);
        int prisoner = EmptySlot(session, 6);
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(carrier).Slice(6, 2), unchecked((ushort)prisoner));
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(prisoner).Slice(18, 2), unchecked((ushort)priest));
        session.Pool.AllocatedBytes(prisoner)[20] |= 0x20;
        WriteBrainList(session, brain, 0x384, [unchecked((uint)carrier)]);
        int healthy = FindHealthyType(types);
        Assert.True(healthy >= 0 && healthy <= 255);
        int dais = EmptySlot(session, unchecked((byte)healthy));
        Put(session.AiBrainMemory.Bytes(brain), 0x2a4, unchecked((uint)dais));
        session.ProcessTime.Value = 10;
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.ManageAiCarriers(2));
        Assert.Contains("PathStartState", error.Message);
    }

    /// <summary>다리 전략 뇌를 준비한다. 전진·연장 갈래 진입용으로 추가했다.</summary>
    /// <param name="session">같은 실제 본체 세션이다.</param>
    /// <param name="owner">다리를 부릴 AI 소유자다.</param>
    /// <returns>살아 있는 실제 본체 토큰이다.</returns>
    private static uint PrepareBridgeStrategyBrain(HostSession session, uint owner)
    {
        uint brain = PrepareBrain(session, owner);
        int temple = EmptySlot(session, 1);
        Put(session.AiBrainMemory.Bytes(brain), 0x294, unchecked((uint)temple));
        Put(session.AiBrainMemory.Bytes(brain), 0x298, 0u);
        Put(session.AiBrainMemory.Bytes(brain), 0x248, 0x1000u);
        Put(session.AiBrainMemory.Bytes(brain), 0x2d4, 4u);
        Put(session.AiBrainMemory.Bytes(brain), 0xaf0, BitConverter.SingleToUInt32Bits(100f));
        Put(session.AiBrainMemory.Bytes(brain), 0xaf4, BitConverter.SingleToUInt32Bits(100f));
        session.MissionPlayer.PlayerKnown = 1;
        session.ProcessTime.Value = 10;
        return brain;
    }

    /// <summary>연결점이 없으면 다리 전진은 실제 후보 시작점 탐색을 지나 조용히 끝난다.</summary>
    /// <remarks>2026-12-10 1.982에서 R6-live4c15 경로 전진·연장 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2911~2936행의 AiBridgePath 팩토리와 bridges advance 조립이다.
    /// 시작점이 없어 후보 탐색이 무효를 돌려주면 참으로 끝나고 좌표가 그대로 남는다.</remarks>
    [Fact]
    public void BridgesAdvanceWithoutStartPointFinishesQuietly()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBridgeStrategyBrain(session, 2);
        session.AiBridgeStrategies.Update(brain);
        Assert.Equal(BitConverter.SingleToUInt32Bits(100f), BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0xaf0, 4)));
        Assert.Equal(BitConverter.SingleToUInt32Bits(100f), BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0xaf4, 4)));
        Assert.Empty(session.AiRuntimeLogs);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>탐색 단계에서는 다리 연장이 실제 후보 탐색을 한 단계 진행한다.</summary>
    /// <remarks>2026-12-10 1.982에서 R6-live4c15 경로 전진·연장 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2911~2936행의 AiBridgePath 팩토리와 bridges extend 조립이다.
    /// 탐색 갈래가 열리면 상태가 다음 단계로 넘어가고 진행 기한이 1로 선다.</remarks>
    [Fact]
    public void BridgesExtendInSearchStateAdvancesOneStep()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBridgeStrategyBrain(session, 2);
        Put(session.AiBrainMemory.Bytes(brain), 0x3d0, BitConverter.SingleToUInt32Bits(100f));
        Put(session.AiBrainMemory.Bytes(brain), 0x3d4, BitConverter.SingleToUInt32Bits(100f));
        Put(session.AiBrainMemory.Bytes(brain), 0x5f0, 3u);
        session.AiBridgeStrategies.Update(brain);
        Assert.Equal(4u, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x5f0, 4)));
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x3d8, 4)));
        Assert.Equal(BitConverter.SingleToUInt32Bits(100f), BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0xaf0, 4)));
        Assert.Empty(session.AiRuntimeLogs);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>이동 프로세스가 없는 운반자의 목표 조회는 실제 경로 TargetA/B 조회를 거쳐 멈춘다.</summary>
    /// <remarks>2026-12-10 1.981에서 R6-live4c14 목표 조회 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2958행의 AiCarrierTargets와 2973행의 carriers targets 조립이다.
    /// 경로 Form이 있으나 프로세스가 없으면 원문처럼 미연결에서 멈춘다.</remarks>
    [Fact]
    public void CarriersTargetsWithoutProcessStopsAtLookup()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        uint brain = PrepareBrain(session, 2);
        int flying = FindCarrierType(types, 0x20000u, 0x200000u);
        Assert.True(flying >= 0 && flying <= 255);
        int carrier = EmptySlot(session, unchecked((byte)flying));
        int child = EmptySlot(session, 42);
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(carrier).Slice(6, 2), unchecked((ushort)child));
        WriteBrainList(session, brain, 0x2dc, [unchecked((uint)carrier)]);
        int temple = EmptySlot(session, 1);
        Put(session.AiBrainMemory.Bytes(brain), 0x294, unchecked((uint)temple));
        Put(session.AiBrainMemory.Bytes(brain), 0x298, 0u);
        session.ProcessTime.Value = 10;
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.ManageAiCarriers(2));
        Assert.Contains("이동 프로세스", error.Message);
    }

    /// <summary>사라진 운반자의 통지는 실제 경로 TargetA/B 조회에서 빈 쌍으로 조용히 끝난다.</summary>
    /// <remarks>2026-12-10 1.981에서 R6-live4c14 목표 조회 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2841행의 objects carrierTargets 조립이다.
    /// 경로 Form이 없으면 원문처럼 0/0을 돌려주고 생성 로그 뒤에 진단이 남지 않는다.</remarks>
    [Fact]
    public void NoticesRemovalLooksUpRealCarrierTargets()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        uint brain = PrepareBrain(session, 2);
        int flying = FindCarrierType(types, 0x20000u, 0x200000u);
        Assert.True(flying >= 0 && flying <= 255);
        int carrier = EmptySlot(session, unchecked((byte)flying));
        Put(session.PlayerRecords, 2 * 180 + 0xb0, brain);
        session.AiObjects.Notice(2, carrier, false);
        Assert.Single(session.AiRuntimeLogs);
        Assert.Contains(":Built:", session.AiRuntimeLogs[0]);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>총기 group 평가에서는 실제 총 표적 월드 조회를 호출한다.</summary>
    /// <remarks>2026-12-10 1.983에서 R6-live4c16 총 검색 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2980행의 scores gun 조립이다.
    /// 검사 장면에는 총 표적 월드가 없으므로 실제 장치 미설치에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void TargetsGunDelegatesToWorldGunTarget()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        uint brain = PrepareBrain(session, 2);
        int gun = -1;
        // 그룹 0 또는 1이면서 제외 플래그가 없는 발사 유닛 타입을 찾는다.
        for (int index = 0; index < types.Count; index++)
        {
            if ((types[index].Group == 0 || types[index].Group == 1)
                && (types[index].Flags2 & 0x800u) == 0
                && (types[index].Flags2 & 0x4000000u) == 0)
            {
                gun = index;
                break;
            }
        }

        Assert.True(gun >= 0 && gun <= 255);
        Sid target = new(0);
        var point = new RawPathPoint(50f, 50f);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiDropEvaluation.Evaluate(brain, unchecked((uint)gun), point, 2, ref target));
        Assert.Contains("실제 총 표적 미설치", error.Message);
    }

    /// <summary>지상 group 평가에서는 실제 지상 검색 본체 조회를 호출한다.</summary>
    /// <remarks>2026-12-10 1.989에서 R6-live4c22 지상 검색 세션 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2979행의 scores ground 조립이다.
    /// 검사 장면에는 총 표적 월드가 없으므로 실제 장치 미설치에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void TargetsGroundDelegatesToRealGroundDevice()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 2);
        Sid target = new(0);
        var point = new RawPathPoint(50f, 50f);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiDropTargets.Ground(brain, 40u, point, ref target));
        Assert.Contains("실제 총 표적 미설치", error.Message);
    }

    /// <summary>장애물 수집 평가에서는 실제 장애물 수집 본체 조회를 호출한다.</summary>
    /// <remarks>2026-12-10 1.989에서 R6-live4c22 장애물 검색 세션 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2980행의 scores blockers 조립이다.
    /// 검사 장면에는 총 표적 월드가 없으므로 실제 장치 미설치에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void BlockersCollectDelegatesToRealBlockerDevice()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 2);
        Sid target = new(0);
        var point = new RawPathPoint(50f, 50f);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiDropTargets.Blockers(brain, 40u, point, 2, ref target));
        Assert.Contains("실제 총 표적 미설치", error.Message);
    }

    /// <summary>좌표 이동에서는 같은 종류별 실제 경로 시작을 호출한다.</summary>
    /// <remarks>2026-12-10 1.990에서 R6-live4c23 이동 시작 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3019~3024행의 StartMotion이다.
    /// 검사 장면에는 경로 월드가 없으므로 같은 종류별 분기 앞에서 실제 경로 전역 미설치에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void MovementStartDispatchesToRealPathStart()
    {
        (HostSession session, _) = BuildScene();
        session.Gameplay.Authority.Boss = true;
        uint brain = PrepareBrain(session, 2);
        int actor = EmptySlot(session, 133);
        var point = new RawPathPoint(50f, 50f);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiMovement.ToPoint(brain, new Sid(unchecked((ushort)actor)), point, 0));
        Assert.Contains("PathStartState", error.Message);
    }

    /// <summary>대상 이동에서는 실제 운반 대상 본체의 접근을 호출한다.</summary>
    /// <remarks>2026-12-10 1.990에서 R6-live4c23 이동 대상 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2963행의 hooks target 조립이다.
    /// 검사 장면에는 경로 월드가 없으므로 실제 접근·발자국 뒤 같은 종류별 시작 앞에서 실제 경로 전역 미설치에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void MovementTargetDelegatesToRealCarrierTarget()
    {
        (HostSession session, _) = BuildScene();
        session.Gameplay.Authority.Boss = true;
        uint brain = PrepareBrain(session, 2);
        int actor = EmptySlot(session, 133);
        int target = EmptySlot(session, 133);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiMovement.ToTarget(brain, new Sid(unchecked((ushort)actor)), new Sid(unchecked((ushort)target)), 0));
        Assert.Contains("PathStartState", error.Message);
    }

    /// <summary>희생 이동에서는 실제 희생 요청 본체의 내용물 제거·의식 명령을 호출한다.</summary>
    /// <remarks>2026-12-10 1.990에서 R6-live4c23 이동 의식 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignRitual.inc</c> 148~160행의 희생 요청 조립이다.
    /// 검사 장면의 빈 다이스에서는 실제 내용물 제거·의식 명령 뒤 같은 Dais 본체의 방향 프레임 진단에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void MovementSacrificeDelegatesToRealSacrificeRequest()
    {
        (HostSession session, _) = BuildScene();
        session.Gameplay.Authority.Boss = true;
        uint brain = PrepareBrain(session, 2);
        int priest = EmptySlot(session, 0);
        int dais = EmptySlot(session, 0);
        ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(() => session.AiMovement.ToTarget(brain, new Sid(unchecked((ushort)priest)), new Sid(unchecked((ushort)dais)), 1));
        Assert.Contains("방향 프레임", error.Message);
    }

    /// <summary>자원 귀환에서는 실제 이동 본체의 귀환을 호출한다.</summary>
    /// <remarks>2026-12-10 1.991에서 R6-live4c24 자원 선택 이동 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2967행의 resources home 조립이다.
    /// 검사 장면에는 경로 월드가 없으므로 실제 귀환·거리·대상 이동·접근 뒤 같은 경로 시작 앞에서 실제 경로 전역 미설치에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void ResourceHomeDelegatesToRealMovement()
    {
        (HostSession session, _) = BuildScene();
        session.Gameplay.Authority.Boss = true;
        uint brain = PrepareBrain(session, 2);
        int actor = EmptySlot(session, 0);
        BinaryPrimitives.WriteSingleLittleEndian(session.Pool.AllocatedBytes(actor).Slice(14, 4), 200f);
        int temple = EmptySlot(session, 133);
        Put(session.AiBrainMemory.Bytes(brain), 0x294, (uint)temple);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiResourceChoice.CollectOrHome(brain, new Sid(unchecked((ushort)actor))));
        Assert.Contains("PathStartState", error.Message);
    }

    /// <summary>자원 수집에서는 실제 이동 본체의 대상 이동을 호출한다.</summary>
    /// <remarks>2026-12-10 1.991에서 R6-live4c24 자원 선택 이동 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2967행의 resources target 조립이다.
    /// 검사 장면에는 경로 월드가 없으므로 실제 수집·선택·대상 이동·접근 뒤 같은 경로 시작 앞에서 실제 경로 전역 미설치에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void ResourceTargetDelegatesToRealMovement()
    {
        (HostSession session, _) = BuildScene();
        session.Gameplay.Authority.Boss = true;
        uint brain = PrepareBrain(session, 2);
        int actor = EmptySlot(session, 133);
        int nugget = EmptySlot(session, 0);
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(nugget).Slice(18, 2), unchecked((ushort)session.GameAux.NuggetTypeBox.Value));
        session.Pool.AllocatedBytes(nugget)[20] |= 0x20;
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(actor).Slice(6, 2), (ushort)nugget);
        int temple = EmptySlot(session, 133);
        Put(session.AiBrainMemory.Bytes(brain), 0x248, 0x10u);
        Put(session.AiBrainMemory.Bytes(brain), 0x294, (uint)temple);
        int item = EmptySlot(session, 133);
        uint list = session.AiBrainMemory.Allocate(4);
        Put(session.AiBrainMemory.Bytes(list), 0, (uint)item);
        Put(session.AiBrainMemory.Bytes(brain), 0x330, list);
        Put(session.AiBrainMemory.Bytes(brain), 0x334, 1u);
        Put(session.AiBrainMemory.Bytes(brain), 0x338, 1u);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiResourceChoice.CollectOrHome(brain, new Sid(unchecked((ushort)actor))));
        Assert.Contains("PathStartState", error.Message);
    }
    /// <summary>총 표적 월드 없이 지상·장애물 본체 조회를 요구하면 미설치에서 멈춘다.</summary>
    /// <remarks>2026-12-10 1.989에서 R6-live4c22 지상·장애물 검색 세션 결선용으로 추가했다.
    /// 세션 결선 본체는 총 표적 월드 조립 때 처음 만들므로 그 전에는 같은 요구 게이트를 공유한다.</remarks>
    [Fact]
    public void GroundAndBlockerDevicesRequireGunTargetWorld()
    {
        (HostSession session, _) = BuildScene();
        Assert.Throws<InvalidOperationException>(() => session.AiGroundTarget);
        Assert.Throws<InvalidOperationException>(() => session.AiGunBlocker);
    }

    /// <summary>brain이 없으면 사제 행동은 거짓으로 돌아가고 범위 밖 owner를 거부한다.</summary>
    [Fact]
    public void PriestsWithoutBrainPreserveRandomAndRejectInvalidOwner()
    {
        (HostSession session, _) = BuildScene();
        uint before = session.Game.State();
        Assert.False(session.ManageAiPriest(2, 7));
        Assert.Equal(before, session.Game.State());
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ManageAiPriest(0, 7));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ManageAiPriest(9, 7));
    }

    /// <summary>빈손 사제는 어떤 하위도 호출하지 않고 몸체를 바꾸지 않는다.</summary>
    [Fact]
    public void PriestsEmptyHandsDoNothing()
    {
        (HostSession session, _) = BuildScene();
        PrepareBrain(session, 2);
        uint before = session.Game.State();
        Assert.True(session.ManageAiPriest(2, 0));
        Assert.Equal(before, session.Game.State());
        Assert.Empty(session.AiRuntimeLogs);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>기한 앞섬에 닿으면 원문 순서대로 실제 탐색에 위임하고 조용히 돌아간다.</summary>
    /// <remarks>2026-12-10 1.970에서 R6-live4c4 사제 탐색 결선용으로 갱신했다. 탐색 본체 TYPE 0이면 실제 탐색이 조기 복귀하므로 명시 거부 없이 참을 돌려준다.</remarks>
    [Fact]
    public void PriestsScanDelegatesToBuildSearch()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 2);
        Put(session.AiBrainMemory.Bytes(brain), 0x5a4, 0u);
        Put(session.AiBrainMemory.Bytes(brain), 0x5a0, 1u);
        Assert.True(session.ManageAiPriest(2, 0));
        Assert.Empty(session.AiRuntimeLogs);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>살아 있는 사제에 닿으면 실제 HP·예약·경로 판정을 지나 신전 없음 귀환 없이 끝난다.</summary>
    /// <remarks>2026-12-10 1.975에서 R6-live4c8 이동 결선용으로 갱신했다. 경로 조회는 실제 이동에 위임되어 0을 돌려주고 신전 없음·지갑 부족 분기에서 조용히 끝난다.</remarks>
    [Fact]
    public void PriestsPathDelegatesToMovementAndFinishes()
    {
        (HostSession session, _) = BuildScene();
        PrepareBrain(session, 2);
        int priest = session.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
        session.Pool.AllocatedBytes(priest).Clear();
        session.Pool.AllocatedBytes(priest)[10] = 1;
        Put(session.Pool.AllocatedBytes(priest), 26, 0x7FFFFFFFu);
        Assert.True(session.ManageAiPriest(2, unchecked((ushort)priest)));
        Assert.Empty(session.AiRuntimeLogs);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>프레임 표가 있어 의식 구간 판정이 범위를 벗어나지 않는 TYPE을 고른다.</summary>
    /// <param name="session">같은 실제 본체 세션이다.</param>
    /// <returns>첫 프레임 보유 TYPE 번호며 없으면 -1이다.</returns>
    private static int FindFramedType(HostSession session)
    {
        // 의식 판정이 읽는 0번 코드를 가진 첫 TYPE을 고르는 반복문이다.
        for (int index = 0; index < session.WorldFrames.Length; index++)
        {
            if (session.WorldFrames[index].Codes.Count > 0)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>다이스 사제를 움직이는 뇌를 준비한다. 제단·거리 갈래 진입용으로 추가했다.</summary>
    /// <param name="session">같은 실제 본체 세션이다.</param>
    /// <param name="owner">사제를 부릴 AI 소유자다.</param>
    /// <param name="priest">행동할 사제 SID 값이다.</param>
    /// <param name="dais">다이스 SID 값이다.</param>
    /// <param name="enemy">비교할 적 owner DWORD다.</param>
    /// <returns>살아 있는 실제 본체 토큰이다.</returns>
    private static uint PrepareDaisPriestBrain(HostSession session, uint owner, int priest, int dais, uint enemy)
    {
        uint brain = PrepareBrain(session, owner);
        Put(session.Pool.AllocatedBytes(priest), 26, 0x7FFFFFFFu);
        Put(session.Pool.AllocatedBytes(priest), 14, BitConverter.SingleToUInt32Bits(500f));
        Put(session.Pool.AllocatedBytes(priest), 18, BitConverter.SingleToUInt32Bits(500f));
        Put(session.AiBrainMemory.Bytes(brain), 0x248, 0x400u);
        Put(session.AiBrainMemory.Bytes(brain), 0x2a4, unchecked((uint)dais));
        Put(session.AiBrainMemory.Bytes(brain), 0x29c, unchecked((uint)priest));
        Put(session.AiBrainMemory.Bytes(brain), 0x264, enemy);
        session.ProcessTime.Value = 10;
        return brain;
    }

    /// <summary>제단이 적을 품으면 사제 대상 이동은 희생 값을 살려 실제 이동 본체의 의식 갈래로 넘긴다.</summary>
    /// <remarks>2026-12-10 1.980에서 R6-live4c13 사제 이동 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3012~3013행의 priest 조립이다.
    /// Boss 참에서는 희생 1 대상 이동이 실제 내용물 제거·의식 명령을 조용히 수행한다(1.990 이동 의식 결선, 1.991 갱신).</remarks>
    [Fact]
    public void PriestsTargetWithSacrificeDelegatesToSacrifice()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        int healthy = FindHealthyType(types);
        Assert.True(healthy >= 0 && healthy <= 255);
        int framed = FindFramedType(session);
        Assert.True(framed >= 0 && framed <= 255);
        int priest = EmptySlot(session, unchecked((byte)framed));
        int dais = EmptySlot(session, unchecked((byte)healthy));
        PrepareDaisPriestBrain(session, 2, priest, dais, 0u);
        Assert.True(session.ManageAiPriest(2, unchecked((ushort)priest)));
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>서버가 아니면 대상 이동은 실제 수송 요청에서 멈춘다.</summary>
    /// <remarks>2026-12-10 2.000에서 R6-live4c33 틱 잔여 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 2963행의 hooks send 조립이다.
    /// Boss 거짓에서는 실제 발자국·접근점 뒤 수송 요청(R11) 미연결에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void MovementWithoutBossStopsAtTransportRequest()
    {
        (HostSession session, _) = BuildScene();
        session.Gameplay.Authority.Boss = false;
        uint brain = PrepareBrain(session, 2);
        int actor = EmptySlot(session, 133);
        int target = EmptySlot(session, 133);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiMovement.ToTarget(brain, new Sid(unchecked((ushort)actor)), new Sid(unchecked((ushort)target)), 0));
        Assert.Contains("수송 요청", error.Message);
    }

    /// <summary>로컬 사제 희생은 실제 의식 음악 요청에서 멈춘다.</summary>
    /// <remarks>2026-12-10 2.000에서 R6-live4c33 틱 잔여 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 160행의 희생 요청 music 조립이다.
    /// 로컬 소유 사제는 실제 내용물 제거·의식 명령 뒤 장면 음악 미연결에서 멈춤을 고정한다.</remarks>
    [Fact]
    public void SacrificeByLocalPriestStopsAtMusicRequest()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        int healthy = FindHealthyType(types);
        Assert.True(healthy >= 0 && healthy <= 255);
        int framed = FindFramedType(session);
        Assert.True(framed >= 0 && framed <= 255);
        int priest = EmptySlot(session, unchecked((byte)framed));
        int dais = EmptySlot(session, unchecked((byte)healthy));
        session.MissionPlayer.BattleOwner = 2u;
        session.Pool.AllocatedBytes(priest)[34] = 2;
        PrepareDaisPriestBrain(session, 2, priest, dais, 0u);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.ManageAiPriest(2, unchecked((ushort)priest)));
        Assert.Contains("음악", error.Message);
    }

    /// <summary>희생 음악 요청 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-10 2.002에서 R6-live4c35 의식 음악 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 160행의 request music 조립이다.
    /// 같은 세션 음악 요청 장치의 연결 계약을 고정한다.</remarks>
    [Fact]
    public void SacrificeMusicRequestBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildScene();
        Assert.Throws<ArgumentNullException>(() => session.BindAiSacrificeMusicRequest(null!));
        session.BindAiSacrificeMusicRequest(_ => { });
        Assert.Throws<InvalidOperationException>(() => session.BindAiSacrificeMusicRequest(_ => { }));
    }

    /// <summary>바인딩된 희생 음악 요청은 실제 의식 뒤 같은 sacrifice.mus 이름으로 넘어간다.</summary>
    /// <remarks>2026-12-10 2.002에서 R6-live4c35 의식 음악 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 160행의 희생 요청 music 조립이다.
    /// 로컬 소유 사제는 실제 내용물 제거·의식 명령 뒤 바인딩된 같은 세션 음악 요청에 같은 이름으로 잇는다.</remarks>
    [Fact]
    public void SacrificeMusicDelegatesToBoundRequest()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        int healthy = FindHealthyType(types);
        Assert.True(healthy >= 0 && healthy <= 255);
        int framed = FindFramedType(session);
        Assert.True(framed >= 0 && framed <= 255);
        int priest = EmptySlot(session, unchecked((byte)framed));
        int dais = EmptySlot(session, unchecked((byte)healthy));
        session.MissionPlayer.BattleOwner = 2u;
        session.Pool.AllocatedBytes(priest)[34] = 2;
        PrepareDaisPriestBrain(session, 2, priest, dais, 0u);
        var requested = new List<string>();
        session.BindAiSacrificeMusicRequest(requested.Add);
        Assert.True(session.ManageAiPriest(2, unchecked((ushort)priest)));
        Assert.Equal(new[] { "sacrifice.mus" }, requested);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>수집자 드롭 효과음 바인딩은 빈 값과 중복을 거부한다.</summary>
    /// <remarks>2026-12-13 2.004에서 R6-live4c37 b1 효과음 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 2897행의 collectors dropSound 조립이다.
    /// 같은 세션 사운드 서비스 바인딩 계약을 고정한다.</remarks>
    [Fact]
    public void CollectorDropSoundBindRejectsNullAndDuplicate()
    {
        (HostSession session, _) = BuildScene();
        Assert.Throws<ArgumentNullException>(() => session.BindAiCollectorDropSound(null!));
        session.BindAiCollectorDropSound(() => { });
        Assert.Throws<InvalidOperationException>(() => session.BindAiCollectorDropSound(() => { }));
    }

    /// <summary>수집자 드롭 효과음 재생은 바인딩 전에는 멈추고 바인딩 뒤에는 같은 장치에 넘어간다.</summary>
    /// <remarks>2026-12-13 2.004에서 R6-live4c37 b1 효과음 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 2897행의 collectors dropSound 조립이다.
    /// 배치 통지 갈고리와 같은 세션 사운드 서비스 진입점을 공유하므로 전개 본체 없이 직접 고정한다.</remarks>
    [Fact]
    public void CollectorDropSoundPlayUsesBoundDevice()
    {
        (HostSession session, _) = BuildScene();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.PlayAiCollectorDropSound());
        Assert.Contains("효과음", error.Message);
        int sounded = 0;
        session.BindAiCollectorDropSound(() => sounded++);
        session.PlayAiCollectorDropSound();
        Assert.Equal(1, sounded);
    }

    /// <summary>제단이 적을 품지 않으면 사제 대상 이동은 희생 0으로 실제 이동 본체의 접근 갈래로 넘긴다.</summary>
    /// <remarks>2026-12-10 1.980에서 R6-live4c13 사제 이동 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3012~3013행의 priest 조립이다.
    /// Boss 참에서는 희생 0 대상 이동이 접근 갈래 뒤 같은 경로 전역 미설치에서 멈춘다(1.990 이동 대상 결선, 1.991 갱신).</remarks>
    [Fact]
    public void PriestsTargetWithoutSacrificeDelegatesToTarget()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        int healthy = FindHealthyType(types);
        Assert.True(healthy >= 0 && healthy <= 255);
        int framed = FindFramedType(session);
        Assert.True(framed >= 0 && framed <= 255);
        int priest = EmptySlot(session, unchecked((byte)framed));
        int dais = EmptySlot(session, unchecked((byte)healthy));
        PrepareDaisPriestBrain(session, 2, priest, dais, 2u);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.ManageAiPriest(2, unchecked((ushort)priest)));
        Assert.Contains("PathStartState", error.Message);
    }

    /// <summary>건설 선택이 굳으면 사제 좌표 이동은 실제 이동 본체의 시작 갈래로 넘긴다.</summary>
    /// <remarks>2026-12-10 1.980에서 R6-live4c13 사제 이동 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3014행의 priest 조립이다.
    /// Boss 참에서는 좌표 이동이 같은 종류별 시작 앞에서 실제 경로 전역 미설치에서 멈춘다(1.990 이동 시작 결선, 1.991 갱신).</remarks>
    [Fact]
    public void PriestsPointDelegatesToStart()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        int healthy = FindHealthyType(types);
        Assert.True(healthy >= 0 && healthy <= 255);
        int priest = EmptySlot(session, 1);
        Put(session.Pool.AllocatedBytes(priest), 26, 0x7FFFFFFFu);
        Put(session.Pool.AllocatedBytes(priest), 14, BitConverter.SingleToUInt32Bits(100f));
        Put(session.Pool.AllocatedBytes(priest), 18, BitConverter.SingleToUInt32Bits(100f));
        uint brain = PrepareBrain(session, 2);
        Put(session.AiBrainMemory.Bytes(brain), 0x2d8, 1000000u);
        uint selected = session.AiBuildChoice.Select(brain);
        Assert.NotEqual(0u, selected);
        Put(session.AiBrainMemory.Bytes(brain), 0x574, selected);
        Put(session.AiBrainMemory.Bytes(brain), 0x57c, BitConverter.SingleToUInt32Bits(100f));
        Put(session.AiBrainMemory.Bytes(brain), 0x580, BitConverter.SingleToUInt32Bits(100f));
        session.ProcessTime.Value = 10;
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.ManageAiPriest(2, unchecked((ushort)priest)));
        Assert.Contains("PathStartState", error.Message);
    }

    /// <summary>회수 요청은 실제 회수 명령을 거쳐 전송 패킷을 만든다.</summary>
    /// <remarks>2026-12-10 1.984에서 R6-live4c17 회수 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3014행의 priest salvage 조립과
    /// <c>src/client/RawCampaignSession.cpp</c> 5683행의 RequestSalvage다.</remarks>
    [Fact]
    public void SalvageRequestSendsPacket()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        var sent = new List<(int Target, byte[] Packet)>();
        session.BuildSalvageCommandWorldDevices(types,
            new SalvageCommandState
            {
                LocalOwner = () => 0u,
                DenySalvage = () => 0,
                Checking = null,
                Mission = () => false,
                Boss = () => true,
                AltarType = () => session.GameAux.AltarTypeBox.Value,
                DaisType = () => session.GameAux.DaisTypeBox.Value,
                NuggetType = () => session.GameAux.NuggetTypeBox.Value,
            },
            new SalvageCommandHooks { Send = (target, packet) => sent.Add((target, packet.ToArray())) });
        int sid = EmptySlot(session, 1);
        session.RequestWorldSalvage(unchecked((uint)sid));
        Assert.Single(sent);
        Assert.Equal(9, sent[0].Target);
        byte[] packet = sent[0].Packet;
        Assert.Equal(new byte[] { 1, 0x54, 8, 0, (byte)sid, (byte)(sid >> 8), 0x20, 0 }, packet);
        Assert.Empty(session.AiRuntimeLogs);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>이동 본체는 움직임 없는 운반자의 경로를 빈 SID로 돌려준다.</summary>
    /// <remarks>2026-12-10 1.975에서 R6-live4c8 이동 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2960~2965행의 이동 조립이다.
    /// 종속 조회에 걸리지 않으면 0이며 진단이 없다.</remarks>
    [Fact]
    public void MovementFormWithoutMovementReturnsZero()
    {
        (HostSession session, _) = BuildScene();
        int actor = session.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
        session.Pool.AllocatedBytes(actor).Clear();
        session.Pool.AllocatedBytes(actor)[10] = 1;
        Assert.Equal(0, session.AiMovement.MovementForm(new Sid(unchecked((ushort)actor))).Value);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>이동 본체는 SID 0 정지를 조용히 끝낸다.</summary>
    /// <remarks>2026-12-10 1.975에서 R6-live4c8 이동 결선용으로 추가했다.</remarks>
    [Fact]
    public void MovementStopWithZeroSidDoesNothing()
    {
        (HostSession session, _) = BuildScene();
        session.AiMovement.Stop(new Sid(0));
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>이동 본체는 서버 권한에서 좌표 이동을 실제 시작 갈래로 넘긴다.</summary>
    /// <remarks>2026-12-10 1.978에서 R6-live4c11 이동 월드 갈래 확인용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2960~2965행의 이동 조립이다.
    /// Boss 참에서는 같은 종류별 시작 앞에서 실제 경로 전역 미설치에서 멈춘다(1.990 이동 시작 결선, 1.991 갱신).</remarks>
    [Fact]
    public void MovementToPointDelegatesToStart()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.AiMovement.ToPoint(brain, new Sid(7), new RawPathPoint(10f, 20f), 0));
        Assert.Contains("PathStartState", error.Message);
    }

    /// <summary>이동 본체는 서버 권한에서 대상 이동을 실제 접근 갈래로 넘긴다.</summary>
    /// <remarks>2026-12-10 1.978에서 R6-live4c11 이동 월드 갈래 확인용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2960~2965행의 이동 조립이다.
    /// Boss 참에서는 빈 대상 발자국이 실제 이웃 자산 범위에서 멈춘다(1.990 이동 대상 결선, 1.991 갱신).</remarks>
    [Fact]
    public void MovementToTargetWithoutSacrificeDelegatesToTarget()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(() => session.AiMovement.ToTarget(brain, new Sid(7), new Sid(9), 0));
        Assert.Contains("이웃 자산 타입", error.Message);
    }

    /// <summary>이동 본체는 서버 권한에서 희생 이동을 실제 의식 갈래로 넘긴다.</summary>
    /// <remarks>2026-12-10 1.978에서 R6-live4c11 이동 월드 갈래 확인용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2960~2965행의 이동 조립이다.
    /// Boss 참에서는 빈 다이스 의식이 실제 Dais 본체의 방향 프레임 진단에서 멈춘다(1.990 이동 의식 결선, 1.991 갱신).</remarks>
    [Fact]
    public void MovementToTargetWithSacrificeDelegatesToSacrifice()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(() => session.AiMovement.ToTarget(brain, new Sid(7), new Sid(9), 1));
        Assert.Contains("방향 프레임", error.Message);
    }

    /// <summary>건설 선택은 실제 지갑과 신전 TYPE으로 다음 건설을 고른다.</summary>
    /// <remarks>2026-12-10 1.971에서 R6-live4c5 건설 선택 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2908행의 건설 선택 조립이다.
    /// 신전이 없고 theme 0이면 123번 신전을 지갑과 견주어 고른다.</remarks>
    [Fact]
    public void BuildChoiceSelectUsesRealWalletAndTemple()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        Assert.True(types.Count == 188);
        uint brain = PrepareBrain(session, 1);
        Put(session.AiBrainMemory.Bytes(brain), 0x248, 0u);
        Put(session.AiBrainMemory.Bytes(brain), 0x294, 0u);
        Put(session.AiBrainMemory.Bytes(brain), 0x390, 0u);
        Put(session.AiBrainMemory.Bytes(brain), 0x2d8, 1000000u);
        Assert.Equal(123u, session.AiBuildChoice.Select(brain));
        session.GameAux.TempleTypes[0] = 124u;
        Assert.Equal(124u, session.AiBuildChoice.TempleType(0));
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>적 자금 조회는 실제 지갑으로 원격 적의 부족을 판정한다.</summary>
    /// <remarks>2026-12-10 1.971에서 R6-live4c5 건설 선택 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2908행의 건설 선택 조립이다.
    /// 적이 로컬과 다르면 그 적 brain 지갑이 1000 미만이면 참이다.</remarks>
    [Fact]
    public void BuildChoiceEnemyLowFundsUsesRealWallet()
    {
        (HostSession session, _) = BuildScene();
        session.MissionPlayer.BattleOwner = 1u;
        uint brain = PrepareBrain(session, 1);
        uint enemy = PrepareBrain(session, 2);
        Put(session.AiBrainMemory.Bytes(brain), 0x264, 2u);
        Put(session.AiBrainMemory.Bytes(enemy), 0x2d8, 0u);
        Put(session.PlayerRecords, (2 * 180) + 0xb0, 0u); // 등록된 적 지갑은 실행 중인 미션 상태가 있어야 읽으므로, 여기서는 등록이 없는 적의 0원 판정만 본다(2.474).
        Assert.True(session.AiBuildChoice.EnemyLowFunds(brain));
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>brain이 없으면 준비·초기는 거짓으로 돌아간다.</summary>
    [Fact]
    public void PrepareAndInitializeWithoutBrainReturnFalse()
    {
        (HostSession session, _) = BuildScene();
        Assert.False(session.PrepareAi(2));
        Assert.False(session.InitializeAi(2));
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>자원 선택은 빈 포획 목록에서 비행 운반자가 없다고 판정한다.</summary>
    /// <remarks>2026-12-10 1.972에서 R6-live4c6 자원 선택 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2966~2969행의 자원 선택 조립이다.</remarks>
    [Fact]
    public void ResourceChoiceHasFlyingFalseWithEmptyList()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        Assert.False(session.AiResourceChoice.HasFlyingCaptureCarrier(brain));
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>자원 선택은 빈 목록의 포획 등록·재분류를 조용히 끝낸다.</summary>
    /// <remarks>2026-12-10 1.972에서 R6-live4c6 자원 선택 결선용으로 추가했다.
    /// 용량 0이면 추가 없이 끝나고 빈 간헐천 목록은 그래프 조회 없이 끝난다.</remarks>
    [Fact]
    public void ResourceChoiceRememberAndReclassifyEmptyNoop()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        session.AiResourceChoice.RememberCaptureCarrier(brain, new Sid(7));
        session.AiResourceChoice.ReclassifyDisconnected(brain);
        Assert.Empty(session.AiRuntimeLogs);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>자원 선택은 신전이 없으면 수집·귀환 없이 끝난다.</summary>
    /// <remarks>2026-12-10 1.972에서 R6-live4c6 자원 선택 결선용으로 추가했다.
    /// 0x294이 비면 이동·그래프 하위를 호출하지 않고 끝난다.</remarks>
    [Fact]
    public void ResourceChoiceCollectOrHomeEarlyReturnWithoutTemple()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        Put(session.AiBrainMemory.Bytes(brain), 0x294, 0u);
        session.AiResourceChoice.CollectOrHome(brain, new Sid(7));
        Assert.Empty(session.AiRuntimeLogs);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>자원 선택은 신전이 없으면 본체 원문 좌표를 그대로 돌려준다.</summary>
    /// <remarks>2026-12-10 1.977에서 R6-live4c10 다리 자원 선택 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2935행의 다리 <c>home</c> 갈래다.</remarks>
    [Fact]
    public void ResourceChoiceHomeCenterWithoutTempleReturnsRawCoords()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        Put(session.AiBrainMemory.Bytes(brain), 0x294, 0u);
        RawPathPoint center = session.AiResourceChoice.HomeCenter(brain);
        Assert.Equal(0f, center.X);
        Assert.Equal(0f, center.Y);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>자원 선택은 빈 간헐천 목록에서 0을 고른다.</summary>
    /// <remarks>2026-12-10 1.977에서 R6-live4c10 다리 자원 선택 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2935행의 다리 <c>select</c> 갈래다(0x348 목록).</remarks>
    [Fact]
    public void ResourceChoiceSelectWithEmptyListReturnsZero()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        Assert.Equal(0, session.AiResourceChoice.Select(brain, 0x348, new RawPathPoint(10f, 20f), 0u, 0u).Value);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>brain이 없으면 SP 초기화·난수 소비 없이 돌아가고 범위 밖 소유자는 거부한다.</summary>
    [Fact]
    public void EconomyWithoutBrainPreservesRandomAndRejectsInvalidOwner()
    {
        (HostSession session, _) = BuildScene();
        uint before = session.Game.State();
        Assert.False(session.ReconcileAiEconomy(2));
        Assert.Equal(before, session.Game.State());
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ReconcileAiEconomy(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ReconcileAiEconomy(9));
    }

    /// <summary>매초 지원금을 같은 brain 지갑과 실제 SP에 쓰며 같은 시각에는 중복 지원하지 않는다.</summary>
    [Fact]
    public void EconomyUpdatesSessionWalletAndSpOncePerDeadline()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        Put(session.AiBrainMemory.Bytes(brain), 0x264, 2);
        Put(session.AiBrainMemory.Bytes(brain), 0x290, 100);
        Put(session.AiBrainMemory.Bytes(brain), 0x24c, 500);
        session.ProcessTime.Value = 10;
        session.BindSpReseed(() => 0x12345678u);
        Assert.True(session.ReconcileAiEconomy(1));
        Assert.Equal(BitConverter.SingleToUInt32Bits(500f), session.Sp.Get(1));
        Assert.True(session.ReconcileAiEconomy(1));
        Assert.Equal(BitConverter.SingleToUInt32Bits(500f), session.Sp.Get(1));
        session.ProcessTime.Value = 11;
        Assert.True(session.ReconcileAiEconomy(1));
        Assert.Equal(BitConverter.SingleToUInt32Bits(1000f), session.Sp.Get(1));
    }

    /// <summary>참여 마스크와 현재 공유 상태의 조합을 판정한다. 포획 행동 재현 없이 메모리 입력만 대조한다.</summary>
    [Theory]
    [InlineData(0x22, 1u, 2300f)]
    [InlineData(0x02, 1u, 2300f)]
    [InlineData(0x20, 1u, 2300f)]
    [InlineData(0x00, 1u, 500f)]
    [InlineData(0x22, 2u, 500f)]
    [InlineData(0x22, 0u, 500f)]
    public void EconomyReadsCurrentParticipationAndSharedPriestState(int flags, uint state, float expected)
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        Put(session.AiBrainMemory.Bytes(brain), 0x264, 2);
        Put(session.AiBrainMemory.Bytes(brain), 0x290, 100);
        Put(session.AiBrainMemory.Bytes(brain), 0x24c, 500);
        session.PlayerRecords[2 * 180 + 0x50] = (byte)flags;
        var shared = new uint[9];
        shared[2] = state;
        session.PriestState.Priests.SharedOwnerState = shared;
        session.BindSpReseed(() => 0x12345678u);
        Assert.True(session.ReconcileAiEconomy(1));
        Assert.Equal(BitConverter.SingleToUInt32Bits(expected), session.Sp.Get(1));
        // 같은 시각에 공유 상태를 바꿔도 새 getter는 즉시 변경값을 읽는다.
        shared[2] = 0;
        Put(session.AiBrainMemory.Bytes(brain), 0x2d8, 7);
        Assert.True(session.ReconcileAiEconomy(1));
        Assert.Equal(BitConverter.SingleToUInt32Bits(7f), session.Sp.Get(1));
    }

    /// <summary>조립 뒤 바인딩한 현재 데모 값을 다시 읽고 지원 때만 하한을 적용한다.</summary>
    [Fact]
    public void EconomyUsesLiveDemoGetter()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        Put(session.AiBrainMemory.Bytes(brain), 0x264, 2);
        Put(session.AiBrainMemory.Bytes(brain), 0x24c, 1);
        session.BindSpReseed(() => 0x12345678u);
        uint demo = 0;
        session.BindAiDemo(() => demo);
        Assert.True(session.ReconcileAiEconomy(1));
        Assert.Equal(BitConverter.SingleToUInt32Bits(1f), session.Sp.Get(1));
        demo = 3;
        session.ProcessTime.Value = 1;
        Assert.True(session.ReconcileAiEconomy(1));
        Assert.Equal(BitConverter.SingleToUInt32Bits(1190f), session.Sp.Get(1));
        Assert.Throws<ArgumentNullException>(() => session.BindAiDemo(null!));
    }

    /// <summary>적·지역이 없으면 준비는 진단·초기 스캔까지만 진행한다.</summary>
    [Fact]
    public void PrepareAiRunsUpdateAndScan()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        // 소유자·0번 기록의 지역을 없음으로 두어 지역 경계 조회를 피한다.
        Put(session.PlayerRecords, 1 * 180 + 0x78, 127u);
        Put(session.PlayerRecords, 0 * 180 + 0x78, 127u);
        Assert.True(session.PrepareAi(1));
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x25c, 4)));
        Assert.Contains(session.AiRuntimeDiagnostics, line => line.Contains("enemyPlayerId"));
    }

    /// <summary>지갑이 상하면 실제 SP 저장소와의 차이를 가산한다.</summary>
    [Fact]
    public void PrepareAiAddsWalletDelta()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        Put(session.PlayerRecords, 1 * 180 + 0x78, 127u);
        Put(session.PlayerRecords, 0 * 180 + 0x78, 127u);
        Put(session.AiBrainMemory.Bytes(brain), 0x260, 1u);
        Put(session.AiBrainMemory.Bytes(brain), 0x264, 2u);
        Put(session.AiBrainMemory.Bytes(brain), 0x2d8, 30000u);
        session.MissionPlayer.PlayerKnown = 1u;
        session.BindSpReseed(() => 0x12345678u);
        session.Sp.Set(1, BitConverter.SingleToUInt32Bits(5000.0f));
        Assert.True(session.PrepareAi(1));
        Assert.Equal(
            BitConverter.SingleToUInt32Bits(30000.0f),
            session.Sp.Get(1));
    }

    /// <summary>유효 특정 좌표이면 목표 4를 고른다. 지도 상한은 독립 기본값을 쓴다.</summary>
    [Fact]
    public void SelectGoalUsesMapLimit()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        Put(session.AiBrainMemory.Bytes(brain), 0x2d0, 0u);
        Put(session.AiBrainMemory.Bytes(brain), 0x2d8, 0u);
        Put(session.AiBrainMemory.Bytes(brain), 0x290, 100000u);
        Put(session.AiBrainMemory.Bytes(brain), 0x248, 0u);
        Put(session.AiBrainMemory.Bytes(brain), 0xaf0, BitConverter.SingleToUInt32Bits(50.0f));
        Put(session.AiBrainMemory.Bytes(brain), 0xaf4, BitConverter.SingleToUInt32Bits(60.0f));
        Put(session.AiBrainMemory.Bytes(brain), 0x2d4, 9u);
        session.AiStrategySetup.SelectGoal(brain);
        Assert.Equal(4u, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x2d4, 4)));
    }

    /// <summary>신전이 있으면 그래프 번호를 읽는다. 표면 타입은 자신의 raw 번호를 쓴다.</summary>
    [Fact]
    public void PrepareAiReadsTempleGraph()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        types[40].Flags1 |= 0x800u;
        int temple = session.Pool.Allocate(SidAllocation.Client);
        session.Pool.AllocatedBytes(temple).Fill(0);
        session.Pool.AllocatedBytes(temple)[10] = 40;
        session.Pool.AllocatedBytes(temple)[34] = 0;
        session.Pool.AllocatedBytes(temple)[30] = 5;
        // AI 섬 표에 소유자 1의 섬 네 개를 등록한다.
        for (int i = 0; i < 4; i++)
        {
            session.AiIslands.Add(1, unchecked((byte)i));
        }

        session.AiIslands.Temple(3, unchecked((uint)temple));
        Put(session.PlayerRecords, 1 * 180 + 0x78, 3u);
        Put(session.PlayerRecords, 2 * 180 + 0x78, 127u);
        Put(session.PlayerRecords, 0 * 180 + 0x78, 127u);
        uint brain = PrepareBrain(session, 1);
        Put(session.AiBrainMemory.Bytes(brain), 0x260, 1u);
        Put(session.AiBrainMemory.Bytes(brain), 0x264, 2u);
        Assert.True(session.PrepareAi(1));
        Assert.Equal(5u, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x298, 4)));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x2a8, 4)));
    }

    /// <summary>신전이 있으면 세션 신전 생산물을 만들고 theme을 기록한다. 생산 TYPE은 실제 GameAux 상자에서 읽는다.</summary>
    [Fact]
    public void InitializeAiAddsSessionTempleProduct()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        int technology = session.Pool.Allocate(SidAllocation.Client);
        session.Pool.AllocatedBytes(technology).Fill(0);
        int temple = session.Pool.Allocate(SidAllocation.Client);
        session.Pool.AllocatedBytes(temple).Fill(0);
        session.Pool.AllocatedBytes(temple)[10] = 40;
        types[40].Flags1 |= 0x800u;
        types[40].Theme = 7;
        session.GameAux.TempleProductTypeBox.Value = 60u;
        // AI 섬 표에 소유자 1의 섬 네 개를 등록한다.
        for (int i = 0; i < 4; i++)
        {
            session.AiIslands.Add(1, unchecked((byte)i));
        }

        session.AiIslands.Temple(3, unchecked((uint)temple));
        Put(session.PlayerRecords, 1 * 180 + 0x78, 3u);
        Put(session.PlayerRecords, 2 * 180 + 0x78, 4u);
        Put(session.PlayerRecords, 0 * 180 + 0x78, 127u);
        Put(session.PlayerRecords, 1 * 180 + 0x9c, unchecked((uint)technology));
        session.MissionPlayer.PlayerKnown = 1u;
        uint brain = PrepareBrain(session, 1);
        Put(session.AiBrainMemory.Bytes(brain), 0x264, 2u);
        Assert.True(session.InitializeAi(1));
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x258, 4)));
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x390, 4)));
    }

    /// <summary>양쪽 지역이 없으면 초기는 258을 쓰지 않고 거짓으로 돌아간다.</summary>
    [Fact]
    public void InitializeAiSkipsWithoutRegions()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        Put(session.PlayerRecords, 1 * 180 + 0x78, 127u);
        Assert.False(session.InitializeAi(1));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x258, 4)));
    }

    /// <summary>지역이 있으면 준비는 적 경계 중심까지 진행한다. 섬 경계는 실제 섬 런타임에서 읽는다.</summary>
    [Fact]
    public void PrepareAiWritesEnemyBoundsCenter()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 1);
        Put(session.PlayerRecords, 1 * 180 + 0x78, 3u);
        Put(session.PlayerRecords, 2 * 180 + 0x78, 4u);
        Put(session.AiBrainMemory.Bytes(brain), 0x260, 1u);
        Put(session.AiBrainMemory.Bytes(brain), 0x264, 2u);
        // 섬 기록 0~4를 두어 4번 경계를 쓴다.
        for (int i = 0; i < 5; i++)
        {
            session.AiIslands.Add(1, unchecked((byte)i));
        }

        session.AiIslands.Bounds(4, new FortRandomRectangle(0, 0, 100, 50));
        Assert.True(session.PrepareAi(1));
        Assert.Equal(
            BitConverter.SingleToUInt32Bits(50.0f),
            BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x2b0, 4)));
    }

    /// <summary>지역이 있으면 초기는 자기 영역·첫 재고·258을 기록한다.</summary>
    [Fact]
    public void InitializeAiWritesHomeBoundsAndFlag()
    {
        (HostSession session, _) = BuildScene();
        int technology = session.Pool.Allocate(SidAllocation.Client);
        session.Pool.AllocatedBytes(technology).Fill(0);
        Put(session.PlayerRecords, 1 * 180 + 0x78, 3u);
        Put(session.PlayerRecords, 2 * 180 + 0x78, 4u);
        Put(session.PlayerRecords, 1 * 180 + 0x9c, unchecked((uint)technology));
        session.MissionPlayer.PlayerKnown = 1u;
        // 섬 기록 0~3을 두어 3번 경계를 쓴다.
        for (int i = 0; i < 4; i++)
        {
            session.AiIslands.Add(1, unchecked((byte)i));
        }

        session.AiIslands.Bounds(3, new FortRandomRectangle(0, 0, 100, 50));
        uint brain = PrepareBrain(session, 1);
        Put(session.AiBrainMemory.Bytes(brain), 0x264, 2u);
        Assert.True(session.InitializeAi(1));
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x258, 4)));
        Assert.Equal(
            BitConverter.SingleToUInt32Bits(50.0f),
            BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x268, 4)));
    }

    /// <summary>AI 장치가 없으면 명시 프레임 호출은 거부하고 정지 중에는 검사하지 않는다.</summary>
    /// <remarks>2026-11-25 1.031에서 R4-5e1 프레임 부착용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 4569행의 if (!paused) aiRuntime->Frame()과 설치 전 throw다.</remarks>
    [Fact]
    public void AiFrameWithoutDeviceThrowsOnlyWhenRunning()
    {
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        Assert.Throws<InvalidOperationException>(() => session.RunAiFrame(false));
        session.RunAiFrame(true);
    }

    /// <summary>brain이 없으면 명시 프레임 호출은 실제 난수를 소비하지 않는다.</summary>
    /// <remarks>2026-11-25 1.031에서 R4-5e1 프레임 부착용으로 추가했다. 빈 Player 기록은 Frame의 owner1..8 방문에서 모두 건너뛴다.</remarks>
    [Fact]
    public void AiFrameWithoutBrainPreservesRandom()
    {
        (HostSession session, _) = BuildScene();
        uint before = session.Game.State();
        session.RunAiFrame(false);
        Assert.Equal(before, session.Game.State());
        Assert.Empty(session.AiRuntimeLogs);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>정지 중에는 brain이 있어도 명시 프레임 호출을 건너뛴다.</summary>
    /// <remarks>2026-11-25 1.031에서 R4-5e1 프레임 부착용으로 추가했다. 원문 PrepareFrame의 paused 분기와 같다.</remarks>
    [Fact]
    public void AiFramePausedSkipsEvenWithBrain()
    {
        (HostSession session, _) = BuildScene();
        uint brain = PrepareBrain(session, 2);
        Put(session.PlayerRecords, 2 * 180 + 0xb0, brain);
        Put(session.AiBrainMemory.Bytes(brain), 0x258, 1u);
        uint before = session.Game.State();
        session.RunAiFrame(true);
        Assert.Equal(before, session.Game.State());
        Assert.Empty(session.AiRuntimeLogs);
        Assert.Empty(session.AiRuntimeDiagnostics);
    }

    /// <summary>초기화 완료 brain은 프레임에서 준비·목표·수집자·시설·부족·사제·배치·다리를 지나 운반·경제까지 실행한다.</summary>
    /// <remarks>2026-11-25 1.031에서 R4-5e1 프레임 부착용으로 추가했다. 2026-12-10 1.963에서 R6-live3 다리 본체 결선으로
    /// 다리 명시 실패 대신 배치·다리 통과 뒤 운반·경제까지 실행됨을 고정한다. 빈 장면이라 적·포획 조회가 범위를 벗어나
    /// benign 진단 2건이 남으며, 실제 미션에서는 적 구성이 채운다.</remarks>
    [Fact]
    public void AiFrameWithReadyBrainPassesDropsAndBridges()
    {
        (HostSession session, _) = BuildScene();
        session.BindSpReseed(() => 0x12345678u);
        uint brain = PrepareBrain(session, 2);
        Put(session.PlayerRecords, 2 * 180 + 0xb0, brain);
        Put(session.PlayerRecords, 0 * 180 + 0x78, 127u);
        Put(session.PlayerRecords, 2 * 180 + 0x78, 127u);
        session.MissionPlayer.PlayerKnown = 1u;
        session.MissionPlayer.BattleOwner = 1u;
        Put(session.AiBrainMemory.Bytes(brain), 0x258, 1u);
        session.RunAiFrame(false);
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x3f0, 4)));
        Assert.Equal(2, session.AiRuntimeDiagnostics.Count);
        Assert.All(session.AiRuntimeDiagnostics, text => Assert.Contains("layerId", text));
    }

    /// <summary>미션 프레임 실행은 AI 미설치 세션에서도 커널을 실행한다.</summary>
    /// <remarks>2026-11-25 1.031에서 R4-5e1 프레임 부착용으로 추가했다. 메뉴·검사 조합의 기존 호출을 보존한다.</remarks>
    [Fact]
    public void MissionFrameWithoutAiDeviceStillRunsKernel()
    {
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        uint before = session.Game.State();
        session.RunMissionFrame();
        Assert.Equal(before, session.Game.State());
        Assert.Equal(0, session.Kernel.Size());
    }

    /// <summary>미션 프레임 실행은 AI 런타임이 설치된 세션에서 AI 프레임을 함께 돌린다. 원문 PrepareFrame 순서다.</summary>
    /// <remarks>2026-12-13 R6-G4에서 실제 틱을 부착했다. 근거: cpppj RawCampaignSession.cpp 4569행의 if (!paused) aiRuntime->Frame()이다.
    /// 빈 장면이라 적·포획 조회가 범위를 벗어나 benign 진단 2건이 남으며, 실제 미션에서는 적 구성이 채운다.</remarks>
    [Fact]
    public void MissionFrameRunsAiFrameWithRuntime()
    {
        (HostSession session, _) = BuildScene();
        session.BindSpReseed(() => 0x12345678u);
        uint brain = PrepareBrain(session, 2);
        Put(session.PlayerRecords, 2 * 180 + 0xb0, brain);
        Put(session.PlayerRecords, 0 * 180 + 0x78, 127u);
        Put(session.PlayerRecords, 2 * 180 + 0x78, 127u);
        session.MissionPlayer.PlayerKnown = 1u;
        session.MissionPlayer.BattleOwner = 1u;
        Put(session.AiBrainMemory.Bytes(brain), 0x258, 1u);
        uint before = session.Game.State();
        session.RunMissionFrame();
        Assert.NotEqual(before, session.Game.State());
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x3f0, 4)));
        Assert.Equal(2, session.AiRuntimeDiagnostics.Count);
        Assert.All(session.AiRuntimeDiagnostics, text => Assert.Contains("layerId", text));
    }

    /// <summary>처음 나타난 간헐천은 살아 있는 AI의 간헐천 목록에 실제로 들어가고, 제거하면 빠진다.</summary>
    /// <remarks>2026-12-25 2.471에서 요청만 기록하고 등록하지 않던 결함을 고치며 추가했다.</remarks>
    [Fact]
    public void NewGeyserRegistersWithLivingAi()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types) = BuildScene();
        session.TerrainBookkeeping.Suppressed = true; types[122].Cost = 100f;
        uint brain = PrepareBrain(session, 2); Put(session.PlayerRecords, 2 * 180 + 0xb0, brain);
        byte[] body = session.AiBrainMemory.Bytes(brain);
        // 실제 생성자가 만드는 자원 목록 다섯 개의 저장 공간·용량을 같은 메모리에 준비하는 반복문이다.
        foreach (int list in new[] { 0x324, 0x330, 0x33c, 0x348, 0x354 }) { Put(body, list, session.AiBrainMemory.Allocate(160)); Put(body, list + 4, 40); }
        int sid = EmptySlot(session, 122); Span<byte> raw = session.Pool.AllocatedBytes(sid);
        Put(raw, 0, 0x0050da88); Put(raw, 14, BitConverter.SingleToUInt32Bits(50.75f)); Put(raw, 18, BitConverter.SingleToUInt32Bits(52.5f)); Put(raw, 36, 7);
        session.RegionVortexPostPop.GeyserPostPop(sid, 1u);
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x32c)));
        Assert.Equal((uint)sid, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x324)))));
        session.NotifyGeyserAi(brain, (uint)sid, 0);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x32c)));
    }
}
