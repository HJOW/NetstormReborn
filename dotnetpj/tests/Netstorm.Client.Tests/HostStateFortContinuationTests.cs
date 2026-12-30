using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;

// State3의 EditorPlayers continuation이 실제 미션 Session을 요구하는지 검증한다.
namespace Netstorm.Client.Tests;

// H-1f2 첫 조각을 검사한다. 2026-12-02 H-1f2에서 추가됐다.
// 생성자에서 만드는 실제 SDL 숨김 창의 전체 수명을 직렬 실행한다.
[Collection("ErrorLogSerial")]
public sealed class HostStateFortContinuationTests
{
    /// <summary>4x2 화면으로 입력과 프레임 구동기만 갖춘 최소 게임 객체를 만든다.</summary>
    private static ClientHostGame MinimalGame()
    {
        var screen = new Screen(4, 2);
        var driver = new HostFrameDriver(screen, new InputQueue());
        var options = HostOptions.Parse([]);
        return new ClientHostGame(driver, options);
    }

    /// <summary>미션 Session이 없으면 EditorPlayers 입구에서 명시 거부한다. 2026-12-02 H-1f2에서 추가됐다.</summary>
    [Fact]
    public void StateEditorPlayersRequiresLiveMissionSession()
    {
        using var game = MinimalGame();
        var missing = Assert.Throws<InvalidOperationException>(() => game.InstallNativeStateEditorPlayers());
        Assert.Contains("실제 Session 없음", missing.Message);
    }
}
