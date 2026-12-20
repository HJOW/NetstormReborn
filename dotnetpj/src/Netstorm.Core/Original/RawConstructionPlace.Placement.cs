using System.Buffers.Binary;

// 건설 조각의 typed 선검사와 실제 lazy SID 소비·진단 후 계속 경로를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>건설 배치의 현재 역할·Canon·다리 수명을 빌리는 상태다.</summary>
public sealed partial class ConstructionPlaceState
{
    /// <summary>독립 입력의 서버 역할이며 조각별 Take 여부를 정한다.</summary>
    public bool Server { get; set; } = true;
    /// <summary>배치 비용 판정을 생략하는 독립 전역이다.</summary>
    public bool ChargeBlocked { get; set; }
    /// <summary>독립 입력의 받침 TYPE 번호다.</summary>
    public uint NoIslandType { get; set; } = 157;
    /// <summary>독립 입력의 다리 TYPE 번호다.</summary>
    public uint BridgeType { get; set; } = 82;
    /// <summary>금 간 조각과 끝 칸의 초기 수명에 사용하는 값이다.</summary>
    public int BridgeLife { get; set; } = 5;
    /// <summary>typed 경로가 직접 읽는 여덟 패턴 역할이다.</summary>
    public uint[] PatternTypes { get; } = [107, 82, 94, 157, 131, 129, 140, 142];
    /// <summary>비용 판정의 로컬 Player 생략 뒤에만 조회하는 현재 차단 전역이다.</summary>
    public Func<bool>? ChargeBlockedRead { get; set; }
    /// <summary>각 조각의 현재 서버 역할을 조회한다.</summary>
    public Func<bool>? SharedServer { get; set; }
    /// <summary>같은 장기 받침 TYPE owner다.</summary>
    public UIntBox? SharedNoIslandType { get; set; }
    /// <summary>같은 장기 다리 TYPE owner다.</summary>
    public UIntBox? SharedBridgeType { get; set; }
    /// <summary>상자가 아닌 현재 다리 역할을 각 소비 위치에서 읽는다.</summary>
    public Func<uint>? SharedBridgeTypeRead { get; set; }
    /// <summary>같은 장기 다리 수명 owner다.</summary>
    public IntBox? SharedBridgeLife { get; set; }
    /// <summary>실제 배치의 진단 복귀 뒤 현재 패턴 역할을 선택한다.</summary>
    public Func<ReadOnlyMemory<uint>>? PatternTypesRead { get; set; }
    /// <summary>같은 Client의 현재 checking/Canon 진단 장치다.</summary>
    public CanonDecoderDiagnostics? DecoderDiagnostics { get; set; }
    /// <summary>현재 서버 역할 또는 독립 입력을 읽는다.</summary>
    public bool CurrentServer() => SharedServer?.Invoke() ?? Server;
    /// <summary>현재 받침 TYPE를 읽는다.</summary>
    public uint CurrentNoIslandType() => SharedNoIslandType?.Value ?? NoIslandType;
    /// <summary>현재 다리 TYPE를 읽는다.</summary>
    public uint CurrentBridgeType() => SharedBridgeTypeRead?.Invoke() ?? SharedBridgeType?.Value ?? BridgeType;
    /// <summary>현재 다리 수명을 읽는다.</summary>
    public int CurrentBridgeLife() => SharedBridgeLife?.Value ?? BridgeLife;
    /// <summary>실제 decoder 생성 위치에서 현재 여덟 역할을 읽는다.</summary>
    public ReadOnlyMemory<uint> CurrentPatternTypes() => PatternTypesRead?.Invoke() ?? PatternTypes;
}

