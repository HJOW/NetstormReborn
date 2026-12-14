using System.Buffers.Binary;
using Netstorm.Core.Original;

namespace Netstorm.Core.Simulation; // 원본 Early Missions 3~6의 현재 단계 조건을 함께 판정한다.

// 튜토리얼 3~6이 빌리는 현재 옵션·타입·명령이다.
public sealed class TutorialLaterState
{
    /// <summary>실제 전투 옵션 바이트 표다. 3~6은 BYTE2만 쓴다.</summary>
    public required Memory<byte> BattleOptions { get; init; }
    /// <summary>실제 로컬 Player 번호다.</summary>
    public required Func<uint> LocalOwner { get; init; }
    /// <summary>인자의 원본 전역 주소에서 현재 TYPE 번호를 읽는다.</summary>
    public required Func<uint, uint> Type { get; init; }
    /// <summary>실제 사거리 표시 사건 토큰이다.</summary>
    public required Func<uint> RangeCommand { get; init; }
    /// <summary>실제 배치 완료 사건 토큰이다.</summary>
    public required Func<uint> PlacedCommand { get; init; }
    /// <summary>실제 내용물 통지 사건 토큰이다.</summary>
    public required Func<uint> ContainedCommand { get; init; }
    /// <summary>실제 기술 이전 사건 토큰이다.</summary>
    public required Func<uint> TechnologyCommand { get; init; }
    /// <summary>실제 포획 사건 토큰이다.</summary>
    public required Func<uint> CaptureCommand { get; init; }
    /// <summary>실제 상승 사건 토큰이다.</summary>
    public required Func<uint> AscendCommand { get; init; }
    /// <summary>실제 세션을 빌릴 때 판정 전 수명을 확인한다. 독립 검사는 생략한다.</summary>
    public Action? RequireCurrent { get; init; }
}

// 튜토리얼 3~6의 생산·선택·지역·Graph·포획·안내 장치다.
public sealed class TutorialLaterHooks
{
    /// <summary>현재 살아 있는 사제 조회다.</summary>
    public required Func<uint, uint> FindPriest { get; init; }
    /// <summary>현재 SID 연결 Graph 번호다.</summary>
    public required Func<uint, uint> GraphFor { get; init; }
    /// <summary>같은 현재 로컬 생산 목록이다.</summary>
    public required Func<uint, bool> ProductionContains { get; init; }
    /// <summary>실제 기술 알림이다.</summary>
    public required Action<uint> IndicateTechnology { get; init; }
    /// <summary>실제 지면 지역 번호다.</summary>
    public required Func<float, float, int> RegionFor { get; init; }
    /// <summary>실제 주변 부류 검색이다.</summary>
    public required Func<float, float, uint, uint> Nearby { get; init; }
    /// <summary>실제 사제 포획 여부다.</summary>
    public required Func<uint, bool> PriestCaptured { get; init; }
    /// <summary>현재 선택 SID이며 중복 조회를 합치지 않는다.</summary>
    public required Func<uint> Selected { get; init; }
    /// <summary>현재 double 게임 시각이다.</summary>
    public required Func<double> GameSeconds { get; init; }
    /// <summary>원본 두 실제 선택 효과다.</summary>
    public required Action ResetSelection { get; init; }
    /// <summary>원본 두 실제 선택 효과다.</summary>
    public required Action ClearSelection { get; init; }
    /// <summary>실제 현재 미션 섹션 표시다.</summary>
    public required Func<string, bool> Tell { get; init; }
    /// <summary>성공 Tell 뒤 실제 팝업 정리다.</summary>
    public required Action CloseTransientGumps { get; init; }
}

/// <summary>10.78 Early Missions 3~6(Capture the Priest·Tactical Combat·Subtle Defense·Raw Power)의 전체 단계 분기다.</summary>
public sealed class TutorialLater
{
    /// <summary>원본 PE에서 읽은 명시 타입 전역 입력이다. 근거: cpppj TutorialLaterTests.cpp의 kTypeGlobals다.</summary>
    public static readonly IReadOnlyDictionary<uint, uint> TypeGlobals = new Dictionary<uint, uint>
    {
        [0x541174u] = 71, [0x541178u] = 72, [0x541184u] = 75, [0x541188u] = 76, [0x54118cu] = 77,
        [0x541190u] = 78, [0x541244u] = 123, [0x541258u] = 128, [0x541264u] = 131, [0x541268u] = 132,
        [0x54126cu] = 133, [0x541288u] = 140, [0x54128cu] = 141, [0x5412ecu] = 165,
    };

