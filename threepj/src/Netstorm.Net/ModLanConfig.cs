using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

// LAN 전투 입장에서 비교하는 활성 모드 구성의 고정 바이트 규칙이다. 소켓·파일·게임 상태는 갖지 않는다.
// 근거: cpppj src/platform/ModLanConfig.h·cpp, 공통 계약 shared/modding/lan-v1/contract.json 이다.
// 2026-12-25 DN 2.457(MOD-5b1)에서 추가했다.
namespace Netstorm.Net;

/// <summary>한 활성 모드의 신원이다. 소스 자체는 보내지 않는다.</summary>
/// <param name="Id">공통 소문자 ASCII id다.</param>
/// <param name="Version">세 정수의 정확한 버전이다.</param>
/// <param name="Sha256">정규화한 패키지 UTF-8 전체의 소문자 SHA-256이다.</param>
public sealed record ModLanPackage(string Id, string Version, string Sha256);

/// <summary>두 구성의 첫 차이다. 코드가 비었으면 같다.</summary>
/// <param name="Code">목록·버전·내용·실행 자료 불일치 코드다.</param>
/// <param name="Id">해당하는 첫 모드 id다. 실행 자료 불일치면 비어 있다.</param>
public readonly record struct ModLanMismatch(string Code, string Id)
{
    /// <summary>로그·화면에 쓰는 "코드:id" 문장이다.</summary>
    public override string ToString() => string.IsNullOrEmpty(Id) ? Code ?? "" : Code + ":" + Id;
}

/// <summary>전투를 시작할 때 고정하는 활성 모드 구성이다.</summary>
/// <remarks>
/// 사용법은 <see cref="Make"/>로 검증한 활성 패키지에서 만들고, <see cref="Encode"/>한 바이트를 입장 프레임에 싣고,
/// 받은 바이트는 <see cref="Decode"/>한 뒤 <see cref="Compare"/>로 견준다. 2026-12-25 DN 2.457에서 추가했다.
/// </remarks>
public sealed class ModLanConfig
{
    /// <summary>LAN 확장 버전이다. 모드 API 버전과 별개다.</summary>
    public const uint WireVersion = 1;

    /// <summary>구성 바이트의 상한이다. 분할 수신에서도 이보다 크게 할당하지 않는다.</summary>
    public const int MaxBytes = 4096;

    /// <summary>함께 켤 수 있는 모드 수다.</summary>
    public const int MaxPackages = 8;

    /// <summary>선언하는 모드 API 버전이다.</summary>
    public const string ApiVersion = "0.1.0";

    /// <summary>공통 고정 수학의 식별자다.</summary>
    public const string MathProfile = "stdlib-fdlibm-js-v0";

    /// <summary>각 참가자가 자기 입력만 내는 실행 의미의 식별자다.</summary>
    public const string Execution = "peer-local-input-v1";

    /// <summary>빈 목록의 실행 자료 해시(0 64개)다.</summary>
    private static readonly string EmptyRuntime = new('0', 64);

    /// <summary>활성 모드를 ASCII id 순서로 담는다. 중복은 없다.</summary>
    public IReadOnlyList<ModLanPackage> Packages { get; }

    /// <summary>신뢰 API·수학 원문의 해시다. 빈 목록이면 0 64개다.</summary>
    public string RuntimeSha256 { get; }

    /// <summary>구성 본문의 SHA-256이다.</summary>
    public string Sha256 { get; }

    /// <summary>검사가 끝난 값만 보관한다.</summary>
    private ModLanConfig(IReadOnlyList<ModLanPackage> packages, string runtime)
    {
        Packages = packages;
        RuntimeSha256 = runtime;
        Sha256 = Hash(Body(packages, runtime));
    }