/// <summary>원문 배치 인자를 값으로 고정하고 SID 메모리는 같은 순서로 빌린다.</summary>
/// <param name="Type">배치 TYPE 번호다.</param>
/// <param name="X">첫 칸 X 좌표다.</param>
/// <param name="Y">첫 칸 Y 좌표다.</param>
/// <param name="Argument">Canon 패턴/프레임 및 조각 단어 인자다.</param>
/// <param name="Direction">Canon 회전 인자다.</param>
/// <param name="Player">전체 DWORD 소유자 번호다.</param>
/// <param name="Sids">typed 배치가 소비하는 조각 순서의 WORD다.</param>
/// <param name="Abstract">하위 비트가 abstract가 되고 비영이면 HP0/Pop2다.</param>
/// <param name="Quality">다리 품질이며1은 금 간 조각,3은 단단한 조각이다.</param>
public readonly record struct ConstructionPlaceRequest(uint Type, float X, float Y, uint Argument, uint Direction, uint Player, ReadOnlyMemory<ushort> Sids, uint Abstract, uint Quality);

/// <summary>실제 수신·소유권·공간 등록과 원문 진단의 장치다.</summary>
public sealed partial record ConstructionPlaceHooks
{
    /// <summary>클라이언트가 받은 SID를 현재 TYPE로 수신하고 실제 번호를 돌려준다.</summary>
    public Func<uint, int, int>? Take { get; init; }
    /// <summary>다리 단어 또는 품질 변경을 실제 표면에 알린다.</summary>
    public Action<int>? NotifySurface { get; init; }
    /// <summary>현재 조각의 실제 소유자를 지정한다.</summary>
    public Action<int, uint>? SetOwner { get; init; }
    /// <summary>실제 가상 Pop에 조각 좌표·플래그를 넘긴다.</summary>
    public Action<int, float, float, uint>? Pop { get; init; }
    /// <summary>실제 원문 진단이며 정상 복귀하면 현재 메모리로 계속한다.</summary>
    public Action<string, string, uint>? Assertion { get; init; }
}

/// <summary>원문 건설 배치의 조각별 쓰기와 실제 wire 경계를 복원한다.</summary>
public sealed partial class RawConstructionPlace
{
    /// <summary>전체 배치 생성자에서 빌리는 현재 프레임 메타다.</summary>
    private readonly IReadOnlyList<PriestPlainCanonType>? _frames;
    /// <summary>같은 실제 풀의 HP/최대HP 모듈이다.</summary>
    private readonly RawSquidReward? _reward;

    /// <summary>전체 배치의 같은 풀/필수 효과를 검사한다. 최소 환불 생성자는 기존 소비자에 유지한다.</summary>
    public RawConstructionPlace(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<PriestPlainCanonType> frames, ConstructionPlaceState state, RawSquidReward reward, ConstructionPlaceHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(reward); ArgumentNullException.ThrowIfNull(hooks);
        if (!ReferenceEquals(pool, reward.Pool) || hooks.Take is null || hooks.NotifySurface is null || hooks.SetOwner is null || hooks.Pop is null || hooks.SendMoney is null ||
            (pool.Edition == OriginalEdition.Patch1078 && (hooks.StoredSp is null || hooks.AddLocalSp is null || hooks.AddPlayerSp is null || hooks.Format is null || hooks.TellOthers is null || hooks.TellPlayer is null || hooks.Tell is null || hooks.SendReject is null))) throw new ArgumentException("건설 배치 풀/필수 효과 연결 오류");
        Pool = pool; _types = types; _frames = frames; _state = state; _reward = reward; _hooks = hooks with { };
    }

    /// <summary>typed/재정 진입의 TYPE·선택적 프레임·하위 BYTE 물리 범위를 확인한다.</summary>
    private OriginalTypeRecord ConstructionType(uint type)
    {
        if (type >= _types.Count || (_frames is not null && type >= _frames.Count) || type > byte.MaxValue) throw new ArgumentOutOfRangeException(nameof(type), "건설 배치 TYPE 범위");
        return _types[(int)type];
    }

    /// <summary>최소 환불 생성자로 배치를 시도하면 실제 HP/프레임 장치 누락을 명시한다.</summary>
    private void RequirePlacement()
    {
        if (_frames is null || _reward is null) throw new InvalidOperationException("건설 조각 배치의 실제 프레임/HP 장치 미연결");
    }

