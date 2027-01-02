using System.Buffers.Binary;

namespace Netstorm.Core.Original; // 운반체의 원본 정기 사건과 내용물 표시 순서를 보존한다.

/// <summary>운반체 정기가 선택한 실제 내용물·표시·회피·기본 처리 장치다.</summary>
public sealed class CarrierRegularHooks
{
    /// <summary>현재 내용물 사슬에서 조건에 맞는 Form을 찾는다.</summary>
    public Func<int, uint, uint, uint, int>? Find { get; set; }
    /// <summary>현재 타입의 미리보기 객체를 생성한다.</summary>
    public Func<uint, uint, int>? Create { get; set; }
    /// <summary>미리보기의 내용물 워드를 쓴다.</summary>
    public Action<int, uint>? SetWord { get; set; }
    /// <summary>미리보기의 소유자를 쓴다.</summary>
    public Action<int, uint>? SetOwner { get; set; }
    /// <summary>미리보기를 현재 월드에 놓는다.</summary>
    public Action<int, float, float, uint>? Pop { get; set; }
    /// <summary>미리보기의 실제 만료 타이머 할당을 시도한다.</summary>
    public Func<bool>? AllocateTimer { get; set; }
    /// <summary>할당한 타이머를 현재 미리보기와 기간으로 생성한다.</summary>
    public Action<int, float>? ConstructTimer { get; set; }
    /// <summary>부모의 현재 표시를 갱신한다.</summary>
    public Action<int>? Refresh { get; set; }
    /// <summary>현재 좌표의 회피 필요 여부를 읽는다.</summary>
    public Func<float, float, bool>? NeedsEscape { get; set; }
    /// <summary>현재 타입의 이동 프로세스 종류를 읽는다.</summary>
    public Func<uint, uint>? MovementType { get; set; }
    /// <summary>해당 이동 프로세스의 부착 여부를 읽는다.</summary>
    public Func<int, uint, bool>? HasPath { get; set; }
    /// <summary>실제 회피를 예약한다.</summary>
    public Action<int, float, uint>? Escape { get; set; }
    /// <summary>현재 타입의 기본 프레임을 읽는다.</summary>
    public Func<uint, int>? DefaultFrame { get; set; }
    /// <summary>현재 타입의 시전 시간을 읽는다.</summary>
    public Func<uint, int>? CastTime { get; set; }
    /// <summary>공통 Damageable의 실제 정기 처리다.</summary>
    public RegularHandler? Damageable { get; set; }
    /// <summary>낙하 사건의 실제 처리다.</summary>
    public Func<int, uint, float>? Falling { get; set; }
}

/// <summary>10.78 Carrier의 42a750 사건과 선택된 현재 물리·하위 효과를 실행한다.</summary>
public sealed class RawCarrierRegular
{
    /// <summary>직접 Carrier 본체를 쓰는 원본 가상 표 여섯 개다.</summary>
    private static readonly uint[] Tables = [0x503d80, 0x503e50, 0x503f20, 0x503ff0, 0x5040c0, 0x50e568];
    /// <summary>부모·내용물·미리보기가 공유하는 물리 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 내용물의 실제 타입 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 권한을 사건마다 읽는다.</summary>
    private readonly Func<bool> _boss;
    /// <summary>실제로 선택된 하위 장치만 호출한다.</summary>
    private readonly CarrierRegularHooks _hooks;

