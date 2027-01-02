// 11차 난이도의 행동 속도를 인공지능마다 따로 보관하고 계산한다(cpppj o/AiPace.h/.cpp).
// 설정 세 값(다리·재생산·행동 간격)은 AiDifficulty가 곱하고, 여기서는 원본이 상수로 둔 대기와 유닛 명령의 간격을 맡는다. (2027-01-02 2.529)
namespace Netstorm.Core.Original;

/// <summary>인공지능 하나의 행동 속도다. 본체 저장소(<see cref="RawAiBrainMemory"/>)가 본체마다 하나씩 갖는다. 배율이 1(보통·어려움)이면 모든 값이 원본과 같다.</summary>
/// <remarks>2027-01-02 2.529에서 cpppj 1615의 AiPace를 이식했다.</remarks>
public sealed class AiPace
{
    /// <summary>유닛 하나의 마지막 이동 기록이다.</summary>
    private sealed class Walk
    {
        /// <summary>마지막으로 보았을 때 이동 중이었는지다.</summary>
        public bool Moving;
        /// <summary>그 이동을 처음 본 시각이다.</summary>
        public double Started;
        /// <summary>이동 중인 것을 마지막으로 본 시각이다.</summary>
        public double Seen;
        /// <summary>다음 명령이 가능한 시각이다.</summary>
        public double Ready;
    }

    /// <summary>짓고 있는 신전·워크샾의 배치 시각이며 음수면 없다.</summary>
    private double _building = -1.0;
    /// <summary>짓고 있는 에너지 시설의 배치 시각이며 음수면 없다.</summary>
    private double _supply = -1.0;
    /// <summary>신전·워크샾을 짓고 난 휴식이 끝나는 시각이다.</summary>
    private double _rested;
    /// <summary>유닛 번호별 이동 기록이다. 배율이 1 이하면 쓰지 않는다.</summary>
    private readonly Dictionary<uint, Walk> _walks = [];

    /// <summary>현재 배율이다. 2면 두 배 느리고 0.5면 두 배 빠르다.</summary>
    public double Factor { get; private set; } = 1.0;

    /// <summary>새 인공지능의 배율을 정하고 이전 기록을 지운다.</summary>
    /// <param name="factor">행동 주기 배율이다. 0 이하나 비유한 값은 1로 둔다.</param>
    public void Reset(double factor)
    {
        Factor = double.IsFinite(factor) && factor > 0.0 ? factor : 1.0;
        _building = _supply = -1.0;
        _rested = 0.0;
        _walks.Clear();
    }

    /// <summary>원본의 고정 대기(초)에 배율을 곱한다.</summary>
    /// <param name="seconds">원본 상수(초)다.</param>
    public double Wait(double seconds) => seconds * Factor;

    /// <summary>한 프레임에 살펴볼 칸 수를 배율로 나눈다. 최소 1이다.</summary>
    /// <param name="cells">원본 칸 수다.</param>
    public int Budget(int cells) => Math.Max(1, (int)(cells / Factor));

    /// <summary>신전·워크샾을 배치한 시각을 적는다.</summary>
    /// <param name="now">현재 게임 시각이다.</param>
    public void PlaceBuilding(double now) => _building = now;

    /// <summary>에너지 시설을 배치한 시각을 적는다.</summary>
    /// <param name="now">현재 게임 시각이다.</param>
    public void PlaceSupply(double now) => _supply = now;

    /// <summary>신전·워크샾이 완공된 뒤 다음 건설이 가능한 시각이다. 원본은 바로(0) 풀린다. 배율이 1보다 크면 짓는 데 걸린 시간의 (배율-1)배를 더 쉰다.</summary>
    /// <param name="now">완공된 게임 시각이다.</param>
    public double FinishBuilding(double now) => _rested = Finish(ref _building, now);

    /// <summary>신전·워크샾을 짓고 나서 쉬는 중인지 답한다. 새 워크샾의 생산 준비가 휴식과 겹치지 않게 미루는 데 쓴다. 배율이 1 이하면 늘 거짓이다.</summary>
    /// <param name="now">현재 게임 시각이다.</param>
    public bool Resting(double now) => now < _rested;

    /// <summary>에너지 시설이 완공된 뒤 다음 에너지 시설이 가능한 시각이다. 계산은 <see cref="FinishBuilding"/>과 같다.</summary>
    /// <param name="now">완공된 게임 시각이다.</param>
    public double FinishSupply(double now) => Finish(ref _supply, now);

    /// <summary>사제나 채취 유닛에 새 명령을 내려도 되는지 답한다. 배율이 1보다 크면 이동을 마친 뒤 이동한 시간의 (배율-1)배를 쉰다.</summary>
    /// <param name="unit">유닛 번호다.</param>
    /// <param name="moving">지금 이동 중인지다.</param>
    /// <param name="now">현재 게임 시각이다.</param>
    public bool UnitReady(uint unit, bool moving, double now)
    {
        if (Factor <= 1.0) return true;
        if (!_walks.TryGetValue(unit, out Walk? walk)) _walks[unit] = walk = new();
        if (moving)
        {
            if (!walk.Moving) walk.Started = now;
            walk.Moving = true;
            walk.Seen = now;
            return true;
        }
        if (walk.Moving)
        {
            walk.Moving = false;
            walk.Ready = walk.Seen + (walk.Seen - walk.Started) * (Factor - 1.0);
        }
        return now >= walk.Ready;
    }

    /// <summary>배치 시각에서 쉴 시간을 구하고 기록을 비운다. 배율이 1 이하이거나 배치한 기록이 없으면 원본처럼 0이다.</summary>
    /// <param name="placed">배치 시각 기록이다.</param>
    /// <param name="now">완공된 게임 시각이다.</param>
    private double Finish(ref double placed, double now)
    {
        double started = placed;
        placed = -1.0;
        return Factor <= 1.0 || started < 0.0 || now < started ? 0.0 : now + (now - started) * (Factor - 1.0);
    }
}
