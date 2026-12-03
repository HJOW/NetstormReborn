using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

// 실제 Session 공장·공유 Pool과 게임 난수의 메타 표식 장치를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 장기 자산 공장과 난수의 메타 구역 마커 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 원본 자산으로 표식을 생성하고 현재 TYPE·프레임과 같은 난수 상태를 사용한다.</summary>
    [Fact]
    public void CreatesActualGlyphAndUsesCurrentFramesAndRandom()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true, bindPackets: false, actualTransmission: true);
        var game = surface.Gameplay; game.Authority.Server = false;
        var gameRandom = session.Game; var random = new ClientRandomGlobals(gameRandom, new(), new(), new());
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare()); surface.Storage.OwnerMode.Challenge = true;
        var fixture = new GumpFontFixture("gumptext");
        var tree = new GumpButtonTree(640, 480, GumpBackgroundTestAssets.Assets(), 82, 0, new(9, 243, 57), fixture.Fonts,
            new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var renderer = new Renderer(640, 480); renderer.ClearDirty(); RawCameraView.Initialize(game.Camera.Snapshot);
        var refresh = new ClientMetaSpriteRefresh(surface, challenge, () => tree, () => new(0, 0, 640, 480), () => renderer);
        surface.Storage.BindDisplayDevices(new() { View = () => new() { Zoom = 65536 }, Suppressed = () => false, Invalidate = (_, _) => { }, MetaRefresh = refresh.Refresh });
        _ = session.BuildWorldDeletionRootDevices();
        var devices = new ClientMetaSceneMarkerDevices(surface, challenge, random,
            () => new(game.Camera.Snapshot, new(0, 0, 640, 480), 1024, 768), () => tree);
        using (var runtime = HostMissionRuntime.Create(session, surface.Storage, []))
        {
            var hooks = devices.Hooks(); uint sid = hooks.Create!(challenge.ZoneGlyphType, 2);
            Assert.NotEqual(0u, sid); Assert.Equal(challenge.ZoneGlyphType, hooks.Raw!(sid).Span[10]);
            uint count = hooks.FrameCount!(sid); Assert.Equal(unchecked((uint)surface.Storage.Shapes[(int)challenge.ZoneGlyphType].FrameCount), count);
            Assert.NotEqual(0u, count); var expected = new GameRandom(gameRandom.State()); Assert.Equal(expected.Next(count), hooks.SelectFrame!(count));
            Assert.Equal(expected.State(), gameRandom.State());
            surface.Storage.Shapes[(int)challenge.ZoneGlyphType].FrameCount = -1;
            Assert.Equal(uint.MaxValue, hooks.FrameCount!(sid)); surface.Storage.Shapes[(int)challenge.ZoneGlyphType].FrameCount = unchecked((int)count);
            Assert.Throws<ArgumentOutOfRangeException>(() => hooks.SelectFrame!(0)); Assert.Equal(expected.State(), gameRandom.State());
            hooks.SetKind!(sid, 0x11223344); Assert.Equal(0x3344, BinaryPrimitives.ReadUInt16LittleEndian(hooks.Raw!(sid).Span[12..]));
            Assert.Throws<ArgumentOutOfRangeException>(() => hooks.Raw!(65536));
            session.DestroyWorldObject((int)sid, 0);
            Assert.NotEqual(0, session.Pool.Slot((int)sid)[11] & RawSidPool.FreeBit);
        }
        session.ReleasePlayerRecordViews();
    }
}
