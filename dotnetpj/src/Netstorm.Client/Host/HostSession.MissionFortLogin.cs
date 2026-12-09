// 미션 Fort 로컬 로그인의 단계 상태와 완료 판정을 두는 모듈이다.
using System.Buffers.Binary;
using System.Text;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Net;

// 미션 Fort 로컬 로그인의 단계 상태와 완료 판정을 두는 네임스페이스다. 2026-12-08 1.918에서 R6 SL-9 (b)용으로 추가했다.
namespace Netstorm.Client.Host;

/// <summary>미션 Fort 로컬 로그인의 단계 상태다. 시작하면 0이며 Zone 설치 뒤 8에 머문다. 8 이후는 접속·상태 본체가 전진시킨다.</summary>
/// <remarks>2026-12-08 1.918에서 R6 SL-9 (b) LoadLocalConnection 14단계 골격용으로 추가했다.
/// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 4186~4196행의 <c>BeginLocalConnection</c>과
/// <c>src/client/RawCampaignSessionLogin.inc</c> 322행의 <c>Login::Begin</c>이다.
/// 단계 값은 cpp <c>blocks[1][0]</c> 상당이며 14가 완료다. 1.919에서 Zone 설치 완료를 8로 둔다.
/// 상태 8 이후의 실제 진행은 (d)에서 잇는다.</remarks>
public sealed class HostSessionMissionFortLogin
{
    /// <summary>현재 로그인 단계다. 시작하면 0이며 Zone 설치 뒤 8에 머문다.</summary>
    /// <remarks>2026-12-08 1.918에서 추가했다. 1.919에서 Zone 설치 완료 값을 8로 둔다.</remarks>
    public uint Phase { get; internal set; }
}

/// <summary>미션 Fort 로그인 상태 13(Connected)의 실제 Fort·주소·UI·타이머 장치 묶음이다.</summary>
/// <remarks>2026-12-08 1.929에서 R6 SL-9 (d) 상태 13용으로 추가했다.
/// 근거: cpppj <c>src/o/RawLocalMissionState.cpp</c> 70~81행의 <c>Connected</c>와
/// <c>dotnetpj/src/Netstorm.Core/Original/RawLocalMissionState.cs</c> 89~101행의 같은 몸체다.
/// 호출자가 실제 Game 장치를 공급하며, 세션은 바이트 패치 순서만 실제 로직으로 실행한다.
/// 재접속 Fort·메뉴 창·출처(next 3) 갈래는 간소 추적기에 없어 다음 묶음(R11)에서 잇는다.</remarks>
public sealed class HostSessionMissionFortConnectedHooks
{
    /// <summary>현재 진행창 전체를 해제한다.</summary>
    public Action? CloseProgress { get; set; }
    /// <summary>현재 서버 연결 핸들을 조회한다.</summary>
    public Func<uint>? ServerConnection { get; set; }
    /// <summary>현재 서버 연결을 Commander에 전달한다.</summary>
    public Action<uint>? AttachCommander { get; set; }
    /// <summary>현재 Template owner의 실제 Fort 존재를 조회한다.</summary>
    public Func<uint, bool>? FortAvailable { get; set; }
    /// <summary>현재 Fort 이름과 파일 읽기의 필수 부모를 실행한다.</summary>
    public Action? LoadCurrentFort { get; set; }
    /// <summary>같은 실제 CoreData를 최소 24바이트 빌린다.</summary>
    public Func<uint, Memory<byte>>? FortCore { get; set; }
    /// <summary>실제 20바이트 주소를 반환한다.</summary>
    public Func<ReadOnlyMemory<byte>>? LocalAddress { get; set; }
    /// <summary>현재 Template owner의 Fort를 갱신한다.</summary>
    public Action<uint>? TouchFort { get; set; }
    /// <summary>실제 UI 모드를 설정한다.</summary>
    public Action<uint>? UiMode { get; set; }
    /// <summary>실제 Fort 설정을 갱신한다.</summary>
    public Action? RefreshFort { get; set; }
    /// <summary>현재 지정 노드의 연결 열림을 조회한다.</summary>
    public Func<int, bool>? ConnectionOpen { get; set; }
    /// <summary>실제 로그인 타이머를 시작한다.</summary>
    public Action<bool>? LoginTimer { get; set; }
    /// <summary>실제 입력 모드로 전환한다.</summary>
    public Action<bool>? InputMode { get; set; }
    /// <summary>현재 게임 시각을 조회한다.</summary>
    public Func<double>? GameSeconds { get; set; }
    /// <summary>현재 전투 바이트를 조회한다.</summary>
    public Func<byte>? BattleByte { get; set; }
}

/// <summary>미션 Fort 로컬 로그인의 시작·단계·완료 판정을 둔다.</summary>
public sealed partial class HostSession
{
    /// <summary>시작한 미션 Fort 로컬 로그인이다. 없으면 단계 0·미완료다.</summary>
    /// <remarks>2026-12-08 1.918에서 추가했다.</remarks>
    private HostSessionMissionFortLogin? _missionFortLogin;

    /// <summary>실제 내부 연결을 연 표식이다. 접속 없이 상태 처리를 진행하지 않는다.</summary>
    /// <remarks>2026-12-08 1.926에서 추가했다.</remarks>
    private bool _missionFortConnected;

    /// <summary>새 Fort 한 번 설치 표식이다. 설치 뒤 다시 설치하지 않는다.</summary>
    /// <remarks>2026-12-08 1.924에서 추가했다.</remarks>
    private bool _missionFortObjectsInstalled;

