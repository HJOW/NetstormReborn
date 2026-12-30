using System.Buffers.Binary;
using Netstorm.Core.Original;

// 메타 Challenge 로그인 결과의 현재 상태와 실패 접두를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>NativeMetaConnectedState.cpp의 State28 본체를 검사한다.</summary>
public sealed class ClientMetaLoginStateTests
{
    /// <summary>실제 독립 상태와 준비된 현재 CS를 만든다.</summary>
    private static ClientMetaLoginGlobals Scene(uint result)
    {
        var state = new LocalMissionStateStorage { Current = new byte[144], Phase = new byte[144], Immediate = new byte[144] };
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, 28); BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x38..], result);
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare());
        return new() { State = state, Challenge = challenge, Zone = new() };
    }

    /// <summary>성공은 CS 초기화와 상태 요청 뒤 현재 단계의 영역을 다시 읽는다.</summary>
    [Fact]
    public void SuccessResetsCurrentChallengeBeforeRequestAndReadsCurrentZone()
    {
        var g = Scene(1); g.Challenge.Bytes.Span.Fill(0xa5); var calls = new List<string>();
        var hooks = new ClientMetaLoginHooks
        {
            Request = number => { Assert.Equal(29u, number); Assert.Equal(0, g.Challenge.Bytes.Span[0]); BinaryPrimitives.WriteUInt32LittleEndian(g.State.Phase.Span[0x34..], 77); calls.Add("request"); },
            ResetCamera = () => { Assert.Equal(77u, g.Zone.Value); calls.Add("camera"); },
        };
        Assert.Equal(LocalMissionParentResult.Commit, ClientMetaLoginState.Run(g, hooks)); Assert.Equal(["request", "camera"], calls);
    }

    /// <summary>실패 문구와 진행 효과 뒤 현재 결과를 재조회하고 실제 serial을 즉시 상태에 둔다.</summary>
    [Fact]
    public void FailureRechecksReasonAfterProgressAndStoresActualSerial()
    {
        var g = Scene(3); var calls = new List<string>();
        var hooks = new ClientMetaLoginHooks
        {
            Translate = text => { calls.Add("번역:" + text); return text; },
            Format = (pattern, reason) => { calls.Add("서식:" + reason); return pattern.Replace("%s", reason); },
            Progress = _ => { calls.Add("progress"); BinaryPrimitives.WriteUInt32LittleEndian(g.State.Current.Span[0x38..], 5); },
            Tell = section => { calls.Add(section); return 123; },
            Request = value => { Assert.Equal(123u, BinaryPrimitives.ReadUInt32LittleEndian(g.State.Immediate.Span[0x3c..])); calls.Add("request" + value); },
            ResetCamera = () => calls.Add("camera"),
        };
        _ = ClientMetaLoginState.Run(g, hooks);
        Assert.Equal(["번역:Challenge server login denied:%s", "번역:Unknown error", "번역:Player already logged in", "서식:Player already logged in", "progress", "CSLServerFull", "request32", "camera"], calls);
    }

    /// <summary>표 밖 이유는 Unknown의 첫 번역 결과를 다시 번역하며 선택하지 않은 효과는 요구하지 않는다.</summary>
    [Fact]
    public void UnknownReasonUsesTwoCurrentTranslations()
    {
        // 번역 요청을 기록하고 표식을 씌워 돌려준다.
        var calls = new List<string>(); string Translate(string value) { calls.Add(value); return "번역(" + value + ")"; }
        Assert.Equal("번역(번역(Unknown error))", ClientMetaLoginState.Reason(-1, Translate));
        Assert.Equal(["Unknown error", "번역(Unknown error)"], calls);
        var g = Scene(0); Assert.Throws<InvalidOperationException>(() => ClientMetaLoginState.Run(g, new() { Translate = value => value }));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(g.State.Immediate.Span[0x3c..]));
    }
}
