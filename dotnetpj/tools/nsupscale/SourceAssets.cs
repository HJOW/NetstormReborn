using System.Security.Cryptography;
using Netstorm.Assets;

// 화면 확대 필터의 네임스페이스다. 이 파일에는 SourcePicture, SourceGif, SourceAssets 형식이 있다.
namespace Netstorm.Upscale;

/// <summary>원본 그림 하나(셰이프 프레임 또는 커서)와 배율 1 좌표다.</summary>
/// <param name="Block">셰이프 블록 번호(커서는 0).</param>
/// <param name="Frame">프레임 번호(커서는 RT_CURSOR 번호).</param>
/// <param name="XMin">기준점 대비 왼쪽 끝.</param>
/// <param name="YMin">기준점 대비 위쪽 끝.</param>
/// <param name="Image">색 번호 그림.</param>
public sealed record SourcePicture(ushort Block, ushort Frame, int XMin, int YMin, IndexedImage Image);

/// <summary>원본 GIF 하나와 색을 칠할 팔레트다.</summary>
/// <param name="Path">게임 데이터 기준 경로.</param>
/// <param name="PalettePath">팔레트 경로.</param>
/// <param name="Name">확장자를 뺀 파일 이름(소문자).</param>
/// <param name="Image">색 번호 그림.</param>
/// <param name="Palette">팔레트.</param>
public sealed record SourceGif(string Path, string PalettePath, string Name, IndexedImage Image, Palette Palette)
{
    /// <summary>팔레트를 입힌 RGBA 버퍼를 만든다. 투명 칸은 알파 0 이다.</summary>
    public byte[] ToRgba()
    {
        var rgba = new byte[Image.Width * Image.Height * 4];
        // 칸마다 색 번호를 RGB 로 바꾼다.
        for (int i = 0; i < Image.Indices.Length; i++)
        {
            if (!Image.Opaque[i]) continue;
            Rgb color = Palette[Image.Indices[i]];
            rgba[i * 4] = color.R;
            rgba[i * 4 + 1] = color.G;
            rgba[i * 4 + 2] = color.B;
            rgba[i * 4 + 3] = 255;
        }
        return rgba;
    }
}

/// <summary>
/// 업스케일 대상 원본 자산을 게임과 같은 파일 시스템(디스크·TAFF)에서 읽고, 읽은 파일의 SHA-256 을 모은다.
/// 사용법: <c>var assets = SourceAssets.Load(게임 데이터 폴더);</c> 뒤에 Shapes·Gifs·Cursors·Files 를 쓴다. (2.385)
/// </summary>
public sealed class SourceAssets
{
    /// <summary>셰이프 파일의 게임 데이터 기준 경로다.</summary>
    private const string ShapePath = "d/_shapes.shp";

    /// <summary>게임 기본 팔레트의 게임 데이터 기준 경로다. 셰이프의 색 번호를 RGB 로 볼 때도 쓴다.</summary>
    public const string GamePalettePath = "d/gifcloud.col";

    /// <summary>원본 커서 리소스 그림 번호의 처음과 끝이다(cursors/RT_CURSOR_3~20.bin).</summary>
    private const int FirstCursor = 3, LastCursor = 20;

    /// <summary>
    /// 이름이 다른 팔레트로 표시되는 GIF 다. 시작 타이틀은 게임이 title0 에 title00, title6·title7 에 title06 을
    /// 켠 채 그린다(Netstorm.Client TitleBitmapLifetime). (2.386)
    /// </summary>
    private static readonly Dictionary<string, string> PaletteNames = new(StringComparer.Ordinal)
    {
        ["title0"] = "title00",
        ["title6"] = "title06",
        ["title7"] = "title06",
    };

    /// <summary>블록·프레임 순서의 셰이프 그림(특수 레코드 제외)이다.</summary>
    public IReadOnlyList<SourcePicture> Shapes { get; }

    /// <summary>셰이프의 색 번호를 해석하는 게임 기본 팔레트다.</summary>
    public Palette GamePalette { get; }

    /// <summary>이름 순서의 GIF 다.</summary>
    public IReadOnlyList<SourceGif> Gifs { get; }

    /// <summary>번호 순서의 커서 그림(0 검정, 1 흰색, 투명)이다. 기준점은 −핫스폿이다.</summary>
    public IReadOnlyList<SourcePicture> Cursors { get; }

    /// <summary>읽은 원천 파일의 경로·SHA-256·크기(경로 순서)다.</summary>
    public IReadOnlyList<PackFile> Files { get; }

    /// <summary>특수(그림 아님) 셰이프 레코드 수다. 묶음에 넣지 않는다.</summary>
    public int SpecialRecords { get; }

    /// <summary>읽은 결과를 담는다.</summary>
    private SourceAssets(IReadOnlyList<SourcePicture> shapes, Palette gamePalette, IReadOnlyList<SourceGif> gifs, IReadOnlyList<SourcePicture> cursors, IReadOnlyList<PackFile> files, int special)
    {
        GamePalette = gamePalette;
        Shapes = shapes;
        Gifs = gifs;
        Cursors = cursors;
        Files = files;
        SpecialRecords = special;
    }