    /// <summary>Template 이미지 한 번 설치 표식이다. 설치 뒤 다시 설치하지 않는다.</summary>
    /// <remarks>2026-12-08 1.925에서 추가했다.</remarks>
    private bool _missionFortTemplateInstalled;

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

    /// <summary>미션 Fort 로컬 로그인을 시작한다. Zone 설치 뒤 단계는 8에 머문다.</summary>
    /// <param name="parentRunning">외부 부모가 실행 중이면 참이다. 참이면 후반 몸체만 반환하며 상태8 확정은 부모가 잇는다.</param>
    /// <remarks>2026-12-08 1.918에서 추가했다. 근거: cpppj <c>RawCampaignSession.cpp</c> 4186~4196행의 <c>BeginLocalConnection</c>이다.
    /// 적재·로그인·장치 계약이 어긋나면 시작하지 않으며 일반 전투는 새 <c>NativeBattleWorld</c> 경로를 쓰고 이 레거시 입구를 쓰지 않는다.
    /// 요청·Zone 소비는 (c)에서 이었고 부모 실행 갈래의 후반 몸체는 전송 본체와 함께 (d)에서 잇는다.</remarks>
    public void BeginMissionFortLogin(bool parentRunning)
    {
        // 적재·로그인·장치 계약이 어긋난 시작을 거부한다
        if (NativeLoaded || _missionFortLogin is not null || _missionFortServices is null)
        {
            throw new InvalidOperationException("실제로컬로그인 새수명/장치 계약 오류");
        }

        // 부모 실행 갈래의 후반 몸체는 전송 본체와 함께 (d)에서 잇는다
        _ = parentRunning;
        // 시작하면 현재 알려진 owner를 지운다
        MissionPlayer.PlayerKnown = 0u;
        _missionFortLogin = new HostSessionMissionFortLogin();
    }

    /// <summary>Zone 설치 뒤의 미션 로그인을 실제 수송에 접속한다. 단계는 8에 머문다.</summary>
    /// <param name="address">접속할 실제 typed 주소 20바이트다.</param>
    /// <param name="port">접속할 실제 포트다.</param>
    /// <remarks>2026-12-08 1.919에서 R6 SL-9 (d) 접속 배선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 383~391행의 <c>Login::Connect</c>다.
    /// Zone 설치(단계 8)가 끝나야 접속하며 수송 대여는 호출자가 <c>BindCampaignTransport</c>로 묶는다.
    /// 상태 8의 실제 처리는 (d) 다음 묶음에서 잇는다.</remarks>
    public void ConnectMissionFortLogin(ReadOnlyMemory<byte> address, uint port)
    {
        // 로그인·수송·Zone 설치·주소 계약이 어긋난 접속을 거부한다
        HostSessionMissionFortLogin? login = _missionFortLogin;
        if (login is null || _campaignTransport is null)
        {
            throw new InvalidOperationException("미션 로그인 실제 수송 미연결");
        }

        if (login.Phase != 8u || address.Length != 20)
        {
            throw new InvalidOperationException("실제 현재8/typed주소20BYTE 접속 계약 오류");
        }

        // 실제 내부 연결을 연다
        _campaignTransport.Connect(address, port);
        _missionFortConnected = true;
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
    /// <returns>로그인이 없거나 다음 단계가 대기 중이면 거짓이다. 묶은 수송이 있으면 실제 수신을 진행하고 받은 패킷이 있으면 참을 돌려준다.</returns>
    /// <remarks>2026-12-08 1.918에서 추가했다. 근거: cpppj <c>RawCampaignSession.cpp</c> 4198~4201행의 <c>PollLocalConnectionState</c>다.
    /// 1.921에서 묶은 수송의 실제 수신을 잇는다. 다음 단계 8·9·10·13·14의 실제 진행은 전송 본체와 함께 (d)에서 잇는다.</remarks>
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

        // 묶은 수송이 없으면 다음 단계를 진행하지 않는다
        if (_campaignTransport is null)
        {
            throw new InvalidOperationException("로컬 로그인 진행 미연결(R6/R11)");
        }

        // 실제 수신을 진행하고 받은 패킷이 있으면 계속 진행한다
        return _campaignTransport.Poll() != 0;
    }

    /// <summary>실제 송신을 비우고 같은 수송의 수신을 진행한다.</summary>
    /// <remarks>2026-12-08 1.921에서 R6 SL-9 (d) 패킷 교환용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 394행의 <c>Login::Pump</c>다.
    /// 벽시계·프레임 타이머는 제품 프레임 루프에서 돌리며 여기서 합성하지 않는다.</remarks>
    public void PumpMissionFortLogin()
    {
        // 로그인·수송이 없으면 펌프하지 않는다
        if (_missionFortLogin is null || _campaignTransport is null)
        {
            throw new InvalidOperationException("미션 로그인 실제 수송 미연결");
        }

        _campaignTransport.Flush();
        _ = _campaignTransport.Poll();
    }