    /// <summary>같은 10.78 풀·188개 타입과 현재 권한·효과를 빌린다.</summary>
    public RawCarrierRegular(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, Func<bool> boss, CarrierRegularHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(boss); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("Carrier 정기의 실제 PATCH 풀과 188 TYPE 필요");
        _pool = pool; _types = types; _boss = boss; _hooks = hooks;
    }
    /// <summary>선택된 실제 하위 장치의 누락을 호출 위치에서 보고한다.</summary>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("Carrier 정기의 실제 하위 몸체 미연결");
    /// <summary>원본처럼 NaN을 보존하면서 유한 좌표를 1~255로 제한한다.</summary>
    private static float Clamp(float value) { float lower = value < 1f ? 1f : value; return 255f < lower ? 255f : lower; }
    /// <summary>현재 가상표가 직접 Carrier 정기를 쓰는 여섯 표 중 하나인지 확인한다.</summary>
    /// <param name="table">현재 슬롯의 가상표 주소다.</param>
    /// <returns>직접 Carrier 정기 표이면 참이다.</returns>
    /// <remarks>2026-12-18 2.263에서 제품 Regular 사슬의 Carrier 분배가 같은 표 목록을 쓰도록 추가했다.</remarks>
    public static bool HandlesVtable(uint table) => Array.IndexOf(Tables, table) >= 0;
    /// <summary>실제 가상 표 여섯 개의 직접 Carrier 분배 여부를 읽는다.</summary>
    public bool Handles(int sid) => HandlesVtable(BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(sid)));
    /// <summary>현재 풀과 장치를 사용해 원본 정기 사건을 처리한다.</summary>
    public float Handle(int parent, uint code, uint count, float payload)
    {
        if (unchecked((int)code) < 0x494)
        {
            if (code == 0x493)
            {
                int form = Need(_hooks.Find)(parent, 1, 0, 0);
                uint kind = BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(form)[18..]);
                if (kind >= _types.Count) throw new ArgumentOutOfRangeException(nameof(parent), "Carrier 시전 내용물 TYPE 범위 오류");
                int limit = unchecked(Need(_hooks.CastTime)(kind) * 10);
                if (limit < unchecked((int)count)) return 0f;
            }
            else if (code == 0x491)
            {
                float limit = 1.5f / payload, elapsed = unchecked((int)count); uint found = 0;
                // 두 내용물은 각 조회 직후 기한을 확인하며 콜백 뒤 현재 물리를 다시 읽는다.
                for (uint index = 0; index < 2; index++)
                {
                    int form = Need(_hooks.Find)(parent, index == 0 ? 0x20u : 1u, 0, 0);
                    if (limit < elapsed) return 0f;
                    if (form == 0) continue;
                    uint kind = BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(form)[18..]);
                    if (kind >= _types.Count) throw new ArgumentOutOfRangeException(nameof(parent), "Carrier 표시 내용물 TYPE 범위 오류");
                    if ((_types[(int)kind].Flags2 & 0x208100) == 0) return 0f;
                    found++;
                    if ((index == 0 && (count & 1) != 0) || (index == 1 && (count & 1) == 0))
                    {
                        int ghost = Need(_hooks.Create)(kind, 2); Span<byte> raw = _pool.PhysicalMemory.Span.Slice(checked(ghost * _pool.SlotStride), _pool.SlotStride);
                        if (raw[10] >= _types.Count) throw new ArgumentOutOfRangeException(nameof(parent), "Carrier 새 표시 TYPE 범위 오류");
                        BinaryPrimitives.WriteInt32LittleEndian(raw[36..], Need(_hooks.DefaultFrame)(raw[10])); raw[35] = unchecked((byte)(_pool.Slot(parent)[35] - 1)); raw[40] |= 8;
                        Need(_hooks.SetWord)(ghost, BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(form)[12..]));
                        Need(_hooks.SetOwner)(ghost, _pool.Slot(parent)[34]);
                        ReadOnlySpan<byte> current = _pool.Slot(parent);
                        float x = BinaryPrimitives.ReadSingleLittleEndian(current[14..]), y = BinaryPrimitives.ReadSingleLittleEndian(current[18..]) - (index == 0 ? 0.8f : 1.2f);
                        Need(_hooks.Pop)(ghost, Clamp(x), Clamp(y), 0);
                        if (Need(_hooks.AllocateTimer)()) Need(_hooks.ConstructTimer)(ghost, payload);
                    }
                }
                if (found == 0) return 0f;
                Need(_hooks.Refresh)(parent);
            }
            else if (code == 0x492 && _boss())
            {
                ReadOnlySpan<byte> raw = _pool.Slot(parent);
                if (Need(_hooks.NeedsEscape)(BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..])))
                {
                    uint type = Need(_hooks.MovementType)(_pool.Slot(parent)[10]);
                    if (!Need(_hooks.HasPath)(parent, type)) Need(_hooks.Escape)(parent, 1f, uint.MaxValue);
                }
            }
        }
        else if (code == 0x5105) return Need(_hooks.Falling)(parent, count);
        return Need(_hooks.Damageable)(parent, code, count, payload);
    }
}
