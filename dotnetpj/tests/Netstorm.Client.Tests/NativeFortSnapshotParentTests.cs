using System.Buffers.Binary;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using static Netstorm.Client.Tests.TemplateStorageTestSupport;

// 같은 장기 owner/실제 원문 부모와 보호된 실제 작업 파일의 저장 결과를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>전체 부모·Mission 수명·Badges·Notify의 실제 연결을 확인한다.</summary>
public sealed partial class NativeFortSnapshotTests
{
    /// <summary>실제 장기 State와 격리 파일 장치를 하나의 저장 장면에 보관한다.</summary>
    private sealed class ParentScene : IDisposable
    {
        /// <summary>같은 Template9·seed·장부를 소유한다.</summary>
        public readonly ClientStateResources State = new();
        /// <summary>Game/Pool/TYPE의 같은 실제 자료다.</summary>
        public readonly Scene Data;
        /// <summary>모든 파일은 이 임시 작업 루트 안에서만 쓴다.</summary>
        public readonly string Root = Path.Combine(Path.GetTempPath(), "netstorm-snapshot-" + Guid.NewGuid().ToString("N"));
        /// <summary>보호 경로와 분리한 실제 작업 writer다.</summary>
        public readonly EditorFiles Files;
        /// <summary>같은 장기 게임 난수다.</summary>
        public readonly GameRandom Random = new(0x12345678);
        /// <summary>같은 seed/재시드 장치이며 생성 중에는 시각을 읽지 않는다.</summary>
        public readonly ClientSpGlobals Sp;
        /// <summary>실제 Guide Runtime의 현재 슬롯이다. null은 실제 현재 미션 부재다.</summary>
        public GuideMissionRuntime? Mission;
        /// <summary>기존 본체가 사용하는 실제 장치 묶음이다.</summary>
        public readonly NativeFortSnapshotDevices Devices;
        /// <summary>전체 검사 대상이다.</summary>
        public readonly NativeFortSnapshot Save;
        /// <summary>명시 State/Territory 자료와 물리 writer를 준비하며 모드/loaded를 합성하지 않는다.</summary>
        public ParentScene()
        {
            Directory.CreateDirectory(Root);
            Files = new(Path.Combine(Root, "work"), [Path.Combine(Root, "protected")]);
            Directory.CreateDirectory(Files.RootPath);
            Data = new(resources: State);
            FortTemplate fort = EmptyFort(); SetSection(fort, "State", new byte[28]); SetSection(fort, "Territory", new byte[120]);
            State.Templates.Install(1, fort, "snapshot.fort");
            Sp = new(Random, new(), new(), () => throw new IOException("post 자연 반환의 시각 조회 금지"));
            Devices = new(State, Sp, Files, NativeFortMissionSave.Make(() => Mission));
            Save = new(Data.Surface, State.Templates, _ => 0, bytes => bytes.Fill(0xa5), Devices);
        }
        /// <summary>이 장면이 만든 정확한 임시 루트만 검증 후 지운다.</summary>
        public void Dispose()
        {
            string resolved = Path.GetFullPath(Root);
            if (!Path.GetFileName(resolved).StartsWith("netstorm-snapshot-", StringComparison.Ordinal)
                || Path.GetDirectoryName(resolved) != Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath())))
                throw new InvalidOperationException("검사 임시 루트 정체성 부족");
            Directory.Delete(resolved, recursive: true);
        }
    }
    /// <summary>실제 Guide가 명시 스크립트 입력에서 만든 Runtime을 반환한다. 월드 적재를 주장하지 않는다.</summary>
    private static GuideMissionRuntime MissionRuntime(string name = "one")
    {
        ConfigInterface configuration = new(path => path.Equals("d\\setup.cfg", StringComparison.OrdinalIgnoreCase)
            ? Encoding.Latin1.GetBytes("currentLanguage=\"english\"\r\nmissionSpec=\"{local.1}.{currentLanguage}\"\r\n") : null);
        configuration.Startup(new());
        var players = new PlayerParticipation(new byte[9 * PlayerParticipation.PlayerStride], new uint[81], new byte[9], new(), new());
        GuideMissionRuntime? created = null;
        var guide = new GuideMissionOwner(configuration, new(), new(), players, new(), new(), new(), new()
        {
            Created = runtime => created = runtime, ReleaseFortRequest = () => { }, SetAllowAll = _ => { },
        });
        guide.Begin(name, source: _ => Encoding.Latin1.GetBytes("missionType=\"battle\"\r\n"));
        Assert.Same(created, guide.Runtime); return created!;
    }
    /// <summary>원본 전체 순서가 실제 섹션과 파일로 이어지고 Fort/Battle의 차이를 유지한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CompleteParentWritesActualFileWithSameOwners(bool fort)
    {
        using var scene = new ParentScene(); scene.Data.Surface.Storage.OwnerMode.Fort = fort;
        scene.Data.Surface.Storage.OwnerMode.Battle = !fort;
        if (fort) { byte[] state = new byte[28]; state[17] = 1; scene.State.Templates.InitializeState(1, state); }
        scene.Mission = MissionRuntime(); scene.Mission.State.Sequence = 0x12345678; scene.Mission.State.Flags = 0x87654321;
        BinaryPrimitives.WriteUInt32LittleEndian(scene.State.FortBadges.Records().Slice(216, 4), 257);
        byte[] badges = scene.State.FortBadges.Records().ToArray(); uint before = scene.Random.State();
        if (fort) scene.Save.Fort(1); else scene.Save.Battle(1);
        Assert.True(File.Exists(Path.Combine(scene.Files.RootPath, "snapshot.fort")));
        FortTemplate file = FortTemplate.ReadSections(File.ReadAllBytes(Path.Combine(scene.Files.RootPath, "snapshot.fort")));
        Assert.Equal(new byte[] { 0 }, file.Section("Technology").ToArray()); Assert.Equal(new byte[] { 0 }, file.Section("Deck").ToArray());
        Assert.Equal(fort ? 753 : 0, file.Section("TypeNames").Length);
        Assert.Equal(new byte[] { 3, 0, (byte)'o', (byte)'n', (byte)'e', 0x78, 0x56, 0x34, 0x12, 0x21, 0x43, 0x65, 0x87 }, file.Section("Mission").ToArray());
        Assert.Equal(fort ? new byte[] { 1, 71, 1 } : [], file.Section("Badges").ToArray());
        Assert.Equal(120, file.Section("Territory").Length); Assert.Empty(file.Section("CoreData").ToArray());
        Assert.Equal(AdvanceRandom(before), scene.Random.State()); Assert.Equal(badges, scene.State.FortBadges.Records().ToArray());
        Assert.Equal(0u, scene.State.Templates.SerializationGlobals.LoadingDepth);
        Assert.False(scene.Data.Game.Borrowed()); Assert.False(scene.Data.Surface.Storage.Borrowed());
    }
    /// <summary>실제같은28개장부의현재count만읽고수량DWORD를BYTE로저장하되원장부는변경하지않는다.</summary>
    [Fact]
    public void BadgesWritesSameActualRecordsWithoutResettingOrCreatingPlayers()
    {
        using var scene = new ParentScene();
        BinaryPrimitives.WriteUInt32LittleEndian(scene.State.FortBadges.Records().Slice(216, 4), 257);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.State.FortBadges.Records().Slice(220 + 216, 4), uint.MaxValue);
        byte[] before = scene.State.FortBadges.Records().ToArray();
        scene.Save.Badges(1, scene.State.FortBadges);
        Assert.Equal(new byte[] { 2, 71, 1, 72, 255 }, Saved(scene.Data, "Badges"));
        Assert.Equal(before, scene.State.FortBadges.Records().ToArray());
    }
    /// <summary>이름 getter는같은원시버퍼를반환하며길이쓰기후변경은원래길이의payload에반영된다.</summary>
    [Fact]
    public void MissionUsesSameCStringAndReadsFieldsAfterNameWrites()
    {
        GuideMissionRuntime runtime = MissionRuntime(); FortMissionSaveHooks hooks = NativeFortMissionSave.Make(() => runtime);
        byte[] name = hooks.Name!()!; Assert.Same(name, hooks.Name()); List<byte> bytes = [];
        hooks.Write = (_, part) =>
        {
            bytes.AddRange(part.ToArray());
            if (bytes.Count == 2) { name[0] = (byte)'z'; name[1] = 0; runtime.State.Sequence = 5; runtime.State.Flags = 7; }
        };
        RawFortMissionSave.SaveFortMission(1, hooks);
        Assert.Equal(new byte[] { 3, 0, (byte)'z', 0, (byte)'e', 5, 0, 0, 0, 7, 0, 0, 0 }, bytes);
        Assert.Equal("z\0e", runtime.Init.Name); // 다른 이름 소비자도 같은 현재 원시 바이트를 읽는다.
    }
    /// <summary>현재Runtime의부재는이름/필드를선택하지않으며선택토큰의수명이끝나면앞선쓰기를보존한다.</summary>
    [Fact]
    public void MissionExpiresAfterSequenceWriteWithoutInventingFlags()
    {
        GuideMissionRuntime? runtime = MissionRuntime(); runtime.State.Sequence = 5;
        FortMissionSaveHooks hooks = NativeFortMissionSave.Make(() => runtime); List<byte> bytes = [];
        hooks.Write = (_, part) => { bytes.AddRange(part.ToArray()); if (bytes.Count == 9) runtime = null; };
        Assert.Throws<InvalidOperationException>(() => RawFortMissionSave.SaveFortMission(1, hooks));
        Assert.Equal(new byte[] { 3, 0, (byte)'o', (byte)'n', (byte)'e', 5, 0, 0, 0 }, bytes);
        RawFortMissionSave.SaveFortMission(1, hooks); Assert.Equal(9, bytes.Count);
    }
    /// <summary>파일저장억제는이미지생성뒤원문의현재readonly/숨김표에서판정한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NotifyUsesActualReadonlyAndHiddenPlayerOwners(bool hidden)
    {
        using var scene = new ParentScene(); scene.Data.Game.Player.BattleOwner = 1;
        if (hidden) scene.Data.Game.BattleOptions[0x3f] = 1; else scene.State.ReadOnlyForts.Value = 1;
        scene.Save.Notify(1);
        Assert.False(File.Exists(Path.Combine(scene.Files.RootPath, "snapshot.fort")));
        Assert.Equal(0u, scene.State.Templates.SerializationGlobals.LoadingDepth);
    }
    /// <summary>이미지진단의정상복귀뒤바뀐같은readonlyDWORD를읽으며저장전사본으로판정하지않는다.</summary>
    [Fact]
    public void NotifyReadsReadonlyAgainAfterReturningImageAssertion()
    {
        using var scene = new ParentScene();
        scene.Data.Surface.Storage.Types.AddRange(Enumerable.Range(0, 68).Select(_ => new OriginalTypeRecord()));
        int assertions = 0;
        scene.Data.Assertion = (text, file, line) =>
        {
            Assert.Equal("numTypes < 256", text); Assert.Equal(@"\Ns\O\Template.cpp", file); Assert.Equal(0xdau, line);
            assertions++; scene.State.ReadOnlyForts.Value = 1;
        };
        scene.Save.Notify(1);
        Assert.Equal(1, assertions); Assert.False(File.Exists(Path.Combine(scene.Files.RootPath, "snapshot.fort")));
    }
    /// <summary>mine header의원문자연반환에는파일장치를요구하지않는다.</summary>
    [Fact]
    public void NotifyMineReturnsWithoutRequiringWholeSnapshotDevices()
    {
        var scene = new Scene(false);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Templates.Headers.Span.Slice(20 + 8, 4), 1);
        scene.Save.Notify(1); Assert.True(scene.Game.PlayerRecords.Records.IsEmpty);
    }
    /// <summary>최초manager선행관문과미선택두모드에서는파일/Guide장치가필요없다.</summary>
    [Fact]
    public void CurrentWrapperDoesNotSelectMissingDevicesBeforeOriginalModeGates()
    {
        var scene = new Scene(false); scene.Templates.Clear(1); scene.Save.Current(true);
        scene.Surface.Storage.OwnerMode.Battle = false; scene.Save.Current(false);
        Assert.False(scene.Game.Borrowed()); Assert.True(scene.Game.PlayerRecords.Records.IsEmpty);
    }
    /// <summary>첫Battle Notify의정상복귀가바꾼현재owner/모드를두번째Fort가원래위치에서다시읽는다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CurrentWrapperReadsOwnerAndModeAgainAfterBattleNotify(bool onlyIfPresent)
    {
        using var scene = new ParentScene(); scene.Data.Surface.Storage.Links.Mission = true; int assertions = 0;
        scene.Data.Assertion = (text, _, line) =>
        {
            Assert.Equal("!inMission", text); Assert.Equal(0x1c6u, line); assertions++;
            scene.Data.Surface.Storage.Links.Mission = false;
            FortTemplate second = EmptyFort(); SetSection(second, "State", new byte[28]); SetSection(second, "Territory", new byte[120]);
            scene.State.Templates.Install(2, second, "second.fort"); scene.Data.Game.Player.TemplateOwner = 2;
            scene.Data.Surface.Storage.OwnerMode.Fort = true;
        };
        scene.Save.Current(onlyIfPresent);
        Assert.Equal(1, assertions); Assert.Equal(2u, scene.Data.Game.Player.TemplateOwner);
        Assert.True(File.Exists(Path.Combine(scene.Files.RootPath, "snapshot.fort")));
        Assert.True(File.Exists(Path.Combine(scene.Files.RootPath, "second.fort")));
        Assert.Equal(AdvanceRandom(AdvanceRandom(0x12345678)), scene.Random.State());
    }
    /// <summary>Mission 하위누락은Technology/Deck/Objects/Territory/Money뒤에서실패하며파일을만들지않는다.</summary>
    [Fact]
    public void BattleMissingMissionGetterKeepsEarlierWholeParentEffects()
    {
        using var scene = new ParentScene();
        var devices = new NativeFortSnapshotDevices(scene.State, scene.Sp, scene.Files, new());
        var save = new NativeFortSnapshot(scene.Data.Surface, scene.State.Templates, _ => 0, devices: devices);
        Assert.Throws<InvalidOperationException>(() => save.Battle(1));
        Assert.Equal(4, Saved(scene.Data, "Money").Length); Assert.Empty(Saved(scene.Data, "Mission"));
        Assert.Equal(new byte[] { 2 }, Saved(scene.Data, "Terr19")); Assert.Equal(120, Saved(scene.Data, "Territory").Length);
        Assert.False(File.Exists(Path.Combine(scene.Files.RootPath, "snapshot.fort")));
    }
}