    /// <summary>현재 로그인 단계의 실제 처리를 한 번 진행한다. 진행하면 참을 돌려준다.</summary>
    /// <returns>단계가 전진했으면 참, 대기 중이면 거짓이다.</returns>
    /// <remarks>2026-12-08 1.926에서 R6 SL-9 (d) 상태 처리용으로 추가했다. 1.928에서 단계 14 대기를 확정했다.
    /// 근거: cpppj <c>src/o/RawLocalMissionState.cpp</c> 83~108행의 <c>Step</c>이다(8 접속 확인→9, 9 로그인 송신→10, 14 빈 분기 대기).
    /// 단계 8·9는 묶은 실제 수송으로 진행하고, 0·10·14는 대기로 두며, 13은 묶음 있는 과부하에서 잇는다.</remarks>
    public bool ProcessMissionFortLoginState()
    {
        // 로그인이 없으면 진행할 단계가 없다
        HostSessionMissionFortLogin? login = _missionFortLogin;
        if (login is null)
        {
            return false;
        }

        // 다음 단계가 대기 중이면 진행하지 않는다
        switch (login.Phase)
        {
            case 0u:
                return false;
            case 10u:
                return false;
            case 14u:
                return false;
            case 8u:
            case 9u:
                break;
            default:
                throw new InvalidOperationException("로컬 로그인 상태 처리 미연결(R6/R11)");
        }

        // 묶은 수송이 없으면 다음 단계를 진행하지 않는다
        CampaignTransportServices? transport = _campaignTransport;
        if (transport is null)
        {
            throw new InvalidOperationException("로컬 로그인 진행 미연결(R6/R11)");
        }

        if (login.Phase == 8u)
        {
            // 실제 내부 연결을 열어야 다음 단계로 간다
            if (!_missionFortConnected)
            {
                throw new InvalidOperationException("실제 접속 전 상태 처리 계약 오류");
            }

            // 서버 연결이 열려야 다음 단계로 간다
            if (!transport.IsOpen(9))
            {
                return false;
            }

            login.Phase = 9u;
            return true;
        }

        // 서버 연결이 열려야 로그인 패킷을 보낸다
        if (!transport.IsOpen(9))
        {
            return false;
        }

        SendMissionFortLogin(transport);
        login.Phase = 10u;
        return true;
    }

    /// <summary>현재 로그인 단계의 실제 처리를 한 번 진행한다. 단계 13은 묶은 장치로 실행한다.</summary>
    /// <param name="hooks">단계 13의 같은 실제 Fort·주소·UI·타이머 장치다. 다른 단계에서는 쓰지 않는다.</param>
    /// <returns>단계가 전진했으면 참, 대기 중이면 거짓이다.</returns>
    /// <remarks>2026-12-08 1.931에서 R6 SL-9 (d) 상태 13 분배용으로 추가했다.
    /// 단계 13이면 <c>RunMissionFortConnectedState</c>로 보내고, 다른 단계는 묶음 없는 처리와 같이 돈다.
    /// 제품 호출자(<c>ClientHostGame</c> 미션 로그인 프레임)가 같은 묶음을 들고 이 입구로 13을 소비한다.</remarks>
    public bool ProcessMissionFortLoginState(HostSessionMissionFortConnectedHooks hooks)
    {
        // 묶음 장치가 없으면 상태 처리를 진행하지 않는다
        ArgumentNullException.ThrowIfNull(hooks);
        HostSessionMissionFortLogin? login = _missionFortLogin;
        if (login is null)
        {
            return false;
        }

        // 단계 13은 묶은 장치의 실제 Connected 몸체로 실행한다
        if (login.Phase == 13u)
        {
            return RunMissionFortConnectedState(hooks);
        }

        // 다른 단계는 묶음 없는 처리와 같이 돈다
        return ProcessMissionFortLoginState();
    }

    /// <summary>같은 구독자·이름과 Template 저장소 로그인 이미지로 실제 로그인 패킷을 보낸다.</summary>
    /// <param name="transport">송신할 실제 수송이다.</param>
    /// <remarks>2026-12-08 1.926에서 추가했다. 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 167~172행의 `sendLogin`이다.
    /// 이미지 읽기는 `Templates.ReadLoginImage`의 실제 본체를 쓰며 파일 경계는 미션 선택 묶음에서 공급한다.</remarks>
    private void SendMissionFortLogin(CampaignTransportServices transport)
    {
        // 같은 구독자·이름·Template 이미지를 묶는다
        uint subscriber = Gameplay.Subscribers?.MySubscriber.Value ?? throw new InvalidOperationException("로그인 구독자 미연결");
        int nul = Array.IndexOf(HandleBuffer, (byte)0);
        string handle = nul < 0 ? string.Empty : Encoding.Latin1.GetString(HandleBuffer, 0, nul);
        FortImageData image = Templates.ReadLoginImage(MissionFortFileName, MissionFortFileHooks(), LocalState.BattleTerritory.Value);
        byte[] packet = LocalMissionPackets.MakeLocalMissionLogin(subscriber, handle, image.Bytes()).Bytes().ToArray();
        if (!transport.Send(9, packet))
        {
            throw new InvalidOperationException("미션 로그인 실제 송신 실패");
        }

        transport.Flush();
    }

    /// <summary>로그인 이미지 읽기에 쓸 실제 파일 경계 묶음을 만든다.</summary>
    /// <returns>첫 읽기 원문과 같은 TYPE 수의 읽기·권한 장치다.</returns>
    /// <remarks>2026-12-08 1.926에서 추가했다. 읽기·타입 수는 실제 파일 장치를 쓰고, 같은 이름 비교·거부는
    /// 빈 칸 경로에서 도달하지 않으므로 명시 실패로 둔다. 읽기 전용 값은 임시 저장소 헤더에만 기록되고 이미지
    /// 바이트에 영향을 주지 않으므로, 송신 스냅샷 의미를 둔다(원본 파일 권한을 바꾸지 않는다).</remarks>
    private TemplateFileLoadHooks MissionFortFileHooks()
    {
        return new TemplateFileLoadHooks
        {
            Read = _ => MissionFortImage,
            ReadOnly = _ => true,
            TypeCount = () => _terrainPopTypes?.Count ?? throw new InvalidOperationException("미션 로그인 실제 TYPE 미연결"),
            TooManyTypes = () => throw new InvalidOperationException("미션 Fort TYPE 수 초과"),
            RejectFile = _ => throw new InvalidOperationException("미션 Fort 서명 거부"),
        };
    }

