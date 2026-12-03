using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 같은 실제 Client의 장면 선행·표식·이름표·카메라를 하나로 조립한다.
namespace Netstorm.Client;

/// <summary>메타 장면 전체를 현재 Session과 선택된 표시 뷰로 실행한다.</summary>
public sealed class ClientMetaSceneDevices
{
    /// <summary>같은 장기 Pool과 Gameplay다.</summary>
    private readonly ClientSurfaceGlobals _surface;
    /// <summary>같은 현재 CS·투영이다.</summary>
    private readonly ClientChallengeGlobals _challenge;
    /// <summary>같은 현재 구역·예약이다.</summary>
    private readonly ClientLocalStateGlobals _local;
    /// <summary>같은 현재 자기 구역이다.</summary>
    private readonly ClientNsInfoGlobals _nsInfo;
    /// <summary>같은 장기 배경 다시 그리기다.</summary>
    private readonly ClientKencloudGlobals _cloud;
    /// <summary>같은 Client의 현재 게임 난수다.</summary>
    private readonly ClientRandomGlobals _random;
    /// <summary>같은 트리의 실제 이름표 소유자다.</summary>
    private readonly ClientMetaSceneLabelDevices _labels;
    /// <summary>현재 UI 트리다.</summary>
    private readonly Func<GumpButtonTree> _tree;
    /// <summary>현재 한 줄·다중 줄 문자 장치다.</summary>
    private readonly Func<HostHtmlText> _text;
    /// <summary>현재 화면이다.</summary>
    private readonly Func<Screen> _screen;
    /// <summary>현재 지도 뷰다.</summary>
    private readonly Func<MetaProjectionView> _view;
    /// <summary>현재 Renderer다.</summary>
    private readonly Func<Renderer> _renderer;
    /// <summary>현재 표시 바이트로 변환한 번역이다.</summary>
    private readonly Func<string, string> _translate;
    /// <summary>현재 실제 카메라 고향·즉시 적용이다.</summary>
    private readonly Action _resetCamera;

    /// <summary>장기 소유자와 현재 장치 조회만 보관한다.</summary>
    public ClientMetaSceneDevices(ClientSurfaceGlobals surface, ClientChallengeGlobals challenge, ClientLocalStateGlobals local,
        ClientNsInfoGlobals nsInfo, ClientKencloudGlobals cloud, ClientRandomGlobals random, ClientMetaSceneLabelDevices labels,
        Func<GumpButtonTree> tree, Func<HostHtmlText> text, Func<Screen> screen, Func<MetaProjectionView> view,
        Func<Renderer> renderer, Func<string, string> translate, Action resetCamera)
    {
        _surface = surface ?? throw new ArgumentNullException(nameof(surface)); _challenge = challenge ?? throw new ArgumentNullException(nameof(challenge));
        _local = local ?? throw new ArgumentNullException(nameof(local)); _nsInfo = nsInfo ?? throw new ArgumentNullException(nameof(nsInfo));
        _cloud = cloud ?? throw new ArgumentNullException(nameof(cloud)); _random = random ?? throw new ArgumentNullException(nameof(random));
        _labels = labels ?? throw new ArgumentNullException(nameof(labels)); _tree = tree ?? throw new ArgumentNullException(nameof(tree));
        _text = text ?? throw new ArgumentNullException(nameof(text)); _screen = screen ?? throw new ArgumentNullException(nameof(screen));
        _view = view ?? throw new ArgumentNullException(nameof(view)); _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
        _translate = translate ?? throw new ArgumentNullException(nameof(translate)); _resetCamera = resetCamera ?? throw new ArgumentNullException(nameof(resetCamera));
        if (!labels.UsesSurface(surface)) throw new ArgumentException("메타 이름표의 실제 Surface 소유자 불일치", nameof(labels));
        if (!ReferenceEquals(local.Gameplay, surface.Gameplay) || !ReferenceEquals(local, surface.Clock.LocalState))
            throw new ArgumentException("메타 장면의 실제 Client 소유자 불일치", nameof(local));
    }

    /// <summary>부모가 고른 현재 뷰로 실제 선행·표식·이름표 장면을 실행한다.</summary>
    private void Build(MetaProjectionView view)
    {
        var preparation = new ClientMetaScenePreparationDevices(_surface, _challenge, _local, _cloud, _tree, _text, _screen, _translate);
        var markers = new ClientMetaSceneMarkerDevices(_surface, _challenge, _random, () => view, _tree);
        var globals = new NativeMetaSceneGlobals
        {
            Challenge = _challenge, Zones = _local.MetaZoneRecords, View = view,
            GeometryMode = () => _challenge.GeometryMode.Value, ScreenFlags = () => _screen().Flags,
            GlyphType = () => _challenge.ZoneGlyphType, Zone = () => _nsInfo.Zone.Value,
            Target = () => (_surface.Gameplay.Camera.Target.Limits[0], _surface.Gameplay.Camera.Target.Limits[1]), Pending = _local.MetaPending,
        };
        var hooks = new NativeMetaSceneHooks
        {
            Prepare = () => preparation.Prepare(view), Marker = markers.Hooks(),
            Labels = (record, sid, current) => NativeMetaSceneLabels.Apply(record, sid, current.White, current.Green, current.Black,
                () => _tree().Create.Entries[0], _labels.Hooks()),
            Assertion = _surface.Storage.AssertDisplay, ResetCamera = _resetCamera,
        };
        NativeMetaScene.Build(globals, hooks);
    }

    /// <summary>현재 전체 Runtime을 보유한 상태에서 같은 표시 뷰를 준비하고 장면을 만든다.</summary>
    public void BuildCurrent()
    {
        MetaProjectionView view = _view();
        if (_surface.Gameplay.Player.PlayerKnown == 0) { Build(view); return; }
        HostSession session = _surface.Gameplay.RequireSession();
        using IDisposable pin = _surface.Gameplay.PinCurrentRuntime(session);
        if (!ReferenceEquals(session.Pool, _surface.Storage.Pool) || !ReferenceEquals(session.LocalState, _local) || !ReferenceEquals(session.Game, _random.Game)
            || !ReferenceEquals(_cloud.WorldRedrawBox, _surface.WorldRedraw))
            throw new InvalidOperationException("메타 장면의 현재 Session·난수·화면 소유자 불일치");
        var camera = _surface.Gameplay.Camera.Snapshot; ScreenRect viewport = view.Viewport;
        var selected = new SquidDisplayView
        {
            CameraX = camera.Pixels[0], CameraY = camera.Pixels[1], Zoom = unchecked((int)camera.Zoom),
            Viewport = new(viewport.Left, viewport.Top, viewport.Right, viewport.Bottom),
        };
        _surface.Storage.ConfigureCurrentDisplay(selected, new SurfaceDisplayHooks
        {
            Suppressed = () => _renderer().FullRedrawPending,
            Invalidate = (rect, flags) => _renderer().Invalidate(new(rect.Left, rect.Top, rect.Right, rect.Bottom), flags),
        });
        Build(view);
    }
}
