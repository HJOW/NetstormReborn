using Netstorm.Net;

// Editor와 복합 전송의 실제 동일 노드/배송/약한 참조/종료 수명을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>State1/3의 장치 공개가 실제 Client Registry의 보유와 종료 순서로 이어지는지 검사한다.</summary>
public sealed class ClientPacketSourcesEditorTests
{
    /// <summary>로그인 성공 값을 만들지 않는 명시 Client 자료와 외부 효과다.</summary>
    private sealed class Devices
    {
        /// <summary>같은 실제 Player9 물리다.</summary>
        public readonly byte[] Players = new byte[1620];
        /// <summary>모든 실제 장치가 공유하는 표다.</summary>
        public readonly RawConnectionRegistry Registry = new();
        /// <summary>등록 전에 표에 연결한 Client 장기 장부다.</summary>
        public readonly ClientPacketSources Sources = new();
        /// <summary>실제 close/free와 선택된 부모 효과의 순서다.</summary>
        public readonly List<string> Trace = [];
        /// <summary>별도 실제 시각 읽기 수다.</summary>
        private uint _now;
        /// <summary>같은 표의 실제 등록/호출 pin 장치를 처음 연결한다.</summary>
        public Devices() => Sources.BindRegistry(Registry);
        /// <summary>원문 연결의 외부 효과를 관측하며 flags/depth의 실제 순서를 확인한다.</summary>
        public PacketDispatchHooks Hooks() => new()
        {
            Now = () => ++_now,
            Record = (node, _, _) => Trace.Add("record:" + node.Sender),
            Terminate = node => { Trace.Add("terminate:" + node.Sender); node.Flags |= 0x40; },
            Close = node => { Assert.Equal(0u, node.Depth); Assert.NotEqual(0u, node.Flags & 0x40); Trace.Add("close:" + node.Sender); },
            Release = node => Trace.Add("free:" + node.Sender),
        };
        /// <summary>생성 뒤 실제 공개까지 마치며 Open/accept는 호출자에 남긴다.</summary>
        public EditorLocalTransport Editor()
        {
            var source = new EditorLocalTransport(Players, () => true, Hooks(), Registry); Sources.Publish(source); return source;
        }
    }
    /// <summary>실제 원문 선언 길이가 있는 단일 메시지다.</summary>
    private static byte[] Message() => [1, 0x24, 5, 0, 77];

    /// <summary>공개만으로 접속하지 않으며 sender 대신 같은 물리 노드와 실제 Editor 묶음을 배송한다.</summary>
    [Fact]
    public void PublishedEditorResolvesActualNodesAndOriginalNetworkWithoutLogin()
    {
        var data = new Devices(); using var editor = data.Editor();
        Assert.False(editor.ListenerAlive || editor.ClientAlive || editor.PendingAlive); Assert.Empty(data.Trace);
        using (NativeBattleSource initial = Assert.IsType<NativeBattleSource>(data.Sources.Resolve(editor.Listener)))
        {
            Assert.Same(editor, initial.Device); Assert.Same(editor, initial.Network.Editor);
            Assert.Null(initial.Network.Composite); Assert.Null(initial.Network.Tcp); Assert.Null(initial.Network.Udp); Assert.Null(initial.Network.Lifetime);
        }
        editor.Open(6799); editor.Poll();
        Assert.Null(data.Sources.Resolve(new PacketConnection { Sender = 9 }));
        using (NativeBattleSource selected = Assert.IsType<NativeBattleSource>(data.Sources.Resolve(editor.Pending))) Assert.Same(editor, selected.Device);
        Assert.All(data.Players, value => Assert.Equal(0, value)); editor.CloseOwnedConnections();
    }