    /// <summary>검증한 활성 패키지의 정규화 원문으로 구성을 만든다. 모드 코드는 실행하지 않는다.</summary>
    /// <param name="enabled">활성 모드의 id·버전·정규화 원문이다. 순서는 상관없다.</param>
    /// <param name="api">신뢰 API 원문이다. 목록이 비면 읽지 않는다.</param>
    /// <param name="math">신뢰 수학 원문이다. 목록이 비면 읽지 않는다.</param>
    public static ModLanConfig Make(IReadOnlyList<(string Id, string Version, string Normalized)> enabled, string api = "", string math = "")
    {
        ArgumentNullException.ThrowIfNull(enabled);
        if (enabled.Count > MaxPackages) throw new ArgumentException("Too many active LAN mods", nameof(enabled));
        ModLanPackage[] packages = [.. enabled.Select(mod => new ModLanPackage(mod.Id, mod.Version, Hash(Encoding.UTF8.GetBytes(mod.Normalized))))
            .OrderBy(mod => mod.Id, StringComparer.Ordinal)];
        string runtime = EmptyRuntime;
        if (packages.Length != 0)
        {
            if (string.IsNullOrEmpty(api) || string.IsNullOrEmpty(math)) throw new ArgumentException("Missing trusted Mod LAN assets", nameof(api));
            var material = new List<byte>();
            Text(material, "NetStorm MOD runtime 1");
            Text(material, api);
            Text(material, math);
            runtime = Hash([.. material]);
        }

        return new(packages, runtime);
    }

    /// <summary>본문 뒤에 해시 32바이트를 붙인 구성 바이트를 만든다.</summary>
    public byte[] Encode()
    {
        byte[] body = Body(Packages, RuntimeSha256);
        byte[] result = [.. body, .. SHA256.HashData(body)];
        if (result.Length > MaxBytes) throw new ArgumentException("Mod LAN configuration limit");
        return result;
    }

    /// <summary>길이·버전·정렬·해시를 모두 검사한 뒤 구성을 돌려준다. 하나라도 틀리면 <see cref="ArgumentException"/>이다.</summary>
    /// <param name="bytes">받은 구성 바이트다.</param>
    public static ModLanConfig Decode(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length > MaxBytes) throw new ArgumentException("Oversized Mod LAN configuration");
        int at = 0;
        if (!Take(bytes, ref at, 4).SequenceEqual("NSML"u8) || Number(bytes, ref at) != WireVersion || String(bytes, ref at, 16) != ApiVersion
            || String(bytes, ref at, 64) != MathProfile || String(bytes, ref at, 64) != Execution)
            throw new ArgumentException("Unsupported Mod LAN profile");
        string runtime = Convert.ToHexStringLower(Take(bytes, ref at, 32));
        uint count = Number(bytes, ref at);
        if (count > MaxPackages) throw new ArgumentException("Too many Mod LAN identities");
        var packages = new ModLanPackage[count];
        // 상한을 확인한 8개 이하의 선언만 읽는다.
        for (int index = 0; index < packages.Length; index++)
        {
            string id = String(bytes, ref at, 64);
            string version = String(bytes, ref at, 32);
            packages[index] = new(id, version, Convert.ToHexStringLower(Take(bytes, ref at, 32)));
        }

