using System.Buffers.Binary;
using Netstorm.Core.Original;

namespace Netstorm.Core.Simulation; // 실제 Player·사제·동맹을 같은 미션 승패 판정에 연결한다.

/// <summary>독립 입력의 현재 Player 활성 플래그와 신전 번호다.</summary>
public sealed class MissionOutcomePlayer
{
    /// <summary>현재 Player의 활성 비트 BYTE다.</summary>
    public byte Flags { get; set; }
    /// <summary>현재 Player의 신전 SID DWORD다.</summary>
    public uint Temple { get; set; }
}

/// <summary>한 Player의 원본 미션 사건 잠금 다섯 개다.</summary>
public sealed class MissionPlayerOutcomeLatches
{
    /// <summary>신전 파괴 사건의 잠금이다.</summary>
    public UIntBox TempleDead { get; } = new();
    /// <summary>신전 체력 절반 사건의 잠금이다.</summary>
    public UIntBox TempleHalfDead { get; } = new();
    /// <summary>사제 사망 사건의 잠금이다.</summary>
    public UIntBox PriestDead { get; } = new();
    /// <summary>사제 포획 사건의 잠금이다.</summary>
    public UIntBox PriestCaptured { get; } = new();
    /// <summary>사제 구출 사건의 잠금이다.</summary>
    public UIntBox PriestSaved { get; } = new();
}

/// <summary>현재 미션 사건 잠금과 독립 판정의 원본 입력이다.</summary>
public sealed class MissionOutcomeState
{
    /// <summary>중립 0을 포함한 현재 Player 9명이다.</summary>
    public MissionOutcomePlayer[] Players { get; } = Enumerable.Range(0, 9).Select(_ => new MissionOutcomePlayer()).ToArray();
    /// <summary>방향별 원본 동맹 DWORD 9×9개다.</summary>
    public uint[] Allies { get; } = new uint[81];
    /// <summary>중립 0을 포함한 Player별 사건 잠금이다.</summary>
    public MissionPlayerOutcomeLatches[] Latches { get; } = Enumerable.Range(0, 9).Select(_ => new MissionPlayerOutcomeLatches()).ToArray();
    /// <summary>아군 전체 사망 사건 잠금이다.</summary>
    public UIntBox GoodTeamDead { get; } = new();
    /// <summary>적군 전체 사망 사건 잠금이다.</summary>
    public UIntBox BadTeamDead { get; } = new();
    /// <summary>현재 로컬 사제 사망 사건 잠금이다.</summary>
    public UIntBox Failed { get; } = new();
    /// <summary>독립 입력의 현재 로컬 Player 번호다.</summary>
    public uint LocalPlayer { get; set; } = 1;
    /// <summary>독립 입력의 현재 데모 여부다.</summary>
    public uint Demo { get; set; }
    /// <summary>독립 입력의 현재 Tell 차단 값이다.</summary>
    public uint TellBlocked { get; set; }
}

/// <summary>제품 세션에서 현재 물리를 복사 없이 읽는 입력이다.</summary>
public sealed class MissionOutcomeCurrentInputs
{
    /// <summary>판본별 폭을 가진 Player 9행의 실제 바이트다.</summary>
    public required ReadOnlyMemory<byte> Players { get; init; }
    /// <summary>방향별 원본 동맹 DWORD 81개다.</summary>
    public required ReadOnlyMemory<uint> Allies { get; init; }
    /// <summary>현재 로컬 Player 번호다.</summary>
    public required Func<uint> LocalPlayer { get; init; }
    /// <summary>현재 미션의 데모 값이다.</summary>
    public required Func<uint> Demo { get; init; }
    /// <summary>현재 Tell 차단 값이다.</summary>
    public required Func<uint> TellBlocked { get; init; }
}

/// <summary>미션 승패가 실제 월드와 화면에서 사용하는 효과다.</summary>
public sealed class MissionOutcomeHooks
{
    /// <summary>같은 실제 슬롯의 최대 체력이다.</summary>
    public required Func<uint, int> MaximumHitPoints { get; init; }
    /// <summary>현재 좌표의 지역 소유자다.</summary>
    public required Func<float, float, uint> RegionOwner { get; init; }
    /// <summary>현재 미션 섹션을 실행하고 존재 여부를 반환한다.</summary>
    public required Func<string, bool> Section { get; init; }
    /// <summary>열린 임시 팝업을 정리한다.</summary>
    public required Action CloseTransient { get; init; }
    /// <summary>섹션이 열렸을 때 미션 가상 효과를 실행한다.</summary>
    public required Action OnSection { get; init; }
    /// <summary>패치 원본의 범위 밖 Player 진단이다.</summary>
    public Action<uint>? InvalidPlayerAssert { get; init; }
}

/// <summary>원본 미션의 Player 사건·양방향 동맹과 최종 팀 조건이다.</summary>
public sealed class MissionOutcomeEvaluation
{
    /// <summary>같은 실제 원본 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 미션 사건 잠금과 독립 입력이다.</summary>
    private readonly MissionOutcomeState _state;
    /// <summary>현재 원본 사제 상태다.</summary>
    private readonly PriestPostPopState _priests;
    /// <summary>현재 효과 장치다.</summary>
    private readonly MissionOutcomeHooks _hooks;
    /// <summary>같은 월드의 신전과 사제 위치 조건이다.</summary>
    private readonly MissionOutcomeObjects _objects;
    /// <summary>실제 세션 입력을 연결한 경우의 공유 뷰다.</summary>
    private MissionOutcomeCurrentInputs? _current;

