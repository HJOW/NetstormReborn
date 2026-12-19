// 장기 가상 삭제가 선택한 비행장 홈 통지만 현재 실제 Session에 위임한다.
namespace Netstorm.Client;

/// <summary>같은 Client 장기 저장소와 실제 현재 세션의 비행장 홈 통지 경계다.</summary>
public sealed partial class ClientSurfaceGlobals
{
    /// <summary>첫 World 대여 전 세 비행장 홈 통지(가상34) 장치만 설치하며 실제 객체를 수정하지 않는다.</summary>
    /// <remarks>사용법은 다이스·제단 삭제 장치와 같은 자리에서 한 번 부른다. 연결이 없어 비행 유닛이 죽는 순간
    /// 게임이 종료되던 결함을 고치려고 2026-12-19 2.293에서 추가했다. 근거: cpppj <c>client/RawSurfaceAssetNotice.cpp</c>.</remarks>
    public void BindNativeAviaryHomeDevices()
    {
        Storage.BindAviaryHome((home, method) => CallDamageableSession(session => session.RunNativeAviaryHomeNotice(checked((ushort)home), method)));
    }
}
