// 실제 운반체 입력이 같은 세션 선택·경로·음향·건설 장치에 연결되는지 창 없이 검증한다.
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostPriestWorldLiveTests 형식이 있다.
namespace Netstorm.Client.Tests;

// 같은 실제 장치의 준비·상태·수명을 창 없이 검증한다.
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>같은 실제 총 중심과 첫 Client 건설 owner·운동 부모를 준비한다.</summary>
    private static ClientConstructionGlobals PrepareCarrierInput(BombStrikeContext scene, IReadOnlyList<RiftTypeDefinition> definitions)
    {
        scene.Session.BuildGunTargetWorldDevices(definitions); _ = PrepareGemReward(scene); var owner = PrepareConstructionPlacement(scene); scene.Session.BuildMotionRootDevices(definitions); return owner;
    }

    /// <summary>호출자 UI 갈고리의 실제 묶음이다. 세션 결선은 그대로 빌린다.</summary>
    private static CarrierInputHooks CarrierInputCaller()
    {
        return new()
        {
            SelectCursor = _ => { }, Highlight = _ => { }, Multiple = () => 0, Assertion = _ => { },
            EarlyLocal = () => { }, EarlyRemote = _ => { }, Marker = (_, _) => { }, RefreshCursor = () => { }, ShowSacrifice = _ => { },
        };
    }

    /// <summary>조립이 현재 Pool/난수/Kernel과 장기 세계 크기를 보존하고 중복·다른 owner·반납 뒤 호출을 거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierInputPreparationPreservesWorldAndLifetime()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); var session = scene.Session; Assert.False(session.HasCarrierInputWorld); Assert.Throws<InvalidOperationException>(() => session.WorldCarrierInput);
        IReadOnlyList<RiftTypeDefinition> definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        var owner = PrepareCarrierInput(scene, definitions);
        IReadOnlyList<CarrierInputType> audio = CarrierInputAudio.Build(definitions, scene.Types.Count, _ => 0u);
        byte[] players = session.PlayerRecords.ToArray(); uint random = session.Game.State(), free = session.Pool.FreeCount; int size = session.Kernel.Size();
        Assert.Throws<ArgumentException>(() => session.BuildCarrierInputWorldDevices(CarrierInputCaller(), audio, _ => 0u, _ => { }, new(scene.Surface.Storage, session.Game, scene.Surface.WallSeconds)));
        session.BuildCarrierInputWorldDevices(CarrierInputCaller(), audio, _ => 0u, _ => { }, owner);
        Assert.True(session.HasCarrierInputWorld); Assert.NotNull(session.WorldCarrierInput); Assert.Equal(session.PriestWorld.Movement.Priest, session.WorldCarrierInputState.PriestType);
        Assert.Equal(players, session.PlayerRecords); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(size, session.Kernel.Size());
        Assert.Throws<InvalidOperationException>(() => session.BuildCarrierInputWorldDevices(CarrierInputCaller(), audio, _ => 0u, _ => { }, owner));
        session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.WorldCarrierInput); Assert.Throws<ObjectDisposedException>(() => session.HasCarrierInputWorld);
    }

    /// <summary>상태의 사제·골렘 번호가 현재 실제 표와 같다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierInputStateMatchesCurrentPriestAndGolem()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); var session = scene.Session;
        IReadOnlyList<RiftTypeDefinition> definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        var owner = PrepareCarrierInput(scene, definitions);
        IReadOnlyList<CarrierInputType> audio = CarrierInputAudio.Build(definitions, scene.Types.Count, _ => 0u);
        session.BuildCarrierInputWorldDevices(CarrierInputCaller(), audio, _ => 0u, _ => { }, owner);
        int golem = Enumerable.Range(0, scene.Types.Count).First(index => string.Equals(scene.Types[index].Name, "sunWalker", StringComparison.OrdinalIgnoreCase));
        Assert.Equal((uint)golem, session.WorldCarrierInputState.GolemType);
    }

    /// <summary>실제 사제의 평가는 현재 월드를 읽고 커서 코드를 돌려준다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierInputEvaluateReadsCurrentWorld()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); var session = scene.Session;
        IReadOnlyList<RiftTypeDefinition> definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        var owner = PrepareCarrierInput(scene, definitions);
        IReadOnlyList<CarrierInputType> audio = CarrierInputAudio.Build(definitions, scene.Types.Count, _ => 0u);
        session.BuildCarrierInputWorldDevices(CarrierInputCaller(), audio, _ => 0u, _ => { }, owner);
        int priest = PlacePriest(session, scene.Types, 0, 9);
        RawPathPoint point = new(100, 111);
        RawPathPoint invalid = new(100, 111);
        Assert.Throws<ArgumentOutOfRangeException>(() => session.WorldCarrierInput.Evaluate(new Sid(0), ref invalid));
        uint cursor = session.WorldCarrierInput.Evaluate(new Sid(unchecked((ushort)priest)), ref point);
        Assert.True(float.IsFinite(point.X) && float.IsFinite(point.Y) && cursor <= 0xffu);
    }
}
