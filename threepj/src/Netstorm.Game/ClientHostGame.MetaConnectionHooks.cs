using System.Text;

// 메타 연결 상태가 현재 Game과 실제 수송 경계를 선택하게 한다.
namespace Netstorm.Client.Host;

/// <summary>메타 Root·Challenge 접속 상태의 Game 장치다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 서버 행의 주소 필드만 원본 79BYTE 제한으로 읽는다.</summary>
    private string NativeMetaRootAddress(int index)
    {
        byte[] endpoint = new byte[80]; _nsInfoGlobals.ReadServerFields(index, endpoint.AsSpan(0, 79), [], null);
        int end = Array.IndexOf(endpoint, (byte)0);
        if (end < 0) throw new InvalidOperationException("Root 주소의 실제 NUL 없음");
        return Encoding.Latin1.GetString(endpoint, 0, end);
    }

    /// <summary>현재 Challenge 서버 행 전체를 읽으며 무효 번호는 null이다.</summary>
    private string? NativeMetaChallengeAddress(int index) => index >= 0 && index < _nsInfoGlobals.Servers.Count
        ? _nsInfoGlobals.Servers[index] : null;

    /// <summary>같은 현재 UI·서버·로그인과 호출자가 소유한 실제 수송 장치를 연결한다.</summary>
    public ClientMetaConnectionHooks BindNativeMetaConnectionHooks(Func<string, uint, uint, bool> connect,
        Func<int, int> status, Func<int, bool> isOpen, Action<int> disconnect, Func<int, Memory<byte>, bool> send)
    {
        ArgumentNullException.ThrowIfNull(connect); ArgumentNullException.ThrowIfNull(status);
        ArgumentNullException.ThrowIfNull(isOpen); ArgumentNullException.ThrowIfNull(disconnect); ArgumentNullException.ThrowIfNull(send);
        return new()
        {
            Progress = source => ShowNativeLoginWaiting(TranslateNativeChatText(source)),
            RootAddress = NativeMetaRootAddress, ChallengeAddress = NativeMetaChallengeAddress,
            // 직접 서버 접속이면 접속 요청마다 새 15초 로그인 기한을 건다(최초·영역 재접속 모두, 2026-12-24 DN 2.439 DN-MPIP-1).
            Connect = (address, port, challenge) => { _directMeta.Arm(_surfaceGlobals.WallSeconds()); return connect(address, port, challenge); },
            Direct = () => _directMeta.Active, Status = status, IsOpen = isOpen, Disconnect = disconnect,
            Request = state => EnsureNativeStateDispatcher().Request(state),
            RootLogin = connection => ClientMetaRootLogin.Send(unchecked((int)connection), BindNativeMetaRootLoginHooks(send)),
            ChallengeLogin = () => ClientMetaChallengeLogin.Send(BindNativeMetaChallengeLoginHooks(send)),
            Diagnostic = message => WriteNativeDiagnosticLog(9, message),
        };
    }
}
