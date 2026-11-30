// 건설 확정의 기준점/Canon·SID 생성과 typed 통지/실제 지역512BYTE의 부분 효과를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>확정의 현재 기준점 생략/기록기와 decoder 역할 owner다.</summary>
public sealed class ConstructionConfirmState
{
    /// <summary>독립 입력의 작업장/그래프 기준점 검사 생략 관문이다.</summary>
    public bool SkipBuilderCheck { get; set; }
    /// <summary>같은0054db14의 현재 전체 DWORD다.</summary>
    public UIntBox? SharedFullDeck { get; set; }
    /// <summary>독립 입력의 기록기 활성 여부 조회 관문이다.</summary>
    public bool RecorderEnabled { get; set; }
    /// <summary>같은0059a7e4의 현재 기록 관문 DWORD다.</summary>
    public UIntBox? SharedRecorderEnabled { get; set; }
    /// <summary>독립 typed 경로가 직접 읽는 여덟 패턴 역할이다.</summary>
    public uint[] PatternTypes { get; } = [107, 82, 94, 157, 131, 129, 140, 142];
    /// <summary>실제 확정이 FindBuilder 복귀 뒤 선택하는 현재 여덟 역할이다.</summary>
    public Func<ReadOnlyMemory<uint>>? PatternTypesRead { get; set; }
    /// <summary>같은 Client의 현재 checking/원문 decoder 진단 장치다.</summary>
    public CanonDecoderDiagnostics? DecoderDiagnostics { get; set; }
    /// <summary>현재 전체 DWORD가 비영이면 기준점 검사를 생략한다.</summary>
    public bool CurrentSkipBuilderCheck() => SharedFullDeck is { } current ? current.Value != 0 : SkipBuilderCheck;
    /// <summary>전송/처리 뒤의 현재 기록 관문을 조회한다.</summary>
    public bool CurrentRecorderEnabled() => SharedRecorderEnabled is { } current ? current.Value != 0 : RecorderEnabled;
    /// <summary>실제 decoder 생성에 필요한 현재 역할만 한 번 선택한다.</summary>
    public ReadOnlySpan<uint> CurrentPatternTypes() => PatternTypesRead is { } read ? read().Span : PatternTypes;
}
/// <summary>원문 계산 밖의 기준점·실제 생성/전송·직접 처리/기록과 진단이다.</summary>
public sealed class ConstructionConfirmHooks
{
    /// <summary>플레이어/타입/좌표로 작업장·그래프 기준점을 찾고 없으면0을 반환한다.</summary>
    public Func<uint, uint, float, float, int>? FindBuilder { get; set; }
    /// <summary>타입/flags0의 실제 서버 SID void 객체를 생성한다.</summary>
    public Func<uint, uint, int>? Create { get; set; }
    /// <summary>typed 확정이 만든 같은 통지를 먼저 방송한다.</summary>
    public Action<ConstructionNotice>? Broadcast { get; set; }
    /// <summary>typed 방송 뒤 서버9/flags0의 같은 통지를 직접 처리한다.</summary>
    public Action<ConstructionNotice>? Handle { get; set; }
    /// <summary>현재 기록기가 활성인지 조회한다.</summary>
    public Func<bool>? RecorderActive { get; set; }
    /// <summary>선택한 첫 SID를 실제 기록기에 넘긴다.</summary>
    public Action<int>? Record { get; set; }
    /// <summary>호출별512BYTE를 실제 가상 송신에 넘기고 같은 현재 바이트로 직접 처리한다.</summary>
    public Action<Memory<byte>>? TransmitAndHandle { get; set; }
    /// <summary>20번째 SID store 이후의 원문 진단이며 정상 복귀하면 순회를 계속한다.</summary>
    public Action<string, string, uint>? Assertion { get; set; }
    /// <summary>외부 재연결과 실행 중 callable을 분리하는 원문 값 복사다.</summary>
    internal ConstructionConfirmHooks Copy() => (ConstructionConfirmHooks)MemberwiseClone();
}
/// <summary>PATCH444590/CD4d0f10의 typed 계약과 실제 지역 wire 계약을 각각 유지한다.</summary>
public sealed class RawConstructionConfirm
{
    /// <summary>TYPE flags1의 기준점이 필요한 타입 비트다.</summary>
    private const uint NeedsBuilder = 0x8000;
    /// <summary>원문 sidCount 진단의 배타적 정상 상한이다.</summary>
    private const int MaxSids = 20;
    /// <summary>같은 실제 슬롯 풀을 상위 결합 검증에 제공한다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>현재 flags1을 읽는 같은 TYPE 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>요청별로 선택하는 같은 프레임 메타 표다.</summary>
    private readonly IReadOnlyList<PriestPlainCanonType> _frames;
    /// <summary>원문 위치에서 현재 관문/역할을 읽는 같은 상태다.</summary>
    private readonly ConstructionConfirmState _state;
    /// <summary>원문 생성자에서 값 복사한 실제 효과 묶음이다.</summary>
    private readonly ConstructionConfirmHooks _hooks;
    /// <summary>공통 필수 장치와 typed 양쪽/실제 wire 중 하나의 전송 계약을 첫 효과 전에 확인한다.</summary>
    public RawConstructionConfirm(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<PriestPlainCanonType> frames, ConstructionConfirmState state, ConstructionConfirmHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (hooks.FindBuilder is null || hooks.Create is null || ((hooks.Broadcast is null || hooks.Handle is null) && hooks.TransmitAndHandle is null) || hooks.RecorderActive is null || hooks.Record is null) throw new ArgumentException("건설 확정 필수 효과 연결 오류", nameof(hooks));
        Pool = pool; _types = types; _frames = frames; _state = state; _hooks = hooks.Copy();
    }
    /// <summary>선택한 프레임 메타/역할로 원문 decoder를 한 번 만든다.</summary>
    private CanonDecoder Decode(ConstructionConfirmRequest request, ReadOnlySpan<uint> patterns)
    {
        PriestPlainCanonType meta = _frames[(int)request.Type]; return CanonTypeDecoder.DecodeCanonType(meta.Frames, meta.DefaultFrame, patterns, new(request.Type, unchecked((int)request.Argument), unchecked((int)request.Direction), request.X, request.Y, false), Pool.Edition, _state.DecoderDiagnostics);
    }
    /// <summary>필요한 TYPE/flags/현재 관문에서만 전체 소유자의 기준점을 조회한다.</summary>
    private bool BuilderAccepted(ConstructionConfirmRequest request) => (_types[(int)request.Type].Flags1 & NeedsBuilder) == 0 || (request.Flags & 1) != 0 || _state.CurrentSkipBuilderCheck() || _hooks.FindBuilder!(request.Player, request.Type, request.X, request.Y) != 0;
    /// <summary>typed 독립 계약은 사전 개수 검사 뒤 생성→방송→직접 처리와 현재 통지의 첫 SID 기록을 수행한다.</summary>
    public bool Confirm(in ConstructionConfirmRequest request)
    {
        if (_hooks.Broadcast is null || _hooks.Handle is null) throw new InvalidOperationException("typed 건설 확정의 통지 효과 미연결");
        if (request.Type >= _types.Count || request.Type >= _frames.Count || request.Type > byte.MaxValue) throw new ArgumentOutOfRangeException(nameof(request), "건설 확정 타입 번호 오류");
        if (!BuilderAccepted(request)) return false; CanonDecoder decoder = Decode(request, _state.PatternTypes); int pieces = 0;
        // 원본 사본만 순회하여 실제 생성용 decoder의 현재 위치를 보존한다.
        for (CanonDecoder probe = decoder.Copy(); probe.Valid(); probe.Advance()) pieces++;
        if (pieces >= MaxSids) throw new ArgumentOutOfRangeException(nameof(request), "건설 확정 조각 수가 통지 상한을 넘는다(sidCount < MAX_SIDS)");
        var notice = new ConstructionNotice();
        // decoder의 각 유효 칸에 서버 SID 하나를 만들고 같은 순서로 보관한다.
        for (; decoder.Valid(); decoder.Advance())
        {
            int sid = unchecked((ushort)_hooks.Create!(request.Type, 0)); if (sid < RawSidPool.FirstOrdinary || sid >= Pool.Capacity) throw new ArgumentException("건설 확정 SID 생성 번호 오류", nameof(request)); notice.Sids.Add((ushort)sid);
        }
        notice.Type = unchecked((byte)request.Type); notice.X = request.X; notice.Y = request.Y; notice.Argument = unchecked((byte)request.Argument); notice.Direction = unchecked((byte)request.Direction); notice.Player = unchecked((byte)request.Player); notice.Flags = unchecked((byte)request.Flags); notice.Quality = unchecked((byte)request.Quality); notice.TimeLow = request.TimeLow; notice.TimeHigh = request.TimeHigh;
        _hooks.Broadcast(notice); _hooks.Handle(notice);
        // 빈 decoder의 원문 미초기화 지역 값은 기존 CPP typed 계약처럼 명시0으로 제한한다.
        if (_state.CurrentRecorderEnabled() && _hooks.RecorderActive!()) _hooks.Record!(notice.Sids.Count == 0 ? 0 : notice.Sids[0]); return true;
    }
    /// <summary>실제 선택된 필드만 쓰며 앞선 Create/store의 부분 효과를 되돌리지 않는다.</summary>
    private static void WriteActualField(Span<byte> packet, long offset, uint value, int width)
    {
        if (offset > packet.Length || width > packet.Length - offset) throw new ArgumentOutOfRangeException(nameof(offset), "실제 건설 writer의 현재 필드 물리 부족");
        // 비정렬 필드의 지정 폭만 낮은 BYTE부터 덮어쓴다.
        for (int index = 0; index < width; index++) packet[(int)offset + index] = unchecked((byte)(value >> (8 * index)));
    }
    /// <summary>실제 wire 경로는 초기화→각 Create/store/후행 진단→방송/같은 wire 처리→지역 첫 SID 기록이다.</summary>
    public bool ActualConfirm(ConstructionConfirmRequest request, ConstructionPacketHeader header)
    {
        if (_hooks.TransmitAndHandle is null || _hooks.Assertion is null) throw new InvalidOperationException("실제 건설 확정의 mutable 통지/진단 미연결");
        if (request.Type >= _types.Count || request.Type >= _frames.Count) throw new ArgumentOutOfRangeException(nameof(request), "실제 건설 확정의 현재 TYPE/프레임 물리 범위");
        if (!BuilderAccepted(request)) return false; byte[] packet = new byte[RawConstructionPacket.TemporarySize]; RawConstructionPacket.Initialize(header, packet); CanonDecoder decoder = Decode(request, _state.CurrentPatternTypes()); int count = 0, first = 0;
        // 실제 경로에는 사전20개 거부를 추가하지 않고 각 store/증가 뒤 진단한다.
        for (; decoder.Valid(); decoder.Advance())
        {
            int sid = unchecked((ushort)_hooks.Create!(request.Type, 0)); if (count == 0) first = sid; WriteActualField(packet, RawConstructionPacket.PayloadStart + (long)count * 2, (uint)sid, 2); count++;
            if (count >= MaxSids) _hooks.Assertion("sidCount < MAX_SIDS", @"\Ns\O\Construction.cpp", 0x32d);
        }
        packet[4] = unchecked((byte)request.Type); WriteActualField(packet, 5, BitConverter.SingleToUInt32Bits(request.X), 4); WriteActualField(packet, 9, BitConverter.SingleToUInt32Bits(request.Y), 4); packet[14] = unchecked((byte)request.Direction); packet[13] = unchecked((byte)request.Argument); packet[15] = unchecked((byte)request.Player);
        WriteActualField(packet, 18, request.TimeLow, 4); packet[26] = unchecked((byte)count); WriteActualField(packet, 22, request.TimeHigh, 4); packet[16] = unchecked((byte)request.Flags); packet[17] = unchecked((byte)request.Quality);
        _hooks.TransmitAndHandle(packet); if (_state.CurrentRecorderEnabled() && _hooks.RecorderActive!()) _hooks.Record!(first); return true;
    }
    /// <summary>같은 실제 factory의 생성만 교체하고 나머지 효과는 원문 값 사본으로 보존한다.</summary>
    public static ConstructionConfirmHooks MakeHooks(RawSidPool pool, RawSquidFactory factory, ConstructionConfirmHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(factory); ArgumentNullException.ThrowIfNull(hooks); if (!ReferenceEquals(pool, factory.Pool)) throw new ArgumentException("건설 확정/factory SID 풀이 다릅니다", nameof(factory));
        var selected = hooks.Copy(); selected.Create = (type, flags) => factory.Create(type, unchecked((Netstorm.Core.Simulation.SidAllocation)flags)); return selected;
    }
}
