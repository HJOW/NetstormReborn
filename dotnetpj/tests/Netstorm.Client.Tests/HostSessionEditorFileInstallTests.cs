using System.Buffers.Binary;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 장부·작업 파일·등록/신규 자료를 단일 파일 설치 부모에서 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>기존 신규 자료 장면을 같은 실제 namespace/원문 파일 부모에서 재사용한다.</summary>
public sealed partial class HostSessionNewFortTests
{
    /// <summary>독립 입력 파일의35개 원문 섹션을 구성한다. 제품 출력에서 기대를 역산하지 않는다.</summary>
    private static byte[] EditorFileImage(uint subscriber, string name)
    {
        byte[] text = Encoding.Latin1.GetBytes(name), node = new byte[text.Length + 6];
        BinaryPrimitives.WriteUInt32LittleEndian(node, subscriber); BinaryPrimitives.WriteInt16LittleEndian(node.AsSpan(4), (short)text.Length); text.CopyTo(node, 6);
        List<byte> bytes = [(byte)'F', 0xfe];
        // State와 Subscriber 외 빈 섹션도 실제 길이WORD를 가진다.
        for (int index = 0; index < FortTemplate.SectionCount; index++)
        {
            byte[] payload = index == 0 ? node : index == 1 ? new byte[28] : [];
            if (index == 1) payload[17] = 2;
            ushort length = (ushort)(payload.Length + 2); bytes.Add((byte)length); bytes.Add((byte)(length >> 8)); bytes.AddRange(payload);
        }
        return [.. bytes];
    }

    /// <summary>실제 장부의 Resolve/Prepare와 현재 이름/Config를 같은 파일 장치에 조립한다.</summary>
    private static HostEditorFileInstallServices FileServices(Scene scene, Func<string> currentName, Action defaultName, List<string> logs)
    {
        scene.Config.Set("fortSpec", "{local.1}.fort"); string selected = "";
        var paths = new EditorFortFileDevices(scene.Workspace.Files, new GameFileSystem(scene.Temp.Source, []), scene.Config, new()
        {
            CurrentName = currentName, SelectFileSpec = () => selected = "fortSpec", FileSpecKey = () => selected,
            Resolve = scene.Workspace.Resolve, Prepare = path => { scene.Workspace.Prepare(path); },
        });
        return new()
        {
            Workspace = scene.Workspace, Paths = paths, Types = scene.Snapshot.Surface.Storage.Types,
            Load = new()
            {
                WrongName = () => throw new IOException("예상 밖 실제 파일명 진단"), TooManyTypes = () => throw new IOException("예상 밖 TYPE 진단"),
                RejectFile = scene.Workspace.Files.Delete,
            },
            Registration = scene.Registration, Snapshot = scene.Snapshot, Sp = scene.Sp, CoreSeed = scene.Seed,
            Translate = key => key, SetConfig = (key, value) => scene.Config.Set(key, value), Title = scene.Title,
            IsDefaultName = () => string.Equals(currentName(), "default", StringComparison.OrdinalIgnoreCase) ? 1 : 0,
            DefaultName = defaultName, Log = (level, text) => { Assert.Equal(29, level); logs.Add(text); },
        };
    }

