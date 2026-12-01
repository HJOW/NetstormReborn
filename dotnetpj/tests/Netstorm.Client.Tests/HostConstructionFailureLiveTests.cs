using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 같은 Native Client 물리의 실제 취소 수신·전체 가상 삭제와 세션 대여를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>원본 게임을 실행하지 않고 실제 Native 부품으로 취소 수신을 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 물리/Canon과 기존 보상·전체 배치 owner만 준비한다.</summary>
    private static ClientConstructionGlobals PrepareConstructionFailure(BombStrikeContext scene) => PrepareCarrierDropPoint(scene);
    /// <summary>준비는 현재 Player/풀/난수/Kernel을 유지하고 같은 owner·한 번 설치·반납 경계를 지킨다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionFailurePreservesOwnersAndLifetime()
    {
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; Assert.False(session.ConstructionFailureWorldReady); Assert.Throws<InvalidOperationException>(() => session.WorldConstructionFailure); var owner = PrepareConstructionFailure(scene);
        byte[] players = session.PlayerRecords.ToArray(); uint random = session.Game.State(), free = session.Pool.FreeCount; int processes = session.Kernel.Size();
        Assert.Throws<ArgumentException>(() => session.BuildConstructionFailureWorldDevices(new(scene.Surface.Storage, session.Game, scene.Surface.WallSeconds))); session.BuildConstructionFailureWorldDevices(owner); Assert.True(session.ConstructionFailureWorldReady);
        ConstructionFailureWorld world = session.WorldConstructionFailure; Assert.Same(world, owner.FailureWorld()); Assert.Same(session.Pool, world.Pool); Assert.Same(scene.Surface.Storage.Hash, world.Hash); Assert.Same(scene.Surface.Storage.Types, world.Types); Assert.Equal(players, session.PlayerRecords); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(processes, session.Kernel.Size()); Assert.Throws<InvalidOperationException>(() => session.BuildConstructionFailureWorldDevices(owner));
        session.ReleasePlayerRecordViews(); Assert.False(session.ConstructionFailureWorldReady); Assert.Throws<ObjectDisposedException>(() => session.WorldConstructionFailure); Assert.Throws<ObjectDisposedException>(() => session.ReceiveWorldConstructionReject(ReadOnlyMemory<byte>.Empty)); Assert.Same(world, owner.FailureWorld());
    }
    /// <summary>같은 장기 역할 배열은 현재 실제 TYPE를 갱신하고 조회가 게임 난수/풀을 소비하지 않는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionFailureUsesCurrentSharedPatternRoles()
    {
        using var scene = new BombStrikeContext(); var owner = PrepareConstructionFailure(scene); var session = scene.Session; session.BuildConstructionFailureWorldDevices(owner); var world = session.WorldConstructionFailure; uint old = session.GameAux.PuzzlePieceType, random = session.Game.State(), free = session.Pool.FreeCount;
        session.GameAux.PuzzlePieceType = 106; Assert.Same(world, session.WorldConstructionFailure); Assert.Equal(106u, world.PatternTypes.Span[0]); session.GameAux.PuzzlePieceType = old; Assert.Equal(old, owner.FailureWorld().PatternTypes.Span[0]); Assert.Equal(session.BridgeState.NoIslandType, world.NoIslandType()); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount);
    }
    /// <summary>고정2f 본문이 client/server SID의 실제 abstract를 전체 가상 삭제하고 프로세스를 정리한다.</summary>
    [Theory, InlineData(2u), InlineData(0u), SupportedOSPlatform("windows")]
    public void NativeConstructionRejectDeletesActualAbstractObjectsThroughFixedReceiver(uint createFlags)
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; var owner = PrepareConstructionFailure(scene); session.BuildConstructionFailureWorldDevices(owner); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); NuggetGround(scene);
        int processes = session.Kernel.Size(); int target = session.BuildPlayerWorldHooks().Create!(85, createFlags);
        // 실제 Place처럼 abstract와 HP0을 먼저 쓰고 같은 가상 Pop으로 공간에 등록한다.
        session.Pool.AllocatedBytes(target)[40] |= 1; RawHp(session, target, 0); session.PopWorldObject(target, 50, 60, 2);
        Assert.Equal(1, session.Pool.Slot(target)[40] & 1); Assert.Equal(0, session.Pool.Slot(target)[11] & RawSidPool.VoidBit); Assert.Equal(createFlags == 2, target < session.Pool.ServerFirstValue);
        byte[] packet = RawConstructionFailurePackets.WriteReject(new() { Type = 85, X = 50, Y = 60 }); session.ReceiveFixedConstructionPacket(0x004332c0, uint.MaxValue, packet);
        Assert.NotEqual(0, session.Pool.Slot(target)[11] & RawSidPool.FreeBit); Assert.Null(session.PlayerProcesses!.FindEventMasked(target, 0, 0)); Assert.Equal(processes, session.Kernel.Size());
    }

    /// <summary>예측 정리는 같은 실제 로컬 조각·현재 권한과 전체 가상 삭제를 사용한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionClearUsesCurrentAuthorityAndActualDeletion()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; var owner = PrepareConstructionFailure(scene);
        session.BuildConstructionFailureWorldDevices(owner); RawConstructionClear clear = session.WorldConstructionClear;
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); NuggetGround(scene);
        int target = session.BuildPlayerWorldHooks().Create!(85, 2); session.SetFortObjectOwner(target, 1);
        session.Pool.AllocatedBytes(target)[40] |= 1; RawHp(session, target, 0); session.PopWorldObject(target, 50, 60, 2);
        Assert.True(target < session.Pool.ServerFirstValue); Assert.Equal(0, session.Pool.Slot(target)[11] & RawSidPool.VoidBit);
        session.Gameplay.Authority.Boss = true; clear.Clear(new(84, 50, 60, 0, 0, 1));
        Assert.Equal(0, session.Pool.Slot(target)[11] & RawSidPool.FreeBit);
        session.Gameplay.Authority.Boss = false; clear.Clear(new(84, 50, 60, 0, 0, 1));
        Assert.NotEqual(0, session.Pool.Slot(target)[11] & RawSidPool.FreeBit);
        runtime.Dispose(); session.ReleasePlayerRecordViews();
        Assert.Throws<ObjectDisposedException>(() => clear.Clear(new(84, 50, 60, 0, 0, 1)));
    }

    /// <summary>실제 배치는 같은 SP·소유권·Pop을 사용하고 반납 뒤 이전 본체를 거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionPlaceUsesActualSpOwnerAndPop()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; var owner = PrepareConstructionFailure(scene);
        scene.Surface.Storage.BindFactoryPostPopLevel(new Audio.SceneMusicVirtualCount(scene.Surface).Count);
        session.BuildConstructionFailureWorldDevices(owner);
        var presentation = new ConstructionPlaceHooks
        {
            SendMoney = (_, _) => throw new IOException("미선택 환불"), Format = (_, _) => throw new IOException("미선택 서식"),
            TellOthers = (_, _) => throw new IOException("미선택 안내"), TellPlayer = (_, _) => throw new IOException("미선택 안내"),
            Tell = _ => throw new IOException("미선택 안내"), SendReject = (_, _) => throw new IOException("미선택 취소"),
        };
        session.BuildConstructionPlaceWorldDevices(owner, presentation); RawConstructionPlace place = session.WorldConstructionPlace;
        Assert.Same(session.Pool, place.Pool); Assert.Throws<InvalidOperationException>(() => session.BuildConstructionPlaceWorldDevices(owner, presentation));
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); NuggetGround(scene);
        session.Gameplay.Authority.Server = true; session.MissionPlayer.BattleOwner = 1; session.WorldGlobals.MissionPost = false;
        scene.Surface.Storage.Types[85].Cost = 10; session.Sp.Set(2, BitConverter.SingleToUInt32Bits(25));
        int sid = session.BuildPlayerWorldHooks().Create!(85, 0);
        var request = new ConstructionPlaceRequest(85, 50, 60, 0, 0, 2, ReadOnlyMemory<ushort>.Empty, 0, 0);
        place.ActualPlace(request, 1, _ => checked((ushort)sid));
        Assert.Equal(15f, BitConverter.UInt32BitsToSingle(session.Sp.Get(2))); Assert.Equal(2, session.Pool.Slot(sid)[34]);
        Assert.Equal(0, session.Pool.Slot(sid)[40] & 1);
        Assert.Equal(0, session.Pool.Slot(sid)[11] & RawSidPool.VoidBit);
        runtime.Dispose(); session.ReleasePlayerRecordViews();
        Assert.Throws<ObjectDisposedException>(() => place.ActualPlace(request, 1, _ => checked((ushort)sid)));
        Assert.Throws<ObjectDisposedException>(() => place.Refund(session.GameAux.NuggetTypeBox.Value, 2));
    }
}
