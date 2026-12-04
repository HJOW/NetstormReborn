using System.Buffers.Binary;
using Netstorm.Core.Original;

// 메타 접속 완료 상태의 현재 값과 원문 호출 순서를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>NativeMetaConnectedState.cpp의 State29~32를 검사한다.</summary>
public sealed class ClientMetaConnectedStateTests
{
    /// <summary>실제 독립 상태 블록과 공유 DWORD 상자를 만든다.</summary>
    private static ClientMetaConnectedGlobals Scene(uint selected)
    {
        var state = new LocalMissionStateStorage { Current = new byte[144], Next = new byte[144] };
        state.Next.Span.Fill(0xa5); BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, selected);
        return new() { State = state, MetadataMode = new(), Connected = new(), Notified = new() { Value = 1 },
            PeerIndex = new(), PeerValue = new(), Battle = new(), Seat = new(), GamePort = new() { Value = 6799 } };
    }

    /// <summary>로그인 뒤 현재 포트를 고정하고 캐시를 초기화한 뒤 수신기를 연다.</summary>
    [Fact]
    public void ConnectedSetupUsesCurrentPortAndInvalidatesBeforeListen()
    {
        var g = Scene(29); var calls = new List<string>();
        var hooks = new ClientMetaConnectedHooks
        {
            CloseProgress = () => { Assert.Equal(0u, g.MetadataMode.Value); calls.Add("close"); },
            Display = () => { Assert.Equal(1u, g.MetadataMode.Value); Assert.Equal(1u, g.Connected.Value); calls.Add("display"); },
            RootLogin = id => { Assert.Equal(11u, id); g.GamePort.Value = 7000; calls.Add("login"); },
            Listen = port => { Assert.Equal(7000u, port); Assert.Equal(uint.MaxValue, g.PeerIndex.Value); Assert.Equal(uint.MaxValue, g.PeerValue.Value); Assert.Equal(uint.MaxValue, g.Battle.Value); Assert.Equal(uint.MaxValue, g.Seat.Value); Assert.Equal(0u, g.Notified.Value); calls.Add("listen"); },
        };
        Assert.Equal(LocalMissionParentResult.Commit, ClientMetaConnectedState.Run(29, g, hooks));
        Assert.Equal(["close", "display", "login", "listen"], calls);
        Assert.Equal(33u, BinaryPrimitives.ReadUInt32LittleEndian(g.State.Next.Span)); Assert.Equal(0xa5, g.State.Next.Span[4]);
    }

    /// <summary>표시 실패 시 앞선 모드 쓰기만 남고 이후 로그인·예약은 수행하지 않는다.</summary>
    [Fact]
    public void FailedDisplayRetainsOnlyReachedPrefix()
    {
        var g = Scene(29); var calls = new List<string>();
        var hooks = new ClientMetaConnectedHooks { CloseProgress = () => calls.Add("close"), Display = () => throw new InvalidOperationException("표시 실패"), RootLogin = _ => calls.Add("login") };
        Assert.Throws<InvalidOperationException>(() => ClientMetaConnectedState.Run(29, g, hooks));
        Assert.Equal(["close"], calls); Assert.Equal(1u, g.MetadataMode.Value); Assert.Equal(1u, g.Connected.Value);
        Assert.Equal(0u, g.PeerIndex.Value); Assert.Equal(0xa5a5a5a5u, BinaryPrimitives.ReadUInt32LittleEndian(g.State.Next.Span));
    }

    /// <summary>현재 모달 조회가 변경한 serial을 다시 읽고 없거나 다른 경우에만 20을 요청한다.</summary>
    [Fact]
    public void ModalComparisonReadsCurrentAfterCallback()
    {
        var g = Scene(32); var calls = new List<uint>();
        var hooks = new ClientMetaConnectedHooks { ModalSerial = () => { BinaryPrimitives.WriteUInt32LittleEndian(g.State.Current.Span[0x3c..], 7); return 7; }, Request = calls.Add };
        _ = ClientMetaConnectedState.Run(32, g, hooks);
        Assert.Empty(calls); Assert.Equal(32u, BinaryPrimitives.ReadUInt32LittleEndian(g.State.Next.Span));
        _ = ClientMetaConnectedState.Run(32, g, new() { ModalSerial = () => null, Request = calls.Add }); Assert.Equal([20u], calls);
    }

    /// <summary>안내 상태는 번역과 표시 뒤 연결을 내리고 복귀 상태는 바로 연결을 켠다.</summary>
    [Fact]
    public void ProgressAndReconnectUseCurrentFlag()
    {
        var g = Scene(30); g.Connected.Value = 1; var calls = new List<string>();
        _ = ClientMetaConnectedState.Run(30, g, new() { Translate = text => { calls.Add("translate"); return text; }, Progress = _ => { Assert.Equal(1u, g.Connected.Value); calls.Add("progress"); } });
        Assert.Equal(["translate", "progress"], calls); Assert.Equal(0u, g.Connected.Value);
        BinaryPrimitives.WriteUInt32LittleEndian(g.State.Current.Span, 31); _ = ClientMetaConnectedState.Run(31, g, new()); Assert.Equal(1u, g.Connected.Value);
    }
}