    /// <summary>미션 Fort 로컬 로그인 뒤 실제 게임 모듈 9단계를 원문 순서로 적재한다.</summary>
    /// <param name="hooks">같은 실제 Game의 아홉 모듈이다. 각 본체는 호출자가 실제 장치로 공급한다.</param>
    /// <remarks>2026-12-08 1.922에서 R6 SL-9 (d) `Load` 하위 본체 진입용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 4352~4358행의 <c>RawCampaignSession::Load</c>다.
    /// 일반 전투의 <c>PrepareGeneralBattleModules</c>·Editor의 <c>WithEditorInstallUi</c>와 같은 호출자 공급 본문이며,
    /// 미션 로그인 체인(선택→시작→Zone 설치) 뒤에만 실행한다. 단계는 8에 두며 상태 처리는 다음 묶음에서 잇는다.
    /// 2026-12-10 1.959에서 R6 SL-9d3a용으로 바깥 적재 깊이를 둔다. 안쪽 요새 객체 로더가 성공·실패에 관계없이
    /// 자신의 깊이를 되돌리므로, 바깥은 성공 때만 내리고 실패 때는 1로 두어 부분 적재를 표시한다
    /// (cpppj `FortCoreDataLoad`의 바깥 깊이 잔류와 같은 관측이다). `FortObjectSettings.LoadingDepth`로 읽는다.</remarks>
    public void LoadMissionFortWorld(HostSessionLoadHooks hooks)
    {
        // 묶음·로그인·Zone 설치 계약이 어긋난 적재를 거부한다
        ArgumentNullException.ThrowIfNull(hooks);
        if (_missionFortServices is null || _missionFortLogin is null)
        {
            throw new InvalidOperationException("미션 로그인 실제 묶음/시작 계약 오류");
        }

        if (!_missionFortZoneInstalled)
        {
            throw new InvalidOperationException("미션 로그인 Zone 설치 미완료");
        }

        // Load와 같은 중복 계약이다. 거부된 재호출에서는 깊이를 바꾸지 않는다
        if (NativeLoaded)
        {
            throw new InvalidOperationException("이미 공개된 세션 적재 중복");
        }

        // 바깥 적재 깊이를 올리고 성공 때만 내린다(실패의 부분 적재 표시)
        FortObjectLoadState settings = FortObjectSettings;
        settings.LoadingDepth++;
        Load(hooks);
        settings.LoadingDepth--;
    }

    /// <summary>미션 선택·시작·Zone 설치·게임 모듈 적재를 한 번에 실행한다. 수송 연결·상태 처리는 호출자가 잇는다.</summary>
    /// <param name="mission">고를 미션 이름이다.</param>
    /// <param name="zoneRequest">같은 Init/State7이 작성한 미션 요청이다. 없으면 독립 세션 Zone을 설치한다.</param>
    /// <param name="zoneHooks">현재 로그인 설정·시각·이름 정제·실제 Serve 장치다.</param>
    /// <param name="port">Zone 설치에 쓸 원문 DWORD 포트다.</param>
    /// <param name="loadHooks">같은 실제 Game의 아홉 모듈이다. 각 본체는 호출자가 실제 장치로 공급한다.</param>
    /// <remarks>2026-12-08 1.927에서 R6 SL-9 (d) 조립 진입용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 4352~4358행의 적재 순서와
    /// <c>src/client/RawCampaignSessionLogin.inc</c> 322행의 로그인 시작·339행의 Zone 소비 순서다.
    /// 파일 읽기에 실패하면 세션·Template을 바꾸지 않고 그대로 전파한다(무상태).
    /// 전송 연결·송신·수신·상태 처리는 `ConnectMissionFortLogin`·`PumpMissionFortLogin`·`ProcessMissionFortLoginState`로 잇는다.</remarks>
    public void LoadMissionFortConnection(string mission, MissionFortLoadRequest? zoneRequest, LocalMissionZoneHooks zoneHooks, uint port, HostSessionLoadHooks loadHooks)
    {
        // 묶음 계약이 어긋난 조립을 거부한다
        ArgumentNullException.ThrowIfNull(mission);
        ArgumentNullException.ThrowIfNull(zoneHooks);
        ArgumentNullException.ThrowIfNull(loadHooks);
        if (_missionFortServices is null)
        {
            throw new InvalidOperationException("미션 로그인 실제 묶음/시작 계약 오류");
        }

        // 파일을 먼저 읽고 세션 상태를 바꾸기 전에 실패를 전파한다
        _ = PrepareMissionFortImage(mission);
        BeginMissionFortLogin(false);
        InstallMissionFortLoginZone(zoneHooks, port, zoneRequest);
        LoadMissionFortWorld(loadHooks);
    }

