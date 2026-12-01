// 불꽃과 건설 Streak의 공통 등록·입자 확보·공유 색·반납 순서를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>같은 프레임을 사용하지만 생성 필드가 다른 원본 두 종류다.</summary>
public enum FieryTailVariant
{
    /// <summary>수명4와 깊이 -25의 불꽃이다.</summary>
    Fiery,
    /// <summary>수명2·높이 -8·깊이 -20의 건설 Streak다.</summary>
    Streak,
}

/// <summary>원본 24바이트 입자이며 사용하지 않는 필드도 보존한다.</summary>
public struct FieryTailParticle
{
    /// <summary>현재 가로 픽셀 좌표다.</summary>
    public float X;
    /// <summary>현재 세로 픽셀 좌표다.</summary>
    public float Y;
    /// <summary>공통 입자의 가로 속도다.</summary>
    public float VelocityX;
    /// <summary>공통 입자의 세로 속도다.</summary>
    public float VelocityY;
    /// <summary>현재 남은 수명이다.</summary>
    public float Life;
    /// <summary>프레임이 건드리지 않는 마지막 DWORD다.</summary>
    public uint Spare;
}

/// <summary>공통 등록과 입자 시간·파생 표시 필드의 실제 소유자다.</summary>
public sealed class FieryTailFrameFields
{
    /// <summary>동일 표시 목록과 부모/Form 등록이다.</summary>
    public RenderProcessFields Registration { get; } = new();
    /// <summary>원본 용량 전체 입자 배열이다.</summary>
    public FieryTailParticle[] Particles { get; set; } = [];
    /// <summary>현재 사용한 꼬리 수다.</summary>
    public int Total { get; set; }
    /// <summary>이전 게임 시각이다.</summary>
    public double LastTime { get; set; }
    /// <summary>누적 시간이다.</summary>
    public double Elapsed { get; set; }
    /// <summary>현재 단정도 시간 조각이며 생성자는 보존한다.</summary>
    public float Delta { get; set; }
    /// <summary>배율을 적용한 시간 조각이며 생성자는 보존한다.</summary>
    public float ScaledDelta { get; set; }
    /// <summary>최초 입자 생성 여부다.</summary>
    public bool First { get; set; }
    /// <summary>월드가 소유하는 색 객체 토큰이다.</summary>
    public uint Palette { get; set; }
    /// <summary>원본 입자의 최대 수명이다.</summary>
    public int MaximumLife { get; set; } = 4;
    /// <summary>직전 부모의 가로 픽셀 좌표다.</summary>
    public float PreviousX { get; set; }
    /// <summary>직전 부모의 세로 픽셀 좌표다.</summary>
    public float PreviousY { get; set; }
    /// <summary>입자 방출과 선 끝의 정수 보정이다.</summary>
    public int Offset { get; set; }
}

/// <summary>월드가 소유하는 불꽃 색 또는 빔과 공유하는 Streak 색 상태다.</summary>
public sealed class FieryTailLifetimeState
{
    /// <summary>독립 불꽃 색 객체 토큰이다.</summary>
    public uint Palette { get; set; }
    /// <summary>있으면 같은 빔 색 owner를 사본 없이 읽고 쓴다.</summary>
    public LightningLifetimeState? SharedPalette { get; set; }
    /// <summary>생성 시 등록 전에 읽는 실제 프로세스 TYPE owner다.</summary>
    public UIntBox? SharedProcessType { get; set; }
    /// <summary>같은 공유 owner 또는 독립 색 토큰을 선택한다.</summary>
    public uint CurrentPalette { get => SharedPalette?.Palette ?? Palette; set { if (SharedPalette is { } shared) shared.Palette = value; else Palette = value; } }
}

/// <summary>원본 확보량과 색 객체 구성의 실제 하위 경계다.</summary>
public sealed record FieryTailLifetimeHooks
{
    /// <summary>입자2880바이트 또는 공유 색 객체8바이트를 확보한다.</summary>
    public Func<uint, bool>? Reserve { get; init; }
    /// <summary>첫 빈 색 객체의 비영 토큰을 만든다.</summary>
    public Func<uint>? CreatePalette { get; init; }
    /// <summary>같은 토큰의 실제 색 띠를 구성한다.</summary>
    public Action<uint>? BuildPalette { get; init; }
}

