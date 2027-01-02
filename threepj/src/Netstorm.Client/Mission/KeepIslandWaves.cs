// 21차 캠페인 "Twisted Tide"의 웨이브 진행만 계산한다. 월드와 화면은 모른다.
namespace Netstorm.Client.Mission;

/// <summary>웨이브 진행 단계다.</summary>
public enum KeepIslandPhase
{
    /// <summary>다음 웨이브를 기다린다.</summary>
    Countdown,
    /// <summary>적이 나오거나 살아 있다.</summary>
    Wave,
    /// <summary>모든 웨이브를 막았다.</summary>
    Won,
    /// <summary>신전이 파괴됐다.</summary>
    Lost,
}

/// <summary>출현 순서로 편 적 하나다.</summary>
/// <param name="At">웨이브가 시작된 뒤의 초다.</param>
/// <param name="Unit">유닛 이름이다.</param>
/// <param name="Tier">강화 단계다.</param>
/// <param name="Path">갈래 번호다.</param>
public readonly record struct KeepIslandSpawn(double At, string Unit, int Tier, int Path);

/// <summary>스테이지 하나의 카운트다운·출현 순서·승패·집계다.</summary>
/// <remarks>사용법은 프레임마다 <see cref="Advance"/>에 게임 시간 차이를 주고, 적이 전투로 사라지면 <see cref="EnemyKilled"/>, 신전에 닿아 사라지면
/// <see cref="EnemyArrived"/>, 신전이 파괴되면 <see cref="TempleLost"/>를 부르는 것이다. 게임 시간만 받으므로 일시 정지하면 같이 멈춘다.
/// 본보기는 webpj의 core/keep-island-waves.js다. 2026-12-29 DN 2.495(DN-KYIS-03)에서 추가했다.</remarks>
public sealed class KeepIslandWaves
{
    /// <summary>진행할 스테이지다.</summary>
    private readonly KeepIslandStage _stage;
    /// <summary>카운트다운 규칙이다.</summary>
    private readonly KeepIslandRules _rules;
    /// <summary>적 하나를 월드에 내보내는 장치다.</summary>
    private readonly Action<KeepIslandSpawn> _spawn;
    /// <summary>아직 나오지 않은 적이다.</summary>
    private Queue<KeepIslandSpawn> _queue = new();

    /// <summary>현재 단계다.</summary>
    public KeepIslandPhase Phase { get; private set; }
    /// <summary>다음 또는 현재 웨이브 번호다. 0부터 센다.</summary>
    public int Wave { get; private set; }
    /// <summary>남은 카운트다운(초)이다.</summary>
    public double Countdown { get; private set; }
    /// <summary>현재 웨이브가 시작되고 지난 초다.</summary>
    public double WaveTime { get; private set; }
    /// <summary>일시 정지를 뺀 플레이 시간(초)이다.</summary>
    public double Elapsed { get; private set; }
    /// <summary>전투로 파괴한 적의 수다.</summary>
    public int Kills { get; private set; }
    /// <summary>지금 살아 있는 적의 수다.</summary>
    public int Alive { get; private set; }
    /// <summary>승패가 정해진 순간의 플레이어 스톰파워다. 소수는 버린다. 정해지기 전에는 null이며 그 뒤의 파괴와 채취로 바뀌지 않는다. 2027-01-01 DN 2.524(DN-KYIS-18)에서 추가했다.</summary>
    public long? Money { get; private set; }

    /// <summary>첫 카운트다운부터 시작한다.</summary>
    /// <param name="stage">진행할 스테이지다.</param>
    /// <param name="rules">공통 규칙이다.</param>
    /// <param name="spawn">적 하나를 월드에 내보내는 장치다.</param>
    public KeepIslandWaves(KeepIslandStage stage, KeepIslandRules rules, Action<KeepIslandSpawn> spawn)
    {
        ArgumentNullException.ThrowIfNull(stage); ArgumentNullException.ThrowIfNull(rules); ArgumentNullException.ThrowIfNull(spawn);
        _stage = stage; _rules = rules; _spawn = spawn; Countdown = rules.FirstCountdown;
    }

    /// <summary>전체 웨이브 수다. 끝이 없는 무한 모드는 0이다.</summary>
    public int WaveCount => _stage.Endless is null ? _stage.Waves.Count : 0;
    /// <summary>승패가 정해졌는지다.</summary>
    public bool Finished => Phase is KeepIslandPhase.Won or KeepIslandPhase.Lost;
    /// <summary>아직 나오지 않은 적과 살아 있는 적의 합이다.</summary>
    public int Remaining => _queue.Count + Alive;

