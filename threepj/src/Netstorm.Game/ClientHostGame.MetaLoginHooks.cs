// 메타 로그인 상태가 현재 Game의 실제 장치를 사용하게 한다.
namespace Netstorm.Client.Host;

/// <summary>메타 Challenge 로그인 상태의 실제 Game 전역 결선이다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 상태·카메라·번역·진행 창과 Tell을 선택 시점에 연결한다.</summary>
    public ClientMetaLoginHooks BindNativeMetaLoginHooks() => new()
    {
        Request = state => EnsureNativeStateDispatcher().Request(state),
        ResetCamera = ResetNativeMetaCamera,
        Translate = TranslateNativeChatText,
        Format = ClientMetaLoginText.Format,
        Progress = text => ShowNativeLoginWaiting(text),
        Tell = ShowNativeMetaTell,
    };
}
