using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 메타 카메라의 실제 Session·깊이·즉시 적용 순서를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 메타 카메라 초기화 경계 검사다.</summary>
public sealed class ClientMetaCameraResetTests
{
    /// <summary>같은 Session과 공유 구역을 사용하는 실제 카메라 입력을 만든다.</summary>
    private static (ClientSurfaceGlobals Surface, HostSession Session, ClientChallengeGlobals Challenge) Scene()
    {
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new()); var templates = new CampaignTemplateStorage();
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => 0, installDevices: owner => owner.Storage.BindSerializationGlobals(templates.SerializationGlobals));
        surface.Storage.InitializeAssetTables([new OriginalTypeRecord()], [new RiftTypeFrames([])], [new SquidDisplayShape()]);
        var session = new HostSession(surface.Kernel, new(17), new(23), sharedSurface: surface, sharedTemplates: templates);
        surface.Storage.OwnerMode.Challenge = true; surface.Storage.OwnerMode.Battle = false;
        game.Camera.Target.Limits[0] = 2048; game.Camera.Target.Limits[1] = 1024;
        return (surface, session, new ClientChallengeGlobals());
    }

    /// <summary>현재 Runtime을 유지하고 실제 깊이 증가 중 공유 갱신과 즉시 적용을 수행한다.</summary>
    [Fact]
    public void UsesCurrentDepthAndSharedRedrawBeforeCommit()
    {
        var (surface, session, challenge) = Scene();
        session.SetWorldLoadingDepth(7);
        using (var runtime = HostMissionRuntime.Create(session, surface.Storage, []))
        {
            int calls = 0;
            ClientMetaCameraReset.Reset(surface, challenge, 640, 480, () =>
            {
                calls++;
                Assert.True(surface.Gameplay.RuntimeCallActive(session));
                Assert.Equal(8u, surface.Storage.LoadingDepth);
                Assert.Equal(1u, surface.WorldRedraw.Value);
                Assert.Equal(1u, session.LocalState.MetaRebuild.Value);
                surface.Storage.LoadingDepth = 12;
            });
            Assert.Equal(1, calls); Assert.Equal(11u, surface.Storage.LoadingDepth);
            Assert.Equal(704, surface.Gameplay.Camera.Target.Pixels[0]);
            float y = (float)(1024.0 * 0.5 * 0.09090909361839294f);
            Assert.Equal(unchecked(-RawCameraView.FtolLow(-11.0 * y) - 240), surface.Gameplay.Camera.Target.Pixels[1]);
        }
        session.ReleasePlayerRecordViews();
    }

    /// <summary>적용 실패에서도 이미 쓴 목표·갱신은 남기고 현재 억제 깊이만 되돌린다.</summary>
    [Fact]
    public void FailedCommitPreservesCurrentPrefixAndRestoresDepth()
    {
        var (surface, session, challenge) = Scene(); session.SetWorldLoadingDepth(7);
        using (var runtime = HostMissionRuntime.Create(session, surface.Storage, []))
        {
            Assert.Throws<InvalidOperationException>(() => ClientMetaCameraReset.Reset(surface, challenge, 640, 480, () => throw new InvalidOperationException("적용 실패")));
            Assert.Equal(7u, surface.Storage.LoadingDepth); Assert.Equal(1u, surface.WorldRedraw.Value); Assert.Equal(1u, session.LocalState.MetaRebuild.Value);
            Assert.Equal(704, surface.Gameplay.Camera.Target.Pixels[0]);
        }
        session.ReleasePlayerRecordViews();
    }

    /// <summary>실제 Commit의 배율 분기가 같은 월드 갱신 값을 기록하고 화면과 스냅샷을 즉시 바꾼다.</summary>
    [Fact]
    public void ActualCommitUsesSharedWorldRedraw()
    {
        var (surface, session, challenge) = Scene();
        Assert.Same(surface.WorldRedraw, session.CameraWorldRedraw);
        session.Gameplay.Camera.InitializeNativeRenderer(640, 480, 128, surface.WorldRedraw, session.Gameplay.MapRevision);
        session.Gameplay.Camera.Target.Limits[0] = 2048;
        session.Gameplay.Camera.Target.Limits[1] = 1024;
        session.Gameplay.Camera.Target.Zoom = 32768;
        surface.WorldRedraw.Value = 7;
        session.BuildCameraFrameDevices(new RawCameraCommitHooks { RedrawRoots = () => { } });
        session.CameraViewport = new RawCameraCommitGlobals(0, 15, 640, 480, new(0, 0, 640, 480), new(0, 0, 640, 480), new(0, 0));
        using (var runtime = HostMissionRuntime.Create(session, surface.Storage, []))
        {
            ClientMetaCameraReset.Reset(surface, challenge, 640, 480, session.CommitCameraNow);
            Assert.Equal(1u, surface.WorldRedraw.Value);
            Assert.Equal(32768u, session.Gameplay.Camera.RendererView.Zoom);
            Assert.Equal(session.Gameplay.Camera.Target.Pixels, session.Gameplay.Camera.RendererView.Pixels);
            Assert.Equal(session.Gameplay.Camera.Target.Pixels, session.Gameplay.Camera.Snapshot.Pixels);
        }
        session.ReleasePlayerRecordViews();
    }

}
