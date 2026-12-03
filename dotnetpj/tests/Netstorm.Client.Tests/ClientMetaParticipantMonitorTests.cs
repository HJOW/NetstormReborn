using System.Text;
using Netstorm.Client.Chat;

// 참가자 monitor의 포커스와 현재 이름·설정 순서를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>입장 알림의 실제 BYTE 경계와 선택 장치 검사다.</summary>
public sealed class ClientMetaParticipantMonitorTests
{
    /// <summary>monitor가 꺼져도 alert 포커스는 먼저 실행하고 이름과 설정은 읽지 않는다.</summary>
    [Fact]
    public void AlertRunsBeforeDisabledMonitor()
    {
        var state = new MonitorTimeState { Alert = 1 }; int focuses = 0;
        ClientMetaParticipantMonitor.Notify(state, ReadOnlyMemory<byte>.Empty, new() { Focused = () => false, Focus = () => focuses++ });
        Assert.Equal(1, focuses);
        state.Alert = 0; ClientMetaParticipantMonitor.Notify(state, ReadOnlyMemory<byte>.Empty, new());
    }

    /// <summary>다른 참가자의 이름은 메시지 설정 조회 뒤 같은 바이트에서 다시 읽는다.</summary>
    [Fact]
    public void OtherNameIsRereadAfterMessageLookup()
    {
        byte[] name = Encoding.ASCII.GetBytes("Old\0"); var state = new MonitorTimeState { Monitor = 1 }; var calls = new List<string>();
        ClientMetaParticipantMonitor.Notify(state, name, new()
        {
            Handle = () => "mine\0"u8.ToArray(), Message = () => { calls.Add("message"); "New\0"u8.CopyTo(name); return "hello"; },
            Format = () => { calls.Add("format"); return "front"; }, Submit = (format, line) => calls.Add(format + "|" + line),
        });
        Assert.Equal(new[] { "message", "format", "front|New: hello\n" }, calls);
    }

    /// <summary>자기 Handle은 ASCII 대소문자를 무시하고 EVERYONE 대상을 선택한다.</summary>
    [Fact]
    public void OwnNameUsesEveryone()
    {
        string? result = null;
        ClientMetaParticipantMonitor.Notify(new() { Monitor = 1 }, "mInE\0"u8.ToArray(), new()
        { Handle = () => "Mine\0"u8.ToArray(), Message = () => "ready", Format = () => "f", Submit = (_, line) => result = line });
        Assert.Equal("EVERYONE: ready\n", result);
    }

    /// <summary>종료 NUL을 포함한 원본 256바이트 경계에서 넘칠 때는 format 조회보다 먼저 실패한다.</summary>
    [Fact]
    public void FormatCapacityIncludesTerminator()
    {
        int formats = 0; string? line = null; string message = new('x', 244);
        var hooks = new ClientMetaParticipantMonitorHooks { Handle = () => "a\0"u8.ToArray(), Message = () => message,
            Format = () => { formats++; return "f"; }, Submit = (_, value) => line = value };
        ClientMetaParticipantMonitor.Notify(new() { Monitor = 1 }, "A\0"u8.ToArray(), hooks);
        Assert.Equal(255, line!.Length); Assert.Equal(1, formats); message += "x";
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientMetaParticipantMonitor.Notify(new() { Monitor = 1 }, "A\0"u8.ToArray(), hooks));
        Assert.Equal(1, formats);
    }

    /// <summary>자기 Handle의 NUL이 없으면 참가자 메시지 설정보다 먼저 실패한다.</summary>
    [Fact]
    public void MissingOwnTerminatorFailsBeforeMessage()
    {
        bool read = false;
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientMetaParticipantMonitor.Notify(new() { Monitor = 1 }, "peer\0"u8.ToArray(),
            new() { Handle = () => new byte[] { 65 }, Message = () => { read = true; return "unused"; } }));
        Assert.False(read);
    }
}
