using System.Buffers.Binary;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 장기 Client의 메타 장면 선행 장치를 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 구역·카메라·화면·TYPE/SHP 선행 장치 검사다.</summary>
public sealed class ClientMetaScenePreparationDevicesTests
{
    /// <summary>현재 팔레트와 TYPE 교체를 같은 Client 저장소에서 읽는다.</summary>
    [Fact]
    public void UsesActualCurrentSurfaceAndGlyphType()
    {
        var game = new ClientGameplayGlobals();
        var local = new ClientLocalStateGlobals(game, new());
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => 0);
        var types = Enumerable.Range(0, 162).Select(_ => new OriginalTypeRecord()).ToArray();
        var frames = Enumerable.Range(0, 162).Select(_ => new RiftTypeFrames([])).ToArray();
        var shapes = Enumerable.Range(0, 162).Select(_ => new SquidDisplayShape()).ToArray();
        shapes[161].Loaded = true; shapes[161].FrameCount = 1;
        shapes[161].Frames.Add(new SquidDisplayFrame { Width = 160, Height = 121 });
        shapes[160].Loaded = true; shapes[160].FrameCount = 1;
        shapes[160].Frames.Add(new SquidDisplayFrame { Width = 16, Height = 11 });
        surface.Storage.InitializeAssetTables(types, frames, shapes);
        var challenge = new ClientChallengeGlobals();
        Assert.True(challenge.Prepare());
        var cloud = new ClientKencloudGlobals();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        var devices = new ClientMetaScenePreparationDevices(surface, challenge, local, cloud,
            () => throw new InvalidOperationException("Gump 조회 금지"), () => throw new InvalidOperationException("문자 조회 금지"), () => screen, value => value);
        var view = new MetaProjectionView(game.Camera.RendererView, new(0, 0, 640, 480), 1024, 768);
        challenge.ZoneGlyphType = 999;
        Assert.Null(devices.Prepare(view));
        game.Player.PlayerKnown = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(local.MetaZoneRecords.Span.Slice(144, 4), 1);
        BinaryPrimitives.WriteUInt32LittleEndian(local.MetaZoneRecords.Span.Slice(50 * 144, 4), 50);
        challenge.ZoneGlyphType = 161;
        MetaScenePreparation first = Assert.IsType<MetaScenePreparation>(devices.Prepare(view));
        Assert.Equal(1, first.RemoteCount);
        Assert.Equal(11, first.GlyphExtent);
        Assert.Equal(screen.Colors().Basic[7], first.White);
        Assert.Equal(screen.Colors().Basic[2], first.Green);
        Assert.Equal(screen.Colors().Basic[0], first.Black);
        challenge.ZoneGlyphType = 160;
        Assert.Equal(1, Assert.IsType<MetaScenePreparation>(devices.Prepare(view)).GlyphExtent);

        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var tree = menu.Tree;
        var html = new HostHtmlWindows(menu, new InputQueue(), () => 1, _ => { });
        html.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, html, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
        text.Bind(html);
        uint token = tree.AllocateNode(new ScrollingTextGumpNode());
        text.Widgets.Construct(token, 0, 0, 0, 0);
        var node = Assert.IsType<ScrollingTextGumpNode>(tree.Node(token));
        tree.TreeHooks.Attach!(token, 0, 0, tree.Create.Entries[0], 1);
        int sid = surface.Storage.Pool.Allocate(SidAllocation.Client);
        Span<byte> raw = surface.Storage.Pool.AllocatedBytes(sid);
        raw[10] = (byte)challenge.ParticipantType;
        raw[0x28] = 8;
        Span<byte> participant = challenge.Participant(2).Span;
        participant[0x64] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(participant[0xb8..], (uint)sid);
        BinaryPrimitives.WriteUInt32LittleEndian(participant[0xd0..], node.Serial);
        BinaryPrimitives.WriteUInt32LittleEndian(participant[0xd4..], token);
        BinaryPrimitives.WriteUInt32LittleEndian(participant[0xc4..], 20);
        BinaryPrimitives.WriteUInt32LittleEndian(participant[0xc8..], 12);
        Encoding.Latin1.GetBytes("Youpson\nLevel 1 Rank 1\n\0").CopyTo(participant[0xd8..]);
        var uiDevices = new ClientMetaScenePreparationDevices(surface, challenge, local, cloud, () => tree, () => text, () => screen, value => value);
        Assert.NotNull(uiDevices.Prepare(view));
        Assert.Equal(tree.Create.Entries[0], node.Parent);
        Assert.Equal(2, text.Buffers.Binding(node.Buffer).State.LineCount);
        tree.Lifetime.Kill(token);
        tree.Lifetime.Cleanup();
        html.CloseAll();
    }

    /// <summary>서로 다른 Client의 구역 상태를 같은 표면에 결합하지 않는다.</summary>
    [Fact]
    public void RejectsDifferentClientOwner()
    {
        var game = new ClientGameplayGlobals();
        var local = new ClientLocalStateGlobals(game, new());
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => 0);
        var other = new ClientLocalStateGlobals(new ClientGameplayGlobals(), new());
        Assert.Throws<ArgumentException>(() => new ClientMetaScenePreparationDevices(surface, new(), other, new(),
            () => throw new InvalidOperationException(), () => throw new InvalidOperationException(), () => throw new InvalidOperationException(), value => value));
        var sameGameOtherLocal = new ClientLocalStateGlobals(game, new());
        Assert.Throws<ArgumentException>(() => new ClientMetaScenePreparationDevices(surface, new(), sameGameOtherLocal, new(),
            () => throw new InvalidOperationException(), () => throw new InvalidOperationException(), () => throw new InvalidOperationException(), value => value));
    }
}
