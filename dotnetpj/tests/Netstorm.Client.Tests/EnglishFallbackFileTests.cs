using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Host;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 EnglishFallbackFileTests 형식이 있다.
namespace Netstorm.Tests;

/// <summary>번역 파일이 없을 때만 영어 파일로 대신하는 읽기·열거 규칙과 창 글자 변환을 검사한다.</summary>
/// <remarks>근거: cpppj BaseFile.cpp의 EnglishFallbackName. 2026-12-25 DN 2.451에서 추가했다.</remarks>
public sealed class EnglishFallbackFileTests : IDisposable
{
    /// <summary>시험마다 새로 만드는 게임 폴더다.</summary>
    private readonly string _root = Directory.CreateTempSubdirectory("netstorm-fallback-").FullName;

    /// <summary>영어 대본 둘과 한국어 대본 하나를 가진 폴더를 연다.</summary>
    private GameFileSystem Open()
    {
        string folder = Directory.CreateDirectory(Path.Combine(_root, "d")).FullName;
        File.WriteAllText(Path.Combine(folder, "guideone.english"), "one");
        File.WriteAllText(Path.Combine(folder, "guidetwo.english"), "two");
        File.WriteAllText(Path.Combine(folder, "menu.english"), "menu");
        File.WriteAllText(Path.Combine(folder, "menu.korean"), "메뉴");
        return new GameFileSystem(_root, []);
    }

    /// <summary>없는 번역은 영어를 읽고 있는 번역은 그대로 읽으며 정확한 존재 검사는 바뀌지 않는다.</summary>
    [Fact]
    public void ReadsEnglishOnlyWhenTheTranslationIsMissing()
    {
        GameFileSystem files = Open();
        // 지원하는 다섯 언어가 모두 같은 규칙을 쓴다.
        foreach (string language in new[] { "korean", "japanese", "german", "french", "SPANISH" })
            Assert.Equal("one", Encoding.UTF8.GetString(files.TryReadAllBytes("\\d\\guideone." + language)!));
        Assert.Equal("메뉴", Encoding.UTF8.GetString(files.TryReadAllBytes("d/menu.korean")!));
        Assert.False(files.Exists("d/guideone.korean"));
        Assert.Null(files.TryReadAllBytes("d/missing.korean"));
        Assert.Null(files.TryReadAllBytes("d/guideone.fort"));
    }

    /// <summary>번역이 하나도 없는 패턴만 영어 목록이 된다.</summary>
    [Fact]
    public void ListsEnglishOnlyWhenNoTranslationMatches()
    {
        GameFileSystem files = Open();
        Assert.Equal(["\\d\\guideone.english", "\\d\\guidetwo.english"], files.MatchFinder("\\d\\guide*.korean").Order());
        Assert.Equal(["d/guideone.english", "d/guidetwo.english"], files.MatchDisk("\\d\\guide*.korean").Order());
        Assert.Equal(["\\d\\menu.korean"], files.MatchFinder("\\d\\m*.korean"));
        Assert.Empty(files.MatchFinder("\\d\\guide*.fort"));
    }

    /// <summary>창이 받은 한글·일본어는 확정 문자 태그가 붙고, 단축키 글자는 수정키 비트를 유지한다.</summary>
    [Fact]
    public void WindowTextKeepsShortcutsAndTagsCommittedCharacters()
    {
        Assert.Equal(0x01000000u | '한', HostInputMapper.TextCode('한', false, false, false));
        Assert.Equal(0x01000000u | 'あ', HostInputMapper.TextCode('あ', true, false, false));
        Assert.Equal(HostInputMapper.CharCode('Q', true, false, false), HostInputMapper.TextCode('Q', true, false, false));
        Assert.Equal(13u, HostInputMapper.TextCode('\r', false, false, false));
        Assert.Equal(0xe9u, HostInputMapper.TextCode('é', false, false, false));
        Assert.Equal(0x80u, HostInputMapper.TextCode('€', false, false, false));
        Assert.Null(HostInputMapper.TextCode('\ud83d', false, false, false));
    }

    /// <summary>시험 폴더를 지운다.</summary>
    public void Dispose() => Directory.Delete(_root, true);
}
