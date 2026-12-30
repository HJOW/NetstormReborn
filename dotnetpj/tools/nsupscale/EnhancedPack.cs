using Netstorm.Assets;

// 화면 확대 필터의 네임스페이스다. 이 파일에는 PackSummary, PackOptions, EnhancedPack 형식이 있다.
namespace Netstorm.Upscale;

/// <summary>묶음 생성 결과의 개수와 크기 요약이다.</summary>
/// <param name="ShapeEntries">셰이프 항목 수.</param>
/// <param name="UniqueShapes">서로 다른 셰이프 그림 수.</param>
/// <param name="Gifs">GIF 수.</param>
/// <param name="Cursors">커서 수.</param>
/// <param name="TotalBytes">출력 파일 합(manifest 제외).</param>
public sealed record PackSummary(int ShapeEntries, int UniqueShapes, int Gifs, int Cursors, long TotalBytes);

/// <summary>
/// 범주별 확대 방식과 배율이다. 방식 식별자는 copy(배율 1 전용)·nearest·epx·mmpx·realesrgan-x4plus 다. (2.386)
/// </summary>
/// <param name="Scale">1 또는 2.</param>
/// <param name="Shapes">셰이프 방식.</param>
/// <param name="Gifs">GIF 방식.</param>
/// <param name="Cursors">커서 방식(AI 제외).</param>
/// <param name="Ai">AI 방식을 쓸 때의 도구.</param>
public sealed record PackOptions(int Scale, string Shapes, string Gifs, string Cursors, AiUpscaler? Ai = null)
{
    /// <summary>배율 1 복사 방식 식별자다.</summary>
    public const string CopyMethod = "copy";

    /// <summary>AI 방식 식별자다.</summary>
    public const string AiMethod = AiUpscaler.ModelName;

    /// <summary>배율 1 복사 묶음 설정이다.</summary>
    public static readonly PackOptions Copy = new(1, CopyMethod, CopyMethod, CopyMethod);
}

/// <summary>
/// 향상 에셋 묶음을 만들고 검사한다. 배율 1 은 원본을 그대로 옮겨 형식을 검사하고, 배율 2 는 범주별 방식으로 확대한다.
/// 사용법: <c>EnhancedPack.Build(게임 데이터, 출력, 설정)</c> 뒤 <c>EnhancedPack.Verify(게임 데이터, 출력)</c>. (2.385, 방식 2.386)
/// </summary>
public static class EnhancedPack
{
    /// <summary>manifest 파일 이름이다.</summary>
    public const string ManifestName = "manifest.json";

    /// <summary>셰이프 색 번호 파일 이름이다.</summary>
    private const string ShapesName = "shapes.nsep";

    /// <summary>커서 색 번호 파일 이름이다.</summary>
    private const string CursorsName = "cursors.nsep";

    /// <summary>manifest 에 적는 도구 판이다.</summary>
    private const string ToolVersion = "1.3";

    /// <summary>방식 식별자와 설명이다.</summary>
    private static readonly Dictionary<string, string> MethodNotes = new(StringComparer.Ordinal)
    {
        [PackOptions.CopyMethod] = "확대 없이 원본 색 번호를 옮긴다(형식 왕복 검사용)",
        ["nearest"] = "색 번호를 2×2로 복제한다",
        ["epx"] = "EPX/Scale2x 규칙으로 색 번호를 보존해 2배 확대한다",
        ["mmpx"] = "MMPX(McGuire·Gagiu 2021, MIT) 규칙으로 색 번호를 보존해 2배 확대한다",
        [ShapeMethods.Adopted] = "유닛·건물·효과는 realesrgan-x4plus, 지형·정보창 초상·UI 셰이프는 mmpx",
        [PackOptions.AiMethod] = "Real-ESRGAN 4배 결과를 2×2 평균으로 줄인다(셰이프는 원본 둘레 색 번호로 되돌리고 모양은 MMPX)",
    };

