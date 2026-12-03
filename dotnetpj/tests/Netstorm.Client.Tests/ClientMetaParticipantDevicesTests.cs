using System.Buffers.Binary;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 파일 자산과 현재 UI에서 메타 참가자 이름표 장치를 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 장기 CS·Pool과 실제 다중 줄 이름표의 연결 검사다.</summary>
public sealed class ClientMetaParticipantDevicesTests
{
    /// <summary>실제 이름표 버퍼에 현재 참가자 문자를 쓰고 같은 루트에 다시 부착한다.</summary>
    [Fact]
    public void UsesRealCurrentParticipantAndText()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024,768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup,screen,new() { Now=()=>1,Poll=_=>default,Sound=()=>{},Redraw=(_,_)=>{},HandleBase=(_,_,_,_)=>0 });
        var tree = menu.Tree; GumpButtonTree current = tree; var html = new HostHtmlWindows(menu,new InputQueue(),()=>1,_=>{}); html.BindParser(startup,_=>{});
        var text = new HostHtmlText(menu,html,screen,_=>default,(_,_)=>{},_=>{},_=>{}); text.Bind(html);
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game,new()); var surface = new ClientSurfaceGlobals(game,new(local),new(),()=>1000);
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare()); game.Player.PlayerKnown=1; game.Player.BattleOwner=1; RawCameraView.Initialize(game.Camera.RendererView);
        uint token=tree.AllocateNode(new ScrollingTextGumpNode()); text.Widgets.Construct(token,0,0,0,0); var node=Assert.IsType<ScrollingTextGumpNode>(tree.Node(token));
        tree.TreeHooks.Attach!(token,0,0,tree.Create.Entries[0],1);
        int sid=surface.Storage.Pool.Allocate(SidAllocation.Client); Span<byte> raw=surface.Storage.Pool.AllocatedBytes(sid); raw[10]=(byte)challenge.ParticipantType; raw[0x22]=1;
        Span<byte> entry=challenge.Participant(2).Span; entry[0x64]=1; BinaryPrimitives.WriteUInt32LittleEndian(entry[0xb8..],(uint)sid);
        BinaryPrimitives.WriteUInt32LittleEndian(entry[0xd4..],token); BinaryPrimitives.WriteUInt32LittleEndian(entry[0xd0..],node.Serial);
        BinaryPrimitives.WriteUInt32LittleEndian(entry[0xc4..],20); BinaryPrimitives.WriteUInt32LittleEndian(entry[0xc8..],12);
        Encoding.Latin1.GetBytes("Youpson\nLevel 1 Rank 1\n\0").CopyTo(entry[0xd8..]);
        var devices = new ClientMetaParticipantDevices(surface,challenge,local,()=>current,()=>text,()=>screen,()=>new(game.Camera.RendererView,new(0,0,640,480),1024,768),value=>value);
        devices.Update(2,4); Assert.Equal(tree.Create.Entries[0],node.Parent); Assert.True(node.BaseWidth>1); Assert.True(node.BaseHeight>0);
        Assert.Equal(2,text.Buffers.Binding(node.Buffer).State.LineCount);
        Assert.Contains(text.Fragments.Fragments.Values,fragment=>Encoding.Latin1.GetString(fragment.Text).StartsWith("Youpson",StringComparison.Ordinal));
        Assert.Same(challenge.Projection,devices.Globals().Projection); game.Player.PlayerKnown=0; local.MetadataMode.Value=3;
        Assert.Equal(0u,devices.Globals().PlayerKnown()); Assert.Equal(3u,devices.Globals().MetadataMode());
        var other = new HostMainMenu(startup,screen,new() { Now=()=>1,Poll=_=>default,Sound=()=>{},Redraw=(_,_)=>{},HandleBase=(_,_,_,_)=>0 });
        current=other.Tree; Assert.Throws<InvalidOperationException>(()=>devices.Hooks().ReplaceText!(token,"x",0));
        current=tree; tree.Lifetime.Kill(token); tree.Lifetime.Cleanup(); html.CloseAll();
    }
}
