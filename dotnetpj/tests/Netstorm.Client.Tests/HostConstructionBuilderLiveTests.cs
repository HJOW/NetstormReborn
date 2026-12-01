using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 같은 Native World의 건설 Builder 준비와 실제 기준점·경로를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>원본 게임 창 없이 같은 실제 생성기와 에너지·경로를 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 Builder의 선행 장치를 제품과 같은 순서로 준비한다.</summary>
    [SupportedOSPlatform("windows")]
    private static ClientConstructionGlobals PrepareNativeBuilder(BombStrikeContext scene)
    {
        var owner = PrepareConstructionFailure(scene); PrepareDudeMotion(scene); var session = scene.Session;
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        scene.Surface.Storage.BindFactoryPostPopLevel(new Audio.SceneMusicVirtualCount(scene.Surface).Count);
        session.BuildNativeEnergyWorldDevices(definitions); session.BuildConstructionFailureWorldDevices(owner);
        session.BuildConstructionPlaceWorldDevices(owner, new()
        {
            SendMoney = (_, _) => throw new IOException("미선택 환불"), Format = (_, _) => throw new IOException("미선택 서식"),
            TellOthers = (_, _) => throw new IOException("미선택 안내"), TellPlayer = (_, _) => throw new IOException("미선택 안내"),
            Tell = _ => throw new IOException("미선택 안내"), SendReject = (_, _) => throw new IOException("미선택 취소"),
        });
        return owner;
    }
    /// <summary>준비는 기존 상태를 유지하고 기준점이 없으면 생성 없이 5를 반환하며 반납 뒤 이전 몸체도 거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBuilderPreparationAndMissingAnchorPreserveWorld()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); var session = scene.Session; var owner = PrepareNativeBuilder(scene);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        uint free = session.Pool.FreeCount, random = session.Game.State(); int processes = session.Kernel.Size(); byte[] players = session.PlayerRecords.ToArray();
        Assert.Throws<ArgumentException>(() => session.BuildConstructionBuilderWorldDevices(new(scene.Surface.Storage, session.Game, scene.Surface.WallSeconds), definitions));
        session.BuildConstructionBuilderWorldDevices(owner, definitions); RawConstructionBuilder body = session.WorldConstructionBuilder;
        Assert.Same(session.Pool, body.Pool); Assert.Equal(0x50444200u, session.BuilderApproachMask.Value);
        Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(random, session.Game.State()); Assert.Equal(processes, session.Kernel.Size()); Assert.Equal(players, session.PlayerRecords);
        Assert.Throws<InvalidOperationException>(() => session.BuildConstructionBuilderWorldDevices(owner, definitions));
        int target = session.BuildPlayerWorldHooks().Create!(85, 0); LightningPosition(session, target, 54, 60); free = session.Pool.FreeCount;
        Assert.Equal(5, body.Move(1, target, 0, 0)); Assert.Equal(free, session.Pool.FreeCount);
        session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => body.Move(1, target, 0, 0)); Assert.Throws<ObjectDisposedException>(() => session.WorldConstructionBuilder);
    }

    /// <summary>실제 기준점에서 현재 생성자별 표시와 사제 경로 도착 시각을 반환한다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(11)]
    [InlineData(12)]
    [InlineData(13)]
    [InlineData(uint.MaxValue)]
    public void NativeBuilderCreatesSelectedTailAndConstructionPath(uint effectType)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); var session = scene.Session; var owner = PrepareNativeBuilder(scene);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.BuildConstructionBuilderWorldDevices(owner, definitions); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); StampDudeMotionGround(scene);
        int anchor = scene.Surface.Storage.Hash.Cell(0, 50, 60); Assert.NotEqual(0, anchor);
        session.Pool.AllocatedBytes(anchor)[34] = 1; scene.Surface.Storage.PostPopState.OwnerFactories[1].Append(anchor);
        scene.Surface.Storage.Types[85].Flags2 |= 6; scene.Surface.Storage.Types[85].FootX = 1; scene.Surface.Storage.Types[85].FootY = 1;
        int target = session.BuildPlayerWorldHooks().Create!(85, 0); LightningPosition(session, target, 54, 60);
        Assert.Equal((uint)anchor, owner.LocateAnchor(1, 85, 54, 60)); int builder = session.Pool.FirstFree(true); session.PlayerProcessClock.Now = 10;
        session.GameAux.StreakProcessTypeBox.Value = effectType;
        if (effectType == 13)
        {
            scene.Surface.Storage.Types[13].ConstructorAddress = 0x12345678; InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.WorldConstructionBuilder.Move(1, target, 0, 0));
            Assert.Contains("12345678", error.Message); Assert.Null(session.CurrentPathRuntime(builder)); Assert.Equal(0, session.WorldStreak.Size); Assert.Equal(0, session.WorldFieryTail.Size); return;
        }
        if (effectType == uint.MaxValue)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => session.WorldConstructionBuilder.Move(1, target, 0, 0)); Assert.Null(session.CurrentPathRuntime(builder)); Assert.Equal(0, session.WorldStreak.Size); Assert.Equal(0, session.WorldFieryTail.Size); return;
        }
        double arrival = session.WorldConstructionBuilder.Move(1, target, 0, 0); Assert.NotEqual(5, arrival);
        Assert.Equal(session.PathStartState.TeleportType, session.Pool.Slot(builder)[10]); Assert.Equal(1, session.Pool.Slot(builder)[34]);
        Assert.NotNull(session.CurrentPathRuntime(builder)); Assert.Equal(effectType == 12 ? 1 : 0, session.WorldStreak.Size); Assert.Equal(effectType == 11 ? 1 : 0, session.WorldFieryTail.Size);
    }

    /// <summary>실제 건설 사제 경로의 도착이 같은 서버 대상 진행을 시작하고 사제를 반납한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBuilderPathArrivalStartsActualConstructionProgress()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; ClientConstructionGlobals owner = PrepareNativeBuilder(scene);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions; session.BuildConstructionBuilderWorldDevices(owner, definitions); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); StampDudeMotionGround(scene);
        int anchor = scene.Surface.Storage.Hash.Cell(0, 50, 60); session.Pool.AllocatedBytes(anchor)[34] = 1; scene.Surface.Storage.PostPopState.OwnerFactories[1].Append(anchor);
        scene.Surface.Storage.Types[85].Flags1 |= 0x8000; scene.Surface.Storage.Types[85].FootX = scene.Surface.Storage.Types[85].FootY = 1;
        int target = session.BuildPlayerWorldHooks().Create!(85, 0); session.BuildPlayerWorldHooks().SetOwner!(target, 1); session.Pool.AllocatedBytes(target)[40] |= 1;
        session.SetWorldLoadingDepth(1); session.PopWorldObject(target, 54, 60, 9); session.SetWorldLoadingDepth(0); Assert.Equal(0, session.Pool.Slot(target)[11] & 4); uint originalFlags = scene.Surface.Storage.Types[85].Flags2; scene.Surface.Storage.Types[85].Flags2 |= 6; RawHp(session, target, 0); scene.Visuals.SetView(0, 0, new(0, 0, 1024, 768));
        int builder = session.Pool.FirstFree(true); session.PlayerProcessClock.Now = 10; session.ProcessTime.Value = 10; scene.Visuals.PrepareFrame(10, 1); double arrival = session.WorldConstructionBuilder.Move(1, target, 0, 0); Assert.NotEqual(5, arrival); scene.Surface.Storage.Types[85].Flags2 = originalFlags;
        int form = new RawContainedLookup(session.Pool, (_, _) => throw new InvalidOperationException("도착 검사 조회에서 삭제" )).Find(builder, session.PathProcessState.TeleportProcess); RawPathProcess path = Assert.IsType<RawPathProcess>(session.PlayerProcesses.FromForm(form));
        // 실제 경로 프레임을 현재 시각에 맞춰 도착까지 진행한다.
        for (int tick = 0; tick < 1000 && (session.Pool.Slot(builder)[11] & 3) == 0; tick++) { session.PlayerProcessClock.Now += .02; session.ProcessTime.Value = session.PlayerProcessClock.Now; path.RunFrame(); }
        Assert.NotEqual(0, session.Pool.Slot(builder)[11] & 3); Assert.Null(session.PlayerProcesses.FromForm(form));
        ConstructionProcess progress = Progress(session); Assert.Equal(target, progress.Parent()); Assert.Equal((double).6f, progress.Fields.End - progress.Fields.Start, 6); Assert.Equal(1, session.WorldConstruction.Size); Assert.Equal(0, session.WorldStreak.Size);
        session.Gameplay.Authority.Boss = true; session.ProcessTime.Value = progress.Fields.End; scene.Visuals.PrepareFrame(progress.Fields.End, 2); progress.RunFrame();
        Assert.Equal(0, session.Pool.Slot(target)[40] & 1); Assert.Equal(session.Reward.MaxHitPoints(target), System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..]));
    }

    /// <summary>마나 볼트는 건설 사제 대신 장기 도착 본체와 실제 Host 예약을 사용한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeManaBoltArrivalUsesActualHostAndCurrentDevices()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; _ = PrepareNativeBuilder(scene);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        int bolt = session.BuildPlayerWorldHooks().Create!(session.PathStartState.ManaBoltType, 2);
        byte[] before = session.Pool.Slot(bolt).ToArray();
        HostMotionEffects effects = session.BuildMotionRootEffects(definitions);
        InvalidOperationException missing = Assert.Throws<InvalidOperationException>(() => effects.Path.ConstructionArrival!(bolt, 0, 0));
        Assert.Contains("마나 볼트 실제 장기 장치", missing.Message); Assert.Equal(before, session.Pool.Slot(bolt).ToArray());
        var sounds = new List<string>(); scene.Surface.BindNativeManaDevices((x, y, name) => { sounds.Add(name); scene.Audio.PlayEffectAt(x, y, name, 0); });
        int target = session.BuildPlayerWorldHooks().Create!(85, 2);
        Span<byte> boltRaw = session.Pool.AllocatedBytes(bolt), targetRaw = session.Pool.AllocatedBytes(target);
        boltRaw[34] = targetRaw[34] = 1; targetRaw[40] |= 1;
        System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(boltRaw[14..], 190.75f);
        System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(boltRaw[18..], 190.75f);
        System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(targetRaw[14..], 190.5f);
        System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(targetRaw[18..], 190.5f);
        scene.Surface.Storage.Hash.Bucket(1, 190.5f, 190.5f) = (ushort)target;
        session.ProcessTime.Value = 12.5; scene.Surface.Storage.ManaInterval.Value = .125f;
        Assert.Equal(1000u, effects.Path.ConstructionArrival!(bolt, 0, 0));
        RegularProcess process = Assert.IsType<RegularProcess>(scene.Surface.Processes.Host().FindEvent(bolt, 1));
        Assert.Equal(.125f, process.Payload()); Assert.Equal(12.5, process.Time());
        Assert.Equal(new[] { "sunCannonRaiseLower5.wav" }, sounds);
    }
    /// <summary>변경하지 않은 Streak 전역과 실제 TYPE 생성자가 Builder 이동에서 같은 표시를 만든다.</summary>
    /// <remarks>2026-12-01 원본에서 변경 경로가 없는 Teleport 생성자 경계를 확인한다.</remarks>
    [Fact, SupportedOSPlatform("windows")]
    public void TeleportCurrentStreakTypeIsFixedOriginalStreak()
    {
        if (!OperatingSystem.IsWindows()) return;
        Assert.Equal(12u, new RawGameAuxState().StreakProcessTypeBox.Value);
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; ClientConstructionGlobals owner = PrepareNativeBuilder(scene);
        Assert.Equal(12u, session.GameAux.StreakProcessTypeBox.Value);
        Assert.Equal(0x458760u, scene.Surface.Storage.Types[12].ConstructorAddress);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.BuildConstructionBuilderWorldDevices(owner, definitions); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); StampDudeMotionGround(scene);
        int anchor = scene.Surface.Storage.Hash.Cell(0, 50, 60); Assert.NotEqual(0, anchor);
        session.Pool.AllocatedBytes(anchor)[34] = 1; scene.Surface.Storage.PostPopState.OwnerFactories[1].Append(anchor);
        scene.Surface.Storage.Types[85].Flags2 |= 6; scene.Surface.Storage.Types[85].FootX = scene.Surface.Storage.Types[85].FootY = 1;
        int target = session.BuildPlayerWorldHooks().Create!(85, 0); LightningPosition(session, target, 54, 60);
        Assert.Equal((uint)anchor, owner.LocateAnchor(1, 85, 54, 60)); int builder = session.Pool.FirstFree(true); session.PlayerProcessClock.Now = 10;
        Assert.NotEqual(5, session.WorldConstructionBuilder.Move(1, target, 0, 0));
        Assert.NotNull(session.CurrentPathRuntime(builder)); Assert.Equal(1, session.WorldStreak.Size); Assert.Equal(0, session.WorldFieryTail.Size);
    }

    /// <summary>비Native 조립의 마나 도착은 명시 오류를 내고 풀과 대상의 상태를 보존한다.</summary>
    /// <remarks>2026-12-01 제품의 Native 전송 선행 설치로 도달하지 않는 개발 경계를 확인한다.</remarks>
    [Fact]
    public void NonNativeManaArrivalIsDevelopmentOnlyBoundary()
    {
        (HostSession session, _, ClientSurfaceGlobals surface, var definitions) = MotionRootScene();
        try
        {
            Assert.False(surface.Storage.UsesNativeTransmissionDevices());
            HostMotionEffects effects = session.BuildMotionRootEffects(definitions); session.BuildMotionRootDevices(definitions, effects);
            int parent = session.BuildPlayerWorldHooks().Create!(85, 2); int bolt = session.BuildPlayerWorldHooks().Create!(105, 2);
            // 포함 자산의 실제 부모·머리 링크를 준비해 오류 뒤에도 관계가 보존되는지 검사한다.
            System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(bolt)[14..], (ushort)parent);
            System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(parent)[6..], (ushort)bolt); session.Pool.AllocatedBytes(bolt)[11] |= 8;
            byte[] parentBefore = session.Pool.Slot(parent).ToArray(), boltBefore = session.Pool.Slot(bolt).ToArray(); uint free = session.Pool.FreeCount;
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => effects.Path.ConstructionArrival!(bolt, 0, 0));
            Assert.Equal("Motion 실제 효과 미연결(R6): 마나 볼트 도착", error.Message);
            Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(parentBefore, session.Pool.Slot(parent).ToArray()); Assert.Equal(boltBefore, session.Pool.Slot(bolt).ToArray());
        }
        finally { session.ReleasePlayerRecordViews(); }
    }

    /// <summary>실제 Teleport 생성자 선택과 EvilRay 부착 TYPE·원천의 현재 주소를 구별한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBuilderSelectsEvilRayConstructorAndCurrentOwners()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; ClientConstructionGlobals owner = PrepareNativeBuilder(scene);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.BuildConstructionBuilderWorldDevices(owner, definitions);
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); StampDudeMotionGround(scene);
        int anchor = scene.Surface.Storage.Hash.Cell(0, 50, 60); session.Pool.AllocatedBytes(anchor)[34] = 1; scene.Surface.Storage.PostPopState.OwnerFactories[1].Append(anchor);
        scene.Surface.Storage.Types[85].Flags2 |= 6; scene.Surface.Storage.Types[85].FootX = scene.Surface.Storage.Types[85].FootY = 1;
        int target = session.BuildPlayerWorldHooks().Create!(85, 0); LightningPosition(session, target, 54, 60); int builder = session.Pool.FirstFree(true);
        scene.Surface.Storage.Types[57].ConstructorAddress = 0x4536a0; session.GameAux.StreakProcessTypeBox.Value = 57; session.GameAux.EvilRayProcessTypeBox.Value = 10; session.GameAux.ParticleSourceBox.Value = 0x12345678;
        Assert.NotEqual(5, session.WorldConstructionBuilder.Move(1, target, 0, 0)); Assert.Equal(1, session.WorldEvilRay.Size);
        EvilRayVisualProcess effect = Assert.IsType<EvilRayVisualProcess>(Enumerable.Range(1, checked((int)session.Kernel.Capacity())).Select(i => session.Kernel.Get((uint)i)).First(p => p is EvilRayVisualProcess));
        Assert.Equal(builder, effect.Parent()); Assert.Equal(10, session.Pool.Slot(effect.Form())[10]); Assert.Equal(0x12345678u, effect.Fields.Source); Assert.Equal(50, effect.Fields.Particles.Length);
        session.GameAux.ParticleSourceBox.Value = 77; session.GameAux.EvilRayProcessTypeBox.Value = 12; EvilRayVisualProcess next = Assert.IsType<EvilRayVisualProcess>(session.AddWorldEvilRay(builder)); Assert.Equal(77u, next.Fields.Source); Assert.Equal(12, session.Pool.Slot(next.Form())[10]); Assert.Equal(0x12345678u, effect.Fields.Source);
    }
}
