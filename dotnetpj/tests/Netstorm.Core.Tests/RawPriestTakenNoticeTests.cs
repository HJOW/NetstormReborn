using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// CPP 사제 포획 안내의 순서와 현재 값·실패 접두를 독립 장치로 검증한다.
namespace Netstorm.Core.Tests;

/// <summary>동일 풀과 가변 장치로 포획 안내의 선택 경계를 검증한다.</summary>
public sealed class RawPriestTakenNoticeTests
{
    /// <summary>부모 SID 5를 확보하고 현재 소유자를 지정한다.</summary>
    private static RawSidPool Pool(byte owner)
    {
        var pool = new RawSidPool(24000, false, edition: OriginalEdition.Patch1078);
        Assert.Equal(5, pool.Allocate(SidAllocation.Client));
        pool.RawSlot(5)[34] = owner;
        return pool;
    }

    /// <summary>참여 갱신 뒤 로컬 소유자면 손상된 이전 소유자도 읽지 않고 반환한다.</summary>
    [Fact]
    public void LocalCaptorRefreshesBeforeEarlyReturn()
    {
        var pool = Pool(2);
        var deadlines = new double[9];
        var calls = new List<uint>();
        var notice = new RawPriestTakenNotice(pool, () => 2, deadlines, new() { Refresh = calls.Add });
        notice.Notify(5, uint.MaxValue);
        Assert.Equal(new[] { uint.MaxValue }, calls);
        Assert.All(deadlines, value => Assert.Equal(0, value));
    }

    /// <summary>음향 이후 owner를 다시 읽고 이름 조회 전의 owner와 최초 색을 각각 보존한다.</summary>
    [Fact]
    public void SoundAndClockMutationsPreserveOriginalReadOrder()
    {
        var pool = Pool(3);
        var deadlines = new double[9];
        var calls = new List<string>();
        int clocks = 0;
        var hooks = new PriestTakenNoticeHooks
        {
            Refresh = owner => calls.Add("refresh:" + owner),
            Sound = name => { calls.Add("sound:" + name); pool.RawSlot(5)[34] = 4; },
            WallSeconds = () =>
            {
                clocks++;
                calls.Add("clock:" + clocks);
                if (clocks == 1) deadlines[1] = 7;
                return clocks == 1 ? 10 : 11;
            },
            Name = owner =>
            {
                calls.Add("name:" + owner);
                if (owner == 1) pool.RawSlot(5)[34] = 6;
                return "P" + owner;
            },
            Tell = text => calls.Add("tell:" + text),
        };
        var notice = new RawPriestTakenNotice(pool, () => 1, deadlines, hooks);
        hooks.Sound = _ => throw new InvalidOperationException("외부 훅 변경");
        notice.Notify(5, 1);
        Assert.Equal(new[] { "refresh:1", "sound:ourPriestCaptured.wav", "clock:1", "name:1", "name:4",
            "tell:WarnYourPriestTaken(1,P4,P1,~w,~l)", "clock:2" }, calls);
        Assert.Equal(31, deadlines[1]);
    }

    /// <summary>20초 제한은 음향을 막지 않으며 최종 벽시각으로 기한을 다시 쓴다.</summary>
    [Fact]
    public void SuppressedTellStillPlaysSoundAndMovesDeadline()
    {
        var pool = Pool(3);
        var deadlines = new double[9]; deadlines[2] = 100;
        var calls = new List<string>();
        int clocks = 0;
        var notice = new RawPriestTakenNotice(pool, () => 1, deadlines, new()
        {
            Refresh = _ => calls.Add("refresh"),
            Sound = name => calls.Add(name),
            WallSeconds = () => { clocks++; return clocks == 1 ? 5 : 8; },
            Name = _ => throw new InvalidOperationException("제한 중 미선택 이름"),
            Tell = _ => throw new InvalidOperationException("제한 중 미선택 Tell"),
        });
        notice.Notify(5, 2);
        Assert.Equal(new[] { "refresh", "enemyPriestCaptured.wav" }, calls);
        Assert.Equal(2, clocks);
        Assert.Equal(28, deadlines[2]);
    }

