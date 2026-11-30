using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 Native 오벨리스크의 보상 후처리와 장기 정기 분배를 창 없이 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>동일 Client/Session 풀·실제 공장/Pop·현재 역할과 정기 수명을 대조한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>장기 보상을 실제 게임 난수에 연결하고 현재 후보 중 한 TYPE만 남긴다.</summary>
    private static uint PrepareGemReward(BombStrikeContext scene)
    {
        scene.Surface.BindNativeGemRewardDevices(scene.Session.Game); var owner = scene.Surface.Construction;
        uint[] eligible = scene.Types.Select((type, index) => (type, index)).Where(row => (row.type.Flags2 & 0x100) != 0 && row.type.Level is >= 0 and <= 3 && row.index != 0).Select(row => (uint)row.index).ToArray();
        uint selected = eligible.First(); owner.ConstructionExcludedTypes.Entries = eligible.Where(type => type != selected).ToArray(); owner.ConstructionExcludedTypes.Count = (uint)owner.ConstructionExcludedTypes.Entries.Length;
        scene.Session.BuildGemRewardWorldDevices(owner); return selected;
    }
    /// <summary>실제 지면 위 서버 영역의 오벨리스크를 만들고 현재 로딩 깊이/권한으로 Pop한다.</summary>
    private static int PopGem(BombStrikeContext scene, uint loading, bool boss, uint flags)
    {
        _ = PlacePriest(scene.Session, scene.Types, 0, 9); scene.Session.Gameplay.Authority.Boss = boss; scene.Session.SetWorldLoadingDepth(loading);
        int sid = scene.Surface.Storage.CreateAsset(112); BinaryPrimitives.WriteUInt16LittleEndian(scene.Session.Pool.AllocatedBytes(sid)[12..], 77);
        scene.Session.PopWorldObject(sid, 50, 60, flags); scene.Session.SetWorldLoadingDepth(0); return sid;
    }
    /// <summary>현재 boss/로딩/flags로 QA 선택을 나누고 두 실제 장기 정기는 독립적으로 예약한다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(0u, true, 1u, true)]
    [InlineData(1u, true, 1u, false)]
    [InlineData(0u, false, 1u, false)]
    [InlineData(0u, true, 0u, true)]
    public void NativeGemPostPopUsesActualCurrentAuthorityLoadingAndDeck(uint loading, bool boss, uint flags, bool selected)
    {
        using var scene = new BombStrikeContext(); uint chosen = PrepareGemReward(scene); using var runtime = HostMissionRuntime.Create(scene.Session, scene.Surface.Storage);
        int sid = PopGem(scene, loading, boss, flags); Assert.Equal(selected ? (ushort)chosen : (ushort)77, BinaryPrimitives.ReadUInt16LittleEndian(scene.Session.Pool.Slot(sid)[12..]));
        // 새 객체의 실제 Pop은 입력flags0에서도 활성화bit1을 더해 최초 후처리를 실행한다.
        RegularProcess animation = Assert.IsType<RegularProcess>(scene.Session.PlayerProcesses.FindEvent(sid, 0)), notice = Assert.IsType<RegularProcess>(scene.Session.PlayerProcesses.FindEvent(sid, 1));
        Assert.Equal(0f, animation.Payload()); Assert.Equal(.01f, notice.Payload()); Assert.Equal(scene.Session.PlayerProcessClock.Now, animation.Time()); Assert.Equal(scene.Session.PlayerProcessClock.Now, notice.Time());
        Assert.Same(scene.Surface.Storage.BuriedPostPop(), scene.Surface.Storage.BuriedPostPop()); Assert.False(scene.Session.Gameplay.RuntimeCallActive(scene.Session));
    }
    /// <summary>같은 장기 정기는 Runtime 공개 없이 현재 A/B 프레임과 동일 난수·원래 payload 반환을 사용한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeGemRegularUsesSameLongBodyAndCurrentFramesWithoutRuntime()
    {
        using var scene = new BombStrikeContext(); PrepareGemReward(scene);
        using (var runtime = HostMissionRuntime.Create(scene.Session, scene.Surface.Storage))
        {
            int parent = PopGem(scene, 1, true, 1); RegularProcess animation = Assert.IsType<RegularProcess>(scene.Session.PlayerProcesses.FindEvent(parent, 0)); var actualRandom = new GameRandom(scene.Session.Game.State()); float actualDelay = actualRandom.Next(6) + 2;
            scene.Session.PlayerProcessClock.Now = animation.Time(); animation.RunFrame(); Assert.Equal(1u, animation.Count()); Assert.Equal(actualDelay, animation.Payload()); Assert.Equal(actualRandom.State(), scene.Session.Game.State());
        }
        int sid = Assert.Single(SummonLiveType(scene.Session, 112)); var storage = scene.Surface.Storage; RawBuriedRegular body = storage.BuriedRegular(); Assert.Same(body, storage.BuriedRegular()); uint before = scene.Session.Game.State();
        Assert.Equal(7.25f, storage.HandleDefaultRegular(sid, 1, uint.MaxValue, 7.25f)); Assert.Equal(before, scene.Session.Game.State());
        var expected = new GameRandom(before); float delay = expected.Next(6) + 2; Assert.Equal(delay, storage.HandleDefaultRegular(sid, 0, 0, .1f)); Assert.Equal(expected.State(), scene.Session.Game.State()); Assert.Equal(scene.Session.WorldFrames[112].Run((byte)'A').First, BinaryPrimitives.ReadInt32LittleEndian(scene.Session.Pool.Slot(sid)[36..]));
        // 보호 자산의 buried에는 B구간이 없으므로 실제 B구간을 가진 현재 TYPE로 변경해 다음 조회를 확인한다.
        int currentType = Enumerable.Range(70, 118).First(type => scene.Session.WorldFrames[type].Run((byte)'B').Count > 0); scene.Session.Pool.AllocatedBytes(sid)[10] = (byte)currentType;
        RiftTypeFrames.LetterRun run = scene.Session.WorldFrames[currentType].Run((byte)'B'); before = scene.Session.Game.State(); Assert.Equal(.1f, storage.HandleDefaultRegular(sid, 0, 1, .1f)); Assert.Equal(run.First, BinaryPrimitives.ReadInt32LittleEndian(scene.Session.Pool.Slot(sid)[36..])); Assert.Equal(before, scene.Session.Game.State()); Assert.False(scene.Session.Gameplay.Borrowed()); scene.Session.Pool.AllocatedBytes(sid)[10] = 112;
        // 세션 반납 뒤에도 장기 본체 정체성이 남고 원래 사건1은 효과 없이 반환한다.
        scene.Session.ReleasePlayerRecordViews(); Assert.Same(body, storage.BuriedRegular()); Assert.Equal(.01f, storage.HandleDefaultRegular(sid, 1, 1, .01f));
    }
    /// <summary>실제 보상 공개가 같은 공장/현재 좌표 Pop·원 오벨리스크 가상 삭제까지 진행한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeGemRevealUsesActualFactoryPopAndVirtualDeletion()
    {
        using var scene = new BombStrikeContext(); uint chosen = PrepareGemReward(scene); Assert.Same(scene.Surface.Construction.GemReward(), scene.Session.WorldGemReward);
        using var runtime = HostMissionRuntime.Create(scene.Session, scene.Surface.Storage); int sid = PopGem(scene, 0, true, 1); uint random = scene.Session.Game.State();
        int created = scene.Session.WorldGemReward.Reveal(sid); ReadOnlySpan<byte> raw = scene.Session.Pool.Slot(created);
        Assert.Equal(chosen, (uint)raw[10]); Assert.Equal(50f, BinaryPrimitives.ReadSingleLittleEndian(raw[14..])); Assert.Equal(60f, BinaryPrimitives.ReadSingleLittleEndian(raw[18..])); Assert.Equal(0, raw[11] & 7); Assert.NotEqual(0, scene.Session.Pool.Slot(sid)[11] & 3); Assert.Equal(random, scene.Session.Game.State());
        Assert.Null(scene.Session.PlayerProcesses.FindEvent(sid, 0)); Assert.Null(scene.Session.PlayerProcesses.FindEvent(sid, 1)); Assert.False(scene.Session.Gameplay.RuntimeCallActive(scene.Session));
        scene.Session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => scene.Session.WorldGemReward); Assert.Same(scene.Surface.Construction.GemReward(), scene.Surface.Construction.GemReward());
    }
}
