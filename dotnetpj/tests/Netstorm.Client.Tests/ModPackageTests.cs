// 실제 Acorn 구문 분석과 사용자 Mods 폴더 읽기를 검사한다. 사용자 코드는 실행하지 않는다.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using Microsoft.Win32.SafeHandles;
using Netstorm.Client.Host;
using Netstorm.Client.Host.Modding;
using static Netstorm.Client.Tests.ModTestSupport;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ModPackageTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj <c>ModPackageTests</c>·<c>ModFilesTests</c>와 같은 정상/거부 입력을 적용한다. 임시 폴더만 만들고 지운다.</summary>
/// <remarks>2026-12-25 MOD-3a(2.454)에서 추가했다.</remarks>
public sealed class ModPackageTests : IDisposable
{
    /// <summary>한글이 든 시험 전용 폴더다.</summary>
    private readonly string _base = Path.Combine(Path.GetTempPath(), "netstorm-mods-" + Path.GetRandomFileName(), "한글 사용자");
    /// <summary>시험이 만든 정션이다. 대상을 따라가지 않도록 다른 폴더보다 먼저 링크만 지운다.</summary>
    private readonly List<string> _links = [];
    /// <summary>시험이 만든 링크와 폴더만 지운다.</summary>
    public void Dispose()
    {
        // 재귀 삭제가 링크 대상으로 들어가지 않게 링크부터 없앤다.
        foreach (string link in _links) Directory.Delete(link, false);
        string scratch = Path.GetDirectoryName(_base)!;
        if (Directory.Exists(scratch)) Directory.Delete(scratch, true);
    }

    /// <summary>거절 코드를 확인하고 부분 결과가 남지 않았는지 본다.</summary>
    /// <param name="result">결과다.</param><param name="code">기대 코드다.</param>
    private static void Rejected(ModPackageResult result, string code)
    {
        Assert.False(result.Succeeded);
        Assert.True(result.Code == code, $"{result.Code}: {result.Message}, 기대 {code}");
        Assert.True(result.Package.IsNull && result.Normalized.Length == 0);
    }

    /// <summary>공통 예제가 webpj의 정규화 문자열과 바이트까지 같고 다시 검사해도 같다.</summary>
    [Fact]
    public void NormalizedTextMatchesWeb()
    {
        IReadOnlyList<ModJson> cases = ModJson.Parse(Read("cpppj/tests/fixtures/mod-package-normalization-web-20261129.json"))!["cases"].Items;
        Assert.NotEmpty(cases);
        // 자료가 가리키는 공통 패키지를 그대로 읽는다.
        foreach (ModJson item in cases)
        {
            string source = Read(item["path"].AsString());
            ModPackageResult result = Validator.Validate(source);
            Assert.True(result.Succeeded, result.Message);
            Assert.Equal(item["normalized"].AsString(), result.Normalized);
            Assert.Equal(ModJson.Parse(source)!.Dump(), result.Package.Dump());
            Assert.Equal(result.Normalized, Validator.Validate(Encoding.UTF8.GetBytes(result.Normalized)).Normalized);
        }
    }

    /// <summary>무한 반복과 예외가 든 모드도 실행하지 않고, 문자열·주석 속 import를 구문으로 오인하지 않는다.</summary>
    [Fact]
    public void ParsesWithoutRunning()
    {
        var elapsed = Stopwatch.StartNew();
        Assert.True(Validator.Validate(Package("for (;;) {} throw new Error('must not execute'); export default () => { for (;;) {} };").Dump()).Succeeded);
        Assert.True(elapsed.Elapsed.TotalSeconds < 3);
        Assert.True(Validator.Validate(Package("// import('url'); async await import.meta\nconst text = `import('x')`; const regex = /await import/; export default ns => {}; ").Dump()).Succeeded);
        ModJson cycle = Package("import {value} from './sub/value.js'; export const base = 1; export default ns => value();");
        cycle["modules"].Set("sub/value.js", "import {base} from '../main.js'; export function value() { return base; }");
        Assert.True(Validator.Validate(cycle.Dump()).Succeeded);
    }

