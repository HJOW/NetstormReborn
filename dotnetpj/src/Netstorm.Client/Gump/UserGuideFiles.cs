using Netstorm.Assets;

namespace Netstorm.Client.Gump; // 캠페인 목록이 쓰는 사용자 파일 입구다.

/// <summary>
/// 사용자 맵 폴더(CustomMaps/D)의 사용자 제작 캠페인 안내(Guide*.언어)를 찾고 읽는다. 파일을 만들거나 복사하지 않는다.
/// <see cref="TellFileMenus.UserGuides"/>에 넣어 쓴다.
/// </summary>
/// <remarks>게임을 관리자 권한이 필요한 곳에 설치해도 캠페인을 더할 수 있게 2026-12-31 2.520에서 추가했다(CM-GUIDE-1). cpppj <c>client/UserGuideFiles</c>를 옮겼다.</remarks>
public sealed class UserGuideFiles
{
    /// <summary>목록이 기억하는 경로의 앞부분이다. 사용자 이름이 든 실제 경로 대신 써서 경로 길이 한도(256바이트)에 걸리지 않게 한다.</summary>
    public const string Prefix = "CustomMaps/D/";
    /// <summary>원본 설정 userSpec이 언어 앞까지 만드는 패턴이다.</summary>
    private const string GuidePattern = "d/guide*.";
    /// <summary>게임이 아는 언어 확장자다.</summary>
    private static readonly string[] Languages = ["english", "french", "german", "spanish", "japanese", "portuguese", "korean"];
    /// <summary>CustomMaps 폴더다.</summary>
    private readonly string _root;

    /// <summary>폴더를 정한다. 폴더가 없어도 되며 부를 때마다 다시 본다.</summary>
    /// <param name="customMaps">CustomMaps 폴더의 경로.</param>
    public UserGuideFiles(string customMaps)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customMaps);
        _root = customMaps;
    }

    /// <summary>이 폴더에서 온 경로인지 본다.</summary>
    public static bool Owns(string? path) => path is not null && path.StartsWith(Prefix, StringComparison.Ordinal);

    /// <summary>파일 이름이 guide로 시작하고 요청한 언어 확장자로 끝나는지 대소문자를 무시하고 본다.</summary>
    private static bool GuideName(string name, string language) => name.StartsWith("guide", StringComparison.OrdinalIgnoreCase)
        && name.EndsWith("." + language, StringComparison.OrdinalIgnoreCase) && name.IndexOfAny(['/', '\\', ':']) < 0;

    /// <summary><c>d/guide*.언어</c> 꼴의 패턴에 맞는 안내를 이름순으로 돌려준다. 공식 캠페인 등 다른 패턴에는 빈 목록이다.</summary>
    /// <param name="pattern">목록이 요청한 패턴.</param>
    /// <returns><see cref="Prefix"/>로 시작하는 경로다.</returns>
    public IReadOnlyList<string> Match(string pattern)
    {
        string text = pattern.Replace('\\', '/');
        if (text.StartsWith("./", StringComparison.Ordinal)) text = text[2..];
        if (text.StartsWith('/')) text = text[1..];
        if (!text.StartsWith(GuidePattern, StringComparison.OrdinalIgnoreCase)) return [];
        string language = text[GuidePattern.Length..].ToLowerInvariant();
        if (Array.IndexOf(Languages, language) < 0) return [];
        try
        {
            // Linux에서는 폴더 이름이 D이든 d이든 찾는다. OS의 열거 순서에 기대지 않고 이름순으로 놓는다.
            return GameDataLocator.FindDirectory(_root, "D") is not { } directory ? []
                : [.. Directory.EnumerateFiles(directory).Select(file => Path.GetFileName(file)).Where(name => GuideName(name, language)).Order(StringComparer.OrdinalIgnoreCase).Select(name => Prefix + name)];
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return []; } // 폴더를 읽을 수 없으면 게임 폴더의 목록만 보인다.
    }

    /// <summary><see cref="Match"/>가 준 경로를 읽는다. 그 언어 파일이 없으면 같은 이름의 영어 파일을 읽는다.</summary>
    /// <param name="path"><see cref="Prefix"/>로 시작하는 경로.</param>
    /// <returns>파일의 바이트다. 안내 이름이 아니거나 파일이 없으면 null이다.</returns>
    public byte[]? Read(string path)
    {
        if (!Owns(path)) return null;
        string name = path[Prefix.Length..]; int dot = name.LastIndexOf('.');
        if (dot < 0 || !GuideName(name, name[(dot + 1)..])) return null; // 안내 파일 이름만 받아 폴더 밖을 읽지 않는다.
        try
        {
            // 요청 언어 다음에 영어를 찾는다.
            foreach (string candidate in new[] { name, name[..dot] + ".english" })
                if (GameDataLocator.FindFile(_root, "D/" + candidate) is { } file) return File.ReadAllBytes(file);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return null; } // 다른 프로그램이 잡고 있는 파일 하나 때문에 목록 전체를 막지 않는다.
        return null;
    }
}
