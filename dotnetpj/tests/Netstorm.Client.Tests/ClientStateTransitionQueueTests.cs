using System.Reflection;
using Netstorm.Client.Mission;

// State.cpp의 다음 루프 전환과 미션 요청 반납이 같은 현재 큐를 사용하는지 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>단일 수락·Poll 전후 순번·정확한 명령 취소와 배송 중 이미지 보존을 검증한다.</summary>
public sealed class ClientStateTransitionQueueTests
{
    /// <summary>빈 큐만 수락하며 조회/두 번째 Post는 현재 요청의 문자열·숫자를 바꾸지 않는다.</summary>
    [Fact]
    public void PostKeepsFirstRequestAndTakeTransfersSameValue()
    {
        var queue = new ClientStateTransitionQueue(); var first = new ClientDialogAction { Command = "A", Argument = "한글", CommandCode = 17, Parameter = 0x81234567 };
        Assert.False(queue.Pending); Assert.Null(queue.Take()); queue.Post(first); queue.Post(new() { Command = "B" });
        Assert.True(queue.Pending); Assert.True(queue.Pending); Assert.Same(first, queue.Take()); Assert.False(queue.Pending);
    }
    /// <summary>Poll 전에 있던 같은 요청만 같은 Tick에서 꺼내고 Poll 중 두 번째 Post는 원문처럼 무시한다.</summary>
    [Fact]
    public void TakeAfterPollConsumesOnlyPreexistingRequest()
    {
        var queue = new ClientStateTransitionQueue(); var first = new ClientDialogAction { Command = "A" }; queue.Post(first); int polls = 0;
        Assert.Same(first, queue.TakeAfterPoll(() => { polls++; queue.Post(new() { Command = "B" }); })); Assert.Equal(1, polls); Assert.False(queue.Pending);
    }
    /// <summary>빈 큐에서 Poll이 새 요청을 만들면 다음 Tick까지 보존한다.</summary>
    [Fact]
    public void NewlyPostedRequestWaitsUntilNextPoll()
    {
        var queue = new ClientStateTransitionQueue(); var action = new ClientDialogAction { Command = "A" };
        Assert.Null(queue.TakeAfterPoll(() => queue.Post(action))); Assert.True(queue.Pending);
        Assert.Same(action, queue.TakeAfterPoll(() => { }));
    }
    /// <summary>같은 객체를 취소 뒤 다시 넣어도 새 순번이므로 현재 Tick에서는 실행하지 않는다.</summary>
    [Fact]
    public void CancelAndRepostSameObjectDefersReplacement()
    {
        var queue = new ClientStateTransitionQueue(); var action = new ClientDialogAction { Command = "A" }; queue.Post(action);
        Assert.Null(queue.TakeAfterPoll(() => { Assert.True(queue.Cancel("A")); queue.Post(action); })); Assert.Same(action, queue.Take());
    }
    /// <summary>Poll 예외가 먼저 바꾼 요청을 되돌리거나 소비하지 않는다.</summary>
    [Fact]
    public void PollFailurePreservesReplacementPrefix()
    {
        var queue = new ClientStateTransitionQueue(); queue.Post(new() { Command = "A" }); var next = new ClientDialogAction { Command = "B" };
        Assert.Throws<IOException>(() => queue.TakeAfterPoll(() => { queue.Cancel("A"); queue.Post(next); throw new IOException("Poll 실패"); }));
        Assert.Same(next, queue.Take());
    }
    /// <summary>명령 대소문자를 구별하고 필수 Poll 누락은 요청을 소비하지 않는다.</summary>
    [Fact]
    public void ExactCommandAndMissingPollKeepCurrentRequest()
    {
        var queue = new ClientStateTransitionQueue(); var action = new ClientDialogAction { Command = "LoadMissionFort" }; queue.Post(action);
        Assert.False(queue.Cancel("loadmissionfort")); Assert.Throws<ArgumentNullException>(() => queue.TakeAfterPoll(null!)); Assert.Same(action, queue.Take());
    }
    /// <summary>uint64 순번 감김에서도0은 빈 요청으로 남기고 새 전환을 정상 수락한다.</summary>
    [Fact]
    public void SequenceWrapSkipsEmptySentinel()
    {
        var queue = new ClientStateTransitionQueue(); typeof(ClientStateTransitionQueue).GetField("_sequence", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(queue, ulong.MaxValue);
        var action = new ClientDialogAction { Command = "A" }; queue.Post(action); Assert.Same(action, queue.TakeAfterPoll(() => { }));
    }
    /// <summary>Guide의 두 로드 명령만 취소하고 다른 참조가 빌린 실제 Zone/요청 데이터는 보존한다.</summary>
    [Theory]
    [InlineData("LoadMissionFort", false)]
    [InlineData("LoadMissionWorld", false)]
    [InlineData("Other", true)]
    public void ReleaseLoadCancelsOnlyGuideCommands(string command, bool remains)
    {
        var queue = new ClientStateTransitionQueue(); var action = new ClientDialogAction { Command = command }; queue.Post(action);
        MissionFortLoadRequest? current = new() { Fort = "One" }; var borrowed = current; byte[] packet = new byte[512]; packet[14] = 1;
        MissionFortRequest.CaptureZone(current, packet); byte[] zone = current.Zone; MissionFortRequest.ReleaseLoad(queue, ref current);
        Assert.Null(current); Assert.Equal(remains, queue.Pending); if (remains) Assert.Same(action, queue.Take());
        Assert.Same(zone, borrowed.Zone); Assert.Equal(86, zone.Length); Assert.Equal("One", borrowed.Fort); Assert.False(borrowed.Consumed);
    }
}