    /// <summary>설정이 지원 범위인지 검사한다.</summary>
    private static void Check(PackOptions options)
    {
        if (options.Scale == 1)
        {
            if (options.Shapes != PackOptions.CopyMethod || options.Gifs != PackOptions.CopyMethod || options.Cursors != PackOptions.CopyMethod)
                throw new NotSupportedException("배율 1은 copy 만 지원합니다.");
            return;
        }
        if (options.Scale != 2) throw new NotSupportedException("배율은 1 또는 2입니다.");
        // 범주마다 쓸 수 있는 방식을 확인한다.
        foreach (string method in new[] { options.Shapes, options.Gifs, options.Cursors })
            if (method == PackOptions.CopyMethod || !MethodNotes.ContainsKey(method)) throw new NotSupportedException("배율 2에서 지원하지 않는 방식: " + method);
        if (options.Gifs == ShapeMethods.Adopted || options.Cursors == ShapeMethods.Adopted) throw new NotSupportedException("adopted는 셰이프 전용입니다.");
        if (options.Cursors == PackOptions.AiMethod) throw new NotSupportedException("커서는 AI 방식을 지원하지 않습니다.");
        if ((options.Shapes is PackOptions.AiMethod or ShapeMethods.Adopted || options.Gifs == PackOptions.AiMethod) && options.Ai == null)
            throw new NotSupportedException("AI 방식에는 도구와 모델 경로가 필요합니다.");
    }

    /// <summary>게임 데이터를 읽어 묶음 폴더에 쓴다. 출력 폴더는 없거나 비어 있어야 한다.</summary>
    public static PackSummary Build(string dataDirectory, string outputDirectory, PackOptions options)
    {
        Check(options);
        if (Directory.Exists(outputDirectory) && Directory.EnumerateFileSystemEntries(outputDirectory).Any())
            throw new IOException("출력 폴더가 비어 있지 않습니다: " + outputDirectory);
        SourceAssets assets = SourceAssets.Load(dataDirectory);
        Directory.CreateDirectory(Path.Combine(outputDirectory, "gif"));
        var outputs = new List<PackFile>();
        long total = 0;
        // 결과 파일을 쓰고 해시·크기를 목록에 더하며 총 크기를 누적하는 지역 함수이다.
        void Emit(string relative, byte[] bytes)
        {
            File.WriteAllBytes(Path.Combine(outputDirectory, relative), bytes);
            outputs.Add(new PackFile(relative, SourceAssets.Sha256(bytes), bytes.Length));
            total += bytes.Length;
        }

        List<NsepEntry> shapes = Entries(assets.Shapes, options.Shapes, options, assets.GamePalette);
        byte[] shapeFile = Nsep.Write(options.Scale, shapes);
        Emit(ShapesName, shapeFile);
        Emit(CursorsName, Nsep.Write(options.Scale, Entries(assets.Cursors, options.Cursors, options, assets.GamePalette)));
        var gifs = new List<PackGif>();
        IReadOnlyList<RgbaImage> pictures = EnhanceGifs(assets.Gifs, options);
        // GIF 는 RGBA PNG 로 쓴다.
        for (int i = 0; i < assets.Gifs.Count; i++)
        {
            SourceGif gif = assets.Gifs[i];
            string relative = "gif/" + gif.Name + ".png";
            Emit(relative, PngRgba.Write(pictures[i].Width, pictures[i].Height, pictures[i].Data));
            gifs.Add(new PackGif(gif.Path, gif.PalettePath, relative, options.Gifs, pictures[i].Width, pictures[i].Height));
        }

        var used = new SortedSet<string>(StringComparer.Ordinal) { options.Shapes, options.Gifs, options.Cursors };
        if (options.Shapes == ShapeMethods.Adopted) used.UnionWith([PackOptions.AiMethod, "mmpx"]);
        var methods = used
            .Select(id => new PackMethod(id, MethodNotes[id], id == PackOptions.AiMethod ? options.Ai!.ToolSha256 : null, id == PackOptions.AiMethod ? options.Ai!.ModelSha256 : null))
            .ToList();
        var manifest = new PackManifest(Nsep.FormatVersion, options.Scale, new PackTool("nsupscale", ToolVersion), methods,
            assets.Files, outputs.OrderBy(file => file.Path, StringComparer.Ordinal).ToList(), gifs, []);
        File.WriteAllBytes(Path.Combine(outputDirectory, ManifestName), manifest.Serialize());
        int unique = Nsep.Read(shapeFile).Entries.Select(e => e.Width + "x" + e.Height + ":" + Convert.ToHexString(e.Payload)).Distinct().Count();
        return new PackSummary(shapes.Count, unique, gifs.Count, assets.Cursors.Count, total);
    }

