using System.Buffers.Binary;

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 BattleResourceFrameGlobals, BattleResourceFrameHooks, RawBattleResourceFrame 형식이 있다.
namespace Netstorm.Core.Original;

/// <summary>자원 프레임이 빌리는 현재 전역이다. 효과 뒤에도 원문 위치에서 다시 읽도록 조회 함수로 받는다.</summary>
/// <remarks>2026-12-25 2.470에서 추가했다. 근거: cpppj o/RawBattleResourceFrame.h의 BattleResourceFrameGlobals.</remarks>
public sealed record BattleResourceFrameGlobals
{
    /// <summary>마법·수입·간헐천 기한과 자원 양을 가진 장기 전역이다.</summary>
    public required RawGameAuxState Aux { get; init; }

    /// <summary>로그인 기한이다. 0이 아니면 아직 로그인 중이라 아무 일도 하지 않는다.</summary>
    public required Func<double> LoginEnd { get; init; }

    /// <summary>이번 프레임의 게임 시각이다.</summary>
    public required Func<double> Now { get; init; }

    /// <summary>이 프로그램이 전투의 서버(방장)인지다.</summary>
    public required Func<bool> Boss { get; init; }

    /// <summary>전투 중인지다.</summary>
    public required Func<bool> Battle { get; init; }

    /// <summary>단일 미션인지다.</summary>
    public required Func<bool> Single { get; init; }

    /// <summary>편집기인지다.</summary>
    public required Func<uint> Editor { get; init; }

    /// <summary>현재 로컬 플레이어 번호다. 수입 패킷의 보낸 쪽이다.</summary>
    public required Func<uint> Owner { get; init; }

    /// <summary>현재 87바이트 전투 옵션이다.</summary>
    public required ReadOnlyMemory<byte> Options { get; init; }

    /// <summary>현재 플레이어 9행(행마다 180바이트)이다.</summary>
    public required Func<ReadOnlyMemory<byte>> Players { get; init; }
}

/// <summary>자원 프레임의 실제 효과다. 선택된 가지에서만 요구하며 없으면 예외를 낸다.</summary>
/// <remarks>2026-12-25 2.470에서 추가했다. 근거: cpppj o/RawBattleResourceFrame.h의 BattleResourceFrameHooks.</remarks>
public sealed record BattleResourceFrameHooks
{
    /// <summary>마법 결정(너겟)을 보충한다(원본 00485e40).</summary>
    public Action? Replenish { get; init; }

    /// <summary>받는 플레이어, 보내는 플레이어, 금액으로 수입 패킷을 서버에 보낸다.</summary>
    public Action<uint, uint, int>? Income { get; init; }

    /// <summary>설정 predictableGeysers가 1인지다.</summary>
    public Func<bool>? Predictable { get; init; }

    /// <summary>지역 난수의 시드로 쓸 벽시각이다.</summary>
    public Func<double>? WallSeconds { get; init; }

    /// <summary>현재 옵션의 간헐천 예산이다.</summary>
    public Func<int>? Budget { get; init; }

    /// <summary>현재 옵션의 밀도다.</summary>
    public Func<int>? Density { get; init; }

    /// <summary>현재 옵션의 간격이다.</summary>
    public Func<int>? Spacing { get; init; }

    /// <summary>월드 전체 범위다.</summary>
    public Func<FortRandomRectangle>? Whole { get; init; }

    /// <summary>3×3으로 나눈 한 구역(1..9)의 범위다.</summary>
    public Func<int, FortRandomRectangle>? Partition { get; init; }

    /// <summary>한 범위 안의 간헐천 수를 센다.</summary>
    public Func<FortRandomRectangle, uint>? Count { get; init; }

    /// <summary>월드 전체의 간헐천 수다.</summary>
    public Func<uint>? GeyserCount { get; init; }

    /// <summary>간헐천 한 개의 자원 비용이다.</summary>
    public Func<float>? TypeCost { get; init; }

