using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 같은 실제 Guide Runtime의 현재 토큰/이름/필드만 저장 본체에 제공한다.
namespace Netstorm.Client.Host;

/// <summary>CPP UberGump::FortMissionSaveEffects의 현재 Runtime 조회와 선택 수명 검사다.</summary>
public static class NativeFortMissionSave
{
    /// <summary>현재 Runtime은 호출마다 조회한다. 이름은 같은 원시 버퍼이며 필드는 고정 토큰의 수명이 끝나면 거부한다.</summary>
    public static FortMissionSaveHooks Make(Func<GuideMissionRuntime?> current)
    {
        ArgumentNullException.ThrowIfNull(current);
        return new()
        {
            Current = () => current()?.SaveToken ?? 0,
            Name = () => (current() ?? throw new InvalidOperationException("현재 Mission 없는 이름 물리 접근")).Init.SaveName,
            Field = (token, offset) =>
            {
                GuideMissionRuntime runtime = current() ?? throw new InvalidOperationException("선택 Mission의 저장 수명 만료");
                if (token != runtime.SaveToken) throw new InvalidOperationException("선택 Mission의 저장 수명 만료");
                return offset switch { 0x58 => runtime.State.Sequence, 0x54 => runtime.State.Flags,
                    _ => throw new ArgumentOutOfRangeException(nameof(offset), "Mission 저장의 실제 필드 범위") };
            },
        };
    }
}
