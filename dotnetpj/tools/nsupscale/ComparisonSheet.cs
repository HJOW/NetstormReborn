using Netstorm.Assets;

// 화면 확대 필터의 네임스페이스다. 이 파일에는 ComparisonSheet 형식이 있다.
namespace Netstorm.Upscale;

/// <summary>
/// 업스케일 방식 채택(D-ENH-1)에 쓰는 비교 시트를 만든다. 열은 왼쪽부터 지금 화면(2배 복제)·EPX·MMPX·AI(도구를 준 경우)다.
/// 유닛·건물은 플레이어 색 1(빨강)을 입히고, 지형 타일은 6×6으로 이어 이음새를 보이며, 아래쪽에는 GIF 그림의
/// 가운데 일부를 같은 열 순서로 보인다. 표시 크기 그대로의 시트와, 작은 그림을 3배 키운 「-zoom」 시트를 함께 쓴다.
/// 사용법: <c>ComparisonSheet.Write(게임 데이터, "sheet.png", ai)</c>. (2.386, DN-UPTOOL-4)
/// </summary>
public static class ComparisonSheet
{
    /// <summary>
    /// 비교할 셰이프(타입, 프레임, 플레이어 색)다. 프레임 -1 은 그 타입의 가장 큰 그림(정보창 초상)이다.
    /// 플레이어 색 0 은 원래 색이다.
    /// </summary>
    public static readonly (string Type, int Frame, int Color)[] Samples =
    [
        ("priest", 0, 1), ("sunWalker", 0, 1), ("bulf", 0, 1), ("windBalloon", 0, 1), ("sunCannon", 0, 0),
        ("thunderCannon", 0, 0), ("sunFactory", 0, 0), ("altar", 0, 1), ("geyser", 0, 0), ("bridge", 0, 1),
        ("residence", 0, 0), ("priest", -1, 0),
    ];

    /// <summary>지형 타일을 이어 붙이는 가로·세로 장 수다.</summary>
    private const int TileRepeat = 6;

    /// <summary>작은 그림을 보기 쉽게 키우는 배율이다(-zoom 시트).</summary>
    private const int Zoom = 3;

    /// <summary>비교할 GIF 이름이다(초상 두 개와 타이틀 메뉴).</summary>
    public static readonly string[] Gifs = ["sunarcher", "windflyer", "titlemenu"];

    /// <summary>GIF 에서 잘라 보이는 원본 크기다.</summary>
    private const int CropWidth = 200, CropHeight = 150;

    /// <summary>칸 사이 여백이다.</summary>
    private const int Margin = 8;

    /// <summary>바탕색(구름 하늘과 비슷한 회청색)이다. 투명 가장자리를 드러낸다.</summary>
    private static readonly byte[] Background = [96, 96, 112, 255];

