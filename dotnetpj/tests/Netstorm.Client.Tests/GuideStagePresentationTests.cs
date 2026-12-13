using System.Text;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

namespace Netstorm.Client.Tests; // 실제 미션 대본과 단계 표시의 정지 소유권을 검증한다.

/// <summary>현재 단계·대본과 실제 창 결과를 같은 Guide에 보관한다.</summary>
public sealed class GuideStagePresentationTests
{
    /// <summary>실제 Config와 대본으로 튜토리얼 Runtime을 만든다.</summary>
    private static (GuideMissionRuntime Runtime, MissionScript Script) Create()
    {
        var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["d\\setup.cfg"] = Encoding.Latin1.GetBytes("DataDir=\"\\D\"\r\ncurrentLanguage=\"english\"\r\nmissionSpec=\"{DataDir}\\{local.1}.{currentLanguage}\"\r\n"),
            ["\\D\\one.english"] = Encoding.Latin1.GetBytes("missionType=\"Tutorial\"\r\n[A.]\r\nFirst instruction\r\n[B.]\r\nSecond instruction\r\n")
        };
        // 같은 가상 경로의 원시 미션 파일만 읽는다.
        byte[]? Read(string path) => files.GetValueOrDefault(path);
        var config = new ConfigInterface(Read); config.Startup(new ConfigInterface.StartupOptions());
        var script = new MissionScript(config, "one", source: Read); uint token = 0;
        return (GuideMissionRuntime.Create(script, 0, 0, ref token), script);
    }

    /// <summary>현재 섹션의 실제 창 결과를 보관하고 이미 멈춘 다른 소유자와 별개로 정지를 얻는다.</summary>
    [Fact]
    public void CurrentSectionOwnsPauseAndReopeningDoesNotDuplicateIt()
    {
        var (runtime, script) = Create(); var calls = new List<string>(); bool paused = true;
        // 현재 대본에 섹션이 있을 때 창 생성 결과를 돌려준다.
        uint Tell(string name) { calls.Add(name); Assert.NotNull(script.Section(name)); return 1; }
        // 팝업 정리 순서를 기록한다.
        void Close() => calls.Add("close");
        // 미션 정지 소유를 기록하고 현재 시계 상태를 바꾼다.
        void Pause() { calls.Add("pause"); paused = true; }
        GuideStagePresentation.Show(runtime, Tell, Close, () => paused, Pause);
        Assert.Equal(1u, runtime.StageShown); Assert.Equal(1u, runtime.Gate.ScriptPaused);
        Assert.Equal(new[] { "A.", "close", "pause" }, calls);
        calls.Clear(); runtime.Gate.Stage = 'B';
        GuideStagePresentation.Show(runtime, Tell, Close, () => paused, Pause);
        Assert.Equal(new[] { "B.", "close" }, calls);
    }

    /// <summary>창이 없으면 전 결과를 0으로 지우고 팝업과 정지를 건드리지 않는다.</summary>
    [Fact]
    public void MissingStageClearsResultWithoutPausing()
    {
        var (runtime, script) = Create(); runtime.StageShown = 99; runtime.Gate.Stage = 'Z';
        GuideStagePresentation.Show(runtime, name => script.Section(name) is null ? 0u : 1u,
            () => throw new InvalidOperationException(), () => throw new InvalidOperationException(), () => throw new InvalidOperationException());
        Assert.Equal(0u, runtime.StageShown); Assert.Equal(0u, runtime.Gate.ScriptPaused);
    }
}
