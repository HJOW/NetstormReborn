using System.Buffers.Binary;

// 배치 통지 직전의 로컬 예측 조각 정리를 같은 Canon 순회·일반 finder로 복원한다.
namespace Netstorm.Core.Original;

/// <summary>후보와 decoder 생성 위치에서 읽는 현재 권한·다리/패턴 역할이다.</summary>
public sealed class ConstructionClearState
{
    /// <summary>독립 입력의 현재 boss이며 공유 getter가 있으면 그 값을 읽는다.</summary>
    public bool Authority { get; set; } = true;
    /// <summary>현재 boss를 후보 비교 위치에서 조회하는 장기 owner 뷰다.</summary>
    public Func<bool>? SharedAuthority { get; set; }
    /// <summary>독립 입력의 다리 타입 번호다.</summary>
    public uint BridgeType { get; set; } = 82;
    /// <summary>후보의 프레임 비교 위치에서 읽는 실제 다리 역할 DWORD다.</summary>
    public UIntBox? SharedBridgeType { get; set; }
    /// <summary>상자가 아닌 같은 장기 다리 역할을 각 후보 비교에서 읽는다.</summary>
    public Func<uint>? SharedBridgeTypeRead { get; set; }
    /// <summary>독립 입력의 puzzle/bridge/island/noIsland·네 전투 타입이다.</summary>
    public uint[] PatternTypes { get; } = [107, 82, 94, 157, 131, 129, 140, 142];
    /// <summary>decoder 생성 위치에서 현재 여덟 역할만 선택하는 실제 뷰다.</summary>
    public Func<ReadOnlyMemory<uint>>? PatternTypesRead { get; set; }
    /// <summary>동일 Client의 현재 checking/원문 decoder 진단 장치다.</summary>
    public CanonDecoderDiagnostics? DecoderDiagnostics { get; set; }
    /// <summary>앞선 삭제 효과 뒤의 현재 권한을 다시 읽는다.</summary>
    public bool CurrentAuthority() => SharedAuthority?.Invoke() ?? Authority;
    /// <summary>앞선 검색/삭제 효과 뒤의 전체 다리 타입을 다시 읽는다.</summary>
    public uint CurrentBridgeType() => SharedBridgeTypeRead?.Invoke() ?? SharedBridgeType?.Value ?? BridgeType;
    /// <summary>decoder 생성에 필요한 현재 여덟 역할을 한 번 선택한다.</summary>
    public ReadOnlySpan<uint> CurrentPatternTypes() => PatternTypesRead is { } read ? read().Span : PatternTypes;
}
/// <summary>배치 통지가 그대로 전달하는 타입·좌표·decoder 인자·방향·전체 소유자다.</summary>
/// <param name="Type">통지가 놓을 타입 번호다.</param>
/// <param name="X">첫 칸의 x 좌표다.</param>
/// <param name="Y">첫 칸의 y 좌표다.</param>
/// <param name="Argument">패턴 번호 또는 프레임 인자다.</param>
/// <param name="Direction">decoder 방향 값이다.</param>
/// <param name="Player">후보 소유자 BYTE와 비교하는 전체 DWORD다.</param>
public readonly record struct ConstructionClearRequest(uint Type, float X, float Y, uint Argument, uint Direction, uint Player);

