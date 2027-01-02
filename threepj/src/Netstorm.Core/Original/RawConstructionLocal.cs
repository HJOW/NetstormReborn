using System.Buffers.Binary;
using Netstorm.Core.Simulation;

// 로컬 미리보기 정리·예측 배치와 서버 건설 요청을 원문 순서로 복원한다.
namespace Netstorm.Core.Original;

/// <summary>로컬 배치가 같은 소비 위치에서 읽는 소유자·Canon 역할이다.</summary>
public sealed class ConstructionLocalState
{
    /// <summary>예측 조각 소유자와 사제 이동의 현재 로컬 번호다.</summary>
    public uint LocalPlayer { get; set; }
    /// <summary>decoder가 선택하는 여덟 패턴 TYPE 역할이다.</summary>
    public uint[] PatternTypes { get; } = [107, 82, 94, 157, 131, 129, 140, 142];
    /// <summary>실제 Client의 현재 checking과 Canon 진단을 빌린다.</summary>
    public CanonDecoderDiagnostics? DecoderDiagnostics { get; set; }
}

/// <summary>서버 번호9로 보내는21BYTE 논리 본문이다. 메모리 정렬 대신 필드별로 직렬화한다.</summary>
/// <param name="Type">요청 TYPE의 하위 BYTE다.</param>
/// <param name="X">원래 X 좌표다.</param>
/// <param name="Y">원래 Y 좌표다.</param>
/// <param name="Argument">원래 인자의 하위 WORD다.</param>
/// <param name="Direction">원래 방향의 하위 BYTE다.</param>
/// <param name="Quality">미리보기에서 캡처한 품질 BYTE다.</param>
/// <param name="TimeLow">생성자가0으로 두는 시각 하위 DWORD다.</param>
/// <param name="TimeHigh">생성자가0으로 두는 시각 상위 DWORD다.</param>
public readonly record struct ConstructionLocalMessage(byte Type, float X, float Y, ushort Argument, byte Direction, byte Quality, uint TimeLow = 0, uint TimeHigh = 0);

/// <summary>Form·조각 반환·실제 생성/배치·사제 이동과 서버 전송 장치다.</summary>
public sealed record ConstructionLocalHooks
{
    /// <summary>미리보기의 연관 번호를 전체 DWORD로 조회한다.</summary>
    public Func<int, uint>? PreviewSource { get; init; }
    /// <summary>플래그0으로 미리보기를 실제 삭제한다.</summary>
    public Action<int, uint>? DestroyPreview { get; init; }
    /// <summary>캡처한 플래그·연관 번호·품질로 생산 칸 조각을 돌려준다.</summary>
    public Action<uint, uint, uint>? ReturnPiece { get; init; }
    /// <summary>요청 TYPE와 클라이언트 플래그2로 조각 SID를 만든다.</summary>
    public Func<uint, uint, int>? Create { get; init; }
    /// <summary>같은 실제 배치기에 abstract=1의 예측 조각을 놓는다.</summary>
    public Action<ConstructionPlaceRequest>? Place { get; init; }
    /// <summary>현재 Player의 사제를 첫 조각으로 이동시키며 시각은0/0이다.</summary>
    public Action<uint, int, uint, uint>? MoveBuilder { get; init; }
    /// <summary>서버 번호9에 원문 논리 본문을 전송한다.</summary>
    public Action<uint, ConstructionLocalMessage>? Send { get; init; }
}

/// <summary>004433b0/CD004d14a0의 로컬 예측·서버 요청 본체다.</summary>
public sealed class RawConstructionLocal
{
    /// <summary>256×256 spot 지도의 최소 BYTE 크기다.</summary>
    private const int SpotCount = 65536;
    /// <summary>원문 지역 WORD 배열의 조각 상한이다.</summary>
    private const int MaxSids = 18;
    /// <summary>float로 먼저 반올림하지 않는 x87 spot 보정값이다.</summary>
    private const double SpotBias = 0.9998999834060669;
    /// <summary>상위 어댑터가 같은 실제 풀인지 확인하는 원문 owner다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>효과 뒤에도 현재 flags/발자국을 다시 읽는 TYPE 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>각 Allocate에서 선택하는 같은 프레임 메타다.</summary>
    private readonly IReadOnlyList<PriestPlainCanonType> _frames;
    /// <summary>같은 지도 owner의 현재 BYTE를 사본 없이 빌린다.</summary>
    private readonly ReadOnlyMemory<byte> _spots;
    /// <summary>같은 호출 수명의 로컬 소유자/Canon 역할이다.</summary>
    private readonly ConstructionLocalState _state;
    /// <summary>원문 생성자의 함수 값 사본이다.</summary>
    private readonly ConstructionLocalHooks _hooks;

    /// <summary>지도 물리와 모든 효과를 첫 Form 처리 전에 확인한다.</summary>
    public RawConstructionLocal(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<PriestPlainCanonType> frames, ReadOnlyMemory<byte> spots, ConstructionLocalState state, ConstructionLocalHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (spots.Length < SpotCount || hooks.PreviewSource is null || hooks.DestroyPreview is null || hooks.ReturnPiece is null || hooks.Create is null || hooks.Place is null || hooks.MoveBuilder is null || hooks.Send is null) throw new ArgumentException("로컬 건설 지도/필수 효과 연결 오류");
        Pool = pool; _types = types; _frames = frames; _spots = spots; _state = state; _hooks = hooks with { };
    }

