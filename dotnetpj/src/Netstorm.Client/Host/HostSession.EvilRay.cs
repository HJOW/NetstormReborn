using Netstorm.Core.Original;

// 같은 실제 표시 목록과 장기 현재 TYPE·원천을 EvilRay에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>세션이 현재 실제 EvilRay 관리자의 수명을 소유한다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 공통 목록의 현재 EvilRay 관리자다.</summary>
    private EvilRayVisualSystem? _worldEvilRay;
    /// <summary>현재 세션과 같은 장기 TYPE·원천을 빌리는 색 상태다.</summary>
    private readonly EvilRayLifetimeState _worldEvilRayLifetime = new();
    /// <summary>현재 World의 실제 관리자를 반환하며 반납 뒤 거부한다.</summary>
    public EvilRayVisualSystem WorldEvilRay
    {
        get { RequireWorldEffectLifetime(); return _worldEvilRay ?? throw new InvalidOperationException("실제 EvilRay 표시 장치 미설치"); }
    }
    /// <summary>실제 시청각 장치와 같은 공통 Host·현재 TYPE/원천을 첫 생성 전에 연결한다.</summary>
    public void BuildEvilRayWorldDevices(FieryTailFrameState frame, FieryTailFramePalette palette, EvilRaySystemHooks devices)
    {
        ArgumentNullException.ThrowIfNull(frame); ArgumentNullException.ThrowIfNull(palette); ArgumentNullException.ThrowIfNull(devices); RequireWorldEffectLifetime();
        if (_worldEvilRay is not null) throw new InvalidOperationException("실제 EvilRay 표시 중복 설치");
        RenderProcessSystem rendering = WorldRendering; frame.PixelScaleX = rendering.State.ScaleX; frame.PixelScaleY = rendering.State.ScaleY;
        _worldEvilRayLifetime.SharedProcessType = GameAux.EvilRayProcessTypeBox; _worldEvilRayLifetime.SharedSource = GameAux.ParticleSourceBox;
        _worldEvilRay = new(rendering, _worldEvilRayLifetime, frame, palette, devices);
    }
    /// <summary>원본 확보 실패의 NULL만 소비자에게 반환한다.</summary>
    public EvilRayVisualProcess? AddWorldEvilRay(int parent)
    {
        EvilRayVisualSystem system = WorldEvilRay; try { return system.Add(parent); } catch (OutOfMemoryException) { return null; }
    }
    /// <summary>외부 시청각 장치가 살아 있을 때 실제 Form과 부모0 표시를 먼저 반납한다.</summary>
    public void ReleaseEvilRayWorld()
    {
        EnsureRuntimeCanRelease(); _worldEvilRay?.Dispose(); _worldEvilRay = null; _worldEvilRayLifetime.Palette = 0;
    }
}
