using Netstorm.Client.Input;
using Netstorm.Core.Original;

namespace Netstorm.Client.Host; // 같은 세션의 지역 목록과 현재 실제 투표를 빌린다.

/// <summary>게임 메뉴의 지형 테마 재장전 장치다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 아웃포스트·신전 목록과 실제 풀·소유권 갱신을 명령에 연결한다.</summary>
    /// <param name="input">같은 일반 입력 명령이다.</param>
    /// <returns>명령을 소비했으면 참이다.</returns>
    public bool DispatchReloadThemes(InputEvent input) => GameMenuReloadThemes.Dispatch(input, new()
    {
        Metamap = () => OwnerMode.Challenge,
        Count = second => unchecked((int)(second ? RegionTemples : RegionAdditional).Count),
        Sid = (second, index) => (second ? RegionTemples : RegionAdditional).Items()[checked((int)index)],
        Form = sid => Pool.PhysicalMemory.Slice(checked((int)sid * Pool.SlotStride), Pool.SlotStride),
        Reload = (x, y) => RegionOwnership.Update(BitConverter.UInt32BitsToSingle(x), BitConverter.UInt32BitsToSingle(y))
    });
}
