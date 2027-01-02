// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 RawGameAuxState 형식이 있다.
namespace Netstorm.Core.Original;

// 같은 Client의 공장 타이머 역할과 신규 Fort의 임시 배치 역할을 공유한다.
/// <summary>005411ac/005411b4를 Session 교체 뒤에도 유지하는 실제 게임 보조 owner다.</summary>
public sealed partial class RawGameAuxState
{
    /// <summary>최초85이며 Factory event2가 매번 읽는 현재 썬 워크샾 TYPE다.</summary>
    public UIntBox FirstTimerFactoryTypeBox { get; } = new() { Value = 85 };
    /// <summary>최초87이며 Factory event1과 새 Fort 임시 배치가 함께 읽는 현재 TYPE다.</summary>
    public UIntBox SecondTimerFactoryTypeBox { get; } = new() { Value = 87 };
    /// <summary>005412c8이며 공장 프레임 보정에서 제외할 현재 아웃포스트 TYPE다.</summary>
    public UIntBox OutpostTypeBox { get; } = new() { Value = 126 };
}
