// 현재 전투/옵션·장식 역할과 실제 로컬/세계 배치를 원문 순서로 묶는다.
namespace Netstorm.Core.Original;

/// <summary>값 사본 대신 같은 실제 전역/87BYTE 옵션·4DWORD 역할을 빌린다.</summary>
public sealed record WorldGeyserState
{
    /// <summary>로컬 생성 뒤 현재 전투 관문을 조회한다.</summary>
    public required Func<bool> Battle { get; init; }
    /// <summary>반복 중 바뀐9/18번도 현재 메모리에서 읽는다.</summary>
    public required ReadOnlyMemory<byte> Options { get; init; }
    /// <summary>현재 treeTwo/RUIN/treeThree/Monument의 같은 네 DWORD다.</summary>
    public required ReadOnlyMemory<uint> DecorationTypes { get; init; }
    /// <summary>10차 NB04의 제품 선택이다. 원문 순서가 기본이며 실제 Host는 섞기를 선택한다.</summary>
    public bool ShuffleEvenCells { get; init; }
}
/// <summary>실제 큰 세계 하위만 분리하며 선택된 누락을 빈 성공으로 대체하지 않는다.</summary>
public sealed record WorldGeyserHooks
{
    /// <summary>원본 Make Local Geysers 로그를 전달한다.</summary>
    public Action<string>? Log { get; init; }
    /// <summary>같은 실제 로컬 생성 부모를 먼저 실행한다.</summary>
    public Action? Local { get; init; }
    /// <summary>predictableGeysers와 기본1의 실제 조회다.</summary>
    public Func<string, int, int>? ConfigInt { get; init; }
    /// <summary>각 시각 seed 요청의 현재 벽시각이다.</summary>
    public Func<double>? WallSeconds { get; init; }
    /// <summary>현재 Player/숨김/스커미시 정책의 실제 예산이다.</summary>
    public Func<int>? Budget { get; init; }
    /// <summary>현재 밀도 옵션의 실제 getter다.</summary>
    public Func<int>? Density { get; init; }
    /// <summary>현재 간격 옵션의 실제 getter다.</summary>
    public Func<int>? Spacing { get; init; }
    /// <summary>각 호출에서 현재 Guide+68의 실제 결과를 조회한다.</summary>
    public Func<uint>? Demo { get; init; }
    /// <summary>원문 전체 세계 범위다.</summary>
    public Func<FortRandomRectangle>? Whole { get; init; }
    /// <summary>원문 분할 세계 범위다.</summary>
    public Func<int, int, FortRandomRectangle>? Partition { get; init; }
    /// <summary>같은 난수·전체 범위의 실제 AddRandom 장식 배치다.</summary>
    public Action<GameRandom, FortRandomRectangle, int, uint, uint, uint>? Decorate { get; init; }
    /// <summary>같은 실제 로컬 생성기에 수량/난수/범위/허용 인수를 넘긴다.</summary>
    public Action<int, GameRandom, FortRandomRectangle, GeyserPlacementOptions>? Populate { get; init; }
}
/// <summary>cpppj/src/o/RawWorldGeyser.cpp의00486440 전체 세계 생성 부모다.</summary>
public sealed class RawWorldGeyser
{
    /// <summary>원본 세계 배치 로컬 난수 seed다.</summary>
    private const uint PredictableSeed = 0xfed;
    /// <summary>현재 Monument 역할의 최대 요청 수다.</summary>
    private const uint SpecialLimit = 10;
    /// <summary>현재 옵션9의 실제 반복 배율이다.</summary>
    private const int DecorationsPerOption = 50;
    /// <summary>실제 메모리/조회기만 값 복사한 같은 상태다.</summary>
    private readonly WorldGeyserState _state;
    /// <summary>선택된 위치에서만 요구하는 실제 하위 함수다.</summary>
    private readonly WorldGeyserHooks _hooks;
    /// <summary>판본과 물리 폭만 확인하고 현재 전역/큰 하위를 조회하지 않는다.</summary>
    public RawWorldGeyser(OriginalEdition edition, WorldGeyserState state, WorldGeyserHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (edition != OriginalEdition.Patch1078 || state.Options.Length != 87 || state.DecorationTypes.Length != 4 || state.Battle is null) throw new ArgumentException("세계 간헐천 부모의 PATCH87BYTE/역할4DWORD 계약");
        _state = state with { }; _hooks = hooks with { };
    }
    /// <summary>선택된 실제 하위가 없으면 앞선 효과를 보존한 채 거부한다.</summary>
    private static T Need<T>(T? effect) where T : Delegate => effect ?? throw new InvalidOperationException("세계 간헐천 생성의 실제 하위 미연결");
    /// <summary>signed64 절삭의 하위DWORD이며 불확정값은 하위0이다.</summary>
    private static int Truncate(double value) => !double.IsFinite(value) || value < -9223372036854775808.0 || value >= 9223372036854775808.0 ? 0 : unchecked((int)(uint)(long)value);
    /// <summary>원문 밀도 BYTE0~3을-1/0/1/2로 읽고 물리 표 밖은 거부한다.</summary>
    public static int Density(byte selection) => selection < 4 ? selection - 1 : throw new ArgumentOutOfRangeException(nameof(selection), "세계 간헐천 밀도 원문 표 범위");
    /// <summary>로그→로컬→장식→현재 seed/예산→선택된 분할/전체 배치를 실행한다.</summary>
    public void Generate()
    {
        Need(_hooks.Log)("Make Local Geysers\n"); Need(_hooks.Local)(); var random = new GameRandom(PredictableSeed);
        if (_state.Battle() && _state.Options.Span[9] != 0)
        {
            uint[] types = [_state.DecorationTypes.Span[0], _state.DecorationTypes.Span[0], _state.DecorationTypes.Span[0], _state.DecorationTypes.Span[1], _state.DecorationTypes.Span[2], _state.DecorationTypes.Span[3]];
            var decoration = new GameRandom(RawFortFinishOwner.TimeSeed(Need(_hooks.WallSeconds)())); uint special = 0;
            // 배치 효과가 바꾼 현재 옵션9를 다음 반복 상한으로 다시 읽는다.
            for (int index = 0; index < _state.Options.Span[9] * DecorationsPerOption; index++)
            {
                uint type = types[decoration.Next(6)]; if (type == _state.DecorationTypes.Span[3] && unchecked(++special) > SpecialLimit) continue;
                FortRandomRectangle area = Need(_hooks.Whole)(); Need(_hooks.Decorate)(decoration, area, 0, 1, type, 1);
            }
        }
        if (Need(_hooks.ConfigInt)("predictableGeysers", 1) == 0) random.SetState(RawFortFinishOwner.TimeSeed(Need(_hooks.WallSeconds)()));
        int basis = Need(_hooks.Budget)(), density = Need(_hooks.Density)(); double original = basis;
        double densityAddition = density == 1 ? 0.1 : density == 2 ? 0.2 : 0.0; int adjusted = Truncate((densityAddition + 1.0) * original), spacing = Need(_hooks.Spacing)();
        double sizeAddition = spacing == 3 ? -0.2 : spacing == 4 ? -0.1 : spacing == 6 ? 0.1 : 0.0;
        int corner = Truncate(sizeAddition * original + adjusted) / 2 / 4, edge = unchecked(corner + 1), center = edge / 2;
        if (_state.Options.Span[18] == 2)
        {
            int[] order = [1, 2, 3, 4, 5, 6, 7, 8, 9];
            if (_state.ShuffleEvenCells)
            {
                var ordering = new GameRandom(RawFortFinishOwner.TimeSeed(Need(_hooks.WallSeconds)()));
                // NB04는 배치 난수와 독립된 시각 seed로 Fisher-Yates 순서만 섞는다.
                for (int index = order.Length - 1; index > 0; index--) { int selected = (int)ordering.Next((uint)index + 1); (order[index], order[selected]) = (order[selected], order[index]); }
            }
            // 분할을 선택한 뒤 옵션18이 바뀌어도 아홉 요청을 끝낸다.
            foreach (int cell in order)
            {
                bool middle = cell == 5, cornerCell = cell is 1 or 3 or 7 or 9; FortRandomRectangle area = Need(_hooks.Partition)(cell, 3);
                Need(_hooks.Populate)(middle ? center : cornerCell ? corner : edge, random, area, new(1, middle ? 0u : 1u, 1));
            }
        }
        if (_state.Options.Span[18] != 1) return;
        _ = Need(_hooks.Density)(); int quantity;
        if (Need(_hooks.Density)() == -1) quantity = Need(_hooks.Budget)() / 2;
        else if (Need(_hooks.Density)() == 0) quantity = Need(_hooks.Budget)();
        else if (Need(_hooks.Density)() == 1) quantity = unchecked(Need(_hooks.Budget)() / 2 * 3);
        else if (Need(_hooks.Density)() == 2) quantity = unchecked(Need(_hooks.Budget)() << 1);
        else quantity = Need(_hooks.Budget)();
        int half = quantity / 2; FortRandomRectangle rectangle = Need(_hooks.Whole)(); uint allowVoid = Need(_hooks.Demo)(), allowLand = Need(_hooks.Demo)() == 0 ? 1u : 0u;
        Need(_hooks.Populate)(half, random, rectangle, new(1, allowLand, allowVoid));
        rectangle = Need(_hooks.Whole)(); int remaining = unchecked(Need(_hooks.Budget)() - half); Need(_hooks.Populate)(remaining, random, rectangle, new(1, 0, 1));
    }
}
