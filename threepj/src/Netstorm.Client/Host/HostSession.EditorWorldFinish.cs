using System.Runtime.InteropServices;
using Netstorm.Core.Original;

// 같은 실제 Session의 Pool·공간·Unpop·Graph를 Editor 마지막 처리에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignSession::Impl::FinishEditorMap의 실제 저장소 어댑터다.</summary>
public sealed partial class HostSession
{
    /// <summary>캡처한 원점0 raw50BYTE가 현재 동일 Pool의 같은 할당인지 확인해 실제 SID를 구한다.</summary>
    private int EditorFinishSid(EditorWorldFinishForm form)
    {
        uint stride = checked((uint)Pool.SlotStride);
        if (form.Address % stride != 0 || form.Address / stride >= Pool.Capacity) throw new ArgumentOutOfRangeException(nameof(form), "Editor 캡처 form의 실제 Pool 주소");
        int sid = checked((int)(form.Address / stride));
        if (!form.Bytes.Equals((ReadOnlyMemory<byte>)Pool.PhysicalMemory.Slice(sid * Pool.SlotStride, Pool.SlotStride)))
            throw new InvalidOperationException("Editor 캡처 form의 실제 할당 변경");
        return sid;
    }

    /// <summary>현재 Player 설치 마지막의 같은 맵을 정리한다. 적재/World 성공 표식이나 시각·RNG를 대신 쓰지 않는다.</summary>
    public void FinishEditorMap()
    {
        if (Pool.Edition != OriginalEdition.Patch1078 || Pool.SlotStride != 50) throw new InvalidOperationException("Editor 마지막 처리의 실제10.78 raw50BYTE 필요");
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("Editor 마지막 처리의 실제 TYPE 미연결");
        var finder = new RawSquidFinder(Pool, _terrainHash ?? throw new InvalidOperationException("Editor 마지막 처리의 실제 공간 해시 미연결"), types);
        RawEditorWorldFinish.Finish(new()
        {
            Pool = () => new(Pool.PhysicalMemory, 0, checked((uint)Pool.Capacity)), NoIslandType = () => BridgeState.NoIslandType, IslandType = () => BridgeState.IslandType,
            BoardSize = () => RawSquidHash.Side(0),
            Begin = (captured, x, y, right, bottom) => { _ = finder.Begin(new(x, y, right, bottom), 0); return new(() => unchecked((uint)finder.State.Current), () => { _ = finder.Next(); }); },
            Surfaces = () => MemoryMarshal.AsBytes((_terrainHash ?? throw new InvalidOperationException("Editor 현재 표면 해시 미연결")).MutableEntries(0)),
            Spots = () => _terrainSpots ?? throw new InvalidOperationException("Editor 현재 spot 표 미연결"),
            Unpop = (form, flags) => UnpopWorldObject(EditorFinishSid(form), flags),
            Release = sid => { if (sid < 0 || sid >= Pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "Editor Release의 현재 SID 범위"); Pool.Release(sid); },
            Graph = mode => RebuildWorldGraph(mode != 0),
        });
    }
}
