using Netstorm.Assets;

namespace Netstorm.Client.Host; // 원본 VFS와 배포 언어 도움말의 읽기 우선순위를 보존한다.

/// <summary>번들 언어의 공식 도움말만 외부 번들에서 보충한다. 2026-12-19 2.316에서 독일어·프랑스어·스페인어를 더했다.</summary>
public static class QuickHelpLocalizedFile
{
    /// <summary>실제 VFS 파일을 먼저 읽고 없을 때만 해당 언어의 공식 번들을 읽는다.</summary>
    /// <param name="files">현재 설치 자료의 실제 파일 시스템이다.</param>
    /// <param name="path">원본 설정이 요청한 논리 파일명이다.</param>
    /// <param name="bundleRoot">실행 파일과 같은 배포 루트다.</param>
    /// <returns>선택한 파일의 원본 바이트이며 번역이 없으면 영어 본문, 그것도 없으면 null이다.</returns>
    public static byte[]? Read(GameFileSystem files, string path, string bundleRoot)
    {
        ArgumentNullException.ThrowIfNull(files); ArgumentNullException.ThrowIfNull(path); ArgumentNullException.ThrowIfNull(bundleRoot);
        if (files.Exists(path)) return files.TryReadAllBytes(path); // 영어 대체보다 번들 번역을 먼저 쓴다.
        string name = GameFileSystem.NormalizePath(path);
        string? language = name switch { "d/help.korean" => "korean", "d/help.japanese" => "japanese", "d/help.german" => "german", "d/help.french" => "french", "d/help.spanish" => "spanish", _ => null };
        if (language is null) return files.TryReadAllBytes(path);
        string bundled = Path.Combine(bundleRoot, "lang", language, "d", "help." + language);
        return File.Exists(bundled) ? RetiredSiteText.Apply(name, File.ReadAllBytes(bundled)) : files.TryReadAllBytes(path);
    }
}
