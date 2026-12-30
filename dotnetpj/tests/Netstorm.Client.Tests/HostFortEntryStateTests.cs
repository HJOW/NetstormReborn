using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;

// State1/2 진입점의 선택 계약과 장기 장치 요구를 검증한다.
namespace Netstorm.Client.Tests;

// H-1f2b State1/2 진입점을 검사한다. 2026-12-02 H-1f2에서 추가됐다.
// 생성자에서 만드는 실제 SDL 숨김 창의 전체 수명을 직렬 실행한다.
[Collection("ErrorLogSerial")]
public sealed class HostFortEntryStateTests
{
    /// <summary>4x2 화면으로 입력과 프레임 구동기만 갖춘 최소 게임 객체를 만든다.</summary>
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

    /// <summary>메타 장면은 시작 장치가 없는 Game에서 임의 화면을 만들지 않고 거부한다.</summary>
    [Fact]
    public void NativeMetaSceneRequiresStartupDevices()
    {
        using var game = MinimalGame();
        var missing = Assert.Throws<InvalidOperationException>(() => game.BuildNativeMetaScene());
        Assert.Contains("시작 장치", missing.Message);
    }

}