    /// <summary>동적·외부 import와 비동기 구문, 없는 모듈, 문법 오류를 공통 코드로 거절한다.</summary>
    /// <param name="source">main.js 원문이다.</param><param name="code">기대 코드다.</param>
    [Theory]
    [InlineData("export default ns => import('./main.js');", "permissionDenied")]
    [InlineData("export default ns => import.meta;", "permissionDenied")]
    [InlineData("export default async ns => {};", "permissionDenied")]
    [InlineData("await 1; export default ns => {};", "permissionDenied")]
    [InlineData("export default ns => { const f = async () => {}; };", "permissionDenied")]
    [InlineData("import value from 'std'; export default ns => {};", "permissionDenied")]
    [InlineData("import 'https://example.invalid/mod.js'; export default ns => {};", "permissionDenied")]
    [InlineData("export * from '../outside.js'; export default ns => {};", "permissionDenied")]
    [InlineData("export {default} from './main.js' with {type:'json'};", "permissionDenied")]
    [InlineData("import './absent.js'; export default ns => {};", "moduleNotFound")]
    [InlineData("export const value = 1;", "invalidPackage")]
    [InlineData("export default => ;", "invalidPackage")]
    public void RejectsForbiddenSyntax(string source, string code) => Rejected(Validator.Validate(Package(source).Dump()), code);

    /// <summary>중복 키·버전·알 수 없는 필드·선언 형식·쓰지 않는 모듈의 문법 오류를 거절한다.</summary>
    [Fact]
    public void RejectsInvalidDeclarations()
    {
        Rejected(Validator.Validate(Package().Dump().Replace("\"formatVersion\":1", "\"formatVersion\":1,\"formatVersion\":1")), "invalidPackage");
        Rejected(Validator.Validate(Package().Dump().Replace("\"id\":\"test.mod\"", "\"\\u0069d\":\"other.mod\",\"id\":\"test.mod\"")), "invalidPackage");
        Rejected(Validator.Validate(Package().Set("formatVersion", 2).Dump()), "unsupportedVersion");
        ModJson package = Package(); package["manifest"].Set("apiVersion", "0.2.0");
        Rejected(Validator.Validate(package.Dump()), "unsupportedVersion");
        Rejected(Validator.Validate(Package().Set("unknown", true).Dump()), "invalidPackage");
        // 선언 값 하나씩을 규칙 밖으로 바꾼다.
        foreach ((string field, string value) in new[] { ("id", "bad\nid"), ("version", "01.0.0"), ("name", "") })
        {
            package = Package(); package["manifest"].Set(field, value);
            Rejected(Validator.Validate(package.Dump()), "invalidPackage");
        }
        package = Package(); package["modules"].Set("unused.js", "export default => ;");
        Rejected(Validator.Validate(package.Dump()), "invalidPackage");
    }

    /// <summary>예약 이름·절대 경로·상위 경로와 대소문자만 다른 모듈을 거절한다.</summary>
    [Fact]
    public void RejectsUnsafeModuleNames()
    {
        // Windows와 URL에서 다르게 읽힐 수 있는 이름이다.
        foreach (string path in new[] { "CON.js", "aux/main.js", "com1.js", "../escape.js", "/absolute.js", "C:/drive.js", "sub\\main.js", "sub//main.js", "./main.js", "main.js?query", "main%2ejs" })
        {
            ModJson package = Package(); package["modules"].Set(path, "export const value = 1;");
            Rejected(Validator.Validate(package.Dump()), "permissionDenied");
        }
        ModJson folded = Package(); folded["modules"].Set("MAIN.js", "export const value = 1;");
        Rejected(Validator.Validate(folded.Dump()), "invalidPackage");
    }

    /// <summary>잘못된 UTF-8·짝 없는 서로게이트·크기와 개수 초과를 거절한다.</summary>
    [Fact]
    public void RejectsInvalidUtf8AndLimits()
    {
        // 긴 부호화, 잘린 바이트, 서로게이트, 범위 밖 값이다.
        foreach (byte[] bytes in new byte[][] { [0xc0, 0x80], [0xe3, 0x81], [0xed, 0xa0, 0x80], [0xf4, 0x90, 0x80, 0x80] }) Rejected(Validator.Validate(bytes), "invalidPackage");
        Rejected(Validator.Validate(Package().Dump().Replace("test.mod", "test\\ud800")), "invalidPackage");
        Rejected(Validator.Validate(Package().Dump().Replace("test.mod", "test\ud800")), "invalidPackage");
        Rejected(Validator.Validate(new string(' ', ModContract.MaxPackageBytes + 1)), "invalidPackage");
        Rejected(Validator.Validate(Package(new string(' ', ModContract.MaxModuleBytes + 1)).Dump()), "invalidPackage");
        ModJson package = Package();
        // main까지 33개가 되어 상한 32개를 넘는다.
        for (int index = 0; index < 32; index++) package["modules"].Set("extra" + index + ".js", "export const value = 1;");
        Rejected(Validator.Validate(package.Dump()), "invalidPackage");
    }

