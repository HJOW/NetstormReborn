using Netstorm.Core.Original;

// RawCampaignParticles.cpp의 빔/ScreenBolt를 같은 Session의 Host/난수/표시 목록에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 실제 풀·중심·카메라와 같은 빔 표시 수명을 소유하는 세션 장치다.</summary>
public sealed partial class HostSession
{
    /// <summary>다른 효과와 같은 표시 목록을 빌리는 실제 process19 관리자다.</summary>
    private LightningVisualSystem? _worldLightning;
    /// <summary>같은 월드 수명 동안 공유하는0055a758 색 객체다.</summary>
    private readonly LightningLifetimeState _worldLightningLifetime = new();
    /// <summary>반납 뒤 저장된 세션에서 이전 표시 관리자를 다시 빌리지 못하게 한다.</summary>
    public LightningVisualSystem WorldLightning
    {
        get { RequireWorldEffectLifetime(); return _worldLightning ?? throw new InvalidOperationException("실제 빔 표시 장치 미설치"); }
    }
    /// <summary>실제 외부 색·선/음향만 공급받고 같은 현재 풀/TYPE/Host/중심을 고정한다.</summary>
    public LightningVisualSystem BuildLightningWorldDevices(LightningFrameState frame, LightningSystemHooks devices)
    {
        ArgumentNullException.ThrowIfNull(frame); ArgumentNullException.ThrowIfNull(devices); RequireWorldEffectLifetime();
        if (_worldLightning is not null) throw new InvalidOperationException("실제 빔 표시 중복 설치");
        RenderProcessSystem rendering = WorldRendering; frame.PixelScaleX = rendering.State.ScaleX; frame.PixelScaleY = rendering.State.ScaleY;
        var actual = new LightningSystemHooks
        {
            Lifetime = devices.Lifetime, Frame = devices.Frame, Release = devices.Release,
            // 원문처럼 같은 세션의 이웃 탐색기에서 현재 발자국 중심을 읽는다.
            Center = sid => { RequireWorldEffectLifetime(); float[] point = (_islandNeighbors ?? throw new InvalidOperationException("실제 이웃 중심 미연결")).Center(sid); return (point[0], point[1]); },
        };
        var system = new LightningVisualSystem(rendering, Game, _worldLightningLifetime, frame, actual); _worldLightning = system; return system;
    }
    /// <summary>현재 표적 raw의 조기 반환과 실제 객체 확보 실패 null을 구별한다.</summary>
    public LightningCreateResult<LightningVisualProcess> AddWorldLightning(ushort parent, ushort target, string? sound)
    {
        LightningVisualSystem system = WorldLightning;
        return RawLightningCreate.Create(Pool, parent, target, sound, (source, victim, name) =>
        {
            try { return system.Add(source, victim, name); } catch (OutOfMemoryException) { return null; }
        });
    }
    /// <summary>현재 공통 카메라 snapshot을 읽고 signed 정수 감김 뒤 실제 직접좌표 생성자를 실행한다.</summary>
    public LightningVisualProcess? AddWorldScreenBolt(ushort parent, (int X, int Y) from, (int X, int Y) to, float life)
    {
        LightningVisualSystem system = WorldLightning; var camera = Gameplay.Camera.Snapshot;
        return RawLightningCreate.CreateAtScreen<LightningVisualProcess>(parent, from, to, life, camera.Pixels[0], camera.Pixels[1], (source, first, last, duration, name) =>
        {
            try { return system.AddAtScreen(source, first, last, duration, name); } catch (OutOfMemoryException) { return null; }
        });
    }
    /// <summary>외부 색/출력과 공통 목록이 살아 있을 때 실제 빔 Form을 먼저 반납한다.</summary>
    public void ReleaseLightningWorld()
    {
        EnsureRuntimeCanRelease(); ReleaseEvilRayWorld(); ReleaseSmokeWorld(); ReleaseFieryTailWorld(); _worldLightning?.Dispose(); _worldLightning = null; _worldLightningLifetime.Palette = 0;
    }
}
