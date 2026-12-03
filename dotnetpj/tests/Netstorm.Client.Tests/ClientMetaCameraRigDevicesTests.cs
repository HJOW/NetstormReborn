using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 현재 메타 전역과 실제 Session/Kernel의 카메라 진입점을 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 부모 관문과 메타 인트로 장치 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>아직 알려지지 않은 Player는 Session·Kernel 또는 배경을 요구하지 않는다.</summary>
    [Fact]
    public void MetaIntroWithoutKnownPlayerSkipsCurrentDevices()
    {
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new());
        var surface = new ClientSurfaceGlobals(game, new(local), new Kernel(), () => 0); var challenge = new ClientChallengeGlobals();
        var devices = new ClientMetaCameraRigDevices(surface, challenge, local, () => throw new InvalidOperationException("배경 조회 금지"));
        devices.StartIntro(); Assert.Equal(0u, challenge.Projection.Camera.Animating);
        surface.Storage.OwnerMode.Challenge = true; Assert.True(challenge.Prepare()); game.Player.PlayerKnown = 1; game.Player.BattleOwner = 5;
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(5).Span.Slice(0xb8, 4), 42);
        Assert.Equal(42u, devices.CurrentObject()); game.Player.PlayerKnown = 0; Assert.Equal(0u, devices.CurrentObject());
    }

    /// <summary>실제 현재 참가자의 Rig를 인트로로 부착하고 다음 요청에서 같은 프로세스를 재사용한다.</summary>
    [Fact]
    public void MetaIntroAttachesAndReusesCurrentParticipantRig()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true, bindPackets: false, actualTransmission: true);
        var game = surface.Gameplay; var local = surface.Clock.LocalState; var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare());
        var cloud = new ClientKencloudGlobals(); var devices = new ClientMetaCameraRigDevices(surface, challenge, local, () => cloud);
        game.Authority.Server = false; game.Player.PlayerKnown = 1; game.Player.BattleOwner = 5; surface.Storage.OwnerMode.Challenge = true;
        _ = session.BuildWorldDeletionRootDevices();
        using (var runtime = HostMissionRuntime.Create(session, surface.Storage, []))
        {
            int sid = surface.Storage.CreateAsset(challenge.ParticipantType, 2); surface.Storage.SetAssetKind(sid, 5);
            BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(5).Span.Slice(0xb8, 4), (uint)sid);
            devices.StartIntro(); Assert.Equal(1u, challenge.Projection.Camera.Animating);
            var rig = Enumerable.Range(1, checked((int)session.Kernel.Capacity())).Select(pid => session.Kernel.Get((uint)pid)).OfType<NativeCameraRig>().Single();
            Assert.Equal(sid, rig.Parent()); Assert.Equal(-12f, BinaryPrimitives.ReadSingleLittleEndian(rig.Fields.Span[0x24..]));
            devices.StartIntro();
            Assert.Same(rig, Enumerable.Range(1, checked((int)session.Kernel.Capacity())).Select(pid => session.Kernel.Get((uint)pid)).OfType<NativeCameraRig>().Single());
            Assert.Equal(1u, challenge.Projection.Camera.Animating);
            rig.RunFrame(); Assert.Equal(-12f, challenge.Projection.Camera.Height); Assert.False(game.RuntimeCallActive(session));
            surface.Processes.Host().Kill(rig, 0x10); session.DestroyWorldObject(sid, 0); Assert.Equal(0u, challenge.Projection.Camera.Animating);
        }
        session.ReleasePlayerRecordViews();
    }
}