    /// <summary>검증하지 않았거나 검증 뒤 바꾼 패키지로는 실행기를 만들 수 없다.</summary>
    [Fact]
    public void RuntimeRequiresUnchangedValidation()
    {
        Assert.Throws<ArgumentException>(() => ModRuntime.FromPackage(ModPackageResult.Failure("invalidPackage", ""), 1, Trusted));
        ModPackageResult package = Validator.Validate(Package().Dump());
        package.Package.Set("unexpected", true);
        Assert.Throws<ArgumentException>(() => ModRuntime.FromPackage(package, 1, Trusted));
    }

    /// <summary>하위 모듈이 있는 파일 시험용 패키지다.</summary>
    private static ModJson FilePackage()
    {
        ModJson package = Package("import {value} from './sub/value.js'; export default ns => ns.log('info', value);");
        package["modules"].Set("sub/value.js", "export const value = '사제';");
        return package;
    }
    /// <summary>패키지를 폴더 형태로 쓴다.</summary>
    /// <param name="directory">모드 폴더다.</param><param name="package">내용이다.</param>
    private static void Prepare(string directory, ModJson package)
    {
        Write(Path.Combine(directory, "manifest.json"), package["manifest"].Dump());
        // 모듈마다 같은 상대 경로에 쓴다.
        foreach ((string name, ModJson source) in package["modules"].Members) Write(Path.Combine(directory, name), source.AsString());
    }
    /// <summary>폴더를 만들고 BOM 없는 UTF-8 파일을 쓴다.</summary>
    private static void Write(string path, string text) => WriteBytes(path, Encoding.UTF8.GetBytes(text));
    /// <summary>폴더를 만들고 바이트를 쓴다.</summary>
    private static void WriteBytes(string path, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, bytes);
    }
    /// <summary>시험 폴더 안의 사용자 루트에서 test.mod를 읽는다.</summary>
    /// <param name="name">시험마다 다른 사용자 루트 이름이다.</param><param name="id">모드 id다.</param>
    private ModPackageResult ReadMod(string name, string id = "test.mod") => ModFiles.ReadDirectory(new UserDataRoot(Path.Combine(_base, name)), id, Validator);
    /// <summary>시험 폴더 안의 모드 폴더 경로다.</summary>
    private string ModPath(string name, string id = "test.mod") => Path.Combine(_base, name, "Mods", id);

    /// <summary>폴더와 .nsmod.json이 같은 원문이 되고, 검증 뒤 파일을 바꿔도 검증한 사본만 실행한다.</summary>
    [Fact]
    public void DirectoryAndFileAreEquivalentAndSnapshotIsUsed()
    {
        ModJson package = FilePackage();
        Prepare(ModPath("equal"), package);
        string file = Path.Combine(_base, "가져올 모드.nsmod.json");
        Write(file, package.Dump());
        ModPackageResult directory = ReadMod("equal"), explicitFile = ModFiles.ReadPackageFile(file, Validator);
        Assert.True(directory.Succeeded, directory.Message);
        Assert.Equal(directory.Normalized, explicitFile.Normalized);
        Assert.Equal(package.Dump(), File.ReadAllText(file));
        Assert.False(Directory.Exists(Path.Combine(_base, "equal", "Saves")));
        Write(Path.Combine(ModPath("equal"), "main.js"), "throw new Error('changed after validation'); export default () => {};");
        using ModRuntime runtime = ModRuntime.FromPackage(directory, 1, Trusted);
        Assert.Equal(["사제"], Logs(Succeeded(runtime.Register())));
    }

    /// <summary>없는 폴더를 만들지 않고, 경로로 새는 id와 이름·대소문자·선언 불일치를 거절한다.</summary>
    [Fact]
    public void RejectsMissingAndMismatchedDirectories()
    {
        Rejected(ReadMod("missing"), "moduleNotFound");
        // 폴더 이름으로 쓸 수 없는 id다.
        foreach (string id in new[] { "../outside", "C:/drive", "TEST.mod", "con", "aux.mod", "test..mod", "test-", "" }) Rejected(ReadMod("missing", id), "permissionDenied");
        Assert.False(Directory.Exists(_base));
        Prepare(ModPath("id", "other.mod"), FilePackage());
        Rejected(ReadMod("id", "other.mod"), "invalidPackage");
        Prepare(ModPath("case", "Test.mod"), FilePackage());
        Rejected(ReadMod("case"), "moduleNotFound");
        Write(Path.Combine(ModPath("manifest"), "main.js"), "export default ns => {};");
        Rejected(ReadMod("manifest"), "moduleNotFound");
    }

    /// <summary>중복 키·잘못된 UTF-8·큰 파일·허용하지 않은 파일 이름을 숨기지 않는다.</summary>
    [Fact]
    public void RejectsInvalidDirectoryContents()
    {
        Prepare(ModPath("duplicate"), FilePackage());
        Write(Path.Combine(ModPath("duplicate"), "manifest.json"), FilePackage()["manifest"].Dump().Insert(1, "\"id\":\"other.mod\","));
        Rejected(ReadMod("duplicate"), "invalidPackage");
        Prepare(ModPath("utf8"), FilePackage());
        WriteBytes(Path.Combine(ModPath("utf8"), "main.js"), [0xed, 0xa0, 0x80]);
        Rejected(ReadMod("utf8"), "invalidPackage");
        Prepare(ModPath("large"), FilePackage());
        Write(Path.Combine(ModPath("large"), "main.js"), new string(' ', ModContract.MaxModuleBytes + 1));
        Rejected(ReadMod("large"), "invalidPackage");
        Prepare(ModPath("extra"), FilePackage());
        Write(Path.Combine(ModPath("extra"), "extra.bin"), "x");
        File.SetAttributes(Path.Combine(ModPath("extra"), "extra.bin"), FileAttributes.Hidden | FileAttributes.System);
        Rejected(ReadMod("extra"), "permissionDenied");
        Prepare(ModPath("upper"), FilePackage());
        Write(Path.Combine(ModPath("upper"), "OTHER.JS"), "export const a=1;");
        Rejected(ReadMod("upper"), "permissionDenied");
    }

    /// <summary>Mods·모드·하위 폴더를 실제 정션으로 바꾼 탈출을 모두 거절한다.</summary>
    [Fact]
    public void RejectsJunctions()
    {
        if (!OperatingSystem.IsWindows()) return;
        string outside = Path.Combine(_base, "outside");
        Prepare(Path.Combine(outside, "test.mod"), FilePackage());
        Junction(Path.Combine(_base, "mods", "Mods"), outside);
        Rejected(ReadMod("mods"), "permissionDenied");
        Junction(ModPath("package"), Path.Combine(outside, "test.mod"));
        Rejected(ReadMod("package"), "permissionDenied");
        Prepare(ModPath("nested"), FilePackage());
        Junction(Path.Combine(ModPath("nested"), "escape"), outside);
        Rejected(ReadMod("nested"), "permissionDenied");
        Assert.True(File.Exists(Path.Combine(outside, "test.mod", "main.js")));
    }

    /// <summary>다른 프로그램이 쓰는 중이면 읽지 않고, 끝난 뒤에는 잠금을 남기지 않는다.</summary>
    [Fact]
    public void WriterConflictIsRejectedAndHandlesAreReleased()
    {
        if (!OperatingSystem.IsWindows()) return;
        Prepare(ModPath("sharing"), FilePackage());
        string file = Path.Combine(ModPath("sharing"), "main.js");
        using (new FileStream(file, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete)) Rejected(ReadMod("sharing"), "permissionDenied");
        Assert.True(ReadMod("sharing").Succeeded);
        using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
        Directory.Move(ModPath("sharing"), ModPath("sharing", "moved.mod"));
    }

    /// <summary>관리자 권한 없이 정션을 만든다.</summary>
    /// <param name="link">새 링크 폴더다.</param><param name="target">가리킬 폴더다.</param>
    [SupportedOSPlatform("windows")]
    private void Junction(string link, string target)
    {
        Directory.CreateDirectory(link);
        _links.Add(link);
        byte[] substitute = Encoding.Unicode.GetBytes("\\??\\" + target), printable = Encoding.Unicode.GetBytes(target);
        byte[] buffer = new byte[16 + substitute.Length + 2 + printable.Length + 2];
        BitConverter.TryWriteBytes(buffer.AsSpan(0), 0xa0000003);
        BitConverter.TryWriteBytes(buffer.AsSpan(4), (ushort)(buffer.Length - 8));
        BitConverter.TryWriteBytes(buffer.AsSpan(10), (ushort)substitute.Length);
        BitConverter.TryWriteBytes(buffer.AsSpan(12), (ushort)(substitute.Length + 2));
        BitConverter.TryWriteBytes(buffer.AsSpan(14), (ushort)printable.Length);
        substitute.CopyTo(buffer, 16); printable.CopyTo(buffer, 16 + substitute.Length + 2);
        using SafeFileHandle handle = CreateFileW(link, 0x40000000, 0, 0, 3, 0x02200000, 0);
        Assert.False(handle.IsInvalid);
        Assert.True(DeviceIoControl(handle, 0x000900a4, buffer, buffer.Length, 0, 0, out _, 0));
    }
    /// <summary>링크 폴더 자체를 연다.</summary>
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, nint security, uint disposition, uint flags, nint template);
    /// <summary>재분석 지점 자료를 쓴다.</summary>
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(SafeFileHandle handle, uint code, byte[] input, int inputLength, nint output, int outputLength, out int returned, nint overlapped);
}
