using System.Buffers.Binary;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 전투 설치 없이 현재 기본 이름을 조회하는 결선 검사다.
// cpppj CampaignSession_BaseNameBeforeBattleUsesCurrentClientServices와 같은 언어/설정/80BYTE 사례를 DN 실제 세션에서 확인한다.
// 2026-12-07 DN-CP1456-1a용으로 추가했다.
namespace Netstorm.Client.Tests;

/// <summary>전투 AI·Factory 없이 현재 기본 이름이 현재 언어/설정을 쓰는지 검증한다.</summary>
public sealed class HostSessionObjectBaseNameTests
{
    /// <summary>같은 실제 Surface와 미션 공장/사제 공간을 수신 전에 구성한다.</summary>
    private static (HostSession Session, IReadOnlyList<OriginalTypeRecord> Types, ClientSurfaceGlobals Surface) SquidPacketScene()
    {
        var game = new ClientGameplayGlobals();
        game.Authority.Server = true;
        var local = new ClientLocalStateGlobals(game, new());
        var surface = new ClientSurfaceGlobals(game, new(local), new Kernel(), () => 0, null);
        var (session, types) = PriestScene(surface);
        session.BuildPriestWorldDevices();
        surface.Storage.BindDisplayDiagnostics(new(), (text, file, line) => throw new InvalidOperationException($"객체 패킷 진단:{text} {file}:{line:x}"));
        return (session, types, surface);
    }

    /// <summary>실자산과 시작 때 초기화한 SP·장기 목록을 같은 세션에 연결한다.</summary>
    private static (HostSession Session, IReadOnlyList<OriginalTypeRecord> Types) PriestScene(ClientSurfaceGlobals sharedSurface)
    {
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        var random = new GameRandom(1);
        var globals = new ClientSpGlobals(random, new UIntBox { Value = 1 }, new UIntBox(), () => 1760000000);
        globals.Store.Initialize();
        var session = new HostSession(sharedSurface.Kernel, random, new CrtRandom(), sharedSp: globals.Store,
            sharedGameplay: sharedSurface.Gameplay, pool: sharedSurface.Storage.Pool);
        RawMissionBattleOptions.Reset(OriginalEdition.Patch1078, session.BattleOptions);
        session.MissionPlayer.PlayerKnown = 1;
        session.MissionPlayer.BattleOwner = 1;
        IReadOnlyList<RiftTypeDefinition> definitions = MissionFortLoad.LoadTypeDefinitions(startup.Files);
        session.FillWorldFrames(definitions);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        var shapes = TerrainDisplayShapes.Build(definitions, new Netstorm.Assets.ShapeDatabase(startup.Files.ReadAllBytes("d/_shapes.shp")));
        IReadOnlyList<OriginalTypeRecord> types = table.Types;
        session.BuildTerrainPopDevices(types, shapes, hash: sharedSurface.Storage.Hash, spots: sharedSurface.Storage.Spots);
        session.BuildFortObjectDevices(types, session.WorldFrames);
        session.BuildWorldGraphDevices(types);
        return (session, types);
    }

    // Latin1 좁은 바이트 이름을 표시 문자열로 읽는다.
    private static string Text(byte[] bytes) => Encoding.Latin1.GetString(bytes);

    // 현재 실제 세션 풀에 TYPE만 적은 슬롯을 만든다. 할당 상태 비트는 보존한다.
    private static int AllocateType(HostSession session, byte type)
    {
        int sid = session.Pool.Allocate(SidAllocation.Client);
        session.Pool.AllocatedBytes(sid).Clear();
        session.Pool.AllocatedBytes(sid)[10] = type;
        return sid;
    }

    // 원문 설명의 첫 NUL 앞만 기대값에 쓴다.
    private static string Truncate(string description)
    {
        int nul = description.IndexOf('\0');
        return nul < 0 ? description : description[..nul];
    }