    /// <summary>선택 지연의 실제 ROM 5초 double 예약이다.</summary>
    private const double SelectionDelay = 5.0;

    /// <summary>현재 객체를 읽는 유일한 원본 슬롯 저장소다.</summary>
    private readonly RawSidPool _pool;

    /// <summary>같은 현재 TYPE+ec 부류 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;

    /// <summary>실제 9×180BYTE Player+78의 지역 조회다.</summary>
    private readonly byte[] _players;

    /// <summary>postPop과 공유하는 실제 전역/첫 로컬 제작 표다.</summary>
    private readonly TotalMade _made;

    /// <summary>단계/임시 타이머·정지/Advance의 단일 저장소다.</summary>
    private readonly MissionFrameGate _gate;

    /// <summary>Start가 초기화한 실제+c0/+c4 일회성 알림 필드다.</summary>
    private readonly MissionStartState _mission;

    /// <summary>실제 타입·현재 owner·명령의 참조다.</summary>
    private readonly TutorialLaterState _state;

    /// <summary>생산/선택/지역/Graph/포획/안내의 실제 하위다.</summary>
    private readonly TutorialLaterHooks _hooks;

    /// <summary>같은 원본 풀·TYPE·Player/제작 장부와 게이트·시작 상태·외부 장치를 연결한다.</summary>
    public TutorialLater(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, byte[] players, TotalMade made, MissionFrameGate gate, MissionStartState mission, TutorialLaterState state, TutorialLaterHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(made); ArgumentNullException.ThrowIfNull(gate); ArgumentNullException.ThrowIfNull(mission);
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || players.Length != 9 * 180 || state.BattleOptions.Length < 3 ||
            state.LocalOwner is null || state.Type is null || state.RangeCommand is null || state.PlacedCommand is null || state.ContainedCommand is null ||
            state.TechnologyCommand is null || state.CaptureCommand is null || state.AscendCommand is null ||
            hooks.FindPriest is null || hooks.GraphFor is null || hooks.ProductionContains is null || hooks.IndicateTechnology is null ||
            hooks.RegionFor is null || hooks.Nearby is null || hooks.PriestCaptured is null || hooks.Selected is null || hooks.GameSeconds is null ||
            hooks.ResetSelection is null || hooks.ClearSelection is null || hooks.Tell is null || hooks.CloseTransientGumps is null)
            throw new ArgumentException("튜토리얼 3~6의 현재 원본 자료 또는 장치 누락");
        _pool = pool; _types = types; _players = players; _made = made; _gate = gate; _mission = mission; _state = state; _hooks = hooks;
    }

    /// <summary>SID0도 원본 물리 슬롯을 읽을 수 있으나 host 범위 밖 번호는 명시 거부한다.</summary>
    private ReadOnlySpan<byte> Object(uint sid)
    {
        if (sid > 0xffffU || sid >= (uint)_pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "튜토리얼 3~6의 현재 사건 SID 물리 범위");
        return _pool.Slot((int)sid);
    }

    /// <summary>실제 현재 타입 BYTE 뒤 TYPE+ec를 읽는다.</summary>
    private uint Genus(uint sid)
    {
        uint type = Object(sid)[10];
        if (type >= (uint)_types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "튜토리얼 3~6 현재 부류 TYPE 범위");
        return _types[(int)type].Flags2;
    }

    /// <summary>원본의 cmp동일/감긴sub결과부호를 그대로 쓰며 수학적 signed 대소비교로 바꾸지 않는다.</summary>
    private bool GlobalNotAboveLocal(uint typeGlobal)
    {
        uint total = _made.Global(unchecked((int)_state.Type(typeGlobal))), local = _made.Local(unchecked((int)_state.Type(typeGlobal)));
        return total == local || unchecked((int)(total - local)) < 0;
    }

    /// <summary>Advance가 실패해도 두 후속 선택 효과는 원본대로 실행한다.</summary>
    private void ClearSelection() { _hooks.ResetSelection(); _hooks.ClearSelection(); }

    /// <summary>실제 창 생성 결과와 관계없이 원본 일회성 DWORD를 1로 쓴다.</summary>
    private void TellOnce(string name, ref uint seen)
    {
        if (_hooks.Tell(name)) { _hooks.CloseTransientGumps(); _gate.PauseForDialog(); }
        seen = 1;
    }

    /// <summary>각 실제 판정기의 0 반환과 3DWORD 인자를 동일 입력으로 유지한다.</summary>
    /// <param name="tutorial">3~6 미션 번호다.</param>
    /// <param name="first">첫 입력 DWORD다. 명령 비교에서만 modifier를 마스킹한다.</param>
    /// <param name="second">둘째 입력 DWORD다. SID·타입 인자는 그대로 둔다.</param>
    /// <param name="third">셋째 입력 DWORD다. SID·타입 인자는 그대로 둔다.</param>
    public uint Handle(uint tutorial, uint first, uint second, uint third)
    {
        _state.RequireCurrent?.Invoke();
        switch (tutorial)
        {
            case 3: Three(first, second); break;
            case 4: Four(first, second, third); break;
            case 5: Five(first, second, third); break;
            case 6: Six(first); break;
            default: throw new ArgumentOutOfRangeException(nameof(tutorial), "튜토리얼 3~6 밖 번호");
        }
        return 0;
    }

    /// <summary>Capture the Priest의 Graph 연결·배치 지역·내용물 사건은 실제 현재 객체에서 읽는다.</summary>
    private void Three(uint first, uint second)
    {
        uint command = first & 0x03ffffffU;
        switch (_gate.State.Stage)
        {
            case 'A': _state.BattleOptions.Span[2] = 2; if (command == _state.RangeCommand()) _ = _gate.Advance(); break;
            case 'B':
            {
                uint enemy = _hooks.FindPriest(_state.LocalOwner() + 1U), own = _hooks.FindPriest(_state.LocalOwner());
                if (enemy != 0 && own != 0)
                {
                    if (_hooks.GraphFor(own) != _hooks.GraphFor(enemy)) return;
                }
                _ = _gate.Advance(); break;
            }
            case 'C': if (_hooks.ProductionContains(_state.Type(0x541174))) _ = _gate.Advance(); break;
            case 'D':
                _hooks.IndicateTechnology(_state.Type(0x541184));
                if (_hooks.ProductionContains(_state.Type(0x541188)) || _hooks.ProductionContains(_state.Type(0x541184)) || _hooks.ProductionContains(_state.Type(0x54118c))) _ = _gate.Advance();
                break;
            case 'E':
                if (command == _state.PlacedCommand())
                {
                    ReadOnlySpan<byte> raw = Object(second);
                    float x = BinaryPrimitives.ReadSingleLittleEndian(raw.Slice(14, 4)), y = BinaryPrimitives.ReadSingleLittleEndian(raw.Slice(18, 4));
                    int region = _hooks.RegionFor(x, y);
                    if (raw[10] != _state.Type(0x541174)) return;
                    uint owner = _state.LocalOwner();
                    if (owner >= 9) throw new ArgumentOutOfRangeException(nameof(owner), "튜토리얼 3 현재 Player 지역 범위");
                    if (unchecked((uint)region) == BinaryPrimitives.ReadUInt32LittleEndian(_players.AsSpan(checked((int)owner) * 180 + 0x78, 4))) return;
                    if (_hooks.Nearby(x, y, 0x1000000) == 0) _ = _gate.Advance();
                }
                break;
            case 'F':
            {
                uint enemy = _hooks.FindPriest(_state.LocalOwner() + 1U);
                if (enemy == 0 || _hooks.PriestCaptured(enemy)) _ = _gate.Advance(); break;
            }
            case 'G':
                if (command == _state.ContainedCommand() && (Genus(second) & 0x200000) != 0 && Object(second)[0x22] == 0) _ = _gate.Advance();
                break;
            default: break;
        }
    }

    /// <summary>Tactical Combat의 허용표와 현재 전역/로컬 제작 비교는 같은 TotalMade를 사용한다.</summary>
    private void Four(uint first, uint second, uint third)
    {
        uint command = first & 0x03ffffffU;
        switch (_gate.State.Stage)
        {
            case 'A':
                _made.Allow(unchecked((int)_state.Type(0x5412ec)), 0); _state.BattleOptions.Span[2] = 2;
                if (_hooks.ProductionContains(_state.Type(0x541174)) && _hooks.ProductionContains(_state.Type(0x541184))) _ = _gate.Advance();
                break;
            case 'B': if (GlobalNotAboveLocal(0x541258)) _ = _gate.Advance(); break;
            case 'C':
                _hooks.IndicateTechnology(_state.Type(0x541258));
                if (_hooks.ProductionContains(_state.Type(0x541258))) _ = _gate.Advance();
                break;
            case 'D': if (GlobalNotAboveLocal(0x541174)) _ = _gate.Advance(); break;
            case 'E':
                if (command == _state.ContainedCommand() && (Genus(second) & 0x200000) != 0 && Object(second)[0x22] == 0 && Object(third)[10] == _state.Type(0x54126c)) _ = _gate.Advance();
                break;
            case 'F':
                _made.Allow(unchecked((int)_state.Type(0x5412ec)), 1);
                if (unchecked((int)_made.Local(unchecked((int)_state.Type(0x5412ec)))) > 0) _ = _gate.Advance();
                break;
            case 'G': if (command == _state.CaptureCommand()) _ = _gate.Advance(); break;
            case 'H': if (command == _state.AscendCommand()) _ = _gate.Advance(); break;
            default: break;
        }
    }

    /// <summary>Subtle Defense의 두 일회성 경고는 switch 전에 각각 현재 단계/생산을 다시 읽는다.</summary>
    private void Five(uint first, uint second, uint third)
    {
        uint command = first & 0x03ffffffU;
        if (unchecked((int)_made.Global(unchecked((int)_state.Type(0x541244)))) < 1 && _mission.FieldC0 == 0)
        {
            uint seen = _mission.FieldC0; TellOnce("VortexDestroyed", ref seen); _mission.FieldC0 = seen;
        }
        if (_gate.State.Stage > 'B' && (!_hooks.ProductionContains(_state.Type(0x541174)) || !_hooks.ProductionContains(_state.Type(0x541258)) || !_hooks.ProductionContains(_state.Type(0x541190)) || !_hooks.ProductionContains(_state.Type(0x541184))) && _mission.FieldC4 == 0)
        {
            uint seen = _mission.FieldC4; TellOnce("FactoryDestroyed", ref seen); _mission.FieldC4 = seen;
        }
        MissionFrameGateState gate = _gate.State;
        switch (gate.Stage)
        {
            case 'A':
                _state.BattleOptions.Span[2] = 2;
                if (command == _state.TechnologyCommand() && second == _state.Type(0x541268) && third == _state.Type(0x541190)) _ = _gate.Advance();
                break;
            case 'B':
                if (_hooks.ProductionContains(_state.Type(0x541174)) && _hooks.ProductionContains(_state.Type(0x541258)) && _hooks.ProductionContains(_state.Type(0x541190)) && _hooks.ProductionContains(_state.Type(0x541184))) _ = _gate.Advance();
                break;
            case 'C':
                if (gate.TimerSeconds == 0.0)
                {
                    uint selectedType = 0;
                    if (_hooks.Selected() != 0) selectedType = Object(_hooks.Selected())[10];
                    if (selectedType == _state.Type(0x541178) || (GlobalNotAboveLocal(0x541264) && GlobalNotAboveLocal(0x541178))) gate.TimerSeconds = _hooks.GameSeconds() + SelectionDelay;
                }
                else if (gate.TimerSeconds <= _hooks.GameSeconds()) { _ = _gate.Advance(); ClearSelection(); }
                break;
            case 'D': if (GlobalNotAboveLocal(0x541264) && GlobalNotAboveLocal(0x541178)) _ = _gate.Advance(); break;
            case 'E': if (command == _state.ContainedCommand() && (Genus(second) & 0x100) != 0) _ = _gate.Advance(); break;
            case 'F': if (command == _state.AscendCommand()) _ = _gate.Advance(); break;
            default: break;
        }
    }

    /// <summary>Raw Power의 현재 전역 제작수와 실제 기술 알림/생산/사건만으로 단계를 예약한다.</summary>
    private void Six(uint first)
    {
        switch (_gate.State.Stage)
        {
            case 'A':
                _state.BattleOptions.Span[2] = 2;
                if (unchecked((int)_made.Global(unchecked((int)_state.Type(0x54128c)))) > 0 && unchecked((int)_made.Global(unchecked((int)_state.Type(0x541184)))) > 0) _ = _gate.Advance();
                break;
            case 'B': if ((first & 0x03ffffffU) == _state.RangeCommand()) _ = _gate.Advance(); break;
            case 'C':
                _hooks.IndicateTechnology(_state.Type(0x541288));
                if (_hooks.ProductionContains(_state.Type(0x541288))) _ = _gate.Advance();
                break;
            case 'D': if (unchecked((int)_made.Global(unchecked((int)_state.Type(0x541288)))) > 0) _ = _gate.Advance(); break;
            case 'E':
                if (_made.Global(unchecked((int)_state.Type(0x541174))) == 0 && _made.Global(unchecked((int)_state.Type(0x541178))) == 0 && _made.Global(unchecked((int)_state.Type(0x541264))) == 0) _ = _gate.Advance();
                break;
            default: break;
        }
    }
}
