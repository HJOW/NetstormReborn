using System.Buffers.Binary;

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 ArcSpireHooks, RawArcSpire, RawArcSpirePostPop 형식이 있다.
namespace Netstorm.Core.Original;

/// <summary>이어진 두 아크 스파이어에 쓸 배율이다. 2026-12-30 DN 2.514(DN-KYIS-15)에서 추가했다.</summary>
/// <param name="Range">이어질 수 있는 거리의 배율이다.</param>
/// <param name="Damage">이 방향으로 주는 피해의 배율이다.</param>
public readonly record struct ArcSpireLink(double Range, double Damage);

/// <summary>아크 스파이어의 현재 공간 조회·연쇄 빔·피해·프레임·Damageable 실제 장치다.</summary>
public sealed class ArcSpireHooks
{
    /// <summary>현재 TYPE+44의 원본 float 거리다.</summary>
    public Func<Sid, float>? Range { get; set; }
    /// <summary>현재 TYPE+48의 원본 float 초당 피해다.</summary>
    public Func<Sid, float>? DamageRate { get; set; }
    /// <summary>4b1fa0의 같은 위치·타입 검색이다.</summary>
    public Func<float, float, uint, Sid>? Find { get; set; }
    /// <summary>4b16d0/4b1810의 flags1 검색 결과를 소비자에게 전달한다.</summary>
    public Action<SquidSearchArea, Action<Sid>>? Iterate { get; set; }
    /// <summary>472700의 의존 관문·shortZap.wav·실제 빔 생성이다.</summary>
    public Action<Sid, Sid>? Beam { get; set; }
    /// <summary>현재 target+98의 damage/owner/source 피해다.</summary>
    public Action<Sid, int, byte, Sid>? Damage { get; set; }
    /// <summary>4acee0의 현재 언팝·프레임 팝이다.</summary>
    public Action<Sid, int, uint>? SetFrame { get; set; }
    /// <summary>44b900의 같은 Regular·공통 피해 처리다.</summary>
    public Func<Sid, uint, uint, float, float>? Damageable { get; set; }
    /// <summary>부모와 이웃이 이어질 때 쓸 배율이다. 이웃 자리에 부모를 넣으면 부모가 닿을 수 있는 가장 먼 배율이다. 평소 null이며 그때는 원본 계산 그대로다. 21차 캠페인만 연결한다. 2026-12-30 DN 2.514(DN-KYIS-15)에서 추가했다.</summary>
    public Func<Sid, Sid, ArcSpireLink?>? Link { get; set; }
    /// <summary>함수 사본을 보관하고 같은 월드 장치는 빌린다.</summary>
    public ArcSpireHooks Copy() => new()
    {
        Range = Range, DamageRate = DamageRate, Find = Find, Iterate = Iterate, Beam = Beam, Damage = Damage, SetFrame = SetFrame, Damageable = Damageable, Link = Link,
    };
}

/// <summary>아크 스파이어·동맹·편집 모드와 공간 효과를 실제 모듈보다 오래 보관하는 본체다.</summary>
public sealed class RawArcSpire
{
    /// <summary>원본 CRT signed64 불확정 반환 경계다.</summary>
    private const double FtolLimit = 9223372036854775808.0;
    /// <summary>원본 41d7a0의 보정 float이며 거의 올림 값이다.</summary>
    private const float CeilBias = 0.9999899864196777F;
    /// <summary>현재 부모·이웃·후보가 공유하는 같은 50바이트 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 후보의 flags1/flags2를 읽는 TYPE 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 부모의 numFrames를 읽는 같은 코드 표다.</summary>
    private readonly IReadOnlyList<RiftTypeFrames> _frames;
    /// <summary>현재 표면 bit1을 읽는 실제 지면이다.</summary>
    private readonly byte[] _spots;
    /// <summary>원본 00595200의 방향 또는 81칸 DWORD 동맹 표다.</summary>
    private readonly IReadOnlyList<uint> _alliances;
    /// <summary>피해 직전에 읽는 원본 005c85a4의 현재 편집 값이 담긴 상자다.</summary>
    private readonly UIntBox _editor;
    /// <summary>실제 공간 조회·빔·피해 장치의 함수 사본이다.</summary>
    private readonly ArcSpireHooks _hooks;