/// <summary>실제 가상 삭제와 선택적 검사/진단 관찰만 외부에서 공급한다.</summary>
public sealed class ConstructionClearHooks
{
    /// <summary>선택한 첫 후보의 가상10 삭제이며 같은 조각만 flags2000000을 받는다.</summary>
    public Action<int, uint>? Destroy { get; set; }
    /// <summary>각 칸 finder 시작 직전의 실제 탐색 범위를 관찰한다.</summary>
    public Action<SquidSearchArea>? Scan { get; set; }
    /// <summary>외부 재연결과 실행 중 callable을 분리하는 원문 값 복사다.</summary>
    internal ConstructionClearHooks Copy() => (ConstructionClearHooks)MemberwiseClone();
}
/// <summary>PATCH441fd0/CD4cff80의 칸마다 첫 로컬 abstract 조각만 삭제하는 전체 몸체다.</summary>
public sealed class RawConstructionClear
{
    /// <summary>통지와 종류·프레임/방향·소유자가 같은 조각의 삭제 플래그다.</summary>
    public const uint SamePieceFlag = 0x2000000;
    /// <summary>PE00502310/CD005017a0의 단정도 올림 bias다.</summary>
    private const float RoundUpBias = 0.9999899864196777F;
    /// <summary>두 판본의 같은 실제 SID 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>칸별 후보를 원문 순서로 반환하는 실제 공간 해시다.</summary>
    private readonly RawSquidHash _hash;
    /// <summary>현재 발자국과 후보 부류를 읽는 실제 TYPE 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>원문 decoder와 다리 방향 비교가 공유하는 같은 프레임 메타다.</summary>
    private readonly IReadOnlyList<PriestPlainCanonType> _frames;
    /// <summary>효과 뒤에도 현재 값으로 읽는 동일 전역 뷰다.</summary>
    private readonly ConstructionClearState _state;
    /// <summary>같은 가상 삭제/관찰 효과의 값 사본이다.</summary>
    private readonly ConstructionClearHooks _hooks;
    /// <summary>실제 물리·프레임을 빌리며 첫 효과 전에 필수 삭제 경계만 확인한다.</summary>
    public RawConstructionClear(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<PriestPlainCanonType> frames, ConstructionClearState state, ConstructionClearHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (hooks.Destroy is null) throw new ArgumentException("건설 예측 정리의 삭제 효과 연결 오류", nameof(hooks));
        Pool = pool; _hash = hash; _types = types; _frames = frames; _state = state; _hooks = hooks.Copy();
    }
    /// <summary>원문 CRT의 signed64 절삭 결과 중 하위 DWORD만 보존한다.</summary>
    private static int Ftol(double value) => !double.IsFinite(value) || Math.Abs(value) >= 9223372036854775808d ? 0 : unchecked((int)(uint)(long)value);
    /// <summary>NaN의 ordered 비교도 보존하며 먼저1로 올리고 다음255로 내린다.</summary>
    private static float Clamp(float value) { float raised = 1f > value ? 1f : value; return 255f < raised ? 255f : raised; }
    /// <summary>넓은 정밀도 발자국 뺄셈/float 저장·1~255 clamp와 큰 쪽 bias 절삭으로 칸 범위를 구한다.</summary>
    public static SquidSearchArea CellArea(float x, float y, int footX, int footY)
    {
        float pointX = Clamp((float)((double)x - ((double)footX - 1))), pointY = Clamp((float)((double)y - ((double)footY - 1)));
        float left = pointX, top = pointY, right = pointX, bottom = pointY;
        if (0 < x && x < 256 && 0 < y && y < 256) { left = x < pointX ? x : pointX; top = y < pointY ? y : pointY; right = x > pointX ? x : pointX; bottom = y > pointY ? y : pointY; }
        return new(Ftol(left), Ftol(top), Ftol((double)right + RoundUpBias), Ftol((double)bottom + RoundUpBias));
    }
    /// <summary>현재 decoder의 유효 칸마다 첫 로컬 abstract 후보만 판정/삭제하고 다음 칸으로 진행한다.</summary>
    public void Clear(ConstructionClearRequest request)
    {
        if (request.Type >= _types.Count || request.Type >= _frames.Count || request.Type > byte.MaxValue) throw new ArgumentOutOfRangeException(nameof(request), "건설 예측 정리 타입 번호 오류");
        bool patch = Pool.Edition == OriginalEdition.Patch1078; var record = _types[(int)request.Type]; var meta = _frames[(int)request.Type];
        var decoder = CanonTypeDecoder.DecodeCanonType(meta.Frames, meta.DefaultFrame, _state.CurrentPatternTypes(), new(request.Type, unchecked((int)request.Argument), unchecked((int)request.Direction), request.X, request.Y, false), Pool.Edition, _state.DecoderDiagnostics);
        int extraOffset = patch ? 40 : 35, ownerOffset = patch ? 34 : 32, serverFirst = Pool.ServerFirstValue; var codes = meta.Frames.Codes;
        // 칸의 범위/관찰 효과 뒤 현재 후보와 권한·역할을 조회한다.
        for (; decoder.Valid(); decoder.Advance())
        {
            SquidSearchArea area = CellArea(decoder.X(), decoder.Y(), record.FootX, record.FootY); _hooks.Scan?.Invoke(area); var finder = new RawSquidFinder(Pool, _hash, _types);
            // 원문 finder 순서에서 처음 조건에 맞는 후보 하나만 삭제한다.
            for (int current = finder.Begin(area); current != 0; current = finder.Next())
            {
                ReadOnlySpan<byte> raw = Pool.Slot(current); uint type = raw[10];
                if ((raw[extraOffset] & 1) == 0 || current < 5 || current >= serverFirst || (type != request.Type && _state.CurrentAuthority())) continue;
                uint flags = 0;
                if (type == request.Type)
                {
                    uint frame = patch ? BinaryPrimitives.ReadUInt32LittleEndian(raw[36..]) : raw[34]; bool same = frame == unchecked((uint)decoder.Frame());
                    if (!same && type == _state.CurrentBridgeType())
                    {
                        if (frame >= codes.Count) throw new ArgumentOutOfRangeException(nameof(request), "건설 예측 정리 후보의 프레임 범위 오류");
                        same = unchecked((sbyte)codes[(int)frame].Side) == unchecked((sbyte)decoder.Side());
                    }
                    if (same && (uint)raw[ownerOffset] == request.Player) flags = SamePieceFlag;
                }
                _hooks.Destroy!(current, flags); break;
            }
        }
    }
}