    /// <summary>외부 소유권이 사라져도 실제 노드/배송 대여가 끝날 때까지 장치와 같은 양끝을 유지한다.</summary>
    [Fact]
    public void NodeAndDeliveryPinsRetainEditorAcrossExternalOwnerDisposal()
    {
        var data = new Devices(); var editor = data.Editor(); editor.Open(6799); editor.Poll();
        NativeBattleSource delivery = Assert.IsType<NativeBattleSource>(data.Sources.Resolve(editor.Client));
        var weak = new WeakNativeBattleSource(delivery); delivery.Dispose(); editor.Dispose(); Assert.False(editor.Released);
        NativeBattleSource restored = Assert.IsType<NativeBattleSource>(weak.Lock()); Assert.Same(editor, restored.Device); Assert.Same(editor, restored.Network.Editor);
        editor.CloseOwnedConnections(); Assert.False(editor.Released); restored.Dispose(); Assert.True(editor.Released);
        Assert.Null(weak.Lock()); Assert.Null(data.Sources.Resolve(editor.Client));
    }

    /// <summary>수신 중 외부 소유권/노드를 모두 반납해도 callback과 Poll의 마지막 쓰기 뒤에 최종 해제한다.</summary>
    [Fact]
    public void CallbackAndPollingPinsOutliveAllNodeAndExternalReleases()
    {
        var data = new Devices(); var editor = data.Editor(); editor.Open(6799); bool called = false;
        editor.Dispatch.Version(0x24, 1, 0); editor.Dispatch.Register(0x24, (_, node, _) =>
        {
            Assert.Equal(1u, node.Depth); editor.Dispose(); editor.CloseOwnedConnections(); Assert.False(editor.Released);
            using NativeBattleSource delivery = Assert.IsType<NativeBattleSource>(data.Sources.Resolve(node)); Assert.Same(editor, delivery.Device); called = true;
        });
        Assert.True(editor.Send(9, Message())); Assert.Equal(1, editor.Poll()); Assert.True(called); Assert.True(editor.Released);
        Assert.Equal(0u, editor.Client.Depth | editor.Pending.Depth); Assert.False(editor.ClientAlive || editor.PendingAlive || editor.ListenerAlive);
    }

    /// <summary>송신 observer의 마지막 노드 반납 뒤에도 실제 송신 부모는 현재 노드를 재조회한 뒤 반환한다.</summary>
    [Fact]
    public void SendParentPinPreservesObserverPrefixAndRejectsRetiredNodeCopy()
    {
        var data = new Devices(); var editor = data.Editor(); editor.Open(6799); editor.Poll(); bool observed = false;
        editor.Dispatch.ObservePacket(0x24, (_, direction) =>
        {
            Assert.Equal(1u, direction); editor.Dispose(); editor.CloseOwnedConnections(); Assert.False(editor.Released); observed = true;
        });
        Assert.False(editor.SendMutable(9, Message())); Assert.True(observed); Assert.True(editor.Released); Assert.Equal(0, editor.QueuedFrames);
    }

    /// <summary>App 최종 정리는 실제 Source를 유지한 채 정상/음수 노드 뒤 원래 Editor listener를 닫는다.</summary>
    [Fact]
    public void ShutdownKeepsSourceThroughNodeThenListenerEffects()
    {
        var data = new Devices(); var editor = data.Editor(); editor.Open(6799); editor.Poll(); editor.Dispose(); Assert.False(editor.Released);
        data.Sources.Shutdown(() =>
        {
            // 실제 Client 앱 종료 부모는 정상22칸뿐 아니라 음수 수락 끝과 잔류 노드까지 반납한다.
            data.Registry.ShutdownTrackedDevices(); Assert.False(editor.Released); Assert.True(editor.ListenerAlive); data.Trace.Add("nodes");
        });
        Assert.True(editor.Released); Assert.False(editor.ListenerAlive); Assert.Null(data.Sources.Resolve(editor.Listener));
        Assert.Equal(new[] { "close:9", "free:9", "close:4294967295", "free:4294967295", "nodes", "close:0", "free:0" }, data.Trace);
    }

