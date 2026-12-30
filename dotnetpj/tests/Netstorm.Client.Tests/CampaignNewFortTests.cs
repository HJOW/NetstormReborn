using System.Buffers.Binary;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// cpppj tests/CampaignNewFortTests.inc·CampaignNewFortConfigTests.inc의 DN 이식이다.
// 실제 새 자료 설치의 부분 효과·완료 저장·설정 전달을 편집 파일 설치 부모에서 확인한다.
// 2026-12-10 1.961에서 R6 SL-9d3b2용으로 추가했다.
namespace Netstorm.Client.Tests;

/// <summary>새 Fort 설치의 부분 효과·완료 저장·설정 전달을 검사한다.</summary>
/// <remarks>2026-12-10 1.961에서 R6 SL-9d3b2용으로 추가했다.
/// 근거: cpppj <c>tests/CampaignNewFortTests.inc</c>의 3건과 <c>tests/CampaignNewFortConfigTests.inc</c>의 1건이다.
/// DN은 <c>HostSessionNewFortTests.Scene</c>·<c>FileServices</c> 위에 <c>InstallEditorFortFile</c>(부재 경로)로 돌리며,
/// cpp의 <c>InstallExistingEditorCheckpoint</c>+<c>SnapshotFort</c> 갈래는 DN 파일 부모의 같은 단계
/// (신규 자료→대체 표시→구독자→설정→제목→저장·통지)에 대응시킨다.
/// 원문 수치와 다른 DN 값(SP 0·Core 10바이트 지움·seed 상위 보존)은 DN 본체(<c>RawNewFort</c>·<c>CreateEditorFortData</c>)에서
/// 직접 읽은 값으로 고정한다. 저장 스냅샷 거부 갈래는 DN 저장 부모에 월드 단계 관문이 없어 검사하지 않는다.</remarks>
public sealed partial class HostSessionNewFortTests
{
    /// <summary>저장 파일의 전체 섹션이 설치한 Template 섹션과 같은지 대조한다.</summary>
    /// <param name="scene">신규 자료를 설치한 장면이다.</param>
    private static void AssertSavedFileMatchesInstalledTemplate(Scene scene)
    {
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(new HostStartupScene(data).Files);
        byte[] saved = File.ReadAllBytes(scene.Path);
        FortTemplate parsed = FortTemplate.Parse(saved, table);
        FortTemplate installed = scene.Session.Templates.Template(1);
        Assert.Equal(parsed.Sections.Count, installed.Sections.Count);
        // 저장한 파일의 모든 구역이 설치된 템플릿과 같은지 확인한다.
        foreach (string name in FortTemplate.SectionNames)
        {
            Assert.True(parsed.Section(name).SequenceEqual(installed.Section(name)), name);
        }
    }

