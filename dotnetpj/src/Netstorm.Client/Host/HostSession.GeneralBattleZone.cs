using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Net;

// 일반 전투 Zone 설치가 같은 Client 전역과 실제 토큰을 직접 소비하도록 연결한다.
namespace Netstorm.Client.Host;

/// <summary>State7 후반의 실제 Zone 설치·할당 반납 부분이다. Login/State8 부모는 별도로 이어간다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 로그인 설치 수명의 지역 stamp/override와 Client 전역 별칭이다.</summary>
    private GeneralBattleZoneGlobals? _generalBattleZoneGlobals;
    /// <summary>부분 설치 실패 뒤에도 다시 설치하지 않는 같은 요청의 한 번 진입 표식이다.</summary>
    private bool _generalBattleZoneStarted;

    /// <summary>실제 현재 State+80의 Zone을 설치하고 복귀 뒤 다시 읽은 현재 토큰만 반납한다.</summary>
    /// <param name="hooks">현재 로그인 설정/시각/이름 정제/실제 Serve 장치다.</param>
    /// <param name="port">현재 설정에서 읽은 원문 DWORD 포트다.</param>
    public void InstallGeneralBattleZone(LocalMissionZoneHooks hooks, uint port)
    {
        ArgumentNullException.ThrowIfNull(hooks); RequireGeneralBattleWorld();
        if (!_nativeLoaded || _generalBattleModulesPreparing || _generalBattleZoneStarted
            || _generalBattleRequest is not { StoredZone: true, Starting.ZonePending: not 0 }
            || _campaignTransport is null || _campaignTransport.Transport.Role is not (CompositeTransportRole.LanHost or CompositeTransportRole.LanClient))
            throw new InvalidOperationException("일반 전투 Zone의 실제 준비/보관 요청/한 번 설치 계약");
        _generalBattleZoneGlobals = new(this); _generalBattleZoneStarted = true;
        byte[] zone = LocalState.ZonePackets.Acquire(BinaryPrimitives.ReadUInt32LittleEndian(LocalState.State.Current.Span[0x80..]));
        LocalMissionZone.Install(zone, PlayerRecords, MissionPlayer, _generalBattleZoneGlobals, hooks, port);
        uint released = BinaryPrimitives.ReadUInt32LittleEndian(LocalState.State.Current.Span[0x80..]);
        LocalState.ZonePackets.Release(released);
        if (_generalBattleRequest.ZoneToken == released) _generalBattleRequest.ZoneToken = 0;
        BinaryPrimitives.WriteUInt32LittleEndian(LocalState.State.Current.Span[0x80..], 0);
        BinaryPrimitives.WriteUInt32LittleEndian(LocalState.State.Next.Span[0x80..], 0);
    }

    /// <summary>설치의 각 쓰기/다음 콜백이 같은 실제 전역을 즉시 보며 예외 뒤에도 앞선 효과가 남는다.</summary>
    private sealed class GeneralBattleZoneGlobals : LocalMissionZoneGlobals
    {
        /// <summary>이번 실제 Native Session이며 임시 Player/권한 사본을 만들지 않는다.</summary>
        private readonly HostSession _session;
        /// <summary>매번 현재 지형 옵션을 읽는 동일 checking 관문이다.</summary>
        private readonly RawCheckingFlag _adjust;
        /// <summary>실제 Client Subscriber와 Fort 상태를 요구하고 Login 지역 stamp/override는 최초0으로 둔다.</summary>
        public GeneralBattleZoneGlobals(HostSession session)
        {
            if (session.Gameplay.Subscribers is null || session._fortState is null)
                throw new InvalidOperationException("일반 전투 Zone의 실제 Subscriber/Fort 상태 미설치");
            _session = session; _adjust = new(() => session.GameAux.TerrainEnabled);
        }
        /// <summary>현재 공유 서버 권한이다.</summary>
        public override bool Server { get => _session.Gameplay.Authority.Server; set => _session.Gameplay.Authority.Server = value; }
        /// <summary>현재 공유 방장 권한이다.</summary>
        public override bool Boss { get => _session.Gameplay.Authority.Boss; set => _session.Gameplay.Authority.Boss = value; }
        /// <summary>현재 같은 Client Subscriber DWORD다.</summary>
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
        /// <summary>현재 같은 조기 포획 제한 기한이다.</summary>
        public override double EarlyCaptureEnd { get => _session.LocalState.CaptureEnd.Value; set => _session.LocalState.CaptureEnd.Value = value; }
        /// <summary>현재 TerrainEnabled의 실제 checking 별칭이다.</summary>
        public override RawCheckingFlag AdjustZoneFlags => _adjust;
        /// <summary>같은 Fort 적재 상태의 현재 mission 표식이다.</summary>
        public override bool MissionWorld { get => _session._fortState!.Mission; set => _session._fortState!.Mission = value; }
        /// <summary>같은 실제 메타맵 모드다.</summary>
        public override bool Metamap { get => _session.OwnerMode.Challenge; set => _session.OwnerMode.Challenge = value; }
        /// <summary>현재 실제 Player 또는 캐시를 가리키는 Client CoreData 슬롯이다.</summary>
        public override Memory<byte> CurrentCoreData { get => _session.Gameplay.CoreData.Current; set => _session.Gameplay.CoreData.Current = value; }
        /// <summary>현재 실제10바이트 캐시이며 별도 배열로 대체하지 않는다.</summary>
        public override byte[] CachedCoreData
        {
            get => _session.Gameplay.CoreData.Cached();
            set { if (!ReferenceEquals(value, _session.Gameplay.CoreData.Cached())) throw new InvalidOperationException("실제 CoreData 캐시 교체 거부"); }
        }
    }
}
