using System.Buffers.Binary;
using Netstorm.Core.Original;

// 21차 캠페인 "Twisted Tide"의 유닛 업그레이드 규칙이다.
namespace Netstorm.Client.Mission;

/// <summary>메뉴가 보여 줄 업그레이드 상태의 종류다.</summary>
public enum KeepIslandUpgradeReason
{
    /// <summary>지금 고를 수 있다.</summary>
    Ready,
    /// <summary>스톰파워가 모자라다.</summary>
    Money,
    /// <summary>업그레이드하는 중이다.</summary>
    Busy,
    /// <summary>가장 높은 레벨이다.</summary>
    Max,
}

/// <summary>유닛 한 기의 업그레이드 상태다.</summary>
/// <param name="Level">현재 레벨이다. 건설 직후는 1이다.</param>
/// <param name="Next">다음 레벨이다. 최대 레벨을 넘지 않는다.</param>
/// <param name="Cost">한 번의 값이다. 건설 가격과 같다.</param>
/// <param name="Reason">고를 수 있는지와 그 까닭이다.</param>
public readonly record struct KeepIslandUpgradeState(int Level, int Next, int Cost, KeepIslandUpgradeReason Reason);

/// <summary>업그레이드 처리가 빌리는 실제 세션의 장치다.</summary>
/// <remarks>단위 시험은 같은 자리에 기록용 함수를 넣는다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</remarks>
public sealed class KeepIslandUpgradeHooks
{
    /// <summary>객체 슬롯을 읽고 쓰는 실제 풀이다.</summary>
    public required RawSidPool Pool { get; init; }
    /// <summary>현재 게임 시각(초)이다. 일시 정지하면 멈춘다.</summary>
    public required Func<double> Now { get; init; }
    /// <summary>TYPE의 부류를 읽는다.</summary>
    public required Func<uint, OriginalTypeRecord> Record { get; init; }
    /// <summary>부서지지 않는 다리나 신전처럼 대상에서 빼야 하는 객체인지 본다.</summary>
    public required Func<int, bool> Fixed { get; init; }
    /// <summary>TYPE의 건설 가격이다.</summary>
    public required Func<uint, int> Cost { get; init; }
    /// <summary>플레이어의 현재 스톰파워다.</summary>
    public required Func<float> Money { get; init; }
    /// <summary>플레이어의 스톰파워를 뺀다.</summary>
    public required Action<int> Pay { get; init; }
    /// <summary>배율까지 곱한 최대 HP다.</summary>
    public required Func<int, int> MaxHitPoints { get; init; }
    /// <summary>비행 유닛을 내보낸 시설의 SID다. 모르면 0이다.</summary>
    public required Func<int, int> Home { get; init; }
    /// <summary>겹쳐 놓을 예측 그림을 만든다.</summary>
    public required Func<uint, int> Picture { get; init; }
    /// <summary>소유자를 정한다.</summary>
    public required Action<int, uint> Owner { get; init; }
    /// <summary>월드에 놓는다(SID, 가로 칸, 세로 칸).</summary>
    public required Action<int, float, float> Pop { get; init; }
    /// <summary>정해진 초의 건설 효과를 시작한다.</summary>
    public required Action<int, float> Construct { get; init; }
    /// <summary>객체를 지운다.</summary>
    public required Action<int> Destroy { get; init; }
    /// <summary>객체를 다시 그리게 한다.</summary>
    public required Action<int> Display { get; init; }
    /// <summary>완료 소리를 낸다.</summary>
    public required Action Completed { get; init; }
}

