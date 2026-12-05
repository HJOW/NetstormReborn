using System.Buffers.Binary;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 보호 원본 밖의 실제 Windows FILE/TAFF와 같은 Template 수명을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>Native 소유 블록·현재 backing 파일·부분 I/O와 기존 값형 snapshot의 구분이다.</summary>
public sealed class DataManagerFileReadTests
{
    /// <summary>이번 검사만 생성하는 고유 Unicode 임시 폴더다.</summary>
    private static string Work()
    {
        string root = Path.Combine(Path.GetTempPath(), "Netstorm-DataManager-" + Guid.NewGuid().ToString("N"), "한글😀"); Directory.CreateDirectory(Path.Combine(root, "d")); return root;
    }
    /// <summary>35개 섹션 중 State 한 BYTE만 있는 독립 평문 입력이다.</summary>
    private static byte[] Image(byte state)
    {
        List<byte> bytes = [(byte)'F', 0xfe];
        // 모든 빈 섹션도 원문 길이WORD2를 실제 입력에 포함한다.
        for (int section = 0; section < 35; section++) { bytes.Add(section == 1 ? (byte)3 : (byte)2); bytes.Add(0); if (section == 1) bytes.Add(state); }
        return [.. bytes];
    }
    /// <summary>등록 metadata와 현재 backing payload를 따로 변경할 수 있는 독립 단일 TAFF다.</summary>
    private static byte[] Archive(byte[] payload)
    {
        byte[] raw = new byte[0x100 + payload.Length]; "TAFF v0.2\x1a"u8.CopyTo(raw); BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0x14), 1);
        BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(0x18), 2); BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0x1c), 0x2c); BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0x20), 0x40); BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0x28), 0x100);
        byte[] name = "d/map.fort\0"u8.ToArray(); BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0x24), 8 + name.Length); BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0x44), payload.Length); name.CopyTo(raw, 0x48);
        byte[] encrypted = payload.ToArray(); XorCipher.Apply(encrypted); encrypted.CopyTo(raw, 0x100); return raw;
    }
    /// <summary>Native 선택 시 값형 fallback을 호출하면 실패하며 나머지 실제 Template 경계를 명시한다.</summary>
    private static TemplateFileLoadHooks Effects() => new()
    {
        Read = _ => throw new IOException("Native reader의 값형 fallback 호출"),
        SameName = (first, second) => RawDataManagerSelection.CompareSectionNames(first, second) == 0,
        WrongName = () => throw new IOException("선택하지 않은 이름 진단"), ReadOnly = _ => false, TypeCount = () => 188,
        TooManyTypes = () => throw new IOException("선택하지 않은 TYPE 진단"), RejectFile = _ => throw new IOException("선택하지 않은 삭제 요청"), CurrentSlot = () => 9,
    };
    /// <summary>각 요청의 새 실제 FILE 소유자를 보관해 종료 뒤 반납/완료 플래그를 관찰한다.</summary>
    private static TemplateFileLoadHooks Bind(GameFileSystem files, List<WindowsBaseFileDevice> readers, TemplateFileLoadHooks? hooks = null)
        => DataManagerFileRead.Bind(hooks ?? Effects(), files, () => { var reader = new WindowsBaseFileDevice(); readers.Add(reader); return reader; });
    /// <summary>지정한 슬롯의 공개 manager 토큰이다.</summary>
    private static uint Token(CampaignTemplateStorage storage, int slot = 1) => BinaryPrimitives.ReadUInt32LittleEndian(storage.Headers.Span[(slot * 20)..]);

    /// <summary>미발견과 존재하는 빈 파일의 할당은 구분하고 둘 다 파싱/삭제 없이 정상 false로 정리한다.</summary>
    [Fact]
    public void MissingAndEmptyKeepDifferentAllocationsAndSameFalseTemplateResult()
    {
        string root = Work(); var files = new GameFileSystem(root, []);
        Assert.Null(DataManagerFileRead.ReadImage(files, "d/missing.fort", () => new WindowsBaseFileDevice())); File.WriteAllBytes(Path.Combine(root, "d", "empty.fort"), []);
        DataManagerFileAllocation empty = Assert.IsType<DataManagerFileAllocation>(DataManagerFileRead.ReadImage(files, "d/empty.fort", () => new WindowsBaseFileDevice())); Assert.Equal(0, empty.Length); Assert.Equal(4, empty.Storage.Length);
        int signatures = 0, rejects = 0; var readers = new List<WindowsBaseFileDevice>(); var storage = new CampaignTemplateStorage();
        var hooks = Bind(files, readers, Effects() with { TypeCount = () => { signatures++; return 188; }, RejectFile = _ => rejects++ });
        storage.LoadFile(1, new FortTemplate(), "d/missing.fort", hooks); Assert.Equal(0u, Token(storage)); Assert.Equal(0, storage.OwnedImages);
        storage.LoadFile(1, new FortTemplate(), "d/empty.fort", hooks); Assert.Equal(0u, Token(storage)); Assert.Equal(0, storage.OwnedImages); Assert.Equal(0, signatures); Assert.Equal(0, rejects);
        Assert.Equal(2, readers.Count); Assert.All(readers, reader => { Assert.Equal((nuint)0, reader.State.File); Assert.Equal((nuint)0, reader.State.Key); Assert.True(reader.ReadComplete); });
    }
    /// <summary>실제 현재 TAFF payload를 읽고 기존 Files.Read snapshot과 등록 metadata는 유지한다.</summary>
    [Fact]
    public void CurrentArchivePayloadChangesWithoutReplacingLegacySnapshot()
    {
        string root = Work(), path = Path.Combine(root, "one.tarc"); byte[] first = Image(11), second = Image(29); File.WriteAllBytes(path, Archive(first)); var files = GameFileSystem.Open(root); Assert.Equal(first, files.ReadAllBytes("d/map.fort"));
        File.WriteAllBytes(path, Archive(second)); var storage = new CampaignTemplateStorage(); var readers = new List<WindowsBaseFileDevice>(); storage.LoadFile(1, new FortTemplate(), "d/map.fort", Bind(files, readers));
        Assert.Equal(1, storage.OwnedImages); Assert.Equal(new byte[] { 29 }, storage.State(1).Bytes.ToArray()); Assert.Equal((0x46u, 1u), storage.FileHeader(1)); Assert.Equal(first, files.ReadAllBytes("d/map.fort"));
        Assert.All(readers, reader => { Assert.True(reader.ReadComplete); Assert.Equal((nuint)0, reader.State.File); Assert.Equal((nuint)0, reader.State.Key); }); File.Move(path, Path.Combine(root, "moved.tarc"));
    }
    /// <summary>선택 archive의 실제 열기 실패는 보조 디스크/미발견으로 바꾸지 않고 공개 manager 접두를 남긴다.</summary>
    [Fact]
    public void SelectedArchiveOpenFailureKeepsPublishedManagerWithoutSecondaryFallback()
    {
        string root = Work(), secondary = Work(), path = Path.Combine(root, "one.tarc"); byte[] image = Image(13); File.WriteAllBytes(path, Archive(image)); File.WriteAllBytes(Path.Combine(secondary, "d", "map.fort"), image); var files = GameFileSystem.Open(root, secondary); File.Move(path, Path.Combine(root, "moved.tarc"));
        var storage = new CampaignTemplateStorage(); var readers = new List<WindowsBaseFileDevice>(); int parses = 0;
        Assert.Throws<ColorCacheUnableToOpenException>(() => storage.LoadFile(1, new FortTemplate(), "d/map.fort", Bind(files, readers, Effects() with { TypeCount = () => { parses++; return 188; } })));
        Assert.NotEqual(0u, Token(storage)); Assert.Equal(1, storage.OwnedImages); Assert.Equal(0, parses); Assert.All(readers, reader => { Assert.Equal((nuint)0, reader.State.File); Assert.Equal((nuint)0, reader.State.Key); });
    }
    /// <summary>실제 암호 fread 부족은 parser 전에 실패하고 파일을 반납하며 다음 새 owner의 정상 읽기는 가능하다.</summary>
    [Fact]
    public void TruncatedEncryptedFileStopsBeforeParserAndReleasesCurrentFile()
    {
        string root = Work(), path = Path.Combine(root, "one.tarc"); byte[] image = Image(17), archive = Archive(image); File.WriteAllBytes(path, archive); var files = GameFileSystem.Open(root); File.WriteAllBytes(path, archive[..^3]);
        var storage = new CampaignTemplateStorage(); var readers = new List<WindowsBaseFileDevice>(); int parses = 0; var hooks = Bind(files, readers, Effects() with { TypeCount = () => { parses++; return 188; } });
        IOException failure = Assert.Throws<IOException>(() => storage.LoadFile(1, new FortTemplate(), "d/map.fort", hooks)); Assert.Equal("DataManager 전체읽기의 실제 부분 I/O", failure.Message); Assert.NotEqual(0u, Token(storage)); Assert.Equal(0, parses);
        Assert.Single(readers); Assert.False(readers[0].ReadComplete); Assert.Equal((nuint)0, readers[0].State.File); Assert.Equal((nuint)0, readers[0].State.Key); File.Move(path, Path.Combine(root, "short.tarc"));
        File.WriteAllBytes(path, archive); storage.Clear(1); storage.LoadFile(1, new FortTemplate(), "d/map.fort", hooks); Assert.Equal(new byte[] { 17 }, storage.State(1).Bytes.ToArray()); Assert.Equal(2, readers.Count); Assert.True(readers[1].ReadComplete);
    }
    /// <summary>정상 I/O 뒤 잘못된 이미지의 parser 실패는 이미 붙인 실제 Subscriber 노드를 보존한다.</summary>
    [Fact]
    public void CompleteIoMalformedImageKeepsParsedPrefix()
    {
        string root = Work(); File.WriteAllBytes(Path.Combine(root, "d", "map.fort"), [(byte)'F', 0xfe, 5, 0, 11, 13, 17, 8, 0]); var files = new GameFileSystem(root, []); var storage = new CampaignTemplateStorage(); var readers = new List<WindowsBaseFileDevice>();
        Assert.Throws<ArgumentOutOfRangeException>(() => storage.LoadFile(1, new FortTemplate(), "d/map.fort", Bind(files, readers))); Assert.NotEqual(0u, Token(storage)); Assert.Equal(1, storage.OwnedImages); Assert.Equal(new[] { "Subscriber" }, storage.SectionOrder(1)); Assert.Equal(new byte[] { 11, 13, 17 }, storage.Template(1).Section("Subscriber").ToArray()); Assert.All(readers, reader => { Assert.True(reader.ReadComplete); Assert.Equal((nuint)0, reader.State.File); });
    }
    /// <summary>선택된 Native 할당의 음수 길이/최소4 미만/논리 초과를 parser 전에 거부한다.</summary>
    [Theory]
    [InlineData(-1, 4)]
    [InlineData(0, 3)]
    [InlineData(5, 4)]
    public void InvalidWholeAllocationPreservesPublishedPrefix(int length, int physical)
    {
        var storage = new CampaignTemplateStorage(); int signatures = 0; var hooks = Effects() with { ReadWhole = _ => new() { Length = length, Storage = new byte[physical] }, TypeCount = () => { signatures++; return 188; } };
        Assert.Throws<ArgumentOutOfRangeException>(() => storage.LoadFile(1, new FortTemplate(), "d/map.fort", hooks)); Assert.NotEqual(0u, Token(storage)); Assert.Equal(1, storage.OwnedImages); Assert.Equal(0, signatures);
    }
    /// <summary>Memory/Span의 실제 부분 반환과 이후 정상 읽기에서도 누적 실패가 유지되는지 확인한다.</summary>
    [Fact]
    public void ActualMemoryAndSpanReadCompletionAccumulatesWithoutChangingRawBytes()
    {
        string root = Work(), path = Path.Combine(root, "d", "short.bin"); File.WriteAllBytes(path, [3, 5, 7]); var files = new GameFileSystem(root, []);
        // 두 실제 장치는 각각 Memory와 Span 경계를 선택하며 미작성 꼬리도 검증한다.
        foreach (bool span in new[] { false, true })
        {
            using var reader = new WindowsBaseFileDevice(); RawBaseFileEnvironment.OpenByPolicy(files, reader.State, Encoding.UTF8.GetBytes(path + '\0'), 0, 1, reader.IO); byte[] bytes = Enumerable.Repeat((byte)205, 5).ToArray();
            if (span) reader.IO.ReadSpan!(reader.State.File, bytes, 5, 1); else reader.IO.Read!(reader.State.File, bytes, 5, 1);
            Assert.Equal(new byte[] { 3, 5, 7, 205, 205 }, bytes); Assert.False(reader.ReadComplete); reader.IO.Seek!(reader.State.File, 0, 0); reader.IO.ReadSpan!(reader.State.File, bytes.AsSpan(0, 3), 3, 1); Assert.False(reader.ReadComplete);
        }
    }
}