    /// <summary>현재 선택한 메타와 역할로 한 번만 순회할 decoder를 만든다.</summary>
    private CanonDecoder PlacementDecoder(ConstructionPlaceRequest request, PriestPlainCanonType meta, ReadOnlySpan<uint> patterns) => CanonTypeDecoder.DecodeCanonType(meta.Frames, meta.DefaultFrame, patterns, new(request.Type, unchecked((int)request.Argument), unchecked((int)request.Direction), request.X, request.Y, false), Pool.Edition, _state.DecoderDiagnostics);

    /// <summary>조각 개수를 사전 대조한 뒤 비용→abstract/HP/프레임/단어→소유자/Pop 순서로 놓는다.</summary>
    public void Place(ConstructionPlaceRequest request)
    {
        _state.LifetimeCheck?.Invoke();
        RequirePlacement(); ConstructionType(request.Type);
        if (request.Player == 9) throw new InvalidOperationException("건설 배치 Player가 서버 번호다(playerId != GAME_SERVER_ID)");
        PriestPlainCanonType meta = _frames![(int)request.Type]; CanonDecoder decoder = PlacementDecoder(request, meta, _state.PatternTypes); int pieces = 0;
        // 효과 전에 사본으로만 조각 수를 세고 실제 순회 위치는 유지한다.
        for (CanonDecoder probe = decoder.Copy(); probe.Valid(); probe.Advance()) pieces++;
        if (pieces != request.Sids.Length) throw new ArgumentException("건설 배치 SID 개수 불일치(i == sidCount)", nameof(request));
        bool patch = Pool.Edition == OriginalEdition.Patch1078;
        if (patch) ChargeForPlacement(request);
        int index = 0; IReadOnlyList<RiftFrameCode> codes = meta.Frames.Codes;
        // 각 조각의 현재 서버 역할과 실제 객체 TYPE를 원문 위치에서 읽는다.
        for (; decoder.Valid(); decoder.Advance())
        {
            int sid = request.Sids.Span[index++];
            if (!_state.CurrentServer() && (sid < 5 || sid >= Pool.ServerFirstValue)) sid = _hooks.Take!(request.Type, sid);
            Span<byte> raw = Pool.AllocatedBytes(sid);
            if ((raw[11] & 4) == 0) throw new InvalidOperationException("건설 배치 조각이 void가 아니다(isVoid)");
            int extra = patch ? 40 : 35; raw[extra] = (byte)((uint)(raw[extra] & 0xfe) | (request.Abstract & 1));
            if (_reward!.HasHitPoints(sid)) PutPlacement(raw, 26, request.Abstract != 0 ? 0u : unchecked((uint)_reward.MaxHitPoints(sid)), patch ? 4 : 2);
            int frame = decoder.Frame(); PutPlacement(raw, patch ? 36 : 34, unchecked((uint)frame), patch ? 4 : 1);
            float x = decoder.X(), y = decoder.Y();
            bool origin = request.Type == _state.NoIslandType && (patch ? x == request.X && y == request.Y : !(x < request.X) && !(x > request.X) && !(y < request.Y) && !(y > request.Y));
            SetPlacementWord(sid, origin ? (ushort)0x5d4 : unchecked((ushort)request.Argument));
            if (request.Type == _state.BridgeType)
            {
                if (frame < 0 || frame >= codes.Count) throw new ArgumentOutOfRangeException(nameof(frame), "다리 조각 프레임 범위");
                uint qualityFlags = 0; int life = 0;
                if (request.Quality == 1) { qualityFlags = 0x20; life = unchecked(_state.BridgeLife - 1); }
                else if (request.Quality == 3) qualityFlags = 0x40;
                RiftFrameCode code = codes[frame]; if (unchecked((sbyte)code.Side) > 'K') life = unchecked(_state.BridgeLife - 1);
                int signedFlags = unchecked((sbyte)code.Flags); int quality = meta.Frames.FindFlags(code.Side, code.Variant, signedFlags | unchecked((int)qualityFlags));
                if (quality < 0) throw new InvalidOperationException("다리 품질 프레임 누락(Rifttype.cpp)");
                PutPlacement(raw, patch ? 36 : 34, unchecked((uint)quality), patch ? 4 : 1); MixPlacementLife(raw, life); _hooks.NotifySurface!(sid);
            }
            _hooks.SetOwner!(sid, request.Player); _hooks.Pop!(sid, x, y, request.Abstract != 0 ? 2u : 0x41u);
        }
    }

