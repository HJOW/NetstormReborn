using System.Text;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 실제 대본 공장의 형식/토큰 순서와 저장 필드의 동일성을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>Game과 Guide가 공유하는 초기 Runtime 공장의 수명 계약이다.</summary>
public sealed class GuideMissionRuntimeFactoryTests
{
    /// <summary>원문 Config와 명시 미션 대본을 만들어 두 소비자가 같은 등록을 조회하게 한다.</summary>
    private static ConfigInterface Configuration(string? type)
    {
        var configuration = new ConfigInterface(path => path switch
        {
            "d\\setup.cfg" => Encoding.Latin1.GetBytes("missionSpec={local.1}.english\n"),
            "sample.english" when type is not null => Encoding.Latin1.GetBytes("missionType=" + type + "\n"),
            _ => null,
        });
        configuration.Startup(new());
        return configuration;
    }

    /// <summary>공장은 형식/초기값만 쓰고 Init/Start 없이 같은 실제 sequence/flags/name을 저장에 제공한다.</summary>
    [Theory]
    [InlineData("Tutorial", true)]
    [InlineData("BATTLE", false)]
    public void CreatesCanonicalFieldsWithoutRunningStages(string type, bool guided)
    {
        var configuration = Configuration(type);
        using var script = new MissionScript(configuration, "sample");
        uint counter = 8;
        GuideMissionRuntime runtime = GuideMissionRuntime.Create(script, 7, 3, ref counter);
        Assert.Equal(9u, counter); Assert.Equal(counter, runtime.SaveToken);
        Assert.Equal(guided, runtime.Guided); Assert.Equal(7u, runtime.Gate.Demo); Assert.Equal(3u, runtime.Mode);
        Assert.Equal(0u, runtime.State.Sequence); Assert.Equal(0u, runtime.State.Flags);
        var save = NativeFortMissionSave.Make(() => runtime);
        runtime.State.Sequence = 12; runtime.Init.Flags = 0x1357;
        Assert.Equal(12u, save.Field!(runtime.SaveToken, 0x58));
        Assert.Equal(0x1357u, save.Field!(runtime.SaveToken, 0x54));
        save.Name!()![0] = (byte)'S';
        Assert.Equal("Sample", runtime.Init.Name);
        Assert.Equal(type, script.MissionType());
    }

    /// <summary>부재/미지원 형식/토큰 소진은 해당 위치에서 실패하고 기존 발급 번호를 보존한다.</summary>
    [Theory]
    [InlineData(null, 8u, typeof(InvalidOperationException))]
    [InlineData("unknown", 8u, typeof(InvalidOperationException))]
    [InlineData("Tutorial", uint.MaxValue, typeof(OverflowException))]
    public void RejectsUnavailableInputsBeforeConsumingToken(string? type, uint previous, Type failure)
    {
        var configuration = Configuration(type);
        using var script = new MissionScript(configuration, "sample");
        uint counter = previous;
        Assert.Throws(failure, () => GuideMissionRuntime.Create(script, 0, 0, ref counter));
        Assert.Equal(previous, counter);
    }
}