    /// <summary>첫 읽기에서 보관한 실제 Fort 이미지를 파싱해 같은 세션에 설치한다. 한 번만 설치한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 패치판 10.78이어야 한다.</param>
    /// <remarks>2026-12-08 1.924에서 R6 SL-9 (d) 새 Fort 설치 본체용으로 추가했다.
    /// 근거: cpppj 로그인 본체의 `loadFortImage`·`readFortImage` 뒤 실제 월드 설치다.
    /// Template 저장소 이미지 등록은 파일 경계와 함께 다음 묶음에서 잇는다.</remarks>
    public void InstallMissionFortObjects(RiftTypeTable types)
    {
        // 묶음·로그인·Zone 설치·한 번 설치 계약이 어긋난 Fort 설치를 거부한다
        ArgumentNullException.ThrowIfNull(types);
        if (_missionFortServices is null || _missionFortLogin is null)
        {
            throw new InvalidOperationException("미션 로그인 실제 묶음/시작 계약 오류");
        }

        if (!_missionFortZoneInstalled)
        {
            throw new InvalidOperationException("미션 로그인 Zone 설치 미완료");
        }

        if (_missionFortObjectsInstalled)
        {
            throw new InvalidOperationException("미션 로그인 Fort 설치 중복");
        }

        // 같은 실제 TYPE 표로 보관한 원문을 풀어 전투 owner 칸에 설치한다
        if (types.Edition != OriginalEdition.Patch1078)
        {
            throw new ArgumentException("미션 요새의 10.78 실제 TYPE 표 필요", nameof(types));
        }

        uint owner = MissionPlayer.BattleOwner;
        if (owner < 1u || owner > 8u)
        {
            throw new InvalidOperationException("미션 Fort 설치의 실제 전투 owner 범위 오류");
        }

        FortTemplate fort = FortTemplate.Parse(MissionFortImage, types);
        LoadFortObjects(fort, owner);
        _missionFortObjectsInstalled = true;
    }

    /// <summary>첫 읽기 원문과 파일 경로를 1번 칸 Template 저장소에 설치한다. 한 번만 설치한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 패치판 10.78이어야 한다.</param>
    /// <remarks>2026-12-08 1.925에서 R6 SL-9 (d) Template 이미지 등록용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 1874행의 <c>InstallFile(1, ...)</c>이다.
    /// 칸 번호는 원문대로 1이며 타입 수는 현재 TYPE 표 크기를 쓴다. 단계는 8에 둔다.</remarks>
    public void InstallMissionFortTemplate(RiftTypeTable types)
    {
        // 묶음·로그인·Zone 설치·한 번 설치 계약이 어긋난 Template 설치를 거부한다
        ArgumentNullException.ThrowIfNull(types);
        if (_missionFortServices is null || _missionFortLogin is null)
        {
            throw new InvalidOperationException("미션 로그인 실제 묶음/시작 계약 오류");
        }

        if (!_missionFortZoneInstalled)
        {
            throw new InvalidOperationException("미션 로그인 Zone 설치 미완료");
        }

        if (_missionFortTemplateInstalled)
        {
            throw new InvalidOperationException("미션 로그인 Template 설치 중복");
        }

        // 같은 실제 TYPE 표로 보관한 원문을 1번 칸에 설치한다
        if (types.Edition != OriginalEdition.Patch1078)
        {
            throw new ArgumentException("미션 요새의 10.78 실제 TYPE 표 필요", nameof(types));
        }

        Templates.InstallFile(1u, FortTemplate.Parse(MissionFortImage, types), MissionFortImage, MissionFortFileName, types.Types.Count);
        _missionFortTemplateInstalled = true;
    }

    /// <summary>상태 13의 세션 실제 장치 묶음을 만든다. 게임 UI·타이머·Commander·미션 갱신·Fort 읽기는 호출자가 공급한다.</summary>
    /// <param name="gameSeconds">Core에 쓸 실제 게임 시각이다. 제품은 표면 시계를 쓴다.</param>
    /// <param name="battleByte">Core에 쓸 실제 전투 바이트다. 제품은 State 바이트를 쓴다.</param>
    /// <returns>세션 실제 4종(Fort 존재·Core·주소·열림)과 호출자 공급 9종의 묶음이다.</returns>
    /// <remarks>2026-12-08 1.930에서 R6 SL-9 (d) 상태 13용으로 추가했다.
    /// <c>BuildMissionFortLoadHooks</c>(1.923)와 같은 모양이며, 세션·수송 실제 장치는 closures로 빌리고
    /// 게임 UI·타이머·Commander·미설치 Fort 파일 읽기·미션 갱신은 명시 실패로 둔다(R6 제품 결선·R11에서 잇는다).
    /// 진행창·UI 모드·Fort 갱신 3종은 <c>ClientHostGame.FillNativeMissionFortConnectedUiHooks</c>(1.949)에서 제품 장치로 채운다.
    /// 서버 연결 1종은 <c>ClientHostGame.FillNativeMissionFortConnectedServerHooks</c>(1.950)에서 같은 세션 수송으로 채운다.
    /// Commander 1종은 <c>ClientHostGame.FillNativeMissionFortConnectedCommanderHooks</c>(1.951)에서 같은 Zone 꼬리 시계 보정으로 채운다.
    /// 미설치 Fort 읽기 1종은 <c>ClientHostGame.FillNativeMissionFortConnectedFortHooks</c>(1.952)에서 같은 선택기 다시 선택과 실제 파일 장치로 채운다.
    /// 미션 갱신 1종은 <c>ClientHostGame.FillNativeMissionFortConnectedTouchHooks</c>(1.953)에서 미션 전용 <c>TouchMissionFortTemplateState</c>(원문 표시 후 저장 계속)로 채운다.
    /// 입력 1종은 <c>ClientHostGame.FillNativeMissionFortConnectedInputHooks</c>(1.953)에서 실제 HUD 다시 그리기로 채운다.
    /// 로그인 타이머 1종은 <c>ClientHostGame.FillNativeMissionFortConnectedTimerHooks</c>(1.954)에서 같은 세션 타이머 시작으로 채운다.
    /// 근거: 일반 전투의 <c>ClientHostGame.BattleLoginClient.cs</c> 82~86행 묶음이다.</remarks>
    public HostSessionMissionFortConnectedHooks BuildMissionFortConnectedHooks(double gameSeconds, byte battleByte)
    {
        // 세션 실제 장치는 호출 때 같은 세션·수송에서 읽고 게임 장치는 명시 실패로 둔다
        return new HostSessionMissionFortConnectedHooks
        {
            CloseProgress = () => throw new InvalidOperationException("미션 상태 13의 실제 진행창 미연결(R6)"),
            ServerConnection = () => throw new InvalidOperationException("미션 상태 13의 실제 서버 연결 미연결(R6)"),
            AttachCommander = _ => throw new InvalidOperationException("미션 상태 13의 실제 Commander 미연결(R6)"),
            FortAvailable = owner => owner < 9 && BinaryPrimitives.ReadUInt32LittleEndian(WorldTemplates.AsSpan(checked((int)owner) * 20, 4)) != 0u,
            LoadCurrentFort = () => throw new InvalidOperationException("미션 상태 13의 미설치 Fort 파일 읽기 미연결(R6)"),
            FortCore = CurrentPlayerTemplateState,
            LocalAddress = () => (_campaignTransport ?? throw new InvalidOperationException("미션 로그인 실제 수송 미연결")).Address(9),
            TouchFort = _ => throw new InvalidOperationException("미션 상태 13의 실제 미션 갱신 미연결(R6)"),
            UiMode = _ => throw new InvalidOperationException("미션 상태 13의 실제 UI 모드 미연결(R6)"),
            RefreshFort = () => throw new InvalidOperationException("미션 상태 13의 실제 Fort 갱신 미연결(R6)"),
            ConnectionOpen = id => (_campaignTransport ?? throw new InvalidOperationException("미션 로그인 실제 수송 미연결")).IsOpen(id),
            LoginTimer = _ => throw new InvalidOperationException("미션 상태 13의 실제 로그인 타이머 미연결(R6)"),
            InputMode = _ => throw new InvalidOperationException("미션 상태 13의 실제 입력 모드 미연결(R6)"),
            GameSeconds = () => gameSeconds,
            BattleByte = () => battleByte,
        };
    }

