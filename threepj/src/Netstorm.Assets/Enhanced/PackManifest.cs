using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

// 게임 파일을 읽고 해석하는 네임스페이스다. 이 파일에는 PackTool, PackMethod, PackFile 등 형식이 있다.
namespace Netstorm.Assets.Enhanced;

/// <summary>묶음을 만든 도구 정보다.</summary>
/// <param name="Name">도구 이름.</param>
/// <param name="Version">도구 판.</param>
public sealed record PackTool(string Name, string Version);

/// <summary>묶음에 쓴 확대 방식 하나다.</summary>
/// <param name="Id">방식 식별자(예: copy, mmpx).</param>
/// <param name="Note">방식 설명.</param>
/// <param name="ToolSha256">외부 도구를 쓴 방식의 실행 파일 SHA-256(없으면 null).</param>
/// <param name="ModelSha256">외부 도구 모델의 SHA-256(없으면 null).</param>
public sealed record PackMethod(string Id, string Note, string? ToolSha256 = null, string? ModelSha256 = null);

/// <summary>파일 하나의 경로·SHA-256·크기다. 원천과 출력에 같이 쓴다.</summary>
/// <param name="Path">원천은 게임 데이터 기준, 출력은 묶음 폴더 기준 '/' 경로.</param>
/// <param name="Sha256">소문자 16진 SHA-256.</param>
/// <param name="Bytes">바이트 수.</param>
public sealed record PackFile(string Path, string Sha256, long Bytes);

/// <summary>향상 GIF 하나의 기록이다.</summary>
/// <param name="Source">게임 데이터 기준 원본 GIF 경로.</param>
/// <param name="Palette">색 번호를 RGB 로 바꿀 때 쓴 팔레트 경로.</param>
/// <param name="Output">묶음 기준 PNG 경로.</param>
/// <param name="Method">확대 방식 식별자.</param>
/// <param name="Width">출력 폭.</param>
/// <param name="Height">출력 높이.</param>
public sealed record PackGif(string Source, string Palette, string Output, string Method, int Width, int Height);

/// <summary>
/// 묶음의 manifest.json 이다. 시각이나 PC 이름을 적지 않아 같은 입력이면 같은 내용이 된다.
/// 사용법: <see cref="Serialize"/> 로 저장하고 <see cref="Parse"/> 로 읽는다. (2.385)
/// </summary>
public sealed record PackManifest(
    int FormatVersion, int Scale, PackTool Tool, IReadOnlyList<PackMethod> Methods,
    IReadOnlyList<PackFile> Sources, IReadOnlyList<PackFile> Outputs, IReadOnlyList<PackGif> Gif, IReadOnlyList<string> ManualFixes)
{
    /// <summary>JSON 직렬화 설정(카멜 표기·들여쓰기·한글 그대로)이다.</summary>
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>UTF-8(BOM 없음) JSON 바이트로 만든다.</summary>
    public byte[] Serialize() => JsonSerializer.SerializeToUtf8Bytes(this, Options);

    /// <summary>manifest.json 내용을 읽는다. 형식이 틀리면 예외를 던진다.</summary>
    public static PackManifest Parse(byte[] json) =>
        JsonSerializer.Deserialize<PackManifest>(json, Options) ?? throw new InvalidDataException("manifest 가 비었습니다.");
}
