// 메타 연결 완료 상태가 현재 Game의 실제 UI와 선택된 수송을 사용하게 한다.
namespace Netstorm.Client.Host;

/// <summary>메타 연결 완료 상태의 Game 장치 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 모달의 실제 serial을 반환하며 모달이 없으면 null이다.</summary>
    private uint? NativeMetaModalSerial()
    {
        var tree = (_mainMenu ?? throw new InvalidOperationException("메타 모달의 실제 메뉴 없음")).Tree;
        uint token = tree.LifeState.CurrentDialog;
        if (token == 0) return null;
        return (tree.Node(token) ?? throw new InvalidOperationException("메타 모달의 실제 노드 없음")).Serial;
    }

    /// <summary>같은 Game UI와 호출자가 소유한 실제 Root 로그인·리스너를 연결한다.</summary>
    /// <param name="rootLogin">현재 수송의 Root 로그인 요청이다.</param>
    /// <param name="listen">현재 수송의 게임 포트 리스너다.</param>
    public ClientMetaConnectedHooks BindNativeMetaConnectedHooks(Action<uint> rootLogin, Action<uint> listen)
    {
        ArgumentNullException.ThrowIfNull(rootLogin); ArgumentNullException.ThrowIfNull(listen);
        return new()
        {
            CloseProgress = CloseNativeMissionLoading, Display = BuildNativeMetaScene,
            RootLogin = rootLogin, Listen = listen, Translate = TranslateNativeChatText,
            Progress = text => ShowNativeLoginWaiting(text), ModalSerial = NativeMetaModalSerial,
            Request = state => EnsureNativeStateDispatcher().Request(state),
        };
    }
}
