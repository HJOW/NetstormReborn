// 모드 실행기와 검증기가 쓰는 신뢰 JavaScript 원문이다. 사용자 패키지의 내용으로 대신할 수 없다.
using System.Reflection;
using System.Text;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ModTrustedSources 형식이 있다.
namespace Netstorm.Client.Host.Modding;

/// <summary>
/// 배포 폴더 <c>modding/v0</c>에서 읽은 공개 API·고정 수학·패키지 검증기·Acorn 원문이다.
/// 바이트는 LAN 참가자 사이의 실행 자료 대조에도 쓰므로 읽은 그대로 보관한다.
/// </summary>
/// <param name="ApiBytes">공개 API(mod-api.js) 바이트다.</param><param name="MathBytes">고정 수학(mod-math.js) 바이트다.</param>
/// <param name="PackageBytes">패키지 규칙(mod-package.js) 바이트다.</param><param name="ParserBytes">Acorn(acorn.mjs) 바이트다.</param>
/// <remarks>2026-12-25 MOD-3(2.454)에서 추가했다. 파일은 cpppj와 같은 원천을 복사한 것이다.</remarks>
public sealed record ModTrustedSources(byte[] ApiBytes, byte[] MathBytes, byte[] PackageBytes, byte[] ParserBytes)
{
    /// <summary>공개 API 원문이다.</summary>
    public string Api { get; } = Encoding.UTF8.GetString(ApiBytes);
    /// <summary>고정 수학 원문이다.</summary>
    public string Math { get; } = Encoding.UTF8.GetString(MathBytes);
    /// <summary>패키지 규칙 원문이다.</summary>
    public string Package { get; } = Encoding.UTF8.GetString(PackageBytes);
    /// <summary>Acorn 분석기 원문이다.</summary>
    public string Parser { get; } = Encoding.UTF8.GetString(ParserBytes);

    /// <summary>QuickJS에 없는 TextEncoder를 채우는 원문이다. cpppj ModPrelude.h와 같다.</summary>
    public static string TextEncoder { get; } = Embedded("text-encoder.js");
    /// <summary>모드 전역을 최소로 줄이고 고정하는 원문이다. cpppj ModIsolation.h와 같다.</summary>
    public static string Isolation { get; } = Embedded("isolation.js");
    /// <summary>등록과 사건 호출을 공개 API에 잇는 진입 원문이다. cpppj ModRuntime.cpp의 연결부와 같다.</summary>
    public static string Bridge { get; } = Embedded("bridge.js");

    /// <summary>실행 파일 옆의 배포 자료를 읽는다.</summary>
    /// <param name="baseDirectory">실행 파일 폴더다. 생략하면 현재 프로그램의 폴더다.</param>
    /// <returns>읽은 원문이다.</returns>
    /// <exception cref="IOException">자료가 없거나 읽을 수 없다.</exception>
    public static ModTrustedSources Load(string? baseDirectory = null)
    {
        string directory = Path.Combine(baseDirectory ?? AppContext.BaseDirectory, "modding", "v0");
        return new ModTrustedSources(
            File.ReadAllBytes(Path.Combine(directory, "mod-api.js")),
            File.ReadAllBytes(Path.Combine(directory, "mod-math.js")),
            File.ReadAllBytes(Path.Combine(directory, "mod-package.js")),
            File.ReadAllBytes(Path.Combine(directory, "acorn.mjs")));
    }

    /// <summary>실행 파일에 넣은 신뢰 원문 하나를 읽는다.</summary>
    /// <param name="name">trusted 폴더의 파일 이름이다.</param>
    private static string Embedded(string name)
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("modding." + name) ?? throw new InvalidOperationException("내장 모드 원문이 없습니다: " + name);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd().Replace("\r\n", "\n");
    }
}
