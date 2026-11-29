using Netstorm.Core.Original;

// 실제 깊이 효과의 예외가 World의 앞선 flag/장부 쓰기를 보존하는지 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>공통 적재 본체의 재진입·실패 위치와 현재 자료 보존 계약을 검증한다.</summary>
public sealed class RawWorldLoadLifecycleTests
{
    /// <summary>깊이1 실패 때 이미 켜진 loading/Graph를 보존하고 재진입을 원문 중복 적재로 거부한다.</summary>
    [Fact]
    public void BeginDepthFailurePreservesPrefixAndRejectsReentry()
    {
        bool loading = false; var books = new RawPostPopState { GraphsEnabled = false }; int calls = 0;
        var failure = new IOException("실제 시작 깊이 효과");
        Assert.Same(failure, Assert.Throws<IOException>(() => RawWorldLoadLifecycle.Begin(false, ref loading, books, depth =>
        {
            calls++; Assert.Equal(1u, depth); Assert.True(loading); Assert.True(books.GraphsEnabled);
            Assert.Throws<InvalidOperationException>(() => RawWorldLoadLifecycle.Begin(false, ref loading, books, _ => throw new IOException("재진입 깊이 선택 금지")));
            throw failure;
        })));
        Assert.True(loading); Assert.True(books.GraphsEnabled); Assert.Equal(1, calls);
    }

    /// <summary>깊이0 효과 실패 뒤 완료/changed를 합성하지 않고 같은 현재 flag로 정상 종료를 다시 검증한다.</summary>
    [Fact]
    public void FinishDepthFailureKeepsUnfinishedStateAndCurrentChanged()
    {
        bool loading = true, loaded = false, changed = false; var books = new RawPostPopState { GraphsEnabled = false };
        var failure = new IOException("실제 종료 깊이 효과");
        Assert.Same(failure, Assert.Throws<IOException>(() => RawWorldLoadLifecycle.FinishAfterGraph(ref loading, ref loaded, ref changed, books, depth =>
        {
            Assert.Equal(0u, depth); Assert.True(books.GraphsEnabled); Assert.True(loading); Assert.False(loaded); Assert.False(changed);
            throw failure;
        })));
        Assert.True(loading); Assert.False(loaded); Assert.False(changed);
        RawWorldLoadLifecycle.FinishAfterGraph(ref loading, ref loaded, ref changed, books, depth => Assert.Equal(0u, depth));
        Assert.False(loading); Assert.True(loaded); Assert.True(RawWorldLoadLifecycle.TakeChanged(ref changed)); Assert.False(changed);
        Assert.Throws<InvalidOperationException>(() => RawWorldLoadLifecycle.FinishAfterGraph(ref loading, ref loaded, ref changed, books, _ => throw new IOException("중복 종료 깊이 선택 금지")));
    }
}
