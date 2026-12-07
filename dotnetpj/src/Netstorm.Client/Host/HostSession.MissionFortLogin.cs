// 미션 Fort 로컬 로그인의 단계 상태와 완료 판정을 두는 모듈이다.
using System.Buffers.Binary;

// 미션 Fort 로컬 로그인의 단계 상태와 완료 판정을 두는 네임스페이스다. 2026-12-08 1.918에서 R6 SL-9 (b)용으로 추가했다.
namespace Netstorm.Client.Host;

/// <summary>미션 Fort 로컬 로그인의 단계 상태다. 전송·상태기계 본체가 붙기 전까지 단계는 0에 머문다.</summary>
/// <remarks>2026-12-08 1.918에서 R6 SL-9 (b) LoadLocalConnection 14단계 골격용으로 추가했다.
/// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 4186~4196행의 <c>BeginLocalConnection</c>과
/// <c>src/client/RawCampaignSessionLogin.inc</c> 322행의 <c>Login::Begin</c>이다.
/// 단계 값은 cpp <c>blocks[1][0]</c> 상당이며 14가 완료다. 전송·상태기계·Zone 설치 본체는 (c)에서 잇는다.</remarks>
public sealed class HostSessionMissionFortLogin
{
    /// <summary>현재 로그인 단계다. 시작하면 0이며 전송 본체가 14까지 전진시킨다.</summary>
    /// <remarks>2026-12-08 1.918에서 추가했다.</remarks>
    public uint Phase { get; internal set; }
}

/// <summary>미션 Fort 로컬 로그인의 시작·단계·완료 판정을 둔다.</summary>
public sealed partial class HostSession
{
    /// <summary>시작한 미션 Fort 로컬 로그인이다. 없으면 단계 0·미완료다.</summary>
    /// <remarks>2026-12-08 1.918에서 추가했다.</remarks>
    private HostSessionMissionFortLogin? _missionFortLogin;

    /// <summary>현재 로컬 로그인의 단계다. 미션 Fort 로그인이 없으면 일반 전투 로그인의 단계를 읽으며 둘 다 없으면 0이다.</summary>
    /// <remarks>2026-12-08 1.918에서 추가했다. 근거: cpppj <c>RawCampaignSession.cpp</c> 4308행의 <c>LocalConnectionPhase</c>다.
    /// 일반 전투 로그인의 단계는 <c>LocalState.State.Phase</c>에 있으며 미션 Fort 로그인의 단계는 시작한 로그인 상태에 있다.</remarks>
    public uint LocalConnectionPhase
    {
        get
        {
            // 미션 Fort 로그인이 있으면 그 단계를 읽는다
            HostSessionMissionFortLogin? missionLogin = _missionFortLogin;
            if (missionLogin is not null)
            {
                return missionLogin.Phase;
            }

            // 일반 전투 로그인이 있으면 같은 현재 상태 단계를 읽는다
            if (_generalBattleLogin is not null)
            {
                return BinaryPrimitives.ReadUInt32LittleEndian(LocalState.State.Phase.Span);
            }

            return 0u;
        }
    }

    /// <summary>미션 Fort 로컬 로그인을 시작한다. 전송·상태기계 본체가 붙기 전까지 단계는 0에 머문다.</summary>
    /// <param name="parentRunning">외부 부모가 실행 중이면 참이다. 참이면 후반 몸체만 반환하며 상태8 확정은 부모가 잇는다.</param>
    /// <remarks>2026-12-08 1.918에서 추가했다. 근거: cpppj <c>RawCampaignSession.cpp</c> 4186~4196행의 <c>BeginLocalConnection</c>이다.
    /// 적재·로그인·장치 계약이 어긋나면 시작하지 않으며 일반 전투는 새 <c>NativeBattleWorld</c> 경로를 쓰고 이 레거시 입구를 쓰지 않는다.
    /// 요청·Zone 소비와 후반 몸체는 전송 본체와 함께 (c)에서 잇는다.</remarks>
    public void BeginMissionFortLogin(bool parentRunning)
    {
        // 적재·로그인·장치 계약이 어긋난 시작을 거부한다
        if (NativeLoaded || _missionFortLogin is not null || _missionFortServices is null)
        {
            throw new InvalidOperationException("실제로컬로그인 새수명/장치 계약 오류");
        }

        // 부모 실행 갈래의 후반 몸체는 전송 본체와 함께 (c)에서 잇는다
        _ = parentRunning;
        // 시작하면 현재 알려진 owner를 지운다
        MissionPlayer.PlayerKnown = 0u;
        _missionFortLogin = new HostSessionMissionFortLogin();
    }

    /// <summary>같은 실제 원문 단계와 Player 기록으로만 미션 Fort 로그인의 접속 완료를 공개한다.</summary>
    /// <returns>단계 14·적재·알려진 owner·전투 owner·로그인 표식이 모두 서면 참이다.</returns>
    /// <remarks>2026-12-08 1.918에서 추가했다. 근거: cpppj <c>RawCampaignSession.cpp</c> 4203~4206행의 <c>LocalConnectionReady</c>다.
    /// 성공을 합성하지 않으며 전송 본체가 붙기 전까지는 거짓이다. <c>LocalConnectionReady</c>의 미션 갈래에서 호출한다.</remarks>
    private bool MissionFortLoginReady()
    {
        // 로그인·적재·14단계·알려진 owner를 순서대로 확인한다
        if (_missionFortLogin is null || !NativeLoaded || _missionFortLogin.Phase != 14u || MissionPlayer.PlayerKnown == 0u)
        {
            return false;
        }

        // 전투 owner 범위와 현재 로그인 표식을 확인한다
        uint owner = MissionPlayer.BattleOwner;
        if (owner >= 9u)
        {
            return false;
        }

        byte[] records = PlayerRecords;
        int at = unchecked((int)owner) * 180 + 0x50;
        return at >= 0 && at < records.Length && (records[at] & 1u) != 0u;
    }

    /// <summary>부모·독립 상태의 다음 단계가 진행 가능할 때만 참을 돌려준다.</summary>
    /// <returns>로그인이 없거나 다음 단계가 대기 중이면 거짓이다.</returns>
    /// <remarks>2026-12-08 1.918에서 추가했다. 근거: cpppj <c>RawCampaignSession.cpp</c> 4198~4201행의 <c>PollLocalConnectionState</c>다.
    /// 다음 단계 8·9·10·13·14의 실제 진행은 전송 본체와 함께 (c)에서 잇는다.</remarks>
    public bool PollMissionFortLoginState()
    {
        // 로그인이 없으면 진행할 단계가 없다
        HostSessionMissionFortLogin? login = _missionFortLogin;
        if (login is null)
        {
            return false;
        }

        // 다음 단계가 대기 중이면 진행하지 않는다
        uint next = login.Phase;
        if (next != 8u && next != 9u && next != 10u && next != 13u && next != 14u)
        {
            return false;
        }

        throw new InvalidOperationException("로컬 로그인 진행 미연결(R6/R11)");
    }
}
