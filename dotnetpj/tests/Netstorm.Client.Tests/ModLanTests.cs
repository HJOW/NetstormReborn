// LAN 전투의 모드 구성·입장 합의·전투 수명을 공통 적합성 자료와 실제 로컬 TCP로 검사한다.
using System.Net;
using System.Net.Sockets;
using Netstorm.Client.Host.Modding;
using Netstorm.Net;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ModLanTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>공통 <c>shared/modding/lan-v1</c> 자료와 DN 구현을 견준다.</summary>
/// <remarks>2026-12-25 MOD-5b1~5b3(2.457)에서 추가했다. 전투의 거부 로그를 쓰므로 로그 시험과 겹쳐 돌지 않게 한다.</remarks>
[Collection("ErrorLogSerial")]
public sealed class ModLanTests
{
    /// <summary>시험 전투의 식별자와 난수 초깃값이다. 공통 입장 자료와 같다.</summary>
    private const uint BattleId = 42, Seed = 12345;

    /// <summary>LAN 적합성 자료를 읽는다.</summary>
    private static ModJson Vectors(string name) => ModJson.Parse(ModTestSupport.Read("shared/modding/lan-v1/conformance/" + name)) ?? throw new InvalidDataException(name);
    /// <summary>구성 자료의 한 경우에서 만든 구성이다.</summary>
    private static ModLanConfig Config(ModJson entry)
    {
        var mods = new List<(string, string, string)>();
        // 정규화 원문의 manifest에서 신원을 읽는다.
        foreach (ModJson package in entry["normalizedPackages"].Items)
        {
            ModJson manifest = ModJson.Parse(package.AsString())!["manifest"];
            mods.Add((manifest["id"].AsString(), manifest["version"].AsString(), package.AsString()));
        }
        return ModLanConfig.Make(mods, ModTestSupport.Trusted.Api, ModTestSupport.Trusted.Math);
    }
    /// <summary>이름으로 구성 자료를 고른다.</summary>
    private static ModJson Case(string name) => Vectors("config-vectors.json")["cases"].Items.Single(entry => entry["name"].AsString() == name);
    /// <summary>작은 모드를 켠 고정 자료다.</summary>
    /// <param name="version">모드 버전이다.</param>
    private static ModLanSnapshot Snapshot(string version = "1.0.0")
    {
        ModPackageResult package = ModTestSupport.Validator.Validate(ModTestSupport.Package().Set("manifest", ModTestSupport.Package()["manifest"].Set("version", version)).Dump());
        Assert.True(package.Succeeded, package.Code);
        return ModLanSnapshot.Freeze([package], ModTestSupport.Trusted);
    }
    /// <summary>한쪽이 보낼 바이트를 상대가 원하는 만큼씩 넘긴다.</summary>
    /// <returns>실제로 보낸 바이트다.</returns>
    private static byte[] Pass(ModLanAdmission from, ModLanAdmission to)
    {
        byte[] bytes = from.Outgoing.ToArray();
        // 받는 쪽이 원하는 만큼만 나눈다.
        for (int at = 0; at < bytes.Length;)
        {
            int count = Math.Min(to.Wanted, bytes.Length - at);
            Assert.True(count > 0);
            to.Received(bytes.AsSpan(at, count)); at += count;
        }
        from.Sent(bytes.Length);
        return bytes;
    }

