using System.Buffers.Binary;
using System.Text;


// 사용자가 입력한 멀티플레이어 서버 IPv4[:포트] 직접 접속의 선택·로그인 기한·실패 안내 상태다.
// 근거: cpppj client/UberGump(editor_->directMetaEndpoint·directMetaFailed)와 MetaConnectionRuntime(directServer_·directDeadline_)(CP1561).
// 2026-12-24 DN 2.439 DN-MPIP-1에서 추가했다.
namespace Netstorm.Client;

/// <summary>
/// 직접 서버 접속 한 건의 상태를 보관한다. 사용법: LAN 선택 창의 주소 입력이 성공하면 <see cref="Select"/>로 주소를 정하고,
/// State19가 검색(34)을 요청할 때 <see cref="WriteFound"/>로 같은 36 블록을 채운다. 접속을 시도할 때마다 <see cref="Arm"/>으로 15초 로그인 기한을 걸고,
/// 매 프레임 <see cref="TakeExpired"/>로 26/27 대기 시간 초과를 확인한다. 로그인 응답(28)이 오면 <see cref="Answered"/>로 기한을 지운다.
/// 실패(20)에 도달하면 <see cref="MarkFailed"/>, 메인 메뉴 복귀 뒤 <see cref="TakeFailure"/>로 안내를 한 번만 띄운다.
/// </summary>
/// <remarks>원문 10.78에는 없는 11.01 기능이다(AGENTS 3차, cpppj CP1561). 2026-12-24 DN 2.439 DN-MPIP-1에서 추가했다.</remarks>
public sealed class ClientDirectMetaServer
{
    /// <summary>요청마다 적용하는 실제 벽시계 로그인 기한(초)이다. cpppj의 15.0과 같다.</summary>
    public const double LoginSeconds = 15.0;

    /// <summary>정규화한 "host:port"다. 비어 있으면 직접 접속이 아니다(UDP 검색·로컬 서버 경로).</summary>
    public string Endpoint { get; private set; } = "";

    /// <summary>직접 접속이 선택돼 있으면 참이다.</summary>
    public bool Active => Endpoint.Length != 0;

    /// <summary>현재 로그인 기한(벽시계 초)이다. 0이면 기한이 없다.</summary>
    public double Deadline { get; private set; }

    /// <summary>메인 메뉴에서 띄울 실패 안내가 남아 있으면 참이다.</summary>
    public bool FailurePending { get; private set; }

    /// <summary>검사를 통과한 주소를 직접 접속 대상으로 정한다. 실패 안내·기한은 지운다.</summary>
    /// <param name="endpoint">RootServerRecords.ParseMultiplayerServerAddress가 돌려준 주소다.</param>
    public void Select(RootServerEndpoint endpoint)
    {
        Endpoint = endpoint.Host + ":" + endpoint.Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
        FailurePending = false; Deadline = 0;
    }

    /// <summary>직접 접속 선택을 지운다. 기존 UDP 검색이나 시험용 로컬 검색을 고를 때 부른다.</summary>
    public void Clear() { Endpoint = ""; FailurePending = false; Deadline = 0; }

    /// <summary>직접 접속이면 이번 접속 요청의 새 로그인 기한을 건다. 최초 접속과 영역 재접속 모두 부른다.</summary>
    /// <param name="now">현재 벽시계 초다.</param>
    public void Arm(double now) { if (Active) Deadline = now + LoginSeconds; }

    /// <summary>로그인 응답(성공·명시 거부, State28)을 받았으므로 사람의 안내창 확인 시간에는 기한을 적용하지 않는다.</summary>
    public void Answered() => Deadline = 0;

    /// <summary>로그인 대기(26/27) 중 기한이 지났으면 기한을 지우고 참을 돌려준다. 호출자는 연결11을 끊고 다음 State를 20으로 쓴다.</summary>
    /// <param name="phase">현재 State 번호다.</param>
    /// <param name="now">현재 벽시계 초다.</param>
    public bool TakeExpired(uint phase, double now)
    {
        if (Deadline == 0 || phase is not (26 or 27) || now < Deadline) return false;
        Deadline = 0;
        return true;
    }

    /// <summary>실패 State20에 도달했을 때 직접 접속이면 메인 메뉴의 실패 안내를 예약한다.</summary>
    public void MarkFailed() { if (Active) FailurePending = true; }

    /// <summary>예약된 실패 안내를 한 번만 꺼낸다.</summary>
    public bool TakeFailure()
    {
        bool pending = FailurePending;
        FailurePending = false;
        return pending;
    }

    /// <summary>
    /// State19가 검색(34)을 요청하는 대신 같은 36 블록에 주소(+8, NUL 종료)와 포트(+0x30)를 쓴다. 검색 결과 없이 기존 36의 실제 접속만 준비한다.
    /// </summary>
    /// <param name="block">즉시 State 144바이트 블록이다.</param>
    /// <param name="defaultPort">주소에 포트가 없을 때 쓸 rootServerBasePort다(저장값은 늘 포트를 포함한다).</param>
    public void WriteFound(Span<byte> block, int defaultPort)
    {
        if (!Active) throw new InvalidOperationException("직접 메타 접속의 유효 주소 없음");
        RootServerEndpoint endpoint = RootServerRecords.ParseMultiplayerServerAddress(Endpoint, defaultPort);
        byte[] host = Encoding.ASCII.GetBytes(endpoint.Host);
        if (block.Length < 0x34 || host.Length + 1 > 0x30 - 8) throw new ArgumentOutOfRangeException(nameof(block), "직접 메타 접속의 36 블록 범위 오류");
        host.CopyTo(block[8..]);
        block[8 + host.Length] = 0;
        BinaryPrimitives.WriteUInt32LittleEndian(block[0x30..], endpoint.Port);
    }
}
