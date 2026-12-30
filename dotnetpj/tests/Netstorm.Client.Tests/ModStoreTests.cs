// 모드 저장소의 설치·교체·되돌리기를 실제 파일로 확인한다. (2026-12-25 MOD-5a1)
using System.Text;
using Netstorm.Client.Host;
using Netstorm.Client.Host.Modding;
using static Netstorm.Client.Tests.ModTestSupport;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ModStoreTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj <c>ModStoreTests.cpp</c>의 경우를 한글 경로의 임시 폴더에서 돌린다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ModStoreTests : IDisposable
{
    /// <summary>시험마다 새로 만드는 폴더다.</summary>
    private readonly string _base = Path.Combine(Path.GetTempPath(), "netstorm-store-" + Path.GetRandomFileName());
    /// <summary>한글 이름의 사용자 루트다.</summary>
    private UserDataRoot User => new(Path.Combine(_base, "한글 사용자"));
    /// <summary>만든 폴더를 지운다.</summary>
    public void Dispose() { if (Directory.Exists(_base)) Directory.Delete(_base, true); }

    /// <summary>작은 정상 패키지의 원문이다.</summary>
    private static string Text(string id = "test.mod", string source = "export default ns => ns.log('info','old');", string version = "1.0.0")
    {
        ModJson package = Package(source);
        package["manifest"].Set("id", id).Set("version", version);
        return package.Dump();
    }
    /// <summary>읽기까지 마친 저장소다.</summary>
    private ModStore Open() { var store = new ModStore(User, Validator); store.Load(); return store; }
    /// <summary>목록 파일의 원문이다.</summary>
    private string Raw => File.ReadAllText(ModStore.StatePath(User));
    /// <summary>파일 문제로 거절되는지 확인한다.</summary>
    private static void Fails(Action action) => Assert.ThrowsAny<IOException>(action);

    /// <summary>설치는 코드를 실행하지 않고 꺼진 상태로 남으며, 다시 읽어도 같다.</summary>
    [Fact]
    public void InstallIsOffAndNeverRuns()
    {
        using var store = new ModStore(User, Validator);
        Fails(() => store.Install(Text()));
        store.Load();
        Assert.False(Directory.Exists(User.Root));
        store.Install(Text(source: "throw new Error('must not execute'); export default () => {};"));
        ModStoreEntry entry = Assert.Single(store.List());
        Assert.Equal((false, null), (entry.Enabled, entry.LastError));
        Assert.Empty(store.EnabledPackages());
        Assert.Equal(entry.Package.Normalized, ModFiles.ReadDirectory(User, "test.mod", Validator).Normalized);
        using ModStore again = Open();
        Assert.Equal(entry.Package.Normalized, Assert.Single(again.List()).Package.Normalized);
        Assert.Empty(Directory.EnumerateDirectories(User.Cache()));
        Assert.False(File.Exists(Path.Combine(User.Saves(), "mods.lock")));
    }

    /// <summary>목록 파일의 형식은 cpppj와 글자까지 같다. 두 게임이 같은 파일을 쓴다.</summary>
    [Fact]
    public void IndexFormatIsSharedWithCpp()
    {
        using ModStore store = Open();
        store.Install(Text());
        string package = store.List()[0].Package.Normalized;
        ModJson expected = ModJson.Object().Set("enabled", false).Set("lastError", new ModJson()).Set("package", package);
        Assert.Equal("{\"mods\":[" + expected.Dump() + "],\"version\":1}", Raw);
        Assert.NotEqual((byte)0xef, File.ReadAllBytes(ModStore.StatePath(User))[0]);
    }

    /// <summary>교체는 확인한 이전 원문이 있어야 하고, 바꾼 뒤에는 꺼진다.</summary>
    [Fact]
    public void ReplacementNeedsTheSameOldText()
    {
        using ModStore store = Open();
        store.Install(Text()); store.SetEnabled("test.mod", true);
        ModPackageResult old = Assert.Single(store.EnabledPackages());
        string raw = Raw, next = Text(source: "export default ns => ns.log('info','next');", version: "1.0.1");
        Fails(() => store.Install(next)); Fails(() => store.Install(next, "different"));
        Assert.Equal(raw, Raw);
        store.Install(next, old.Normalized);
        Assert.False(store.List()[0].Enabled);
        using ModRuntime runtime = ModRuntime.FromPackage(old, 1, Trusted); // 현재 미션이 쥔 이전 원문은 그대로 돈다.
        Assert.Equal(["old"], Logs(Succeeded(runtime.Register())));
    }

    /// <summary>오류는 그 원문이 아직 설치되어 있을 때만 저장하고, 켜면 지운다.</summary>
    [Fact]
    public void LateFaultCannotTouchAnotherVersion()
    {
        ModStore store = Open();
        store.Install(Text());
        string old = store.List()[0].Package.Normalized;
        store.Install(Text(version: "1.0.1"), old); store.SetEnabled("test.mod", true);
        string current = store.List()[0].Package.Normalized, raw = Raw;
        Assert.False(store.DisableIfPackage("test.mod", old, "late"));
        Assert.Equal(raw, Raw);
        Assert.True(store.DisableIfPackage("test.mod", current, string.Concat(Enumerable.Repeat("😀", 1100))));
        Assert.Equal((false, 2048), (store.List()[0].Enabled, store.List()[0].LastError!.Length));
        using (ModStore again = Open()) Assert.Equal(store.List()[0].LastError, again.List()[0].LastError);
        store.SetEnabled("test.mod", true); Assert.Null(store.List()[0].LastError);
        store.Remove("test.mod"); raw = Raw;
        Assert.False(store.DisableIfPackage("test.mod", current, "late"));
        store.Dispose();
        Assert.False(store.DisableIfPackage("test.mod", current, "late"));
        Fails(store.Load);
        Assert.Equal(raw, Raw);
    }

    /// <summary>다른 창이 바꾼 목록이나 잠근 저장소를 덮어쓰지 않는다.</summary>
    [Fact]
    public void OtherWindowsAreRespected()
    {
        using ModStore first = Open(), second = Open();
        first.Install(Text());
        string raw = Raw;
        Fails(() => second.Install(Text("other.mod")));
        Assert.Equal(raw, Raw);
        second.Load(); second.SetEnabled("test.mod", true); raw = Raw;
        Fails(() => first.Remove("test.mod"));
        Assert.Equal(raw, Raw);
        first.Load(); Assert.True(first.List()[0].Enabled);
        using (new FileStream(Path.Combine(User.Saves(), "mods.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None)) Fails(() => first.SetEnabled("test.mod", false));
        first.SetEnabled("test.mod", false);
    }

    /// <summary>목록을 바꾸지 못하면 파일과 메모리를 모두 이전으로 되돌린다.</summary>
    [Fact]
    public void LockedIndexRestoresEverything()
    {
        if (!OperatingSystem.IsWindows()) return;
        using ModStore store = Open();
        store.Install(Text()); store.SetEnabled("test.mod", true);
        string old = store.List()[0].Package.Normalized, raw = Raw, main = Path.Combine(ModStore.RootPath(User), "test.mod", "main.js"), source = File.ReadAllText(main);
        using (new FileStream(ModStore.StatePath(User), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            // 교체·삭제·끄기·전체 초기화가 모두 같은 상태를 남긴다.
            foreach (Action change in new Action[] { () => store.Install(Text(version: "1.0.1"), old), () => store.Remove("test.mod"), () => store.SetEnabled("test.mod", false), () => ModStore.ResetAll(User) })
            {
                Fails(change);
                Assert.Equal((raw, source, true), (Raw, File.ReadAllText(main), store.List()[0].Enabled));
            }
        }
        using ModStore again = Open();
        Assert.Equal(old, again.List()[0].Package.Normalized);
    }

    /// <summary>손상된 목록과 사용자가 고친 모드 파일은 읽지 않고, 이전 목록을 유지한다.</summary>
    [Fact]
    public void DamagedFilesKeepTheOldList()
    {
        using ModStore store = Open();
        store.Install(Text());
        string raw = Raw, state = ModStore.StatePath(User), main = Path.Combine(ModStore.RootPath(User), "test.mod", "main.js");
        // 깨진 JSON과 정수가 아닌 버전이다.
        foreach (string bad in new[] { "{bad", "{\"version\":1.5,\"mods\":[]}" })
        {
            File.WriteAllText(state, bad);
            Fails(store.Load); Fails(() => store.SetEnabled("test.mod", true));
            Assert.Equal((bad, 1), (Raw, store.List().Count));
        }
        File.WriteAllText(state, raw); File.WriteAllText(main, "export default () => {}; ");
        Fails(store.Load); Fails(() => store.Remove("test.mod"));
        Assert.Equal(raw, Raw);
    }

    /// <summary>쓸 수 없는 id·대소문자만 다른 폴더·사용자가 만든 같은 이름의 폴더·아홉 번째 모드를 거절한다.</summary>
    [Fact]
    public void RejectsNamesAndLimit()
    {
        using ModStore store = Open();
        Fails(() => store.Install(Text("con")));
        if (OperatingSystem.IsWindows())
        {
            ModJson alias = Package();
            alias["manifest"].Set("id", "case.mod").Set("entry", "Dir/main.js");
            alias.Set("modules", ModJson.Object().Set("Dir/main.js", "export default () => {};").Set("dir/extra.js", "export const extra = 1;"));
            Fails(() => store.Install(alias.Dump()));
            Assert.False(Directory.Exists(Path.Combine(ModStore.RootPath(User), "case.mod")));
        }
        string keep = Path.Combine(ModStore.RootPath(User), "unknown.mod", "keep.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(keep)!); File.WriteAllText(keep, "preserve");
        Fails(() => store.Install(Text("unknown.mod")));
        Assert.Equal("preserve", File.ReadAllText(keep));
        for (int index = 7; index >= 0; index--) store.Install(Text($"m{index}.mod")); // 거꾸로 설치해도 목록은 id 순서다.
        Fails(() => store.Install(Text("ninth.mod")));
        Assert.Equal(Enumerable.Range(0, 8).Select(index => $"m{index}.mod"), store.List().Select(entry => entry.Package.Id));
    }

    /// <summary>전체 초기화는 손상된 목록도 지우고 맵·로그·설정은 남긴다.</summary>
    [Fact]
    public void ResetAllKeepsOtherFiles()
    {
        ModStore store = Open();
        store.Install(Text()); store.Dispose();
        File.WriteAllText(ModStore.StatePath(User), "broken");
        string[] kept = [Path.Combine(User.CustomMaps(), "keep.fort"), Path.Combine(User.Logs(), "keep.log"), User.OptionsFile()];
        foreach (string path in kept) { Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.WriteAllText(path, path, Encoding.UTF8); } // 서로 다른 내용이다.
        ModStore.ResetAll(User);
        Assert.False(Directory.Exists(Path.Combine(ModStore.RootPath(User), "test.mod")));
        Assert.All(kept, path => Assert.Equal(path, File.ReadAllText(path)));
        using ModStore again = Open();
        Assert.Empty(again.List());
    }

    /// <summary>관리자는 켜진 모드만 넘기고, 오류가 나면 끄고 다시 넘긴다. 손상된 목록이면 모드 없이 계속한다.</summary>
    [Fact]
    public void ManagerPassesOnlyEnabledMods()
    {
        using (ModStore store = Open()) { store.Install(Text()); store.Install(Text("off.mod")); store.SetEnabled("test.mod", true); }
        IReadOnlyList<ModPackageResult> passed = [];
        using (var manager = new ModManager(User, Trusted, (packages, _) => passed = packages))
        {
            manager.Initialize();
            ModPackageResult running = Assert.Single(passed);
            Assert.Equal("test.mod", running.Id);
            manager.Fault(running.Id, running.Normalized, "scriptError: 시험");
            Assert.Empty(passed);
            Assert.Equal("scriptError: 시험", manager.Store.List()[1].LastError);
        }
        File.WriteAllText(ModStore.StatePath(User), "{bad");
        using var damaged = new ModManager(User, Trusted, (packages, _) => passed = packages);
        damaged.Initialize();
        Assert.Empty(passed);
        Assert.NotEqual("", damaged.LastError);
    }
}
