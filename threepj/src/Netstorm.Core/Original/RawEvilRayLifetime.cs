// EvilRay의 공통 등록·입자·공유 색·중단·반납 순서다.
namespace Netstorm.Core.Original;

/// <summary>공통 표시와 원본 EvilRay 파생 필드다.</summary>
public sealed class EvilRayFields
{
    /// <summary>같은 공통 목록의 표시 등록이다.</summary>
    public RenderProcessFields Registration { get; } = new();
    /// <summary>원본 용량 전체의 24바이트 입자다.</summary>
    public FieryTailParticle[] Particles { get; set; } = [];
    /// <summary>현재 사용한 입자 수다.</summary>
    public int Total { get; set; }
    /// <summary>이전 게임 시각이다.</summary>
    public double LastTime { get; set; }
    /// <summary>누적 시간이다.</summary>
    public double Elapsed { get; set; }
    /// <summary>현재 시간 조각이며 생성자는 보존한다.</summary>
    public float Delta { get; set; }
    /// <summary>배율 적용 시간이며 생성자는 보존한다.</summary>
    public float ScaledDelta { get; set; }
    /// <summary>최초 프레임의 시계 준비 여부다.</summary>
    public bool First { get; set; }
    /// <summary>다음 방출 기한이다.</summary>
    public float NextEmission { get; set; }
    /// <summary>생성 시 읽은 전체 원천 DWORD다.</summary>
    public uint Source { get; set; }
    /// <summary>중단 상태의 전체 DWORD다.</summary>
    public uint Stopping { get; set; }
}

/// <summary>공유 색과 등록·부착 뒤 현재 원천을 읽는 장기 전역이다.</summary>
public sealed class EvilRayLifetimeState
{
    /// <summary>공유 색 객체 토큰이다.</summary>
    public uint Palette { get; set; }
    /// <summary>독립 입력의 프로세스 TYPE이다.</summary>
    public uint ProcessType { get; set; } = 10;
    /// <summary>독립 입력의 원천 DWORD다.</summary>
    public uint Source { get; set; }
    /// <summary>실제 현재 프로세스 TYPE 주소다.</summary>
    public UIntBox? SharedProcessType { get; set; }
    /// <summary>실제 현재 원천 DWORD 주소다.</summary>
    public UIntBox? SharedSource { get; set; }
    /// <summary>등록 앞의 현재 TYPE을 반환한다.</summary>
    public uint ReadType() => SharedProcessType?.Value ?? ProcessType;
    /// <summary>공통 부착 뒤의 현재 원천을 반환한다.</summary>
    public uint ReadSource() => SharedSource?.Value ?? Source;
}

/// <summary>선택된 확보·색 계산·진단 경계다.</summary>
public sealed record EvilRayLifetimeHooks
{
    /// <summary>입자 또는 색 객체의 확보 바이트다.</summary>
    public Func<uint, bool>? Reserve { get; init; }
    /// <summary>첫 공유 색 객체를 만든다.</summary>
    public Func<uint>? CreatePalette { get; init; }
    /// <summary>선택한 색 객체에 실제 색을 채운다.</summary>
    public Action<uint>? BuildPalette { get; init; }
    /// <summary>원문 중단 진단이며 정상 복귀가 가능하다.</summary>
    public Action<string, string, uint>? Assertion { get; init; }
}

/// <summary>원문에서 구별하는 두 반납 대상이다.</summary>
public enum EvilRayRelease
{
    /// <summary>입자 배열이다.</summary>
    Particles,
    /// <summary>선택된 표시 객체다.</summary>
    Object,
}

/// <summary>같은 표시 등록과 현재 전역을 사용하는 생성·중단·소멸이다.</summary>
public sealed class RawEvilRayLifetime
{
    /// <summary>같은 실제 표시 등록 목록이다.</summary>
    private readonly RawRenderRegistry _registry;
    /// <summary>현재 TYPE·원천과 공유 색 owner다.</summary>
    private readonly EvilRayLifetimeState _state;
    /// <summary>선택된 외부 효과의 함수 사본이다.</summary>
    private readonly EvilRayLifetimeHooks _hooks;
    /// <summary>첫 효과 전에 같은 PATCH 풀과 목록을 확인한다.</summary>
    public RawEvilRayLifetime(RawSidPool pool, RawRenderRegistry registry, EvilRayLifetimeState state, EvilRayLifetimeHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(registry); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || !ReferenceEquals(pool, registry.Pool)) throw new ArgumentException("EvilRay 실제 생성 월드/판본 오류");
        _registry = registry; _state = state; _hooks = hooks with { };
    }
    /// <summary>등록 앞 TYPE와 부착 뒤 원천을 읽고 50입자·공유 3색을 순서대로 준비한다.</summary>
    public void Initialize(EvilRayFields fields, uint token, int parent)
    {
        ArgumentNullException.ThrowIfNull(fields); uint type = _state.ReadType(); _registry.Construct(fields.Registration, token, parent, type);
        fields.Particles = []; fields.Total = 0; fields.LastTime = fields.Elapsed = 0; fields.First = false; fields.NextEmission = 0; fields.Source = _state.ReadSource(); fields.Stopping = 0;
        Func<uint, bool> reserve = _hooks.Reserve ?? throw new InvalidOperationException("EvilRay 입자 확보 장치 미연결");
        if (!reserve(1200)) throw new OutOfMemoryException(); fields.Particles = new FieryTailParticle[50];
        if (_state.Palette == 0)
        {
            reserve = _hooks.Reserve ?? throw new InvalidOperationException("EvilRay 공유 객체 확보 장치 미연결");
            if (!reserve(8)) throw new OutOfMemoryException();
            Func<uint> create = _hooks.CreatePalette ?? throw new InvalidOperationException("EvilRay 공유 객체 생성 장치 미연결"); _state.Palette = create();
            if (_state.Palette == 0) throw new OutOfMemoryException();
            Action<uint> build = _hooks.BuildPalette ?? throw new InvalidOperationException("EvilRay 공유 색 계산 장치 미연결"); build(_state.Palette);
        }
    }
    /// <summary>mode3만 중단하고 그 외와 중복 중단은 원문 진단 후 복귀한다.</summary>
    public void Stop(EvilRayFields fields, uint mode)
    {
        ArgumentNullException.ThrowIfNull(fields);
        if (mode != 3 || fields.Stopping != 0)
        {
            Action<string, string, uint> assertion = _hooks.Assertion ?? throw new InvalidOperationException("EvilRay 중단 진단 장치 미연결");
            assertion(mode != 3 ? "false" : "stopping == false", @".\Evilray.cpp", mode != 3 ? 0x4eu : 0x48u);
            if (mode != 3) return;
        }
        fields.Stopping = 1;
    }
    /// <summary>입자·공통 목록·선택 객체 순서로 반납하고 공유 색은 유지한다.</summary>
    public void Destroy(EvilRayFields fields, uint flags, Action<EvilRayRelease> release)
    {
        ArgumentNullException.ThrowIfNull(fields); ArgumentNullException.ThrowIfNull(release);
        if (fields.Particles.Length != 0) { release(EvilRayRelease.Particles); fields.Particles = []; }
        _registry.Destroy(fields.Registration); if ((flags & 1) != 0) release(EvilRayRelease.Object);
    }
}
