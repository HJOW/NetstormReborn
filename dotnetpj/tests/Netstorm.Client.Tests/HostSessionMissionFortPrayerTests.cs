using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionMissionFortPrayerTests 형식이 있다.
namespace Netstorm.Client.Tests;

// R6 SL-9 (d) 적재 PriestPrayer 본체의 기도 속성 연결을 검사하는 클래스다.
// 2026-12-08 1.937에서 추가했다.
// 근거: cpppj src/client/RawCampaignPrayer.inc의 ConnectPriestPrayer 기도 속성 표다.
// 자산 정의 기반 188TYPE 표 조립·한 번 조립 계약·묶음 확인을 고정한다.
public sealed class HostSessionMissionFortPrayerTests
{
    /// <summary>실제 자료에서 기도 속성 표를 읽을 정의 목록을 만든다.</summary>
    private static IReadOnlyList<RiftTypeDefinition> PrayerDefinitions()
    {
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        return MissionFortLoad.LoadTypeDefinitions(startup.Files);
    }

    /// <summary>같은 장치에서는 기도 속성 표가 연결되고 한 번 조립 계약을 지킨다.</summary>
    [Fact]
    public void BuildsPrayerTypesAndConnectsWorldPrayer()
    {
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        IReadOnlyList<RiftTypeDefinition> definitions = PrayerDefinitions();
        session.BuildMissionFortPrayerDevices(definitions, new PriestPrayerHooks());
        Assert.NotNull(session.WorldPriestPrayer);
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortPrayerDevices(definitions, new PriestPrayerHooks()));
    }

    /// <summary>묶음 인자 없이 기도 연결은 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresEffects()
    {
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        IReadOnlyList<RiftTypeDefinition> definitions = PrayerDefinitions();
        Assert.Throws<ArgumentNullException>(() => session.BuildMissionFortPrayerDevices(definitions!, null!));
        Assert.Throws<ArgumentNullException>(() => session.BuildMissionFortPrayerDevices(null!, new PriestPrayerHooks()));
        Assert.Throws<InvalidOperationException>(() => session.WorldPriestPrayer);
    }

    /// <summary>188TYPE 범위를 넘는 정의는 거부한다.</summary>
    [Fact]
    public void RejectsTooManyDefinitions()
    {
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        var definitions = new List<RiftTypeDefinition>();
        // 허용 개수를 넘도록 타입 정의 119개를 만든다.
        for (int i = 0; i < 119; ++i)
        {
            definitions.Add(new RiftTypeDefinition());
        }

        Assert.Throws<ArgumentException>(() => session.BuildMissionFortPrayerDevices(definitions, new PriestPrayerHooks()));
    }

    /// <summary>적재 묶음의 PriestPrayer 몸체는 조립한 기도 본체를 확인한다.</summary>
    [Fact]
    public void LoadHooksPrayerAssertsAssembledPrayer()
    {
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        HostSessionLoadHooks hooks = session.BuildMissionFortLoadHooks();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => hooks.PriestPrayer!());
        Assert.Contains("PriestPrayer", error.Message);
        session.BuildMissionFortPrayerDevices(PrayerDefinitions(), new PriestPrayerHooks());
        hooks.PriestPrayer!();
    }
}
