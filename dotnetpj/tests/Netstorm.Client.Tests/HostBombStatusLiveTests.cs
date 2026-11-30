using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 Native 자산/공간/플레어와 같은57 Form·수신/작성/반납을 창 없이 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>제품과 같은 현재 상태 효과 owner의 실제 장치 결선이다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>같은 장기 Native Surface와 실제 음소거 음향을 소유하는 검사 장면이다.</summary>
    private sealed class BombStatusContext : IDisposable
    {
        /// <summary>실제 장기 풀/시계/Player를 빌리는 Session이다.</summary>
        public HostSession Session { get; }
        /// <summary>현재 실제 TYPE를 빌린다.</summary>
        public IReadOnlyList<OriginalTypeRecord> Types { get; }
        /// <summary>현재 Native writer/펜스의 같은 장기 소유자다.</summary>
        public ClientSurfaceGlobals Surface { get; }
        /// <summary>실제 플레어 위치 소리를 음소거 관문으로 연결한다.</summary>
        private readonly HostMissionAudio _audio;
        /// <summary>실제 보호막 안내의 번역/Tell 요청만 관측하며 소리/공간은 실제 본체를 쓴다.</summary>
        public List<string> Messages { get; } = [];
        /// <summary>진단 복귀/중단 입력을 받으며 실제 게임값이나 시계를 보정하지 않는다.</summary>
        [SupportedOSPlatform("windows")]
        public BombStatusContext(Action<string, string, uint>? assertion = null, bool prepare = true)
        {
            string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
            _audio = new(new HostStartupScene(data), () => 0); _audio.PushMute();
            (Session, Types, Surface) = WorldDeletionRootScene(sharedNative: true, bindPackets: false, actualSelectionRecheck: true, priestEffects: session =>
            {
                var effects = _audio.BindPriest(session); effects.Shield.Translate = key => key; effects.Shield.Tell = Messages.Add; return effects;
            }, firstDevices: owner => owner.BindNativeDamageableDevices(_audio.PlayDamageableSound));
            Session.WireTerrainPostPopGraph(); Session.BuildWorldDeletionRootDevices();
            // 제품의 공통 후처리/펜스 분배 부모도 사제/상태 적용 전에 같은 Session에 설치한다.
            Session.BuildTerrainBinding(Types, Session.TerrainDiagnostics, new()
            {
                SetResidenceOwner = Session.SetFortObjectOwner,
                Assertion = text => throw new InvalidOperationException($"상태 검사 지형 진단:{text}"),
            });
            Session.BuildRegionOwnershipDevices(Types);
            Session.BuildFlareWorldDevices(_audio.PlayEffectAt);
            if (prepare) Session.BuildBombStatusWorldDevices(assertion ?? ((expression, file, line) => throw new InvalidOperationException($"예상 밖 진단:{expression} {file}:{line}")));
        }
        /// <summary>같은 실제 Host 자식을 외부 음향보다 먼저 반납한다.</summary>
        public void Dispose() { Session.ReleasePlayerRecordViews(); _audio.Dispose(); }
    }
    /// <summary>같은 실제 부모/지면에서 사제를 등록하고 상태 주문 공장 객체를 만든다.</summary>
    private static (int Target, int Invisible, int Paralyze) BombStatusActors(BombStatusContext scene)
    {
        int target = PlacePriest(scene.Session, scene.Types, 0, 9); PlayerWorldHooks world = scene.Session.BuildPlayerWorldHooks();
        // 이 장면은 건강한 사제의 상태/공간을 검사한다. 입력 HP0의 보호막 음향 경로는 별도 기존 검사다.
        RawHp(scene.Session, target, scene.Session.Reward.MaxHitPoints(target));
        int invisible = world.Create!(117, 2), paralyze = world.Create!(118, 2);
        scene.Session.Pool.AllocatedBytes(invisible)[34] = 1; scene.Session.Pool.AllocatedBytes(paralyze)[34] = 1;
        return (target, invisible, paralyze);
    }
    /// <summary>설치는 같은 전역/물리/난수를 보존하며 기본 생성은 시각/Init/부착을 하지 않는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombStatusPreparationAndUnstartedTimerDoNotInitializeWorld()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStatusContext(prepare: false); HostSession session = scene.Session;
        byte[] players = session.PlayerRecords.ToArray(); uint random = session.Game.State(), free = session.Pool.FreeCount; int kernel = session.Kernel.Size();
        session.BuildBombStatusWorldDevices((_, _, _) => throw new Exception("설치 중 진단"));
        session.ProcessTime.Value = double.NaN; BombEffectTimerProcess timer = session.MakeUnstartedBombTimer();
        Assert.Empty(timer.Fields.Members); Assert.Equal(0, timer.Fields.EndTime); Assert.Equal(100u, timer.Fields.Capacity); Assert.Equal(0, timer.Form());
        Assert.Equal(players, session.PlayerRecords); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(kernel, session.Kernel.Size()); Assert.Same(session.Alliances, session.WorldBombStatusState.Alliances);
        Assert.Throws<InvalidOperationException>(() => session.BuildBombStatusWorldDevices((_, _, _) => { })); session.ProcessTime.Value = 0;
    }
    /// <summary>현재 동맹 예외·은신/마비 적용과 실제 방향 플레어 생성/정기 부착을 확인한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombStatusUsesActualSpaceAlliancesAndFlare()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStatusContext(); HostSession session = scene.Session; var actors = BombStatusActors(scene);
        Assert.True(session.MayTargetWorldBombStatus(actors.Invisible, actors.Target)); session.ApplyWorldBombStatus(actors.Invisible, actors.Target); Assert.Equal(0x10, session.Pool.Slot(actors.Target)[40] & 0x10);
        session.Alliances[10] = 1; session.ApplyWorldBombStatus(actors.Paralyze, actors.Target); Assert.Equal(0, session.Pool.Slot(actors.Target)[40] & 0x20);
        int before = session.Kernel.Size(); uint random = session.Game.State(); session.Alliances[10] = 0; session.ApplyWorldBombStatus(actors.Paralyze, actors.Target);
        Assert.Equal(0x20, session.Pool.Slot(actors.Target)[40] & 0x20); Assert.Equal(0, session.Pool.Slot(actors.Target)[11] & 7); Assert.NotEqual(random, session.Game.State()); Assert.True(session.Kernel.Size() > before); Assert.Contains("PriestImmobile", scene.Messages);
        Assert.Contains(Enumerable.Range(1, session.Pool.Capacity - 1), sid => session.Pool.Slot(sid)[10] == 106 && (session.Pool.Slot(sid)[11] & 7) == 0 && session.PlayerProcesses.FindEvent(sid, 3) is not null);
    }
    /// <summary>실제57 Form의 만료가 같은 공간을 재등록하고 상태를 지운 뒤 자신을 반납한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombTimerExpiresSameLiveTargetAndReleasesItsActualForm()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStatusContext(); HostSession session = scene.Session; var actors = BombStatusActors(scene);
        session.Pool.AllocatedBytes(actors.Target)[40] |= 0x30; session.ProcessTime.Value = 10;
        BombEffectTimerProcess timer = session.ConstructWorldBombTimer(-1, [(uint)actors.Target], 3);
        session.PlayerProcesses.Attach(timer, 57, actors.Target, 0x50); int form = timer.Form(); Assert.Same(timer, session.PlayerProcesses.FromForm(form)); Assert.Equal(9, timer.Fields.EndTime);
        timer.RunFrame(); Assert.Equal(0, session.Pool.Slot(actors.Target)[40] & 0x30); Assert.Equal(0, session.Pool.Slot(actors.Target)[11] & 7); Assert.Null(session.PlayerProcesses.FromForm(form)); Assert.Equal(1, session.Pool.Slot(form)[11] & 1);
    }
    /// <summary>Native 공통 writer는 현재 헤더/선언 DWORD를 읽으며 같은 필드/버퍼의 미작성 tail을 보존한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombTimerWriterReadsCurrentLongLivedHeaderAndLength()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStatusContext(); HostSession session = scene.Session; session.ProcessTime.Value = 3;
        BombEffectTimerProcess timer = session.ConstructWorldBombTimer(-2, [11, 11, 0x12345678], 0x87654321); byte[] packet = Enumerable.Repeat((byte)0xa5, 40).ToArray();
        session.GameAux.BombTimerHeader[0] = 0x66; session.GameAux.BombTimerHeader[1] = 0x83; session.GameAux.BombTimerInitialLengthBox.Value = 0x12340005;
        Assert.Equal(28, scene.Surface.Storage.SerializeProcessForm(timer, packet, true, 99)); Assert.Equal(3, packet[0]); Assert.Equal(0x66, packet[1]); Assert.Equal(5, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(2))); Assert.Equal(1, BinaryPrimitives.ReadDoubleLittleEndian(packet.AsSpan(8))); Assert.Equal(0x87654321u, BinaryPrimitives.ReadUInt32LittleEndian(packet.AsSpan(18))); Assert.Equal(new byte[] { 11, 0, 11, 0, 0x78, 0x56 }, packet.AsSpan(22, 6).ToArray()); Assert.All(packet[28..], value => Assert.Equal(0xa5, value));
        session.GameAux.BombTimerInitialLengthBox.Value = 0; Assert.Equal(28, scene.Surface.Storage.SerializeProcessForm(timer, packet, false, 0)); Assert.Equal(4, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(2)));
    }
    /// <summary>고정7d 본체는 실제 free 서버 Form을 선택해 현재 수신 필드를 같은 Kernel에 부착한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeFixedBombTimerReceiverAttachesSpecifiedCurrentForm()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStatusContext(); HostSession session = scene.Session; int parent = session.BuildPlayerWorldHooks().Create!(70, 2);
        int form = Enumerable.Range(RawSidPool.ServerFirst, session.Pool.Capacity - RawSidPool.ServerFirst).First(sid => (session.Pool.Slot(sid)[11] & 1) != 0); byte[] packet = new byte[26];
        RawBombTimerPacket.Write(new() { Members = [0, 0], Flags = 3, EndTime = 14.5 }, form, parent, packet, 26);
        session.Gameplay.Authority.Boss = false; session.ReceiveFixedCarrierPacket(0x41e320, 99, packet);
        var timer = Assert.IsType<BombEffectTimerProcess>(session.PlayerProcesses.FromForm(form)); Assert.Equal(parent, timer.Parent()); Assert.Equal(14.5, timer.Fields.EndTime); Assert.Equal(new uint[] { 0, 0 }, timer.Fields.Members); Assert.Equal(3u, timer.Fields.Flags);
        Assert.Throws<InvalidOperationException>(() => session.ReceiveWorldBombTimer(packet));
        session.Gameplay.Authority.Boss = true; Assert.Contains("204", Assert.Throws<InvalidOperationException>(() => session.ReceiveWorldBombTimer(packet)).Message);
    }
    /// <summary>진단 복귀 뒤 현재 DWORD를 읽고 같은 실제 장기 펜스 자식에 연결한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombFenceParentUsesCurrentWholeTypeAndActualChildren()
    {
        if (!OperatingSystem.IsWindows()) return;
        List<uint> lines = []; using var scene = new BombStatusContext((expression, file, line) => { Assert.Equal("fence.getType() == sunFenceType", expression); lines.Add(line); }); HostSession session = scene.Session;
        int target = session.BuildPlayerWorldHooks().Create!(136, 2); session.Pool.AllocatedBytes(target)[40] |= 1;
        session.Gameplay.AiDebug.Checking.Value = unchecked((int)0x80000000); session.GameAux.SunFenceTypeBox.Value = 0xffffff88;
        session.DispatchBombFence(target, FenceTypeOperation.Rebuild); Assert.Equal(new uint[] { 0x60f }, lines);
        session.GameAux.SunFenceTypeBox.Value = 136; session.DispatchBombFence(target, FenceTypeOperation.Rebuild); Assert.Single(lines); Assert.Same(scene.Surface.Storage.FenceRebuild().Pool, session.Pool);
    }
    /// <summary>실제 Pop한 두 펜스가 현재 Player 동맹을 읽고 같은 Native 생성기로 표식/연결선을 만든다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombFenceActualNeighborsUseCurrentPlayerAndBuildLinks()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStatusContext(); HostSession session = scene.Session; PlayerWorldHooks world = session.BuildPlayerWorldHooks();
        TerrainStampHooks stamp = session.BuildTerrainStampHooks(scene.Types); List<int> fences = [];
        // 두 실제 지면/펜스를 원래 Pop에 등록하며 체력은 건강한 입력으로 지정한다.
        for (int i = 0; i < 2; i++)
        {
            int y = 50 - i * 5; int ground = stamp.Create!(97, 1); stamp.Pop!(ground, 50, y, 0x02000061);
            int fence = world.Create!(136, 0); world.SetOwner!(fence, (uint)(i + 1)); RawHp(session, fence, session.Reward.MaxHitPoints(fence)); session.PopWorldObject(fence, 50, y, 9); fences.Add(fence);
        }
        // 펜스 이웃은 후보owner 행→원본owner 열이므로2→1의 현재 DWORD를 읽는다.
        session.Alliances[19] = 0; Assert.Equal(0, scene.Surface.Storage.FenceNeighbors().Neighbor(fences[0], 0, true));
        session.Alliances[19] = 1; Assert.Equal(fences[1], scene.Surface.Storage.FenceNeighbors().Neighbor(fences[0], 0, true));
        session.DispatchBombFence(fences[0], FenceTypeOperation.Rebuild);
        Assert.Contains(Enumerable.Range(1, session.Pool.Capacity - 1), sid => session.Pool.Slot(sid)[10] == 90 && (session.Pool.Slot(sid)[11] & 7) == 0);
        Assert.Contains(Enumerable.Range(1, session.Pool.Capacity - 1), sid => session.Pool.Slot(sid)[10] == 170 && (session.Pool.Slot(sid)[11] & 7) == 0);
    }
    /// <summary>Host/Player 반납 두 경계에서 이전 타이머도 현재 시계/공간 실행을 거부한다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(false)]
    [InlineData(true)]
    public void NativeBombStatusRejectsRetiredWorldBeforeStateWrite(bool players)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStatusContext(); HostSession session = scene.Session; var actors = BombStatusActors(scene); BombEffectTimerProcess timer = session.MakeUnstartedBombTimer();
        byte before = session.Pool.Slot(actors.Target)[40]; if (players) session.ReleasePlayerRecordViews(); else session.ReleasePlayerProcesses();
        Assert.Throws<ObjectDisposedException>(() => session.ApplyWorldBombStatus(actors.Invisible, actors.Target)); Assert.Throws<ObjectDisposedException>(() => session.MakeUnstartedBombTimer()); Assert.Throws<ObjectDisposedException>(() => timer.RunFrame()); Assert.Equal(before, session.Pool.Slot(actors.Target)[40]);
    }
}
