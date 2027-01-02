using Netstorm.Client.Host.Modding;
using Netstorm.Net;

// 저장한 전투를 쓰고 읽을 때, 어느 LAN 전투·모드의 저장인지 함께 확인한다.
// 근거: cpppj src/client/ClientLanRecovery.cpp·UberReconnect.inc다. 2026-12-25 DN 2.458(MOD-5b4)에서 추가했다.
namespace Netstorm.Client.Host;

/// <summary>게임 창을 담당하는 부분 클래스다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>한 LAN 전투가 끝날 때까지 지키는 값이다.</summary>
    /// <param name="Routes">참가자별 게임 포트다.</param><param name="BattleId">전투 식별자다.</param><param name="Mods">대기실에서 고정한 모드다.</param>
    private sealed record LanBattleContext(LanBattleRoutes Routes, uint BattleId, ModLanSnapshot Mods);

    /// <summary>!state.dat과 복구 기록을 함께 다루는 저장소다.</summary>
    private LanRecoveryStore? _lanRecoveryStore;
    /// <summary>저장소를 닫았는지다.</summary>
    private bool _lanRecoveryClosed;
    /// <summary>현재 전투의 저장 권한과 그 전투의 Session이다.</summary>
    private (HostSession Session, LanRecoverySession Lease)? _lanRecoveryLease;
    /// <summary>현재 LAN 전투의 고정 값이다. 미션이나 서버 메타맵 전투면 null이다.</summary>
    private LanBattleContext? _lanContext;
    /// <summary>마지막으로 읽은 저장에서 되살린 LAN 전투다. 재접속 예약이 가져간다.</summary>
    private LanRecoveryCapsule? _lanRestored;

    /// <summary>저장소를 처음 쓸 때 만든다. 파일은 만들지 않는다.</summary>
    private LanRecoveryStore LanRecovery() => _lanRecoveryStore ??= new(Path.Combine(UserDataRoot.Resolve().Saves(), "!state.dat")) { Failed = message => ErrorLog.Record(LogLevel.Error, "LAN recovery", message) };

    /// <summary>현재 전투의 저장 관문을 준다. 전투가 바뀌면 새 권한을 만들어 이전 전투의 늦은 저장을 막는다.</summary>
    /// <param name="session">저장할 전투다.</param>
    private LanRecoverySession LanRecoveryLease(HostSession session)
    {
        if (_lanRecoveryLease is { } current && ReferenceEquals(current.Session, session)) return current.Lease;
        LanBattleContext? context = _lanContext;
        ModLanBattle? battle = _modLanBattle;
        LanRecoverySession lease = LanRecovery().NewSession(context is null ? null : () =>
        {
            if (context.Mods.Packages.Count == 0) return new LanRecoveryCapsule(context.Routes, context.Mods, context.BattleId, 0, []).Payload();
            // 난수 초깃값을 합의하기 전에는 저장하지 않는다.
            if (battle is not { Ready: true, Seed: { } seed }) throw new InvalidOperationException("LAN 모드 합의가 끝나지 않았습니다");
            return new LanRecoveryCapsule(context.Routes, context.Mods, context.BattleId, seed, [.. battle.Faulted]).Payload();
        });
        if (battle is not null) battle.FaultChanged = () => _ = lease.Refresh();
        _lanRecoveryLease = (session, lease);
        return lease;
    }
    /// <summary>현재 전투의 저장을 끝낸다. 저장을 지우기 전이나 전투를 떠날 때 부른다.</summary>
    private void RetireLanRecovery()
    {
        if (!_lanRecoveryClosed && _missionSession is { } session) LanRecoveryLease(session).Retire();
        _lanRestored = null;
    }
    /// <summary>게임을 끝내거나 설정을 초기화할 때 저장소를 닫는다. 그 뒤의 저장은 하지 않는다.</summary>
    private void CloseLanRecovery()
    {
        RetireLanRecovery();
        _lanRecoveryClosed = true;
        _lanRecoveryStore?.Dispose();
    }

    /// <summary>저장한 전투를 확인하고 읽는다. 손상됐거나 현재 전투와 다르면 원문 읽기를 하지 않는다.</summary>
    /// <param name="inspect">참이면 안내용 조회다. 현재 값을 바꾸지 않고 저장 시각만 돌려준다.</param>
    /// <returns>원문 읽기의 저장 시각이다. 저장이 없으면 0이다.</returns>
    /// <exception cref="LanRecoveryRejected">저장으로 돌아갈 수 없다.</exception>
    private int ReadLanRecovery(bool inspect)
    {
        _lanRestored = null;
        LanRecoveryRead record = LanRecovery().Read();
        bool lan = record.Kind is LanRecoveryReadKind.LanEmpty or LanRecoveryReadKind.LanMods;
        if (record.Kind == LanRecoveryReadKind.Blocked) throw new LanRecoveryRejected(record.Error);
        if (record.Kind == LanRecoveryReadKind.Absent) return inspect ? 0 : throw new LanRecoveryRejected("missingNativeCheckpoint");
        // 시작할 때의 조회에는 비교할 현재 전투가 없다.
        LanBattleContext? expected = inspect ? null : _lanContext;
        if (expected is not null && !lan) throw new LanRecoveryRejected("missingLanCheckpoint");
        if (lan)
        {
            if (record.Kind == LanRecoveryReadKind.LanMods && !ModsAllowed) throw new LanRecoveryRejected("modRecoveryForcedOff");
            LanRecoveryCapsule restored;
            try { restored = LanRecoveryCapsule.Decode(record.Capsule, () => ModTrustedSources.Load()); }
            catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException) { throw new LanRecoveryRejected(error.Message); }
            if (expected is not null)
            {
                if (restored.BattleId != expected.BattleId || restored.Mods.Config.Sha256 != expected.Mods.Config.Sha256 || !restored.Routes.Entries.SequenceEqual(expected.Routes.Entries)) throw new LanRecoveryRejected("현재 LAN 전투와 저장이 다릅니다");
                if (_modLanBattle is { } battle)
                {
                    if (battle.Seed != restored.Seed) throw new LanRecoveryRejected("현재 모드의 난수 초깃값과 저장이 다릅니다");
                    // 저장 뒤에 난 오류로 꺼진 모드도 계속 꺼 둔다.
                    restored = restored with { Faulted = [.. restored.Faulted.Union(battle.Faulted)] };
                }
            }
            if (!inspect) _lanRestored = restored;
        }
        var startup = _startup ?? throw new InvalidOperationException("저장 상태 판독의 실제 시작 파일 장치 없음");
        return SavedStateFileRead.Read(_surfaceGlobals, _stateResources.FortNames, startup.Files, SavedStatePath(), () => new WindowsBaseFileDevice(),
            pendingAssertion: inspect ? null : () => ErrorLog.Note("저장상태 pending 이름 점 진단"), inspect: inspect, image: record.Kind == LanRecoveryReadKind.Legacy ? null : record.NativeImage);
    }

    /// <summary>저장한 전투로 돌아갈 수 없음을 원문 재접속 부모 밖으로 알리는 신호다.</summary>
    /// <param name="reason">로그에 남길 원인이다.</param>
    private sealed class LanRecoveryRejected(string reason) : Exception(reason);

    /// <summary>복구 거절을 화면에 알린다. 자세한 원인은 로그에만 남긴다.</summary>
    /// <param name="reason">원인이다.</param>
    /// <remarks>2026-12-23 DN 2.398에서 추가했고 문구는 cpppj LanRecoveryFailureBody와 같다. 2.458부터 전투 중이면 메인 메뉴로 나온 뒤 알린다. 메인 메뉴에서 고른 복구면 부른 쪽이 <see cref="ShowLanModFailure"/>로 바로 알린다.</remarks>
    private void RejectLanRecovery(string reason)
    {
        ErrorLog.Record(LogLevel.Error, "MOD recovery", reason);
        string message = ClientSurfaceGlobals.RootLanguageNumber(_startup?.Configuration.Configuration.Get("currentLanguage")) switch
        {
            7 => "저장된 전투 구성으로 복구할 수 없습니다. 로그에서 원인을 확인해 주세요.",
            2 => "Impossible de reprendre cette bataille avec sa configuration enregistrée. Consultez le journal.",
            3 => "Diese Schlacht kann mit der gespeicherten Konfiguration nicht fortgesetzt werden. Siehe Protokoll.",
            4 => "No se puede reanudar esta batalla con la configuración guardada. Consulta el registro.",
            5 => "保存された構成で戦闘を再開できません。ログで原因を確認してください。",
            _ => "This battle cannot be resumed with its saved configuration. Check the log for details.",
        };
        _lanFailure = message;
        if (_missionSession is not null) RequestNativeMainMenu();
    }
}
