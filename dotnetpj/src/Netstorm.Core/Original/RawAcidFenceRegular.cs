using System.Buffers.Binary;

// cpppj/src/o/RawAcidFence.cpp의 애시드 장벽(TYPE145, VT 0x50e738) 정기 본체다. 양의 두 축에서 첫 동맹 장벽까지 잇고
// 13개 높이 영역의 적을 포획한다. float 저장 시점과 영역 순서, 효과 뒤 현재 객체 재조회를 원문대로 둔다.
// 2026-12-20 2.338에서 추가했다. 그전에는 후처리만 있어 애시드 장벽이 공격하지 않았다.
namespace Netstorm.Core.Original;

/// <summary>애시드 장벽이 비교하는 비행체·운반체의 현재 타입 번호다. 2026-12-20 2.338에서 추가했다.</summary>
public sealed class AcidFenceTypes
{
    /// <summary>비 비행체 타입이다.</summary>
    public required Func<uint> RainFlyer { get; init; }

    /// <summary>해 비행체 타입이다.</summary>
    public required Func<uint> SunFlyer { get; init; }

    /// <summary>바람 비행체 타입이다.</summary>
    public required Func<uint> WindFlyer { get; init; }

    /// <summary>비 운반체 타입이다.</summary>
    public uint RainBalloon { get; init; } = 146;

    /// <summary>바람 운반체 타입이다.</summary>
    public uint WindBalloon { get; init; } = 141;

    /// <summary>해 운반체 타입이다.</summary>
    public uint SunBalloon { get; init; } = 111;
}

/// <summary>애시드 장벽이 빌리는 검색·예약·피해·전송·프레임 효과다. 2026-12-20 2.338에서 추가했다.</summary>
public sealed class AcidFenceHooks
{
    /// <summary>부모 타입의 사거리다.</summary>
    public required Func<Sid, float> Range { get; init; }

    /// <summary>위치의 지정 타입 객체를 찾는다.</summary>
    public required Func<float, float, uint, Sid> Find { get; init; }

    /// <summary>영역의 공간 체인 후보를 순서대로 넘긴다.</summary>
    public required Action<SquidSearchArea, Action<Sid>> Iterate { get; init; }

    /// <summary>정기 예약 메모리를 확보한다.</summary>
    public required Func<bool> ReserveRegular { get; init; }

    /// <summary>확보한 예약을 (객체, 사건, 지연)으로 부착한다.</summary>
    public required Action<Sid, uint, float> Regular { get; init; }

    /// <summary>사제에게 주는 현재 가상 피해다(대상, 양, 소유자, 원인).</summary>
    public required Action<Sid, int, byte, Sid> Damage { get; init; }

    /// <summary>포획 패킷을 방송한다.</summary>
    public required Action<byte[]> Broadcast { get; init; }

    /// <summary>현재 프레임 쓰기다.</summary>
    public required Action<Sid, int> SetFrame { get; init; }
}

/// <summary>애시드 장벽의 사건 0(공격)과 1(애니메이션)을 처리한다. 2026-12-20 2.338에서 추가했다.</summary>
/// <remarks>사용법: VT가 0x50e738인 객체의 정기 사건을 <see cref="Handle"/>에 넘긴다. 반환값은 다음 실행까지의 지연이다.</remarks>
public sealed class RawAcidFence
{
    /// <summary>애시드 장벽의 가상 표다.</summary>
    public const uint FenceVtable = 0x50e738;

    // 41d7a0의 올림 보정값이다.
    private const float CeilBias = 0.9999899864196777f;

    // 높은 비행체 영역의 세로 보정이며 원본은 binary64다.
    private const double HighFlyerOffset = 5.3;

    /// <summary>객체 슬롯을 담은 SID 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>타입 번호순 원본 타입 속성 목록이다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>타입별 프레임 표다.</summary>
    private readonly IReadOnlyList<RiftTypeFrames> _frames;
    /// <summary>지도 칸마다의 표면 플래그 배열이다.</summary>
    private readonly byte[] _spots;
    /// <summary>소유자 쌍의 동맹 여부 표다.</summary>
    private readonly IReadOnlyList<uint> _alliances;
    /// <summary>보스 상태인지 알려 주는 함수다.</summary>
    private readonly Func<bool> _boss;
    /// <summary>편집 모드, 아군 피해, 로컬 소유자 값을 읽는 함수들이다.</summary>
    private readonly Func<uint> _editor, _friendlyFire, _localOwner;
    /// <summary>장벽이 따로 다루는 타입 번호 모음이다.</summary>
    private readonly AcidFenceTypes _special;
    /// <summary>애시드 방전 효과를 만드는 객체다.</summary>
    private readonly RawAcidZap _zap;
    /// <summary>표적 순회와 효과 적용을 외부에 맡기는 장치다.</summary>
    private readonly AcidFenceHooks _hooks;
    /// <summary>이웃 장벽을 찾는 데 쓰는 객체다.</summary>
    private readonly RawArcSpire _neighbors;