    /// <summary>후보가 둘 이상일 때만 공유 난수로 하나를 고른다.</summary>
    public Func<uint, uint>? Choose { get; init; }

    /// <summary>개수, 지역 난수, 범위, 허용 조건으로 간헐천을 만든다.</summary>
    public Action<int, GameRandom, FortRandomRectangle, GeyserPlacementOptions>? Populate { get; init; }
}

/// <summary>전투 중 자원을 때맞춰 채우는 프레임이다(원본 00486bc0): 마법 결정 보충, 주기 SP 수입, 새 간헐천 생성.</summary>
/// <remarks>
/// 사용법: 월드 프레임 뒤에 <see cref="Run"/>을 프레임마다 한 번 부른다. 기한이 되지 않은 일은 하지 않고, 한 번 만료될 때 한 번만 처리한다.
/// 단일 미션에서는 30초마다 간헐천을 보충한다. 2026-12-25 2.470에서 추가했다. 이전에는 DN에 이 프레임이 없어
/// 새 간헐천이 생기지 않고, 네트워크 전투의 주기 수입과 마법 결정 보충도 동작하지 않았다. 근거: cpppj o/RawBattleResourceFrame.cpp.
/// </remarks>
public static class RawBattleResourceFrame
{
    /// <summary>플레이어 한 행의 바이트 수다.</summary>
    private const int PlayerStride = 180;

    /// <summary>중립을 포함한 플레이어 행 수다.</summary>
    private const int PlayerCount = 9;

    /// <summary>플레이어 행의 구독자 DWORD 위치다. 0이면 비어 있는 자리다.</summary>
    private const int SubscriberOffset = 0x2c;

    /// <summary>플레이어 행의 상태 비트 위치다.</summary>
    private const int FlagsOffset = 0x50;

    /// <summary>로그인을 마친 플레이어의 상태 비트 둘(0x02, 0x20)이다.</summary>
    private const byte LoggedMask = 0x22;

    /// <summary>옵션 안의 간헐천 방식 위치다. 1은 전체에서 한 개, 2는 3×3 구역이다.</summary>
    private const int GeyserModeOffset = 18;

    /// <summary>옵션 안의 숨은 플레이어 표 위치다.</summary>
    private const int HiddenOffset = 62;

    /// <summary>마법 결정 보충 간격(초)이다.</summary>
    private const double SpellSeconds = 20.0;

    /// <summary>단일 미션의 간헐천 보충 간격(초)이다.</summary>
    public const int SingleGeyserSeconds = 30;

    /// <summary>predictableGeysers가 켜졌을 때 쓰는 지역 난수의 고정 시드다.</summary>
    private const uint PredictableSeed = 0xbeef;

