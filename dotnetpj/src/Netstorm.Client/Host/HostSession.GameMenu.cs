using Netstorm.Core.Original;

namespace Netstorm.Client.Host; // 실제 세션과 게임 메뉴가 같은 SP 소유자를 공유한다.

/// <summary>적재된 미션·전투 세션의 게임 메뉴 준비와 공유 검산 주소를 제공한다.</summary>
public sealed partial class HostSession
{
    /// <summary>메뉴가 실제 적재 완료 세션만 소비하도록 확인한다.</summary>
    private void RequireLoadedGameMenuSession()
    {
        if (!NativeLoaded) throw new InvalidOperationException("게임 메뉴의 적재된 실제 세션 없음");
    }

    /// <summary>게임 메뉴 작성 전 실제 공유 SP 배열을 원본처럼 한 번 회전한다.</summary>
    /// <remarks>cpppj RawCampaignSession::PrepareGameMenus의 00491680 호출이다. 미적재 메타 세션 경로는 별도 결선이 필요하다.</remarks>
    public void PrepareGameMenus()
    {
        RequireLoadedGameMenuSession(); Sp.Rotate();
    }

    /// <summary>메뉴의 검산이 사제·SP와 공유할 같은 장기 DWORD 주소를 빌린다.</summary>
    /// <remarks>cpppj RawCampaignSession::GameMenuTrackingOffset에 대응한다. 별도 값 사본을 만들지 않는다.</remarks>
    public IntBox GameMenuTrackingOffset()
    {
        RequireLoadedGameMenuSession(); return Sp.TrackingOffsetCurrent;
    }
}
