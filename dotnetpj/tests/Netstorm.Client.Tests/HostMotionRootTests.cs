using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 제품 Root 미션 흐름과 같은 Motion 전체 부모 설치를 검증한다.
// 2026-11-25 1.035에서 WP-2 제품 Root Path/Start/Motion 설치용으로 추가했다.
namespace Netstorm.Client.Tests;

/// <summary>제품 Root와 같은 효과 묶음으로 Motion 전체 부모를 설치한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>제품 흐름과 같은 순서로 지형·Dais·패킷 장치를 연결한 세션을 만든다.</summary>
    private static (HostSession Session, IReadOnlyList<OriginalTypeRecord> Types, ClientSurfaceGlobals Surface, IReadOnlyList<RiftTypeDefinition> Definitions) MotionRootScene()
    {
        var (session, types, surface) = SquidPacketScene();
        session.BuildIslandPostPopDevices(types, session.WorldFrames);
        session.BuildTerrainBinding(types, session.TerrainDiagnostics, new IslandRuntimeHooks { SetResidenceOwner = (_, _) => { }, Assertion = _ => { } });
        session.BuildRegionOwnershipDevices(types);
        session.BindSquidPacketDevices(surface.Storage, SquidPacketNames(session, types), new() { FormPacket = _ => { } });
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        return (session, types, surface, MissionFortLoad.LoadTypeDefinitions(startup.Files));
    }

    /// <summary>제품 Root 설치가 시작 본체·부모·지면과 실제 예약·파괴·Metadata를 연결한다.</summary>
    [Fact]
    public void MotionRootInstallsFullAssemblyWithRealDevices()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types, _, IReadOnlyList<RiftTypeDefinition> definitions) = MotionRootScene();
        HostMotionEffects effects = session.BuildMotionRootEffects(definitions);
        Assert.NotNull(effects.Cleanup.ReserveShared);
        Assert.NotNull(effects.Cleanup.Ritual);
        Assert.NotNull(effects.VirtualDestroy);
        Assert.True(effects.Cleanup.ReserveShared!());
        Assert.NotNull(effects.Path.Metadata);
        Assert.NotNull(effects.Path.SoundId);
        Assert.NotNull(effects.Path.Assertion);
        int priest = PlacePriest(session, types, 0, 9);
        RawPathStartType metadata = effects.Path.Metadata!(priest);
        Assert.True(metadata.Speed > 0);
        Assert.Equal(0u, effects.Path.SoundId!(priest));
        int contained = new RawSquidFactory(session.Pool, types).CreateContained(2u);
        effects.VirtualDestroy!(contained, 0);
        Assert.Throws<InvalidOperationException>(() => session.Pool.AllocatedBytes(contained));
        RawPathStart starter = session.BuildMotionRootDevices(definitions);
        Assert.Same(starter, session.PathStarter);
        Assert.NotNull(session.PathPriestHalt);
        Assert.NotNull(session.PathCarrierArrival);
        Assert.NotNull(session.PathPriestArrival);
        Assert.NotNull(session.MotionTerrain);
        Assert.Null(session.CurrentPathRuntime(priest));
        session.ReleasePlayerProcesses();
        Assert.Throws<InvalidOperationException>(() => session.PathStarter);
    }

    /// <summary>제품 Root 설치의 입력·음향 갈고리는 명시 거부한다. 재탐색은 실제 대상 재확인 본체에 잇는다.</summary>
    /// <remarks>2026-12-10 1.999에서 R6-live4c32 경로 재확인 결선용으로 갱신했다.
    /// 빈 이동 경로는 실제 재확인 본체에서 조용히 끝나므로 미연결 검사를 요구하지 않는다.</remarks>
    [Fact]
    public void MotionRootInputAndSoundHooksFailExplicitly()
    {
        (HostSession session, _, _, IReadOnlyList<RiftTypeDefinition> definitions) = MotionRootScene();
        HostMotionEffects effects = session.BuildMotionRootEffects(definitions);
        // 2.261에서 크랩 CarrierPickup은 실제 RawCarrierSteal.Try에 연결됐고 미연결 너겟 전달이 남는다.
        Assert.Throws<InvalidOperationException>(() => effects.Halt.NuggetTransfer!(1));
        Assert.Throws<InvalidOperationException>(() => effects.Carrier.Pickup!(1));
        Assert.Throws<InvalidOperationException>(() => effects.Priest.NeutralReturn!(1));
        Assert.Throws<InvalidOperationException>(() => effects.Path.StepSound!(0, 0, 0, 0));
        effects.Path.Retarget!(new RawPathRuntime(OriginalEdition.Patch1078), 1);
        Assert.Throws<InvalidOperationException>(() => effects.Carrier.PlayAt!(0, 0, null!, 0));
        session.ReleasePlayerProcesses();
    }

    /// <summary>제품 Root 설치는 한 번만 허용하고 장치 없이는 거부한다.</summary>
    [Fact]
    public void MotionRootInstallIsSingleAndRequiresDevices()
    {
        (HostSession session, _, _, IReadOnlyList<RiftTypeDefinition> definitions) = MotionRootScene();
        session.BuildMotionRootDevices(definitions);
        Assert.Throws<InvalidOperationException>(() => session.BuildMotionRootDevices(definitions));
        session.ReleasePlayerProcesses();
        var bare = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        Assert.Throws<InvalidOperationException>(() => bare.BuildMotionRootDevices(definitions));
        bare.ReleasePlayerRecordViews();
    }

    /// <summary>권한이 없으면 운반 귀가는 실제 대상 본체에서 조용히 끝난다.</summary>
    /// <remarks>2026-12-10 2.001에서 R6-live4c34 접근 귀환 귀가 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 3879행의 carrierGoHome 조립이다.
    /// Boss 거짓에서는 실제 귀환 선택을 타지 않고 조용히 끝남을 고정한다.</remarks>
    [Fact]
    public void MotionGoHomeSkipsWithoutBoss()
    {
        (HostSession session, _, _, IReadOnlyList<RiftTypeDefinition> definitions) = MotionRootScene();
        session.Gameplay.Authority.Boss = false;
        HostMotionEffects effects = session.BuildMotionRootEffects(definitions);
        Assert.NotNull(effects.CarrierGoHome);
        effects.CarrierGoHome!(1);
        Assert.Empty(session.AiRuntimeDiagnostics);
        session.ReleasePlayerProcesses();
    }

    /// <summary>권한이 있어도 귀환 후보가 없으면 운반 귀가는 실제 선택을 거쳐 조용히 끝난다.</summary>
    /// <remarks>2026-12-10 2.001에서 R6-live4c34 접근 귀환 귀가 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 3879행의 carrierGoHome 조립이다.
    /// Boss 참에서는 실제 운반 대상의 귀환 선택 본체로 넘어가 후보 없음을 조용히 고정한다.</remarks>
    [Fact]
    public void MotionGoHomeFindsThroughRealCarrierTarget()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types, _, IReadOnlyList<RiftTypeDefinition> definitions) = MotionRootScene();
        session.Gameplay.Authority.Boss = true;
        HostMotionEffects effects = session.BuildMotionRootEffects(definitions);
        session.BuildMotionRootDevices(definitions, effects);
        int priest = PlacePriest(session, types, 0, 9);
        effects.CarrierGoHome!(priest);
        Assert.Empty(session.AiRuntimeDiagnostics);
        session.ReleasePlayerProcesses();
    }

    /// <summary>대상 이동은 실제 객체 이름으로 이동 로그를 남긴다.</summary>
    /// <remarks>2026-12-10 2.003에서 R6-live4c36 이름 갈래 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 2963행의 hooks name 조립이다.
    /// Boss 참에서는 대상 접근 뒤 같은 실제 객체 이름 장치로 로그 이름을 읽는다.</remarks>
    [Fact]
    public void MovementNameLogsThroughRealObjectNames()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types, _, IReadOnlyList<RiftTypeDefinition> definitions) = MotionRootScene();
        session.Gameplay.Authority.Boss = true;
        HostMotionEffects effects = session.BuildMotionRootEffects(definitions);
        session.BuildMotionRootDevices(definitions, effects);
        int actor = PlacePriest(session, types, 0, 9);
        int target = PlacePriest(session, types, 0, 9);
        uint brain = session.AiBrainMemory.Allocate(RawAiBrainConstructor.BytesCount);
        session.AiBrains[2] = brain;
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x260, 4), 2u);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0xb00, 4), 1u);
        session.AiMovement.ToTarget(brain, new Sid(unchecked((ushort)actor)), new Sid(unchecked((ushort)target)), 0);
        Assert.Contains(session.AiRuntimeLogs, log => log.Contains(":move:"));
        Assert.Empty(session.AiRuntimeDiagnostics);
        session.ReleasePlayerProcesses();
    }

    /// <summary>로그가 꺼져도 대상 이동은 실제 객체 이름을 조용히 읽는다.</summary>
    /// <remarks>2026-12-10 2.003에서 R6-live4c36 이름 갈래 결선용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 2963행의 hooks name 조립이다.
    /// 이름 조회는 로그 여부 앞에서 실행되므로 미연결이면 여기서 멈춤을 고정한다.</remarks>
    [Fact]
    public void MovementNameResolvesQuietlyWithoutLog()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types, _, IReadOnlyList<RiftTypeDefinition> definitions) = MotionRootScene();
        session.Gameplay.Authority.Boss = true;
        HostMotionEffects effects = session.BuildMotionRootEffects(definitions);
        session.BuildMotionRootDevices(definitions, effects);
        int actor = PlacePriest(session, types, 0, 9);
        int target = PlacePriest(session, types, 0, 9);
        uint brain = session.AiBrainMemory.Allocate(RawAiBrainConstructor.BytesCount);
        session.AiBrains[2] = brain;
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(session.AiBrainMemory.Bytes(brain).AsSpan(0x260, 4), 2u);
        session.AiMovement.ToTarget(brain, new Sid(unchecked((ushort)actor)), new Sid(unchecked((ushort)target)), 0);
        Assert.Empty(session.AiRuntimeLogs);
        Assert.Empty(session.AiRuntimeDiagnostics);
        session.ReleasePlayerProcesses();
    }
}