    /// <summary>네 구성의 바이트·해시·신원이 공통 자료와 같고, 되읽어도 같다.</summary>
    [Fact]
    public void ConfigurationsMatchSharedVectors()
    {
        // 정렬이 뒤집힌 목록과 최대 8개도 포함한다.
        foreach (ModJson entry in Vectors("config-vectors.json")["cases"].Items)
        {
            ModLanConfig config = Config(entry);
            byte[] wire = config.Encode();
            Assert.Equal(entry["wireHex"].AsString(), Convert.ToHexStringLower(wire));
            Assert.Equal(entry["sha256"].AsString(), config.Sha256);
            Assert.Equal(entry["runtimeSha256"].AsString(), config.RuntimeSha256);
            Assert.Equal(entry["identities"].Items.Select(id => id["sha256"].AsString()), config.Packages.Select(package => package.Sha256));
            Assert.Equal("", ModLanConfig.Compare(config, ModLanConfig.Decode(wire)).Code);
        }
    }
    /// <summary>공통 자료의 잘못된 구성은 모두 거부한다.</summary>
    [Fact]
    public void InvalidConfigurationsAreRejected()
    {
        ModJson invalid = Vectors("config-vectors.json")["invalid"];
        Assert.NotEmpty(invalid.Items);
        // 순서 뒤집힘·중복·초과 등을 하나씩 넣는다.
        foreach (ModJson entry in invalid.Items) Assert.ThrowsAny<ArgumentException>(() => ModLanConfig.Decode(Convert.FromHexString(entry["wireHex"].AsString())));
        byte[] wire = Config(Case("unicode-observer")).Encode();
        // 어디서 잘려도 읽지 않는다.
        for (int length = 0; length < wire.Length; length++) Assert.ThrowsAny<ArgumentException>(() => ModLanConfig.Decode(wire.AsSpan(0, length)));
    }
    /// <summary>요청·수락·확인·내용 거부 프레임이 공통 자료의 바이트와 같다.</summary>
    [Fact]
    public void AdmissionFramesMatchSharedVectors()
    {
        ModJson cases = Vectors("admission-vectors.json")["cases"];
        var offer = new ModLanOffer(Config(Case("unicode-observer")), BattleId, Seed);
        var client = new ModLanAdmission(false, offer, new(true, false, false), 0);
        var host = new ModLanAdmission(true, offer, new(true, false, false), 0);
        Assert.Equal(cases["hello"].AsString(), Convert.ToHexStringLower(Pass(client, host)));
        Assert.Equal(cases["welcome"].AsString(), Convert.ToHexStringLower(Pass(host, client)));
        Assert.Equal(cases["confirm"].AsString(), Convert.ToHexStringLower(Pass(client, host)));
        Assert.True(client.Ready && host.Ready);
        Assert.Equal(Seed, client.Accepted.Seed);

        ModLanPackage package = offer.Config.Packages[0];
        ModLanConfig other = ModLanConfig.Make([(package.Id, package.Version, "다른 원문")], ModTestSupport.Trusted.Api, ModTestSupport.Trusted.Math);
        client = new(false, new(other, BattleId, Seed), new(true, false, false), 0);
        host = new(true, offer, new(true, false, false), 0);
        Pass(client, host);
        Assert.Equal(cases["contentReject"].AsString(), Convert.ToHexStringLower(Pass(host, client)));
        Assert.True(client.Failed && host.Failed);
        Assert.Equal("modContentMismatch:" + package.Id, client.Failure.ToString());
    }
    /// <summary>모드를 켠 주최자는 합의를 모르는 상대를 거부하고, 참가자는 자기 난수 0 대신 주최자 값을 받는다.</summary>
    [Fact]
    public void HostRequiresProtocolAndClientAdoptsHostSeed()
    {
        ModLanConfig config = Config(Case("unicode-observer"));
        var host = new ModLanAdmission(true, new(config, BattleId, Seed), new(true, false, false), 0);
        host.Received([1, 2]);
        host.Sent(host.Outgoing.Length);
        Assert.Equal("modProtocolRequired", host.Failure.Code);

        host = new(true, new(config, BattleId, Seed), new(true, false, false), 0);
        var client = new ModLanAdmission(false, new(config, BattleId, 0), new(true, false, false), 0);
        Pass(client, host); Pass(host, client); Pass(client, host);
        Assert.Equal(Seed, client.Accepted.Seed);

        host = new(true, new(config, BattleId, Seed), new(true, false, false), 0);
        client = new(false, new(config, BattleId, 0), new(true, true, false), 0);
        Pass(client, host); Pass(host, client);
        Assert.Equal("modSeedMismatch", client.Failure.Code);
    }

