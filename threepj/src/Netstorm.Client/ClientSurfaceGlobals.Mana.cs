using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 같은 장기 카메라와 실제 위치 음향을 Native 마나 볼트에 제공한다.
namespace Netstorm.Client;

/// <summary>미션 전후 동일한 Client의 카메라와 음향 선택기를 유지한다.</summary>
public sealed partial class ClientSurfaceGlobals
{
    /// <summary>첫 World 전에 현재 snapshot과 실제 음향을 연결하며 호출마다 현재 카메라를 읽는다.</summary>
    public void BindNativeManaDevices(Action<float, float, string> sound)
    {
        ArgumentNullException.ThrowIfNull(sound);
        Storage.BindManaDevices(new RawSurfaceManaDevices
        {
            Sound = sound,
            Project = (x, y) => { ScreenPoint point = RawCameraView.Project(Gameplay.Camera.Snapshot, x, y); return (point.X, point.Y); },
            Inverse = (x, y) => RawCameraView.ScreenToWorld(Gameplay.Camera.Snapshot, x, y),
        });
    }
}
