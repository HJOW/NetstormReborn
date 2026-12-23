using System.Buffers.Binary;
using System.Text;
using Netstorm.Core.Original;

// 메타 로컬 검색의 실제 상태와 연결 순서를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>MetaConnectionRuntime.cpp의 State34~38 분기를 검사한다.</summary>
public sealed class ClientMetaSearchStateTests
{
    /// <summary>각 상태 블록을 독립 물리로 준비한다.</summary>
    private static LocalMissionStateStorage State(uint selected)
    {
        var state = new LocalMissionStateStorage { Current = new byte[144], Next = new byte[144], Immediate = new byte[144] };
        state.Next.Span.Fill(0xa5); state.Immediate.Span.Fill(0x5a);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, selected); return state;
    }

    /// <summary>검색 발견 뒤 현재 UDP를 닫고 실제 주소와 포트로 연결한 뒤만 상태를 예약한다.</summary>
    [Fact]
    public void FoundServerConnectsAfterDiscoveryCloses()
    {
        var state = State(36); Encoding.ASCII.GetBytes("192.168.0.4\0").CopyTo(state.Current.Span[8..]);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x30..], 6789); var calls = new List<string>();
        var hooks = new ClientMetaSearchHooks
        {
            Progress = (text, protocol) => calls.Add(text + "/" + protocol), CloseDiscovery = () => calls.Add("close"),
            Disconnect = id => calls.Add("disconnect" + id), Connect = (host, port, mode) => { calls.Add($"{host}/{port}/{mode}"); return false; },
        };
        Assert.Equal(LocalMissionParentResult.Commit, ClientMetaSearchState.Run(36, state, hooks));
        Assert.Equal(["Local %s server found./True", "close", "disconnect13", "192.168.0.4/6789/1"], calls);
        Assert.Equal(26u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span[0x34..])); Assert.Equal(0xa5, state.Next.Span[4]);
    }

    /// <summary>주소 NUL이 없으면 닫기와 반납 접두는 유지하고 접속과 다음 상태는 실행하지 않는다.</summary>
    [Fact]
    public void MissingAddressKeepsReachedPrefix()
    {
        var state = State(36); state.Current.Span[8..].Fill(65); var calls = new List<string>();
        var hooks = new ClientMetaSearchHooks { Progress = (_, _) => calls.Add("progress"), CloseDiscovery = () => calls.Add("close"), Disconnect = _ => calls.Add("disconnect") };
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientMetaSearchState.Run(36, state, hooks));
        Assert.Equal(["progress", "close", "disconnect"], calls); Assert.Equal(0xa5a5a5a5u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
    }

    /// <summary>자기 주소의 실패를 구분하고, 성공이면 주소 값과 무관하게 루프백으로 접속하며 즉시 상태 꼬리를 보존한다(CPP1547, 2.405).</summary>
    [Fact]
    public void LocalAddressSelectsFailureOrChallengeConnect()
    {
        var state = State(38); var calls = new List<string>(); byte[] address = new byte[20];
        var hooks = new ClientMetaSearchHooks
        {
            LocalAddress = () => address, Progress = (text, _) => calls.Add(text), Request = id => calls.Add("request" + id),
            Connect = (host, port, mode) => { calls.Add($"{host}/{port}/{mode}"); return false; },
        };
        _ = ClientMetaSearchState.Run(38, state, hooks);
        Assert.Equal(["Root Server login failure.", "request20"], calls); calls.Clear();
        address[0] = 2; address[4] = 192; address[5] = 168; address[6] = 1; address[7] = 42;
        _ = ClientMetaSearchState.Run(38, state, hooks);
        Assert.Equal(["127.0.0.1/0/1"], calls); Assert.Equal(26u, BinaryPrimitives.ReadUInt32LittleEndian(state.Immediate.Span));
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(state.Immediate.Span[0x34..])); Assert.Equal(0x5a, state.Immediate.Span[4]); calls.Clear();
        // 다중 어댑터: hostname 첫 주소가 가상 어댑터(172.30.240.1)여도 루프백으로 접속한다.
        address[4] = 172; address[5] = 30; address[6] = 240; address[7] = 1;
        _ = ClientMetaSearchState.Run(38, state, hooks);
        Assert.Equal(["127.0.0.1/0/1"], calls);
    }

    /// <summary>34와 35는 같은 실제 검색 상태만 빌리고 서버 시작의 반환도 바꾸지 않는다.</summary>
    [Fact]
    public void SearchRequiresSameStateAndLaunchReturnsParentResult()
    {
        var state = State(34); var hooks = new ClientMetaSearchHooks { Search = new() { State = State(34) }, Random = new() };
        Assert.Throws<InvalidOperationException>(() => ClientMetaSearchState.Run(34, state, hooks));
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, 37);
        Assert.Equal(LocalMissionParentResult.Commit, ClientMetaSearchState.Run(37, state, new() { LaunchServer = () => LocalMissionParentResult.Commit }));
    }
}
