using Netstorm.Client.Audio;
using Netstorm.Client.Display;
using Netstorm.Core.Display;
using Netstorm.Core.Original;

// 현재 카메라를 같은 월드 표시·입자·위치 음향에 순서대로 전달한다.
namespace Netstorm.Client.Host;

/// <summary>CPP GameWorld.SurfaceView의 현재 소유자와 화면 갱신 경계다.</summary>
public static class HostCameraWorldView
{
    /// <summary>메타 Session의 현재 카메라와 지도 영역만 실제 표면 표시기에 전달한다.</summary>
    /// <param name="surface">현재 Client의 실제 표면과 Player다.</param>
    /// <param name="session">현재 공개된 같은 메타 Session이다.</param>
    /// <param name="map">현재 Root가 선택한 지도 경계다.</param>
    /// <param name="renderer">표시 호출 위치에서 현재 Renderer를 조회한다.</param>
    /// <remarks>ClientRendererFrame의 현재 표면 뷰를 사용하며 일반 미션의 연소 장치나 효과를 만들지 않는다.</remarks>
    public static void PublishMetaSurface(ClientSurfaceGlobals surface, HostSession session, ScreenRect map, Func<Renderer> renderer)
    {
        ArgumentNullException.ThrowIfNull(surface); ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(renderer);
        if (!ReferenceEquals(surface.Gameplay.RequireSession(), session) || !ReferenceEquals(session.Pool, surface.Storage.Pool)
            || !ReferenceEquals(session.LocalState, surface.Clock.LocalState))
            throw new InvalidOperationException("메타 카메라 뷰의 현재 Session·표면 소유자 불일치");
        using IDisposable pin = surface.Gameplay.PinCurrentRuntime(session);
        var camera = session.Gameplay.Camera.Snapshot;
        surface.Storage.ConfigureCurrentDisplay(new SquidDisplayView
        {
            CameraX = camera.Pixels[0], CameraY = camera.Pixels[1], Zoom = unchecked((int)camera.Zoom),
            Viewport = new DisplayRect(map.Left, map.Top, map.Right, map.Bottom),
        }, new SurfaceDisplayHooks
        {
            Suppressed = () => renderer().FullRedrawPending,
            Invalidate = (rect, flags) => renderer().Invalidate(new(rect.Left, rect.Top, rect.Right, rect.Bottom), flags),
        });
    }

    /// <summary>같은 실제 Runtime을 보유하고 표면, 효과, 음향 순서로 현재 뷰를 제공한다.</summary>
    /// <param name="surface">현재 Client의 실제 표면과 Player다.</param>
    /// <param name="session">현재 공개된 같은 미션 Session이다.</param>
    /// <param name="map">현재 HUD가 선택한 지도 경계다.</param>
    /// <param name="renderer">호출 위치에서 현재 Renderer를 조회한다.</param>
    /// <param name="particles">같은 현재 카메라의 입자·연소 뷰를 갱신한다.</param>
    /// <param name="sound">현재 카메라와 지도 영역을 위치 음향에 전달한다.</param>
    public static void Publish(ClientSurfaceGlobals surface, HostSession session, ScreenRect map, Func<Renderer> renderer,
        Action<DisplayRect> particles, Action<SoundView> sound)
    {
        ArgumentNullException.ThrowIfNull(surface); ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(renderer); ArgumentNullException.ThrowIfNull(particles); ArgumentNullException.ThrowIfNull(sound);
        if (!ReferenceEquals(surface.Gameplay.RequireSession(), session) || !ReferenceEquals(session.Pool, surface.Storage.Pool)
            || !ReferenceEquals(session.LocalState, surface.Clock.LocalState))
            throw new InvalidOperationException("카메라 뷰의 현재 Session·표면 소유자 불일치");
        using IDisposable pin = surface.Gameplay.PinCurrentRuntime(session);
        var camera = session.Gameplay.Camera.Snapshot;
        var viewport = new DisplayRect(map.Left, map.Top, map.Right, map.Bottom);
        surface.Storage.ConfigureCurrentDisplay(new SquidDisplayView
        {
            CameraX = camera.Pixels[0], CameraY = camera.Pixels[1], Zoom = unchecked((int)camera.Zoom), Viewport = viewport,
        }, new SurfaceDisplayHooks
        {
            Suppressed = () => renderer().FullRedrawPending,
            Invalidate = (rect, flags) => renderer().Invalidate(new(rect.Left, rect.Top, rect.Right, rect.Bottom), flags),
        });
        particles(viewport);
        sound(new SoundView(camera.Pixels[0], camera.Pixels[1], map.Left, map.Top, map.Right, map.Bottom));
    }
}
