using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Net;
using Netstorm.Tests;

// 실제 세션과 표면에서 메타 전투 객체 공장과 Rig를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>원격 전투 생성의 실제 공장과 애니메이션 수명 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>기존 표시와 새 표시를 각각 생성하고 실제 같은 Pool과 Rig를 반환한다.</summary>
    [Fact]
    public void MetaBattleCreatesActualObjectsAndEntersActualRig()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true, bindPackets: false, actualTransmission: true);
        var game = surface.Gameplay; game.Authority.Server = false; surface.Storage.OwnerMode.Challenge = true;
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare());
        var fixture = new GumpFontFixture("gumptext");
        var tree = new GumpButtonTree(640, 480, GumpBackgroundTestAssets.Assets(), 82, 0, new(9, 243, 57), fixture.Fonts,
            new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var renderer = new Renderer(640, 480); renderer.ClearDirty(); RawCameraView.Initialize(game.Camera.Snapshot);
        var refresh = new ClientMetaSpriteRefresh(surface, challenge, () => tree, () => new(0, 0, 640, 480), () => renderer);
        surface.Storage.BindDisplayDevices(new() { View = () => new() { Zoom = 65536 }, Suppressed = () => false, Invalidate = (_, _) => { }, MetaRefresh = refresh.Refresh });
        _ = session.BuildWorldDeletionRootDevices();
        var view = new MetaProjectionView(game.Camera.Snapshot, new(0, 0, 640, 480), 640, 480);
        var devices = new ClientMetaBattleObjects(surface, challenge, () => view, () => tree, _ => { });
        using (var runtime = HostMissionRuntime.Create(session, surface.Storage, []))
        {
            var first = new ClientMetaBattleCreateData(2, [1, 2, 3, 4, 5, 6], BitConverter.SingleToUInt32Bits(10), BitConverter.SingleToUInt32Bits(20), 2);
            ClientMetaBattleCreate.Construct(challenge.Battle(2), first, devices.Hooks());
            uint sid = BinaryPrimitives.ReadUInt32LittleEndian(challenge.Battle(2).Span[0x20..]);
            Assert.NotEqual(0u, sid); Assert.Equal(challenge.BattleType, session.Pool.Slot((int)sid)[10]);
            Assert.Equal(2, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot((int)sid)[12..])); Assert.Equal(0, session.Kernel.Size());
            var next = first with { Id = 3, Existing = 0 }; ClientMetaBattleCreate.Construct(challenge.Battle(3), next, devices.Hooks());
            uint animated = BinaryPrimitives.ReadUInt32LittleEndian(challenge.Battle(3).Span[0x20..]);
            Assert.NotEqual(0u, animated); var rig = new ClientMetaRigDevices(surface, challenge, () => view, () => tree).Acquire(animated, 12, 0);
            Assert.Equal((int)animated, rig.Parent()); Assert.Equal(1, session.Kernel.Size());
            Assert.Equal(10u, BinaryPrimitives.ReadUInt32LittleEndian(rig.Fields.Span[0x70..]));
            Assert.Equal(12f, BinaryPrimitives.ReadSingleLittleEndian(rig.Fields.Span[0x24..]));
            Assert.Equal(0f, BinaryPrimitives.ReadSingleLittleEndian(rig.Fields.Span[0x18..]));
            surface.Processes.Host().Kill(rig, 0x10); Assert.Equal(0, session.Kernel.Size());
            // 같은 고정 수신기가 새 전투에만 실제 Runtime을 보유하고 공장을 호출한다.
            var hooks = devices.Hooks(); var originalPin = hooks.Pin!; var originalCreate = hooks.Create!; int pins = 0;
            hooks.Pin = () => { pins++; return originalPin(); };
            hooks.Create = (type, flags) => { Assert.True(game.RuntimeCallActive(session)); return originalCreate(type, flags); };
            var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new PacketDispatchHooks
            { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
            ClientMetaBattleCreate.Install(dispatch, new() { Challenge = challenge, Assertion = surface.Storage.AssertDisplay, Log = _ => { } },
                () => surface.Storage.OwnerMode.Challenge, () => hooks);
            byte[] packet = new byte[20]; packet[1] = 0x23; packet[4] = 4; packet[5] = 2;
            BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(0x0c), 10); BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(0x10), 20);
            dispatch.InvokeDirect(0x23, 0, null, packet); Assert.Equal(1, pins); Assert.False(game.RuntimeCallActive(session));
            uint received = BinaryPrimitives.ReadUInt32LittleEndian(challenge.Battle(4).Span[0x20..]); Assert.NotEqual(0u, received);
            dispatch.InvokeDirect(0x23, 0, null, packet); Assert.Equal(1, pins);
            // 실제 제거 수신은 같은 전투 객체에 위쪽 하차 Rig를 부착하고 기록을 지운다.
            ClientMetaBattleRemove.Install(dispatch, new() { Challenge = challenge, Assertion = surface.Storage.AssertDisplay,
                Log = _ => { }, Leave = devices.Leave }, () => surface.Storage.OwnerMode.Challenge);
            dispatch.InvokeDirect(0x24, 0, null, new byte[] { 1, 0x24, 5, 0, 4 });
            Assert.False(game.RuntimeCallActive(session)); Assert.Equal(0, challenge.Battle(4).Span[0]);
            var leaving = new ClientMetaRigDevices(surface, challenge, () => view, () => tree).Acquire(received, 0, 1);
            Assert.Equal((int)received, leaving.Parent()); Assert.Equal(1, session.Kernel.Size());
            Assert.Equal(12f, BinaryPrimitives.ReadSingleLittleEndian(leaving.Fields.Span[0x18..]));
            Assert.Equal(30u, BinaryPrimitives.ReadUInt32LittleEndian(leaving.Fields.Span[0x70..]));
            Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(leaving.Fields.Span[0x74..]) & 1);
            surface.Processes.Host().Kill(leaving, 0x10); Assert.Equal(0, session.Kernel.Size());
            // 이미 부착된 Rig는 새로 만들지 않고 같은 객체를 하차 상태로 전환한다.
            var existing = new ClientMetaRigDevices(surface, challenge, () => view, () => tree).Acquire(animated, 12, 0);
            NativeIslandRigFactory.EnterBattle(existing, 10);
            dispatch.InvokeDirect(0x24, 0, null, new byte[] { 1, 0x24, 5, 0, 3 });
            Assert.Same(existing, new ClientMetaRigDevices(surface, challenge, () => view, () => tree).Acquire(animated, 0, 1));
            Assert.Equal(1, session.Kernel.Size()); Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(existing.Fields.Span[0x74..]) & 1);
            Assert.Equal(30u, BinaryPrimitives.ReadUInt32LittleEndian(existing.Fields.Span[0x70..]));
            surface.Processes.Host().Kill(existing, 0x10); Assert.Equal(0, session.Kernel.Size());
            // 실제 참가자 객체의 기존 Rig를 재사용하고 현재 기록 좌표만 목표로 바꾼다.
            int movingSid = surface.Storage.CreateAsset(challenge.ParticipantType, 2); surface.Storage.SetAssetKind(movingSid, 5);
            Memory<byte> moving = challenge.Participant(5); BinaryPrimitives.WriteUInt32LittleEndian(moving.Span.Slice(0xb8, 4), (uint)movingSid);
            BinaryPrimitives.WriteSingleLittleEndian(moving.Span.Slice(0x9c, 4), 21.5f); BinaryPrimitives.WriteSingleLittleEndian(moving.Span.Slice(0xa0, 4), -3.25f);
            var movingDevices = new ClientMetaRigDevices(surface, challenge, () => view, () => tree);
            var movingRig = movingDevices.Acquire((uint)movingSid, 12, 1); movingDevices.MoveParticipant(moving);
            Assert.Same(movingRig, movingDevices.Acquire((uint)movingSid, 0, 0));
            Assert.Equal(21.5f, BinaryPrimitives.ReadSingleLittleEndian(movingRig.Fields.Span.Slice(0x10, 4)));
            Assert.Equal(-3.25f, BinaryPrimitives.ReadSingleLittleEndian(movingRig.Fields.Span.Slice(0x14, 4)));
            Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(movingRig.Fields.Span.Slice(0x70, 4)));
            // 원문 SetKill은 이미 종료 표식이 있는 Rig를 다시 살리지 않는다.
            Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(movingRig.Fields.Span.Slice(0x74, 4)) & 1);
            surface.Processes.Host().Kill(movingRig, 0x10); session.DestroyWorldObject(movingSid, 0); Assert.Equal(0, session.Kernel.Size());
            // 자기 및 다른 참가자 입장은 실제 같은 객체의 Rig를 만들고 현재 Runtime을 반납한다.
            foreach (var (id, self, expectedFlags) in new[] { (8, true, 0x18u), (9, false, 8u) })
            {
                int enterSid = surface.Storage.CreateAsset(challenge.ParticipantType, 2);
                surface.Storage.SetAssetKind(enterSid, (uint)id);
                devices.EnterParticipant((uint)enterSid, self);
                Assert.False(game.RuntimeCallActive(session));
                var enterRig = new ClientMetaRigDevices(surface, challenge, () => view, () => tree).Acquire((uint)enterSid, 0, 0);
                Assert.Equal(-12f, BinaryPrimitives.ReadSingleLittleEndian(enterRig.Fields.Span[0x24..]));
                Assert.Equal(0f, BinaryPrimitives.ReadSingleLittleEndian(enterRig.Fields.Span[0x18..]));
                Assert.Equal(expectedFlags, BinaryPrimitives.ReadUInt32LittleEndian(enterRig.Fields.Span[0x28..]) & 0x18u);
                Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(enterRig.Fields.Span[0x70..]));
                devices.EnterParticipant((uint)enterSid, !self);
                Assert.Same(enterRig, new ClientMetaRigDevices(surface, challenge, () => view, () => tree).Acquire((uint)enterSid, 0, 0));
                Assert.Equal(self ? 8u : 0x18u, BinaryPrimitives.ReadUInt32LittleEndian(enterRig.Fields.Span[0x28..]) & 0x18u);
                surface.Processes.Host().Kill(enterRig, 0x10); session.DestroyWorldObject(enterSid, 0); Assert.Equal(0, session.Kernel.Size());
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => devices.EnterParticipant(uint.MaxValue, false));
            Assert.False(game.RuntimeCallActive(session));
            // 참가자 제거 수신은 실제 Chat을 정리한 뒤 방향에 따라 같은 Rig를 하차시킨다.
            var chat = new ClientChatGlobals(OriginalEdition.Patch1078, () => 999); int infoRefreshes = 0;
            ClientMetaParticipantRemove.Install(dispatch, new() { Challenge = challenge, OwnerModeChallenge = () => true,
                Assertion = surface.Storage.AssertDisplay, Log = _ => { }, Chat = chat.Channels.Forget,
                Leave = devices.LeaveParticipant, RefreshInfo = () => infoRefreshes++ });
            // 두 방향 모두 실제 참가자 객체와 기록을 만들고 제거 뒤 객체를 반납한다.
            foreach (var (id, flags, height, delay) in new[] { (6, (byte)1, -12f, 0xffffffe1u), (7, (byte)0x21, 12f, 30u) })
            {
                int peerSid = surface.Storage.CreateAsset(challenge.ParticipantType, 2); Assert.NotEqual(0, peerSid);
                surface.Storage.SetAssetKind(peerSid, (uint)id);
                Memory<byte> peer = challenge.Participant((uint)id); peer.Span[0x64] = flags;
                BinaryPrimitives.WriteUInt32LittleEndian(peer.Span.Slice(4, 4), (uint)(100 + id));
                BinaryPrimitives.WriteUInt32LittleEndian(peer.Span.Slice(0xb8, 4), (uint)peerSid);
                Assert.Equal(0, chat.Channels.Add((uint)(100 + id), "Peer", 1));
                dispatch.InvokeDirect(0x21, 0, null, new byte[] { 1, 0x21, 6, 0, 1, (byte)id });
                Assert.All(chat.Records[..48], value => Assert.Equal(0, value)); Assert.Equal(0, peer.Span[0x64]);
                var peerRig = new ClientMetaRigDevices(surface, challenge, () => view, () => tree).Acquire((uint)peerSid, 0, 1);
                Assert.Equal(height, BinaryPrimitives.ReadSingleLittleEndian(peerRig.Fields.Span[0x18..]));
                Assert.Equal(delay, BinaryPrimitives.ReadUInt32LittleEndian(peerRig.Fields.Span[0x70..]));
                Assert.False(game.RuntimeCallActive(session)); surface.Processes.Host().Kill(peerRig, 0x10);
                session.DestroyWorldObject(peerSid, 0); Assert.Equal(0, session.Kernel.Size());
            }
            Assert.Equal(2, infoRefreshes);
            // 잘못된 객체에서 실패하더라도 같은 Runtime 대여는 반드시 반납한다.
            Assert.Throws<ArgumentOutOfRangeException>(() => devices.Leave(uint.MaxValue));
            Assert.False(game.RuntimeCallActive(session));
            // 실제 공장 실패에서도 앞선 전투 기록은 유지하고 Runtime 대여는 반납한다.
            hooks.Create = (_, _) => { Assert.True(game.RuntimeCallActive(session)); throw new InvalidOperationException("공장 실패"); };
            packet[4] = 5; Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x23, 0, null, packet));
            Assert.Equal(2, pins); Assert.False(game.RuntimeCallActive(session)); Assert.Equal(1, challenge.Battle(5).Span[0]);
            session.DestroyWorldObject((int)received, 0); Assert.NotEqual(0, session.Pool.Slot((int)received)[11] & RawSidPool.FreeBit);
            session.DestroyWorldObject((int)sid, 0); session.DestroyWorldObject((int)animated, 0);
            Assert.NotEqual(0, session.Pool.Slot((int)sid)[11] & RawSidPool.FreeBit);
            Assert.NotEqual(0, session.Pool.Slot((int)animated)[11] & RawSidPool.FreeBit);
        }
        session.ReleasePlayerRecordViews();
    }
}
