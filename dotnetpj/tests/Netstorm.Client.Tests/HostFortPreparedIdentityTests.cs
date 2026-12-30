using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;

// 준비 설치가 읽는 Fort 식별자와 144BYTE 물리를 검증한다.
namespace Netstorm.Client.Tests;

// H-1f2e pending·현재 이름·Source 파일 키·144BYTE를 검사한다. 2026-12-02 H-1f2에서 추가됐다.
// 생성자에서 만드는 실제 SDL 숨김 창의 전체 수명을 직렬 실행한다.
[Collection("ErrorLogSerial")]
public sealed class HostFortPreparedIdentityTests
{
    /// <summary>4x2 화면으로 입력과 프레임 구동기만 갖춘 최소 게임 객체를 만든다.</summary>
    private static ClientHostGame MinimalGame()
    {
        var screen = new Screen(4, 2);
        var driver = new HostFrameDriver(screen, new InputQueue());
        var options = HostOptions.Parse([]);
        return new ClientHostGame(driver, options);
    }

    /// <summary>이름을 UTF-8 널 종료 문자열로 버퍼 앞에 써 넣는다.</summary>
    private static void WriteName(System.Span<byte> buffer, string name)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(name + '\0');
        bytes.CopyTo(buffer);
    }

    /// <summary>기본 식별자가 비어 있고 파일 키와 144BYTE 물리를 그대로 읽는다. 2026-12-02 H-1f2에서 추가됐다.</summary>
    [Fact]
    public void NativePreparedFortIdentityReadsDefaults()
    {
        using var game = MinimalGame();
        var identity = game.ReadNativePreparedFortIdentity();
        Assert.Equal(string.Empty, identity.Pending);
        Assert.Equal(string.Empty, identity.Current);
        Assert.Equal("fortSpec", identity.FileKey);
        var sizes = game.ReadNativePreparedFortStateSizes();
        Assert.Equal((144, 144, 144, 144, 144), sizes);
    }

    /// <summary>쓴 pending·현재 이름을 같은 순서로 돌려준다. 2026-12-02 H-1f2에서 추가됐다.</summary>
    [Fact]
    public void NativePreparedFortIdentityReadsWrittenNames()
    {
        using var game = MinimalGame();
        WriteName(game.StateResources.FortNames.PendingMemory.Span, "pending-fort");
        WriteName(game.StateResources.FortNames.CurrentMemory.Span, "current-fort");
        var identity = game.ReadNativePreparedFortIdentity();
        Assert.Equal("pending-fort", identity.Pending);
        Assert.Equal("current-fort", identity.Current);
        Assert.Equal("fortSpec", identity.FileKey);
    }
}