    /// <summary>현재 월드의 풀·타입·점유·동맹·권한과 효과를 빌린다. 모든 참조는 이 객체보다 오래 살아야 한다.</summary>
    public RawAcidFence(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames, byte[] spots,
        IReadOnlyList<uint> alliances, Func<bool> boss, UIntBox editor, Func<uint> friendlyFire, Func<uint> localOwner,
        AcidFenceTypes special, RawAcidZap zap, AcidFenceHooks hooks)
    {
        _pool = pool; _types = types; _frames = frames; _spots = spots; _alliances = alliances; _boss = boss;
        ArgumentNullException.ThrowIfNull(editor);
        _editor = () => editor.Value; _friendlyFire = friendlyFire; _localOwner = localOwner; _special = special; _zap = zap; _hooks = hooks;
        // 아크 스파이어의 같은 동맹 이웃 검색(48c300)만 빌린다.
        _neighbors = new RawArcSpire(pool, types, frames, spots, alliances, editor, new ArcSpireHooks { Find = hooks.Find });
    }

    /// <summary>정기 사건을 처리한다. 상태 비트 0x20(건설 중)이면 아무것도 하지 않는다.</summary>
    /// <param name="parent">장벽 객체다.</param>
    /// <param name="ev">0은 공격, 1은 애니메이션이다.</param>
    /// <param name="count">이 예약의 실행 횟수다.</param>
    /// <param name="period">예약 지연이다.</param>
    /// <returns>다음 실행까지의 지연이다. 애니메이션이 끝나면 0이다.</returns>
    public float Handle(Sid parent, uint ev, uint count, float period)
    {
        if ((_pool.Slot(parent.Value)[40] & 0x20) != 0) return period;
        if (ev == 0)
        {
            Attack(parent);
        }
        else if (ev == 1)
        {
            unchecked { ++count; }
            int last = _frames[_pool.Slot(parent.Value)[10]].Codes.Count - 1;
            if (last < unchecked((int)count)) return 0;
            _hooks.SetFrame(parent, unchecked((int)((uint)last - count)));
        }

        return period;
    }

    /// <summary>+X와 +Y 방향의 첫 동맹 장벽까지 잇고 그 사이를 공격한다. 원본 48c830이다.</summary>
    public void Attack(Sid parent)
    {
        float[] source = Position(parent);
        int x = Truncate(source[0]), y = Truncate(source[1]), range = Truncate(_hooks.Range(parent));
        int endX = Truncate(Math.Min((double)source[0] + range, 254.0)), endY = Truncate(Math.Min((double)source[1] + range, 254.0));
        Span<Sid> buffer = stackalloc Sid[20];
        uint count = 0;
        if ((SpotUnion(x, y, endX - 1, y) & 1) != 0)
        {
            // 가로 방향의 첫 이웃이다.
            for (int at = x + 1; at < endX; ++at)
            {
                if (at < 0 || at >= 256 || y < 0 || y >= 256) throw new ArgumentOutOfRangeException(nameof(parent), "애시드 가로 지도 범위");
                if ((_spots[y * 256 + at] & 1) != 0 && _neighbors.Collect(parent, buffer, ref count, at, y, _pool.Slot(parent.Value)[10])) break;
            }
        }

        bool connected = count != 0;
        Strike(parent, buffer[..(int)count], 1);
        count = 0;
        if ((SpotUnion(x, y, x, endY - 1) & 1) != 0)
        {
            // 앞선 효과 뒤의 같은 지도와 현재 타입을 읽는다.
            for (int at = y + 1; at < endY; ++at)
            {
                if (at < 0 || at >= 256 || x < 0 || x >= 256) throw new ArgumentOutOfRangeException(nameof(parent), "애시드 세로 지도 범위");
                if ((_spots[at * 256 + x] & 1) != 0 && _neighbors.Collect(parent, buffer, ref count, x, at, _pool.Slot(parent.Value)[10])) break;
            }
        }

        connected = connected || count != 0;
        Strike(parent, buffer[..(int)count], 0);
        if (connected && _hooks.ReserveRegular()) _hooks.Regular(parent, 1, 0.2f);
    }

