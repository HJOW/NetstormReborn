using Netstorm.Assets;
using Netstorm.Core.Original;

// 실제 임시 disk 속성과 보호 TAFF 목록으로 readonly 검색 우선순위를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>읽기 전용 판정의 경로 고리·disk 우선순위·archive 반환·원문 실패 위치를 확인한다.</summary>
public sealed class BaseFileReadOnlyTests
{
    /// <summary>기본 disk가 먼저 열리고 없으면 보조 disk의 실제 속성을 읽으며 내용은 바꾸지 않는다.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void DiskOrderAndActualAttribute(bool secondary, bool readOnly)
    {
        using var temp = new EditorTempRoot(); string target = secondary ? Path.Combine(temp.Work, "d/test.fort") : temp.Seed("d/test.fort", [0x71]);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!); File.WriteAllBytes(target, [0x71]);
        if (readOnly) File.SetAttributes(target, FileAttributes.ReadOnly);
        var files = new GameFileSystem(temp.Source, [], temp.Work); int before = files.FileNameOwner.Index;
        Assert.Equal(readOnly, RawBaseFileReadOnly.Read(files, @"\d\test.fort"));
        Assert.Equal((before + (secondary ? 3 : 2)) % 10, files.FileNameOwner.Index); Assert.Equal(new byte[] { 0x71 }, File.ReadAllBytes(target));
        Assert.Equal(readOnly, RawBaseFileReadOnly.Read(files, target + "\0ignored"));
    }

    /// <summary>기본 TAFF가 보조 disk보다 먼저 readonly를 반환하며 archive의 실제 내용을 읽을 필요가 없다.</summary>
    [Fact]
    public void PrimaryArchivePrecedesSecondaryDisk()
    {
        using var temp = new EditorTempRoot(); var actual = GameFileSystem.Open(GameDataLocator.FindDataDirectory()!);
        string name = actual.Archives[0].Entries.First().Name;
        string secondary = Path.Combine(temp.Work, GameFileSystem.NormalizePath(name)); Directory.CreateDirectory(Path.GetDirectoryName(secondary)!); File.WriteAllBytes(secondary, [0x73]);
        var files = new GameFileSystem(temp.Source, actual.Archives, temp.Work); int before = files.FileNameOwner.Index;
        Assert.True(RawBaseFileReadOnly.Read(files, name)); Assert.Equal((before + 2) % 10, files.FileNameOwner.Index);
        Assert.Equal(new byte[] { 0x73 }, File.ReadAllBytes(secondary));
    }

    /// <summary>빈 이름은 고리 작성 전에, 실제 경로 부재는 두 검색 뒤에 원문 진단으로 실패한다.</summary>
    [Fact]
    public void MissingAndEmptyNamesDoNotBecomeWritable()
    {
        using var temp = new EditorTempRoot(); var files = new GameFileSystem(temp.Source, [], temp.Work); int before = files.FileNameOwner.Index;
        Assert.Contains("1152", Assert.Throws<InvalidOperationException>(() => RawBaseFileReadOnly.Read(files, "")).Message);
        Assert.Equal(before, files.FileNameOwner.Index);
        Assert.Contains("1156", Assert.Throws<InvalidOperationException>(() => RawBaseFileReadOnly.Read(files, "missing.fort")).Message);
        Assert.Equal((before + 3) % 10, files.FileNameOwner.Index);
        Assert.Contains("1166", Assert.Throws<InvalidOperationException>(() => RawBaseFileReadOnly.Read(files, Path.Combine(temp.Root, "absent.fort"))).Message);
    }
}
