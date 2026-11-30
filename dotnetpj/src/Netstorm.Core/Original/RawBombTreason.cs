using System.Buffers.Binary;

// 원문41ff20/41ff90의 현재 소유권·받침/이웃 전파를 같은 물리 풀에서 실행한다.
namespace Netstorm.Core.Original;

/// <summary>비교와 생성 위치에서 다시 읽는 여섯 Native DWORD 역할이다.</summary>
public enum BombTreasonRole
{
    /// <summary>방향H인 빈 섬의 종류다.</summary>
    NoIsland,
    /// <summary>고갈된 간헐천의 종류다.</summary>
    EmptyGeyser,
    /// <summary>소유권 전후 정리/재생성이 필요한 펜스다.</summary>
    Fence,
    /// <summary>네 이웃 커넥터를 바꾸는 다리다.</summary>
    Bridge,
    /// <summary>다리 이웃 검색에서 선택하는 커넥터다.</summary>
    Connector,
    /// <summary>마지막 플레어 생성 종류다.</summary>
    Flare,
}

/// <summary>현재 세션의 실제 가상 호출·섬 전파·진단을 빌린다.</summary>
public sealed class BombTreasonHooks
{
    /// <summary>원문의 여섯 전체DWORD를 각 소비 위치에서 읽는다.</summary>
    public Func<BombTreasonRole, uint>? Role { get; set; }
    /// <summary>현재 가상74에 현재 부모 owner BYTE를 전달한다.</summary>
    public Action<int, uint, byte>? Owner { get; set; }
    /// <summary>소유권 변경 뒤 현재 가상88로 표시를 갱신한다.</summary>
    public Action<int, uint>? Refresh { get; set; }
    /// <summary>false는 펜스 정리, true는 재생성이다.</summary>
    public Action<int, bool>? Fence { get; set; }
    /// <summary>현재 좌표와 전체 종류로 실제 받침을 찾는다.</summary>
    public Func<float, float, uint, int>? Find { get; set; }
    /// <summary>44bd20의 실제 받침/섬/종유석 소유권 전파다.</summary>
    public Action<float, float, byte>? Support { get; set; }
    /// <summary>정상 복귀하면 원문 위치에서 이어가는 방향 진단이다.</summary>
    public Action<string, string, uint>? Assertion { get; set; }
    /// <summary>원문 수준4와 TYPE 이름/좌표/owner 메시지다.</summary>
    public Action<int, string>? Trace { get; set; }
    /// <summary>마지막45a480의 대상/횟수/사건/현재 종류/방향이다.</summary>
    public Action<int, int, uint, uint, uint>? Flare { get; set; }
}

/// <summary>HP/동맹/free/dead 관문을 덧붙이지 않는 트리즌 자격과 효과 본체다.</summary>
public sealed class RawBombTreason
{
    /// <summary>원문_ftol의 signed64 배정도 상한이다.</summary>
    private const double Signed64Limit = 9223372036854775808.0;
    /// <summary>모든 전파 대상이 공유하는 실제50BYTE 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>같은 현재 네 단계 머리 배열이다.</summary>
    private readonly RawSquidHash _hash;
    /// <summary>효과 뒤 현재 genus/이름을 읽는188행이다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>같은 현재 방향 코드를 읽는188행이다.</summary>
    private readonly IReadOnlyList<RiftTypeFrames> _frames;
    /// <summary>현재 전역과 실제 외부 효과다.</summary>
    private readonly BombTreasonHooks _hooks;