    /// <summary>이웃마다 13개 영역의 후보를 최대 40개 모아 포획한다. 원본 48ca70이다.</summary>
    public void Strike(Sid parent, ReadOnlySpan<Sid> neighbors, int xOriented)
    {
        Span<Sid> victims = stackalloc Sid[40];
        // 이웃의 애니메이션 예약을 모든 영역 검색보다 먼저 수행한다.
        foreach (Sid other in neighbors)
        {
            if (_hooks.ReserveRegular()) _hooks.Regular(other, 1, 0.2f);
            victims.Clear();
            int count = 0;
            float[] source = Position(parent), target = Position(other);
            float ly = F((double)source[1] - 1), hy = F((double)target[1] - 1);
            if (xOriented != 0) { ly = F((double)ly + .5); hy = F((double)hy - .5); }
            Scan(parent, other, F((double)source[0] - 1), ly, F((double)target[0] - 1), hy, 0x50100, null, victims, ref count);
            // 비행체 세 종의 부모·이웃 발자국 영역이다.
            for (int region = 0; region < 6; ++region)
            {
                float[] point = Position(region % 2 != 0 ? other : parent);
                OriginalTypeRecord record = _types[_pool.Slot(parent.Value)[10]];
                float lowX = F((double)point[0] - (float)record.FootX), lowY = F((double)point[1] - (float)record.FootY), highY = point[1];
                Func<uint> type = region < 2 ? _special.RainFlyer : region < 4 ? _special.SunFlyer : _special.WindFlyer;
                if (region < 2)
                {
                    lowX = F((double)lowX + 1);
                }
                else if (region < 4)
                {
                    lowX = F((double)lowX + 2); lowY = F((double)lowY - 4);
                    if (xOriented != 0) highY = F((double)highY - 2);
                }

                Scan(parent, other, lowX, lowY, point[0], highY, 0x100000, type, victims, ref count);
            }

            // 비행체와 운반체 각 세 종의 높이 연결 영역이다.
            for (int region = 0; region < 6; ++region)
            {
                source = Position(parent); target = Position(other);
                float lowX, lowY, highX, highY;
                Func<uint> type;
                uint genus = region < 3 ? 0x100000u : 0x20000u;
                if (region == 0)
                {
                    lowX = F((double)source[0] - 2); lowY = F((double)source[1] - 3);
                    if (xOriented != 0) lowY = F((double)lowY + 1); else lowX = F((double)lowX + .5);
                    highX = xOriented != 0 ? target[0] : F((double)target[0] - .5); highY = F((double)target[1] - 1);
                    if (xOriented != 0) highY = F((double)highY - 1.5);
                    type = _special.RainFlyer;
                }
                else if (region == 1)
                {
                    lowX = F((double)source[0] - 2.5); lowY = F((double)source[1] - 1); highX = F((double)target[0] - 1); highY = F((double)target[1] - 1);
                    if (xOriented != 0) { lowX = F((double)lowX + 2.5); lowY = F(((double)lowY - 3) + .5); highX = F((double)highX - 1); highY = F((double)highY - 1.5); }
                    type = _special.WindFlyer;
                }
                else if (region == 2)
                {
                    lowX = F((double)source[0] - 1); lowY = F((double)source[1] - 1); highX = F((double)target[0] + 1); highY = F((double)target[1] - 1);
                    if (xOriented != 0) { lowX = F((double)lowX + 1); lowY = F(((double)lowY - 7) + 1.5); highX = F((double)highX - 3); highY = F(((double)highY - HighFlyerOffset) - .5); }
                    type = _special.SunFlyer;
                }
                else if (region == 3)
                {
                    lowY = F((double)source[1] - 1); if (xOriented != 0) lowY = F(((double)lowY - 2) + .5);
                    lowX = F(((double)source[0] - 2.5) + (xOriented != 0 ? 2.5 : 1));
                    highX = F((double)target[0] - 1); if (xOriented != 0) highX = F((double)highX - 1);
                    highY = F(((double)target[1] - 1) - (xOriented != 0 ? 1 : 5));
                    uint balloon = _special.RainBalloon; type = () => balloon;
                }
                else if (region == 4)
                {
                    lowY = F((double)source[1] - 1); if (xOriented != 0) lowY = F((double)lowY + .5);
                    lowX = F(((double)source[0] - 2.5) + (xOriented != 0 ? 2.5 : 2));
                    highX = F((double)target[0] - 1); if (xOriented != 0) highX = F((double)highX - 1);
                    highY = F(((double)target[1] - 1) - (xOriented != 0 ? 1 : 6));
                    uint balloon = _special.WindBalloon; type = () => balloon;
                }
                else
                {
                    lowX = F((double)source[0] - 2.5); lowY = F((double)source[1] - 1); highX = F((double)target[0] - 1); highY = F((double)target[1] - 1);
                    if (xOriented != 0) { lowX = F((double)lowX + 2.5); lowY = F(((double)lowY - 2) + .5); highX = F((double)highX - 1); }
                    else highY = F((double)highY - 5);
                    uint balloon = _special.SunBalloon; type = () => balloon;
                }

                Scan(parent, other, lowX, lowY, highX, highY, genus, type, victims, ref count);
            }

            // 앞선 중복 대상이 송신·피해 뒤 죽으면 다음 실행을 건너뛴다.
            for (int index = 0; index < count; ++index)
            {
                Sid victim = victims[index];
                if (victim.Value == 0 || victim.Value >= _pool.Capacity || (_pool.Slot(victim.Value)[11] & 3) != 0) continue;
                ReadOnlySpan<byte> raw = _pool.Slot(victim.Value);
                if ((_types[raw[10]].Flags2 & 0x200000u) != 0) { _hooks.Damage(victim, 1000, _pool.Slot(parent.Value)[34], parent); continue; }
                byte[] packet = _zap.Build(victim, parent, other, unchecked((sbyte)(byte)xOriented));
                _hooks.Broadcast(packet);
                _zap.Receive(_localOwner(), 0, packet);
            }
        }
    }

