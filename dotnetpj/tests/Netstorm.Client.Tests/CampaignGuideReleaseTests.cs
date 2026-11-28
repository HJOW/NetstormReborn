using System.Buffers.Binary;
using System.Text;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 Client 저장소/등록 Config/Guide 슬롯을 같은 반납 부모에서 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>World 없는 원문 분기·예외 unwind·기본 Mission 분기와 현재 자료 수명을 검증한다.</summary>
public sealed class CampaignGuideReleaseTests
{
    /// <summary>World 없는 미초기화 기록/비NULL brain을 가짜 빈 Player로 대체하지 않고 선행 쓰기와 기본 반납을 보존한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MissingWorldBrainOwnerFailsAfterResetsAndReleasesBase(bool initialized)
    {
        var (surface, config, owner) = Scene(initialized: initialized); var runtime = owner.Runtime!;
        if (initialized) BinaryPrimitives.WriteUInt32LittleEndian(surface.Gameplay.PlayerRecords.Records.Span.Slice(180 + 0xb0, 4), 0x54321);
        var tutorial = new TutorialMissionReleaseGlobals { MissionNumber = 9 };
        var error = Assert.Throws<InvalidOperationException>(() => CampaignGuideRelease.Release(surface, new(), config, owner, new uint[256], tutorial));
        Assert.Contains(initialized ? "비NULL brain" : "미초기화", error.Message);
        Assert.Equal(0, surface.Gameplay.DenySalvageBox.Value); Assert.Equal(0, surface.Gameplay.DenyAscendBox.Value); Assert.Equal(0u, tutorial.MissionNumber); Assert.Equal(0, runtime.Gate.Stage);
        Assert.Null(owner.Script); Assert.Null(owner.Runtime); Assert.Equal(0u, owner.WorldMissionToken.Value); Assert.False(surface.Storage.Links.Mission); Assert.Equal("0", config.Configuration.Get("global.inMission"));
        if (initialized) Assert.Equal(0x54321u, BinaryPrimitives.ReadUInt32LittleEndian(surface.Gameplay.PlayerRecords.Records.Span.Slice(180 + 0xb0, 4)));
    }
    /// <summary>파일/곡/시계를 열지 않는 실제 Config와 현재 미션 소유자를 만든다.</summary>
    private static (ClientSurfaceGlobals Surface, ConfigInterface Config, CampaignGuideMissionStorage Owner) Scene(string type = "Tutorial", bool initialized = true)
    {
        var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["d\\setup.cfg"] = Encoding.Latin1.GetBytes("DataDir=\"\\D\"\r\ncurrentLanguage=\"english\"\r\nmissionSpec=\"{DataDir}\\{local.1}.{currentLanguage}\"\r\n"),
            ["\\D\\one.english"] = Encoding.Latin1.GetBytes("missionType=\"" + type + "\"\r\n"),
        };
        var config = new ConfigInterface(path => files.GetValueOrDefault(path)); config.Startup(new ConfigInterface.StartupOptions());
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new()); var surface = new ClientSurfaceGlobals(game, new(local), new(), () => throw new InvalidOperationException("Guide 반납에서 시계 조회"));
        if (initialized) game.PlayerRecords.Initialize((owner, mask) => game.PlayerRecords.Alliances[owner * 9 + owner] = mask);
        var store = new CampaignGuideMissionStorage(); store.Script = GuideMissionScriptLifetime.CreateWithMode(config, "one", value => surface.Storage.Links.Mission = value);
        store.Runtime = GuideMissionRuntime.Create(store.Script, 7, 9, ref store.LastSaveToken); store.WorldMissionToken.Value = store.Runtime.SaveToken;
        game.DenySalvageBox.Value = int.MinValue; game.DenyAscendBox.Value = 0x12345678;
        store.Runtime.Gate.TutorialNumber = 5; store.Runtime.Gate.Stage = 66; store.Runtime.Gate.StageDirty = 1; return (surface, config, store);
    }
    /// <summary>실제 여덟 NULL brain을 방문하고 같은 제한/번호/Guide/Native 모드/Config를 정리하며 마지막 허용 칸과 다른 전환은 보존한다.</summary>
    [Fact]
    public void GuidedReleaseWithoutWorldUsesCurrentStorageAndConfigOrder()
    {
        var (surface, config, owner) = Scene(); var queue = new ClientStateTransitionQueue(); var unrelated = new ClientDialogAction { Command = "Other" }; queue.Post(unrelated);
        var runtime = owner.Runtime!; var request = new MissionFortLoadRequest { Fort = "One" }; owner.Request = request;
        var tutorial = new TutorialMissionReleaseGlobals { MissionNumber = 7 }; uint[] restrictions = Enumerable.Repeat(0xdeadbeefu, 256).ToArray(); int changes = 0;
        config.OnChanged = () => { changes++; Assert.Null(owner.Script); Assert.Null(owner.Runtime); Assert.Equal(0u, owner.WorldMissionToken.Value); Assert.False(surface.Storage.Links.Mission); };
        CampaignGuideRelease.Release(surface, queue, config, owner, restrictions, tutorial);
        Assert.Equal(1, changes); Assert.Equal("0", config.Configuration.Get("global.inMission")); Assert.Null(config.Configuration.Get("mission.fileName"));
        Assert.Equal(0, surface.Gameplay.DenySalvageBox.Value); Assert.Equal(0, surface.Gameplay.DenyAscendBox.Value); Assert.Equal(0u, tutorial.MissionNumber);
        Assert.Equal(0u, runtime.Gate.TutorialNumber); Assert.Equal(0, runtime.Gate.Stage); Assert.Equal(0u, runtime.Gate.StageDirty);
        Assert.All(restrictions[..255], value => Assert.Equal(0u, value)); Assert.Equal(0xdeadbeefu, restrictions[255]);
        Assert.Null(owner.Request); Assert.Equal("One", request.Fort); Assert.Same(unrelated, queue.Take()); Assert.Equal(1u, owner.LastSaveToken);
    }
    /// <summary>허용 표 실패는 먼저 취소한 요청과 기본 반납을 보존하되 제한/번호/AI를 앞당기지 않는다.</summary>
    [Fact]
    public void AllowTableFailureUnwindsBaseAfterCancelWithoutResettingGlobals()
    {
        var (surface, config, owner) = Scene(); var runtime = owner.Runtime!; var queue = new ClientStateTransitionQueue(); queue.Post(new() { Command = "LoadMissionFort" }); owner.Request = new();
        var tutorial = new TutorialMissionReleaseGlobals { MissionNumber = 9 };
        Assert.Throws<ArgumentException>(() => CampaignGuideRelease.Release(surface, queue, config, owner, new uint[254], tutorial));
        Assert.False(queue.Pending); Assert.Null(owner.Request); Assert.Null(owner.Script); Assert.Null(owner.Runtime); Assert.Equal(0u, owner.WorldMissionToken.Value);
        Assert.False(surface.Storage.Links.Mission); Assert.Equal("0", config.Configuration.Get("global.inMission"));
        Assert.Equal(int.MinValue, surface.Gameplay.DenySalvageBox.Value); Assert.Equal(9u, tutorial.MissionNumber); Assert.Equal(66, runtime.Gate.Stage);
    }
    /// <summary>World 없는 비NULL brain은 가짜 해제/빈 Player로 통과시키지 않고 선행 전역 쓰기와 기본 반납을 남긴다.</summary>
    [Fact]
    public void NonNullBrainWithoutWorldFailsAfterResetsAndStillReleasesBase()
    {
        var (surface, config, owner) = Scene(); var runtime = owner.Runtime!;
        BinaryPrimitives.WriteUInt32LittleEndian(surface.Gameplay.PlayerRecords.Records.Span.Slice(3 * 180 + 0xb0, 4), 0x81234567);
        var tutorial = new TutorialMissionReleaseGlobals { MissionNumber = 9 };
        var error = Assert.Throws<InvalidOperationException>(() => CampaignGuideRelease.Release(surface, new(), config, owner, new uint[256], tutorial));
        Assert.Contains("비NULL brain", error.Message); Assert.Equal(0, surface.Gameplay.DenySalvageBox.Value); Assert.Equal(0u, tutorial.MissionNumber); Assert.Equal(0, runtime.Gate.Stage);
        Assert.Equal(0x81234567u, BinaryPrimitives.ReadUInt32LittleEndian(surface.Gameplay.PlayerRecords.Records.Span.Slice(3 * 180 + 0xb0, 4)));
        Assert.Null(owner.Script); Assert.Null(owner.Runtime); Assert.Equal("0", config.Configuration.Get("global.inMission"));
    }
    /// <summary>미초기화 Player 저장소는 실제9기록으로 간주하지 않으며 본문 실패에도 기본 Config를 반납한다.</summary>
    [Fact]
    public void UninitializedPlayerStorageIsNotAnEmptySuccess()
    {
        var (surface, config, owner) = Scene(initialized: false);
        var error = Assert.Throws<InvalidOperationException>(() => CampaignGuideRelease.Release(surface, new(), config, owner, new uint[256], new()));
        Assert.Contains("미초기화", error.Message); Assert.Null(owner.Script); Assert.False(surface.Storage.Links.Mission);
    }
    /// <summary>기본 Battle Mission은 Tutorial의 제한/번호/허용 표/AI를 소멸시키지 않는다.</summary>
    [Fact]
    public void BattleMissionDoesNotRunTutorialOnlyEffects()
    {
        var (surface, config, owner) = Scene("Battle", initialized: false); var tutorial = new TutorialMissionReleaseGlobals { MissionNumber = 7 }; uint[] restrictions = [11];
        CampaignGuideRelease.Release(surface, new(), config, owner, restrictions, tutorial);
        Assert.Equal(11u, restrictions[0]); Assert.Equal(int.MinValue, surface.Gameplay.DenySalvageBox.Value); Assert.Equal(7u, tutorial.MissionNumber);
        Assert.Null(owner.Script); Assert.Null(owner.Runtime); Assert.False(surface.Storage.Links.Mission);
    }
    /// <summary>빈 Guide 반복 반납은 실제 미션 플래그/Config에 별도0을 합성하지 않는다.</summary>
    [Fact]
    public void EmptyGuideReleaseDoesNotWriteNativeModeOrConfig()
    {
        var (surface, config, owner) = Scene("Battle"); CampaignGuideRelease.Release(surface, new(), config, owner, new uint[256], new());
        surface.Storage.Links.Mission = true; config.Configuration.Set("global.inMission", "7"); int changes = 0; config.OnChanged = () => changes++;
        CampaignGuideRelease.Release(surface, new(), config, owner, [], new()); Assert.True(surface.Storage.Links.Mission); Assert.Equal("7", config.Configuration.Get("global.inMission")); Assert.Equal(0, changes);
    }
}
