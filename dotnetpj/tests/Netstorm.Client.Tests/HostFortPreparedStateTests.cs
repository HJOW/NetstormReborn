using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;

// State1/2/6 준비 설치와 State6 복귀의 선택 계약을 검증한다.
namespace Netstorm.Client.Tests;

// H-1f2d 준비 설치·복귀·ChangedState를 검사한다. 2026-12-02 H-1f2에서 추가됐다.
// 생성자에서 만드는 실제 SDL 숨김 창의 전체 수명을 직렬 실행한다.
[Collection("ErrorLogSerial")]
public sealed class HostFortPreparedStateTests
{
    /// <summary>4x2 화면으로 입력과 프레임 구동기만 갖춘 최소 게임 객체를 만든다.</summary>
    private static ClientHostGame MinimalGame()
    {
        var screen = new Screen(4, 2);
        var driver = new HostFrameDriver(screen, new InputQueue());
        var options = HostOptions.Parse([]);
        return new ClientHostGame(driver, options);
    }

    /// <summary>준비 설치가 장기 장치·호스트 월드·State1/2/6 계약 순서로 가린다. 2026-12-02 H-1f2에서 추가됐다.</summary>
    [Fact]
    public void NativePreparedFortStateGuardsDevicesBeforeCurrent()
    {
        using var game = MinimalGame();
        var devices = Assert.Throws<InvalidOperationException>(() => game.InstallNativePreparedFortState(false));
        Assert.Contains("장기 장치 없음", devices.Message);
    }

    /// <summary>State6 복귀가 선택 계약을 먼저 판정한다. 2026-12-02 H-1f2에서 추가됐다.</summary>
    [Fact]
    public void NativeBattleReturnStateGuardsSelectionBeforeDevices()
    {
        using var game = MinimalGame();
        var contract = Assert.Throws<InvalidOperationException>(() => game.InstallNativeBattleReturnState(5));
        Assert.Contains("외곽 계약", contract.Message);
        var missing = Assert.Throws<InvalidOperationException>(() => game.InstallNativeBattleReturnState(6));
        Assert.Contains("장기 장치 없음", missing.Message);
    }
}