    /// <summary>노드 정리 실패는 원래 장부/접속 상태를 남기며 listener 종료와 장부 비우기를 앞당기지 않는다.</summary>
    [Fact]
    public void ShutdownFailurePreservesRoutesUntilOriginalEffectsCanFinish()
    {
        var data = new Devices(); using var editor = data.Editor(); editor.Open(6799); var failure = new InvalidOperationException("명시 노드 반납 실패");
        Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => data.Sources.Shutdown(() => throw failure)));
        Assert.True(editor.ListenerAlive && editor.ClientAlive); Assert.Empty(data.Trace);
        using (NativeBattleSource delivery = Assert.IsType<NativeBattleSource>(data.Sources.Resolve(editor.Client))) Assert.Same(editor, delivery.Device);
        data.Sources.Shutdown(data.Registry.CloseAll); Assert.False(editor.ListenerAlive || editor.ClientAlive); Assert.Null(data.Sources.Resolve(editor.Client));
    }

    /// <summary>새 복합 장치가 같은 표에 공개되어도 기존 Editor 노드를 자기 주소로 가장하지 않는다.</summary>
    [Fact]
    public void MixedRoutesSelectByPhysicalNodeInsteadOfLatestSenderNumber()
    {
        var data = new Devices(); using var editor = data.Editor(); editor.Open(6799);
        using var composite = new CompositeMissionTransport(CompositeTransportRole.InternalMission, data.Players, () => true, data.Hooks(), data.Registry, data);
        data.Sources.Publish(composite);
        using NativeBattleSource selected = Assert.IsType<NativeBattleSource>(data.Sources.Resolve(editor.Client));
        Assert.Same(editor, selected.Device); Assert.Same(editor, selected.Network.Editor); Assert.Null(selected.Network.Composite);
        Assert.False(composite.SharesNetwork(selected.Network)); editor.CloseOwnedConnections();
    }

    /// <summary>대기 복구는 재결합 후 현재 Network를 재조회하지 않고 원래 배송의 각 약한 참조를 사용한다.</summary>
    [Fact]
    public void WeakDeliveryRestoresOriginalNetworkAcrossCompositeRebinding()
    {
        var data = new Devices(); object originalOwner = new(), replacementOwner = new();
        using var composite = new CompositeMissionTransport(CompositeTransportRole.InternalMission, data.Players, () => true, data.Hooks(), data.Registry, originalOwner);
        data.Sources.Publish(composite);
        NativeBattleSource delivery = Assert.IsType<NativeBattleSource>(data.Sources.Resolve(composite.InternalTransport.Client));
        Assert.Same(originalOwner, delivery.Network.Lifetime); var weak = new WeakNativeBattleSource(delivery); delivery.Dispose();
        composite.RebindWorld(CompositeTransportRole.InternalMission, data.Players, () => true, data.Hooks(), replacementOwner);
        using NativeBattleSource restored = Assert.IsType<NativeBattleSource>(weak.Lock()); Assert.Same(originalOwner, restored.Network.Lifetime);
        Assert.Same(composite, restored.Device); Assert.Same(composite, restored.Network.Composite);
        using NativeBattleSource current = Assert.IsType<NativeBattleSource>(data.Sources.Resolve(composite.InternalTransport.Client)); Assert.Same(replacementOwner, current.Network.Lifetime);
    }

    /// <summary>잘못된 표/끝난 장치 공개와 배송 반납 뒤 물리 접근은 해당 경계에서 거부한다.</summary>
    [Fact]
    public void RejectsForeignRegistryAndExpiredDeliveryWithoutCreatingConnections()
    {
        var data = new Devices(); using var foreign = new EditorLocalTransport(data.Players, () => true, data.Hooks());
        Assert.Throws<ArgumentException>(() => data.Sources.Publish(foreign)); Assert.Empty(data.Trace);
        var editor = data.Editor(); NativeBattleSource delivery = Assert.IsType<NativeBattleSource>(data.Sources.Resolve(editor.Client));
        var weak = new WeakNativeBattleSource(delivery); delivery.Dispose(); Assert.Throws<ObjectDisposedException>(() => delivery.Device);
        Assert.Throws<ObjectDisposedException>(() => delivery.Network); editor.Dispose(); Assert.True(editor.Released);
        Assert.Null(weak.Lock()); Assert.Throws<ArgumentException>(() => data.Sources.Publish(editor));
    }
}
