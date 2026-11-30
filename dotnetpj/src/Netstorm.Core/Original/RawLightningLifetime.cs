// cpppj/src/o/RawLightningLifetime.cpp의 생성 접두·공유 색·경로/입자 반납 순서를 보존한다.
namespace Netstorm.Core.Original;

/// <summary>0055a758의 월드 공유 색 객체이며 개별 빔의 소멸로 반납하지 않는다.</summary>
public sealed class LightningLifetimeState
{
    /// <summary>최초 생성 시 기록하는 실제 비영 색 객체 토큰이다.</summary>
    public uint Palette { get; set; }
}
/// <summary>입자·색 객체·경로의 실제 확보와 색 구성 경계다.</summary>
public sealed class LightningLifetimeHooks
{
    /// <summary>원문 입자2880·색 객체8·경로64BYTE 요청을 받는다.</summary>
    public Func<uint, bool>? Reserve { get; set; }
    /// <summary>빈 공유 색 객체를 만들고 비영 토큰을 돌려준다.</summary>
    public Func<uint>? CreatePalette { get; set; }
    /// <summary>같은 실제 색 객체에 원본8+3색을 구성한다.</summary>
    public Action<uint>? BuildPalette { get; set; }
    /// <summary>현재 함수 사본을 보관하며 캡처한 owner 수명은 빌린다.</summary>
    internal LightningLifetimeHooks Copy() => new() { Reserve = Reserve, CreatePalette = CreatePalette, BuildPalette = BuildPalette };
}
/// <summary>원문 소멸자가 구별하는 반납 대상이며 공유 팔레트는 포함하지 않는다.</summary>
public enum LightningRelease
{
    /// <summary>현재64BYTE 경로 저장소다.</summary>
    Path,
    /// <summary>용량 전체의 입자 저장소다.</summary>
    Particles,
    /// <summary>flags bit0일 때만 반납하는 빔 객체다.</summary>
    Object,
}
/// <summary>같은 풀/표시 목록을 사용하는 원문 빔 생성/소멸 본체다.</summary>
public sealed class RawLightningLifetime
{
    /// <summary>원본 실제 빔 프로세스 TYPE다.</summary>
    private const uint ProcessType = 19;
    /// <summary>원본 고정 입자 용량이다.</summary>
    private const int ParticleCount = 120;
    /// <summary>원본24BYTE 입자 stride다.</summary>
    private const uint ParticleBytes = 24;
    /// <summary>공유 색 객체의 원본 확보량이다.</summary>
    private const uint PaletteBytes = 8;
    /// <summary>경로 이미지의 원본 확보량이다.</summary>
    private const uint PathBytes = 64;
    /// <summary>원문 생성자의 실제 표시 깊이다.</summary>
    private const int Depth = -25;
    /// <summary>거리×원문0050c264 float 흔들림 배율이다.</summary>
    private static readonly float JitterScale = BitConverter.UInt32BitsToSingle(0x3ccccccd);
    /// <summary>부착 콜백 뒤 현재 부모 head를 읽는 같은 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>다른 효과도 공유하는 실제 표시 등록소다.</summary>
    private readonly RawRenderRegistry _registry;
    /// <summary>같은 현재 부모/대상의 경로 생성 본체다.</summary>
    private readonly RawLightningPath _path;
    /// <summary>최초/재사용을 제어하는 월드 공유 상태다.</summary>
    private readonly LightningLifetimeState _state;
    /// <summary>확보/색 구성 장치의 함수 사본이다.</summary>
    private readonly LightningLifetimeHooks _hooks;
    /// <summary>판본·같은 풀·필수 확보 장치를 등록 전에 확인한다.</summary>
    public RawLightningLifetime(RawSidPool pool, RawRenderRegistry registry, RawLightningPath path, LightningLifetimeState state, LightningLifetimeHooks hooks)
    {
        if (pool.Edition != OriginalEdition.Patch1078 || !ReferenceEquals(pool, registry.Pool) || hooks.Reserve is null) throw new ArgumentException("빔 생성 월드/확보 경계 오류");
        _pool = pool; _registry = registry; _path = path; _state = state; _hooks = hooks.Copy();
    }
    /// <summary>공통 등록/실제 부착 뒤 입자·첫 공유 색·깊이·경로 확보를 원문 순서로 실행한다.</summary>
    private void InitializeBase(LightningFrameFields fields, uint token, int parent)
    {
        _registry.Construct(fields.Registration, token, parent, ProcessType);
        fields.Particles.Values = []; fields.Particles.Total = 0; fields.Particles.Owner = token; fields.LastTime = fields.Elapsed = 0; fields.First = false;
        if (!_hooks.Reserve!(ParticleCount * ParticleBytes)) throw new OutOfMemoryException(); fields.Particles.Values = new LightningParticle[ParticleCount]; fields.FirstLive = 0;
        if (_state.Palette == 0)
        {
            if (_hooks.CreatePalette is null || _hooks.BuildPalette is null) throw new InvalidOperationException("빔 첫 공유 색 경계 누락");
            if (!_hooks.Reserve!(PaletteBytes)) throw new OutOfMemoryException(); _state.Palette = _hooks.CreatePalette(); if (_state.Palette == 0) throw new OutOfMemoryException(); _hooks.BuildPalette(_state.Palette);
        }
        fields.Palette = _state.Palette; fields.Registration.ZOrder = Depth; if (!_hooks.Reserve!(PathBytes)) throw new OutOfMemoryException(); fields.PathAllocated = true;
    }
    /// <summary>00471d90: 실제 부착 뒤의 현재 부모로 경로/흔들림을 만들고 파일명을 저장한다.</summary>
    public void Initialize(LightningFrameFields fields, uint token, int parent, int target, string? sound)
    {
        InitializeBase(fields, token, parent); if ((uint)fields.Registration.Parent > 65535) throw new ArgumentOutOfRangeException(nameof(fields), "빔 생성 현재 부모 SID 오류");
        int current = fields.Registration.Parent; ReadOnlySpan<byte> raw = _pool.Slot(current); if (raw[6] == 0 && raw[7] == 0) throw new InvalidOperationException("빔 생성 현재 부모 head 원본 assert");
        _path.Initialize(fields.Path, current, target, token); fields.Jitter = (float)((double)fields.Path.Float(24) * JitterScale); fields.Sound = sound;
    }
    /// <summary>00471e70: 직접 좌표 경로를 만들며 수명0일 때만 원문 기본2를 유지한다.</summary>
    public void InitializePoints(LightningFrameFields fields, uint token, int parent, (float X, float Y) from, (float X, float Y) to, float life, string? sound)
    {
        InitializeBase(fields, token, parent); _path.InitializePoints(fields.Path, from, to, token); fields.Jitter = (float)((double)fields.Path.Float(24) * JitterScale);
        if (life != 0) fields.Path.Float(32, life); fields.Sound = sound;
    }
    /// <summary>경로→입자→공통 등록/base→선택 객체 순서이며 raw 포인터/개수 의미는 지우지 않는다.</summary>
    public void Destroy(LightningFrameFields fields, uint flags, Action<LightningRelease> release)
    {
        ArgumentNullException.ThrowIfNull(release); if (fields.PathAllocated) release(LightningRelease.Path);
        if (fields.Particles.Values.Length != 0) { release(LightningRelease.Particles); fields.Particles.Values = []; }
        _registry.Destroy(fields.Registration); if ((flags & 1) != 0) release(LightningRelease.Object);
    }
}
