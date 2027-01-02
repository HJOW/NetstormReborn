using System.Buffers.Binary;
using Netstorm.Client.Audio;
using Netstorm.Core.Original;

// cpppj/src/client/RawCampaignParticles.cpp의 불꽃과 Streak를 같은 세션에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>공통 표시·Kernel과 현재 TYPE 및 빔 색 owner를 빌리는 실제 세션 장치다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 공통 표시 목록의 불꽃 관리자다.</summary>
    private FieryTailVisualSystem? _worldFieryTail;
    /// <summary>같은 공통 표시 목록의 건설 Streak 관리자다.</summary>
    private FieryTailVisualSystem? _worldStreak;
    /// <summary>불꽃 파생과 같은 월드 수명 동안 유지되는 독립 색 owner다.</summary>
    private readonly FieryTailLifetimeState _worldFieryTailLifetime = new();
    /// <summary>Streak가 빔과 공유할 색과 현재 TYPE owner다.</summary>
    private readonly FieryTailLifetimeState _worldStreakLifetime = new();
    /// <summary>현재 세션과 부모 수명이 유효할 때 실제 불꽃 관리자를 반환한다.</summary>
    public FieryTailVisualSystem WorldFieryTail
    {
        get { RequireWorldEffectLifetime(); return _worldFieryTail ?? throw new InvalidOperationException("실제 불꽃 표시 장치 미설치"); }
    }
    /// <summary>현재 세션과 부모 수명이 유효할 때 실제 Streak 관리자를 반환한다.</summary>
    public FieryTailVisualSystem WorldStreak
    {
        get { RequireWorldEffectLifetime(); return _worldStreak ?? throw new InvalidOperationException("실제 Streak 표시 장치 미설치"); }
    }
    /// <summary>두 변형을 같은 목록·난수·현재 TYPE 및 빔 색 owner에 원자적으로 설치한다.</summary>
    public void BuildFieryTailWorldDevices(FieryTailFrameState frame, FieryTailFramePalette fieryPalette, FieryTailFramePalette streakPalette, FieryTailSystemHooks fieryDevices, FieryTailLifetimeHooks streakLifetime)
    {
        ArgumentNullException.ThrowIfNull(frame); ArgumentNullException.ThrowIfNull(fieryPalette); ArgumentNullException.ThrowIfNull(streakPalette); ArgumentNullException.ThrowIfNull(fieryDevices); ArgumentNullException.ThrowIfNull(streakLifetime); RequireWorldEffectLifetime();
        if (_worldFieryTail is not null || _worldStreak is not null) throw new InvalidOperationException("실제 불꽃/Streak 중복 설치");
        _ = WorldLightning; RenderProcessSystem rendering = WorldRendering; frame.PixelScaleX = rendering.State.ScaleX; frame.PixelScaleY = rendering.State.ScaleY;
        _worldFieryTailLifetime.SharedProcessType = GameAux.FieryTailProcessTypeBox; _worldStreakLifetime.SharedProcessType = GameAux.StreakProcessTypeBox; _worldStreakLifetime.SharedPalette = _worldLightningLifetime;
        var fiery = new FieryTailSystemHooks { Lifetime = fieryDevices.Lifetime, Frame = fieryDevices.Frame, Release = fieryDevices.Release, Endpoint = FieryTailEndpoint };
        var streak = new FieryTailSystemHooks { Lifetime = streakLifetime, Frame = fieryDevices.Frame, Release = fieryDevices.Release, Endpoint = FieryTailEndpoint };
        FieryTailVisualSystem first = new(rendering, Game, _worldFieryTailLifetime, frame, fieryPalette, fiery);
        try
        {
            _worldStreak = new(rendering, Game, _worldStreakLifetime, frame, streakPalette, streak, FieryTailVariant.Streak); _worldFieryTail = first;
            _surfaceStorage?.BindTeleportPostPop(TeleportPostPopPrefix);
            // 이미 생성된 공통 후처리들도 같은 현재 세션 함수를 사용한다.
            foreach (WeakReference<RawPostPop> reference in _runtimePostPops) if (reference.TryGetTarget(out RawPostPop? body)) body.SetTeleportPrefix(TeleportPostPopPrefix);
        }
        catch { first.Dispose(); throw; }
    }
    /// <summary>현재 TYPE의 생성 함수 주소를 선택해 같은 부모에 실제 표시를 붙인다.</summary>
    private void TeleportPostPopPrefix(int sid, uint flags)
    {
        RequireWorldEffectLifetime(); if ((flags & 1) == 0) return; uint type = GameAux.StreakProcessTypeBox.Value;
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? _surfaceStorage?.Types ?? throw new InvalidOperationException("Teleport 현재 TYPE 표 미연결");
        if (type >= types.Count) throw new ArgumentOutOfRangeException(nameof(type), "Teleport 현재 TYPE 물리 범위 오류"); uint address = types[(int)type].ConstructorAddress;
        if (address == 0x458760) { _ = AddWorldStreak(sid); return; }
        if (address == 0x458700) { _ = AddWorldFieryTail(sid); return; }
        if (address == 0x4536a0) { _ = AddWorldEvilRay(sid); return; }
        uint form = address switch { 0x4ae760 => 1u, 0x4ae3d0 => 2u, 0x4ae9f0 => 3u, 0x4aea40 => 6u, _ => 0u };
        if (form != 0) { new RawSquidForms(Pool).ConstructVtableAt(form, sid); return; }
        if (address is 0x470b00 or 0x487ef0)
        {
            RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("Teleport 생성자의 실제 진단 장치 미연결");
            storage.AssertDisplay("0", address == 0x470b00 ? @".\Kaboom.cpp" : @".\Particle.cpp", address == 0x470b00 ? 0xbcu : 0x1b0u); return;
        }
        // 원본 전역은 TYPE 12로 고정되어 나머지 생성자는 실제 경로에서 도달하지 않는다.
        throw new InvalidOperationException($"Teleport 현재 생성 함수 미복원: 0x{address:x8}");
    }
    /// <summary>현재 부모 raw와 같은 카메라 snapshot을 원본 화면점 계산에 전달한다.</summary>
    private (int X, int Y) FieryTailEndpoint(int sid)
    {
        RequireWorldEffectLifetime(); ReadOnlySpan<byte> raw = Pool.Slot(sid); var camera = Gameplay.Camera.Snapshot;
        SoundPoint point = SoundGeometry.ToScreen(new(EffectCamera?.X ?? camera.Pixels[0], EffectCamera?.Y ?? camera.Pixels[1], 0, 0, 0, 0), BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..])); return (point.X, point.Y);
    }
    /// <summary>현재 불꽃을 만들고 실제 확보 실패에만 원본 NULL을 반환한다.</summary>
    public FieryTailVisualProcess? AddWorldFieryTail(int parent)
    {
        FieryTailVisualSystem system = WorldFieryTail; try { return system.Add(parent); } catch (OutOfMemoryException) { return null; }
    }
    /// <summary>현재 Streak를 만들고 실제 확보 실패에만 원본 NULL을 반환한다.</summary>
    public FieryTailVisualProcess? AddWorldStreak(int parent)
    {
        FieryTailVisualSystem system = WorldStreak; try { return system.Add(parent); } catch (OutOfMemoryException) { return null; }
    }
    /// <summary>공통 표시와 빔 색이 살아 있을 때 두 효과 Form을 먼저 반납한다.</summary>
    public void ReleaseFieryTailWorld()
    {
        EnsureRuntimeCanRelease(); _surfaceStorage?.BindTeleportPostPop(null);
        // 반납한 세션의 콜백을 기존 약한 후처리 장부에서 제거한다.
        foreach (WeakReference<RawPostPop> reference in _runtimePostPops) if (reference.TryGetTarget(out RawPostPop? body)) body.SetTeleportPrefix(null);
        _worldStreak?.Dispose(); _worldStreak = null; _worldFieryTail?.Dispose(); _worldFieryTail = null; _worldFieryTailLifetime.Palette = 0;
    }
}
