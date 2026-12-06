using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 일반 좌클릭 선택 뒤 Ctrl+special의 단일 지점 가상70 순회를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/SpecialPointerTrace.cpp의 단락·순회를 검사한다.</summary>
public sealed class SpecialPointerTraceTests
{
    /// <summary>투영·탐색·진단 호출을 순서대로 기록한다.</summary>
    [Fact]
    public void TracesCandidatesInFinderOrder()
    {
        var calls = new List<string>();
        var queue = new Queue<uint>([5u, 9u]);
        SpecialPointerTrace.TraceSpecialPointer(true, 2, new InputEvent(0x00010000, 11, 12), new()
        {
            Project = (x, y) => { calls.Add($"project:{x},{y}"); return new RawPathPoint(4f, 6f); },
            Begin = point => { calls.Add($"begin:{point.X},{point.Y}"); return queue.Dequeue(); },
            Trace = sid => calls.Add($"trace:{sid}"),
            Next = () => queue.Count == 0 ? 0 : queue.Dequeue(),
        });
        Assert.Equal(["project:11,12", "begin:4,6", "trace:5", "trace:9"], calls);
    }

    /// <summary>Ctrl을 떼거나 special이 0이면 장치를 요구하지 않는다.</summary>
    /// <param name="control">Ctrl 누름 여부다.</param>
    /// <param name="special">현재 special 누적값이다.</param>
    [Theory]
    [InlineData(false, 2u)]
    [InlineData(true, 0u)]
    public void SkippedWithoutControlOrSpecial(bool control, uint special)
    {
        int calls = 0;
        SpecialPointerTrace.TraceSpecialPointer(control, special, new InputEvent(0x00010000, 0, 0), new()
        {
            Project = (_, _) => { calls++; return new RawPathPoint(); },
            Begin = _ => { calls++; return 0; },
            Trace = _ => calls++,
            Next = () => { calls++; return 0; },
        });
        Assert.Equal(0, calls);
    }

    /// <summary>첫 조회가 0이면 투영·시작만 호출한다.</summary>
    [Fact]
    public void EmptyFirstCandidateStops()
    {
        var calls = new List<string>();
        SpecialPointerTrace.TraceSpecialPointer(true, 1, new InputEvent(0x00010000, 3, 4), new()
        {
            Project = (x, y) => { calls.Add($"project:{x},{y}"); return new RawPathPoint(); },
            Begin = _ => { calls.Add("begin"); return 0; },
            Trace = _ => calls.Add("trace"),
            Next = () => { calls.Add("next"); return 0; },
        });
        Assert.Equal(["project:3,4", "begin"], calls);
    }

    /// <summary>도달한 장치 누락은 해당 위치에서 실패한다.</summary>
    [Fact]
    public void MissingBeginHookThrows()
    {
        Assert.Throws<InvalidOperationException>(() => SpecialPointerTrace.TraceSpecialPointer(true, 1, new InputEvent(0, 0, 0), new()
        {
            Project = (_, _) => new RawPathPoint(),
        }));
    }
}
