using System.Buffers.Binary;

// 자격 호출 안에서 맨 오 워를 직접 소환하는 세 원문 함수를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>현재 Runtime의 시각/역할·공장/소유권·SHP/중심·가상 Pop 경계다.</summary>
public sealed class ManoSpellHooks
{
    /// <summary>사용하지 않는 지역 seed를 만드는 현재 벽시계 초다.</summary>
    public Func<double>? WallSeconds { get; set; }
    /// <summary>선택 계열의 현재 주문TYPE DWORD를 한 번 읽는다.</summary>
    public Func<uint, uint>? SpellType { get; set; }
    /// <summary>각 생성 직전 현재 플라이어TYPE DWORD를 읽는다.</summary>
    public Func<uint>? FlyerType { get; set; }
    /// <summary>현재 플라이어TYPE/flags0의 실제 공장 생성이다.</summary>
    public Func<uint, uint, int>? Create { get; set; }
    /// <summary>프레임0 직접 쓰기 뒤 현재 가상74/운반체 owner를 사용한다.</summary>
    public Action<int, uint, byte>? Owner { get; set; }
    /// <summary>현재 추상 비트·계열별 진단 위치로 프레임0의 signed SHP 높이/기준점을 읽는다.</summary>
    public Func<int, uint, bool, (short Height, short HotspotY)>? Header { get; set; }
    /// <summary>헤더 처리 뒤 같은 운반체의 현재 실제 중심을 읽는다.</summary>
    public Func<int, (float X, float Y)>? Center { get; set; }
    /// <summary>현재 새 객체의 가상90에 원주 좌표와 flags0을 전달한다.</summary>
    public Action<int, uint, float, float, uint>? Pop { get; set; }
}

/// <summary>41ede0/41ef30/41f110의 직접 소환 자격과 현재 자료 조회다.</summary>
public sealed class RawManoSpell
{
    /// <summary>시전자/운반체/새 객체가 공유하는 실제50BYTE 저장소다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>최초 관문에서만 읽는 현재 서버다. boss와 구별한다.</summary>
    private readonly Func<bool> _server;
    /// <summary>처음 선택TYPE의 현재 signed spawns를 읽는188행이다.</summary>
    private readonly IReadOnlyList<int> _counts;
    /// <summary>선택된 실제 외부 하위다.</summary>
    private readonly ManoSpellHooks _hooks;
    /// <summary>같은 PATCH 풀/현재 서버·188TYPE spawns와 장치만 빌린다.</summary>
    public RawManoSpell(RawSidPool pool, Func<bool> server, IReadOnlyList<int> counts, ManoSpellHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(server); ArgumentNullException.ThrowIfNull(counts); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || counts.Count != 188) throw new ArgumentException("맨 오 워 주문 PATCH/현재188TYPE 계약 오류");
        _pool = pool; _server = server; _counts = counts; _hooks = hooks;
    }
    /// <summary>같은 실제 Runtime 물리를 빌리는지 확인한다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>선택된 실제 하위 누락은 앞선 효과 뒤 명시 실패다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("맨 오 워 주문의 선택된 실제 하위 미연결");
    /// <summary>현재 물리 슬롯의 필요한 BYTE/WORD/DWORD만 읽는다.</summary>
    private uint Read(int sid, int offset, int width = 4) => width switch { 1 => _pool.Slot(sid)[offset], 2 => BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(sid)[offset..]), _ => BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(sid)[offset..]) };
    /// <summary>외부 효과 뒤 처음 선택한 TYPE 행의 현재 signed spawns를 읽는다.</summary>
    private int Count(uint kind)
    {
        if (kind >= _counts.Count) throw new ArgumentOutOfRangeException(nameof(kind), "맨 오 워 주문 현재 TYPE spawns 범위 오류"); return _counts[(int)kind];
    }
    /// <summary>서버/QA→지역 seed→고정TYPE의 현재 한도 소환을 수행하고 항상false를 반환한다.</summary>
    public bool MayTarget(int parent, int target)
    {
        if (!_server() || target != Read(parent, 12, 2)) return false;
        uint level = Read(parent, 0) switch { 0x5026a0 => 0, 0x502778 => 1, 0x502840 => 2, _ => throw new ArgumentException("맨 오 워 주문 자격의 실제 가상 표 불일치") };
        _ = RawDeckDraw.WallSeed(Need(_hooks.WallSeconds)()); uint kind = Need(_hooks.SpellType)(level);
        // 실제 게임 난수를 소비하지 않고 처음 선택한 행의 현재 signed 한도를 매번 읽는다.
        for (int index = 0; index < Count(kind); index = unchecked(index + 1))
        {
            int created = Need(_hooks.Create)(Need(_hooks.FlyerType)(), 0); BinaryPrimitives.WriteUInt32LittleEndian(_pool.RawSlot(created)[36..], 0);
            Need(_hooks.Owner)(created, Read(created, 0), (byte)Read(target, 34, 1));
            var shape = Need(_hooks.Header)(created, Read(created, 40, 1) & 1, level != 0); var center = Need(_hooks.Center)(target);
            float x = (float)((double)center.X + 1.0), y = (float)((double)center.Y + (float)((int)shape.Height - shape.HotspotY + 1));
            var point = RawWindCircle.Point(x, y, Count(kind), index); Need(_hooks.Pop)(created, Read(created, 0), point.X, point.Y, 0);
        }
        return false;
    }
}