    /// <summary>비어 있는 로컬 TCP 포트를 얻는다.</summary>
    private static uint FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        uint port = (uint)((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
    /// <summary>조건이 될 때까지 양쪽을 돌린다.</summary>
    private static void Drive(Func<bool> done, params LanBattleLobby[] lobbies)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        // 실제 로컬 TCP라 잠깐씩 쉬며 돌린다.
        while (!done())
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), string.Join(" / ", lobbies.Select(lobby => lobby.Error)));
            // 대기실 객체를 모두 한 번씩 폴링해 통신을 진행한다.
            foreach (LanBattleLobby lobby in lobbies) lobby.Poll();
            Thread.Sleep(2);
        }
    }
    /// <summary>같은 모드의 두 대기실은 명단까지 합의하고 시작 정보에 고정 구성을 담는다. 버전이 다르면 참가자에게 원인이 보인다.</summary>
    [Fact]
    public void LobbiesAgreeOrReportTheDifference()
    {
        uint port = FreePort();
        // 지정한 모드 구성으로 LAN 전투 대기실을 만든다.
        LanBattleLobby Create(ModLanSnapshot mods) => new(() => Environment.TickCount64 / 1000.0, () => new byte[9 * 180], mods.Config);
        using var host = Create(Snapshot());
        host.Host(11, "Alpha"u8, port, 6799, BattleId);
        using (var other = Create(Snapshot("1.0.1")))
        {
            other.Join(22, "Beta"u8, "127.0.0.1", port, 6800);
            Drive(() => other.Error.Length != 0, host, other);
            Assert.Equal("modVersionMismatch:test.mod", other.Error);
            Assert.Single(host.Participants);
        }
        using var client = Create(Snapshot());
        client.Join(33, "Gamma"u8, "127.0.0.1", port, 6801);
        Drive(() => client.Participants.Count == 2 && host.Participants.Count == 2, host, client);
        Assert.Equal("", client.Error);
    }

    /// <summary>주최자의 난수가 정해질 때까지 접속을 미루고, 거부는 접속한 쪽에만 한 번 알린다.</summary>
    [Fact]
    public void BattlePolicyWaitsForSeedAndReportsRefusalOnce()
    {
        ModLanSnapshot mods = Snapshot();
        using var host = new ModLanBattle(mods, BattleId, true);
        ModLanAdmissionPolicy policy = host.Policy()!;
        Assert.Null(policy.Offer(true));
        host.FreezeHostSeed(0);
        Assert.Equal(0u, policy.Offer(true)!.Seed);
        Assert.True(host.Ready);
        Assert.Throws<InvalidOperationException>(() => host.FreezeHostSeed(1));
        policy.Rejected!(true, new("modListMismatch", "x"));
        Assert.Null(host.TakeFailure());

        using var client = new ModLanBattle(mods, BattleId, false);
        policy = client.Policy()!;
        Assert.Null(policy.Offer(true));
        Assert.Equal(0u, policy.Offer(false)!.Seed);
        Assert.False(client.Ready);
        policy.Accepted!(false, new(mods.Config, BattleId, Seed));
        Assert.True(client.Ready && client.Seed == Seed && policy.Rules(false).VerifySeed);
        policy.Rejected!(false, new("modSeedMismatch", ""));
        Assert.False(client.Ready);
        Assert.Equal("modSeedMismatch", client.TakeFailure());
        Assert.Null(client.TakeFailure());
        Assert.Null(new ModLanBattle(ModLanSnapshot.Empty, BattleId, true).Policy());
    }
    /// <summary>오류로 꺼진 모드는 시작 목록에서만 빠지고 입장 선언은 그대로다. 복구는 상대와 다시 합의해야 시작한다.</summary>
    [Fact]
    public void FaultKeepsDeclarationAndRecoveryNeedsPeer()
    {
        ModLanSnapshot mods = Snapshot();
        using var battle = new ModLanBattle(mods, BattleId, true, Seed, recovery: true);
        Assert.False(battle.Ready);
        battle.Policy()!.Accepted!(true, new(mods.Config, BattleId, Seed));
        Assert.True(battle.Ready);
        int changed = 0;
        battle.FaultChanged = () => changed++;
        battle.MarkFault("test.mod", "다른 원문");
        Assert.Single(battle.SessionPackages());
        battle.MarkFault("test.mod", mods.Packages[0].Normalized);
        battle.MarkFault("test.mod", mods.Packages[0].Normalized);
        Assert.Empty(battle.SessionPackages());
        Assert.Equal(1, changed);
        Assert.Equal(mods.Config.Sha256, battle.Policy()!.Offer(true)!.Config.Sha256);
        Assert.Throws<ArgumentException>(() => new ModLanBattle(mods, BattleId, true, null, recovery: true));
        Assert.Equal("[The MOD version does not match.] (test.mod)", ModLanErrorText.Describe("modVersionMismatch:test.mod", text => "[" + text + "]"));
        Assert.Equal("a: b", ModLanErrorText.Describe("a: b", text => "[" + text + "]"));
    }
}