    /// <summary>한 웨이브의 묶음을 출현 시각 순서로 편다. 같은 시각이면 자료의 순서를 지킨다.</summary>
    /// <remarks>자료의 시각을 배율만큼 늘리고, 같은 갈래의 적은 최소 간격 이상 띄우고, 정한 마릿수마다 더 쉰다. 뒤로 민 시간은 그 뒤의 적 모두에 더하므로
    /// 순서와 쉬는 시간이 유지된다. 간격 규칙은 2026-12-30 DN 2.509(DN-KYIS-11)에서 추가했다.</remarks>
    /// <param name="groups">웨이브의 묶음이다.</param>
    /// <param name="pace">적이 나오는 속도다.</param>
    public static IReadOnlyList<KeepIslandSpawn> SpawnList(IReadOnlyList<KeepIslandGroup> groups, KeepIslandSpawnRules pace)
    {
        ArgumentNullException.ThrowIfNull(groups); ArgumentNullException.ThrowIfNull(pace);
        var list = new List<KeepIslandSpawn>();
        // 묶음마다 첫 적은 delay초에, 다음 적은 gap초 간격으로 나온다.
        foreach (KeepIslandGroup group in groups)
            // 웨이브의 묶음마다 적 하나하나의 등장 시각과 갈래를 목록에 펼친다.
            for (int index = 0; index < group.Count; index++) list.Add(new(group.Delay + index * group.Gap, group.Unit, group.Tier, group.Path));
        KeepIslandSpawn[] order = [.. list.OrderBy(item => item.At)];
        double shift = 0; // 지금까지 뒤로 민 시간이다.
        var last = new Dictionary<int, double>(); // 갈래마다 마지막 적이 나온 시각이다.
        // 나오는 순서대로 실제 시각을 정한다.
        for (int index = 0; index < order.Length; index++)
        {
            if (index != 0 && index % pace.RestEvery == 0) shift += pace.RestSeconds;
            double wanted = order[index].At * pace.Pace + shift, at = Math.Max(wanted, last.TryGetValue(order[index].Path, out double before) ? before + pace.MinGap : 0);
            shift += at - wanted; last[order[index].Path] = at; order[index] = order[index] with { At = at };
        }
        return order;
    }

    /// <summary>남은 초를 분:초로 적는다. 0초가 되기 전에는 1초로 올려 보인다.</summary>
    public static string Clock(double seconds)
    {
        int whole = (int)Math.Max(0, Math.Ceiling(seconds));
        return $"{whole / 60}:{whole % 60:00}";
    }

    /// <summary>카운트다운 중이면 다음 웨이브를 바로 시작한다. 보너스는 없다.</summary>
    /// <returns>시작했으면 참이다.</returns>
    public bool StartNow()
    {
        if (Phase != KeepIslandPhase.Countdown) return false;
        Countdown = 0; Begin(); return true;
    }

    /// <summary>게임 시간 차이만큼 진행한다. 긴 시간이 한 번에 들어와도 카운트다운과 출현 순서를 건너뛰지 않는다.</summary>
    /// <param name="seconds">지난 게임 시간(초)이다.</param>
    public void Advance(double seconds)
    {
        if (!(seconds >= 0)) throw new ArgumentOutOfRangeException(nameof(seconds), "웨이브 진행 시간 오류");
        if (Finished) return;
        Elapsed += seconds;
        double left = seconds;
        if (Phase == KeepIslandPhase.Countdown)
        {
            if (left < Countdown) { Countdown -= left; return; }
            left -= Countdown; Countdown = 0; Begin();
        }
        WaveTime += left;
        // 시각이 된 적을 순서대로 내보낸다. 내보내는 중에 승패가 정해지면 멈춘다.
        while (!Finished && _queue.TryPeek(out KeepIslandSpawn next) && next.At <= WaveTime) { _queue.Dequeue(); Alive++; _spawn(next); }
        Settle();
    }

    /// <summary>살아 있는 적 하나가 전투로 파괴됐다.</summary>
    public void EnemyKilled() { if (Alive > 0) Alive--; if (!Finished) Kills++; }
    /// <summary>살아 있는 적 하나가 신전에 닿아 사라졌다. 파괴 수에 세지 않는다.</summary>
    public void EnemyArrived() { if (Alive > 0) Alive--; }
    /// <summary>신전이 파괴됐다. 이미 이긴 뒤에는 바뀌지 않는다.</summary>
    public void TempleLost() { if (Finished) return; Phase = KeepIslandPhase.Lost; _queue.Clear(); }

    /// <summary>승패가 정해진 순간의 금액을 한 번만 적는다. 아직 정해지지 않았거나 이미 적었으면 아무것도 하지 않는다. 2027-01-01 DN 2.524(DN-KYIS-18)에서 추가했다.</summary>
    /// <param name="money">플레이어의 현재 스톰파워다.</param>
    public void SettleMoney(double money) { if (Finished && Money is null) Money = (long)Math.Max(0, Math.Floor(money)); }

    /// <summary>현재 번호의 웨이브를 시작한다.</summary>
    private void Begin() { Phase = KeepIslandPhase.Wave; WaveTime = 0; _queue = new(SpawnList(_stage.Groups(Wave), _rules.Spawn)); }

    /// <summary>나올 적과 살아 있는 적이 모두 없으면 다음 카운트다운이나 승리로 넘어간다.</summary>
    private void Settle()
    {
        if (Phase != KeepIslandPhase.Wave || Remaining != 0) return;
        if (WaveCount != 0 && Wave + 1 >= WaveCount) { Phase = KeepIslandPhase.Won; return; }
        Wave++; Phase = KeepIslandPhase.Countdown; Countdown = _rules.NextCountdown;
    }
}
