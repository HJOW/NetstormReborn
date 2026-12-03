using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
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
        var sameGameOtherLocal=new ClientLocalStateGlobals(game,new());
        Assert.Throws<ArgumentException>(()=>new ClientMetaParticipantDevices(surface,new(),sameGameOtherLocal,()=>throw new InvalidOperationException(),
            ()=>throw new InvalidOperationException(),()=>throw new InvalidOperationException(),()=>throw new InvalidOperationException(),value=>value));
        Assert.Throws<ArgumentException>(()=>new ClientMetaPollDevices(surface,new(),sameGameOtherLocal,new(),new(),()=>throw new InvalidOperationException(),
            ()=>throw new InvalidOperationException(),()=>throw new InvalidOperationException(),()=>throw new InvalidOperationException(),()=>throw new InvalidOperationException(),value=>value));
    }

    /// <summary>State Poll이 현재 Session·화면을 준비한 뒤 주기를 수행하고 실패 시 예약을 보존한다.</summary>
    [Fact]
    public void StatePollPreparesActualDisplayAndPreservesFailurePrefix()
    {
        var game=new ClientGameplayGlobals(); var local=new ClientLocalStateGlobals(game,new()); var templates=new CampaignTemplateStorage();
        var surface=new ClientSurfaceGlobals(game,new(local),new(),()=>0,installDevices:owner=>owner.Storage.BindSerializationGlobals(templates.SerializationGlobals));
        var challenge=new ClientChallengeGlobals(); Assert.True(challenge.Prepare()); var cloud=new ClientKencloudGlobals(); var ns=new ClientNsInfoGlobals();
        RawCameraView.Initialize(game.Camera.Snapshot); RawCameraView.Initialize(game.Camera.RendererView);
        var renderer=new Renderer(640,480); var screen=new Screen(640,480); ScreenRect map=new(3,4,600,450),selected=map;
        var display=new ClientRendererDevices(game,surface,cloud,()=>renderer,()=>map); display.BindSurfaceDisplay();
        var devices=new ClientMetaPollDevices(surface,challenge,local,ns,cloud,()=>throw new InvalidOperationException("UI 조회 금지"),
            ()=>throw new InvalidOperationException("문자 조회 금지"),()=>screen,()=>new(game.Camera.RendererView,selected,640,480),()=>renderer,value=>value);
        devices.PollCurrent(); Assert.Equal(0u,challenge.Projection.Calibrated);
        game.Player.PlayerKnown=1; Assert.Throws<InvalidOperationException>(()=>devices.PollCurrent());
        var session=new HostSession(surface.Kernel,new(17),new(23),sharedSurface:surface,sharedTemplates:templates);
        using(var runtime=HostMissionRuntime.Create(session,surface.Storage,[]))
        {
            game.Player.PlayerKnown=1;
            selected=new(5,6,500,400); Assert.Throws<InvalidOperationException>(()=>devices.PollCurrent()); Assert.Equal(0u,challenge.Projection.Calibrated);
            selected=map; surface.Storage.OwnerMode.Challenge=true; local.MetaRebuild.Value=1; int third=0;
            var state=new RawLocalMissionState(OriginalEdition.Patch1078,local.State,CampaignMissionStarting.BindGlobals(surface,new byte[80]),
                new() {MetaFirst=devices.PollCurrent,MetaSecond=()=>throw new InvalidOperationException("전체 생성 미연결"),MetaThird=()=>third++});
            state.Poll(); Assert.Equal(0u,local.MetaRebuild.Value); Assert.Equal(1u,challenge.Projection.Calibrated);
            local.MetaRefresh.Value=1; Assert.Throws<InvalidOperationException>(()=>state.Poll()); Assert.Equal(1u,local.MetaRefresh.Value); Assert.Equal(0,third);
        }
        session.ReleasePlayerRecordViews();
    }

    /// <summary>예약 상태가 없어도 메타 모드의 실제 갱신 요청은 State Poll 대상으로 선택한다.</summary>
    [Fact]
    public void GameSelectsMetaWorkOnlyInMetaMode()
    {
        Assert.False(ClientHostGame.ShouldPollNativeMeta(false,1,1)); Assert.False(ClientHostGame.ShouldPollNativeMeta(true,0,0));
        Assert.True(ClientHostGame.ShouldPollNativeMeta(true,1,0)); Assert.True(ClientHostGame.ShouldPollNativeMeta(true,0,1));
    }
}