    /// <summary>원문 _ftol의 정수부와 하위 DWORD다. 유효 signed64 밖과 비유한 값은 0이다.</summary>
    /// <param name="value">절삭할 실제 게임 시각이다.</param>
    /// <returns>낮은 32비트다.</returns>
    private static uint TruncateMissionFortGameSeconds(double value)
    {
        // 원문 Truncate와 같이 비유한 값과 signed64 범위를 벗어난 값은 0으로 둔다
        if (!double.IsFinite(value) || value >= 9223372036854775808.0 || value < -9223372036854775808.0)
        {
            return 0u;
        }

        return unchecked((uint)(long)value);
    }

    /// <summary>미션 Fort 로그인 타이머다. 준비 전 조회는 거부한다.</summary>
    /// <remarks>2026-12-09 1.954에서 R6 SL-9d1a 상태 13 로그인 타이머 조립용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 258~264행의 <c>MissionLoginTimerHooks timing</c>과 180행의 <c>loginTimer</c>다.
    /// 상태는 Core <c>RawMissionLoginTimer</c>이며 세션 실제 전역(종료·시작·파기·요청·시계)과 같은 Player9 집계를 빌린다.</remarks>
    private RawMissionLoginTimer? _missionFortLoginTimer;

    /// <summary>미션 Fort 로그인 타이머 설정을 보관하는 지역 값이다. 005c8938 상당이다.</summary>
    /// <remarks>2026-12-09 1.954에서 추가했다. 일반 전투 로그인(<c>HostGeneralBattleLogin.Timeout</c>)과 같은 1회 생성·재사용이며 세션 수명을 따른다.</remarks>
    private IntBox? _missionFortLoginTimeout;

    /// <summary>현재 세션이 실제 미션 로그인 타이머를 소유하는지 값 조회로 확인한다. 시작/진행을 실행하지 않는다.</summary>
    /// <remarks>2026-12-09 1.954에서 추가했다. <c>HasGeneralBattleLogin</c>과 같은 조회 경계다.</remarks>
    public bool HasMissionFortLoginTimer => _missionFortLoginTimer is not null;

    /// <summary>살아 있는 같은 미션 로그인에서 준비한 타이머를 빌린다.</summary>
    /// <remarks>2026-12-09 1.954에서 추가했다. 준비 전 조회는 명시 실패한다.</remarks>
    public RawMissionLoginTimer MissionFortLoginTimer => _missionFortLoginTimer ?? throw new InvalidOperationException("미션 로그인 타이머 미준비");

