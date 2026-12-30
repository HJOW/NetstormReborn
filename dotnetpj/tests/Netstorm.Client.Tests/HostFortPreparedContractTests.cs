using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;

// 준비 설치 계약의 장치·월드·현재 순서와 checkpoint 결선을 검증한다.
namespace Netstorm.Client.Tests;

// H-1f2e2 준비 설치 계약·checkpoint 조기 반환을 검사한다. 2026-12-02 H-1f2에서 추가됐다.
// 생성자에서 만드는 실제 SDL 숨김 창의 전체 수명을 직렬 실행한다.
[Collection("ErrorLogSerial")]
public sealed class HostFortPreparedContractTests
{
    /// <summary>4x2 화면으로 입력과 프레임 구동기만 갖춘 최소 게임 객체를 만든다.</summary>
    private static ClientHostGame MinimalGame()
    {
        var screen = new Screen(4, 2);
        var driver = new HostFrameDriver(screen, new InputQueue());
        var options = HostOptions.Parse([]);
        return new ClientHostGame(driver, options);
    }

    /// <summary>순수 계약이 장치·월드·현재 순서로 가린다. 2026-12-02 H-1f2에서 추가됐다.</summary>
    [Theory]
    [InlineData(false, false, 0, "장기 장치 없음")]
    [InlineData(false, false, 1, "장기 장치 없음")]
    [InlineData(false, true, 1, "장기 장치 없음")]
    [InlineData(true, false, 0, "호스트 월드 없음")]
    [InlineData(true, false, 1, "호스트 월드 없음")]
    [InlineData(true, true, 0, "State1/2/6 계약")]
    [InlineData(true, true, 3, "State1/2/6 계약")]
    [InlineData(true, true, 7, "State1/2/6 계약")]
    public void NativePreparedFortContractFollowsDeviceWorldCurrentOrder(bool hasEditor, bool hasSession, uint current, string expected)
    {
        var missing = Assert.Throws<InvalidOperationException>(() => ClientHostGame.CheckNativePreparedFortContract(hasEditor, hasSession, current));
        Assert.Contains(expected, missing.Message);
    }

    /// <summary>순수 계약이 State1/2/6을 통과한다. 2026-12-02 H-1f2에서 추가됐다.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(6)]
    public void NativePreparedFortContractAcceptsFortStates(uint current)
    {
        ClientHostGame.CheckNativePreparedFortContract(true, true, current);
    }

    /// <summary>제품 준비 설치가 같은 순수 계약을 먼저 적용한다. 2026-12-02 H-1f2에서 추가됐다.</summary>
    [Fact]
    public void NativePreparedFortInstallUsesSharedContractFirst()
    {
        using var game = MinimalGame();
        var devices = Assert.Throws<InvalidOperationException>(() => game.InstallNativePreparedFortState(false));
        Assert.Contains("장기 장치 없음", devices.Message);
    }
}
