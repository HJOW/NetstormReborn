using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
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
            session.DestroyWorldObject((int)sid, 0); session.DestroyWorldObject((int)animated, 0);
            Assert.NotEqual(0, session.Pool.Slot((int)sid)[11] & RawSidPool.FreeBit);
            Assert.NotEqual(0, session.Pool.Slot((int)animated)[11] & RawSidPool.FreeBit);
        }
        session.ReleasePlayerRecordViews();
    }
}
