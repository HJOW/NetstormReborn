using System.Buffers.Binary;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawBattleCompletionTests 형식이 있다.
namespace Netstorm.Core.Tests;

/// <summary>cpppj `RawBattleCompletion` 이식의 팀·플래그 종료 관문과 프레임 처리를 검증한다.</summary>
/// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 `2bh`의 `PlayerUiBusy` 원문 결선을 고정하려고 추가했다.</remarks>
public sealed class RawBattleCompletionTests
{
    /// <summary>Player 기록의 지정 오프셋에 DWORD 값을 쓴다.</summary>
    private static void WriteWord(byte[] players, uint owner, int offset, uint value) =>
        BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan((int)owner * 180 + offset, 4), value);

    /// <summary>양방향 동맹과 비관전자 수에 따른 팀 종료 판정을 확인한다.</summary>
    [Fact]
    public void TeamAndFlagFinishedEvaluateLivePlayersAndAlliances()
    {
        byte[] players = new byte[9 * 180];
        byte[] options = new byte[87];
        uint[] alliances = new uint[81];
        bool connected = true, boss = true;
        uint scriptBreak = 0;
        double loginEnd = 0;
        bool[] dead = new bool[9];

        WriteWord(players, 1, 0x2c, 0x1001);
        WriteWord(players, 1, 0x50, 0x23);
        WriteWord(players, 2, 0x2c, 0x1002);
        WriteWord(players, 2, 0x50, 0x23);

        var completion = new RawBattleCompletion(new BattleCompletionGlobals
        {
            Players = players,
            Options = options,
            Alliances = alliances,
            Battle = () => true,
            MissionPost = () => false,
            Boss = () => boss,
            ScriptBreak = () => scriptBreak,
            LoginEnd = () => loginEnd,
        }, new BattleCompletionHooks
        {
            ServerConnection = () => connected,
            PriestDead = owner => dead[owner],
        });

        Assert.False(completion.Finished());

        // 양방향 동맹을 맺으면 TeamFinished가 참이 된다.
        alliances[2 * 9 + 1] = 1;
        alliances[1 * 9 + 2] = 1;
        Assert.True(completion.TeamFinished());
        Assert.True(completion.Finished());

        // 동맹을 풀고 한쪽 사제가 죽어도 TeamFinished가 참이다.
        alliances[2 * 9 + 1] = 0;
        dead[2] = true;
        Assert.True(completion.TeamFinished());

        // 둘 다 살아 있지만 scriptBreak가 1이면(로그인 미완료) Finished는 거짓이다.
        dead[2] = false;
        scriptBreak = 1;
        Assert.False(completion.Finished());

        // 플래그 종료: 비방장이 두 접속자 모두 0x80 플래그가 켜져 있으면 참이다.
        scriptBreak = 0;
        boss = false;
        WriteWord(players, 1, 0x50, 0xa3);
        WriteWord(players, 2, 0x50, 0xa3);
        Assert.True(completion.FlagFinished(1));
        Assert.True(completion.Finished());
    }

    /// <summary>완료 프레임은 5 settle 프레임 후 저장 파일을 지우고 결과와 메뉴 복귀를 예약한다.</summary>
    [Fact]
    public void FrameSettlesAndRecordsResultBeforeQueueingMainMenu()
    {
        byte[] players = new byte[9 * 180];
        byte[] options = new byte[87];
        uint[] alliances = new uint[81];
        WriteWord(players, 1, 0x2c, 0x1001);
        WriteWord(players, 1, 0x50, 0x23);
        WriteWord(players, 2, 0x2c, 0x1002);
        WriteWord(players, 2, 0x50, 0x23);
        alliances[2 * 9 + 1] = 1;
        alliances[1 * 9 + 2] = 1;

        var completion = new RawBattleCompletion(new BattleCompletionGlobals
        {
            Players = players,
            Options = options,
            Alliances = alliances,
            Battle = () => true,
            MissionPost = () => false,
            Boss = () => true,
            ScriptBreak = () => 0,
            LoginEnd = () => 0,
        }, new BattleCompletionHooks
        {
            ServerConnection = () => true,
            PriestDead = _ => false,
        });

        var captureEnd = new DoubleBox { Value = 10.0 };
        var drawDeadline = new DoubleBox();
        var settle = new UIntBox { Value = 4 };
        var result = new UIntBox();
        var calls = new List<string>();
        var frameGlobals = new BattleCompletionFrameGlobals
        {
            Players = players,
            Server = () => false,
            Phase = () => 14,
            LocalOwner = () => 1,
            CaptureEnd = captureEnd,
            DrawDeadline = drawDeadline,
            SettleFrames = settle,
            Result = result,
            GameSeconds = () => 5.0,
        };
        var frameHooks = new BattleCompletionFrameHooks
        {
            WallSeconds = () => 12.0,
            CurrentDialog = () => 0,
            Assertion = (expr, _, _) => throw new InvalidOperationException(expr),
            DeleteSavedState = () => calls.Add("delete"),
            RejectDraw = () => calls.Add("rejectDraw"),
            QueueMainMenu = () => calls.Add("menu"),
        };

        // settle 4 → 5에서는 조기 반환한다.
        completion.Frame(frameGlobals, frameHooks);
        Assert.Equal(5u, settle.Value);
        Assert.Equal(0.0, captureEnd.Value);
        Assert.Empty(calls);

        // settle 5 이상에서 팀 종료를 확정하고 결과 1·메뉴 복귀를 예약한다.
        completion.Frame(frameGlobals, frameHooks);
        Assert.Equal(["delete", "menu"], calls);
        Assert.Equal(0u, settle.Value);
        Assert.Equal(1u, result.Value);
    }
}
