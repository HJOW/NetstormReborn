using Netstorm.Assets;

namespace Netstorm.Upscale;

/// <summary>묶음 생성 결과의 개수와 크기 요약이다.</summary>
/// <param name="ShapeEntries">셰이프 항목 수.</param>
/// <param name="UniqueShapes">서로 다른 셰이프 그림 수.</param>
/// <param name="Gifs">GIF 수.</param>
/// <param name="Cursors">커서 수.</param>
/// <param name="TotalBytes">출력 파일 합(manifest 제외).</param>
public sealed record PackSummary(int ShapeEntries, int UniqueShapes, int Gifs, int Cursors, long TotalBytes);

/// <summary>
/// 향상 에셋 묶음을 만들고 검사한다. 2.385 단계는 배율 1 복사(copy)만 지원하며 원본 해독과 픽셀이 같아야 한다.
/// 확대 방식은 DN-UPTOOL-3 에서 더한다. (2.385)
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
    private const string ToolVersion = "1.0";

    /// <summary>배율 1 복사 방식 식별자다.</summary>
    private const string CopyMethod = "copy";

    /// <summary>게임 데이터를 읽어 묶음 폴더에 쓴다. 출력 폴더는 없거나 비어 있어야 한다.</summary>
    public static PackSummary Build(string dataDirectory, string outputDirectory, int scale)
    {
        if (scale != 1) throw new NotSupportedException("이 판은 배율 1(복사)만 지원합니다.");
        if (Directory.Exists(outputDirectory) && Directory.EnumerateFileSystemEntries(outputDirectory).Any())
            throw new IOException("출력 폴더가 비어 있지 않습니다: " + outputDirectory);
        SourceAssets assets = SourceAssets.Load(dataDirectory);
        Directory.CreateDirectory(Path.Combine(outputDirectory, "gif"));
        var outputs = new List<PackFile>();
        long total = 0;
        void Emit(string relative, byte[] bytes)
        {
            File.WriteAllBytes(Path.Combine(outputDirectory, relative), bytes);
            outputs.Add(new PackFile(relative, SourceAssets.Sha256(bytes), bytes.Length));
            total += bytes.Length;
        }

        List<NsepEntry> shapes = assets.Shapes.Select(Entry).ToList();
        byte[] shapeFile = Nsep.Write(scale, shapes);
        Emit(ShapesName, shapeFile);
        Emit(CursorsName, Nsep.Write(scale, assets.Cursors.Select(Entry).ToList()));
        var gifs = new List<PackGif>();
        // GIF 는 팔레트를 입힌 RGBA PNG 로 쓴다.
        foreach (SourceGif gif in assets.Gifs)
        {
            string relative = "gif/" + gif.Name + ".png";
            Emit(relative, PngRgba.Write(gif.Image.Width, gif.Image.Height, gif.ToRgba()));
            gifs.Add(new PackGif(gif.Path, gif.PalettePath, relative, CopyMethod, gif.Image.Width, gif.Image.Height));
        }

        var manifest = new PackManifest(Nsep.FormatVersion, scale, new PackTool("nsupscale", ToolVersion),
            [new PackMethod(CopyMethod, "확대 없이 원본 색 번호를 옮긴다(형식 왕복 검사용)")],
            assets.Files, outputs.OrderBy(file => file.Path, StringComparer.Ordinal).ToList(), gifs, []);
        File.WriteAllBytes(Path.Combine(outputDirectory, ManifestName), manifest.Serialize());
        int unique = Nsep.Read(shapeFile).Entries.Select(e => e.Width + "x" + e.Height + ":" + Convert.ToHexString(e.Payload)).Distinct().Count();
        return new PackSummary(shapes.Count, unique, gifs.Count, assets.Cursors.Count, total);
    }

    /// <summary>원본 그림 하나를 배율 1 NSEP 항목으로 만든다.</summary>
    private static NsepEntry Entry(SourcePicture picture) => new(picture.Block, picture.Frame, picture.XMin, picture.YMin,
        checked((ushort)picture.Image.Width), checked((ushort)picture.Image.Height), IndexRle.Encode(picture.Image));

    /// <summary>
    /// 묶음의 원천·출력 SHA-256 과 내용을 검사해 문제 목록을 돌려준다. 비어 있으면 통과다.
    /// 배율 1 묶음은 모든 항목이 원본 해독 결과와 색 번호·투명·좌표까지 같아야 한다.
    /// </summary>
    public static IReadOnlyList<string> Verify(string dataDirectory, string packDirectory)
    {
        var problems = new List<string>();
        string manifestPath = Path.Combine(packDirectory, ManifestName);
        if (!File.Exists(manifestPath)) return ["manifest.json 이 없습니다."];
        PackManifest manifest = PackManifest.Parse(File.ReadAllBytes(manifestPath));
        if (manifest.FormatVersion != Nsep.FormatVersion) return [$"지원하지 않는 형식 판: {manifest.FormatVersion}"];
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
        if (manifest.Scale != 1) return problems;
        ComparePictures(problems, Path.Combine(packDirectory, ShapesName), assets.Shapes);
        ComparePictures(problems, Path.Combine(packDirectory, CursorsName), assets.Cursors);
        if (manifest.Gif.Count != assets.Gifs.Count) problems.Add($"GIF 수가 다릅니다: {manifest.Gif.Count}/{assets.Gifs.Count}");
        // GIF PNG 는 원본에 팔레트를 입힌 RGBA 와 같아야 한다.
        foreach (SourceGif gif in assets.Gifs)
        {
            PackGif? entry = manifest.Gif.FirstOrDefault(g => g.Source == gif.Path);
            if (entry == null) { problems.Add("GIF 항목이 없습니다: " + gif.Path); continue; }
            var (width, height, rgba) = PngRgba.Read(File.ReadAllBytes(Path.Combine(packDirectory, entry.Output)));
            if (width != gif.Image.Width || height != gif.Image.Height || !rgba.AsSpan().SequenceEqual(gif.ToRgba()))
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
    private static void ComparePictures(List<string> problems, string path, IReadOnlyList<SourcePicture> expected)
    {
        var (_, entries) = Nsep.Read(File.ReadAllBytes(path));
        if (entries.Count != expected.Count) { problems.Add($"{Path.GetFileName(path)} 항목 수가 다릅니다: {entries.Count}/{expected.Count}"); return; }
        // 순서까지 같아야 하며 좌표·크기·색 번호·투명을 비교한다.
        for (int i = 0; i < expected.Count; i++)
        {
            SourcePicture source = expected[i];
            NsepEntry entry = entries[i];
            IndexedImage image = IndexRle.Decode(entry.Payload, entry.Width, entry.Height);
            bool same = entry.Block == source.Block && entry.Frame == source.Frame && entry.XMin == source.XMin && entry.YMin == source.YMin
                && image.Width == source.Image.Width && image.Height == source.Image.Height
                && image.Opaque.AsSpan().SequenceEqual(source.Image.Opaque) && SameOpaqueIndices(image, source.Image);
            if (!same) problems.Add($"{Path.GetFileName(path)} {source.Block}:{source.Frame} 이 원본과 다릅니다.");
        }
    }

    /// <summary>불투명 칸의 색 번호가 같은지 비교한다. 투명 칸의 값은 뜻이 없다.</summary>
    private static bool SameOpaqueIndices(IndexedImage a, IndexedImage b)
    {
        for (int i = 0; i < a.Indices.Length; i++)
            if (a.Opaque[i] && a.Indices[i] != b.Indices[i]) return false;
        return true;
    }
}
