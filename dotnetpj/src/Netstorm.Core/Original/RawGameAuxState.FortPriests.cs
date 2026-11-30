// 일반 Fort의 기본 기술과 튜토리얼이 함께 읽는 현재 테마 역할을 보관한다.
namespace Netstorm.Core.Original;

/// <summary>원문00541184/188/18c의 세 테마 기술 TYPE owner다.</summary>
public sealed partial class RawGameAuxState
{
    /// <summary>Subscriber%3 순서의 현재75·76·77 역할이다. World 교체 때 초기화하지 않는다.</summary>
    public UIntBox[] FortThemeTypeBoxes { get; } = [new() { Value = 75 }, new() { Value = 76 }, new() { Value = 77 }];
}
