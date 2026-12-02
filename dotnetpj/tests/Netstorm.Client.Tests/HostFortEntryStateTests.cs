using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;

// State1/2 진입점의 선택 계약과 장기 장치 요구를 검증한다.
namespace Netstorm.Client.Tests;

// H-1f2b State1/2 진입점을 검사한다. 2026-12-02 H-1f2에서 추가됐다.
public sealed class HostFortEntryStateTests
{
    private static ClientHostGame MinimalGame()
    {
        var screen = new Screen(4, 2);
        var driver = new HostFrameDriver(screen, new InputQueue());
        var options = HostOptions.Parse([]);
        return new ClientHostGame(driver, options);
    }

    /// <summary>State 번호 계약을 먼저 판정하고 장기 장치 없음을 명시한다. 2026-12-02 H-1f2에서 추가됐다.</summary>
    [Fact]
    public void NativeExistingEditorStateGuardsSelectionBeforeDevices()
    {
        using var game = MinimalGame();
        var contract = Assert.Throws<InvalidOperationException>(() => game.InstallNativeExistingEditorState(5));
        Assert.Contains("외곽 계약", contract.Message);
        var missing = Assert.Throws<InvalidOperationException>(() => game.InstallNativeExistingEditorState(1));
        Assert.Contains("장기 장치 없음", missing.Message);
    }
}
