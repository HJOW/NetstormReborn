// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 JapaneseFontFamily 형식이 있다.
namespace Netstorm.Client.Display;

/// <summary>
/// 일본어 화면에 쓰는 외부 윤곽선 글꼴(Noto Sans JP)의 이름·대표 글자·파일 검색이다.
/// 사용법: <see cref="FindFile"/>로 실행 파일 옆 fonts 디렉토리의 파일을 찾아 <see cref="FontStore.SetExtendedFace"/>에 넘긴다. 없으면 갈무리11을 쓴다.
/// 근거: cpppj/src/client/KoreanResources.cpp의 FindJapaneseFontFile. 2026-12-26 DN 2.475(DN-LANG-3)에서 추가했다.
/// </summary>
public static class JapaneseFontFamily
{
    /// <summary>글꼴 파일 안에 적힌 글꼴 이름이다. GDI 요청과 대표 글자 판정에 함께 쓴다.</summary>
    public const string Name = "Noto Sans JP";

    /// <summary>확장 글자의 고정 전진 폭을 정하는 대표 히라가나 'あ'다.</summary>
    public const uint RepresentativeCodePoint = 0x3042;

    /// <summary>실행 파일 옆 글꼴 디렉토리 이름이다.</summary>
    private const string Directory = "fonts";

    /// <summary>찾을 글꼴 파일의 이름 형식이다.</summary>
    private const string FilePattern = "NotoSansJP*.ttf";

    /// <summary>배포된 Noto Sans JP 파일의 전체 경로를 찾는다. 여러 개면 이름순 마지막 파일이다.</summary>
    /// <param name="baseDirectory">fonts 디렉토리를 가진 폴더다. 보통 실행 파일 폴더다.</param>
    /// <returns>파일이 없거나 폴더를 읽지 못하면 null이다.</returns>
    public static string? FindFile(string baseDirectory)
    {
        ArgumentNullException.ThrowIfNull(baseDirectory);
        string folder = Path.Combine(baseDirectory, Directory);
        try
        {
            return System.IO.Directory.Exists(folder)
                ? System.IO.Directory.EnumerateFiles(folder, FilePattern).Max(StringComparer.Ordinal)
                : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return null; }
    }
}
