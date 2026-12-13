using Netstorm.Client.Input;
using Netstorm.Client.Display;
using Netstorm.Core.Original;

namespace Netstorm.Client.Tests; // 실제 설정과 표시 키 사이의 통지 및 정지 관문을 검사한다.

/// <summary>소유권 표시 키의 설정과 소비 경계를 검증한다.</summary>
public sealed class MissionBannerKeyTests
{
    /// <summary>서로 다른 초기 설정과 실제 색상표 중 색상표를 기준으로 두 번 전환하고 변경을 통지한다.</summary>
    [Fact]
    public void F7WritesCurrentConfigurationAndNotifies()
    {
        var configuration = new ConfigInterface(null); configuration.SetInt("useBanners", 0);
        uint enabled = 1; int changes = 0; configuration.OnChanged += () => { changes++; enabled = unchecked((uint)configuration.GetInt("useBanners")); };
        var hidden = new UIntBox(); var redraw = new UIntBox();
        Assert.True(MissionBannerKey.Dispatch(new InputEvent(0x760000u, 0, 0), hidden, redraw, () => false, () => enabled, () => configuration));
        Assert.Equal(0, configuration.GetInt("useBanners")); Assert.Equal(1, changes);
        Assert.True(MissionBannerKey.Dispatch(new InputEvent(0x760000u, 0, 0), hidden, redraw, () => false, () => enabled, () => configuration));
        Assert.Equal(1, configuration.GetInt("useBanners")); Assert.Equal(2, changes);
    }

    /// <summary>실제 소유권 색표와 설정 변경 통지에서 표시와 월드 갱신이 함께 바뀐다.</summary>
    [Fact]
    public void F7ChangesActualOwnerTablesThroughConfigurationNotification()
    {
        var colors = new ClientColorSortInput(); colors.CaptureWithPrimary(new uint[256], new byte[0x3800]);
        var redraw = new UIntBox(); colors.OwnerTables.Initialize(colors.Primary, 171, 82, redraw);
        var configuration = new ConfigInterface(null); configuration.SetInt("useBanners", 1);
        configuration.OnChanged += () => colors.OwnerTables.SetEnabled(unchecked((uint)configuration.GetInt("useBanners")), redraw);
        uint before = redraw.Value;
        Assert.Equal(1u, colors.OwnerTables.Enabled);
        Assert.True(MissionBannerKey.Dispatch(new InputEvent(0x760000u, 0, 0), new UIntBox(), redraw,
            () => false, () => colors.OwnerTables.Enabled, () => configuration));
        Assert.Equal(0, configuration.GetInt("useBanners")); Assert.Equal(0u, colors.OwnerTables.Enabled);
        Assert.True(redraw.Value > before);
    }
    /// <summary>정지·키 뗌·개발자 조합에서는 설정을 조회하거나 바꾸지 않는다.</summary>
    [Fact]
    public void PausedReleaseAndDeveloperCombinationDoNotAccessSettings()
    {
        var hidden = new UIntBox(); var redraw = new UIntBox();
        // 금지된 설정 조회를 즉시 발견한다.
        ConfigInterface Missing() => throw new InvalidOperationException("설정에 도달하면 안 된다");
        Assert.True(MissionBannerKey.Dispatch(new InputEvent(0x760000u, 0, 0), hidden, redraw, () => true, () => throw new InvalidOperationException("표시 값에 도달하면 안 된다"), Missing));
        Assert.False(MissionBannerKey.Dispatch(new InputEvent(0x80760000u, 0, 0), hidden, redraw, () => false, () => throw new InvalidOperationException("표시 값에 도달하면 안 된다"), Missing));
        Assert.False(MissionBannerKey.Dispatch(new InputEvent(0x760000u | InputCode.Control | InputCode.Shift, 0, 0), hidden, redraw, () => false, () => throw new InvalidOperationException("표시 값에 도달하면 안 된다"), Missing));
    }
}