    /// <summary>10.78·188 TYPE/프레임·65536 지면·81 동맹을 빌리기 전에 검증한다.</summary>
    /// <param name="pool">현재 같은 풀이다.</param>
    /// <param name="types">현재 188 타입 기록이다.</param>
    /// <param name="frames">현재 188 프레임 표다.</param>
    /// <param name="spots">현재 65536 지면이다.</param>
    /// <param name="alliances">현재 81 동맹 DWORD다.</param>
    /// <param name="editor">현재 편집 모드 값 상자다.</param>
    /// <param name="hooks">실제 공간·빔·피해 장치다.</param>
    public RawArcSpire(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames,
        byte[] spots, IReadOnlyList<uint> alliances, UIntBox editor, ArcSpireHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(frames);
        ArgumentNullException.ThrowIfNull(spots); ArgumentNullException.ThrowIfNull(alliances); ArgumentNullException.ThrowIfNull(editor); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || frames.Count != 188 || spots.Length != 65536 || alliances.Count != 81)
            throw new ArgumentException("아크 스파이어 같은 원본 자료 형식/범위 오류");
        _pool = pool; _types = types; _frames = frames; _spots = spots; _alliances = alliances; _editor = editor; _hooks = hooks.Copy();
    }

    /// <summary>원본 CRT signed64 절삭 뒤 하위 DWORD를 적용한다.</summary>
    private static int Truncate(double value)
    {
        // 범위 밖과 비유한 값은 원본 _ftol처럼 0을 반환한다.
        if (!double.IsFinite(value) || value < -FtolLimit || value >= FtolLimit) return 0;
        return unchecked((int)(uint)(long)value);
    }

    /// <summary>현재 비정렬 float 비트 4바이트를 그대로 읽는다.</summary>
    private static float Coordinate(ReadOnlySpan<byte> raw, int offset) => BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(offset, 4)));

    /// <summary>호출 위치에서 선택된 실제 장치가 없으면 명시 거부한다.</summary>
    private static T Need<T>(T? function) where T : Delegate => function ?? throw new InvalidOperationException("아크 스파이어 실제 장치 미연결");

    /// <summary>현재 raw 좌표를 별도 캐시 없이 읽는다.</summary>
    private float[] Position(Sid sid)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(sid.Value);
        return [Coordinate(raw, 14), Coordinate(raw, 18)];
    }

    /// <summary>방향 또는 반대를 동맹값으로 대체하지 않는다.</summary>
    private bool Allied(uint first, uint second)
    {
        if (first > 8 || second > 8) throw new ArgumentOutOfRangeException(nameof(first), "아크 스파이어 동맹 owner 범위");
        return _alliances[(int)(first * 9 + second)] != 0;
    }

    /// <summary>표면 좌표를 지면 배열이 허용하는 1..255로 제한한다.</summary>
    private byte SpotUnion(SquidSearchArea area)
    {
        int left = Math.Clamp(area.Left, 1, 255), right = Math.Clamp(area.Right, 1, 255);
        int top = Math.Clamp(area.Top, 1, 255), bottom = Math.Clamp(area.Bottom, 1, 255); byte result = 0;
        // 각 줄의 원본 y×256+x 칸을 경계 포함으로 OR한다.
        for (int y = top; y <= bottom; ++y)
        {
            // 경계의 각 칸도 포함해 원본 표면 합집합을 만든다.
            for (int x = left; x <= right; ++x) result |= _spots[y * 256 + x];
        }
        return result;
    }

    /// <summary>버퍼가 가득 차도 효과는 계속 보고하며 원본처럼 첫 후보만 알린다.</summary>
    public bool Collect(Sid parent, Span<Sid> buffer, ref uint count, int x, int y, uint type)
    {
        Sid other = Need(_hooks.Find)((float)x, (float)y, type); if (other.Value == 0) return false;
        ReadOnlySpan<byte> raw = _pool.Slot(other.Value);
        if ((raw[40] & 0x21) != 0 || !Allied(_pool.Slot(parent.Value)[34], raw[34]) || !Allied(raw[34], _pool.Slot(parent.Value)[34])) return false;
        float[] point = Position(other);
        if (point[0] != (float)x || point[1] != (float)y) return false;
        if (count < (uint)buffer.Length) buffer[(int)count++] = other;
        return true;
    }

    /// <summary>처음 모은 이웃을 모두 저장하고 각각의 체인 피해·마지막 빔을 실행한다.</summary>
    public void Strike(Sid parent, ReadOnlySpan<Sid> neighbors, int damage)
    {
        // 같은 동맹 이웃 각각에 대해 독립적인 40칸 목록을 갖는다.
        for (int neighborIndex = 0; neighborIndex < neighbors.Length; ++neighborIndex)
        {
            Sid other = neighbors[neighborIndex];
            float[] source = Position(parent), target = Position(other);
            float lowX = (float)((double)source[0] - 2.0), lowY = (float)((double)source[1] - 2.0);
            var area = new SquidSearchArea(Truncate(lowX), Truncate(lowY), Truncate((double)target[0] + CeilBias), Truncate((double)target[1] + CeilBias));
            var victims = new Sid[40]; int size = 0;
            Need(_hooks.Iterate)(area, candidate =>
            {
                ReadOnlySpan<byte> raw = _pool.Slot(candidate.Value);
                if ((raw[40] & 1) != 0 || candidate == parent || candidate == other || Allied(_pool.Slot(parent.Value)[34], raw[34])) return;
                OriginalTypeRecord type = _types[raw[10]];
                bool damageable = (type.Flags2 & 0x400000) != 0 ? (raw[40] & 1) != 0 : (type.Flags1 & 0x10) != 0;
                if (damageable && (_types[_pool.Slot(candidate.Value)[10]].Flags2 & 0x120000) == 0 && size < victims.Length) victims[size++] = candidate;
            });
            Sid cursor = parent;
            // 살아 있는 후보를 다음 빔의 출발점으로 삼아 마지막 이웃까지 잇는다.
            for (int index = 0; index < size; ++index)
            {
                Sid candidate = victims[index]; Need(_hooks.Beam)(cursor, candidate);
                if (_editor.Value == 0) Need(_hooks.Damage)(candidate, damage, _pool.Slot(parent.Value)[34], parent);
                if ((_pool.Slot(candidate.Value)[11] & 7) == 0) cursor = candidate;
            }
            Need(_hooks.Beam)(cursor, other);
        }
    }

    /// <summary>찾은 이웃과 이어질 수 있는지 보고 그 방향의 피해를 정한다. 두 스파이어의 레벨이 다르면 방향마다 값이 달라진다.</summary>
    /// <param name="parent">전류를 내는 스파이어다.</param>
    /// <param name="buffer">방금 찾은 이웃이 마지막에 든 목록이다.</param>
    /// <param name="count">목록의 수다. 이어질 수 없으면 하나 줄인다.</param>
    /// <param name="distance">두 스파이어 사이의 칸 수다.</param>
    /// <param name="range">배율을 곱하기 전의 거리다.</param>
    /// <param name="period">이번 정기의 초다.</param>
    /// <param name="damage">이 방향의 피해다. 배율이 없으면 바꾸지 않는다.</param>
    /// <returns>닿지 않는 이웃이면 거짓이며, 부른 쪽은 없는 것으로 보고 계속 찾는다.</returns>
    /// <remarks>본보기는 webpj의 core/raw-arc-spire.js attack이다. 2026-12-30 DN 2.514(DN-KYIS-15)에서 추가했다.</remarks>
    private bool Linked(Sid parent, ReadOnlySpan<Sid> buffer, ref uint count, int distance, float range, float period, ref int damage)
    {
        if (_hooks.Link?.Invoke(parent, buffer[(int)count - 1]) is not { } link) return true;
        if (distance >= Truncate(range * link.Range)) { --count; return false; }
        damage = Truncate((double)period * Need(_hooks.DamageRate)(parent) * link.Damage); return true;
    }

    /// <summary>원본 +X/+Y 축의 벽과 동맹 대상을 찾아 피해를 적용한다.</summary>
    public void Attack(Sid parent, float period)
    {
        int damage = Truncate((double)period * Need(_hooks.DamageRate)(parent));
        float[] source = Position(parent); int x = Truncate(source[0]), y = Truncate(source[1]);
        float reach = Need(_hooks.Range)(parent); int power = damage;
        int range = _hooks.Link?.Invoke(parent, parent) is { } own ? Truncate(reach * own.Range) : Truncate(reach);
        int endX = Truncate(Math.Min((double)source[0] + range, 254.0)), endY = Truncate(Math.Min((double)source[1] + range, 254.0));
        var buffer = new Sid[20]; uint count = 0;
        if ((SpotUnion(new SquidSearchArea(x, y, endX - 1, y)) & 1) != 0)
        {
            // 표면 bit1인 칸만 원본 위치 검색을 실행한다.
            for (int at = x + 1; at < endX; ++at)
            {
                if (at < 0 || at >= 256 || y < 0 || y >= 256) throw new ArgumentOutOfRangeException(nameof(parent), "아크 스파이어 가로 지형 범위");
                if ((_spots[y * 256 + at] & 1) != 0 && Collect(parent, buffer, ref count, at, y, _pool.Slot(parent.Value)[10]) && Linked(parent, buffer, ref count, at - x, reach, period, ref power)) break;
            }
        }
        Strike(parent, buffer.AsSpan(0, (int)count), power); count = 0; power = damage;
        if ((SpotUnion(new SquidSearchArea(x, y, x, endY - 1)) & 1) != 0)
        {
            // 세로 가로 경계 위의 현재 같은 지면 부모를 읽는다.
            for (int at = y + 1; at < endY; ++at)
            {
                if (at < 0 || at >= 256 || x < 0 || x >= 256) throw new ArgumentOutOfRangeException(nameof(parent), "아크 스파이어 세로 지형 범위");
                if ((_spots[at * 256 + x] & 1) != 0 && Collect(parent, buffer, ref count, x, at, _pool.Slot(parent.Value)[10]) && Linked(parent, buffer, ref count, at - y, reach, period, ref power)) break;
            }
        }
        Strike(parent, buffer.AsSpan(0, (int)count), power);
    }

    /// <summary>사건 0은 공격, 사건 1은 뒤집힌 프레임 전진이며 항상 공통 Damageable로 끝난다.</summary>
    public float Handle(Sid parent, uint @event, uint count, float period)
    {
        if ((_pool.Slot(parent.Value)[40] & 0x20) == 0)
        {
            if (@event == 0 && count != 0) Attack(parent, period);
            else if (@event == 1)
            {
                ++count; int total = _frames[_pool.Slot(parent.Value)[10]].Codes.Count;
                if (unchecked((int)count) > total) return 0;
                int frame = unchecked((int)((uint)total - count));
                Need(_hooks.SetFrame)(parent, frame, 0);
            }
        }
        return Need(_hooks.Damageable)(parent, @event, count, period);
    }
}