/// <summary>스테이지 하나의 업그레이드 기록이다. 플레이어가 지은 공격 시설과 제네레이터를 자료의 최대 레벨까지 올린다.</summary>
/// <remarks>사용법은 <see cref="State"/>로 메뉴 행을 만들고 <see cref="Request"/>로 시작한 뒤 일시 정지가 아닌 프레임마다 <see cref="Frame"/>을 부르는 것이다. 객체를 지우기 전에는 <see cref="Removed"/>를 부른다.
/// 공격력·사정거리·에너지 범위는 원래 유닛 종류마다 한 값이므로, 읽는 본문의 선택 장치에 <see cref="Scale"/>·<see cref="Reach"/>만 알려 준다. 다른 미션에는 장치가 없어 원래 계산 그대로다.
/// 진행 중에는 원본의 마비 비트로 멈추고, 워크샾 업그레이드와 같은 예측 그림과 건설 효과를 겹쳐 어두워졌다가 아래부터 밝아지게 한다. 본보기는 webpj의 core/keep-island-upgrades.js다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</remarks>
public sealed class KeepIslandUpgrades
{
    /// <summary>슬롯에서 상태 바이트의 위치다.</summary>
    private const int StateAt = 11;
    /// <summary>슬롯에서 소유자의 위치다.</summary>
    private const int OwnerAt = 34;
    /// <summary>슬롯에서 프레임 번호의 위치다.</summary>
    private const int FrameAt = 36;
    /// <summary>슬롯에서 추가 상태의 위치다.</summary>
    private const int ExtraAt = 40;
    /// <summary>빈 칸이거나 삭제 중인 상태 비트다.</summary>
    private const int Gone = 3;
    /// <summary>반납·죽음·지도 밖을 모두 뜻하는 상태 비트다.</summary>
    private const int OffMap = 7;
    /// <summary>짓는 중인 추상 객체의 추가 상태다.</summary>
    private const byte Abstract = 1;
    /// <summary>예측 그림의 추가 상태다.</summary>
    private const byte Picture = 8;
    /// <summary>마비의 추가 상태다. 원본의 발사와 이동이 이 비트를 보고 멈춘다.</summary>
    private const byte Paralyzed = 0x20;
    /// <summary>비행 유닛의 TYPE 부류다. 비행 유닛은 자기를 내보낸 시설의 레벨을 쓴다.</summary>
    private const uint Flyer = 0x100000;
    /// <summary>같은 자리의 그림이 본체 앞에 그려지게 하는 원본의 세로 오프셋이다.</summary>
    private const float PictureOffset = 0.0010000000474974513f;

    /// <summary>진행 중인 업그레이드 하나다.</summary>
    /// <param name="Until">끝나는 게임 시각이다.</param>
    /// <param name="Cover">겹쳐 놓은 그림의 SID다.</param>
    private readonly record struct Work(double Until, int Cover);

    /// <summary>자료의 규칙이다.</summary>
    private readonly KeepIslandUpgradeRules _rules;
    /// <summary>실제 세션의 장치다.</summary>
    private readonly KeepIslandUpgradeHooks _hooks;
    /// <summary>공격력을 복리가 아니라 더해서 올리는 TYPE과 그 비율(%)이다. 2026-12-30 DN 2.514(DN-KYIS-15)에서 제외 목록 대신 넣었다.</summary>
    private readonly Dictionary<uint, int> _linear;
    /// <summary>SID로 찾는 2 이상의 레벨이다.</summary>
    private readonly Dictionary<int, int> _levels = [];
    /// <summary>SID로 찾는 진행 중인 업그레이드다.</summary>
    private readonly Dictionary<int, Work> _running = [];

    /// <summary>규칙과 장치를 받아 둔다. 월드는 바꾸지 않는다.</summary>
    /// <param name="rules">자료의 규칙이다.</param>
    /// <param name="type">유닛 이름의 TYPE 번호다.</param>
    /// <param name="hooks">실제 세션의 장치다.</param>
    public KeepIslandUpgrades(KeepIslandUpgradeRules rules, Func<string, uint> type, KeepIslandUpgradeHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(rules); ArgumentNullException.ThrowIfNull(type); ArgumentNullException.ThrowIfNull(hooks);
        _rules = rules; _hooks = hooks; _linear = rules.LinearDamage.ToDictionary(item => type(item.Key), item => item.Value);
    }

    /// <summary>가장 높은 레벨의 사거리 배율이다. 유닛을 찾는 반경을 미리 넓힐 때 쓴다.</summary>
    public double TopRange => RangeAt(_rules.MaxLevel);

