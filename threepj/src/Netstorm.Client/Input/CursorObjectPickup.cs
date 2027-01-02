using System.Buffers.Binary;
using Netstorm.Core.Original;

// 실제 편집 객체를 분리한 뒤 현재 타입과 인자로 커서 Form을 생성한다.
namespace Netstorm.Client.Input;

/// <summary>편집 객체 취득에 쓰는 실제 가상 분리·Form 생성·커서 수명 경계다.</summary>
public sealed class CursorObjectPickupHooks
{
    /// <summary>현재 원본 객체를 같은 월드에서 분리한다.</summary>
    public Action<int, uint>? Unpop { get; set; }
    /// <summary>같은 원본 객체를 부모로 Form을 생성한다.</summary>
    public Func<int, uint, uint, uint, uint, uint, ushort>? Create { get; set; }
    /// <summary>생성한 실제 Form을 같은 커서에 취득한다.</summary>
    public Action<int, uint>? Take { get; set; }
}

/// <summary>10.78의 편집 객체 분리→현재 필드→Form 생성→커서 취득이다.</summary>
public static class CursorObjectPickup
{
    /// <summary>선택한 경계만 도달 시 요구한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("편집 객체 취득의 실제 하위 미연결");
    /// <summary>분리 효과 뒤 현재 TYPE과 WORD를 다시 읽으며 선행 효과를 되돌리지 않는다.</summary>
    public static void Pickup(RawSidPool pool, uint source, uint flags, CursorObjectPickupHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || source >= pool.Capacity || source > ushort.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(source), "편집 객체 취득 10.78 물리 SID 범위");
        int sid = unchecked((int)source); Need(hooks.Unpop)(sid, 0);
        ReadOnlySpan<byte> raw = pool.Slot(sid); uint argument = BinaryPrimitives.ReadUInt16LittleEndian(raw[12..]); uint type = raw[10];
        ushort form = Need(hooks.Create)(sid, type, argument, 0x80, 0x10, 0); Need(hooks.Take)(form, flags | 0x100);
    }
}
