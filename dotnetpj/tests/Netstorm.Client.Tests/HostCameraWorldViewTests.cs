using System.Reflection;
using System.Runtime.Versioning;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Audio;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Core.Display;
using Netstorm.Core.Original;

// 현재 카메라의 표면·효과·위치 음향 수명과 전달 순서를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 Session과 장기 음향 상태의 카메라 뷰 검사다.</summary>
[SupportedOSPlatform("windows")]
public sealed class HostCameraWorldViewTests
{
    /// <summary>메타 표면은 일반 미션 효과·음향 장치 없이 현재 카메라와 동일 Runtime만 사용한다.</summary>
    [Fact]
    public void MetaSurfaceUsesCurrentCameraWithoutMissionEffects()
    {
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new());
        var cloud = new ClientKencloudGlobals(); var templates = new CampaignTemplateStorage();
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => 0,
            installDevices: owner => owner.Storage.BindSerializationGlobals(templates.SerializationGlobals), worldRedraw: cloud.WorldRedrawBox);
        var session = new HostSession(surface.Kernel, new(17), new(23), sharedSurface: surface, sharedTemplates: templates);
        var renderer = new Renderer(640, 480); ScreenRect map = new(4, 5, 600, 450);
        RawCameraView.Initialize(game.Camera.Snapshot); RawCameraView.SetPixels(game.Camera.Snapshot, 17, 29);
        new ClientRendererDevices(game, surface, cloud, () => renderer, () => map).BindSurfaceDisplay();
        using (var runtime = HostMissionRuntime.Create(session, surface.Storage, []))
        {
            HostCameraWorldView.PublishMetaSurface(surface, session, map, () => renderer);
            var view = surface.Storage.CurrentDisplayView();
            Assert.Equal(17, view.CameraX); Assert.Equal(29, view.CameraY); Assert.Equal(new DisplayRect(4, 5, 600, 450), view.Viewport);
            Assert.False(game.RuntimeCallActive(session));
            RawCameraView.SetPixels(game.Camera.Snapshot, 40, 50);
            HostCameraWorldView.PublishMetaSurface(surface, session, map, () => renderer);
            Assert.Equal(40, surface.Storage.CurrentDisplayView().CameraX); Assert.Equal(50, surface.Storage.CurrentDisplayView().CameraY);
        }
        session.ReleasePlayerRecordViews();
    }

    /// <summary>실제 현재 뷰를 표면→효과→음향에 전달하고 콜백 뒤 카메라를 다시 읽는다.</summary>
    [Fact]
    public void PublishesActualCurrentOwnersInOrderAndKeepsRuntimePinned()
    {
        if (!OperatingSystem.IsWindows()) return;
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new());
        var cloud = new ClientKencloudGlobals(); var templates = new CampaignTemplateStorage();
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => 0,
            installDevices: owner => owner.Storage.BindSerializationGlobals(templates.SerializationGlobals), worldRedraw: cloud.WorldRedrawBox);
        var session = new HostSession(surface.Kernel, new(17), new(23), sharedSurface: surface, sharedTemplates: templates);
        var renderer = new Renderer(640, 480); ScreenRect map = new(4, 5, 600, 450);
        RawCameraView.Initialize(game.Camera.Snapshot); RawCameraView.SetPixels(game.Camera.Snapshot, 17, 29);
        new ClientRendererDevices(game, surface, cloud, () => renderer, () => map).BindSurfaceDisplay();
        using var audio = new HostMissionAudio(new HostStartupScene(GameDataLocator.FindDataDirectory()!), () => 0);
        var state = (SoundState)(typeof(HostMissionAudio).GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(audio)!);
        var events = new List<string>();
        using (var runtime = HostMissionRuntime.Create(session, surface.Storage, []))
        {
            HostCameraWorldView.Publish(surface, session, map, () => renderer,
                rect =>
                {
                    Assert.True(game.RuntimeCallActive(session)); Assert.Equal(new DisplayRect(4, 5, 600, 450), rect);
                    var view = surface.Storage.CurrentDisplayView(); Assert.Equal(17, view.CameraX); Assert.Equal(29, view.CameraY);
                    events.Add("효과"); RawCameraView.SetPixels(game.Camera.Snapshot, 40, 50);
                },
                view => { Assert.True(game.RuntimeCallActive(session)); events.Add("음향"); audio.SetView(view); });
            Assert.Equal(new[] { "효과", "음향" }, events);
            Assert.Equal(new SoundView(40, 50, 4, 5, 600, 450), state.View);
            Assert.False(audio.DeviceReady); Assert.False(game.RuntimeCallActive(session));
            int soundCalls = 0;
            Assert.Throws<InvalidOperationException>(() => HostCameraWorldView.Publish(surface, session, map, () => renderer,
                _ => throw new InvalidOperationException("효과 실패"), _ => soundCalls++));
            Assert.Equal(0, soundCalls); Assert.False(game.RuntimeCallActive(session));
        }
        session.ReleasePlayerRecordViews();
    }
}