    /// <summary>게임 데이터 폴더에서 모든 대상을 읽는다. 원천 파일은 읽기만 한다.</summary>
    public static SourceAssets Load(string dataDirectory)
    {
        if (!GameDataLocator.IsDataDirectory(dataDirectory)) throw new DirectoryNotFoundException("게임 데이터 폴더가 아닙니다: " + dataDirectory);
        var fileSystem = GameFileSystem.Open(dataDirectory);
        var files = new SortedDictionary<string, PackFile>(StringComparer.Ordinal);
        // 원본 파일을 읽고 해시와 크기를 목록에 기록하는 지역 함수이다.
        byte[] ReadSource(string path)
        {
            byte[] bytes = fileSystem.ReadAllBytes(path);
            files[path] = new PackFile(path, Sha256(bytes), bytes.Length);
            return bytes;
        }

        var database = new ShapeDatabase(ReadSource(ShapePath));
        var shapes = new List<SourcePicture>();
        int special = 0;
        // 블록·프레임 순서로 그림을 해독한다.
        foreach (ShapeBlock block in database.Blocks)
        {
            // 블록의 프레임마다 특수 프레임은 세고 나머지는 해독해 모은다.
            for (int i = 0; i < block.Frames.Count; i++)
            {
                ShapeFrame frame = block.Frames[i];
                if (frame.IsSpecial) { special++; continue; }
                shapes.Add(new SourcePicture(checked((ushort)block.Index), checked((ushort)i), frame.XMin, frame.YMin, database.Decode(frame)));
            }
        }

        var gifs = new List<SourceGif>();
        // GIF 마다 정해 둔 팔레트나 같은 이름의 팔레트를 쓰고, 없으면 게임 기본 팔레트를 쓴다.
        foreach (string path in fileSystem.Find("d/*.gif"))
        {
            string name = path[(path.LastIndexOf('/') + 1)..^4];
            string paletteName = PaletteNames.GetValueOrDefault(name, name);
            string palettePath = fileSystem.Exists($"d/{paletteName}.col") ? $"d/{paletteName}.col" : GamePalettePath;
            gifs.Add(new SourceGif(path, palettePath, name, GifImage.Decode(ReadSource(path)), DisplayPalette(ReadSource(palettePath))));
        }

        var cursors = new List<SourcePicture>();
        // 커서 18개를 색 번호 그림으로 바꾼다.
        for (int id = FirstCursor; id <= LastCursor; id++)
            cursors.Add(CursorPicture(id, CursorBitmap.Parse(ReadSource($"cursors/rt_cursor_{id}.bin"))));

        return new SourceAssets(shapes, DisplayPalette(ReadSource(GamePalettePath)), gifs, cursors, [.. files.Values], special);
    }

    /// <summary>
    /// 팔레트 파일을 화면에 실제로 보이는 색으로 읽는다. 게임은 0번을 검정, 255번을 흰색으로 고정하며, 파일의 그 칸에는 다른 표시 색(분홍·하늘색)이 들어 있기도 하다.
    /// 근거: 원본 004a4fe0, dotnetpj Screen.SetPalette. 2026-12-25 DN-ENH-1에서 추가했다.
    /// </summary>
    /// <param name="file">COL 또는 BGRX 팔레트 파일이다.</param>
    public static Palette DisplayPalette(ReadOnlySpan<byte> file)
    {
        Palette palette = Palette.Parse(file); var colors = new Rgb[Palette.ColorCount];
        // 고정 두 칸을 뺀 나머지는 파일의 색 그대로다.
        for (int i = 0; i < colors.Length; i++) colors[i] = i == 0 ? new Rgb(0, 0, 0) : i == 255 ? new Rgb(255, 255, 255) : palette[i];
        return new Palette(colors);
    }

    /// <summary>SDL data/mask 비트를 색 번호 그림으로 바꾼다. 원본 18개에는 배경 반전 칸이 없으며 있으면 오류다.</summary>
    private static SourcePicture CursorPicture(int id, CursorBitmap cursor)
    {
        var indices = new byte[cursor.Width * cursor.Height];
        var opaque = new bool[indices.Length];
        int pitch = cursor.Width / 8;
        // 비트마다 검정(0)·흰색(1)·투명을 정한다.
        for (int y = 0; y < cursor.Height; y++)
        {
            // 커서의 1비트 데이터와 마스크를 화소 단위로 읽는다.
            for (int x = 0; x < cursor.Width; x++)
            {
                int bit = 0x80 >> (x % 8);
                bool data = (cursor.Data[y * pitch + x / 8] & bit) != 0;
                bool mask = (cursor.Mask[y * pitch + x / 8] & bit) != 0;
                if (data && !mask) throw new InvalidDataException($"커서 {id}에 배경 반전 칸이 있습니다.");
                if (!mask) continue;
                indices[y * cursor.Width + x] = data ? (byte)0 : (byte)1;
                opaque[y * cursor.Width + x] = true;
            }
        }
        return new SourcePicture(0, checked((ushort)id), -cursor.HotX, -cursor.HotY, new IndexedImage(cursor.Width, cursor.Height, indices, opaque));
    }

    /// <summary>소문자 16진 SHA-256 을 만든다.</summary>
    public static string Sha256(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
}
