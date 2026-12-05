using Netstorm.Core.Original;

// 일반 전투 Login의 현재 Fort 파일과 실제 장기 배지·변환표·Core seed를 연결한다.
namespace Netstorm.Client.Host;

/// <summary>같은 현재 Game/Runtime에서 자기 Fort 파일 재조회와 실제 후처리 부모를 제공한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>원격 슬롯의 BattleFortSpec을 실제 사용자 작업 공간으로 해석하고 원문 신규 manager만 준비한다.</summary>
    public void OpenNativeGeneralBattleRemoteFort(HostSession session, uint owner)
    {
        RequireNativeGeneralBattleFortSession(session);
        var editor = _editor ?? throw new InvalidOperationException("원격 Fort의 실제 작업 공간 없음");
        var startup = _startup ?? throw new InvalidOperationException("원격 Fort의 실제 Config 없음");
        session.OpenGeneralBattleRemoteFort(owner, editor.Workspace.Files,
            (remote, local) => editor.Workspace.Resolve(FortCurrentNameDevices.SelectRemoteFortPath(_stateResources.FortNames,
                startup.Configuration, remote, local, text => WriteNativeDiagnosticLog(29, text))),
            text => WriteNativeDiagnosticLog(29, text));
    }

    /// <summary>현재 원격 manager에 실제 수신 이미지를 병합하며 사용자 작업 파일 거부와 원문 Changed를 연결한다.</summary>
    public void ReadNativeGeneralBattleRemoteFort(HostSession session, uint owner, ReadOnlySpan<byte> image)
    {
        RequireNativeGeneralBattleFortSession(session);
        var editor = _editor ?? throw new InvalidOperationException("원격 Fort의 실제 작업 공간 없음");
        session.ReadGeneralBattleRemoteFort(owner, image, editor.Workspace.Files, text => WriteNativeDiagnosticLog(29, text));
    }

    /// <summary>현재 일반 전투의 같은 Session/장기 저장소를 확인하며 상태/known/적재 완료를 합성하지 않는다.</summary>
    private void RequireNativeGeneralBattleFortSession(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!ReferenceEquals(_missionSession, session) || _missionRuntime is null || _missionRuntime.Released
            || !ReferenceEquals(_missionRuntime.Session, session) || !ReferenceEquals(session.Gameplay, _gameplay)
            || !ReferenceEquals(session.LocalState, _localState) || !ReferenceEquals(session.Pool, _surfaceGlobals.Storage.Pool))
            throw new ArgumentException("일반 Login Fort의 같은 실제 Game/Session/Runtime 필요", nameof(session));
        if (!session.NativeLoaded || !session.OwnerMode.Battle || session.OwnerMode.Fort || session.OwnerMode.Challenge
            || session.WorldGlobals.MissionPost || session.WorldGlobals.Editor != 0)
            throw new InvalidOperationException("일반 Login Fort의 준비된 비미션 Native 전투 필요");
        _ = session.GeneralBattleOptions;
    }

    /// <summary>현재 이름/fortSpec을 실제 작업 namespace로 선택한 뒤 원문 Load를 실행한다. 같은 이름의 기존 manager는 보존한다.</summary>
    public void ReloadNativeGeneralBattleFort(HostSession session, uint slot)
    {
        RequireNativeGeneralBattleFortSession(session);
        if (slot >= 9) throw new ArgumentOutOfRangeException(nameof(slot), "현재 Fort 실제9슬롯 범위");
        string path = PrepareNativeMetaFortPath();
        var startup = _startup ?? throw new InvalidOperationException("일반 Fort 전체 읽기의 실제 VFS 없음");
        _stateResources.Templates.LoadFile(slot, new FortTemplate(), path,
            DataManagerFileRead.Bind(NativeMetaFortLoadHooks(), startup.Files, () => new WindowsBaseFileDevice()));
    }

    /// <summary>같은 실제 Fort 파일·Player·CoreData·Technology/Deck과 두 UI 갱신을 원문 LocalFort 순서로 실행한다.</summary>
    public void LoadNativeGeneralBattleLocalFort(HostSession session, uint slot)
    {
        RequireNativeGeneralBattleFortSession(session);
        session.LoadGeneralBattleLocalFort(slot, _stateResources.FortBadges, _stateResources.FortTypeConversion,
            _stateResources.FortCoreSeed, owner => ReloadNativeGeneralBattleFort(session, owner), RefreshNativeStormPower, RefreshNativeChatRankPrefix);
    }
}