    /// <summary>한 프레임을 처리한다.</summary>
    /// <param name="globals">현재 게임 전역이다.</param>
    /// <param name="hooks">선택된 가지에서만 부르는 실제 효과다.</param>
    public static void Run(BattleResourceFrameGlobals globals, BattleResourceFrameHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals);
        ArgumentNullException.ThrowIfNull(hooks);
        if (globals.Options.Length != RawBattleResourceOptions.OptionBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(globals), "일반 자원 프레임 옵션 87바이트 누락");
        }

        if (globals.LoginEnd() != 0.0)
        {
            return;
        }

        SpellStep(globals, hooks);
        IncomeStep(globals, hooks);
        GeyserStep(globals, hooks);
    }

    /// <summary>마법 결정의 기한이 되면 방장이 보충하고 남은 횟수를 하나 줄인다. 새 기한은 보충 뒤에 읽은 시각에서 센다.</summary>
    private static void SpellStep(BattleResourceFrameGlobals g, BattleResourceFrameHooks h)
    {
        RawGameAuxState aux = g.Aux;
        if (unchecked((int)aux.SpellCount) <= 0 || aux.SpellDeadline == 0.0 || !(g.Now() >= aux.SpellDeadline))
        {
            return;
        }

        if (g.Boss())
        {
            Need(h.Replenish)();
        }

        double next = g.Now() + SpellSeconds;
        aux.SpellCount = unchecked(aux.SpellCount - 1);
        aux.SpellDeadline = next;
    }

    /// <summary>수입 기한이 되면 방장이 숨지 않은 참가자마다 수입 패킷을 보낸다. 첫 만료는 준비 표시만 남긴다.</summary>
    private static void IncomeStep(BattleResourceFrameGlobals g, BattleResourceFrameHooks h)
    {
        RawGameAuxState aux = g.Aux;
        if (aux.GeyserFrameFlag != 0 || !(g.Now() >= aux.GeyserDeadline))
        {
            return;
        }

        if (!g.Battle())
        {
            aux.IncomePrimed = 0;
        }

        if (!g.Boss() || !g.Battle() || !AllLogged(g) || RawBattleResourceOptions.IncomePeriod(g.Options.Span) == 0)
        {
            return;
        }

        int period = RawBattleResourceOptions.IncomePeriod(g.Options.Span);
        uint primed = aux.IncomePrimed;
        aux.GeyserDeadline = period + g.Now();
        if (primed == 0)
        {
            aux.IncomePrimed = 1;
            return;
        }

        // 숨은 플레이어인지 먼저 보고, 자리에 사람이나 AI가 있는 행에만 보낸다.
        for (uint owner = 1; owner < PlayerCount; owner++)
        {
            if (g.Options.Span[HiddenOffset + (int)owner] == 0 && Subscriber(g, owner) != 0)
            {
                Need(h.Income)(owner, g.Owner(), RawBattleResourceOptions.IncomeAmount(g.Options.Span));
            }
        }
    }

    /// <summary>보충 기한이 되면 방장이 옵션과 남은 자원에 따라 새 간헐천을 만든다.</summary>
    private static void GeyserStep(BattleResourceFrameGlobals g, BattleResourceFrameHooks h)
    {
        RawGameAuxState aux = g.Aux;
        if (aux.OrdinaryGeysers != 0 || !(g.Now() >= aux.SecondaryGeyserDeadline))
        {
            return;
        }

        int period = g.Single() ? SingleGeyserSeconds : RawBattleResourceOptions.GeyserPeriod(g.Options.Span);
        bool boss = g.Boss();
        aux.SecondaryGeyserDeadline = period + g.Now();
        if (!boss || g.Editor() != 0 || RawBattleResourceOptions.GeyserPeriod(g.Options.Span) == 0 || !AllLogged(g))
        {
            return;
        }

        var random = new GameRandom(PredictableSeed);
        if (!Need(h.Predictable)())
        {
            random.SetState(RawFortFinishOwner.TimeSeed(Need(h.WallSeconds)()));
        }

        if (!g.Single() && g.Battle())
        {
            if (g.Options.Span[GeyserModeOffset] == 2)
            {
                PopulatePartition(random, h);
            }

            if (g.Options.Span[GeyserModeOffset] != 1)
            {
                return;
            }
        }

        // 남은 자원이 한 개 값보다 많으면 바로 만들고, 아니면 전체 수가 예산의 1/3보다 적을 때만 만든다.
        float resource = aux.ResourcePool;
        if (!(Need(h.TypeCost)() < resource))
        {
            int target = Need(h.Budget)() / 3;
            if (unchecked((int)Need(h.GeyserCount)()) >= target)
            {
                return;
            }
        }

        FortRandomRectangle rectangle = Need(h.Whole)();
        Need(h.Populate)(1, random, rectangle, new GeyserPlacementOptions(0, 1, 1));
    }

    /// <summary>3×3 구역 가운데 목표보다 적은 곳 하나를 골라 부족한 수의 절반(최소 한 개)을 만든다.</summary>
    private static void PopulatePartition(GameRandom random, BattleResourceFrameHooks h)
    {
        int budget = Need(h.Budget)();
        int density = Need(h.Density)();
        double original = budget;
        double densityAddition = density switch { 1 => 0.1, 2 => 0.2, _ => 0.0 };
        int adjusted = Truncate((densityAddition + 1.0) * original);
        int spacing = Need(h.Spacing)();
        double sizeAddition = spacing switch { 3 => -0.2, 4 => -0.1, 6 => 0.1, _ => 0.0 };
        int corner = Truncate(sizeAddition * original + adjusted) / 2 / 4;
        int center = unchecked(corner + 1);
        var counts = new int[10];
        // 아홉 구역을 먼저 모두 센 뒤 고른다.
        for (int cell = 1; cell <= 9; cell++)
        {
            FortRandomRectangle area = Need(h.Partition)(cell);
            counts[cell] = unchecked((int)Need(h.Count)(area));
        }

        var choices = new List<int>();
        // 후보 순서는 구역 번호 순서다.
        for (int cell = 1; cell <= 9; cell++)
        {
            if (counts[cell] < Target(cell, corner, center))
            {
                choices.Add(cell);
            }
        }

        if (choices.Count == 0)
        {
            return;
        }

        uint selected = choices.Count == 1 ? 0u : Need(h.Choose)((uint)choices.Count);
        if (selected >= choices.Count)
        {
            throw new InvalidOperationException("일반 간헐천 실제 난수 후보 범위");
        }

        int chosen = choices[(int)selected];
        int missing = unchecked(Target(chosen, corner, center) - counts[chosen]);
        int quantity = missing <= 1 ? 1 : missing / 2;
        FortRandomRectangle rectangle = Need(h.Partition)(chosen);
        Need(h.Populate)(quantity, random, rectangle, new GeyserPlacementOptions(1, 1, 1));
    }

    /// <summary>구역의 목표 수다. 가운데는 center, 네 모서리는 corner, 네 변은 center의 절반이다.</summary>
    private static int Target(int cell, int corner, int center) => cell == 5 ? center : cell is 1 or 3 or 7 or 9 ? corner : center / 2;

    /// <summary>자리가 찬 모든 플레이어가 로그인을 마쳤는지 본다.</summary>
    private static bool AllLogged(BattleResourceFrameGlobals g)
    {
        bool result = true;
        // 원문처럼 중간에 멈추지 않고 여덟 행을 모두 본다.
        for (uint owner = 1; owner < PlayerCount; owner++)
        {
            if (Subscriber(g, owner) != 0 && (Players(g)[(int)owner * PlayerStride + FlagsOffset] & LoggedMask) == 0)
            {
                result = false;
            }
        }

        return result;
    }

    /// <summary>플레이어 행의 구독자 값을 현재 기록에서 읽는다.</summary>
    private static uint Subscriber(BattleResourceFrameGlobals g, uint owner)
        => BinaryPrimitives.ReadUInt32LittleEndian(Players(g).Slice((int)owner * PlayerStride + SubscriberOffset, 4));

    /// <summary>현재 플레이어 기록을 다시 빌리고 크기를 확인한다.</summary>
    private static ReadOnlySpan<byte> Players(BattleResourceFrameGlobals g)
    {
        ReadOnlySpan<byte> rows = g.Players().Span;
        return rows.Length == PlayerCount * PlayerStride ? rows : throw new InvalidOperationException("자원 프레임 플레이어 9행 물리 누락");
    }

    /// <summary>실수를 부호 있는 64비트로 자른 뒤 아래 32비트를 쓴다. 범위 밖과 NaN은 0이다.</summary>
    private static int Truncate(double value)
        => !double.IsFinite(value) || value >= 9223372036854775808.0 || value < -9223372036854775808.0 ? 0 : unchecked((int)(long)value);

    /// <summary>선택된 효과가 없으면 성공으로 넘기지 않고 예외를 낸다.</summary>
    private static T Need<T>(T? effect) where T : class => effect ?? throw new InvalidOperationException("일반 자원 프레임의 실제 장치 미연결");
}