    /// <summary>비교 시트 PNG 를 만든다. 만든 행 수를 돌려준다.</summary>
    public static int Write(string dataDirectory, string outputPath, AiUpscaler? ai)
    {
        SourceAssets assets = SourceAssets.Load(dataDirectory);
        var rows = new List<List<RgbaImage>>();
        var remap = new ObjectColorRemap(assets.GamePalette);
        // 표본 셰이프마다 방식별 2배 그림을 만든다.
        foreach (var (type, frame, color) in Samples)
        {
            int block = TypeLoadOrder.IndexOf(type);
            SourcePicture picture = (frame < 0
                    ? assets.Shapes.Where(p => p.Block == block).MaxBy(p => p.Image.Width * p.Image.Height)
                    : assets.Shapes.FirstOrDefault(p => p.Block == block && p.Frame == frame))
                ?? throw new InvalidDataException("표본 셰이프가 없습니다: " + type);
            byte[] table = remap.Table(block, color).ToArray();
            rows.Add(Variants(picture.Image, assets.GamePalette, ai).Select(image => Paint(image, assets.GamePalette, table)).ToList());
        }
        // 지형 타일은 확대한 뒤 이어 붙여 게임처럼 타일 단위로 그렸을 때의 이음새를 보인다.
        int isle = TypeLoadOrder.IndexOf("isle");
        IndexedImage tile = assets.Shapes.First(p => p.Block == isle && p.Frame == 0).Image;
        rows.Add(Variants(tile, assets.GamePalette, ai).Select(image => Repeat(Paint(image, assets.GamePalette, null))).ToList());
        int shapeRows = rows.Count;
        // GIF 는 가운데 일부를 방식별로 확대한다.
        foreach (string name in Gifs)
        {
            SourceGif gif = assets.Gifs.FirstOrDefault(g => g.Name == name) ?? throw new InvalidDataException("표본 GIF 가 없습니다: " + name);
            IndexedImage crop = Crop(gif.Image);
            var row = new[] { IndexMethod.Nearest, IndexMethod.Epx, IndexMethod.Mmpx }
                .Select(method => Paint(Upscalers.Scale2x(crop, method, gif.Palette), gif.Palette, null)).ToList();
            if (ai != null) row.Add(ai.Scale2x([AiUpscaler.ToInput(crop, gif.Palette)])[0]);
            rows.Add(row);
        }
        File.WriteAllBytes(outputPath, Compose(rows));
        string zoomed = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(outputPath))!, Path.GetFileNameWithoutExtension(outputPath) + "-zoom.png");
        File.WriteAllBytes(zoomed, Compose(rows.Take(shapeRows).Select(row => row.Select(Magnify).ToList()).ToList()));
        return rows.Count;
    }

    /// <summary>지금 화면(복제)·EPX·MMPX·AI(도구가 있으면) 2배 그림을 만든다.</summary>
    private static List<IndexedImage> Variants(IndexedImage image, Palette palette, AiUpscaler? ai)
    {
        var variants = new List<IndexedImage>
        {
            Upscalers.Scale2x(image, IndexMethod.Nearest, palette),
            Upscalers.Scale2x(image, IndexMethod.Epx, palette),
            Upscalers.Scale2x(image, IndexMethod.Mmpx, palette),
        };
        if (ai != null)
        {
            RgbaImage enhanced = ai.Scale2x([AiUpscaler.ToInput(image, palette)])[0];
            variants.Add(AiUpscaler.Requantize(image, enhanced, palette));
        }
        return variants;
    }

    /// <summary>타일 한 장을 가로·세로로 이어 붙인다.</summary>
    private static RgbaImage Repeat(RgbaImage tile)
    {
        var data = new byte[tile.Width * tile.Height * TileRepeat * TileRepeat * 4];
        int width = tile.Width * TileRepeat;
        // 칸마다 타일의 반복 위치를 복사한다.
        for (int y = 0; y < tile.Height * TileRepeat; y++)
            // 타일을 가로세로로 반복해 칸을 채운다.
            for (int x = 0; x < width; x++)
                Array.Copy(tile.Data, (y % tile.Height * tile.Width + x % tile.Width) * 4, data, (y * width + x) * 4, 4);
        return new RgbaImage(width, tile.Height * TileRepeat, data);
    }

    /// <summary>최근접 방식으로 <see cref="Zoom"/> 배 키운다.</summary>
    private static RgbaImage Magnify(RgbaImage image)
    {
        int width = image.Width * Zoom;
        var data = new byte[width * image.Height * Zoom * 4];
        // 칸마다 원본 칸을 복사한다.
        for (int y = 0; y < image.Height * Zoom; y++)
            // 원본 화소를 Zoom배로 확대해 복사한다.
            for (int x = 0; x < width; x++)
                Array.Copy(image.Data, (y / Zoom * image.Width + x / Zoom) * 4, data, (y * width + x) * 4, 4);
        return new RgbaImage(width, image.Height * Zoom, data);
    }

    /// <summary>그림 가운데를 비교 크기로 자른다.</summary>
    private static IndexedImage Crop(IndexedImage image)
    {
        int width = Math.Min(CropWidth, image.Width), height = Math.Min(CropHeight, image.Height);
        int left = (image.Width - width) / 2, top = (image.Height - height) / 2;
        var indices = new byte[width * height];
        var opaque = new bool[indices.Length];
        // 행마다 구간을 복사한다.
        for (int y = 0; y < height; y++)
        {
            Array.Copy(image.Indices, (top + y) * image.Width + left, indices, y * width, width);
            Array.Copy(image.Opaque, (top + y) * image.Width + left, opaque, y * width, width);
        }
        return new IndexedImage(width, height, indices, opaque);
    }

    /// <summary>색 번호 그림에 색 치환표와 팔레트를 입힌다. 투명 칸은 알파 0 이다.</summary>
    private static RgbaImage Paint(IndexedImage image, Palette palette, byte[]? table)
    {
        var data = new byte[image.Width * image.Height * 4];
        // 불투명 칸마다 치환한 색을 칠한다.
        for (int i = 0; i < image.Indices.Length; i++)
        {
            if (!image.Opaque[i]) continue;
            Rgb color = palette[table == null ? image.Indices[i] : table[image.Indices[i]]];
            data[i * 4] = color.R;
            data[i * 4 + 1] = color.G;
            data[i * 4 + 2] = color.B;
            data[i * 4 + 3] = 255;
        }
        return new RgbaImage(image.Width, image.Height, data);
    }

    /// <summary>행·열 격자에 그림들을 놓고 바탕색 위에 합성한 PNG 를 만든다.</summary>
    private static byte[] Compose(List<List<RgbaImage>> rows)
    {
        int columns = rows.Max(r => r.Count);
        int[] columnWidths = Enumerable.Range(0, columns).Select(c => rows.Max(r => c < r.Count ? r[c].Width : 0)).ToArray();
        int width = Margin + columnWidths.Sum(w => w + Margin);
        int height = Margin + rows.Sum(r => r.Max(image => image.Height) + Margin);
        var canvas = new byte[width * height * 4];
        // 바탕을 칠한다.
        for (int i = 0; i < width * height; i++) Background.CopyTo(canvas, i * 4);
        int top = Margin;
        // 행마다 열 위치에 그림을 올린다.
        foreach (List<RgbaImage> row in rows)
        {
            int left = Margin;
            // 한 행의 그림들을 왼쪽부터 여백을 두고 배치한다.
            for (int c = 0; c < row.Count; c++)
            {
                Draw(canvas, width, row[c], left, top);
                left += columnWidths[c] + Margin;
            }
            top += row.Max(image => image.Height) + Margin;
        }
        return PngRgba.Write(width, height, canvas);
    }

    /// <summary>불투명 칸만 캔버스에 복사한다.</summary>
    private static void Draw(byte[] canvas, int canvasWidth, RgbaImage image, int left, int top)
    {
        // 붙일 그림의 모든 행을 캔버스에 옮긴다.
        for (int y = 0; y < image.Height; y++)
            // 투명하지 않은 화소만 캔버스의 지정 위치에 복사한다.
            for (int x = 0; x < image.Width; x++)
            {
                int from = (y * image.Width + x) * 4;
                if (image.Data[from + 3] == 0) continue;
                Array.Copy(image.Data, from, canvas, ((top + y) * canvasWidth + left + x) * 4, 4);
            }
    }
}