    /// <summary>레벨마다 복리로 커지는 배율이다(20%면 1, 1.2, 1.44 … 10레벨 약 5.16). HP·공격력과 가격에 쓴다.</summary>
    /// <param name="level">1부터 센 레벨이다.</param>
    /// <param name="percent">레벨마다 느는 비율(%)이다.</param>
    /// <remarks>네 판본의 값이 같도록 거듭제곱 함수 대신 차례로 곱한다. 2026-12-30 DN 2.511(DN-KYIS-12)에서 추가했다.</remarks>
    public static double PowerScale(int level, int percent)
    {
        double scale = 1;
        // 레벨을 하나 올릴 때마다 한 번 곱한다.
        for (int step = 1; step < level; step++) scale *= (100 + percent) / 100.0;
        return scale;
    }

    /// <summary>원래 값의 정해진 비율을 레벨마다 더하되 정해진 레벨까지만 커지는 배율이다(10%, 3레벨이면 1, 1.1, 1.2 뒤로 계속 1.2). 사정거리와 공급 범위에 쓴다.</summary>
    /// <param name="level">1부터 센 레벨이다.</param>
    /// <param name="percent">레벨마다 더하는 비율(%)이다.</param>
    /// <param name="maxLevel">더 커지지 않는 레벨이다.</param>
    /// <remarks>2026-12-30 DN 2.511(DN-KYIS-12)에서 HP·공격력의 배율과 나눴다.</remarks>
    public static double RangeScale(int level, int percent, int maxLevel) => (100 + (Math.Min(level, maxLevel) - 1) * percent) / 100.0;
    /// <summary>원래 값의 정해진 비율을 레벨마다 더하는 배율이다. 복리가 아니다(5%면 1, 1.05 … 10레벨 1.45). 아크 스파이어의 공격력에 쓴다.</summary>
    /// <param name="level">1부터 센 레벨이다.</param>
    /// <param name="percent">레벨마다 더하는 비율(%)이다.</param>
    /// <remarks>2026-12-30 DN 2.514(DN-KYIS-15)에서 추가했다.</remarks>
    public static double LinearScale(int level, int percent) => (100 + (level - 1) * percent) / 100.0;

    /// <summary>이어진 두 아크 스파이어에 쓸 배율이다. 연결 거리와 공격력 모두 둘 중 낮은 레벨을 따르므로, 한 기가 가로와 세로로 이어지면 방향마다 다를 수 있다.</summary>
    /// <param name="parent">전류를 내는 스파이어다.</param>
    /// <param name="other">이어지는 스파이어다. 부모를 넣으면 부모가 닿을 수 있는 가장 먼 배율이다.</param>
    /// <remarks>2026-12-30 DN 2.514(DN-KYIS-15)에서 추가했다.</remarks>
    public ArcSpireLink ArcLink(int parent, int other)
    {
        int level = Math.Min(Level(parent), Level(other));
        return new(RangeAt(level), LinearScale(level, _linear.GetValueOrDefault(_hooks.Pool.Slot(parent)[RawSidPool.TypeOffset])));
    }

    /// <summary>건설 뒤에 이 유닛의 업그레이드에 들어간 돈이다. 워크샾처럼 끝난 업그레이드만 세고 진행 중인 것은 넣지 않는다.</summary>
    /// <param name="sid">회수하려는 객체다. 올린 적이 없으면 0이다.</param>
    /// <remarks>2026-12-30 DN 2.514(DN-KYIS-15)에서 추가했다.</remarks>
    public int Invested(int sid)
    {
        if (!_levels.TryGetValue(sid, out int level)) return 0;
        uint type = _hooks.Pool.Slot(sid)[RawSidPool.TypeOffset]; int sum = 0;
        // 1레벨부터 지금 레벨 바로 앞까지, 레벨마다 냈던 값을 더한다.
        for (int step = 1; step < level; step++) sum += Price(type, step);
        return sum;
    }