    /// <summary>요청을 원문 스택 인자처럼 복사하고 정리→반환→생성→받침/본 배치→사제→전송을 수행한다.</summary>
    public void Place(ConstructionLocalRequest request)
    {
        if (request.Preview < 5 || request.Preview >= Pool.Capacity || !float.IsFinite(request.X) || !float.IsFinite(request.Y)) throw new ArgumentOutOfRangeException(nameof(request), "로컬 건설 미리보기/좌표 범위");
        ReadOnlySpan<byte> raw = Pool.Slot(request.Preview); uint type = BinaryPrimitives.ReadUInt16LittleEndian(raw[18..]), island = _state.PatternTypes[2], noIsland = _state.PatternTypes[3];
        if (type >= _types.Count || type >= _frames.Count || type > byte.MaxValue || island >= _types.Count || noIsland > byte.MaxValue || noIsland >= _types.Count || noIsland >= _frames.Count) throw new ArgumentOutOfRangeException(nameof(request), "로컬 건설 TYPE 범위");
        double spotX = Math.Truncate((double)request.X + SpotBias), spotY = Math.Truncate((double)request.Y + SpotBias);
        bool inSpotRange = spotX >= 0 && spotX < 256 && spotY >= 0 && spotY < 256;
        if ((_types[(int)type].Flags1 & 0x400) != 0 && !inSpotRange) throw new ArgumentOutOfRangeException(nameof(request), "로컬 건설 spot 지도 범위");
        uint source = _hooks.PreviewSource!(request.Preview);
        uint flags = BinaryPrimitives.ReadUInt16LittleEndian(raw[20..]), quality = raw[Pool.Edition == OriginalEdition.Patch1078 ? 30 : 26];
        _hooks.DestroyPreview!(request.Preview, 0);
        if ((flags & 8) != 0) _hooks.ReturnPiece!(flags, source, quality);
        ushort[] main = Allocate(type, request.X, request.Y, request.Argument, request.Direction);
        if ((_types[(int)type].Flags1 & 0x400) != 0)
        {
            if (!inSpotRange) throw new ArgumentOutOfRangeException(nameof(request), "로컬 건설 spot 지도 범위");
            if ((_spots.Span[(int)spotY * 256 + (int)spotX] & 2) == 0)
            {
                float baseX = (float)((double)request.X + unchecked((int)(1u - (uint)_types[(int)island].FootX)));
                float baseY = (float)((double)request.Y + unchecked((int)(1u - (uint)_types[(int)island].FootY)));
                ushort[] support = Allocate(noIsland, baseX, baseY, 0, 0);
                _hooks.Place!(new(noIsland, baseX, baseY, 0, 0, _state.LocalPlayer, support, 1, 0));
            }
        }
        _hooks.Place!(new(type, request.X, request.Y, request.Argument, request.Direction, _state.LocalPlayer, main, 1, quality));
        if ((_types[(int)type].Flags1 & 0x8000) != 0) _hooks.MoveBuilder!(_state.LocalPlayer, main.Length == 0 ? 0 : main[0], 0, 0);
        _hooks.Send!(9, new(unchecked((byte)type), request.X, request.Y, unchecked((ushort)request.Argument), unchecked((byte)request.Direction), unchecked((byte)quality)));
    }

    /// <summary>같은 decoder의 순서로 클라이언트 SID를 만들며 생성 전 지역 상한을 확인한다.</summary>
    private ushort[] Allocate(uint type, float x, float y, uint argument, uint direction)
    {
        PriestPlainCanonType meta = _frames[(int)type]; CanonDecoder decoder = CanonTypeDecoder.DecodeCanonType(meta.Frames, meta.DefaultFrame, _state.PatternTypes, new(type, unchecked((int)argument), unchecked((int)direction), x, y, false), Pool.Edition, _state.DecoderDiagnostics); int pieces = 0;
        // 사본의 전수 순회로 생성 효과 전에 지역 WORD 배열의 상한을 확인한다.
        for (CanonDecoder probe = decoder.Copy(); probe.Valid(); probe.Advance()) if (++pieces > MaxSids) throw new ArgumentOutOfRangeException(nameof(type), "로컬 건설 지역 SID 배열 상한");
        var sids = new List<ushort>();
        // 실제 반복자의 유효 칸마다 원문 WORD 반환과 번호 범위를 확인한다.
        for (; decoder.Valid(); decoder.Advance())
        {
            if (sids.Count >= MaxSids) throw new ArgumentOutOfRangeException(nameof(type), "로컬 건설 지역 SID 배열 상한");
            ushort sid = unchecked((ushort)_hooks.Create!(type, 2));
            if (sid < 5 || sid >= Pool.Capacity) throw new ArgumentException("로컬 건설 생성 SID 번호 범위");
            sids.Add(sid);
        }
        return sids.ToArray();
    }

    /// <summary>같은 실제 공장·배치기를 연결하고 나머지 Form/이동/전송 장치는 그대로 유지한다.</summary>
    public static ConstructionLocalHooks MakeHooks(RawSidPool pool, RawSquidFactory factory, RawConstructionPlace place, ConstructionLocalHooks hooks)
    {
        if (!ReferenceEquals(pool, factory.Pool) || !ReferenceEquals(pool, place.Pool)) throw new ArgumentException("로컬 건설 공장/배치 풀 불일치");
        return hooks with { Create = (type, flags) => factory.Create(type, unchecked((SidAllocation)flags)), Place = place.Place };
    }
}
