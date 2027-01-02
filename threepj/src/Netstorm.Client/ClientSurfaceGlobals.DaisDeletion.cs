using Netstorm.Core.Original;

// 장기 가상 삭제가 선택한 제단·다이스 효과만 현재 실제 Session에 위임한다.
namespace Netstorm.Client;

/// <summary>같은 Client 장기 저장소와 실제 현재 의식 세션의 삭제 경계다.</summary>
public sealed partial class ClientSurfaceGlobals
{
    /// <summary>첫 World 대여 전 세 가상 삭제 장치만 설치하며 실제 객체를 수정하지 않는다.</summary>
    public void BindNativeDaisDeletionDevices()
    {
        Storage.BindDaisLifecycle(new RawSurfaceStorage.RawSurfaceDaisLifecycle
        {
            AltarPre = (sid, flags) => CallDamageableSession(session => session.RunNativeAltarPreDestroy(sid, flags)),
            DaisPre = (sid, flags) => CallDamageableSession(session => session.RunNativeDaisPreDestroy(sid, flags)),
            DaisPost = (sid, flags) => CallDamageableSession(session => session.RunNativeDaisPostDestroy(sid, flags)),
        });
    }
}