    /// <summary>부재 파일은 새 manager/실제 자료 뒤에만 alternate1과 Subscriber 꼬리를 완성한다.</summary>
    [Fact]
    public void MissingFileCreatesActualDataBeforeSettingAlternateAndLoadingSubscriber()
    {
        using var scene = new Scene(true, manager: false); var logs = new List<string>();
        var effects = FileServices(scene, () => "new", () => throw new IOException("부재 파일의 기본 이름 미선택"), logs);
        scene.Session.InstallEditorFortFile(effects);
        Assert.Equal(1u, scene.Session.EditorAlternate); Assert.Equal(731u, scene.Session.WorldGlobals.MySubscriber);
        Assert.Equal("Unnamed", scene.Config.Configuration.Get("fort.mySubHandle")); Assert.Equal(3, scene.Titles);
        Assert.Equal(120, scene.Section("Territory").Length); Assert.Equal(4, scene.Section("Money").Length);
        Assert.Equal(0f, BitConverter.UInt32BitsToSingle(scene.Session.Sp.Get(1))); Assert.Equal(new uint[] { 1, 1 }, scene.Session.PlayerTemplateMarks);
        Assert.True(File.Exists(scene.Path)); Assert.NotEmpty(scene.Workspace.Read("new.fort")!); Assert.Empty(logs); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>기존 파일은 실제 이관/읽기만 선택하고 신규 SP/Core/seed 효과 없이 현재 Subscriber를 읽는다.</summary>
    [Fact]
    public void ExistingFilePreservesSourceAndSkipsNewData()
    {
        using var scene = new Scene(true, manager: false); var logs = new List<string>(); byte[] original = EditorFileImage(244, "Loaded");
        string source = scene.Temp.Seed("new.fort", original); byte[] core = scene.Session.Gameplay.CoreData.Current.ToArray();
        scene.Session.InstallEditorFortFile(FileServices(scene, () => "new", () => throw new IOException("유효 파일의 기본 이름 미선택"), logs));
        Assert.Equal(0u, scene.Session.EditorAlternate); Assert.Equal(244u, scene.Session.WorldGlobals.MySubscriber); Assert.Equal(2, scene.Titles);
        Assert.Equal("Loaded", scene.Config.Configuration.Get("fort.mySubHandle")); Assert.Equal(750f, BitConverter.UInt32BitsToSingle(scene.Session.Sp.Get(1)));
        Assert.Equal(core, scene.Session.Gameplay.CoreData.Current.ToArray()); Assert.Equal(0xface0099u, scene.Seed.Value);
        Assert.Equal(original, File.ReadAllBytes(source)); Assert.NotEqual(original, File.ReadAllBytes(scene.Path));
        Assert.Equal(new uint[] { 1 }, scene.Session.PlayerTemplateMarks); Assert.Empty(logs); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>손상된 다른 이름은 현재 기본 이름으로 다시 선택하고 그 실제 유효 파일을 읽는다.</summary>
    [Fact]
    public void InvalidNamedFileSelectsActualValidDefaultWithoutCreatingNewData()
    {
        using var scene = new Scene(true, manager: false); var logs = new List<string>(); string name = "bad"; int defaults = 0;
        byte[] corrupt = [1, 2, 3], original = EditorFileImage(411, "Fallback");
        string bad = scene.Temp.Seed("bad.fort", corrupt), good = scene.Temp.Seed("default.fort", original);
        var effects = FileServices(scene, () => name, () => { defaults++; name = "default"; }, logs);
        scene.Session.InstallEditorFortFile(effects);
        Assert.Equal(1, defaults); Assert.Equal("default", name); Assert.Equal(411u, scene.Session.WorldGlobals.MySubscriber);
        Assert.Equal(0u, scene.Session.EditorAlternate); Assert.Equal(750f, BitConverter.UInt32BitsToSingle(scene.Session.Sp.Get(1)));
        Assert.Equal(new[] { "Game file was invalid.\n" }, logs); Assert.Equal(corrupt, File.ReadAllBytes(bad)); Assert.Equal(original, File.ReadAllBytes(good));
        Assert.False(scene.Workspace.Files.PathExists("bad.fort")); Assert.True(scene.Workspace.Files.PathExists("default.fort")); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>손상된 기본 작업본을 지운 뒤 완료 장부가 원본 재복사를 막고 같은 이름의 신규 자료로 진행한다.</summary>
    [Fact]
    public void InvalidDefaultIsNotReimportedAfterDeletion()
    {
        using var scene = new Scene(true, manager: false); var logs = new List<string>(); int defaults = 0; byte[] corrupt = [7, 8, 9];
        string source = scene.Temp.Seed("default.fort", corrupt);
        var effects = FileServices(scene, () => "default", () =>
        {
            // 제품의 재시도 상한이 아니라 검사 입력이 같은 손상 원본의 재선택을 실패로 알린다.
            if (++defaults != 1) throw new IOException("완료 장부 뒤 손상 원본 재이관");
        }, logs);
        scene.Session.InstallEditorFortFile(effects);
        Assert.Equal(1, defaults); Assert.Equal(1u, scene.Session.EditorAlternate); Assert.Equal(731u, scene.Session.WorldGlobals.MySubscriber);
        Assert.Equal(new[] { "Game file was invalid.\n", "Killing game file.\n" }, logs); Assert.Equal(corrupt, File.ReadAllBytes(source));
        Assert.NotEqual(corrupt, scene.Workspace.Read("default.fort")); Assert.Equal(120, scene.Section("Territory").Length); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>신규 자료의 번역 실패는 실제 앞선 manager/State 통지 파일만 남기고 alternate는 아직0이다.</summary>
    [Fact]
    public void NewDataFailureKeepsInitialManagerAndFileWithoutSettingAlternate()
    {
        using var scene = new Scene(true, manager: false); var logs = new List<string>();
        var effects = FileServices(scene, () => "new", () => throw new IOException("미선택 기본 이름"), logs)
            with { Translate = _ => throw new IOException("신규 자료 번역 중단") };
        Assert.Throws<IOException>(() => scene.Session.InstallEditorFortFile(effects));
        Assert.Equal(0u, scene.Session.EditorAlternate); Assert.Equal(uint.MaxValue, scene.Session.WorldGlobals.MySubscriber);
        Assert.True(File.Exists(scene.Path)); Assert.Empty(scene.Section("Subscriber")); Assert.Equal(new uint[] { 1 }, scene.Session.PlayerTemplateMarks);
        Assert.Equal(750f, BitConverter.UInt32BitsToSingle(scene.Session.Sp.Get(1))); Assert.Equal(0xface0099u, scene.Seed.Value); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>최종 제목 실패는 이미 기록한 alternate1·자료·읽은 Subscriber를 되돌리지 않는다.</summary>
    [Fact]
    public void FinalTitleFailurePreservesAlternateAndCompletedData()
    {
        using var scene = new Scene(true, manager: false); var logs = new List<string>(); int titles = 0;
        var effects = FileServices(scene, () => "new", () => throw new IOException("미선택 기본 이름"), logs)
            with { Title = () => { if (++titles == 3) throw new IOException("최종 제목 중단"); } };
        Assert.Throws<IOException>(() => scene.Session.InstallEditorFortFile(effects));
        Assert.Equal(3, titles); Assert.Equal(1u, scene.Session.EditorAlternate); Assert.Equal(731u, scene.Session.WorldGlobals.MySubscriber);
        Assert.Equal(120, scene.Section("Territory").Length); Assert.Equal(4, scene.Section("Money").Length); Assert.True(File.Exists(scene.Path));
        Assert.Equal("Unnamed", scene.Config.Configuration.Get("fort.mySubHandle")); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>실제 Session 반납 뒤 파일 부모를 재사용하거나 작업 파일을 새로 만들 수 없다.</summary>
    [Fact]
    public void ReleasedSessionRejectsInstallBeforePreparingFile()
    {
        using var scene = new Scene(true, manager: false); var logs = new List<string>();
        var effects = FileServices(scene, () => "new", () => throw new IOException("미선택 기본 이름"), logs);
        scene.Session.ReleasePlayerRecordViews(); Assert.Throws<InvalidOperationException>(() => scene.Session.InstallEditorFortFile(effects));
        Assert.False(File.Exists(scene.Path)); Assert.Equal(0u, scene.Session.EditorAlternate); Assert.Empty(logs);
    }
}