    /// <summary>이 레벨에서 다음 레벨로 올리는 값이다. 첫 업그레이드는 건설 가격이고 그다음부터 레벨마다 복리로 비싸진다. 소수는 반올림한다. 2026-12-30 DN 2.511(DN-KYIS-12)</summary>
    /// <param name="type">유닛의 TYPE이다.</param>
    /// <param name="level">지금 레벨이다.</param>
    private int Price(uint type, int level) => (int)Math.Floor(_hooks.Cost(type) * PowerScale(level, _rules.CostPercent) + 0.5);

    /// <summary>자료의 규칙으로 구한, 이 레벨의 사거리 배율이다.</summary>
    /// <param name="level">1부터 센 레벨이다.</param>
    private double RangeAt(int level) => RangeScale(level, _rules.RangePercent, _rules.RangeMaxLevel);

    /// <summary>이 유닛의 레벨이다. 1부터 센다.</summary>
    public int Level(int sid) => _levels.GetValueOrDefault(sid, 1);
    /// <summary>이 유닛이 업그레이드 중인지다.</summary>
    public bool Busy(int sid) => _running.ContainsKey(sid);

    /// <summary>이 유닛의 최대 HP와 피해에 곱할 배율이다.</summary>
    public double Scale(int sid) => PowerScale(EffectiveLevel(sid), _rules.Percent);
    /// <summary>이 유닛의 사정거리에 곱할 배율이다. 2026-12-30 DN 2.511(DN-KYIS-12)에서 <see cref="Scale"/>과 나눴다.</summary>
    public double Range(int sid) => RangeAt(EffectiveLevel(sid));
    /// <summary>배율에 쓰는 레벨이다. 비행 유닛은 자기를 내보낸 시설의 레벨을 쓴다.</summary>
    private int EffectiveLevel(int sid)
    {
        if (_levels.Count == 0 || sid <= 0 || sid >= _hooks.Pool.Capacity) return 1;
        if (_levels.TryGetValue(sid, out int own)) return own;
        ReadOnlySpan<byte> raw = _hooks.Pool.Slot(sid);
        if (raw[OwnerAt] != KeepIslandWorld.Player || (raw[StateAt] & Gone) != 0 || (_hooks.Record(raw[RawSidPool.TypeOffset]).Flags2 & Flyer) == 0) return 1;
        return _levels.GetValueOrDefault(_hooks.Home(sid), 1);
    }

    /// <summary>제네레이터의 공급 반경에 곱할 배율이다. 업그레이드 중에는 0이라 공급하지 않는다.</summary>
    public double Reach(int sid) => Busy(sid) ? 0 : Range(sid);

    /// <summary>메뉴에 보일 상태다.</summary>
    /// <param name="sid">메뉴를 연 객체다.</param>
    /// <returns>업그레이드 대상이 아니면 null이다. 신전·워크샾·아웃포스트·다리는 대상이 아니다.</returns>
    public KeepIslandUpgradeState? State(int sid)
    {
        if (sid <= 0 || sid >= _hooks.Pool.Capacity) return null;
        ReadOnlySpan<byte> raw = _hooks.Pool.Slot(sid); uint type = raw[RawSidPool.TypeOffset];
        if (raw[OwnerAt] != KeepIslandWorld.Player || (raw[StateAt] & OffMap) != 0 || (raw[ExtraAt] & (Abstract | Picture)) != 0 || _hooks.Fixed(sid)) return null;
        OriginalTypeRecord record = _hooks.Record(type);
        if (AiImprovedStrategy.ClassifyAiTarget(record.Flags2, record.Group) is not (AiTargetKind.Gun or AiTargetKind.Supply)) return null;
        int level = Level(sid), cost = Price(type, level); if (cost <= 0) return null;
        KeepIslandUpgradeReason reason = level >= _rules.MaxLevel ? KeepIslandUpgradeReason.Max : Busy(sid) ? KeepIslandUpgradeReason.Busy
            : _hooks.Money() < cost ? KeepIslandUpgradeReason.Money : KeepIslandUpgradeReason.Ready;
        return new(level, Math.Min(level + 1, _rules.MaxLevel), cost, reason);
    }

