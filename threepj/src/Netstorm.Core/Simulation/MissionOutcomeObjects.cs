using System.Buffers.Binary;
using Netstorm.Core.Original;

namespace Netstorm.Core.Simulation; // 실제 신전·사제 슬롯으로 미션 사건 조건을 조회한다.

/// <summary>미션 객체 조건이 도달한 시점에 읽는 실제 월드 효과다.</summary>
public sealed class MissionOutcomeObjectsHooks
{
    /// <summary>현재 Player 신전의 전체 SID DWORD다.</summary>
    public required Func<uint, uint> Temple { get; init; }
    /// <summary>같은 실제 슬롯의 최대 체력이다.</summary>
    public required Func<uint, int> MaximumHitPoints { get; init; }
    /// <summary>현재 로컬 Player 번호다.</summary>
    public required Func<uint> LocalPlayer { get; init; }
    /// <summary>현재 사제 위치의 지역 소유자다.</summary>
    public required Func<float, float, uint> RegionOwner { get; init; }
}

/// <summary>원본 신전 절반 체력·파괴와 사제 구출 조건이다.</summary>
public sealed class MissionOutcomeObjects
{
    /// <summary>실제 Form을 읽는 같은 원본 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 사제 목록을 읽는 같은 실제 조회다.</summary>
    private readonly RawPriestLookup _priests;
    /// <summary>필요한 시점마다 현재 상태를 읽는 장치다.</summary>
    private readonly MissionOutcomeObjectsHooks _hooks;

    /// <summary>같은 풀과 사제 목록을 빌리고 실제 조회 장치를 보관한다.</summary>
    public MissionOutcomeObjects(RawSidPool pool, PriestPostPopState priests, MissionOutcomeObjectsHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(priests); ArgumentNullException.ThrowIfNull(hooks);
        _pool = pool; _priests = new RawPriestLookup(pool, priests); _hooks = hooks;
    }

    /// <summary>전체 DWORD SID를 먼저 확인한 뒤 같은 풀의 원문 슬롯을 읽는다.</summary>
    private ReadOnlySpan<byte> Raw(uint sid)
    {
        if (sid >= _pool.Capacity || sid > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(sid), "미션 객체 SID 범위 오류");
        return _pool.Slot((int)sid);
    }

    /// <summary>신전이 없거나 현재 체력이 최대 체력의 정수 절반보다 낮으면 참이다.</summary>
    /// <param name="player">현재 Player 번호다.</param>
    public bool TempleHalfDead(uint player)
    {
        uint sid = _hooks.Temple(player); if (sid == 0) return true;
        ReadOnlySpan<byte> raw = Raw(sid);
        if (_pool.Edition == OriginalEdition.Patch1078)
        {
            int hp = BinaryPrimitives.ReadInt32LittleEndian(raw.Slice(26, 4));
            return hp < _hooks.MaximumHitPoints(sid) / 2;
        }
        int maximum = _hooks.MaximumHitPoints(sid);
        return BinaryPrimitives.ReadInt16LittleEndian(raw.Slice(26, 2)) < maximum / 2;
    }

    /// <summary>현재 신전이 없거나 해당 원문 슬롯에 사망 비트가 있으면 참이다.</summary>
    /// <param name="player">현재 Player 번호다.</param>
    public bool TempleDead(uint player)
    {
        uint sid = _hooks.Temple(player); return sid == 0 || (Raw(sid)[RawSidPool.StateOffset] & RawSidPool.DeadBit) != 0;
    }

    /// <summary>살아 있는 해당 사제의 지역 소유자가 미리 읽은 현재 로컬 Player와 같으면 참이다.</summary>
    /// <param name="player">조회할 사제의 Player 번호다.</param>
    public bool PriestSaved(uint player)
    {
        uint sid = _priests.Find(player); if (sid == 0) return false;
        uint local = _hooks.LocalPlayer(); ReadOnlySpan<byte> raw = Raw(sid);
        float x = BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(14, 4)));
        float y = BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(18, 4)));
        return _hooks.RegionOwner(x, y) == local;
    }
}
