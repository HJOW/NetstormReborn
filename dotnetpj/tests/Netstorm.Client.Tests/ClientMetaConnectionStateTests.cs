using System.Buffers.Binary;
using Netstorm.Core.Original;

// 메타 접속 상태의 현재 물리와 원문 효과 순서를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>MetaConnectionRuntime.cpp의 상태 20~27 부모를 검사한다.</summary>
public sealed class ClientMetaConnectionStateTests
{
    /// <summary>선택 상태와 남은 140바이트를 구분하는 실제 상태 저장소다.</summary>
    private static LocalMissionStateStorage State(uint selected)
    {
        var state = new LocalMissionStateStorage { Current = new byte[144], Next = new byte[144], Immediate = new byte[144] };
        state.Next.Span.Fill(0xa5); BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, selected);
        BinaryPrimitives.WriteInt32LittleEndian(state.Current.Span[0x44..], -7); return state;
    }

    /// <summary>상태 21은 현재 번호로 읽고 접속 결과와 무관하게 다음 상태만 쓴다.</summary>
    [Fact]
    public void RootConnectReadsCurrentAndPreservesNextTail()
    {
        var state = State(21); var calls = new List<string>();
        var hooks = new ClientMetaConnectionHooks
        {
            Progress = text => calls.Add(text), RootAddress = number => { calls.Add($"번호:{number}"); return "127.0.0.1"; },
            Connect = (address, port, challenge) => { calls.Add($"{address}:{port}/{challenge}"); return false; },
        };
        Assert.Equal(LocalMissionParentResult.Commit, ClientMetaConnectionState.Run(21, state, hooks));
        Assert.Equal(["Contacting Root Server.", "번호:-7", "127.0.0.1:0/0"], calls);
        Assert.Equal(22u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        Assert.All(state.Next.Span[4..].ToArray(), value => Assert.Equal(0xa5, value));
    }

    /// <summary>Root 접속은 상태 조회 뒤 열림을 확인하며 실패·대기·성공 순서를 유지한다.</summary>
    [Theory]
    [InlineData(-1, true, "status,open,disconnect,progress,request20", 0xa5a5a5a5u)]
    [InlineData(0, true, "status,open", 22u)]
    [InlineData(1, true, "status,open,login,request23", 0xa5a5a5a5u)]
    [InlineData(1, false, "status,open,disconnect,progress,request20", 0xa5a5a5a5u)]
    public void RootStatusUsesOriginalOrder(int status, bool open, string expected, uint next)
    {
        var state = State(22); var calls = new List<string>();
        var hooks = new ClientMetaConnectionHooks
        {
            Status = id => { Assert.Equal(10, id); calls.Add("status"); return status; },
            IsOpen = id => { Assert.Equal(10, id); calls.Add("open"); return open; },
            Disconnect = id => { Assert.Equal(10, id); calls.Add("disconnect"); }, Progress = _ => calls.Add("progress"),
            RootLogin = id => { Assert.Equal(10u, id); calls.Add("login"); }, Request = id => calls.Add("request" + id),
        };
        _ = ClientMetaConnectionState.Run(22, state, hooks);
        Assert.Equal(expected, string.Join(',', calls)); Assert.Equal(next, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
    }

    /// <summary>Challenge 주소가 없으면 진단 뒤 접속 실패로 돌아가고 성공은 실제 연결 11을 사용한다.</summary>
    [Fact]
    public void ChallengeSelectionAndStatusPreserveFailurePrefix()
    {
        var state = State(25); var calls = new List<string>();
        // 주소가 없으면 원문은 종료되지만 여기서는 접속 실패(20)로 돌아간다. 2026-12-25 2.471
        var missing = new ClientMetaConnectionHooks { Progress = _ => calls.Add("progress"), ChallengeAddress = _ => null, Diagnostic = _ => calls.Add("diagnostic"), Request = id => calls.Add("request" + id) };
        _ = ClientMetaConnectionState.Run(25, state, missing);
        Assert.Equal(["progress", "diagnostic", "request20"], calls); Assert.Equal(0xa5a5a5a5u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, 26); calls.Clear();
        var success = new ClientMetaConnectionHooks
        {
            Status = id => { Assert.Equal(11, id); calls.Add("status"); return 1; },
            IsOpen = id => { Assert.Equal(11, id); calls.Add("open"); return true; },
            ChallengeLogin = () => calls.Add("login"), Progress = _ => calls.Add("progress"), Request = id => calls.Add("request" + id),
        };
        _ = ClientMetaConnectionState.Run(26, state, success);
        Assert.Equal(["status", "open", "login", "progress", "request27"], calls);
    }

    /// <summary>현재 번호가 다르면 어떤 장치도 실행하지 않으며 27은 별도 효과 없이 확정한다.</summary>
    [Fact]
    public void RejectsWrongCurrentAndCommitsAwaitingReply()
    {
        var state = State(27); Assert.Throws<InvalidOperationException>(() => ClientMetaConnectionState.Run(26, state, new()));
        Assert.Equal(LocalMissionParentResult.Commit, ClientMetaConnectionState.Run(27, state, new()));
    }
}
