using System.Text;
using Netstorm.Client.Chat;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 제품의 monitor 관문과 실제 Windows 포커스 경계를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 Game의 선택되지 않은 창·설정 장치와 HWND 경계 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>monitor와 alert가 꺼진 초기 Game은 빈 이름을 읽거나 창·설정을 요구하지 않는다.</summary>
    [Fact]
    public void DisabledParticipantMonitorSkipsGameWindowAndSettings()
    {
        using var game = MinimalGame();
        game.MonitorNativeMetaParticipantName(ReadOnlyMemory<byte>.Empty);
    }

    /// <summary>실제 Config와 Chat manager는 입장 문구 제출 동안 임시 서식을 적용하고 정상 복귀 후 복원한다.</summary>
    [Fact]
    public void ParticipantMonitorFeedsActualChatManagerTemporaryFormat()
    {
        var config = new ConfigInterface(null); config.Set("monitorMessage", "hello"); config.Set("monitorFormat", "~9");
        var subscribers = new ClientSubscriberGlobals(); Encoding.ASCII.GetBytes("Mine\0").CopyTo(subscribers.Handle, 0);
        var manager = new ClientChatManagerGlobals(); uint token = manager.Allocate(RawChatManagerPrefix.ManagerBytes); manager.Current.Value = token;
        byte[] bytes = manager.Bytes(token); Encoding.ASCII.GetBytes("saved\0").CopyTo(bytes, 0x14); string? observed = null;
        ClientMetaParticipantMonitor.Notify(new() { Monitor = 1 }, "Peer\0"u8.ToArray(), new()
        {
            Handle = () => subscribers.Handle, Message = () => config.PathSpec("monitorMessage"), Format = () => config.PathSpec("monitorFormat"),
            Submit = (format, line) => RawMonitorTime.SubmitTemporary(manager.Current, format, line, OriginalEdition.Patch1078, new()
            {
                Memory = id => manager.Bytes(id), Submit = (id, text) => observed = Encoding.Latin1.GetString(manager.Bytes(id), 0x14, 2) + "|" + text,
            }),
        });
        Assert.Equal("~9|Peer: hello\n", observed); Assert.Equal("saved\0", Encoding.Latin1.GetString(bytes, 0x14, 6));
    }

    /// <summary>없는 SDL 창은 실제 포커스 요청에 전달하지 않는다.</summary>
    [Fact]
    public void MonitorFocusRejectsMissingWindow()
    {
        Assert.Throws<ArgumentNullException>(() => WindowsMonitorFocus.IsFocused(null!));
        Assert.Throws<ArgumentNullException>(() => WindowsMonitorFocus.Focus(null!));
        if (OperatingSystem.IsWindows())
        {
            Assert.Throws<ArgumentException>(() => WindowsMonitorFocus.IsFocused(() => 0));
            Assert.Throws<ArgumentException>(() => WindowsMonitorFocus.Focus(() => 0));
        }
        else
        {
            Assert.Throws<PlatformNotSupportedException>(() => WindowsMonitorFocus.IsFocused(() => 0));
            Assert.Throws<PlatformNotSupportedException>(() => WindowsMonitorFocus.Focus(() => 0));
        }
    }
}
