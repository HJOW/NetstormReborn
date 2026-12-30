using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Input;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 NativeMetaSailTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>메타 항해·참가 입력(cpp NativeMetaSail)의 명령 분기와 좌표 해석을 고정한다. 2026-12-20 2.341에서 추가했다.</summary>
public sealed class NativeMetaSailTests
{
    /// <summary>호출 기록을 남기는 장치를 만든다.</summary>
    private static NativeMetaSailInputHooks Hooks(List<string> log, int diagnostics, uint free) => new()
    {
        PassedDiagnostics = () => diagnostics,
        NoShowWarning = () => 0,
        ServerSelection = () => 0,
        FreeSlots = _ => free,
        Tell = section => log.Add("tell " + section),
        Join = parameter => log.Add("join " + parameter),
        Sail = (x, y) => log.Add($"sail {BitConverter.UInt32BitsToSingle(x)} {BitConverter.UInt32BitsToSingle(y)}"),
        Suppress = () => log.Add("suppress"),
    };

    /// <summary>항해 명령은 상위 WORD를 부호 있는 X, 하위 WORD를 Y로 읽는다. 뗌은 장치를 만들지 않고 소비한다.</summary>
    [Fact]
    public void PositionCommandSplitsPackedCoordinates()
    {
        var log = new List<string>();
        Assert.True(NativeMetaSail.Dispatch(new InputEvent(NativeMetaSail.PositionCommand, 0, unchecked((int)0xfffe0007u)), () => Hooks(log, 1, 0)));
        Assert.True(NativeMetaSail.Dispatch(new InputEvent(NativeMetaSail.PositionCommand | InputCode.Release, 0, 1),
            () => throw new InvalidOperationException("뗌은 장치를 읽지 않는다")));
        Assert.False(NativeMetaSail.Dispatch(new InputEvent(InputCode.LeftButton, 1, 1), () => Hooks(log, 1, 0)));
        Assert.Equal(["sail -2 7"], log);
    }

    /// <summary>진단 실패이고 좌석이 모두 빈 전투의 참가는 먼저 경고한다. 확인 명령은 바로 참가하고 억제 명령은 설정을 먼저 저장한다.</summary>
    [Fact]
    public void JoinWarnsOnlyForEmptyBattleWithFailedDiagnostics()
    {
        var log = new List<string>();
        NativeMetaSail.Dispatch(new InputEvent(NativeMetaSail.JoinCommand, 0, 0x102), () => Hooks(log, 0, 8));
        NativeMetaSail.Dispatch(new InputEvent(NativeMetaSail.JoinCommand, 0, 0x102), () => Hooks(log, 0, 7));
        NativeMetaSail.Dispatch(new InputEvent(NativeMetaSail.ConfirmedJoinCommand, 0, 3), () => Hooks(log, 0, 8));
        NativeMetaSail.Dispatch(new InputEvent(NativeMetaSail.SuppressedJoinCommand, 0, 4), () => Hooks(log, 0, 8));
        Assert.Equal(["tell WarnFailedDiags(258)", "join 258", "join 3", "suppress", "join 4"], log);
    }
}
