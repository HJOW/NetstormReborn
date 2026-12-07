// 미션 Fort 로컬 로그인의 Zone 설치를 두는 모듈이다.
using System.Buffers.Binary;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Net;

// 미션 Fort 로컬 로그인의 Zone 설치를 두는 네임스페이스다. 2026-12-08 1.919에서 R6 SL-9 (c)용으로 추가했다.
namespace Netstorm.Client.Host;

/// <summary>미션 Fort 로그인 Zone 설치가 같은 실제 전역과 현재 토큰을 직접 소비하도록 연결한다.</summary>
/// <remarks>2026-12-08 1.919에서 R6 SL-9 (c) 전송·상태기계·Zone 본체용으로 추가했다.
/// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 292~300행의 <c>Login::InstallZone</c>이다.
/// 일반 전투의 <c>GeneralBattleZoneGlobals</c>와 같은 모양이며 Zone 패킷 장부·토큰 반납 없이 미션 요청이 소유한 Zone을 쓴다.</remarks>
public sealed class MissionFortLoginZoneGlobals : LocalMissionZoneGlobals
{
    /// <summary>이번 실제 미션 Session이며 임시 Player/권한 사본을 만들지 않는다.</summary>
    private readonly HostSession _session;

    /// <summary>매번 현재 지형 옵션을 읽는 동일 checking 관문이다.</summary>
    private readonly RawCheckingFlag _adjust;

    /// <summary>같은 로그인 설치 수명의 실제 전역을 같은 세션에서 빌린다.</summary>
    /// <param name="session">Zone을 설치할 실제 세션이다.</param>
    public MissionFortLoginZoneGlobals(HostSession session)
    {
        // 실제 Subscriber·Fort 상태 없이 Zone을 설치하지 않는다
        if (session.Gameplay.Subscribers is null || session.FortStateForZone is null)
        {
            throw new InvalidOperationException("미션 로그인 Zone의 실제 Subscriber/Fort 상태 미설치");
        }

        _session = session; _adjust = new(() => _session.GameAux.TerrainEnabled);
    }

    /// <summary>현재 공유 서버 권한이다.</summary>
    public override bool Server { get => _session.Gameplay.Authority.Server; set => _session.Gameplay.Authority.Server = value; }

    /// <summary>현재 공유 방장 권한이다.</summary>
    public override bool Boss { get => _session.Gameplay.Authority.Boss; set => _session.Gameplay.Authority.Boss = value; }

    /// <summary>현재 실제 Client Subscriber DWORD다.</summary>
    public override uint MySubscriber { get => _session.Gameplay.Subscribers!.MySubscriber.Value; set => _session.Gameplay.Subscribers!.MySubscriber.Value = value; }

    /// <summary>현재 연결 활동표의 별도 stamp DWORD다.</summary>
    public override uint ActiveStamp { get => _session.Connections.Activity.ActiveStamp.Value; set => _session.Connections.Activity.ActiveStamp.Value = value; }

    /// <summary>현재 연결 활동표의 별도 Zone 낱말이다.</summary>
    public override uint ActiveZoneWord { get => _session.Connections.Activity.ActiveZoneWord.Value; set => _session.Connections.Activity.ActiveZoneWord.Value = value; }

    /// <summary>같은8바이트 Zone 저장소의 앞 DWORD만 읽고 쓴다.</summary>
    public override uint ZoneFlags
    {
        get => BinaryPrimitives.ReadUInt32LittleEndian(_session.LocalState.ZoneStorage.Span);
        set => BinaryPrimitives.WriteUInt32LittleEndian(_session.LocalState.ZoneStorage.Span, value);
    }

    /// <summary>현재 실제 조기 포획 제한 기한이다.</summary>
    public override double EarlyCaptureEnd { get => _session.LocalState.CaptureEnd.Value; set => _session.LocalState.CaptureEnd.Value = value; }

    /// <summary>실제 Fort 적재 상태의 현재 mission 표식이다.</summary>
    public override bool MissionWorld { get => _session.FortStateForZone!.Mission; set => _session.FortStateForZone!.Mission = value; }