    /// <summary>값을 치르고 업그레이드를 시작한다.</summary>
    /// <param name="sid">업그레이드할 유닛이다.</param>
    /// <returns>고를 수 없는 상태면 아무것도 바꾸지 않고 거짓이다.</returns>
    public bool Request(int sid)
    {
        if (State(sid) is not { Reason: KeepIslandUpgradeReason.Ready } state) return false;
        _hooks.Pay(state.Cost); _hooks.Pool.AllocatedBytes(sid)[ExtraAt] |= Paralyzed;
        _running.Add(sid, new(_hooks.Now() + _rules.Seconds, Cover(sid))); return true;
    }

    /// <summary>끝난 업그레이드를 마무리한다. 게임 시각을 쓰므로 일시 정지하면 함께 멈춘다.</summary>
    /// <param name="now">현재 게임 시각(초)이다.</param>
    public void Frame(double now)
    {
        if (_running.Count == 0) return;
        // 진행 중 목록이 바뀌므로 사본을 돈다.
        foreach ((int sid, Work work) in _running.ToArray()) if (now >= work.Until) Finish(sid, work);
    }

    /// <summary>유닛이 사라지기 전에 부른다. 그림과 기록을 지워 같은 번호를 받은 다음 유닛에 남지 않게 한다.</summary>
    /// <param name="sid">사라질 객체다. 기록이 없으면 아무 일도 하지 않는다.</param>
    public void Removed(int sid)
    {
        _levels.Remove(sid);
        if (_running.Remove(sid, out Work work)) Uncover(work.Cover);
    }

    /// <summary>모든 기록을 지운다. 월드를 떠날 때 부르며 객체는 건드리지 않는다.</summary>
    public void Close() { _levels.Clear(); _running.Clear(); }

    /// <summary>레벨을 올리고 HP를 가득 채운 뒤 다시 움직이게 한다. 유닛의 그림은 바꾸지 않는다.</summary>
    private void Finish(int sid, Work work)
    {
        _running.Remove(sid); Uncover(work.Cover);
        if ((_hooks.Pool.Slot(sid)[StateAt] & Gone) != 0) { _levels.Remove(sid); return; }
        _levels[sid] = Level(sid) + 1; _hooks.Pool.AllocatedBytes(sid)[ExtraAt] &= unchecked((byte)~Paralyzed);
        RawSquidHitPoints.Set(_hooks.Pool, sid, _hooks.MaxHitPoints(sid)); _hooks.Display(sid); _hooks.Completed();
    }

    /// <summary>본체와 같은 모양의 추상 그림을 겹쳐 놓고 정해진 시간의 건설 효과를 돌린다.</summary>
    /// <returns>그림의 SID다.</returns>
    private int Cover(int sid)
    {
        ReadOnlySpan<byte> source = _hooks.Pool.Slot(sid);
        float x = BinaryPrimitives.ReadSingleLittleEndian(source[14..]), y = BinaryPrimitives.ReadSingleLittleEndian(source[18..]) + PictureOffset;
        uint frame = BinaryPrimitives.ReadUInt32LittleEndian(source[FrameAt..]), owner = source[OwnerAt];
        int picture = _hooks.Picture(source[RawSidPool.TypeOffset]); Span<byte> raw = _hooks.Pool.AllocatedBytes(picture);
        BinaryPrimitives.WriteUInt32LittleEndian(raw[FrameAt..], frame); raw[ExtraAt] |= Picture | Abstract;
        _hooks.Owner(picture, owner); _hooks.Pop(picture, x, y); _hooks.Construct(picture, (float)_rules.Seconds); return picture;
    }

    /// <summary>겹쳐 놓은 그림을 지운다. 이미 없으면 아무 일도 하지 않는다.</summary>
    private void Uncover(int picture) { if (picture != 0 && (_hooks.Pool.Slot(picture)[StateAt] & Gone) == 0) _hooks.Destroy(picture); }
}