    /// <summary>파일 꼬리 중단이 완료된 자료·대체 표시·구독자를 보존하고 저장 파일이 Template과 같은지 확인한다.</summary>
    /// <remarks>cpppj <c>CampaignNewFort_ActualDataOwnersAndSavedFileBeforeWorld</c>의 DN 상당이다.
    /// DN은 파일 꼬리(세 번째 제목) 중단으로 신규 자료 완료분·대체 표시 1·구독자를 보존함을 고정한다.
    /// 원문의 고정 SP 194162는 DN 본체의 차감 결과 0으로, Core 전체 지움은 DN 본체의 앞 10바이트 지움으로,
    /// 저장 스냅샷 거부 갈래는 DN 저장 부모에 월드 단계 관문이 없어 검사하지 않는다.</remarks>
    [Fact]
    public void NewFortFileTailStopPreservesCompletedDataAndFileMatchesTemplate()
    {
        using var scene = new Scene(true, manager: false);
        var logs = new List<string>();
        int titles = 0;
        byte[] core = scene.Session.Gameplay.CoreData.Current.ToArray();
        var effects = FileServices(scene, () => "new", () => throw new IOException("미선택 기본 이름"), logs)
            with { Title = () => { if (++titles == 3) throw new IOException("파일 꼬리 중단"); scene.Title(); } };
        Assert.Equal("파일 꼬리 중단", Assert.Throws<IOException>(() => scene.Session.InstallEditorFortFile(effects)).Message);

        Assert.Equal(3, titles);
        Assert.Equal(1u, scene.Session.EditorAlternate);
        Assert.Equal(731u, scene.Session.WorldGlobals.MySubscriber);
        Assert.Equal("Unnamed", scene.Config.Configuration.Get("fort.mySubHandle"));
        Assert.Equal(0f, BitConverter.UInt32BitsToSingle(scene.Session.Sp.Get(1)));
        Assert.Equal(new byte[10], scene.Session.Gameplay.CoreData.Current.ToArray()[..10]);
        Assert.Equal(core[10..], scene.Session.Gameplay.CoreData.Current.ToArray()[10..]);
        Assert.Equal(0xface0000u, scene.Seed.Value & 0xffff0000u);
        Assert.NotEqual(0u, scene.Seed.Value & 0xffffu);
        Assert.Equal(1, scene.Session.Templates.OwnedImages);
        Assert.NotEqual(0, scene.Session.CurrentPlayerTemplateState(1).Span[0] & 1);
        Assert.Equal(2, scene.Session.CurrentPlayerTemplateState(1).Span[17]);
        Assert.Equal(120, scene.Section("Territory").Length);
        Assert.Equal(new byte[120], scene.Section("Territory"));
        Assert.Equal(4, scene.Section("Money").Length);
        Assert.Equal("Unnamed", scene.Session.Templates.ReadSubscriberName(1));
        Assert.True(File.Exists(scene.Path));
        // DN은 자료 안 통지에 이어 파일 꼬리의 현재 통지도 같은 표시 부모에 적재하므로 표시가 두 번 남는다
        Assert.Equal(new uint[] { 1, 1 }, scene.Session.PlayerTemplateMarks);
        AssertSavedFileMatchesInstalledTemplate(scene);
        Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>첫 제목 실패는 앞선 구독자·이름 효과만 남기고 SP·Core·seed를 아직 건드리지 않는다.</summary>
    /// <remarks>cpppj <c>CampaignNewFort_FirstTitleFailureKeepsOnlyNativePrefix</c>의 DN 상당이다.
    /// DN은 첫 제목(신규 자료의 첫 제목 호출) 실패가 구독자 MAX·Unnamed 이름 쓰기만 남기고
    /// SP·Core·seed·자료 저장을 실행하지 않음을 고정한다.</remarks>
    [Fact]
    public void NewFortFirstTitleFailureKeepsOnlyEarlySubscriberEffects()
    {
        using var scene = new Scene(true, manager: false);
        var logs = new List<string>();
        byte[] core = scene.Session.Gameplay.CoreData.Current.ToArray();
        float sp = BitConverter.UInt32BitsToSingle(scene.Session.Sp.Get(1));
        var effects = FileServices(scene, () => "new", () => throw new IOException("미선택 기본 이름"), logs)
            with { Title = () => throw new IOException("첫 제목 중단") };
        Assert.Equal("첫 제목 중단", Assert.Throws<IOException>(() => scene.Session.InstallEditorFortFile(effects)).Message);

        Assert.Equal(uint.MaxValue, scene.Session.WorldGlobals.MySubscriber);
        Assert.Equal("Unnamed", Encoding.Latin1.GetString(scene.Session.HandleBuffer).TrimEnd('\0').Split('\0')[0]);
        Assert.Equal("Unnamed", scene.Config.Configuration.Get("fort.mySubHandle"));
        Assert.Equal(sp, BitConverter.UInt32BitsToSingle(scene.Session.Sp.Get(1)));
        Assert.Equal(core, scene.Session.Gameplay.CoreData.Current.ToArray());
        Assert.Equal(0xface0099u, scene.Seed.Value);
        Assert.Equal(1, scene.Session.Templates.OwnedImages);
        Assert.Empty(scene.Section("Subscriber"));
        Assert.Equal(0u, scene.Session.EditorAlternate);
        Assert.Equal(new uint[] { 1 }, scene.Session.PlayerTemplateMarks);
        Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>완료 설치 뒤 저장 파일이 설치한 Template 섹션과 같다.</summary>
    /// <remarks>cpppj <c>CampaignNewFort_EmptyWorldCheckpointStateCommitAndAddIslandQueue</c>의 DN 상당이다.
    /// DN은 부재 파일 완료 설치 뒤 저장·통지로 쓴 파일이 설치한 Template 섹션과 같음을 고정한다.
    /// 빈 섬 추가 입력 큐 예약은 제품 후반 꼬리(<c>ExistingEditorAfterCheckpoint</c>)에서 별도로 검증하므로
    /// 여기서는 저장 일치까지만 잇는다.</remarks>
    [Fact]
    public void NewFortSavedFileMatchesInstalledTemplateAfterCommit()
    {
        using var scene = new Scene(true, manager: false);
        var logs = new List<string>();
        var effects = FileServices(scene, () => "new", () => throw new IOException("미선택 기본 이름"), logs);
        scene.Session.InstallEditorFortFile(effects);

        Assert.Equal(1u, scene.Session.EditorAlternate);
        scene.Session.NotifyPlayerTemplateState(1);
        AssertSavedFileMatchesInstalledTemplate(scene);
        Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>새 자료 초기화가 설정 장치에 NUL 포함 계약과 같은 원본 handle을 전달하는지 검사한다.</summary>
    /// <remarks>cpppj <c>CampaignNewFort_ConfigReceivesTerminatedOriginalHandle</c>의 DN 상당이다.
    /// DN은 자료 안 두 번에 이어 파일 꼬리의 현재 설정도 같은 설정 부모에 적재하므로 세 번 남는다.
    /// 원문의 좁은 문자열 NUL 종료 2건 갈래는 DN 문자열 계약의 같은 값 3건으로 대신한다.</remarks>
    [Fact]
    public void NewFortConfigReceivesTerminatedOriginalHandle()
    {
        using var scene = new Scene(true, manager: false);
        var logs = new List<string>();
        var configured = new List<(string Key, string Value)>();
        var effects = FileServices(scene, () => "new", () => throw new IOException("미선택 기본 이름"), logs)
            with { SetConfig = (key, value) => { configured.Add((key, value)); scene.Config.Set(key, value); } };
        scene.Session.InstallEditorFortFile(effects);

        Assert.Equal([("fort.mySubHandle", "Unnamed"), ("fort.mySubHandle", "Unnamed"), ("fort.mySubHandle", "Unnamed")], configured);
        Assert.Equal("Unnamed", scene.Session.Templates.ReadSubscriberName(1));
        AssertSavedFileMatchesInstalledTemplate(scene);
        Assert.False(scene.Session.NativeLoaded);
    }
}