    /// <summary>원본 그림들을 방식대로 확대해 NSEP 항목으로 만든다. 같은 그림은 한 번만 확대한다.</summary>
    private static List<NsepEntry> Entries(IReadOnlyList<SourcePicture> pictures, string method, PackOptions options, Palette palette)
    {
        var keys = pictures.Select(p => Key(p.Image)).ToList();
        var unique = new Dictionary<string, IndexedImage>(StringComparer.Ordinal);
        var smart = new Dictionary<string, IndexedImage>(StringComparer.Ordinal);
        // 서로 다른 그림을 처음 나온 순서로 모은다. 채택안은 AI를 쓸 그림을 따로 모은다.
        for (int i = 0; i < pictures.Count; i++)
        {
            if (unique.ContainsKey(keys[i]) || smart.ContainsKey(keys[i])) continue;
            (method == ShapeMethods.Adopted && ShapeMethods.UsesAi(pictures[i]) ? smart : unique).Add(keys[i], pictures[i].Image);
        }
        Dictionary<string, IndexedImage> enhanced = Enhance(unique, method == ShapeMethods.Adopted ? "mmpx" : method, options, palette);
        if (smart.Count != 0)
            // AI 대상 그림을 따로 업스케일해 결과 표에 합친다.
            foreach (var (key, image) in Enhance(smart, PackOptions.AiMethod, options, palette)) enhanced.Add(key, image);
        // 좌표와 크기에 배율을 곱한다.
        return pictures.Select((p, i) =>
        {
            IndexedImage image = enhanced[keys[i]];
            return new NsepEntry(p.Block, p.Frame, p.XMin * options.Scale, p.YMin * options.Scale,
                checked((ushort)image.Width), checked((ushort)image.Height), IndexRle.Encode(image));
        }).ToList();
    }

    /// <summary>서로 다른 그림들을 지정한 방식으로 확대한다.</summary>
    private static Dictionary<string, IndexedImage> Enhance(Dictionary<string, IndexedImage> unique, string method, PackOptions options, Palette palette)
    {
        if (method == PackOptions.CopyMethod) return unique;
        if (method == PackOptions.AiMethod)
        {
            string[] names = [.. unique.Keys];
            IReadOnlyList<RgbaImage> output = options.Ai!.Scale2x(names.Select(name => AiUpscaler.ToInput(unique[name], palette)).ToList());
            var result = new Dictionary<string, IndexedImage>(StringComparer.Ordinal);
            // AI 색을 원본 색 번호로 되돌린다.
            for (int i = 0; i < names.Length; i++) result.Add(names[i], AiUpscaler.Requantize(unique[names[i]], output[i], palette));
            return result;
        }
        IndexMethod index = ParseIndexMethod(method);
        return unique.ToDictionary(pair => pair.Key, pair => Upscalers.Scale2x(pair.Value, index, palette), StringComparer.Ordinal);
    }

