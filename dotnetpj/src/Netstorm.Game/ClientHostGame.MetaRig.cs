using Netstorm.Client.Display;

// 같은 Client의 현재 화면과 UI를 장기 섬 Rig 장치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>메타 섬 애니메이터가 사용하는 실제 Client 장치 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>매 호출 현재 화면과 메뉴를 조회하며 같은 장기 Host의 섬 Rig를 얻는다.</summary>
    private ClientMetaRigDevices NativeMetaDevices() => new(_surfaceGlobals, _challenge,
            () => new MetaProjectionView(_gameplay.Camera.RendererView, NativeMapView(), _driver.Screen.Width, _driver.Screen.Height),
            () => (_mainMenu ?? throw new InvalidOperationException("메타 Rig 현재 Gump 장치 미설치")).Tree);
    /// <summary>같은 장기 Host에서 지정 부모의 섬 Rig를 얻는다.</summary>
    public NativeIslandRig AcquireNativeIslandRig(uint sid, float height, uint kill) => NativeMetaDevices().Acquire(sid, height, kill);
    /// <summary>같은 현재 장기 표시 실행기로 특정 객체의 가상 갱신을 실행한다.</summary>
    public void RefreshNativeMetaObject(uint sid) => NativeMetaDevices().RefreshObject(sid);
    /// <summary>현재 화면 플래그와 투영을 읽어 지정 전투만 갱신한다.</summary>
    public void UpdateNativeMetaBattle(uint battle) => NativeMetaDevices().UpdateBattle(battle, _driver.Screen.Flags);
    /// <summary>현재 UI와 화면 getter를 실제 참가자 표시 장치에 연결한다.</summary>
    private ClientMetaParticipantDevices NativeParticipantDevices() => new(_surfaceGlobals, _challenge, _localState,
            () => (_mainMenu ?? throw new InvalidOperationException("메타 참가자 현재 Gump 장치 미설치")).Tree,
            () => _htmlText ?? throw new InvalidOperationException("메타 참가자 현재 문자 장치 미설치"),
            () => _driver.Screen,
            () => new MetaProjectionView(_gameplay.Camera.RendererView, NativeMapView(), _driver.Screen.Width, _driver.Screen.Height),
            TranslateNativeChatText);
    /// <summary>지정 참가자와 원본 하위 BYTE 마스크를 현재 실제 UI·문자 장치로 갱신한다.</summary>
    public void UpdateNativeMetaParticipant(uint participant, uint mask) => NativeParticipantDevices().Update(participant, unchecked((byte)mask));
    /// <summary>현재 UI와 같은 공유 NSInfo를 원본 순서로 재표시한다.</summary>
    public void RefreshNativeMetaNsInfo()
    {
        _ = _mainMenu ?? throw new InvalidOperationException("메타 NSInfo의 현재 Gump 장치 미설치");
        NativeParticipantDevices().RefreshNsInfo(_nsInfoGlobals);
    }
    /// <summary>현재 Session의 World 표시를 준비하고 같은 장기 CS의 메타 주기를 실행한다.</summary>
    public void PollNativeMetaDisplay()
    {
        var startup=_startup ?? throw new InvalidOperationException("메타 주기의 실제 시작 장치 미설치");
        var devices=new ClientMetaPollDevices(_surfaceGlobals,_challenge,_localState,_nsInfoGlobals,startup.Cloud,
            ()=>(_mainMenu??throw new InvalidOperationException("메타 주기의 현재 Gump 장치 미설치")).Tree,
            ()=>_htmlText??throw new InvalidOperationException("메타 주기의 현재 문자 장치 미설치"),
            ()=>_driver.Screen,()=>new MetaProjectionView(_gameplay.Camera.RendererView,NativeMapView(),_driver.Screen.Width,_driver.Screen.Height),
            ()=>NativeRenderer,TranslateNativeChatText);
        devices.PollCurrent();
    }
}
