using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 메타 NSInfo가 공유 현재 슬롯과 실제 Gump 트리의 수명을 따르는지 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 NSInfo 재표시의 순서와 실장 장치 검사다.</summary>
public sealed class NativeMetaNsInfoTests
{
    /// <summary>Push 효과 뒤 바뀐 같은 공유 슬롯과 노드 좌표를 다시 읽는다.</summary>
    [Fact]
    public void RefreshRereadsCurrentAfterPush()
    {
        var globals = new ClientNsInfoGlobals(); var node = new GumpCreateNode { X = 17, Y = 23 }; var events = new List<string>();
        var hooks = new NativeMetaParticipantHooks
        {
            Push = token => { events.Add("push:" + token); globals.Current.Value = 9; node.X = 31; },
            Gump = token => { events.Add("gump:" + token); return node; },
            Attach = (token, x, y, parent, mode) => events.Add($"attach:{token}:{x}:{y}:{parent}:{mode}"),
        };
        NativeMetaNsInfo.Refresh(globals, hooks); Assert.Empty(events); globals.Current.Value = 5;
        NativeMetaNsInfo.Refresh(globals, hooks);
        Assert.Equal(new[] { "push:5", "gump:9", "attach:9:31:23:0:0" }, events); Assert.NotEqual(0u, node.Flags & 1);
    }

    /// <summary>현재 실제 트리에서 기존 부모와 좌표를 보존하며 다시 표시한다.</summary>
    [Fact]
    public void RefreshUsesActualCurrentTree()
    {
        var font = new GumpFontFixture("gumptext"); var redraw = new List<bool>();
        var tree = new GumpButtonTree(640,480,GumpBackgroundTestAssets.Assets(),82,0,new(9,243,57),font.Fonts,
            new() { Now=()=>1,Poll=_=>default,Sound=()=>{},Redraw=(_,erase)=>redraw.Add(erase),HandleBase=(_,_,_,_)=>0 });
        uint token = tree.AllocateNode(new GumpCreateNode()); tree.Factory.Construct(token,11,10,10,1);
        tree.TreeHooks.Attach!(token,17,23,tree.Create.Entries[0],1); GumpCreateNode node = tree.Node(token)!; node.Flags &= ~1u; redraw.Clear();
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game,new()); var surface = new ClientSurfaceGlobals(game,new(local),new(),()=>0);
        var devices = new ClientMetaParticipantDevices(surface,new(),local,()=>tree,()=>throw new InvalidOperationException("문자 조회 금지"),
            ()=>throw new InvalidOperationException("화면 조회 금지"),()=>throw new InvalidOperationException("투영 조회 금지"),value=>value);
        var ns = new ClientNsInfoGlobals(); ns.Current.Value = token; devices.RefreshNsInfo(ns);
        Assert.Equal(tree.Create.Entries[0],node.Parent); Assert.Equal(17,node.X); Assert.Equal(23,node.Y); Assert.NotEqual(0u,node.Flags&1);
        Assert.Equal(new[] { true, false },redraw);
    }
}