    /// <summary>색 번호 방식 식별자를 열거값으로 바꾼다.</summary>
    private static IndexMethod ParseIndexMethod(string method) => method switch
    {
        "nearest" => IndexMethod.Nearest,
        "epx" => IndexMethod.Epx,
        "mmpx" => IndexMethod.Mmpx,
        _ => throw new NotSupportedException("색 번호 방식이 아닙니다: " + method),
    };

    /// <summary>GIF 를 방식대로 확대해 RGBA 로 돌려준다. 반복 구름은 3×3으로 이어 붙여 확대한 뒤 가운데를 잘라 이음새를 없앤다.</summary>
    private static IReadOnlyList<RgbaImage> EnhanceGifs(IReadOnlyList<SourceGif> gifs, PackOptions options)
    {
        if (options.Gifs == PackOptions.CopyMethod) return gifs.Select(g => new RgbaImage(g.Image.Width, g.Image.Height, g.ToRgba())).ToList();
        var inputs = gifs.Select(g => IsSeamless(g.Name) ? Tile(g.Image) : g.Image).ToList();
        IReadOnlyList<RgbaImage> scaled;
        if (options.Gifs == PackOptions.AiMethod)
        {
            IReadOnlyList<RgbaImage> output = options.Ai!.Scale2x(inputs.Select((image, i) => AiUpscaler.ToInput(image, gifs[i].Palette)).ToList());
            // 투명 칸은 원본 모양을 최근접 2배로 지킨다.
            scaled = output.Select((image, i) => ApplyMask(image, Upscalers.Scale2x(inputs[i], IndexMethod.Nearest, gifs[i].Palette))).ToList();
        }
        else
        {
            IndexMethod method = ParseIndexMethod(options.Gifs);
            scaled = inputs.Select((image, i) => Paint(Upscalers.Scale2x(image, method, gifs[i].Palette), gifs[i].Palette)).ToList();
        }
        return scaled.Select((image, i) => IsSeamless(gifs[i].Name) ? Center(image) : image).ToList();
    }

    /// <summary>게임이 화면에 반복해 깔아 그리는 구름 GIF 인지 본다.</summary>
    public static bool IsSeamless(string name) => name.Contains("cloud", StringComparison.OrdinalIgnoreCase);

    /// <summary>그림을 3×3으로 이어 붙인다.</summary>
    private static IndexedImage Tile(IndexedImage image)
    {
        int width = image.Width * 3, height = image.Height * 3;
        var indices = new byte[width * height];
        var opaque = new bool[indices.Length];
        // 칸마다 원본의 반복 위치를 복사한다.
        for (int y = 0; y < height; y++)
            // 원본 그림을 반복해 타일 크기만큼 채운다.
            for (int x = 0; x < width; x++)
            {
                int source = y % image.Height * image.Width + x % image.Width;
                indices[y * width + x] = image.Indices[source];
                opaque[y * width + x] = image.Opaque[source];
            }
        return new IndexedImage(width, height, indices, opaque);
    }

    /// <summary>3×3으로 이어 확대한 결과의 가운데 한 장만 남긴다.</summary>
    private static RgbaImage Center(RgbaImage image)
    {
        int width = image.Width / 3, height = image.Height / 3;
        var data = new byte[width * height * 4];
        // 행 단위로 가운데 구간을 복사한다.
        for (int y = 0; y < height; y++) Array.Copy(image.Data, ((y + height) * image.Width + width) * 4, data, y * width * 4, width * 4);
        return new RgbaImage(width, height, data);
    }

    /// <summary>색 번호 그림에 팔레트를 입힌다. 투명 칸은 알파 0 이다.</summary>
    private static RgbaImage Paint(IndexedImage image, Palette palette) =>
        new(image.Width, image.Height, new SourceGif("", "", "", image, palette).ToRgba());

