// cpppj/src/o/RawFactoryInput.cpp의 Factory 가상 입력(연구·업그레이드)이다.
namespace Netstorm.Core.Original;

/// <summary>입력 판정이 읽는 현재 모드·로컬 소유자다.</summary>
/// <remarks>2026-12-19 2.301에서 추가했다. 근거: cpppj RawFactoryInput.h의 FactoryInputState다.</remarks>
public sealed class FactoryInputState
{
    /// <summary>편집 모드 여부를 읽는다. 0이 아니면 자금 부족 분기를 생략한다.</summary>
    public required Func<uint> Editor { get; init; }

    /// <summary>현재 로컬 소유자를 읽는다.</summary>
    public required Func<uint> LocalOwner { get; init; }
}

/// <summary>입력이 선택한 하위만 요구하는 실제 효과다.</summary>
/// <remarks>2026-12-19 2.301에서 추가했다.</remarks>
public sealed class FactoryInputHooks
{
    /// <summary>TYPE의 비용 단위를 읽는다.</summary>
    public Func<byte, int>? Cost { get; init; }

    /// <summary>소유자의 현재 SP다.</summary>
    public Func<uint, float>? Money { get; init; }

    /// <summary>이미 업그레이드 중인지 확인한다.</summary>
    public Func<int, bool>? Upgrading { get; init; }

    /// <summary>업그레이드 요청·예약·송신을 실행한다.</summary>
    public Action<int>? Request { get; init; }

    /// <summary>안내 구역을 연다.</summary>
    public Action<string>? Tell { get; init; }

    /// <summary>연구 입력에 같은 코드·인자를 전달한다.</summary>
    public Func<int, uint, uint, uint>? Research { get; init; }
}

/// <summary>Factory 메뉴 명령을 연구·업그레이드 본체로 나눈다.</summary>
/// <remarks>2026-12-19 2.301에서 추가했다. DN에 이 분배가 없어 "Put Knowledge into Production" 선택이 무시됐다.
/// 편집기 전용 레벨 순환 명령(0x03000063)은 아직 잇지 않았다.</remarks>
public sealed class RawFactoryInput
{
    /// <summary>수정 비트를 뺀 명령 값이다.</summary>
    private const uint CommandMask = 0x03ffffffu;

    /// <summary>업그레이드 명령이다.</summary>
    public const uint UpgradeCommand = 0x03000032u;

    /// <summary>연구 명령이다.</summary>
    public const uint ResearchCommand = 0x03000080u;

    /// <summary>TYPE를 읽는 실제 풀이다.</summary>
    private readonly RawSidPool _pool;

    /// <summary>하위 효과 뒤 다시 읽는 현재 상태다.</summary>
    private readonly FactoryInputState _state;

    /// <summary>실제 효과다.</summary>
    private readonly FactoryInputHooks _hooks;

    /// <summary>같은 월드의 풀·상태·효과를 빌린다.</summary>
    /// <param name="pool">실제 풀이다.</param>
    /// <param name="state">현재 상태다.</param>
    /// <param name="hooks">실제 효과다.</param>
    public RawFactoryInput(RawSidPool pool, FactoryInputState state, FactoryInputHooks hooks)
    {
        _pool = pool ?? throw new ArgumentNullException(nameof(pool));
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _hooks = hooks ?? throw new ArgumentNullException(nameof(hooks));
    }

    /// <summary>업그레이드·연구 명령을 원문 순서로 실행한다. 처리한 명령이면 true다.</summary>
    /// <param name="parent">Factory 번호다.</param>
    /// <param name="code">수정 비트를 포함한 입력 코드다.</param>
    /// <param name="packedArgument">상위 WORD가 선택 TYPE인 원문 인자다.</param>
    public bool Input(int parent, uint code, uint packedArgument)
    {
        uint command = code & CommandMask;
        if (command == UpgradeCommand)
        {
            float cost = Need(_hooks.Cost)(_pool.Slot(parent)[10]);
            float money = Need(_hooks.Money)(_state.LocalOwner());
            // 비교할 수 없는 값(NaN)도 자금 부족으로 처리한다.
            if (_state.Editor() == 0 && !(cost <= money)) { Need(_hooks.Tell)("upgradeNoBucks"); return true; }
            if (Need(_hooks.Upgrading)(parent)) { Need(_hooks.Tell)("alreadyUpgrading"); return true; }
            Need(_hooks.Request)(parent);
            return true;
        }
        if (command == ResearchCommand)
        {
            _ = Need(_hooks.Research)(parent, code, packedArgument);
            return true;
        }
        return false;
    }

    /// <summary>선택된 하위의 연결을 확인한다.</summary>
    private static T Need<T>(T? hook) where T : class => hook ?? throw new InvalidOperationException("Factory 실제 입력 하위 미연결");
}