/// <summary>
/// 아크 스파이어(타입 149)의 Pop 후처리. 원본 0048c080의 최초 Regular 예약 뒤 공통 Damageable 후처리를 실행한다.
/// 이제 아래에 실제 공간 검색·연쇄 빔·주기 본체를 둔다.
/// 근거: cpppj/src/o/RawArcSpire.cpp PostPopArcSpire (R0-4 재대조, 2026-10-28).
/// </summary>
public static class RawArcSpirePostPop
{
    /// <summary>최초 추가 비트(원본 슬롯 +40의 bit0). 켜지면 최초가 아니므로 예약하지 않는다.</summary>
    private const int ExtraOffset = 40;

    /// <summary>공통 Damageable 로 이어지기 전 비트 마스크(추가·매립). 켜진 비트가 하나라도 있으면 예약을 건너뛴다.</summary>
    private const byte SkipReserveMask = 9;

    /// <summary>최초 호출의 사건 번호.</summary>
    private const uint FirstEvent = 0;

    /// <summary>최초 호출의 예약 지연(초). 원본 0048c080의 1.0F다.</summary>
    private const float FirstDelay = 1.0f;

    /// <summary>선택된 실제 하위만 요구하며 미도달 장치의 누락을 앞당기지 않는다.</summary>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("아크 스파이어 실제 후처리 하위 미연결");