    /// <summary>AI 결과에서 원본 모양의 투명 칸을 지운다.</summary>
    private static RgbaImage ApplyMask(RgbaImage image, IndexedImage mask)
    {
        var data = (byte[])image.Data.Clone();
        // 투명 칸은 네 채널을 모두 0으로 둔다.
        for (int i = 0; i < mask.Opaque.Length; i++)
            if (!mask.Opaque[i]) data.AsSpan(i * 4, 4).Clear();
        return new RgbaImage(image.Width, image.Height, data);
    }

    /// <summary>그림 내용(크기·투명·불투명 색 번호)의 식별 문자열이다.</summary>
    private static string Key(IndexedImage image) => image.Width + "x" + image.Height + ":" + Convert.ToHexString(IndexRle.Encode(image));

    /// <summary>
    /// 묶음의 원천·출력 SHA-256 과 내용을 검사해 문제 목록을 돌려준다. 비어 있으면 통과다.
    /// 배율 1 은 원본 해독과 같아야 하고, 배율 2 는 크기·좌표 2배와 색 번호·투명의 출처를 검사한다.
    /// </summary>
    public static IReadOnlyList<string> Verify(string dataDirectory, string packDirectory)
    {
        var problems = new List<string>();
        string manifestPath = Path.Combine(packDirectory, ManifestName);
        if (!File.Exists(manifestPath)) return ["manifest.json 이 없습니다."];
        PackManifest manifest = PackManifest.Parse(File.ReadAllBytes(manifestPath));
        if (manifest.FormatVersion != Nsep.FormatVersion) return [$"지원하지 않는 형식 판: {manifest.FormatVersion}"];
        if (manifest.Scale is not (1 or 2)) return [$"지원하지 않는 배율: {manifest.Scale}"];
        SourceAssets assets = SourceAssets.Load(dataDirectory);
        CompareFiles(problems, "원천", assets.Files, manifest.Sources);
        // 출력 파일마다 manifest 의 SHA-256 과 크기를 대조한다.
        foreach (PackFile file in manifest.Outputs)
        {
            string path = Path.Combine(packDirectory, file.Path);
            if (!File.Exists(path)) { problems.Add("출력이 없습니다: " + file.Path); continue; }
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length != file.Bytes || SourceAssets.Sha256(bytes) != file.Sha256) problems.Add("출력 SHA-256 이 다릅니다: " + file.Path);
        }
        if (problems.Count != 0) return problems;
        ComparePictures(problems, Path.Combine(packDirectory, ShapesName), assets.Shapes, manifest.Scale);
        ComparePictures(problems, Path.Combine(packDirectory, CursorsName), assets.Cursors, manifest.Scale);
        if (manifest.Gif.Count != assets.Gifs.Count) problems.Add($"GIF 수가 다릅니다: {manifest.Gif.Count}/{assets.Gifs.Count}");
        // GIF PNG 는 배율 1 이면 팔레트를 입힌 원본과 같고, 아니면 크기가 배율만큼이어야 한다.
        foreach (SourceGif gif in assets.Gifs)
        {
            PackGif? entry = manifest.Gif.FirstOrDefault(g => g.Source == gif.Path);
            if (entry == null) { problems.Add("GIF 항목이 없습니다: " + gif.Path); continue; }
            var (width, height, rgba) = PngRgba.Read(File.ReadAllBytes(Path.Combine(packDirectory, entry.Output)));
            if (width != gif.Image.Width * manifest.Scale || height != gif.Image.Height * manifest.Scale)
                problems.Add("GIF 크기가 다릅니다: " + gif.Path);
            else if (manifest.Scale == 1 && !rgba.AsSpan().SequenceEqual(gif.ToRgba()))
                problems.Add("GIF 픽셀이 다릅니다: " + gif.Path);
        }
        return problems;
    }

    /// <summary>원천 파일 목록의 경로와 SHA-256 이 같은지 대조한다.</summary>
    private static void CompareFiles(List<string> problems, string kind, IReadOnlyList<PackFile> expected, IReadOnlyList<PackFile> actual)
    {
        var found = actual.ToDictionary(file => file.Path, StringComparer.Ordinal);
        // 현재 원천의 모든 파일이 manifest 에 같은 SHA 로 있어야 한다.
        foreach (PackFile file in expected)
            if (!found.TryGetValue(file.Path, out PackFile? other) || other.Sha256 != file.Sha256) problems.Add($"{kind}이 다릅니다: {file.Path}");
        if (found.Count != expected.Count) problems.Add($"{kind} 수가 다릅니다: {found.Count}/{expected.Count}");
    }

    /// <summary>NSEP 파일의 모든 항목을 원본 그림과 대조한다.</summary>
    private static void ComparePictures(List<string> problems, string path, IReadOnlyList<SourcePicture> expected, int scale)
    {
        var (fileScale, entries) = Nsep.Read(File.ReadAllBytes(path));
        string name = Path.GetFileName(path);
        if (fileScale != scale || entries.Count != expected.Count) { problems.Add($"{name} 배율·항목 수가 다릅니다: {fileScale}/{entries.Count}"); return; }
        // 순서까지 같아야 하며 좌표·크기·색 번호·투명을 비교한다.
        for (int i = 0; i < expected.Count; i++)
        {
            SourcePicture source = expected[i];
            NsepEntry entry = entries[i];
            IndexedImage image = IndexRle.Decode(entry.Payload, entry.Width, entry.Height);
            bool same = entry.Block == source.Block && entry.Frame == source.Frame
                && entry.XMin == source.XMin * scale && entry.YMin == source.YMin * scale
                && image.Width == source.Image.Width * scale && image.Height == source.Image.Height * scale
                && (scale == 1 ? SamePicture(image, source.Image) : FromNeighbors(image, source.Image));
            if (!same) problems.Add($"{name} {source.Block}:{source.Frame} 이 원본과 맞지 않습니다.");
        }
    }

    /// <summary>투명과 불투명 칸의 색 번호가 같은지 비교한다. 투명 칸의 값은 뜻이 없다.</summary>
    private static bool SamePicture(IndexedImage a, IndexedImage b)
    {
        if (!a.Opaque.AsSpan().SequenceEqual(b.Opaque)) return false;
        // 불투명 화소의 색 번호가 하나라도 다르면 다른 그림으로 본다.
        for (int i = 0; i < a.Indices.Length; i++)
            if (a.Opaque[i] && a.Indices[i] != b.Indices[i]) return false;
        return true;
    }

    /// <summary>
    /// 2배 그림의 모든 칸이 대응 원본 칸 둘레 3×3(가장자리 연장)에 있는 값(투명 포함)인지 본다. 색 번호가 새로 생기거나
    /// 모양이 떨어져 나가지 않았음을 뜻한다.
    /// </summary>
    private static bool FromNeighbors(IndexedImage big, IndexedImage source)
    {
        // 확대 그림의 모든 화소가 원본 이웃에서 왔는지 검사한다.
        for (int y = 0; y < big.Height; y++)
        {
            // 각 화소마다 같은 값의 원본 이웃이 있는지 찾는다.
            for (int x = 0; x < big.Width; x++)
            {
                int target = y * big.Width + x;
                bool found = false;
                // 원본 칸 둘레를 살핀다.
                for (int dy = -1; dy <= 1 && !found; dy++)
                {
                    // 대응 원본 칸의 좌우 이웃을 찾을 때까지 비교한다.
                    for (int dx = -1; dx <= 1 && !found; dx++)
                    {
                        int offset = Math.Clamp(y / 2 + dy, 0, source.Height - 1) * source.Width + Math.Clamp(x / 2 + dx, 0, source.Width - 1);
                        found = source.Opaque[offset] == big.Opaque[target] && (!big.Opaque[target] || source.Indices[offset] == big.Indices[target]);
                    }
                }
                if (!found) return false;
            }
        }
        return true;
    }
}
