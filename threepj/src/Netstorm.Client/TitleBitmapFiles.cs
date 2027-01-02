using System.Text;
using Netstorm.Assets;

// 타이틀 literal과 실제 VFS가 같은 상대 이름 작성기를 공유한다.
namespace Netstorm.Client;

/// <summary>cpppj/src/client/ClientTitleBitmaps.cpp 중 FormatTitleBitmapPath의 원문 고리 작성이다.</summary>
public static class TitleBitmapFiles
{
    /// <summary>540cec의 빈 문자열→540cf8의 d→파일을 같은 고리에서 한 번 작성한다. 설치 접두는 실제 VFS가 처리한다.</summary>
    public static string FormatPath(RawFileName names, string literal) => Encoding.Latin1.GetString(names.Format([new(-2, ReadOnlyMemory<byte>.Empty), new(-2, "d"u8.ToArray()), new(-3, Encoding.Latin1.GetBytes(literal))]).Span);
}
