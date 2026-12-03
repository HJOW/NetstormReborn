using Netstorm.Client.Display;

// 같은 Client의 현재 화면과 UI를 장기 섬 Rig 장치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>메타 섬 애니메이터가 사용하는 실제 Client 장치 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>매 호출 현재 화면과 메뉴를 조회하며 같은 장기 Host의 섬 Rig를 얻는다.</summary>
    public NativeIslandRig AcquireNativeIslandRig(uint sid, float height, uint kill)
    {
        var devices = new ClientMetaRigDevices(_surfaceGlobals, _challenge,
            () => new MetaProjectionView(_gameplay.Camera.RendererView, NativeMapView(), _driver.Screen.Width, _driver.Screen.Height),
            () => (_mainMenu ?? throw new InvalidOperationException("메타 Rig 현재 Gump 장치 미설치")).Tree);
        return devices.Acquire(sid, height, kill);
    }
}