    /// <summary>같은 PATCH 풀/해시/현재TYPE·프레임만 빌리고 초기 효과를 만들지 않는다.</summary>
    public RawBombTreason(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames, BombTreasonHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || frames.Count != 188) throw new ArgumentException("트리즌 같은PATCH/188TYPE 계약 오류");
        _pool = pool; _hash = hash; _types = types; _frames = frames; _hooks = hooks;
    }
    /// <summary>같은 실제 Runtime 자료를 빌리는지 확인한다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>선택된 하위 누락을 앞선 효과 뒤 명시 실패로 드러낸다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("트리즌 실제 하위 미연결");
    /// <summary>유효 signed64 절삭의 하위DWORD와 범위 밖/비유한0을 보존한다.</summary>
    private static int Cell(double value) => value >= -Signed64Limit && value < Signed64Limit ? unchecked((int)(long)value) : 0;
    /// <summary>현재 물리 슬롯의 지정 폭만 읽는다.</summary>
    private uint Read(int sid, int offset, int width = 4) => width switch { 1 => _pool.Slot(sid)[offset], 2 => BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(sid)[offset..]), _ => BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(sid)[offset..]) };
    /// <summary>외부 효과 뒤 같은 슬롯의 현재 TYPE를 선택한다.</summary>
    private OriginalTypeRecord Type(int sid)
    {
        int kind = (int)Read(sid, 10, 1); if (kind >= _types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "트리즌 현재TYPE 범위 오류"); return _types[kind];
    }
    /// <summary>현재 BYTE 종류와 현재 전체DWORD 역할을 비교한다.</summary>
    private bool Is(int sid, BombTreasonRole role) { uint kind = Read(sid, 10, 1); return kind == Need(_hooks.Role)(role); }
    /// <summary>공통004ad680에서 현재 TYPE/프레임의 signed 방향을 읽는다.</summary>
    private int Side(int sid)
    {
        int kind = (int)Read(sid, 10, 1); if (kind >= _frames.Count) throw new ArgumentOutOfRangeException(nameof(sid), "트리즌 현재 방향TYPE 범위 오류"); return RawPathAnimation.Side(_frames[kind], unchecked((int)Read(sid, 36)));
    }
    /// <summary>발자국 중심으로 바꾸지 않은 현재 Pop 좌표다.</summary>
    private (float X, float Y) Position(int sid) => (BitConverter.UInt32BitsToSingle(Read(sid, 14)), BitConverter.UInt32BitsToSingle(Read(sid, 18)));
    /// <summary>owner 다름 뒤에만 지면/고갈/genus를 읽고 보행 대상을 제외한다.</summary>
    public bool MayTarget(int parent, int target)
    {
        if (Read(target, 34, 1) == Read(parent, 34, 1)) return false;
        if (!(Is(target, BombTreasonRole.NoIsland) && Side(target) == 'H') && !Is(target, BombTreasonRole.EmptyGeyser) && (Type(target).Flags2 & 0x10170004) == 0) return false;
        return (Type(target).Flags2 & 0x200000) == 0;
    }
    /// <summary>현재 가상74/owner 호출 뒤 다시 읽은 가상88로 갱신한다.</summary>
    private void Set(int parent, int target)
    {
        uint table = Read(target, 0); byte owner = (byte)Read(parent, 34, 1); Need(_hooks.Owner)(target, table, owner); Need(_hooks.Refresh)(target, Read(target, 0));
    }
    /// <summary>flags0의 실제 지점 finder와 선저장 next로 현재 후보를 순회한다.</summary>
    private void At(int parent, float x, float y, bool connectors)
    {
        int cx = Cell(x), cy = Cell(y); var finder = new RawSquidFinder(_pool, _hash, _types);
        // 외부 효과가 현재 next/종류를 바꿔도 공통 finder의 선저장 next 순서를 유지한다.
        for (int candidate = finder.Begin(new(cx, cy, cx, cy), 0); candidate != 0; candidate = finder.Next())
        {
            if (connectors ? Is(candidate, BombTreasonRole.Connector) : (Type(candidate).Flags2 & 0x10040000) != 0) Set(parent, candidate);
        }
    }
    /// <summary>자격을 반복하지 않고 현재 소유권·받침·칸 위 대상·네 이웃을 원문 순서로 바꾼다.</summary>
    public void Apply(int parent, int target)
    {
        if (target == Read(parent, 12, 2)) return;
        var position = Position(target); uint oldOwner = Read(target, 34, 1), owner = Read(parent, 34, 1); string name = Type(target).Name; int zero = name.IndexOf('\0'); if (zero >= 0) name = name[..zero];
        Need(_hooks.Trace)(4, FormattableString.Invariant($"Set {name} at ({Cell(position.X)},{Cell(position.Y)}) from {oldOwner} to {owner}\n"));
        if (Is(target, BombTreasonRole.Fence)) Need(_hooks.Fence)(target, false);
        Set(parent, target);
        if (Is(target, BombTreasonRole.Fence)) Need(_hooks.Fence)(target, true);
        if ((Type(target).Flags2 & 0x10040000) != 0)
        {
            var point = Position(target); int beneath = Need(_hooks.Find)(point.X, point.Y, Need(_hooks.Role)(BombTreasonRole.NoIsland));
            if (beneath != 0)
            {
                Need(_hooks.Trace)(4, "A - Also setting noIsland under it.");
                if (Side(beneath) != 'H') Need(_hooks.Assertion)("anIsle.getOrientation() == 'H'", "\\Ns\\O\\Bomb.cpp", 0x5e9);
                var at = Position(beneath); Need(_hooks.Support)(at.X, at.Y, (byte)Read(parent, 34, 1));
            }
        }
        if (Is(target, BombTreasonRole.NoIsland) || Is(target, BombTreasonRole.EmptyGeyser) || (Type(target).Flags2 & 0x10000000) != 0)
        {
            if (Is(target, BombTreasonRole.NoIsland) && Side(target) != 'H') Need(_hooks.Assertion)("s.getOrientation() == 'H'", "\\Ns\\O\\Bomb.cpp", 0x5f0);
            Need(_hooks.Trace)(4, "B - Also setting noIsland under it.");
            var point = Position(target); Need(_hooks.Support)(point.X, point.Y, (byte)Read(parent, 34, 1));
            var current = Position(target); At(parent, current.X, current.Y, false);
        }
        if (Is(target, BombTreasonRole.Bridge))
        {
            // 공유 ROM의 북/동/남/서 순서이며 매 방향 현재 대상 좌표를 다시 읽는다.
            for (int direction = 0; direction < 8; direction += 2)
            {
                var point = Position(target); var (dx, dy) = TerrainBuilder.NeighborCells[direction];
                At(parent, (float)Cell((double)point.X + dx), (float)Cell((double)point.Y + dy), true);
            }
        }
        Need(_hooks.Flare)(target, 1, 3, Need(_hooks.Role)(BombTreasonRole.Flare), 3);
    }
}