    /// <summary>같은 실제 전역·집계·현재 모드로 미션 로그인 타이머를 한 번 조립한다.</summary>
    /// <param name="effects">같은 실제 시간·전송·사제·UI·저장 효과다. 호출자가 실제 Game 장치로 공급한다.</param>
    /// <param name="requestPhase">장면 음악·State3와 공유하는 실제 결과 주소다. 일반 전투 로그인과 같은 상자를 쓴다.</param>
    /// <remarks>2026-12-09 1.954에서 R6 SL-9d1a용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 264행의 <c>timer</c> 생성이다.
    /// 상태는 <c>LocalState.LoginEnd·Begin·ScriptBreak</c>·지역 제한·<c>BattleClockOrigin</c>이며 집계는 같은 Player9 기록이다.
    /// 읽기는 저장 게임·서버·미션·후처리·초기 간헐천·진단 활성 6종이며 미션은 <c>_fortState.Mission</c>을 그대로 읽는다.
    /// 로그인 시작 전·미션 Fort 묶음 없는 세션·패치판 외 풀·중복 준비는 거부한다.</remarks>
    public void PrepareMissionFortLoginTimer(MissionLoginTimerHooks effects, UIntBox requestPhase)
    {
        // 묶음 장치 없이 타이머를 준비하지 않는다
        ArgumentNullException.ThrowIfNull(effects);
        ArgumentNullException.ThrowIfNull(requestPhase);
        if (_missionFortServices is null || _missionFortLogin is null)
        {
            throw new InvalidOperationException("미션 로그인 타이머의 실제 묶음/시작 계약 오류");
        }

        if (_missionFortLoginTimer is not null || _missionFortLoginTimeout is not null)
        {
            throw new InvalidOperationException("미션 로그인 타이머 중복 준비");
        }

        if (Pool.Edition != OriginalEdition.Patch1078)
        {
            throw new InvalidOperationException("미션 로그인 타이머의 10.78 실제 TYPE 표 필요");
        }

        if (_fortState is null)
        {
            throw new InvalidOperationException("미션 로그인 타이머의 실제 Fort 상태 미연결");
        }

        var timeout = new IntBox();
        var timer = new RawMissionLoginTimer(Pool.Edition, new()
        {
            End = LocalState.LoginEnd,
            Timeout = timeout,
            Begin = LocalState.Begin,
            ScriptBreak = LocalState.ScriptBreak,
            RequestPhase = requestPhase,
            Clock = Gameplay.BattleClockOrigin,
        }, new(Pool.Edition, PlayerRecords), new()
        {
            SavedGame = () => LocalState.SavedGame.Value,
            Server = () => PlayerProcessClock.Server,
            Mission = () => _fortState.Mission,
            MissionPost = () => WorldGlobals.MissionPost,
            InitialGeysers = () => Gameplay.Authority.Boss,
            CheckingAssertions = () => AiChecking.Read() != 0,
        }, effects);
        _missionFortLoginTimeout = timeout;
        _missionFortLoginTimer = timer;
    }

    /// <summary>같은 미션 로그인 타이머를 한 번 실행한다. 시작은 현재 설정·벽시각을 예약하고 그 외는 실제 현재 모드·참여 조건으로 진행한다.</summary>
    /// <param name="start">참이면 시작 예약이며 거짓이면 진행·완료·진행 창 갱신을 실행한다.</param>
    /// <remarks>2026-12-09 1.954에서 추가했다. 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 180행의 <c>loginTimer</c>다.
    /// 제품 프레임의 입력 뒤·주변음 앞(원문439ae3)에서 매 프레임 거짓으로 부르며 상태 13에서는 참으로 시작한다.
    /// 타이머 자체가 현재 LoginEnd 0 관문과 진행/중단/완료 효과를 결정하므로 여기서 상태를 합성하지 않는다.</remarks>
    public void RunMissionFortLoginTimer(bool start) => MissionFortLoginTimer.Run(start);

    /// <summary>원문439ae3의 제품 프레임 타이머를 한 번 실행한다. 준비 전·반납 뒤에는 아무 것도 하지 않는다.</summary>
    /// <remarks>2026-12-10 1.955에서 R6 SL-9d1b 프레임 타이머 호출·반납용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 4286행의 <c>RunConnectionLoginTimer</c>(<c>if (impl_-&gt;login) timer-&gt;Run(false)</c>)와
    /// 일반 전투의 <c>HostSession.GeneralBattleLogin.cs</c> 114행 묶음이다.
    /// 제품 프레임의 입력 뒤·주변음 앞(원문439ae3)에서 매 프레임 한 번 부르며 Login 없는 세션에서도 안전하게 조회한다.
    /// 타이머 자체가 현재 LoginEnd 0 관문과 진행/중단/완료 효과를 결정하므로 여기서 상태를 합성하지 않는다.
    /// 사용법: 제품 프레임이 미션 세션을 들고 있을 때 매 프레임 한 번 부른다. 미션 세션 반납 뒤에는 세션이 없어 호출하지 않는다.</remarks>
    public void RunMissionFortLoginFrameTimer() => _missionFortLoginTimer?.Run(false);

    /// <summary>미션 세션 반납과 함께 로그인 타이머 대여를 끊는다. 반납 뒤 호출은 준비 경계로 거부된다.</summary>
    /// <remarks>2026-12-09 1.954에서 추가했다. 미션 Runtime 반납·전투 시작 실패 반납에서 호출하며 같은 세션의 다음 준비까지 다시 보관하지 않는다.</remarks>
    public void ReleaseMissionFortLoginTimer()
    {
        _missionFortLoginTimer = null;
        _missionFortLoginTimeout = null;
    }