        ReadOnlySpan<byte> body = bytes[..at];
        ReadOnlySpan<byte> digest = Take(bytes, ref at, 32);
        if (at != bytes.Length || !SHA256.HashData(body).AsSpan().SequenceEqual(digest) || !Body(packages, runtime).AsSpan().SequenceEqual(body))
            throw new ArgumentException("Invalid Mod LAN configuration digest/order");
        return new(packages, runtime);
    }

    /// <summary>두 구성을 목록 → 버전 → 내용 → 실행 자료 순서로 견준다.</summary>
    /// <param name="expected">자기 구성이다.</param>
    /// <param name="actual">상대 구성이다.</param>
    public static ModLanMismatch Compare(ModLanConfig expected, ModLanConfig actual)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(actual);
        int count = Math.Max(expected.Packages.Count, actual.Packages.Count);
        // 목록 차이를 먼저 확정해 다른 id의 내용 차이로 잘못 알리지 않는다.
        for (int index = 0; index < count; index++)
        {
            if (index >= expected.Packages.Count) return new("modListMismatch", actual.Packages[index].Id);
            if (index >= actual.Packages.Count || expected.Packages[index].Id != actual.Packages[index].Id) return new("modListMismatch", expected.Packages[index].Id);
        }

        // 같은 id끼리 정확한 버전을 견준다.
        for (int index = 0; index < count; index++)
            if (expected.Packages[index].Version != actual.Packages[index].Version) return new("modVersionMismatch", expected.Packages[index].Id);
        // 버전이 같아도 원문이 한 바이트라도 다르면 거부한다.
        for (int index = 0; index < count; index++)
            if (expected.Packages[index].Sha256 != actual.Packages[index].Sha256) return new("modContentMismatch", expected.Packages[index].Id);
        return expected.RuntimeSha256 != actual.RuntimeSha256 ? new("modRuntimeMismatch", "") : new("", "");
    }

    /// <summary>해시를 뺀 정규 본문을 만든다. 신원·정렬·해시 표기가 틀리면 예외다.</summary>
    private static byte[] Body(IReadOnlyList<ModLanPackage> packages, string runtime)
    {
        if (packages.Count > MaxPackages || !HexHash(runtime) || (packages.Count == 0 && runtime != EmptyRuntime)) throw new ArgumentException("Invalid Mod LAN configuration");
        var bytes = new List<byte>();
        bytes.AddRange("NSML"u8);
        Number(bytes, WireVersion);
        Text(bytes, ApiVersion);
        Text(bytes, MathProfile);
        Text(bytes, Execution);
        bytes.AddRange(Convert.FromHexString(runtime));
        Number(bytes, (uint)packages.Count);
        string previous = "";
        // 정렬된 활성 모드만 같은 바이트 순서로 쓴다.
        foreach (ModLanPackage package in packages)
        {
            if (!ValidId(package.Id) || !ValidVersion(package.Version) || !HexHash(package.Sha256) || string.CompareOrdinal(previous, package.Id) >= 0)
                throw new ArgumentException("Invalid Mod LAN package identity/order");
            Text(bytes, package.Id);
            Text(bytes, package.Version);
            bytes.AddRange(Convert.FromHexString(package.Sha256));
            previous = package.Id;
        }

        return [.. bytes];
    }

    /// <summary>소문자 64자리 해시 표기인지 본다.</summary>
    private static bool HexHash(string text) => text.Length == 64 && text.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');

    /// <summary>공통 모드 id 문법인지 본다. 구분자(. -)는 이어지거나 끝에 올 수 없다.</summary>
    private static bool ValidId(string text)
    {
        if (text.Length is 0 or > 64 || text[0] is < 'a' or > 'z') return false;
        bool separator = false;
        // ASCII만 허용해 로케일에 따른 정렬 차이를 없앤다.
        foreach (char c in text)
        {
            bool letter = c is >= 'a' and <= 'z' or >= '0' and <= '9';
            if (!letter && (c is not ('.' or '-') || separator)) return false;
            separator = !letter;
        }

        return !separator;
    }

    /// <summary>앞에 0이 붙지 않은 십진수 세 부분인지 본다.</summary>
    private static bool ValidVersion(string text)
    {
        if (text.Length is 0 or > 32) return false;
        string[] parts = text.Split('.');
        return parts.Length == 3 && parts.All(part => part.Length != 0 && (part.Length == 1 || part[0] != '0') && part.All(c => c is >= '0' and <= '9'));
    }

    /// <summary>바이트의 소문자 SHA-256 표기다.</summary>
    private static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    /// <summary>작은 끝 정수 네 바이트를 잇는다.</summary>
    private static void Number(List<byte> bytes, uint value)
    {
        // 낮은 바이트부터 쓴다.
        for (int shift = 0; shift < 32; shift += 8) bytes.Add(unchecked((byte)(value >> shift)));
    }

    /// <summary>UTF-8 바이트 수를 앞에 붙인 문자열을 잇는다.</summary>
    private static void Text(List<byte> bytes, string value)
    {
        byte[] text = Encoding.UTF8.GetBytes(value);
        Number(bytes, (uint)text.Length);
        bytes.AddRange(text);
    }

    /// <summary>남은 범위 안에서만 바이트를 꺼낸다.</summary>
    private static ReadOnlySpan<byte> Take(ReadOnlySpan<byte> bytes, ref int at, int count)
    {
        if (count > bytes.Length - at) throw new ArgumentException("Truncated Mod LAN configuration");
        ReadOnlySpan<byte> result = bytes.Slice(at, count);
        at += count;
        return result;
    }

    /// <summary>작은 끝 정수를 꺼낸다.</summary>
    private static uint Number(ReadOnlySpan<byte> bytes, ref int at) => BinaryPrimitives.ReadUInt32LittleEndian(Take(bytes, ref at, 4));

    /// <summary>길이 상한을 확인한 뒤 문자열을 꺼낸다. ASCII 밖의 글자는 뒤의 신원 검사에서 거부된다.</summary>
    private static string String(ReadOnlySpan<byte> bytes, ref int at, int limit)
    {
        uint count = Number(bytes, ref at);
        if (count > limit) throw new ArgumentException("Oversized Mod LAN field");
        return Encoding.Latin1.GetString(Take(bytes, ref at, (int)count));
    }
}
