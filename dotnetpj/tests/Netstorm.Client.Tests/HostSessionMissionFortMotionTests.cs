using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionMissionFortMotionTests 형식이 있다.
namespace Netstorm.Client.Tests;

// R6 SL-9 (d) 적재 Motion 본체의 운동 부모 연결을 검사하는 클래스다.
// 2026-12-08 1.936에서 추가했다.
// 근거: cpppj src/client/RawCampaignSession.cpp의 ConnectMotion 조립이다.
// 섬·기준점·프레임 묶음과 제품 효과 결선·한 번 조립 계약을 고정한다.
public sealed class HostSessionMissionFortMotionTests
{
    /// <summary>같은 실제 풀·게임의 표면·세션·장치를 운동 설치 전에 묶는다.</summary>
    private static (HostSession Session, ClientSurfaceGlobals Surface, IReadOnlyList<OriginalTypeRecord> Types, IReadOnlyList<RiftTypeDefinition> Definitions) BuildMotionScene()
    {
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        var random = new GameRandom(1);
        var game = new ClientGameplayGlobals();
        game.Authority.Server = true;
        var local = new ClientLocalStateGlobals(game, new AmbientSoundState());
        var kernel = new Kernel();
        var surface = new ClientSurfaceGlobals(game, new ClientClockGlobals(local), kernel, () => 0);
        var session = new HostSession(kernel, random, new CrtRandom(), sharedGameplay: surface.Gameplay, pool: surface.Storage.Pool);
        session.MissionPlayer.PlayerKnown = 1;
        session.MissionPlayer.BattleOwner = 1;
        IReadOnlyList<RiftTypeDefinition> definitions = MissionFortLoad.LoadTypeDefinitions(startup.Files);
        session.FillWorldFrames(definitions);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        byte[] shpRaw = startup.Files.ReadAllBytes("d/_shapes.shp");
        var shapes = TerrainDisplayShapes.Build(definitions, new ShapeDatabase(shpRaw));
        session.BuildTerrainPopDevices(table.Types, shapes, hash: surface.Storage.Hash, spots: surface.Storage.Spots);
        session.BuildFortObjectDevices(table.Types, session.WorldFrames);
        session.BuildIslandPostPopDevices(table.Types, session.WorldFrames);
        session.BuildPlayerWorldHooks();
        session.BuildTerrainBinding(table.Types, session.TerrainDiagnostics, new IslandRuntimeHooks
        {
            SetResidenceOwner = (_, _) => { },
            Assertion = _ => { },
        });
        session.BindSpReseed(() => 0x12345678u);
        session.Sp.BindTrackingOffset(new IntBox());
        session.BuildDaisRegularDevices(table.Types);
        session.BuildPriestWorldDevices();
        session.BindSquidPacketDevices(surface.Storage, SquidNames(session, table.Types), new());
        return (session, surface, table.Types, definitions);
    }

    /// <summary>같은 풀·TYPE의 실제 입력 이름 장치다. 언어는 0이며 치환은 그대로 둔다.</summary>
    private static RawSquidName SquidNames(HostSession session, IReadOnlyList<OriginalTypeRecord> types) =>
        new(session.Pool, types, new() { Language = () => 0, Substitute = text => text.ToArray() });

    /// <summary>같은 장치에서는 운동 부모가 연결되고 한 번 조립 계약을 지킨다.</summary>
    [Fact]
    public void BuildsFullChainWithProductEffects()
    {
        (HostSession session, _, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildMotionScene();
        HostMotionEffects effects = session.BuildMotionRootEffects(definitions);
        RawPathStart starter = session.BuildMissionFortMotionDevices(definitions, effects);
        Assert.Same(starter, session.PathStarter);
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortMotionDevices(definitions, effects));
    }

    /// <summary>섬 바인딩 없이 운동 부모는 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresDevices()
    {
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortMotionDevices([], new HostMotionEffects()));
    }

    /// <summary>적재 묶음의 Motion 몸체는 조립한 시작 본체를 확인한다.</summary>
    [Fact]
    public void LoadHooksMotionAssertsAssembledStarter()
    {
        (HostSession session, _, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildMotionScene();
        HostSessionLoadHooks hooks = session.BuildMissionFortLoadHooks();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => hooks.Motion!());
        Assert.Contains("Motion", error.Message);
        session.BuildMissionFortMotionDevices(definitions, session.BuildMotionRootEffects(definitions));
        hooks.Motion!();
    }
}