    /// <summary>typed 비용 경로의 독립 local 선택과 차단 단락·비용 사본을 보존한다.</summary>
    private void ChargeForPlacement(ConstructionPlaceRequest request)
    {
        int player = unchecked((int)request.Player);
        if (request.Player == _state.CurrentLocalPlayer() || (_state.ChargeBlockedRead?.Invoke() ?? _state.ChargeBlocked) || player <= 0 || player >= 9) return;
        float cost = _types[(int)request.Type].Cost;
        if (cost == 0f || request.Type == _state.CurrentNuggetType()) return;
        if (!(Money(request.Player) >= cost)) ChargeShortfall(request.Type, request.Player, request.X, request.Y, request.Argument, request.Direction);
        else AddMoney(request.Player, -cost);
    }

    /// <summary>선언 개수와 별개로 실제 decoder 칸의 현재 SID를 늦게 읽고 후행 진단까지 수행한다.</summary>
    public void ActualPlace(ConstructionPlaceRequest request, uint declaredCount, Func<uint, ushort> sidReader)
    {
        _state.LifetimeCheck?.Invoke();
        RequirePatch(); RequirePlacement(); ArgumentNullException.ThrowIfNull(sidReader);
        if (request.Type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(request), "실제 건설 TYPE 물리 범위");
        OriginalTypeRecord selectedType = _types[(int)request.Type];
        if (request.Player == 9) AssertPlacement("playerId != GAME_SERVER_ID", @"\Ns\O\Construction.cpp", 0x273);
        if (request.Type >= _frames!.Count) throw new ArgumentOutOfRangeException(nameof(request), "실제 건설 frame TYPE 물리 범위");
        PriestPlainCanonType meta = _frames[(int)request.Type]; CanonDecoder decoder = PlacementDecoder(request, meta, _state.CurrentPatternTypes().Span);
        int player = unchecked((int)request.Player);
        if (request.Player != _state.CurrentLocalPlayer() && !(_state.ChargeBlockedRead?.Invoke() ?? _state.ChargeBlocked) && player > 0 && player < 9 && selectedType.Cost != 0f && request.Type != _state.CurrentNuggetType())
        {
            float money = Money(request.Player);
            if (!(money >= selectedType.Cost)) ChargeShortfall(request.Type, request.Player, request.X, request.Y, request.Argument, request.Direction);
            else AddMoney(request.Player, -selectedType.Cost);
        }
        uint index = 0;
        // 비용과 앞 조각의 효과 뒤에 다음 SID를 읽으며 끝난 뒤에만 선언 개수를 대조한다.
        for (; decoder.Valid(); decoder.Advance())
        {
            int sid = sidReader(index++);
            if (!_state.CurrentServer() && (sid < 5 || sid >= Pool.ServerFirstValue)) sid = _hooks.Take!(request.Type, sid);
            Span<byte> raw = Pool.RawSlot(sid);
            if ((raw[11] & 4) == 0) { AssertPlacement("isVoid()", @"c:\ns\o\squid.h", 0x282); raw = Pool.RawSlot(sid); }
            raw[40] = (byte)((uint)(raw[40] & 0xfe) | (request.Abstract & 1));
            if (_reward!.HasHitPoints(sid)) PutPlacement(Pool.RawSlot(sid), 26, request.Abstract != 0 ? 0u : unchecked((uint)_reward.MaxHitPoints(sid)), 4);
            int frame = decoder.Frame(); PutPlacement(Pool.RawSlot(sid), 36, unchecked((uint)frame), 4);
            float x = decoder.X(), y = decoder.Y(); bool origin = request.Type == _state.CurrentNoIslandType() && x == request.X && y == request.Y;
            PutPlacement(Pool.RawSlot(sid), 12, origin ? 0x5d4u : unchecked((ushort)request.Argument), 2);
            if (Pool.RawSlot(sid)[10] == _state.CurrentBridgeType()) _hooks.NotifySurface!(sid);
            if (request.Type == _state.CurrentBridgeType())
            {
                uint qualityFlags = 0; int life = 0;
                if (request.Quality == 1) { qualityFlags = 0x20; life = unchecked((sbyte)(_state.CurrentBridgeLife() - 1)); }
                else if (request.Quality == 3) qualityFlags = 0x40;
                uint bridge = _state.CurrentBridgeType();
                if (bridge >= _frames.Count) throw new ArgumentOutOfRangeException(nameof(bridge), "실제 건설 품질의 현재 다리 TYPE 물리 범위");
                RiftTypeFrames bridgeFrames = _frames[(int)bridge].Frames; IReadOnlyList<RiftFrameCode> codes = bridgeFrames.Codes;
                if (frame < 0 || frame >= codes.Count) throw new ArgumentOutOfRangeException(nameof(frame), "실제 건설 품질의 코드 물리 범위");
                RiftFrameCode code = codes[frame]; if (unchecked((sbyte)code.Side) > 'K') life = unchecked((sbyte)(_state.CurrentBridgeLife() - 1));
                int signedFlags = unchecked((sbyte)code.Flags); int quality = bridgeFrames.FindFlags(code.Side, code.Variant, signedFlags | unchecked((int)qualityFlags));
                if (quality < 0) AssertPlacement("0", @"\Ns\O\Rifttype.cpp", 0x16a);
                raw = Pool.RawSlot(sid); PutPlacement(raw, 36, unchecked((uint)quality), 4); MixPlacementLife(raw, life); _hooks.NotifySurface!(sid);
            }
            _hooks.SetOwner!(sid, request.Player); _hooks.Pop!(sid, x, y, request.Abstract != 0 ? 2u : 0x41u);
        }
        if (index != declaredCount) AssertPlacement("i == sidCount", @"\Ns\O\Construction.cpp", 0x2f2);
    }

