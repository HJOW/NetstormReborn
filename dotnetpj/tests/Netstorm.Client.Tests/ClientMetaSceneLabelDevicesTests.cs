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

// 실제 공통 UI의 메타 구역 이름표 생성·재사용·반납을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 Gump 트리와 한 줄 문자 장치의 메타 구역 이름표 검사다.</summary>
public sealed class ClientMetaSceneLabelDevicesTests
{
    /// <summary>세 실제 노드를 만들고 일련번호로 재사용한 뒤 자기 노드만 정리한다.</summary>
    [Fact]
    public void CreatesReusesAndClosesOwnedTextNodes()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var tree = menu.Tree;
        var windows = new HostHtmlWindows(menu, new InputQueue(), () => 1, _ => { }); windows.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new());
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => 0);
        var devices = new ClientMetaSceneLabelDevices(surface, () => tree, () => text, () => menus, value => value);
        uint unrelated = tree.AllocateNode(new GumpCreateNode()); tree.Factory.Construct(unrelated, 0, 10, 10, 1);
        byte[] record = new byte[144]; BinaryPrimitives.WriteUInt32LittleEndian(record, 5);
        BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(4, 4), 2); BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(8, 4), 3);
        Encoding.Latin1.GetBytes("Rain\0").CopyTo(record.AsSpan(0x5c));
        NativeMetaSceneLabels.Apply(record, 0, 7, 2, 0, () => tree.Create.Entries[0], devices.Hooks());
        uint[] owned = tree.OwnedNodes(devices); Assert.Equal(3, owned.Length);
        // 통계·설명·번호의 기존 일련번호를 현재 구역 기록에 다시 연결한다.
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0x50, 4), tree.Node(owned[0])!.Serial);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0x58, 4), tree.Node(owned[1])!.Serial);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0x54, 4), tree.Node(owned[2])!.Serial);
        NativeMetaSceneLabels.Apply(record, 0, 7, 2, 0, () => tree.Create.Entries[0], devices.Hooks());
        Assert.Equal(owned, tree.OwnedNodes(devices));
        // 실제 문자 조각과 연결 플래그·깊이는 현재 공통 노드에 남는다.
        foreach (uint token in owned)
        {
            var node = Assert.IsType<TextGumpNode>(tree.Node(token));
            Assert.NotEqual(0u, node.Head); Assert.NotEqual(0u, node.Flags & 0x20000u); Assert.NotEqual(0u, node.Flags & 0x2000u);
            Assert.Equal(19u, node.Depth); Assert.Equal(tree.Create.Entries[0], node.Parent);
        }
        // 참가자 이름표는 같은 트리의 다중 줄 공장과 자식 수명을 사용한다.
        uint participant = devices.CreateParticipantName(); var multiline = Assert.IsType<ScrollingTextGumpNode>(tree.Node(participant));
        Assert.Same(devices, tree.NodeOwner(participant)); Assert.Same(devices, tree.NodeOwner(multiline.Slider));
        Assert.NotEqual(0u, multiline.Buffer); Assert.NotEqual(0u, multiline.Slider);
        devices.SetParticipantSelectable(participant, 0); Assert.NotEqual(0u, multiline.Flags & 0x200u);
        devices.SetParticipantSelectable(participant, 1); Assert.Equal(0u, multiline.Flags & 0x200u);
        devices.SetParticipantScrollable(participant, 0); Assert.Equal(0u, multiline.TextFlags & 4u);
        devices.Close(); Assert.Null(tree.Node(participant)); Assert.Empty(tree.OwnedNodes(devices)); Assert.NotNull(tree.Node(unrelated));
        var otherMenu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var mismatched = new ClientMetaSceneLabelDevices(surface, () => otherMenu.Tree, () => text, () => menus, value => value);
        Assert.Throws<InvalidOperationException>(() => mismatched.Hooks().Label.CreateText!());
        Assert.Throws<InvalidOperationException>(() => mismatched.CreateParticipantName());
        Assert.Throws<InvalidOperationException>(() => mismatched.Hooks().Label.Reference!(1, 0));
        tree.Lifetime.Kill(unrelated); tree.Lifetime.Cleanup(); windows.CloseAll();
    }

    /// <summary>실제 SID와 GumpForm을 같은 풀에 부착하고 이름표 종료 시 반납한다.</summary>
    [Fact]
    public void AttachesAndReleasesActualGumpForms()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var tree = menu.Tree;
        var windows = new HostHtmlWindows(menu, new InputQueue(), () => 1, _ => { }); windows.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new());
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => 0);
        var pool = surface.Storage.Pool; var hash = new RawSquidHash();
        var types = Enumerable.Range(0, OriginalConstructors.TypeCount).Select(_ => new OriginalTypeRecord()).ToArray();
        types[3].ConstructorAddress = OriginalConstructors.Address(3);
        var unpop = new RawUnpop(pool, hash, new byte[RawSquidHash.WorldCells * RawSquidHash.WorldCells]);
        var destroy = new RawSquidDestroy(pool, unpop, types); var factory = new RawSquidFactory(pool, types, false, unpop);
        var fallback = new SquidDestroyHooks { Selected = () => 0, Emit = effect => { if (effect.Effect == SquidDestroyEffect.PreDestroy) destroy.CompletePreDestroy(); else if (effect.Effect == SquidDestroyEffect.PostDestroy) destroy.CompletePostDestroy(); } };
        var notice = GumpFormBinding.MakeGumpFormNotice(tree.Create, (token, owner) => GumpFormBinding.ReleaseGumpObject(tree.Lifetime, token, owner));
        var forms = new RawGumpFormHost(pool, factory, types, destroy, notice, fallback);
        menus.BindObjectForms(forms); GumpFormBinding.BindGumpFormLifetime(tree.LifetimeHooks, forms);
        tree.BindWorldProjection(sid => GumpFormBinding.ProjectGumpObject(pool, game.Camera.RendererView, sid));
        int parent = pool.Allocate(); Span<byte> raw = pool.AllocatedBytes(parent); raw.Clear(); raw[10] = 90;
        BinaryPrimitives.WriteUInt32LittleEndian(raw, OriginalConstructors.BaseVtable);
        BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 10.5f); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 20.5f);
        ref ushort head = ref hash.Bucket(0, 10.5f, 20.5f); BinaryPrimitives.WriteUInt16LittleEndian(raw[4..], head); head = (ushort)parent;
        var devices = new ClientMetaSceneLabelDevices(surface, () => tree, () => text, () => menus, value => value);
        byte[] record = new byte[144]; BinaryPrimitives.WriteUInt32LittleEndian(record, 5); Encoding.Latin1.GetBytes("Rain\0").CopyTo(record.AsSpan(0x5c));
        NativeMetaSceneLabels.Apply(record, (uint)parent, 7, 2, 0, () => tree.Create.Entries[0], devices.Hooks());
        uint[] tokens = tree.OwnedNodes(devices); Assert.Equal(3, tokens.Length);
        uint[] formIds = tokens.Select(token => tree.Node(token)!.Form).ToArray();
        // 같은 객체를 부모로 둔 실제 Form과 Gump 등록 ID를 확인한다.
        foreach (uint token in tokens)
        {
            GumpCreateNode node = tree.Node(token)!;
            Assert.NotEqual(0u, node.Form); Assert.Equal(parent, forms.Parent((int)node.Form)); Assert.Equal(node.Id, forms.Owner((int)node.Form));
        }
        var participants = new ClientMetaParticipantDevices(surface, new(), local, () => tree, () => text, () => screen,
            () => throw new InvalidOperationException("이름표 생성에서 투영 조회 금지"), value => value);
        var construct = new ClientMetaParticipantConstructHooks();
        new ClientMetaParticipantConstructDevices(surface, participants, devices, () => tree).Bind(construct);
        var display = construct.Display!; uint name = display.CreateName!(); display.Selectable!(name, 1); display.ReplaceText!(name, "", 0);
        display.Scrollable!(name, 0); display.Reference!(name, (uint)parent);
        Assert.Equal(tree.Node(name)!.Serial, display.Gump!(name)); Assert.NotEqual(0u, tree.Node(name)!.Form);
        Assert.Equal(parent, forms.Parent((int)tree.Node(name)!.Form)); Assert.NotEqual(0u, tree.Node(name)!.Flags & 0x2000u);
        Assert.Equal(tree.Create.Entries[0], display.Root!()); display.Attach!(name, 0, 0, display.Root!(), 1);
        uint nameForm = tree.Node(name)!.Form;
        devices.Close(); Assert.Empty(tree.OwnedNodes(devices));
        // 소유 노드의 Form만 반납하고 부모 객체는 남긴다.
        foreach (uint form in formIds) Assert.NotEqual(0, pool.Slot((int)form)[11] & 1);
        Assert.NotEqual(0, pool.Slot((int)nameForm)[11] & 1);
        Assert.Equal(0, pool.Slot(parent)[11] & 1); windows.CloseAll();
    }
}
