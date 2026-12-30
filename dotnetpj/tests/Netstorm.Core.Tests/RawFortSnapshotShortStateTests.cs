// H-1f4b 짧은 State의 TypeNames 단독 호출: 원문 길이 관문과 같은 실패를 고정한다.
// 2026-12-07 1.868에서 H-1f4b용으로 추가했다. 근거: cpppj o/RawFortSnapshotBasics.cpp 40행의
// `if (state.size()<18) throw std::out_of_range("Fort snapshot의 현재 State+17 누락");`이다.
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawFortSnapshotShortStateTests 형식이 있다.
namespace Netstorm.Core.Tests;

// 18바이트 미만 State로 TypeNames를 단독 호출하면 원문과 같은 범위 오류가 난다.
public sealed class RawFortSnapshotShortStateTests
{
    /// <summary>짧은 State 단독 호출은 원문과 같은 State+17 누락 오류로 실패한다.</summary>
    [Fact]
    public void ShortStateTypeNamesFailsLikeOriginal()
    {
        var failure = Assert.Throws<ArgumentOutOfRangeException>(() => RawFortSnapshotBasics.SnapshotFortTypeNames(1, 1, 188, new FortSnapshotBasicsHooks
        {
            Manager = _ => 1u,
            CurrentTemplateOwner = () => 1u,
            Create = (_, _) => 1u,
            State = _ => new byte[10],
            Assertion = _ => throw new InvalidOperationException("도달하지 않아야 하는 원문 진단"),
        }));
        Assert.Contains("State+17", failure.Message);
    }
}