    /// <summary>
    /// 아크 스파이어 최초 후처리를 실행한다. 비추가·비매립의 최초 호출만 사건 0을 1초 뒤로 예약하고, 항상 같은 Damageable 후처리로 이어진다.
    /// 판본 검사는 호출자인 <see cref="RawAssetPostPop"/>이 10.78 타입 표(188개)로 이미 가리므로 여기서는 하지 않는다.
    /// </summary>
    /// <param name="pool">부모 슬롯을 읽는 풀.</param>
    /// <param name="sid">부모 슬롯 번호.</param>
    /// <param name="flags">호출 플래그.</param>
    /// <param name="reserve">각각의 확보(new 0x28) 성공 여부. 최초 관문이 아니면 쓰지 않으므로 비어도 된다.</param>
    /// <param name="regular">확보한 사건의 실제 예약. 최초 관문이 아니면 쓰지 않으므로 비어도 된다.</param>
    /// <param name="damageable">같은 Damageable 후처리. 비어 있으면 안 된다.</param>
    public static void PostPop(RawSidPool pool, int sid, uint flags, Func<bool>? reserve, Action<int, uint, float>? regular, Action<int, uint>? damageable)
    {
        ArgumentNullException.ThrowIfNull(pool);
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("아크 스파이어 후처리 판본 오류", nameof(pool));
        // 비추가·비매립의 최초 호출만 최초 예약을 건다. 그 밖에는 효과 뭉치를 건드리지 않는다
        if ((pool.Slot(sid)[ExtraOffset] & SkipReserveMask) == 0 && (flags & 1) != 0 && Need(reserve)())
        {
            Need(regular)(sid, FirstEvent, FirstDelay);
        }
        Need(damageable)(sid, flags);
    }
}