    /// <summary>현재 TerrainEnabled의 실제 checking 별칭이다.</summary>
    public override RawCheckingFlag AdjustZoneFlags => _adjust;

    /// <summary>현재 실제 Player 또는 캐시를 가리키는 Client CoreData 슬롯이다.</summary>
    public override Memory<byte> CurrentCoreData { get => _session.Gameplay.CoreData.Current; set => _session.Gameplay.CoreData.Current = value; }

    /// <summary>현재 실제10바이트 캐시이며 별도 배열로 대체하지 않는다.</summary>
    public override byte[] CachedCoreData
    {
        get => _session.Gameplay.CoreData.Cached();
        set { if (!ReferenceEquals(value, _session.Gameplay.CoreData.Cached())) throw new InvalidOperationException("실제 CoreData 캐시 교체 거부"); }
    }
}

/// <summary>미션 Fort 로그인 Zone 설치의 한 번 진입과 요청 소비를 둔다.</summary>
public sealed partial class HostSession
{
    /// <summary>Zone 설치 뒤 다시 설치하지 않는 같은 요청의 한 번 진입 표식이다.</summary>
    /// <remarks>2026-12-08 1.919에서 추가했다.</remarks>
    private bool _missionFortZoneInstalled;

    /// <summary>Zone 설치가 읽는 실제 Fort 적재 상태다. 없으면 설치하지 않는다.</summary>
    /// <remarks>2026-12-08 1.919에서 추가했다.</remarks>
    internal FortObjectLoadState? FortStateForZone => _fortState;

    /// <summary>미션 요청이 소유한 Zone을 설치하고 같은 요청의 재소비를 막는다. 요청이 없으면 독립 Zone을 쓴다.</summary>
    /// <param name="hooks">현재 로그인 설정/시각/이름 정제/실제 Serve 장치다.</param>
    /// <param name="port">현재 설정에서 읽은 원문 DWORD 포트다.</param>
    /// <param name="request">같은 Init/State7이 작성한 미션 요청이다. 없으면 독립 세션 Zone을 설치한다.</param>
    /// <remarks>2026-12-08 1.919에서 추가했다. 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 292~300행의
    /// <c>Login::InstallZone</c>과 339~343행의 요청 소비다. 설치에는 전송 Serve가 필요하므로 호출자가 실제 수송 Serve를 묶는다.
    /// 설치 뒤 단계는 8(Zone 설치 완료·접속 대기)에 두며 접속·상태 처리는 (d)에서 잇는다.</remarks>
    public void InstallMissionFortLoginZone(LocalMissionZoneHooks hooks, uint port, MissionFortLoadRequest? request)
    {
        // 묶음·로그인·한 번 설치 계약이 어긋난 Zone 설치를 거부한다
        ArgumentNullException.ThrowIfNull(hooks);
        HostSessionMissionFortLogin? login = _missionFortLogin;
        if (_missionFortServices is null || login is null)
        {
            throw new InvalidOperationException("미션 로그인 Zone의 실제 묶음/시작 계약 오류");
        }

        if (_missionFortZoneInstalled)
        {
            throw new InvalidOperationException("미션 로그인 Zone의 실제 한 번 설치 중복");
        }

        // 요청 Zone을 소비하고 없으면 독립 세션 Zone을 쓴다
        byte[] zone;
        if (request is not null)
        {
            if (request.Consumed || request.Zone.Length == 0)
            {
                throw new InvalidOperationException("Fort 요청 Zone 중복/예약 크기 오류");
            }

            zone = request.Zone;
            request.Zone = [];
            request.Consumed = true;
        }
        else
        {
            byte[] packet = MissionFortRequest.MakeLocalMissionZone();
            zone = packet.AsSpan(0, 15 + packet[14] * 71).ToArray();
        }

        // 같은 실제 전역을 Zone 설치에 빌린다
        var globals = new MissionFortLoginZoneGlobals(this);
        LocalMissionZone.Install(zone, PlayerRecords, MissionPlayer, globals, hooks, port);
        _missionFortZoneInstalled = true;
        // Zone 설치 완료를 단계 8에 두고 접속 대기로 둔다
        login.Phase = 8u;
    }
}