    /// <summary>typed 단어 쓰기 뒤 실제 조각 TYPE와 현재 다리 번호가 같으면 표면을 갱신한다.</summary>
    private void SetPlacementWord(int sid, ushort word)
    {
        Span<byte> raw = Pool.AllocatedBytes(sid); PutPlacement(raw, 12, word, 2);
        if (raw[10] == _state.CurrentBridgeType()) _hooks.NotifySurface!(sid);
    }
    /// <summary>현재 단어의 수명 비트3~6만 교체한다.</summary>
    private static void MixPlacementLife(Span<byte> raw, int life)
    {
        ushort word = BinaryPrimitives.ReadUInt16LittleEndian(raw[12..]); ushort mixed = unchecked((ushort)(word ^ ((unchecked((ushort)(life << 3)) ^ word) & 0x78)));
        BinaryPrimitives.WriteUInt16LittleEndian(raw[12..], mixed);
    }
    /// <summary>비정렬 원문 필드를 실제 폭의 하위 BYTE부터 쓴다.</summary>
    private static void PutPlacement(Span<byte> raw, int offset, uint value, int width)
    {
        // 원문 PATCH DWORD/CD WORD·BYTE 폭을 같은 순서로 보존한다.
        for (int index = 0; index < width; index++) raw[offset + index] = unchecked((byte)(value >> (8 * index)));
    }
    /// <summary>실제 진단이 정상 복귀하면 호출자가 같은 현재 메모리로 계속할 수 있게 한다.</summary>
    private void AssertPlacement(string expression, string file, uint line) => NeedFinancial(_hooks.Assertion)(expression, file, line);

    /// <summary>같은 실제 공장·소유권·보상/SP만 연결하고 Pop·표면/통지는 호출자가 제공한다.</summary>
    public static ConstructionPlaceHooks MakeHooks(RawSidPool pool, RawSquidFactory factory, SquidOwner owner, RawSquidReward reward, RawSpStore? store, ConstructionPlaceState state, ConstructionPlaceHooks hooks)
    {
        if (!ReferenceEquals(pool, factory.Pool) || !ReferenceEquals(pool, owner.Pool)) throw new ArgumentException("건설 배치의 실제 공장/소유권 풀 불일치");
        return MakeHooks(pool, reward, store!, state, hooks) with { Take = factory.Take, SetOwner = owner.Set };
    }
}
