using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using System.Buffers.Binary;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawBattleReconnectTests 형식이 있다.
namespace Netstorm.Core.Tests;

/// <summary>서버 재접속(cpp RawBattleReconnect)의 후보 선택을 고정한다. 2026-12-20 2.352에서 추가했다.</summary>
public sealed class RawBattleReconnectTests
{
    /// <summary>서버 소유자 2, 접속자 1인 두 참가자 장면에서 재접속을 실행한다.</summary>
    private static (bool Result, List<string> Log, LocalMissionStateStorage State, byte[] Players) Run(uint mine, uint subscriberOfOne, bool secondActive)
    {
        var players = new byte[9 * 180];
        BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(2 * 180 + 0x50), 0x10au);
        BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(180 + 0x50), 0x43u);
        BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(180 + 0x2c), subscriberOfOne);
        if (secondActive)
        {
            // 후보 순환은 서버 다음 소유자(3)부터다.
            BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(3 * 180 + 0x50), 0x03u);
            BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(3 * 180 + 0x2c), 77);
            "10.0.0.5\0"u8.CopyTo(players.AsSpan(3 * 180 + 0x30));
        }

        var state = new LocalMissionStateStorage { Current = new byte[144], Next = new byte[144] };
        var log = new List<string>();
        bool result = RawBattleReconnect.Reconnect(false, new BattleReconnectGlobals
        {
            State = state, AbortPending = new(), ScriptBreak = new(), SourceType = new() { Value = 5 }, MySubscriber = new() { Value = mine },
            RestoreOwner = new(), RestoreSubscriber = new() { Value = mine }, NoRestartSerial = new(),
            PreviousHandle = "me\0"u8.ToArray(), Handle = new byte[64], Players = () => players,
        }, new BattleReconnectHooks
        {
            BattleFinished = () => false, Checking = () => false, CloseAll = () => log.Add("close"), ReadSaved = () => log.Add("read"),
            TakeServer = () => log.Add("take"), DeleteSaved = () => log.Add("delete"), SetHandle = name => log.Add("handle " + name),
            Log = text => log.Add("log"), GamePort = () => 6799, LocalSp = () => 1500, Assertion = (_, _) => log.Add("assert"),
            SerialAlive = _ => false, TellNotRestart = () => 9,
        });
        return (result, log, state, players);
    }

    /// <summary>서버가 끊기고 접속자가 나 하나면 상태 15를 써서 서버를 인수한다.</summary>
    [Fact]
    public void OnlySurvivorTakesOverServer()
    {
        var (result, log, state, _) = Run(mine: 41, subscriberOfOne: 41, secondActive: false);
        Assert.False(result);
        Assert.Equal(["close", "read", "take"], log);
        Assert.Equal(15u, BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span));
    }

    /// <summary>다음 후보가 다른 참가자면 그 주소와 포트로 다음 상태 7을 쓴다.</summary>
    [Fact]
    public void RemoteCandidateSchedulesRejoin()
    {
        var (result, log, state, _) = Run(mine: 41, subscriberOfOne: 41, secondActive: true);
        Assert.True(result);
        Assert.Contains("log", log);
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        Assert.Equal(6799u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span[(31 * 4)..]));
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span[(33 * 4)..]));
        Assert.Equal((byte)'1', state.Next.Span[0x54]);
    }
}