    /// <summary>중립·다른 사제의 키와 색·음향 선택을 구별한다.</summary>
    [Theory]
    [InlineData(0u, "WarnNeutralPriestTaken(0,P8,P0,~a,~q)", "")]
    [InlineData(2u, "WarnPriestTaken(2,P8,P2,~a,~r)", "enemyPriestCaptured.wav")]
    public void NeutralAndOtherOwnersUseOriginalKeys(uint previous, string expected, string sound)
    {
        var pool = Pool(8);
        var deadlines = new double[9];
        var sounds = new List<string>();
        var tells = new List<string>();
        var notice = new RawPriestTakenNotice(pool, () => 1, deadlines, new()
        {
            Refresh = _ => { }, Sound = sounds.Add, WallSeconds = () => 4,
            Name = owner => "P" + owner, Tell = tells.Add,
        });
        notice.Notify(5, previous);
        Assert.Equal(new[] { expected }, tells);
        Assert.Equal(sound.Length == 0 ? Array.Empty<string>() : new[] { sound }, sounds);
        Assert.Equal(24, deadlines[previous]);
    }

    /// <summary>기한과 현재 시각이 같으면 안내하며 범위 밖 현재 owner의 색은 중립색이다.</summary>
    [Fact]
    public void DeadlineEqualityAndUnknownOwnerKeepNativeFormatting()
    {
        var pool = Pool(255);
        var deadlines = new double[9]; deadlines[0] = 4;
        var tells = new List<string>();
        var notice = new RawPriestTakenNotice(pool, () => 1, deadlines, new()
        {
            Refresh = _ => { }, WallSeconds = () => 4,
            Name = owner => owner == 0 ? "N\0ignored" : "C",
            Tell = tells.Add,
        });
        notice.Notify(5, 0);
        Assert.Equal(new[] { "WarnNeutralPriestTaken(0,C,N,~q,~q)" }, tells);
        Assert.Equal(24, deadlines[0]);
    }

    /// <summary>잘못된 이전 owner와 선택된 음향 누락은 참여 갱신 뒤에만 실패한다.</summary>
    [Fact]
    public void SelectedFailurePreservesRefreshAndDeadline()
    {
        var pool = Pool(3);
        var deadlines = new double[9]; deadlines[1] = 9;
        var calls = new List<uint>();
        var notice = new RawPriestTakenNotice(pool, () => 1, deadlines, new() { Refresh = calls.Add });
        Assert.Throws<ArgumentOutOfRangeException>(() => notice.Notify(5, 9));
        Assert.Throws<InvalidOperationException>(() => notice.Notify(5, 1));
        Assert.Equal(new uint[] { 9, 1 }, calls);
        Assert.Equal(9, deadlines[1]);
    }

    /// <summary>지역 256바이트를 넘는 서식은 Tell과 최종 기한 쓰기 전에 실패한다.</summary>
    [Fact]
    public void OversizedFormattedNoticeDoesNotPublishOrUpdateDeadline()
    {
        var pool = Pool(3);
        var deadlines = new double[9];
        int tells = 0, clocks = 0;
        var notice = new RawPriestTakenNotice(pool, () => 1, deadlines, new()
        {
            Refresh = _ => { }, Sound = _ => { }, WallSeconds = () => { clocks++; return 1; },
            Name = _ => new string('A', 240), Tell = _ => tells++,
        });
        Assert.Throws<ArgumentOutOfRangeException>(() => notice.Notify(5, 1));
        Assert.Equal(0, tells);
        Assert.Equal(1, clocks);
        Assert.Equal(0, deadlines[1]);
    }

    /// <summary>판본과 물리 기한 수를 생성 시 검증한다.</summary>
    [Fact]
    public void ConstructionRejectsWrongEditionOrDeadlineCount()
    {
        var cd = new RawSidPool(24000, false, edition: OriginalEdition.Cd1072);
        Assert.Throws<ArgumentException>(() => new RawPriestTakenNotice(cd, () => 1, new double[9], new()));
        Assert.Throws<ArgumentException>(() => new RawPriestTakenNotice(Pool(1), () => 1, new double[8], new()));
    }
}
