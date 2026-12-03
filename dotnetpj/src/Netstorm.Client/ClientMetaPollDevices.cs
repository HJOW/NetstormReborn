using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 메타 주기에 같은 장기 Client 물리와 현재 화면 장치를 공급한다.
namespace Netstorm.Client;

/// <summary>주기 표시 본체에 실제 구역·카메라·UI·Renderer 장치를 연결한다.</summary>
public sealed class ClientMetaPollDevices
{
    /// <summary>현재 Player와 같은 Pool·시계다.</summary>
    private readonly ClientSurfaceGlobals _surface;
    /// <summary>같은 CS 기록과 장기 투영이다.</summary>
    private readonly ClientChallengeGlobals _challenge;
    /// <summary>같은 Client의 실제 구역 기록이다.</summary>
    private readonly ClientLocalStateGlobals _local;
    /// <summary>현재 자기 구역의 공유 슬롯이다.</summary>
    private readonly ClientNsInfoGlobals _nsInfo;
    /// <summary>같은 Renderer 배경 갱신 소유자다.</summary>
    private readonly ClientKencloudGlobals _cloud;
    /// <summary>효과를 선택할 때 현재 Gump를 조회한다.</summary>
    private readonly Func<GumpButtonTree> _tree;
    /// <summary>현재 화면 플래그를 조회한다.</summary>
    private readonly Func<Screen> _screen;
    /// <summary>주기 호출 시 현재 Renderer와 지도 경계를 선택한다.</summary>
    private readonly Func<MetaProjectionView> _view;
    /// <summary>dirty 선택 위치에서 현재 Renderer를 조회한다.</summary>
    private readonly Func<Renderer> _renderer;
    /// <summary>같은 현재 참가자·문자·객체 효과 장치다.</summary>
    private readonly ClientMetaParticipantDevices _participant;

    /// <summary>같은 장기 owner와 현재 getter를 보관하며 표시를 실행하지 않는다.</summary>
    public ClientMetaPollDevices(ClientSurfaceGlobals surface, ClientChallengeGlobals challenge, ClientLocalStateGlobals local,
        ClientNsInfoGlobals nsInfo, ClientKencloudGlobals cloud, Func<GumpButtonTree> tree, Func<HostHtmlText> text,
        Func<Screen> screen, Func<MetaProjectionView> view, Func<Renderer> renderer, Func<string,string> translate)
    {
        _surface=surface??throw new ArgumentNullException(nameof(surface)); _challenge=challenge??throw new ArgumentNullException(nameof(challenge));
        _local=local??throw new ArgumentNullException(nameof(local)); _nsInfo=nsInfo??throw new ArgumentNullException(nameof(nsInfo));
        _cloud=cloud??throw new ArgumentNullException(nameof(cloud)); _tree=tree??throw new ArgumentNullException(nameof(tree));
        _screen=screen??throw new ArgumentNullException(nameof(screen)); _view=view??throw new ArgumentNullException(nameof(view));
        _renderer=renderer??throw new ArgumentNullException(nameof(renderer));
        _participant=new(surface,challenge,local,tree,text,screen,view,translate);
    }
    /// <summary>현재 CS·구역·UI와 같은 Pool에서 실제 주기 한 번을 수행한다.</summary>
    public void Poll() => Poll(_view());
    /// <summary>부모가 선택한 같은 화면 사본으로 실제 주기 한 번을 수행한다.</summary>
    public void Poll(MetaProjectionView view)
    {
        var finder=new ClientMetaRigDevices(_surface,_challenge,_view,_tree).Hooks().Gumps;
        var globals=new NativeMetaPollGlobals
        {
            Challenge=_challenge, View=view, Zones=_local.MetaZoneRecords, PlayerKnown=()=>_surface.Gameplay.Player.PlayerKnown,
            ScreenFlags=()=>_screen().Flags, Zone=()=>_nsInfo.Zone.Value, AttachParent=()=>_tree().Create.Entries[0],
        };
        var hooks=new NativeMetaPollHooks
        {
            Display=_participant.Hooks(), Finder=finder,
            Denominator=value=>_surface.Gameplay.Camera.SelectDenominator(value,_cloud.WorldRedrawBox),
            Dirty=(rect,flags)=>_renderer().Invalidate(rect,flags),
        };
        NativeMetaPoll.Poll(globals,hooks);
    }
    /// <summary>현재 Session의 표시 뷰를 준비한 뒤 같은 화면 사본으로 원문 주기를 실행한다.</summary>
    public void PollCurrent()
    {
        MetaProjectionView view=_view();
        if(_surface.Gameplay.Player.PlayerKnown==0){Poll(view);return;}
        HostSession session=_surface.Gameplay.RequireSession(); using IDisposable pin=_surface.Gameplay.PinCurrentRuntime(session);
        if(!ReferenceEquals(session.Pool,_surface.Storage.Pool)||!ReferenceEquals(session.LocalState,_local))
            throw new InvalidOperationException("메타 주기의 현재 Session·Surface·Client 불일치");
        var camera=_surface.Gameplay.Camera.Snapshot; ScreenRect viewport=view.Viewport;
        var selected=new SquidDisplayView {CameraX=camera.Pixels[0],CameraY=camera.Pixels[1],Zoom=unchecked((int)camera.Zoom),
            Viewport=new(viewport.Left,viewport.Top,viewport.Right,viewport.Bottom)};
        _surface.Storage.ConfigureCurrentDisplay(selected,new SurfaceDisplayHooks
        {
            Suppressed=()=>_renderer().FullRedrawPending,
            Invalidate=(rect,flags)=>_renderer().Invalidate(new(rect.Left,rect.Top,rect.Right,rect.Bottom),flags),
        });
        Poll(view);
    }
}