    /// <summary>현재 로그인 단계 13의 실제 Connected 효과를 실행하고 14로 전진한다.</summary>
    /// <param name="hooks">같은 실제 Fort·주소·UI·타이머 장치다. 호출자가 실제 Game 장치를 공급한다.</param>
    /// <returns>연결이 열려 타이머·입력까지 실행하면 참, 닫혀 14 대기로 남으면 거짓이다.</returns>
    /// <remarks>2026-12-08 1.929에서 R6 SL-9 (d) 상태 13용으로 추가했다.
    /// 근거: cpppj <c>src/o/RawLocalMissionState.cpp</c> 70~81행의 <c>Connected</c>와
    /// <c>dotnetpj/src/Netstorm.Core/Original/RawLocalMissionState.cs</c> 89~101행의 같은 몸체다.
    /// 진행창 해제·서버 Commander·Fort 존재·Core 바이트 패치·주소/포트/시각/전투 바이트·갱신·UI 모드·타이머·입력 순서를 원문과 같이 실행한다.
    /// 간소 추적기에는 메뉴 창·다음 3·재접속 SP 갈래가 없으므로 14로만 전진하고, 닫힌 연결은 거짓으로 대기한다(R11에서 잇는다).</remarks>
    public bool RunMissionFortConnectedState(HostSessionMissionFortConnectedHooks hooks)
    {
        // 묶음 장치가 없으면 상태 13을 실행하지 않는다
        ArgumentNullException.ThrowIfNull(hooks);
        HostSessionMissionFortLogin? login = _missionFortLogin;
        if (login is null || login.Phase != 13u)
        {
            throw new InvalidOperationException("미션 로그인 상태 13의 실제 시작 계약 오류");
        }

        // 현재 진행창 전체를 해제한다
        (hooks.CloseProgress ?? throw new InvalidOperationException("미션 로그인 상태 13의 실제 장치 미연결")).Invoke();

        // 서버가 아니면 현재 서버 연결을 Commander에 전달한다
        if (!Gameplay.Authority.Server)
        {
            uint connection = (hooks.ServerConnection ?? throw new InvalidOperationException("미션 로그인 상태 13의 실제 장치 미연결")).Invoke();
            (hooks.AttachCommander ?? throw new InvalidOperationException("미션 로그인 상태 13의 실제 장치 미연결")).Invoke(connection);
        }

        // 현재 Template owner의 Fort가 없으면 파일 읽기의 필수 부모를 실행한다
        uint owner = MissionPlayer.TemplateOwner;
        if (!(hooks.FortAvailable ?? throw new InvalidOperationException("미션 로그인 상태 13의 실제 장치 미연결")).Invoke(owner))
        {
            (hooks.LoadCurrentFort ?? throw new InvalidOperationException("미션 로그인 상태 13의 실제 장치 미연결")).Invoke();
        }

        // 같은 실제 CoreData에 원문 비트·주소·포트·시각·전투 바이트를 쓴다
        Memory<byte> core = (hooks.FortCore ?? throw new InvalidOperationException("미션 로그인 상태 13의 실제 장치 미연결")).Invoke(owner);
        if (core.Length < 24)
        {
            throw new ArgumentOutOfRangeException(nameof(hooks), "미션 로그인 상태 13의 실제 FortCore 24바이트 누락");
        }

        core.Span[0] = (byte)((core.Span[0] & 0xfb) | 2);
        ReadOnlyMemory<byte> address = (hooks.LocalAddress ?? throw new InvalidOperationException("미션 로그인 상태 13의 실제 장치 미연결")).Invoke();
        if (address.Length != 20)
        {
            throw new ArgumentOutOfRangeException(nameof(hooks), "미션 로그인 상태 13의 실제 주소 20바이트 누락");
        }

        address.Span.Slice(4, 4).CopyTo(core.Span.Slice(4, 4));
        ushort family = BinaryPrimitives.ReadUInt16LittleEndian(address.Span);
        int portOffset = family == 6 ? 12 : 2;
        ushort port = BinaryPrimitives.ReadUInt16LittleEndian(address.Span.Slice(portOffset, 2));
        ushort swapped = unchecked((ushort)(((port & 0xff) << 8) | (port >> 8)));
        BinaryPrimitives.WriteUInt16LittleEndian(core.Span.Slice(8, 2), swapped);
        double seconds = (hooks.GameSeconds ?? throw new InvalidOperationException("미션 로그인 상태 13의 실제 장치 미연결")).Invoke();
        BinaryPrimitives.WriteUInt32LittleEndian(core.Span.Slice(12, 4), TruncateMissionFortGameSeconds(seconds));
        byte battle = (hooks.BattleByte ?? throw new InvalidOperationException("미션 로그인 상태 13의 실제 장치 미연결")).Invoke();
        ushort count = BinaryPrimitives.ReadUInt16LittleEndian(core.Span.Slice(0x16, 2));
        BinaryPrimitives.WriteUInt16LittleEndian(core.Span.Slice(0x16, 2), unchecked((ushort)(count + 1)));
        core.Span[0x10] = battle;
        (hooks.TouchFort ?? throw new InvalidOperationException("미션 로그인 상태 13의 실제 장치 미연결")).Invoke(owner);

        // 실제 UI 모드와 Fort 설정 갱신 뒤 14로 전진한다
        (hooks.UiMode ?? throw new InvalidOperationException("미션 로그인 상태 13의 실제 장치 미연결")).Invoke(3u);
        (hooks.RefreshFort ?? throw new InvalidOperationException("미션 로그인 상태 13의 실제 장치 미연결")).Invoke();
        login.Phase = 14u;

        // 연결이 닫혔으면 타이머·입력을 건너뛰고 14 대기로 남는다
        if (!(hooks.ConnectionOpen ?? throw new InvalidOperationException("미션 로그인 상태 13의 실제 장치 미연결")).Invoke(9))
        {
            return false;
        }

        (hooks.LoginTimer ?? throw new InvalidOperationException("미션 로그인 상태 13의 실제 장치 미연결")).Invoke(true);
        (hooks.InputMode ?? throw new InvalidOperationException("미션 로그인 상태 13의 실제 장치 미연결")).Invoke(false);
        return true;
    }
}
