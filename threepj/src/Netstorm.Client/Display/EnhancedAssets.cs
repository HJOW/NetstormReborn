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
    /// <summary>options.cfg의 사용 여부 키다. 0/1이며 없으면 0이다. elecpj와 같은 키다. 2026-12-25 DN-ENH-4</summary>
    public const string ConfigKey = "enhancedAssets";

    /// <summary>옵션 행의 영어 문구이자 6개 언어 번역 표의 키다. 2026-12-25 DN-ENH-4</summary>
    public const string OptionLabel = "Use Enhanced Assets";

    /// <summary>묶음 폴더의 이름이다. 게임 데이터 폴더의 부모 아래에 있다.</summary>
    public static readonly string RelativeDirectory = Path.Combine("enhanced", "pack-2x");

    /// <summary>묶음 목록 파일 이름이다.</summary>
    private const string ManifestName = "manifest.json";

    /// <summary>셰이프 파일과 그 원천 경로다.</summary>
    private const string ShapesName = "shapes.nsep", ShapesSource = "d/_shapes.shp";

    /// <summary>커서 파일이다.</summary>
    private const string CursorsName = "cursors.nsep";

    /// <summary>묶음 폴더다. GIF는 처음 쓸 때 읽는다.</summary>
    private readonly string _directory;

    /// <summary>묶음 목록이다.</summary>
    private readonly PackManifest _manifest;

    /// <summary>게임 데이터의 원천 파일을 읽는다.</summary>
    private readonly Func<string, byte[]?> _source;

    /// <summary>읽은 GIF 그림이다. 쓸 수 없는 그림은 null로 남긴다.</summary>
    private readonly Dictionary<string, EnhancedPicture?> _pictures = [];

    /// <summary>구름 그림의 2×2 색 번호다. 쓸 수 없으면 null로 남긴다.</summary>
    private readonly Dictionary<string, uint[]?> _cells = [];

    /// <summary>RT_CURSOR 번호별 두 배 커서다.</summary>
    private readonly Dictionary<int, EnhancedShape> _cursors = [];

    /// <summary>검사를 마친 묶음의 내용으로 만든다.</summary>
    private EnhancedAssets(string directory, PackManifest manifest, Func<string, byte[]?> source, EnhancedShapes shapes, byte[]? cursors)
    {
        _directory = directory; _manifest = manifest; _source = source; Shapes = shapes;
        if (cursors is null) return;
        // 커서는 18개뿐이므로 바로 푼다.
        foreach (NsepEntry entry in Nsep.Read(cursors).Entries)
        {
            var image = IndexRle.Decode(entry.Payload, entry.Width, entry.Height);
            _cursors[entry.Frame] = new(image.Width, image.Height, image.Indices, [.. image.Opaque.Select(opaque => opaque ? (byte)255 : (byte)0)]);
        }
    }

    /// <summary>유닛·건물·지형·효과의 두 배 색 번호 그림이다.</summary>
    public EnhancedShapes Shapes { get; }

    /// <summary>커서의 두 배 그림을 찾는다. 색 번호 0은 검정, 1은 흰색이다.</summary>
    /// <param name="resource">RT_CURSOR 번호다.</param>
    public EnhancedShape? Cursor(int resource) => _cursors.GetValueOrDefault(resource);

    /// <summary>GIF의 두 배 RGB 그림을 찾는다. 원본 GIF가 묶음을 만들 때와 다르면(모드가 바꾼 경우 등) null이다.</summary>
    /// <param name="path">게임 데이터 기준 경로다. 대소문자와 구분자는 상관없다.</param>
    public EnhancedPicture? Picture(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        string key = path.Replace('\\', '/').TrimStart('/').ToLowerInvariant();
        if (_pictures.TryGetValue(key, out EnhancedPicture? picture)) return picture;
        if (Entry(key) is { } entry && _source(entry.Palette) is { } palette)
        {
            try
            {
                var (width, height, rgba) = PngRgba.Read(File.ReadAllBytes(Path.Combine(_directory, entry.Output)));
                var colors = new GamePalette(palette);
                picture = new(width, height, System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(rgba).ToArray(),
                    // 게임 화면처럼 0번은 검정, 255번은 흰색으로 본다.
                    [.. Enumerable.Range(0, 256).Select(index => index == 0 ? default : index == 255 ? new PaletteColor(255, 255, 255) : colors.Color((byte)index))]);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException) { picture = null; }
        }
        _pictures.Add(key, picture);
        return picture;
    }

    /// <summary>
    /// 두 배 그림을 원본이 쓰는 색 번호로 되돌려 원본 칸마다 2×2 번호를 만든다. 구름은 미션마다 팔레트가 다르고 그 위에 그림자가 지므로 RGB 대신 색 번호가 필요하다.
    /// </summary>
    /// <param name="path">게임 데이터 기준 경로다.</param>
    /// <param name="count">원본 버퍼의 칸 수다. 다르면 null이다.</param>
    /// <returns>칸마다 왼쪽 위·오른쪽 위·왼쪽 아래·오른쪽 아래 번호를 하위 바이트부터 담은 배열이거나 null이다.</returns>
    public uint[]? Cells(string path, int count)
    {
        string key = path.Replace('\\', '/').TrimStart('/').ToLowerInvariant();
        if (_cells.TryGetValue(key, out uint[]? cells)) return cells;
        if (Picture(key) is { Palette: { } palette } picture && Entry(key) is { } entry && _source(entry.Source) is { } file)
        {
            IndexedImage original = GifImage.DecodeBackgroundGif(file);
            int width = original.Width;
            if (original.Indices.Length == count && picture.Width == width * EnhancedLayer.Scale && picture.Height == original.Height * EnhancedLayer.Scale)
            {
                byte[] used = [.. original.Indices.Distinct().Order()], indices = Dither(picture, palette, used);
                cells = new uint[count];
                // 원본 칸마다 네 칸을 한 값으로 묶는다.
                for (int i = 0; i < cells.Length; i++)
                {
                    int at = (i / width * picture.Width + i % width) * EnhancedLayer.Scale;
                    cells[i] = indices[at] | (uint)indices[at + 1] << 8 | (uint)indices[at + picture.Width] << 16 | (uint)indices[at + picture.Width + 1] << 24;
                }
            }
        }
        _cells.Add(key, cells);
        return cells;
    }

    /// <summary>
    /// RGB 그림을 정해진 색 번호만으로 나타낸다. 가까운 색 하나로 바꾸며 생긴 차이를 이웃 칸에 나눠(Floyd–Steinberg) 색 띠를 없앤다.
    /// 원본 구름도 같은 색 번호를 섞어 부드러운 명암을 낸다.
    /// </summary>
    /// <param name="picture">두 배 그림이다.</param>
    /// <param name="palette">그림의 팔레트다.</param>
    /// <param name="used">쓸 수 있는 색 번호다.</param>
    private static byte[] Dither(EnhancedPicture picture, PaletteColor[] palette, byte[] used)
    {
        int width = picture.Width, height = picture.Height; var result = new byte[width * height];
        // 현재 행과 다음 행에 남은 차이(16분의 1 단위, 채널 셋)다. 양 끝에 여유 한 칸을 둔다.
        int[] current = new int[(width + 2) * 3], next = new int[(width + 2) * 3];
        Span<int> wanted = stackalloc int[3];
        // 위에서 아래로 처리하며 차이는 오른쪽과 다음 행으로만 간다.
        for (int y = 0; y < height; y++)
        {
            // 한 행을 왼쪽부터 처리한다.
            for (int x = 0; x < width; x++)
            {
                uint color = picture.Colors[y * width + x]; int slot = (x + 1) * 3;
                // 원하는 색에 앞 칸들이 남긴 차이를 더한다.
                for (int channel = 0; channel < 3; channel++) wanted[channel] = (int)(color >> channel * 8 & 255) * 16 + current[slot + channel];
                int best = int.MaxValue; byte chosen = used[0];
                // 쓸 수 있는 번호 중 가장 가까운 색을 고른다.
                foreach (byte index in used)
                {
                    int distance = Square(wanted[0] - palette[index].Red * 16) + Square(wanted[1] - palette[index].Green * 16) + Square(wanted[2] - palette[index].Blue * 16);
                    if (distance < best) { best = distance; chosen = index; }
                }
                result[y * width + x] = chosen;
                // 남은 차이를 오른쪽 7, 왼쪽 아래 3, 아래 5, 오른쪽 아래 1의 비율로 넘긴다.
                for (int channel = 0; channel < 3; channel++)
                {
                    int error = wanted[channel] - (channel == 0 ? palette[chosen].Red : channel == 1 ? palette[chosen].Green : palette[chosen].Blue) * 16;
                    current[slot + 3 + channel] += error * 7 / 16; next[slot - 3 + channel] += error * 3 / 16;
                    next[slot + channel] += error * 5 / 16; next[slot + 3 + channel] += error / 16;
                }
            }
            (current, next) = (next, current); Array.Clear(next);
        }
        return result;
    }

    /// <summary>제곱이다.</summary>
    private static int Square(int value) => value * value;

    /// <summary>GIF 목록에서 경로를 찾고 현재 원본 파일이 묶음의 원천과 같은지 확인한다.</summary>
    private PackGif? Entry(string key)
    {
        PackGif? entry = _manifest.Gif.FirstOrDefault(gif => string.Equals(gif.Source, key, StringComparison.OrdinalIgnoreCase));
        PackFile? file = entry is null ? null : _manifest.Sources.FirstOrDefault(source => source.Path == entry.Source);
        return file is not null && _source(entry!.Source) is { } bytes && string.Equals(Sha256(bytes), file.Sha256, StringComparison.OrdinalIgnoreCase) ? entry : null;
    }

    /// <summary>게임 데이터 폴더 옆의 묶음 폴더 경로를 구한다.</summary>
    /// <param name="dataDirectory">현재 게임 데이터 폴더다.</param>
    public static string Directory(string dataDirectory)
    {
        string? parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(dataDirectory)));
        return Path.Combine(parent ?? dataDirectory, RelativeDirectory);
    }

    /// <summary>묶음 목록이 있는지만 본다. 옵션 행을 고를 수 있게 할지 정할 때 쓴다. 2026-12-25 DN-ENH-4</summary>
    /// <param name="directory">묶음 폴더다.</param>
    public static bool Exists(string directory) => File.Exists(Path.Combine(directory, ManifestName));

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
            byte[]? shapes = null, cursors = null;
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
                else if (file.Path == CursorsName) cursors = bytes;
            }
            PackFile? shapeSource = manifest.Sources.FirstOrDefault(file => file.Path == ShapesSource);
            if (shapes is null || shapeSource is null) { reason = "묶음에 셰이프가 없음"; return null; }
            byte[]? original = source(ShapesSource);
            if (original is null || !string.Equals(Sha256(original), shapeSource.Sha256, StringComparison.OrdinalIgnoreCase))
            { reason = "원천 셰이프가 묶음과 다름: " + ShapesSource; return null; }
            return new(directory, manifest, source, new EnhancedShapes(shapes, shapeSource.Sha256.ToLowerInvariant()), cursors);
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
