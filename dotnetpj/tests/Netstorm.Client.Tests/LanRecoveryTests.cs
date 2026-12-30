// 저장한 LAN 전투의 내부 자료(NSLCAP01)와 !state.dat.lan 기록(NSLREC01)의 거래를 검사한다.
using System.Buffers.Binary;
using System.Security.Cryptography;
using Netstorm.Client.Host.Modding;
using Netstorm.Net;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 LanRecoveryTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj가 만든 적합성 자료와 실제 임시 폴더로 복구 기록을 검사한다.</summary>
/// <remarks>2026-12-25 DN 2.458(MOD-5b4)에서 추가했다.</remarks>
public sealed class LanRecoveryTests : IDisposable
{
    /// <summary>시험마다 새로 쓰는 폴더다.</summary>
    private readonly string _folder = Directory.CreateTempSubdirectory("netstorm-lan-recovery-").FullName;
    /// <summary>시험용 원본 저장 파일이다.</summary>
    private string Native => Path.Combine(_folder, "!state.dat");
    /// <summary>임시 폴더를 지운다.</summary>
    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>cpppj와 함께 쓰는 자료를 읽는다.</summary>
    private static IReadOnlyList<ModJson> Cases() => ModJson.Parse(ModTestSupport.Read("cpppj/tests/fixtures/lan-recovery-capsule-v1.json"))!["cases"].Items;
    /// <summary>한 경우의 입력에서 자료를 조립한다.</summary>
    private static LanRecoveryCapsule Build(ModJson entry)
    {
        ModJson config = ModJson.Parse(ModTestSupport.Read("shared/modding/lan-v1/conformance/config-vectors.json"))!["cases"].Items[(int)entry["configCase"].AsDouble()];
        ModPackageResult[] packages = [.. config["normalizedPackages"].Items.Select(text => ModTestSupport.Validator.Validate(text.AsString()))];
        Assert.All(packages, package => Assert.True(package.Succeeded, package.Code));
        return new(new LanBattleRoutes([.. entry["routes"].Items.Select(route => ((uint)route["subscriber"].AsDouble(), (uint)route["port"].AsDouble()))]),
            ModLanSnapshot.Freeze(packages, packages.Length == 0 ? null : ModTestSupport.Trusted), (uint)entry["battleId"].AsDouble(), (uint)entry["seed"].AsDouble(), [.. entry["faultedIds"].Items.Select(id => id.AsString())]);
    }
    /// <summary>시험용 신뢰 원문으로 읽는다.</summary>
    private static LanRecoveryCapsule Decode(byte[] bytes) => LanRecoveryCapsule.Decode(bytes, () => ModTestSupport.Trusted);
    /// <summary>본문을 바꾼 뒤 해시만 다시 맞춘다.</summary>
    private static byte[] Rehash(byte[] bytes, Action<byte[]> change)
    {
        byte[] copy = [.. bytes];
        change(copy);
        SHA256.HashData(copy.AsSpan(0, copy.Length - 32)).CopyTo(copy, copy.Length - 32);
        return copy;
    }
    /// <summary>기본 형식을 갖춘 976바이트 저장을 만든다.</summary>
    /// <param name="mark">세대를 구별할 바이트다.</param>
    private static byte[] Image(byte mark)
    {
        var bytes = new byte[976];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, 0xa004e);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(260), 1);
        // 여덟 참가자 행의 번호를 채운다.
        for (int owner = 1; owner <= 8; owner++) BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(272 + (owner - 1) * 86), (uint)owner);
        bytes[^1] = mark;
        return bytes;
    }
    /// <summary>저장 한 번을 흉내낸다.</summary>
    /// <returns>관문이 저장을 허용했는지다.</returns>
    private bool Save(LanRecoverySession session, byte mark, bool completed = true)
    {
        if (!session.BeforeOpen(Native)) return false;
        File.WriteAllBytes(Native, Image(mark));
        session.Finished(completed);
        return true;
    }

    /// <summary>네 경우의 바이트가 cpppj 자료와 같고, 되읽은 값도 같다. 모드가 없으면 신뢰 원문을 읽지 않는다.</summary>
    [Fact]
    public void CapsulesMatchSharedVectors()
    {
        // 유니코드 원문·뒤집힌 입력·최대 8개를 포함한다.
        foreach (ModJson entry in Cases())
        {
            byte[] bytes = Build(entry).Encode();
            Assert.Equal(entry["wireHex"].AsString(), Convert.ToHexStringLower(bytes));
            LanRecoveryCapsule read = LanRecoveryCapsule.Decode(bytes, () => entry["configCase"].AsDouble() == 0 ? throw new InvalidOperationException("신뢰 원문을 읽었음") : ModTestSupport.Trusted);
            Assert.Equal(bytes, read.Encode());
            Assert.Equal(entry["faultedIds"].Items.Select(id => id.AsString()), read.Faulted);
        }
    }
    /// <summary>잘린 자료·한 바이트 변조·해시까지 맞춘 잘못된 값은 모두 거부한다.</summary>
    [Fact]
    public void DamagedCapsulesAreRejected()
    {
        byte[] empty = Build(Cases()[0]).Encode();
        // 모든 길이에서 잘라 본다.
        for (int length = 0; length < empty.Length; length++) Assert.ThrowsAny<ArgumentException>(() => Decode(empty[..length]));
        // 모든 바이트를 하나씩 바꿔 본다.
        for (int at = 0; at < empty.Length; at++) { byte[] copy = [.. empty]; copy[at] ^= 1; Assert.ThrowsAny<ArgumentException>(() => Decode(copy)); }
        // 버전·전투 식별자 0·모드 표식·초깃값·경로 수·경로 순서·포트 0을 해시까지 맞춰 바꾼다.
        foreach (Action<byte[]> change in new Action<byte[]>[] { b => b[8] = 2, b => b.AsSpan(12, 4).Clear(), b => b[16] = 1, b => b[20] = 1, b => b[24] = 9, b => b[28] = 9, b => b.AsSpan(32, 4).Clear() })
            Assert.ThrowsAny<ArgumentException>(() => Decode(Rehash(empty, change)));
        LanRecoveryCapsule mods = Build(Cases()[1]);
        Assert.ThrowsAny<ArgumentException>(() => (mods with { BattleId = 0 }).Encode());
        Assert.ThrowsAny<ArgumentException>(() => (mods with { Faulted = ["missing.mod"] }).Encode());
        Assert.ThrowsAny<ArgumentException>(() => (Build(Cases()[0]) with { Seed = 1 }).Encode());
        // 구성에 없는 내용으로 모드 원문만 바꾼다.
        byte[] full = mods.Encode();
        int text = full.AsSpan().LastIndexOf("function"u8);
        Assert.True(text > 0);
        Assert.ThrowsAny<ArgumentException>(() => Decode(Rehash(full, b => b[text] = (byte)'F')));
    }
    /// <summary>일반 저장, 기록 없는 이전 저장, LAN 저장이 각각 알맞게 분류되고 LAN 자료가 그대로 돌아온다.</summary>
    [Fact]
    public void StoreClassifiesEachSave()
    {
        using var store = new LanRecoveryStore(Native);
        Assert.Equal(LanRecoveryReadKind.Absent, store.Read().Kind);
        File.WriteAllBytes(Native, Image(1));
        Assert.Equal(LanRecoveryReadKind.Legacy, store.Read().Kind);
        Assert.True(Save(store.NewSession(), 2));
        Assert.Equal(LanRecoveryReadKind.Ordinary, store.Read().Kind);
        // 모드 없는 LAN과 있는 LAN을 차례로 저장한다.
        foreach ((int index, LanRecoveryReadKind kind) in new[] { (0, LanRecoveryReadKind.LanEmpty), (1, LanRecoveryReadKind.LanMods) })
        {
            LanRecoveryCapsule capsule = Build(Cases()[index]);
            Assert.True(Save(store.NewSession(capsule.Payload), 3));
            LanRecoveryRead read = store.Read();
            Assert.Equal((kind, ""), (read.Kind, read.Error));
            Assert.Equal(Image(3), read.NativeImage);
            Assert.Equal(capsule.Encode(), read.Capsule);
        }
        Assert.Equal(["!state.dat", "!state.dat.lan"], Directory.GetFiles(_folder).Select(Path.GetFileName).Order());
    }
    /// <summary>중간에 멈춘 저장, 바뀐 원본, 교체 도중의 파일, 잠긴 파일은 쓰지 않는다.</summary>
    [Fact]
    public void InterruptedOrChangedSavesAreBlocked()
    {
        using var store = new LanRecoveryStore(Native);
        LanRecoverySession session = store.NewSession(Build(Cases()[0]).Payload);
        Assert.True(Save(session, 1, completed: false));
        Assert.Equal(LanRecoveryReadKind.Blocked, store.Read().Kind);
        Assert.NotEqual("", store.LastFailure);
        Assert.True(Save(session, 2));
        Assert.Equal((LanRecoveryReadKind.LanEmpty, ""), (store.Read().Kind, store.LastFailure));
        File.WriteAllBytes(Native, Image(9));
        Assert.Equal(LanRecoveryReadKind.Blocked, store.Read().Kind);
        File.WriteAllBytes(Native, Image(2));
        File.WriteAllBytes(Native + ".lan.prev", []);
        Assert.Equal(LanRecoveryReadKind.Blocked, store.Read().Kind);
        File.Delete(Native + ".lan.prev");
        Assert.Equal(LanRecoveryReadKind.LanEmpty, store.Read().Kind);
        using (new FileStream(Native + ".lan.lock", FileMode.Create, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Equal(LanRecoveryReadKind.Blocked, store.Read().Kind);
            Assert.False(Save(session, 3));
            Assert.Equal(-1, LanRecoveryStore.DeleteCheckpoint(Native, () => throw new InvalidOperationException("잠긴 저장을 지움")));
        }
        File.Delete(Native + ".lan.lock");
        File.Delete(Native);
        Assert.Equal(LanRecoveryReadKind.Blocked, store.Read().Kind);
    }
    /// <summary>끝낸 전투와 이전 전투의 늦은 저장은 파일을 건드리지 않고, 삭제하면 기록까지 없어진다.</summary>
    [Fact]
    public void RetiredSessionsCannotSave()
    {
        using var store = new LanRecoveryStore(Native);
        LanRecoverySession first = store.NewSession(), second = store.NewSession();
        Assert.False(Save(first, 1));
        Assert.True(Save(second, 2));
        second.Retire();
        Assert.Equal(0, LanRecoveryStore.DeleteCheckpoint(Native, () => { File.Delete(Native); return 0; }));
        Assert.Empty(Directory.GetFiles(_folder));
        Assert.False(Save(second, 3));
        LanRecoverySession third = store.NewSession();
        store.Dispose();
        Assert.False(Save(third, 4));
        Assert.Empty(Directory.GetFiles(_folder));
    }
    /// <summary>모드 오류는 원본 저장을 그대로 두고 기록에만 더한다. 준비가 안 됐거나 전투가 바뀌면 저장하지 않는다.</summary>
    [Fact]
    public void FaultsRefreshOnlyTheRecord()
    {
        using var store = new LanRecoveryStore(Native);
        LanRecoveryCapsule capsule = Build(Cases()[2]) with { Faulted = [] };
        bool ready = false;
        LanRecoverySession session = store.NewSession(() => ready ? capsule.Payload() : throw new InvalidOperationException("준비 전"));
        Assert.False(Save(session, 1));
        Assert.Empty(Directory.GetFiles(_folder));
        ready = true;
        Assert.False(session.Refresh());
        Assert.True(Save(session, 1));
        capsule = capsule with { Faulted = [capsule.Mods.Packages[0].Id] };
        Assert.True(session.Refresh());
        LanRecoveryRead read = store.Read();
        Assert.Equal((LanRecoveryReadKind.LanMods, ""), (read.Kind, read.Error));
        Assert.Equal(Image(1), read.NativeImage);
        Assert.Equal(capsule.Faulted, Decode(read.Capsule).Faulted);
        // 이미 적은 오류를 지우거나 다른 전투로 바꾸면 거절하고 앞의 기록을 남긴다.
        foreach (LanRecoveryCapsule other in new[] { capsule with { Faulted = [] }, capsule with { BattleId = capsule.BattleId + 1 } })
        {
            capsule = other;
            Assert.False(Save(session, 2));
            Assert.Equal(read.Capsule, store.Read().Capsule);
        }
    }
}
