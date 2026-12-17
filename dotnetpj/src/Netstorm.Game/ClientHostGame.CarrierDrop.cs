using Netstorm.Core.Original;

// checkpoint 뒤 건설 확정과 운반물 배치가 같은 실제 Game Session을 사용하도록 준비한다.
namespace Netstorm.Client.Host;

/// <summary>기존 Editor의 실제 건설 요청과 운반물 투하 장치를 준비한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>완료된 Editor 또는 실행 중인 일반 전투 범위의 같은 세션에 건설 확정·요청과 CarrierDrop을 설치한다.</summary>
    /// <remarks>선택·마나 표시·회피는 같은 현재 세션을, 비용 표시는 같은 장기 Gump owner를 빌린다. 동맹 장치는 같은 Player·무시 목록·Tell·방송·상태 표시로 자동 설치한다. 재생 객체 조회/기록은 같은 장기 건설 owner의 실제 재생 상태를 잇는다.</remarks>
    public void PrepareNativeCarrierDropWorld()
    {
        HostSession session = RequireNativeWorldModulePreparation("운반물");

        // 선택 객체를 같은 현재 Session에 먼저 만들고 소유한다. 운반물 요청의 선택 수명 거부를 없앤다.
        EnsureNativeUserSelection(session, _surfaceGlobals.Storage.Types, _surfaceGlobals.Storage);
        // 마나 표시 논리를 같은 현재 Session에 설치한다. 선택의 마나 표시 요청이 실제 프로세스로 이어진다.
        session.BuildCursorManaWorldDevices();
        // 사정거리 표시 논리를 같은 현재 Session에 설치한다. 선택의 사정거리 표시 요청이 실제 프로세스로 이어진다.
        session.BuildCursorRangeWorldDevices((color, text) => WriteNativeDiagnosticLog(unchecked((int)color), text));
        // 동맹 장치를 먼저 자동 설치한다. 무시 목록은 같은 장기 Chat 목록, Tell은 같은 현재 메뉴, 방송은 같은 전송 장치, 상태는 같은 메시지 UI를 사용한다.
        HostWarningMessages warnings = _nativeWarnings ?? throw new InvalidOperationException("동맹 상태의 실제 메시지 UI 미설치");
        if (session.GeneralBattleModulesPreparing)
            session.InstallNativeGeneralBattleAllianceDevices(_chatGlobals.Channels, new()
            {
                IgnoredSubscriber = _chatWindowGlobals.Ignored.Contains, Tell = ShowNativeConstructionTell,
                Broadcast = packet => _surfaceGlobals.Storage.BroadcastAssetPacket(packet.ToArray()),
                Status = (kind, owner, target) => warnings.BattleStatus(unchecked((int)kind), unchecked((int)owner), unchecked((int)target)),
            }, kind => WriteNativeDiagnosticLog(29, "Player 참여 원문 진단: " + kind + "\n"));
        else
            session.InstallNativeAllianceDevices(
                _chatWindowGlobals.Ignored.Contains,
                ShowNativeConstructionTell,
                packet => _surfaceGlobals.Storage.BroadcastAssetPacket(packet.ToArray()),
                (kind, owner, target) => warnings.BattleStatus(unchecked((int)kind), unchecked((int)owner), unchecked((int)target)));
        // 건설 통지의 실제 owner를 공유하고 요청 전에 확정 본체를 설치한다. 재생 객체 조회/기록은 같은 장기 owner의 실제 재생 상태를 잇는다.
        ClientConstructionGlobals replayOwner = _surfaceGlobals.Construction;
        session.BuildConstructionConfirmWorldDevices(replayOwner, replayOwner.ReplayEffects(
            (x, y) => { float limit = _gameplay.WorldCells.Value; return 0f < x && x < limit && 0f < y && y < limit; },
            null));
        session.BuildConstructionRequestWorldDevices(_surfaceGlobals.Construction);
        session.BuildConstructionCommandWorldDevices();
        // 같은 실제 건설 확정 뒤 로컬 간헐천을 준비하며 생성은 Login/미션의 원래 호출 위치까지 미룬다.
        // 두 실제 생성 부모가 같은 현재 설정 조회를 사용한다. 구성 시 조회하지 않는다.
        session.BuildLocalGeyserWorldDevices(replayOwner, ReadNativeGeyserConfig, _surfaceGlobals.WallSeconds);
        session.BuildWorldGeyserWorldDevices(new()
        {
            ConfigInt = ReadNativeGeyserConfig, WallSeconds = _surfaceGlobals.WallSeconds,
            Demo = () => CurrentMissionGuide?.Gate.Demo ?? 0, Log = text => WriteNativeDiagnosticLog(0x1d, text),
        });
        // 서버 주문은 실제 입력 큐에 넣고 선택은 같은 살아 있는 선택 객체로 보낸다.
        session.BuildCarrierDropWorldDevices(NativeCarrierDropPresentation(session));
    }

    /// <summary>현재 실제 Game 입력·선택·비용 UI 장치로 운반물 투하 표현을 만든다.</summary>
    /// <param name="session">같은 Game의 미션 Session이다.</param>
    /// <returns>실제 비용 창·입력 큐·선택·회피에 연결된 표현 장치다.</returns>
    /// <remarks>2026-12-17 2.215에서 Editor·일반 전투 모듈과 미션 제품 세션이 같은 표현 장치를 공유하도록 분리했다. 호출 시점에 게임 상태를 변경하지 않는다.</remarks>
    private CarrierDropPresentation NativeCarrierDropPresentation(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        // 서버 주문은 실제 입력 큐에 넣고 선택은 같은 살아 있는 선택 객체로 보낸다.
        return new CarrierDropPresentation
        {
            Popup = ShowNativeFloatingSp,
            Queue = (command, type, flags) => _driver.Input.PushCommand(command, unchecked((int)type), unchecked((int)flags)),
            Select = (sid, force, activate) => { _ = session.SelectViaActiveSelection(sid, force, activate); },
            Escape = (sid, distance, ev) => { _ = session.EscapeWorldCarrier(sid, distance, unchecked((uint)ev)); },
        };
    }

    /// <summary>현재 Game 설정에서 간헐천 기본값을 조회한다.</summary>
    /// <param name="key">설정 키다.</param>
    /// <param name="fallback">설정이 없을 때 쓸 기본값이다.</param>
    /// <returns>현재 설정의 정수값이다.</returns>
    /// <remarks>2026-12-17 2.217에서 Editor·일반 전투 모듈과 미션 제품 세션의 간헐천 장치가 같은 설정 조회를 쓰도록 분리했다. 호출 시 설정값을 읽기만 한다.</remarks>
    private int ReadNativeGeyserConfig(string key, int fallback)
    {
        (_startup ?? throw new InvalidOperationException("간헐천 설정의 실제 Startup 미설치")).Configuration.ReadInt(key, ref fallback);
        return fallback;
    }
}
