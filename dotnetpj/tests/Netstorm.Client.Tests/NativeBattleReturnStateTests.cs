using System.Buffers.Binary;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 NativeBattleReturnStateTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj `NativeBattleReturnState` 이식의 State6 배경·출처·BattleOver·옵션 분기를 검증한다.</summary>
/// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 중단 복귀 State6의 `BattleOver3` 표시 경로를 고정하려고 추가했다.</remarks>
public sealed class NativeBattleReturnStateTests
{
    /// <summary>다섯 144BYTE 블록을 가진 상태 저장소를 만든다.</summary>
    private static LocalMissionStateStorage CreateStateStorage() => new()
    {
        Old = new byte[144],
        Phase = new byte[144],
        Immediate = new byte[144],
        Current = new byte[144],
        Next = new byte[144],
    };

    /// <summary>결과 3(중단)은 titleMenu 배경·prefix·Fort 뒤 `BattleOver3` Tell을 호출하고 결과를 0으로 지운다.</summary>
    [Fact]
    public void Outcome3SetsTitleMenuAndRunsBattleOver3Tell()
    {
        var state = CreateStateStorage();
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, 6);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Phase.Span, 14);
        var source = new UIntBox { Value = 0 };
        var outcome = new UIntBox { Value = 3 };
        byte[] background = new byte[80];
        var calls = new List<string>();

        LocalMissionParentResult result = NativeBattleReturnState.Install(
            new NativeBattleReturnGlobals(state, source, outcome, () => true, background),
            new NativeBattleReturnHooks
            {
                DeleteSavedState = () => calls.Add("delete"),
                RequestMusic = name => calls.Add("music:" + name),
                SourceBackground = _ => null,
                LeaveBattle = () => calls.Add("leave"),
                Prefix = () => calls.Add("prefix"),
                InstallFort = saved =>
                {
                    calls.Add("fort:" + saved.Outcome + ":" + saved.Source);
                    // Tell 호출 전 결과 변경도 Complete가 0으로 덮어쓰는지 함께 확인한다.
                    outcome.Value = 99;
                    NativeBattleReturnState.Complete(saved, outcome, new NativeBattleReturnTailHooks
                    {
                        Tell = section => calls.Add("tell:" + section),
                        MultiplayerOptions = () => calls.Add("mpOptions"),
                    });
                    return LocalMissionParentResult.Commit;
                },
            });

        Assert.Equal(LocalMissionParentResult.Commit, result);
        Assert.Equal(0u, outcome.Value);
        Assert.Equal((byte)'t', background[0]);
        Assert.Equal(["leave", "prefix", "fort:3:0", "tell:BattleOver3"], calls);
    }

    /// <summary>결과 0은 Fort 뒤 Multiplayer Options 공장을 선택한다.</summary>
    [Fact]
    public void Outcome0CallsMultiplayerOptionsAfterFort()
    {
        var state = CreateStateStorage();
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, 6);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Phase.Span, 14);
        var source = new UIntBox { Value = 0 };
        var outcome = new UIntBox { Value = 0 };
        byte[] background = new byte[80];
        background[0] = (byte)'x';
        var calls = new List<string>();

        NativeBattleReturnState.Install(
            new NativeBattleReturnGlobals(state, source, outcome, () => false, background),
            new NativeBattleReturnHooks
            {
                DeleteSavedState = () => calls.Add("delete"),
                RequestMusic = name => calls.Add("music:" + name),
                SourceBackground = _ => null,
                LeaveBattle = () => calls.Add("leave"),
                Prefix = () => calls.Add("prefix"),
                InstallFort = saved =>
                {
                    NativeBattleReturnState.Complete(saved, outcome, new NativeBattleReturnTailHooks
                    {
                        Tell = section => calls.Add("tell:" + section),
                        MultiplayerOptions = () => calls.Add("mpOptions"),
                    });
                    return LocalMissionParentResult.Commit;
                },
            });

        Assert.Equal((byte)0, background[0]);
        Assert.Equal(["prefix", "mpOptions"], calls);
    }
}
