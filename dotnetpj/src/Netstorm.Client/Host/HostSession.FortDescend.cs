// 요새 신전의 Descend가 고른 지역을 저장하고 전투 입장 자료를 만든다.
using System.Buffers.Binary;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

// 요새에서 메타맵으로 내려가는 준비다. 2026-12-25 DN 2.471에서 추가했다.
public sealed partial class HostSession
{
    /// <summary>고른 지역에 표시를 남기고 섬 기록과 Territory를 갱신한 뒤 요새를 저장한다(004b3620).</summary>
    /// <param name="territory">신전이 서 있는 지역 번호다.</param>
    /// <param name="log">진단 등급과 글을 남기는 처리다.</param>
    /// <param name="snapshot">Template 번호의 요새 전체를 저장하는 처리다.</param>
    /// <returns>전투 입장에 쓰는 지역 기록 6바이트다.</returns>
    /// <remarks>사용법: 일반 입력의 ViewMeta 명령이 <see cref="RequestFortDescend"/>를 통해 부른다. 근거: cpppj RawCampaignSession.cpp의 PrepareFortDescend다.</remarks>
    public byte[] PrepareFortDescend(int territory, Action<int, string> log, Action<uint> snapshot)
    {
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(snapshot);
        EnsureVortexWorld();
        RawVortexDeparture departure = _worldVortexDeparture ?? throw new InvalidOperationException("Descend의 섬 기록 장치 미연결");
        uint slot = MissionPlayer.TemplateOwner;
        if (slot >= 9) throw new ArgumentOutOfRangeException(nameof(territory), "Descend 현재 Template 9개의 물리 범위");
        if (BinaryPrimitives.ReadUInt32LittleEndian(Templates.Headers.Span.Slice((int)slot * 20 + 8, 4)) != 0)
            log(29, "WARNING: You cannot descend with a read-only fort.\n");
        if (!OwnerMode.Fort) DescendAssert("inFortMode", 0x91b);
        if (territory == LocalState.InvalidTerritory.Value) DescendAssert("terrId != invalidTerrId", 0x91c);
        LocalState.BattleTerritory.Value = unchecked((uint)territory);
        byte[] records = new byte[120];
        ReadVortexTerritory(slot, records);
        if (territory is < 0 or >= 20) throw new ArgumentOutOfRangeException(nameof(territory), "Descend 지역 기록 20개의 물리 범위");
        int at = territory * 6;
        records[at + 1] |= 4;
        byte[] record = records.AsSpan(at, 6).ToArray(); // 원문은 섬을 찾기 전에 여섯 바이트를 따로 보관한다.
        RawIslandRuntime islands = TerrainBinding?.Islands ?? throw new InvalidOperationException("Descend의 섬 목록 미연결");
        uint island = new RawIslandQueries(islands, IslandModes).FindOwnerTerritory(unchecked((int)MissionPlayer.BattleOwner), territory);
        departure.UpdateIslandRecord(unchecked((int)island), record);
        WriteEditorTerritory(slot, records);
        snapshot(slot);
        return record;
    }

    /// <summary>준비를 마친 뒤 다음 상태에 메타맵(19)과 지역 기록·서버 번호를 예약한다(004b3760).</summary>
    /// <param name="territory">신전이 서 있는 지역 번호다.</param>
    /// <param name="serverSelection">현재 고른 서버 번호다. 없으면 -1이다.</param>
    /// <param name="log">진단 등급과 글을 남기는 처리다.</param>
    /// <param name="snapshot">Template 번호의 요새 전체를 저장하는 처리다.</param>
    /// <remarks>근거: cpppj RawCampaignSession.cpp의 RequestFortDescend다. 다음 상태의 다른 바이트는 바꾸지 않는다.</remarks>
    public void RequestFortDescend(int territory, int serverSelection, Action<int, string> log, Action<uint> snapshot)
    {
        byte[] record = PrepareFortDescend(territory, log, snapshot);
        Span<byte> next = LocalState.State.Next.Span;
        BinaryPrimitives.WriteUInt32LittleEndian(next, 19);
        record.CopyTo(next[0x48..]);
        BinaryPrimitives.WriteInt32LittleEndian(next[0x44..], serverSelection);
    }

    /// <summary>State.cpp의 원문 진단을 현재 표면 저장소에 남긴다.</summary>
    /// <param name="expression">원문 조건식이다.</param><param name="line">원문 줄 번호다.</param>
    private void DescendAssert(string expression, uint line) =>
        (_surfaceStorage ?? throw new InvalidOperationException("Descend 진단의 표면 저장소 미연결")).AssertDisplay(expression, @".\State.cpp", line);
}
