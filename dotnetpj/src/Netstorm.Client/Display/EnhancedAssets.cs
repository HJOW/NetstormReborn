using System.Security.Cryptography;
using System.Text.Json;
using Netstorm.Assets.Enhanced;

namespace Netstorm.Client.Display; // 18차 향상된 에셋 묶음을 검사하고 읽는다.

/// <summary>
/// 검사를 통과한 향상 묶음(pack-2x) 하나다. 파일 하나라도 없거나 SHA-256이 다르면 묶음 전체를 쓰지 않는다.
/// 사용법: <c>EnhancedAssets.Load(폴더, 원천 읽기, out 이유)</c>. null이면 원본 그림을 그대로 쓰고 이유를 로그에 남긴다.
/// </summary>
/// <remarks>2026-12-25 DN-ENH-2에서 추가했다. 형식은 docs/enhanced-assets-design-20261222.md 3절이다.</remarks>
public sealed class EnhancedAssets
{
    /// <summary>묶음 폴더의 이름이다. 게임 데이터 폴더의 부모 아래에 있다.</summary>
    public static readonly string RelativeDirectory = Path.Combine("enhanced", "pack-2x");

    /// <summary>묶음 목록 파일 이름이다.</summary>
    private const string ManifestName = "manifest.json";

    /// <summary>셰이프 파일과 그 원천 경로다.</summary>
    private const string ShapesName = "shapes.nsep", ShapesSource = "d/_shapes.shp";

    /// <summary>검사를 마친 묶음의 내용으로 만든다.</summary>
    private EnhancedAssets(EnhancedShapes shapes) => Shapes = shapes;

    /// <summary>유닛·건물·지형·효과의 두 배 색 번호 그림이다.</summary>
    public EnhancedShapes Shapes { get; }

    /// <summary>게임 데이터 폴더 옆의 묶음 폴더 경로를 구한다.</summary>
    /// <param name="dataDirectory">현재 게임 데이터 폴더다.</param>
    public static string Directory(string dataDirectory)
    {
        string? parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(dataDirectory)));
        return Path.Combine(parent ?? dataDirectory, RelativeDirectory);
    }

    /// <summary>묶음을 읽고 모든 출력 파일의 SHA-256과 셰이프 원천을 확인한다.</summary>
    /// <param name="directory">묶음 폴더다.</param>
    /// <param name="source">게임 데이터 기준 경로의 원천 파일을 읽는다. 없으면 null이다.</param>
    /// <param name="reason">쓰지 못하는 이유다. 성공이면 빈 문자열이다.</param>
    /// <returns>쓸 수 있는 묶음이거나 null이다.</returns>
    public static EnhancedAssets? Load(string directory, Func<string, byte[]?> source, out string reason)
    {
        ArgumentNullException.ThrowIfNull(directory); ArgumentNullException.ThrowIfNull(source);
        reason = "";
        try
        {
            string manifestPath = Path.Combine(directory, ManifestName);
            if (!File.Exists(manifestPath)) { reason = "묶음 없음: " + manifestPath; return null; }
            PackManifest manifest = PackManifest.Parse(File.ReadAllBytes(manifestPath));
            if (manifest.FormatVersion != Nsep.FormatVersion || manifest.Scale != EnhancedLayer.Scale)
            { reason = $"지원하지 않는 묶음 형식 {manifest.FormatVersion}/배율 {manifest.Scale}"; return null; }
            byte[]? shapes = null;
            // 모든 출력 파일을 확인한다. 하나라도 다르면 섞어 쓰지 않는다.
            foreach (PackFile file in manifest.Outputs)
            {
                string path = Path.GetFullPath(Path.Combine(directory, file.Path));
                if (Path.IsPathRooted(file.Path) || !path.StartsWith(Path.GetFullPath(directory) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                { reason = "묶음 밖 경로: " + file.Path; return null; }
                if (!File.Exists(path)) { reason = "묶음 파일 없음: " + file.Path; return null; }
                byte[] bytes = File.ReadAllBytes(path);
                if (!string.Equals(Sha256(bytes), file.Sha256, StringComparison.OrdinalIgnoreCase)) { reason = "묶음 파일 손상: " + file.Path; return null; }
                if (file.Path == ShapesName) shapes = bytes;
            }
            PackFile? shapeSource = manifest.Sources.FirstOrDefault(file => file.Path == ShapesSource);
            if (shapes is null || shapeSource is null) { reason = "묶음에 셰이프가 없음"; return null; }
            byte[]? original = source(ShapesSource);
            if (original is null || !string.Equals(Sha256(original), shapeSource.Sha256, StringComparison.OrdinalIgnoreCase))
            { reason = "원천 셰이프가 묶음과 다름: " + ShapesSource; return null; }
            return new(new EnhancedShapes(shapes, shapeSource.Sha256.ToLowerInvariant()));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or JsonException or NotSupportedException or ArgumentException)
        {
            reason = "묶음 읽기 실패: " + error.Message;
            return null;
        }
    }

    /// <summary>소문자 16진 SHA-256이다.</summary>
    private static string Sha256(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
}
