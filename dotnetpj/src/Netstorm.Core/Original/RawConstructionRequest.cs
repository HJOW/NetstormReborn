using System.Buffers.Binary;

// 서버 건설 요청의 현재 모드·전체 배치·예측 충돌/밀어내기·받침 확정과 실패 정리를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>원문 읽기 위치에서 현재 모드/소유자·충돌 마스크와 Canon 역할을 조회한다.</summary>
public sealed class ConstructionRequestState
{
    /// <summary>독립 입력의 편집 모드 관문이다.</summary>
    public bool Editor { get; set; }
    /// <summary>독립 입력의 전체 로컬 플레이어 DWORD다.</summary>
    public uint LocalPlayer { get; set; }
    /// <summary>독립 입력의 현재 밀어내기 부류 마스크다.</summary>
    public uint DisplaceGenus { get; set; }
    /// <summary>독립 입력과 초기 물리 범위 검사가 읽는 여덟 역할이다.</summary>
    public uint[] PatternTypes { get; } = [107, 82, 94, 157, 131, 129, 140, 142];
    /// <summary>동일 Client의 현재 checking/원문 decoder 진단 장치다.</summary>
    public CanonDecoderDiagnostics? DecoderDiagnostics { get; set; }
    /// <summary>현재 실제 편집 모드를 원문 진입에서 읽는다.</summary>
    public Func<bool>? SharedEditor { get; set; }
    /// <summary>편집 관문이 참일 때만 선택하는 현재 전체 로컬 번호다.</summary>
    public Func<uint>? SharedLocalPlayer { get; set; }
    /// <summary>순회 효과 뒤에도 현재 값을 읽는 같은 충돌 부류 DWORD다.</summary>
    public UIntBox? SharedDisplaceGenus { get; set; }
    /// <summary>밀어내기 뒤 선택하는 현재 island 타입 DWORD다.</summary>
    public UIntBox? SharedIslandType { get; set; }
    /// <summary>현재 island 역할을 공유 상자 대신 기존 Client 전역에서 읽는다.</summary>
    public Func<uint>? SharedIslandTypeRead { get; set; }
    /// <summary>후보/받침 확정 위치마다 다시 읽는 현재 noIsland 타입 DWORD다.</summary>
    public UIntBox? SharedNoIslandType { get; set; }
    /// <summary>MayPlace 정상 복귀 뒤 decoder에 공급하는 현재 여덟 역할이다.</summary>
    public Func<ReadOnlyMemory<uint>>? PatternTypesRead { get; set; }
    /// <summary>현재 편집 모드를 조회하며 독립 fallback을 보존한다.</summary>
    public bool CurrentEditor() => SharedEditor?.Invoke() ?? Editor;
    /// <summary>현재 전체 로컬 번호를 BYTE로 줄이지 않고 읽는다.</summary>
    public uint CurrentLocalPlayer() => SharedLocalPlayer?.Invoke() ?? LocalPlayer;
    /// <summary>현재 밀어내기 부류 마스크를 조회한다.</summary>
    public uint CurrentDisplaceGenus() => SharedDisplaceGenus?.Value ?? DisplaceGenus;
    /// <summary>현재 island 발자국의 타입을 조회한다.</summary>
    public uint CurrentIslandType() => SharedIslandTypeRead?.Invoke() ?? SharedIslandType?.Value ?? PatternTypes[2];
    /// <summary>현재 noIsland 후보 제외/받침 타입을 조회한다.</summary>
    public uint CurrentNoIslandType() => SharedNoIslandType?.Value ?? PatternTypes[3];
    /// <summary>decoder 생성에 필요한 현재 여덟 역할만 한 번 선택한다.</summary>
    public ReadOnlySpan<uint> CurrentPatternTypes() => PatternTypesRead is { } read ? read().Span : PatternTypes;
}
/// <summary>계산 밖의 실제 전체 배치·밀어내기/확정·실패 정리와 관찰 경계다.</summary>
public sealed class ConstructionRequestHooks
{
    /// <summary>원본 인자/mode0 그대로 전체 배치 가능 판정을 호출한다.</summary>
    public Func<CanonPlacementQuery, bool>? MayPlace { get; set; }
    /// <summary>PATCH의 좌표/타입/전체 소유자 밀어내기이며 false면 요청을 중단한다.</summary>
    public Func<float, float, uint, uint, bool>? Displace { get; set; }
    /// <summary>CD의 소유자 인자 없는 void 밀어내기다.</summary>
    public Action<float, float, uint>? DisplaceCd { get; set; }
    /// <summary>받침/본 요청을 확정하며 받침의 반환값은 무시한다.</summary>
    public Func<ConstructionConfirmRequest, bool>? Confirm { get; set; }
    /// <summary>본 확정 실패와 현재 flags1의400에서 실제 섬 정리를 호출한다.</summary>
    public Action<float, float, uint, uint>? Cancel { get; set; }
    /// <summary>각 decoder 칸의 실제 finder 범위를 관찰하는 선택적 진단이다.</summary>
    public Action<SquidSearchArea>? Scan { get; set; }
    /// <summary>외부 재연결과 실행 중 callable을 분리하는 원문 값 복사다.</summary>
    internal ConstructionRequestHooks Copy() => (ConstructionRequestHooks)MemberwiseClone();
}
/// <summary>PATCH444760/CD4d17d0의 검증→충돌→밀어내기→받침/본 확정→실패 정리 본체다.</summary>
public sealed class RawConstructionRequest
{
    /// <summary>원본256×256 spot 지도의 최소 물리 바이트 수다.</summary>
    public const int SpotCount = 256 * 256;
    /// <summary>요청 타입 flags1의 받침이 필요한 비트다.</summary>
    private const uint NeedsBase = 0x400;
    /// <summary>본 확정 실패 뒤 섬 정리에 넘기는 원문 플래그다.</summary>
    private const uint CancelFlag = 0x1000;
    /// <summary>표면 조회에만 사용하는 원문 단정도 좌표 편향이다.</summary>
    private const float SurfaceBias = 0.9998999834060669F;
    /// <summary>같은 실제 풀을 상위 모듈 결합 검증에 제공한다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>같은 현재 후보/표면 머리를 읽는 실제 해시다.</summary>
    private readonly RawSquidHash _hash;
    /// <summary>현재 발자국/flags와 역할을 읽는 같은 TYPE 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>진입에서 선택한 요청 프레임 메타를 보존하는 같은 표다.</summary>
    private readonly IReadOnlyList<PriestPlainCanonType> _frames;
    /// <summary>Source span처럼 같은 지도를 빌리며 byte 배열 사본을 만들지 않는다.</summary>
    private readonly ReadOnlyMemory<byte> _spots;
    /// <summary>각 원문 소비 위치에서 읽는 현재 전역 뷰다.</summary>
    private readonly ConstructionRequestState _state;
    /// <summary>원문 생성자에서 값 복사한 큰 효과 묶음이다.</summary>
    private readonly ConstructionRequestHooks _hooks;
    /// <summary>지도 물리 크기와 판본별 필수 효과를 첫 요청 전에 검사한다.</summary>
    public RawConstructionRequest(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<PriestPlainCanonType> frames, ReadOnlyMemory<byte> spots, ConstructionRequestState state, ConstructionRequestHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        bool patch = pool.Edition == OriginalEdition.Patch1078; if (spots.Length < SpotCount || hooks.MayPlace is null || hooks.Confirm is null || hooks.Cancel is null || (patch ? hooks.Displace is null : hooks.DisplaceCd is null)) throw new ArgumentException("건설 요청 자료/효과 연결 오류", nameof(hooks));
        Pool = pool; _hash = hash; _types = types; _frames = frames; _spots = spots; _state = state; _hooks = hooks.Copy();
    }
    /// <summary>원문 signed64 절삭의 하위 DWORD만 보존한다.</summary>
    private static int Ftol(double value) => !double.IsFinite(value) || Math.Abs(value) >= 9223372036854775808d ? 0 : unchecked((int)(uint)(long)value);
    /// <summary>원문32비트 순환 연산1-foot의 signed 결과를 보존한다.</summary>
    private static int Offset(int foot) => unchecked((int)(1u - (uint)foot));
    /// <summary>넓은 정밀도 덧셈/float 저장 뒤1~255로 자르고 유효 원래 좌표와 잇는다.</summary>
    private static PriestPlacementRect Footprint(float x, float y, int width, int height)
    {
        float pointX = Math.Clamp((float)((double)x + Offset(width)), 1f, 255f), pointY = Math.Clamp((float)((double)y + Offset(height)), 1f, 255f);
        return !(0 < x && 0 < y && x < 256 && y < 256) ? new(pointX, pointY, pointX, pointY) : new(Math.Min(x, pointX), Math.Min(y, pointY), Math.Max(x, pointX), Math.Max(y, pointY));
    }
    /// <summary>현재 spot의 정수 발자국에 bit2가 없는지만 x바깥/y안쪽 순서로 검사한다.</summary>
    private bool NoSurface(PriestPlacementRect rectangle)
    {
        int left = (int)rectangle.Left, top = (int)rectangle.Top, right = (int)rectangle.Right, bottom = (int)rectangle.Bottom; ReadOnlySpan<byte> spots = _spots.Span;
        // 큰 모서리를 올림하지 않고 원문 정수 열을 포함해 순회한다.
        for (int x = left; x <= right; x++)
            // 각 열에서 bit2를 처음 만나면 즉시 반환한다.
            for (int y = top; y <= bottom; y++) if ((spots[y * 256 + x] & 2) != 0) return false;
        return true;
    }
    /// <summary>현재 표면 조회는0.9999 편향 뒤 CRT 절삭하며 범위 밖은 예약 슬롯0을 선택한다.</summary>
    private int Surface(float x, float y)
    {
        int cellX = Ftol((double)x + SurfaceBias), cellY = Ftol((double)y + SurfaceBias); return cellX < 0 || cellY < 0 || cellX >= 256 || cellY >= 256 ? 0 : _hash.Cell(0, cellX, cellY);
    }
    /// <summary>요청 사본의 편집 소유자 보정과 현재 큰 효과/역할의 원문 재조회·부분 효과를 유지한다.</summary>
    public bool Request(ConstructionConfirmRequest request)
    {
        if (request.Type >= _types.Count || request.Type >= _frames.Count || request.Type > byte.MaxValue || _state.PatternTypes[2] >= _types.Count || _state.PatternTypes[3] >= _types.Count || !float.IsFinite(request.X) || !float.IsFinite(request.Y)) throw new ArgumentOutOfRangeException(nameof(request), "건설 요청 타입/좌표 오류");
        bool patch = Pool.Edition == OriginalEdition.Patch1078; OriginalTypeRecord record = _types[(int)request.Type]; PriestPlainCanonType meta = _frames[(int)request.Type]; if (_state.CurrentEditor()) request = request with { Player = _state.CurrentLocalPlayer() };
        // 원문 MayPlace의 flags 자리는 요청 방향이며 request.Flags와 구분한다.
        if (!_hooks.MayPlace!(new(request.Type, request.Argument, request.X, request.Y, request.Direction, request.Player, 0))) return false;
        CanonDecoder decoder = CanonTypeDecoder.DecodeCanonType(meta.Frames, meta.DefaultFrame, _state.CurrentPatternTypes(), new(request.Type, unchecked((int)request.Argument), unchecked((int)request.Direction), request.X, request.Y, false), Pool.Edition, _state.DecoderDiagnostics); int extra = patch ? 40 : 35, owner = patch ? 34 : 32;
        // 각 유효 칸의 같은 타입/소유자·정확한 좌표인 abstract만 허용한다.
        for (; decoder.Valid(); decoder.Advance())
        {
            SquidSearchArea area = RawConstructionClear.CellArea(decoder.X(), decoder.Y(), record.FootX, record.FootY); _hooks.Scan?.Invoke(area); var finder = new RawSquidFinder(Pool, _hash, _types);
            // 서버 번호도 포함하는 원문 일반 finder 순서에서 첫 충돌에 종료한다.
            for (int current = finder.Begin(area); current != 0; current = finder.Next())
            {
                ReadOnlySpan<byte> raw = Pool.Slot(current); if ((raw[extra] & 1) == 0 || raw[10] == _state.CurrentNoIslandType()) continue;
                if ((uint)raw[owner] != request.Player || (uint)raw[10] != request.Type || BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw[14..])) != decoder.X() || BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw[18..])) != decoder.Y()) return false;
            }
        }
        if ((record.Flags2 & _state.CurrentDisplaceGenus()) != 0)
        {
            if (patch) { if (!_hooks.Displace!(request.X, request.Y, request.Type, request.Player)) return false; } else _hooks.DisplaceCd!(request.X, request.Y, request.Type);
        }
        uint islandType = _state.CurrentIslandType(); if (islandType >= _types.Count) throw new ArgumentOutOfRangeException(nameof(request), "건설 요청의 현재 island TYPE 범위"); OriginalTypeRecord island = _types[(int)islandType];
        float baseX = (float)((double)request.X + Offset(island.FootX)), baseY = (float)((double)request.Y + Offset(island.FootY)); PriestPlacementRect rectangle = Footprint(request.X, request.Y, record.FootX, record.FootY);
        if ((record.Flags1 & NeedsBase) != 0)
        {
            ReadOnlySpan<byte> surface = Pool.Slot(Surface(request.X, request.Y)); if (NoSurface(rectangle) || (surface[extra] & 1) != 0) _ = _hooks.Confirm!(new(_state.CurrentNoIslandType(), baseX, baseY, request.Player, 0, 0, 0, 0, 0, 0));
        }
        if (_hooks.Confirm!(request)) return true; if ((record.Flags1 & NeedsBase) != 0) _hooks.Cancel!(request.X, request.Y, CancelFlag, request.Player); return false;
    }
    /// <summary>같은 풀의 전체 배치/typed 확정만 연결하고 실제 밀어내기·실패 정리는 받은 장치를 보존한다.</summary>
    public static ConstructionRequestHooks MakeHooks(RawSidPool pool, RawCanonPlacementPipeline placement, RawConstructionConfirm confirm, ConstructionRequestHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(placement); ArgumentNullException.ThrowIfNull(confirm); ArgumentNullException.ThrowIfNull(hooks); if (!ReferenceEquals(pool, placement.Pool) || !ReferenceEquals(pool, confirm.Pool)) throw new ArgumentException("건설 요청 모듈 풀 불일치", nameof(pool));
        var selected = hooks.Copy(); selected.MayPlace = query => placement.MayPlace(query); selected.Confirm = request => confirm.Confirm(request); return selected;
    }
}
