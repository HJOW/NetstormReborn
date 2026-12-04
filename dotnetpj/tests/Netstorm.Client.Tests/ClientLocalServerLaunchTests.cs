using System.Buffers.Binary;
using Netstorm.Core.Original;

// 로컬 서버 실행 상태의 검색 순서와 실패 접두를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>State37의 실제 장치 선택과 공통 확정 경계다.</summary>
public sealed class ClientLocalServerLaunchTests
{
    /// <summary>현재37과 다음 블록을 서로 다른 물리로 준비한다.</summary>
    private static LocalMissionStateStorage State()
    {
        var state = new LocalMissionStateStorage { Current = new byte[144], Next = new byte[144] };
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, 37); return state;
    }

    /// <summary>첫 실제 파일까지만 차례로 검사하고 lan 대기0으로 실행한다.</summary>
    [Fact]
    public void FirstAvailableCandidateIsLaunchedAfterEarlierFailures()
    {
        var state = State(); var calls = new List<string>();
        var hooks = new ClientLocalServerLaunchHooks
        {
            Progress = () => calls.Add("progress"), CloseDiscovery = () => calls.Add("close"), Executable = () => { calls.Add("name"); return "R.exe"; },
            Format = (prefix, name) => { calls.Add("format:" + prefix); return prefix + name; },
            Exists = candidate => { calls.Add("exists:" + candidate); return candidate.StartsWith(@"..\..\r\", StringComparison.Ordinal) ? 1u : 0u; },
            Launch = (file, args, wait) => { calls.Add("launch:" + file); Assert.Equal("lan", args); Assert.Equal(0u, wait); Assert.Equal(34u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span)); },
        };
        Assert.Equal(LocalMissionParentResult.Commit, ClientLocalServerLaunch.Run(state, hooks));
        Assert.Equal(38u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        Assert.Equal(new[] { "progress", "close", "name", @"format:.\debug\", @"exists:.\debug\R.exe", @"format:..\r\debug\", @"exists:..\r\debug\R.exe", @"format:..\..\r\debug\", @"exists:..\..\r\debug\R.exe", @"launch:..\..\r\debug\R.exe" }, calls);
    }

    /// <summary>여섯 후보가 없으면 실행 없이 다음 검색34를 남긴다.</summary>
    [Fact]
    public void MissingCandidatesRescheduleSearchInOriginalOrder()
    {
        var state = State(); var candidates = new List<string>();
        var hooks = new ClientLocalServerLaunchHooks
        {
            Progress = () => { }, CloseDiscovery = () => { }, Executable = () => "R.exe",
            Format = (prefix, name) => prefix + name, Exists = candidate => { candidates.Add(candidate); return 0; },
        };
        _ = ClientLocalServerLaunch.Run(state, hooks); Assert.Equal(34u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        Assert.Equal(new[] { @".\debug\R.exe", @"..\r\debug\R.exe", @"..\..\r\debug\R.exe", @".\r\debug\R.exe", @".\R.exe", @"..\R.exe" }, candidates);
    }

    /// <summary>실행 장치가 실패하면 앞선 검색34 쓰기를 유지하고 성공38을 만들지 않는다.</summary>
    [Fact]
    public void LaunchFailurePreservesReachedState()
    {
        var state = State(); int count = 0;
        var hooks = new ClientLocalServerLaunchHooks
        {
            Progress = () => { }, CloseDiscovery = () => { }, Executable = () => "R.exe", Format = (prefix, name) => prefix + name,
            Exists = _ => ++count == 1 ? 0u : 1u, Launch = (_, _, _) => throw new InvalidOperationException("실제 실행 실패"),
        };
        Assert.Throws<InvalidOperationException>(() => ClientLocalServerLaunch.Run(state, hooks));
        Assert.Equal(34u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
    }
}