    /// <summary>같은 풀·현재 사제 상태와 미션 잠금을 연결하며 사건은 실행하지 않는다.</summary>
    public MissionOutcomeEvaluation(RawSidPool pool, PriestPostPopState priests, MissionOutcomeState state, MissionOutcomeHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(priests); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (hooks.MaximumHitPoints is null || hooks.RegionOwner is null || hooks.Section is null || hooks.CloseTransient is null || hooks.OnSection is null)
            throw new ArgumentException("미션 승패 실제 효과 누락", nameof(hooks));
        _pool = pool; _priests = priests; _state = state; _hooks = hooks;
        _objects = new(pool, priests, new() { Temple = Temple, MaximumHitPoints = hooks.MaximumHitPoints, LocalPlayer = LocalPlayer, RegionOwner = hooks.RegionOwner });
    }

    /// <summary>같은 판본의 Player·동맹 원문과 현재 전역을 모두 검증한 뒤 연결한다.</summary>
    public void BindCurrentInputs(MissionOutcomeCurrentInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs); int stride = _pool.Edition == OriginalEdition.Patch1078 ? 180 : 172;
        if (inputs.Players.Length != 9 * stride || inputs.Allies.Length != 81 || inputs.LocalPlayer is null || inputs.Demo is null || inputs.TellBlocked is null)
            throw new ArgumentException("미션 승패 현재 Player·동맹 입력 누락", nameof(inputs));
        _current = inputs;
    }

    /// <summary>현재 Player 활성 BYTE를 실제 읽기 시점에 조회한다.</summary>
    private byte Flags(uint player) => _current is { } current ? current.Players.Span[checked((int)player * (_pool.Edition == OriginalEdition.Patch1078 ? 180 : 172) + 0x50)] : _state.Players[player].Flags;
    /// <summary>현재 Player 신전의 원본 DWORD를 읽는다.</summary>
    private uint Temple(uint player)
    {
        if (_current is not { } current) return _state.Players[player].Temple;
        int stride = _pool.Edition == OriginalEdition.Patch1078 ? 180 : 172, offset = _pool.Edition == OriginalEdition.Patch1078 ? 0x7c : 0x74;
        return BinaryPrimitives.ReadUInt32LittleEndian(current.Players.Span.Slice(checked((int)player * stride + offset), 4));
    }
    /// <summary>현재 방향별 동맹 DWORD를 읽는다.</summary>
    private uint Ally(uint from, uint to) => _current is { } current ? current.Allies.Span[checked((int)(from * 9 + to))] : _state.Allies[from * 9 + to];
    /// <summary>현재 로컬 Player 전역을 읽는다.</summary>
    private uint LocalPlayer() => _current?.LocalPlayer() ?? _state.LocalPlayer;
    /// <summary>현재 데모 전역을 읽는다.</summary>
    private uint Demo() => _current?.Demo() ?? _state.Demo;
    /// <summary>현재 Tell 차단 전역을 읽는다.</summary>
    private uint TellBlocked() => _current?.TellBlocked() ?? _state.TellBlocked;
    /// <summary>같은 현재 Player·사제 상태의 조건 장치를 만든다.</summary>
    private MissionOutcomePriestHooks PriestHooks() => new() { PlayerFlags = Flags, OwnerState = player => _priests.GetOwnerState()[player], InvalidPlayerAssert = _hooks.InvalidPlayerAssert };
    /// <summary>현재 번호의 사제 사망 조건이다.</summary>
    public bool PriestDead(uint player) => MissionOutcomePriest.Dead(_pool.Edition, player, PriestHooks());
    /// <summary>현재 번호의 사제 포획 조건이다.</summary>
    public bool PriestCaptured(uint player) => MissionOutcomePriest.Captured(_pool.Edition, player, PriestHooks());
    /// <summary>현재 잠금과 실제 섹션 효과를 한 사건에 적용한다.</summary>
    public bool Event(UIntBox latch, bool condition, string name) => MissionOutcomeEvent.Execute(latch, condition, name, new()
    { Demo = Demo, TellBlocked = TellBlocked, Section = _hooks.Section, CloseTransient = _hooks.CloseTransient, OnSection = _hooks.OnSection });

    /// <summary>Player 1~8의 사건 뒤 현재 양방향 동맹과 양 팀·로컬 실패를 순서대로 판정한다.</summary>
    public void Check()
    {
        uint good = 0, bad = 0;
        // 활성 여부는 각 Player 진입 때 한 번 읽고 각 사건은 현재 원본 상태를 다시 조회한다.
        for (uint player = 1; player <= 8; player++)
        {
            if ((Flags(player) & 0x22) == 0) continue;
            MissionPlayerOutcomeLatches latch = _state.Latches[player]; string prefix = "ai" + player;
            Event(latch.TempleHalfDead, _objects.TempleHalfDead(player), prefix + "TempleHalfDead");
            Event(latch.TempleDead, _objects.TempleDead(player), prefix + "TempleDead");
            Event(latch.PriestDead, PriestDead(player), prefix + "PriestDead");
            Event(latch.PriestCaptured, PriestCaptured(player), prefix + "PriestCaptured");
            Event(latch.PriestSaved, _objects.PriestSaved(player), prefix + "PriestSaved");
            if (!PriestDead(player))
            {
                uint local = LocalPlayer(); if (local > 8) throw new ArgumentOutOfRangeException(nameof(local), "미션 동맹 로컬 번호 범위 오류");
                if (Ally(local, player) != 0 && Ally(player, local) != 0) good++; else bad++;
            }
        }
        Event(_state.GoodTeamDead, good == 0, "GoodTeamDead");
        Event(_state.BadTeamDead, bad == 0, "BadTeamDead");
        Event(_state.Failed, PriestDead(LocalPlayer()), "Failed");
    }
}