    /// <summary>중간 결과를 원본처럼 float로 저장한다.</summary>
    private static float F(double value) => (float)value;

    /// <summary>원본 _ftol처럼 0 방향으로 자르고 범위 밖 값은 0이다.</summary>
    private static int Truncate(double value) =>
        !double.IsFinite(value) || value < -9223372036854775808.0 || value >= 9223372036854775808.0 ? 0 : unchecked((int)(uint)(long)value);

    /// <summary>현재 객체의 float 좌표를 읽는다. 검색과 효과 뒤에는 다시 읽는다.</summary>
    private float[] Position(Sid sid)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(sid.Value);
        return [BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..])];
    }

    /// <summary>지도 칸 1~255로 제한한 포함 사각형의 점유 표식 OR다.</summary>
    private byte SpotUnion(int left, int top, int right, int bottom)
    {
        left = Math.Clamp(left, 1, 255); right = Math.Clamp(right, 1, 255); top = Math.Clamp(top, 1, 255); bottom = Math.Clamp(bottom, 1, 255);
        byte result = 0;
        // 원래 y→x 포함 범위다.
        for (int y = top; y <= bottom; ++y)
            // 사각 영역의 칸 플래그를 모두 OR로 합친다.
            for (int x = left; x <= right; ++x) result |= _spots[y * 256 + x];
        return result;
    }

    /// <summary>한 영역의 적 후보를 순서대로 모은다. free·dead는 실행 직전에 따로 거른다.</summary>
    private void Scan(Sid parent, Sid other, float left, float top, float right, float bottom, uint genus, Func<uint>? exactType,
        Span<Sid> victims, ref int count)
    {
        var area = new SquidSearchArea(Truncate(left), Truncate(top), Truncate((double)right + CeilBias), Truncate((double)bottom + CeilBias));
        // Span은 람다에 넘길 수 없어 후보를 먼저 모은 뒤 원문 순서대로 거른다.
        var candidates = new List<Sid>();
        _hooks.Iterate(area, candidates.Add);
        // 영역의 후보 중 죽은 것과 쏘면 안 되는 아군을 걸러 낸다.
        foreach (Sid candidate in candidates)
        {
            ReadOnlySpan<byte> raw = _pool.Slot(candidate.Value);
            if ((raw[40] & 1) != 0 || candidate.Value == parent.Value || candidate.Value == other.Value
                || (Allied(_pool.Slot(parent.Value)[34], raw[34]) && _friendlyFire() == 0)) continue;
            if (raw[10] >= _types.Count) throw new ArgumentOutOfRangeException(nameof(parent), "애시드 후보 TYPE 오류");
            uint flags = _types[raw[10]].Flags2;
            if ((flags & genus) == 0 || (flags & 0x200) != 0 || !_boss() || _editor() != 0
                || (exactType is not null && raw[10] != exactType()) || count >= victims.Length) continue;
            victims[count++] = candidate;
        }
    }

    /// <summary>원본의 정방향 동맹만 비교한다.</summary>
    private bool Allied(uint first, uint second)
    {
        if (first > 8 || second > 8) throw new ArgumentOutOfRangeException(nameof(first), "애시드 현재 동맹 owner 오류");
        return _alliances[(int)(first * 9 + second)] != 0;
    }
}
