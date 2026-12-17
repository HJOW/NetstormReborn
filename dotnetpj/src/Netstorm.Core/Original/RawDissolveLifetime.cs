using System.Buffers.Binary;

// 원본 450510/4881d0의 분해 생성과 4fd80/423aa0의 소유권 반납 몸체다.
namespace Netstorm.Core.Original;

/// <summary>같은 풀·원본 캡처·Host의 실제 입자 계산을 연결하는 경계다.</summary>
public sealed class DissolveLifetimeHooks
{
    /// <summary>실제 120바이트 객체 정보를 요청한다.</summary>
    public Func<uint, bool>? Reserve { get; set; }
    /// <summary>실제 dummy110/client2를 생성한다.</summary>
    public Func<uint, uint, int>? Create { get; set; }
    /// <summary>생성 직후 현재 source 좌표와 flags16으로 배치한다.</summary>
    public Action<int, float, float, uint>? Pop { get; set; }
    /// <summary>등록 뒤 process18에 실제 부착이다.</summary>
    public Action<RenderProcessFields, uint, int, uint>? Attach { get; set; }
    /// <summary>실제 Form과 방금 생성한 dummy의 상호 감시를 맺는다.</summary>
    public Action<int, int>? Depend { get; set; }
    /// <summary>현재 원본의 실제 원본 bitmap을 빌려 반환한다.</summary>
    public Func<int, ConstructionVisualImage>? Capture { get; set; }
    /// <summary>450460의 캡처된 현재 부모 입자 계산이다.</summary>
    public Action<DissolveFrameFields, Sid, Sid, int>? Prepare { get; set; }
    /// <summary>함수 사본을 보관하고 잡은 같은 외부 장치는 빌린다.</summary>
    public DissolveLifetimeHooks Copy() => new()
    {
        Reserve = Reserve, Create = Create, Pop = Pop, Attach = Attach, Depend = Depend, Capture = Capture, Prepare = Prepare,
    };
}

/// <summary>최초 등록·삭제·캡처 순서에서 파생되며 현재 부모 부모에서 깊이를 읽는 원본 수명 몸체다.</summary>
public sealed class RawDissolveLifetime
{
    /// <summary>원본 wrapper의 요청 120바이트 객체 크기다.</summary>
    private const uint ObjectBytes = 120;
    /// <summary>원본 공통 생성자의 process18 종류다.</summary>
    private const uint ProcessType = 18;
    /// <summary>원본 dummy110 TYPE 상수다.</summary>
    private const uint DummyType = 110;
    /// <summary>원본 생성 플래그 2다.</summary>
    private const uint CreateFlags = 2;
    /// <summary>원본 부착 플래그 16이다.</summary>
    private const uint AttachFlags = 16;
    /// <summary>위 좌표 callback 뒤 현재 source를 재조회하는 같은 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>다른 모든 표시가 공유하는 실제 목록이다.</summary>
    private readonly RawRenderRegistry _registry;
    /// <summary>경계/캡처/계산의 실제 장치 함수 사본이다.</summary>
    private readonly DissolveLifetimeHooks _hooks;

    /// <summary>같은 10.78 풀·목록·실제 장치를 생성 전에 검증한다.</summary>
    /// <param name="pool">현재 풀이다.</param>
    /// <param name="registry">같은 풀의 실제 표시 목록이다.</param>
    /// <param name="hooks">같은 분해 생성 경계다.</param>
    public RawDissolveLifetime(RawSidPool pool, RawRenderRegistry registry, DissolveLifetimeHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(registry); ArgumentNullException.ThrowIfNull(hooks);
        // 풀/목록이 다르거나 필수 경계가 빠지면 등록/캡처 전에 거부한다.
        if (pool.Edition != OriginalEdition.Patch1078 || !ReferenceEquals(pool, registry.Pool) ||
            hooks.Reserve is null || hooks.Create is null || hooks.Pop is null || hooks.Attach is null ||
            hooks.Depend is null || hooks.Capture is null || hooks.Prepare is null)
            throw new ArgumentException("분해 원본/실제 수명 경계 누락");
        _pool = pool; _registry = registry; _hooks = hooks.Copy();
    }

    /// <summary>실제 120바이트 요청만 수행한다. 실패는 정상 null 경로이며 정상 시도는 안전하게 거절한다.</summary>
    public bool ReserveObject() => _hooks.Reserve!(ObjectBytes);

    /// <summary>원본 raw의 비정렬 좌표 float 4바이트만 읽는다.</summary>
    private static float Float(ReadOnlySpan<byte> raw, int offset) => BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(offset, 4)));

    /// <summary>source 접근 뒤 등록·초기화·캡처·Frame까지 clock을 시작하지 않고 반환한다.</summary>
    /// <param name="fields">생성할 Dissolve 소유 필드다.</param>
    /// <param name="token">공통 표시 목록 토큰이다.</param>
    /// <param name="source">현재 source SID다.</param>
    /// <param name="first">분해 x/y 기준 첫 점이다.</param>
    /// <param name="second">분해 x/y 기준 둘째 점이다.</param>
    /// <param name="xOriented">x 방향 여부다.</param>
    /// <param name="dummy">생성한 dummy SID 반환 칸이다.</param>
    public void Initialize(DissolveFrameFields fields, uint token, Sid source, Sid first, Sid second, int xOriented, ref int dummy)
    {
        _ = _pool.Slot(source.Value); ShrapnelFrameFields value = fields.Common;
        _registry.Construct(value.Registration, token, 0, ProcessType);
        value.Particles = []; value.Total = 0; value.LastTime = value.Elapsed = 0; value.First = false;
        fields.ParticlesAllocated = false;
        dummy = _hooks.Create!(DummyType, CreateFlags); ReadOnlySpan<byte> raw = _pool.Slot(source.Value);
        _hooks.Pop!(dummy, Float(raw, 14), Float(raw, 18), AttachFlags);
        _hooks.Attach!(value.Registration, ProcessType, dummy, AttachFlags);
        if (value.Registration.Form < 1 || value.Registration.Form > 65535) throw new ArgumentOutOfRangeException(nameof(fields), "분해 현재 Form 번호 오류");
        _hooks.Depend!(value.Registration.Form, dummy);
        value.Image.Pixels = []; fields.OpaqueCount = 0; fields.ClockStarted = false;
        value.Image = _hooks.Capture!(source.Value); _hooks.Prepare!(fields, first, second, xOriented);
    }

    /// <summary>투명 이미지의 new0은 실제 비영인이므로 입자 정보 해제 여부로 추적한다.</summary>
    /// <param name="fields">반납할 Dissolve 표시 필드다.</param>
    /// <param name="flags">bit0이 켜지면 객체 소유권 반납을 알린다.</param>
    /// <param name="release">반납 종류를 받는 실제 소비자다.</param>
    public void Destroy(DissolveFrameFields fields, uint flags, Action<ShrapnelRelease> release)
    {
        if (release is null) throw new ArgumentException("분해 실제 반납 경계 누락");
        ShrapnelFrameFields value = fields.Common;
        // bitmap이 먼저이고 입자 저장소가 다음이며 등록/base와 객체가 마지막이다.
        if (value.Image.Pixels.Length != 0) { release(ShrapnelRelease.Source); value.Image.Pixels = []; }
        if (fields.ParticlesAllocated) { release(ShrapnelRelease.Particles); value.Particles = []; fields.ParticlesAllocated = false; }
        _registry.Destroy(value.Registration); if ((flags & 1U) != 0) release(ShrapnelRelease.Object);
    }
}
