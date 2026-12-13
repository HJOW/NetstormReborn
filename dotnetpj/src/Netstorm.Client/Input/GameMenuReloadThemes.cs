using System.Buffers.Binary;

namespace Netstorm.Client.Input; // 테마 재장전의 현재 목록과 실제 지형 효과를 연결한다.

/// <summary>원본 ReloadTheams 명령이 도달한 시점의 목록과 지형 장치다.</summary>
public sealed class GameMenuReloadThemesHooks
{
    /// <summary>현재 메타맵 여부다.</summary>
    public required Func<bool> Metamap { get; init; }
    /// <summary>첫 아웃포스트 또는 두 번째 신전 목록의 현재 signed 개수다.</summary>
    public required Func<bool, int> Count { get; init; }
    /// <summary>선택한 현재 목록의 SID다.</summary>
    public required Func<bool, uint, uint> Sid { get; init; }
    /// <summary>같은 실제 SID 슬롯의 현재 바이트다.</summary>
    public required Func<uint, ReadOnlyMemory<byte>> Form { get; init; }
    /// <summary>같은 위치의 실제 지역 투표와 지형 갱신이다.</summary>
    public required Action<uint, uint> Reload { get; init; }
}

/// <summary>cpppj GameMenuActions의 ReloadTheams 일반 명령이다.</summary>
public static class GameMenuReloadThemes
{
    /// <summary>메타맵이 아니면 첫 목록을 마친 뒤 두 번째 목록을 현재 개수로 순회한다.</summary>
    /// <param name="input">공통 입력을 지난 실제 명령이다.</param>
    /// <param name="hooks">현재 세션의 목록·폼·갱신 장치다.</param>
    /// <returns>명령을 소비했으면 참이다.</returns>
    public static bool Dispatch(InputEvent input, GameMenuReloadThemesHooks hooks)
    {
        if ((input.Code & 0x03ffffffu) != 0x02000123u) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        ArgumentNullException.ThrowIfNull(hooks);
        if (hooks.Metamap()) return true;
        // 각 목록의 count는 갱신 콜백이 바꿀 수 있으므로 반복할 때마다 읽는다.
        foreach (bool second in new[] { false, true })
        {
            // 원본의 인덱스는 DWORD이며 비교 시 signed로 해석한다.
            for (uint index = 0; unchecked((int)index) < hooks.Count(second); index++)
            {
                ReadOnlySpan<byte> form = hooks.Form(hooks.Sid(second, index)).Span;
                uint x = BinaryPrimitives.ReadUInt32LittleEndian(form.Slice(14, 4));
                uint y = BinaryPrimitives.ReadUInt32LittleEndian(form.Slice(18, 4));
                hooks.Reload(x, y);
            }
        }
        return true;
    }
}
