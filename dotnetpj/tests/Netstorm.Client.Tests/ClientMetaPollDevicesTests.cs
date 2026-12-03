using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

// 실제 장기 Client와 현재 UI에서 메타 주기 장치를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 Pool·구역·카메라·Gump의 주기 표시 검사다.</summary>
public sealed class ClientMetaPollDevicesTests
{
    /// <summary>현재 참가자 Gump와 배경 분모를 갱신하고 자기 구역 변경을 다시 읽는다.</summary>
    [Fact]
    public void PollUsesCurrentSurfaceUiAndZone()
    {
        var game=new ClientGameplayGlobals(); var local=new ClientLocalStateGlobals(game,new()); var surface=new ClientSurfaceGlobals(game,new(local),new(),()=>0);
        var challenge=new ClientChallengeGlobals(); Assert.True(challenge.Prepare()); var ns=new ClientNsInfoGlobals(); var cloud=new ClientKencloudGlobals();
        var fixture=new GumpFontFixture("gumptext"); var redraw=new List<bool>();
        var tree=new GumpButtonTree(640,480,GumpBackgroundTestAssets.Assets(),82,0,new(9,243,57),fixture.Fonts,
            new() {Now=()=>1,Poll=_=>default,Sound=()=>{},Redraw=(_,erase)=>redraw.Add(erase),HandleBase=(_,_,_,_)=>0});
        uint token=tree.AllocateNode(new GumpCreateNode()); tree.Factory.Construct(token,11,10,10,1); tree.TreeHooks.Attach!(token,17,23,tree.Create.Entries[0],1);
        GumpCreateNode label=tree.Node(token)!; label.Flags&=~1u; redraw.Clear();
        int sid=surface.Storage.Pool.Allocate(SidAllocation.Client); Span<byte> raw=surface.Storage.Pool.AllocatedBytes(sid); raw[0x28]=8;
        Span<byte> entry=challenge.Participant(2).Span; entry[0x64]=1; BinaryPrimitives.WriteUInt32LittleEndian(entry[0xb8..],(uint)sid);
        BinaryPrimitives.WriteUInt32LittleEndian(entry[0xd0..],label.Serial); BinaryPrimitives.WriteUInt32LittleEndian(entry[0xd4..],token);
        Span<byte> zone=local.MetaZoneRecords.Span.Slice(2*144,144); BinaryPrimitives.WriteUInt32LittleEndian(zone,2); BinaryPrimitives.WriteUInt32LittleEndian(zone[0x4c..],65536);
        ns.Zone.Value=2; game.Player.PlayerKnown=1; RawCameraView.Initialize(game.Camera.RendererView); game.Camera.Denominator.Current=123;
        challenge.Projection.Camera.Animating=1; var screen=new Screen(640,480); var renderer=new Renderer(640,480); renderer.ClearDirty();
        var devices=new ClientMetaPollDevices(surface,challenge,local,ns,cloud,()=>tree,()=>throw new InvalidOperationException("문자 조회 금지"),
            ()=>screen,()=>new(game.Camera.RendererView,new(0,0,640,480),640,480),()=>renderer,value=>value);
        devices.Poll(); Assert.Equal(15,game.Camera.Denominator.Current); Assert.Equal(1u,cloud.WorldRedrawBox.Value); Assert.Equal(1u,challenge.Projection.Calibrated);
        Assert.Equal(tree.Create.Entries[0],label.Parent); Assert.Equal(17,label.X); Assert.Equal(23,label.Y); Assert.NotEqual(0u,label.Flags&1);
        Assert.Equal(new[] {true,false},redraw);
        ns.Zone.Value=9; Assert.Throws<ArgumentOutOfRangeException>(()=>devices.Poll());
        game.Player.PlayerKnown=0; devices.Poll();
    }

    /// <summary>다른 Client의 로컬 상태와 표면을 같은 메타 장치로 섞지 않는다.</summary>
    [Fact]
    public void RejectsDifferentGameplayOwners()
    {
        var game=new ClientGameplayGlobals(); var local=new ClientLocalStateGlobals(game,new()); var surface=new ClientSurfaceGlobals(game,new(local),new(),()=>0);
        var other=new ClientLocalStateGlobals(new ClientGameplayGlobals(),new());
        Assert.Throws<ArgumentException>(()=>new ClientMetaParticipantDevices(surface,new(),other,()=>throw new InvalidOperationException(),
            ()=>throw new InvalidOperationException(),()=>throw new InvalidOperationException(),()=>throw new InvalidOperationException(),value=>value));
        Assert.Throws<ArgumentException>(()=>new ClientMetaPollDevices(surface,new(),other,new(),new(),()=>throw new InvalidOperationException(),
            ()=>throw new InvalidOperationException(),()=>throw new InvalidOperationException(),()=>throw new InvalidOperationException(),()=>throw new InvalidOperationException(),value=>value));
    }
}