    /// <summary>이름 장치가 없으면 명시 실패한다.</summary>
    [Fact]
    public void UnboundFailsExplicitly()
    {
        var (session, _, _) = SquidPacketScene();
        try
        {
            int sid = AllocateType(session, 85);
            Assert.Throws<InvalidOperationException>(() => session.ObjectBaseName(sid));
        }
        finally
        {
            session.ReleasePlayerProcesses();
        }
    }

    /// <summary>전투 설치 전에도 현재 언어/설정을 매 호출 읽고 Factory 레벨을 요구하지 않는다.</summary>
    [Fact]
    public void CurrentServicesPerCallWithoutCombat()
    {
        var (session, types, surface) = SquidPacketScene();
        try
        {
            uint language = 1;
            string prefix = "first:";
            var names = new RawSquidName(session.Pool, types, new()
            {
                Language = () => language,
                Translate = text => Encoding.Latin1.GetBytes("translated:" + Text(text.ToArray())),
                Substitute = bytes => ExtendedText.EncodeDisplayText(prefix + Text(bytes.ToArray())),
                Level = _ => throw new InvalidOperationException("기본 이름은 Factory 레벨을 조회하지 않는다"),
            });
            session.BindSquidPacketDevices(surface.Storage, names, new());
            int sid = AllocateType(session, 108);
            // 언어1·접두 first: 그대로 사용한다.
            Assert.Equal(prefix + Truncate(types[108].Description), session.ObjectBaseName(sid));
            // 언어·접두·TYPE을 바꾸면 다음 호출에 바로 반영된다.
            language = 2; prefix = "current:";
            session.Pool.AllocatedBytes(sid)[10] = 85;
            Assert.Equal(prefix + "translated:" + Truncate(types[85].Description), session.ObjectBaseName(sid));
            // 치환 결과가 80바이트를 넘으면 명시 실패한다.
            prefix = new string('x', 80);
            Assert.Throws<ArgumentOutOfRangeException>(() => session.ObjectBaseName(sid));
        }
        finally
        {
            session.ReleasePlayerProcesses();
        }
    }

    /// <summary>TYPE 범위를 벗어나면 명시 실패한다.</summary>
    [Fact]
    public void OutOfRangeTypeFails()
    {
        var (session, types, surface) = SquidPacketScene();
        try
        {
            var names = new RawSquidName(session.Pool, types, new()
            {
                Language = () => 0,
                Substitute = bytes => bytes.ToArray(),
            });
            session.BindSquidPacketDevices(surface.Storage, names, new());
            int sid = AllocateType(session, 200);
            Assert.Throws<ArgumentOutOfRangeException>(() => session.ObjectBaseName(sid));
        }
        finally
        {
            session.ReleasePlayerProcesses();
        }
    }

    /// <summary>80바이트 설명 경계를 세션 수준에서도 지킨다.</summary>
    [Fact]
    public void EightyByteBoundaryHolds()
    {
        var (session, types, surface) = SquidPacketScene();
        // 실제 표 항목을 빌리되 원래 설명은 반드시 되돌린다.
        string original = types[85].Description;
        try
        {
            var names = new RawSquidName(session.Pool, types, new()
            {
                Language = () => 0,
                Substitute = bytes => bytes.ToArray(),
            });
            session.BindSquidPacketDevices(surface.Storage, names, new());
            int sid = session.Pool.Allocate(SidAllocation.Client);
            session.Pool.AllocatedBytes(sid).Clear();
            session.Pool.AllocatedBytes(sid)[10] = 85;
            types[85].Description = new string('x', 79) + "\0tail";
            Assert.Equal(79, session.ObjectBaseName(sid).Length);
            types[85].Description = new string('x', 80);
            Assert.Throws<ArgumentOutOfRangeException>(() => session.ObjectBaseName(sid));
        }
        finally
        {
            types[85].Description = original;
            session.ReleasePlayerProcesses();
        }
    }
}