/// <summary>원문 파생 소멸자가 구별하는 반납 대상이다.</summary>
public enum FieryTailRelease
{
    /// <summary>현재 입자 배열이다.</summary>
    Particles,
    /// <summary>flags bit0에서 선택되는 표시 객체다.</summary>
    Object,
}

/// <summary>같은 표시 등록·부모·색 owner를 쓰는 원문 생성과 소멸이다.</summary>
public sealed class RawFieryTailLifetime
{
    /// <summary>원본 고정 입자 수다.</summary>
    private const int ParticleCount = 120;
    /// <summary>입자 한 개의 원본 바이트 수다.</summary>
    private const uint ParticleBytes = 24;
    /// <summary>같은 실제 표시 등록 목록이다.</summary>
    private readonly RawRenderRegistry _registry;
    /// <summary>공유 색과 현재 TYPE owner다.</summary>
    private readonly FieryTailLifetimeState _state;
    /// <summary>현재 확보와 색 구성 함수 사본이다.</summary>
    private readonly FieryTailLifetimeHooks _hooks;
    /// <summary>두 원본 파생 생성자 구별이다.</summary>
    private readonly FieryTailVariant _variant;
    /// <summary>첫 등록 전에 PATCH와 동일 풀 및 확보 장치를 확인한다.</summary>
    public RawFieryTailLifetime(RawSidPool pool, RawRenderRegistry registry, FieryTailLifetimeState state, FieryTailLifetimeHooks hooks, FieryTailVariant variant = FieryTailVariant.Fiery)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(registry); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || !ReferenceEquals(pool, registry.Pool) || hooks.Reserve is null) throw new ArgumentException("Fiery Tail 실제 생성 월드/확보 경계 오류");
        _registry = registry; _state = state; _hooks = hooks with { }; _variant = variant;
    }
    /// <summary>현재 TYPE를 먼저 고정하고 등록→입자→공유 색→파생 필드 순서로 초기화한다.</summary>
    public void Initialize(FieryTailFrameFields fields, uint token, int parent)
    {
        ArgumentNullException.ThrowIfNull(fields); bool streak = _variant == FieryTailVariant.Streak; uint type = _state.SharedProcessType?.Value ?? (streak ? 12u : 11u);
        _registry.Construct(fields.Registration, token, parent, type); fields.Particles = []; fields.Total = 0; fields.LastTime = fields.Elapsed = 0; fields.First = false; fields.PreviousX = fields.PreviousY = 0;
        if (!_hooks.Reserve!(ParticleCount * ParticleBytes)) throw new OutOfMemoryException(); fields.Particles = new FieryTailParticle[ParticleCount];
        LightningLifetimeState? paletteOwner = _state.SharedPalette;
        // 원문 참조가 확보한 같은 색 owner를 이후 콜백이 바꾸어도 현재 생성 동안 유지한다.
        uint ReadPalette() => paletteOwner?.Palette ?? _state.Palette;
        // 첫 생성 결과를 같은 색 owner에 기록한다.
        void WritePalette(uint value) { if (paletteOwner is null) _state.Palette = value; else paletteOwner.Palette = value; }
        if (ReadPalette() == 0)
        {
            if (_hooks.CreatePalette is null || _hooks.BuildPalette is null) throw new InvalidOperationException("Fiery Tail 첫 공유 색 경계 누락");
            if (!_hooks.Reserve(8)) throw new OutOfMemoryException(); WritePalette(_hooks.CreatePalette()); if (ReadPalette() == 0) throw new OutOfMemoryException(); _hooks.BuildPalette(ReadPalette());
        }
        fields.MaximumLife = streak ? 2 : 4; fields.Palette = ReadPalette(); fields.Offset = streak ? -8 : 0; fields.Registration.ZOrder = streak ? -20 : -25;
    }
    /// <summary>입자→공통 등록→선택 객체 순서로 반납하고 공유 색은 유지한다.</summary>
    public void Destroy(FieryTailFrameFields fields, uint flags, Action<FieryTailRelease> release)
    {
        ArgumentNullException.ThrowIfNull(fields); ArgumentNullException.ThrowIfNull(release);
        if (fields.Particles.Length != 0) { release(FieryTailRelease.Particles); fields.Particles = []; }
        _registry.Destroy(fields.Registration); if ((flags & 1) != 0) release(FieryTailRelease.Object);
    }
}
