using System.Buffers.Binary;
using Netstorm.Client.Gump;

// 섬 Rig가 같은 객체의 종속 Form에서 선택한 Gump를 순서대로 처리한다.
namespace Netstorm.Client;

/// <summary>Gump 탐색에 사용하는 현재 전역과 실제 객체 장치다.</summary>
public sealed class NativeIslandRigGumpHooks
{
    /// <summary>현재 객체의 실제 바이트를 빌린다.</summary>
    public required Func<uint, Memory<byte>> Raw { get; init; }
    /// <summary>현재 검사 활성 상태다.</summary>
    public required Func<bool> Checking { get; init; }
    /// <summary>현재 메타맵 모드다.</summary>
    public required Func<bool> Metamap { get; init; }
    /// <summary>현재 파괴 권한이다.</summary>
    public required Func<bool> Boss { get; init; }
    /// <summary>현재 제외 TYPE의 전체 DWORD다.</summary>
    public required Func<uint> ExcludedType { get; init; }
    /// <summary>현재 Process TYPE 끝 번호의 원본 비트다.</summary>
    public required Func<uint> ProcessTypeEnd { get; init; }
    /// <summary>등록 ID의 현재 Gump를 조회한다.</summary>
    public required Func<uint, GumpCreateNode?> FindGump { get; init; }
    /// <summary>선택한 등록 ID의 실제 Gump를 지운다.</summary>
    public required Action<uint> KillGump { get; init; }
    /// <summary>원본 복귀형 진단이다.</summary>
    public required Action<string, string, uint> Assertion { get; init; }
}

/// <summary>Animator3d가 이용하는 기본 Form finder와 Gump 표시 처리다.</summary>
public static class NativeIslandRigGumps
{
    /// <summary>현재 객체의 지정된 작은 정수 필드를 읽는다.</summary>
    private static uint Read(Memory<byte> data, int offset, int width = 4) => width switch
    {
        1 => data.Span[offset],
        2 => BinaryPrimitives.ReadUInt16LittleEndian(data.Span.Slice(offset, 2)),
        4 => BinaryPrimitives.ReadUInt32LittleEndian(data.Span.Slice(offset, 4)),
        _ => throw new ArgumentOutOfRangeException(nameof(width)),
    };

    /// <summary>음수면 삭제하고 0이면 숨기며 양수면 현재 노드를 표시한다.</summary>
    public static void Apply(uint owner, int mode, NativeIslandRigGumpHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        Memory<byte> rawOwner = hooks.Raw(owner);
        if (hooks.Checking() && !hooks.Metamap() && (Read(rawOwner, 0x0b, 1) & 2) != 0 && !hooks.Boss())
            hooks.Assertion("inMetamapMode || !cont.isDead() || boss || yesIKnowThatIShouldntLookInsideMyselfDuringADestroy", "\\Ns\\O\\Squidfinder.cpp", 0x158);
        uint current = Read(rawOwner, 6, 2); var visited = new HashSet<uint>();
        // 각 효과 전에 다음 Form을 저장해 현재 삭제 후에도 순회를 계속한다.
        while (current != 0)
        {
            if (!visited.Add(current)) throw new InvalidOperationException("IslandRig Form finder 순환");
            Memory<byte> raw = hooks.Raw(current); uint next = Read(raw, 4, 2), type = Read(raw, 10, 1);
            if (type < 70 && type != hooks.ExcludedType() && !(type > 9 && (int)type < unchecked((int)hooks.ProcessTypeEnd())))
            {
                uint id = Read(raw, 0x12); GumpCreateNode? node = hooks.FindGump(id);
                if (node is not null)
                {
                    if (mode < 0) hooks.KillGump(id);
                    else if (mode != 0) node.Flags |= 1;
                    else node.Flags &= ~1u;
                }
            }
            current = next;
        }
    }
}
