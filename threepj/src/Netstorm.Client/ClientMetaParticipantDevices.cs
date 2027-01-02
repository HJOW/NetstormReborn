using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;

// 현재 Surface와 같은 UI·화면의 참가자 표시 장치를 선택한다.
namespace Netstorm.Client;

/// <summary>메타 참가자 갱신에 장기 상태와 현재 객체·글자 장치를 제공한다.</summary>
public sealed class ClientMetaParticipantDevices
{
    /// <summary>생성 장치가 같은 실제 표면을 사용하는지 확인한다.</summary>
    internal bool UsesSurface(ClientSurfaceGlobals surface) => ReferenceEquals(_surface, surface);
    /// <summary>같은 장기 Pool과 게임 전역이다.</summary>
    private readonly ClientSurfaceGlobals _surface;
    /// <summary>같은 CS와 투영 수명이다.</summary>
    private readonly ClientChallengeGlobals _challenge;
    /// <summary>현재 표시 모드다.</summary>
    private readonly ClientLocalStateGlobals _local;
    /// <summary>현재 UI와 현재 화면만 빌린다.</summary>
    private readonly Func<GumpButtonTree> _tree;
    /// <summary>같은 트리의 실제 다중 줄 문자를 빌린다.</summary>
    private readonly Func<HostHtmlText> _text;
    /// <summary>현재 화면과 팔레트를 빌린다.</summary>
    private readonly Func<Screen> _screen;
    /// <summary>현재 카메라와 지도 경계다.</summary>
    private readonly Func<MetaProjectionView> _view;
    /// <summary>현재 번역을 원본 표시 바이트 문자열로 제공한다.</summary>
    private readonly Func<string,string> _translate;
    /// <summary>장기 owner와 getter만 보관하며 UI를 조회하지 않는다.</summary>
    public ClientMetaParticipantDevices(ClientSurfaceGlobals surface,ClientChallengeGlobals challenge,ClientLocalStateGlobals local,
        Func<GumpButtonTree> tree,Func<HostHtmlText> text,Func<Screen> screen,Func<MetaProjectionView> view,Func<string,string> translate)
    {
        _surface=surface??throw new ArgumentNullException(nameof(surface));_challenge=challenge??throw new ArgumentNullException(nameof(challenge));
        _local=local??throw new ArgumentNullException(nameof(local));_tree=tree??throw new ArgumentNullException(nameof(tree));
        if(!ReferenceEquals(_local.Gameplay,_surface.Gameplay)||!ReferenceEquals(_local,_surface.Clock.LocalState))throw new ArgumentException("메타 참가자의 실제 Client 소유자 불일치",nameof(local));
        _text=text??throw new ArgumentNullException(nameof(text));_screen=screen??throw new ArgumentNullException(nameof(screen));
        _view=view??throw new ArgumentNullException(nameof(view));_translate=translate??throw new ArgumentNullException(nameof(translate));
    }
    /// <summary>호출 시점의 트리와 다중 줄 장치가 같은 실제 소유자인지 확인한다.</summary>
    private HostHtmlText Text()
    {
        HostHtmlText text=_text();if(!ReferenceEquals(text.Tree,_tree()))throw new InvalidOperationException("메타 참가자 문자와 현재 Gump 트리 불일치");return text;
    }
    /// <summary>원본 입력처럼 현재 표시 바이트와 종단 NUL을 만든다.</summary>
    private static byte[] Bytes(string value)=>Encoding.Latin1.GetBytes(Netstorm.Client.Host.HostSaveFortDialog.DisplayLatin1(value)+"\0");
    /// <summary>현재 팔레트의 선택된 실제 색이다.</summary>
    private PaletteColorTable Colors()
    {
        PaletteColorTable colors=_screen().Colors();if(colors.Named.Count<=36)throw new ArgumentOutOfRangeException("메타 현재 10.78 팔레트 색표 부족");return colors;
    }
    /// <summary>현재 UI와 전역의 선택 값을 매 위치에서 읽는다.</summary>
    public NativeMetaParticipantGlobals Globals()=>new()
    {
        Challenge=_challenge,Projection=_challenge.Projection,View=_view,PlayerKnown=()=>_surface.Gameplay.Player.PlayerKnown,
        Capacity=()=>checked((uint)_surface.Storage.Pool.Capacity),LocalOwner=()=>_surface.Gameplay.Player.BattleOwner,
        MetadataMode=()=>_local.MetadataMode.Value,AttachParent=()=>_tree().Create.Entries[0],
        OwnColor=()=>Colors().Basic[5],NormalColor=()=>Colors().Basic[7],NoticeColor=()=>Colors().Basic[1],TextColor=()=>Colors().Named[36].Index,
    };
    /// <summary>선택한 실제 Gump·문자·Surface 효과를 현재 소유자에 위임한다.</summary>
    public NativeMetaParticipantHooks Hooks()
    {
        var rig=new ClientMetaRigDevices(_surface,_challenge,_view,_tree).Hooks();
        return new()
        {
            Raw=rig.Gumps.Raw,Unpop=rig.Unpop,SetKind=rig.SetKind,Move=rig.Move,
            PaintOwner=(sid,owner)=>_surface.Storage.SetAssetOwner(checked((int)sid),owner),
            Gump=token=>_tree().Node(token)??throw new ArgumentOutOfRangeException(nameof(token),"메타 현재 실제 Gump 없음"),
            Push=token=>(_tree().TreeHooks.Push??throw new InvalidOperationException("메타 현재 Gump Push 없음"))(token),
            ReplaceText=(token,value,metadata)=>Text().Text.ReplaceText(token,Bytes(value),metadata),
            AppendText=(token,value,context,length,metadata)=>Text().Text.AppendText(token,Bytes(value),context,length,metadata),
            ParseName=(token,value)=>Text().Parser.Parse(token,Bytes(value)),Fit=(token,width,height)=>Text().Text.FitContent(token,width,height),
            Scroll=(token,position)=>Text().Text.RequestScroll(token,position),
            Attach=(token,x,y,parent,mode)=>(_tree().TreeHooks.Attach??throw new InvalidOperationException("메타 현재 Gump Attach 없음"))(token,x,y,parent,mode),
            Translate=_translate,Assertion=_surface.Storage.AssertDisplay,
        };
    }
    /// <summary>지정 참가자만 같은 장기 물리와 현재 UI로 갱신한다.</summary>
    public void Update(uint participant,byte mask)=>NativeMetaParticipant.Update(participant,mask,Globals(),Hooks());
    /// <summary>같은 현재 트리에서 공유 NSInfo를 분리해 다시 표시한다.</summary>
    public void RefreshNsInfo(ClientNsInfoGlobals globals)=>NativeMetaNsInfo.Refresh(globals,Hooks());
}
