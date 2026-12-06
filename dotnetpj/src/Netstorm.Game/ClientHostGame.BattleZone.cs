using Netstorm.Core.Original;

// 일반 전투 Zone의 실제 설정/벽시각/이름 정제/수송을 현재 Game에서 연결한다.
namespace Netstorm.Client.Host;

/// <summary>State7 후반 Zone 부분의 실제 Game 장치다. 자연 State 부모와 로그인 등록은 후속이다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 준비된 일반 전투 Session의 실제 보관 Zone을 설치·반납한 뒤 서버 시계를 등록한다.</summary>
    public void InstallNativeGeneralBattleZone(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!ReferenceEquals(_missionSession, session) || _missionRuntime is null || _missionRuntime.Released
            || !ReferenceEquals(_missionRuntime.Session, session) || !ReferenceEquals(session.LocalState, _localState)
            || !ReferenceEquals(session.Gameplay, _gameplay) || !ReferenceEquals(session.Connections, _connections))
            throw new ArgumentException("일반 전투 Zone의 같은 Game/Session/Runtime 필요", nameof(session));
        var startup = _startup ?? throw new InvalidOperationException("일반 전투 Zone의 실제 설정 미설치");
        // 설정의 현재 값이 존재할 때만 원문 기본값을 덮어쓴다.
        int ConfigInt(string key, int fallback) { startup.Configuration.ReadInt(key, ref fallback); return fallback; }
        var synchronization = _nativeBattleClockSynchronization ??= CreateNativeClockSynchronization();
        session.InstallGeneralBattleZone(new()
        {
            LoginTimeout = () => ConfigInt("loginTimeout", 30), Seconds = _surfaceGlobals.WallSeconds,
            StoreNameBytes = (subscriber, name) => RawMissionPacketFields.SanitizePlayerName(subscriber, name.Span),
            Serve = session.CampaignTransport.Serve,
            Assertion = expression => _surfaceGlobals.Storage.AssertDisplay(expression, "\\Ns\\O\\Uber.cpp", 0),
        }, unchecked((uint)ConfigInt("gameServerPort", 6799)));
        // 원문은 실제 Zone 반납이 끝난 뒤에만 같은5번 수신기/송수신 수/서버 응답모드를 설치한다.
        synchronization.InitializeServer(session.CampaignTransport.Dispatch);
        // State13의 실제 Commander 연결과 같은 시계 보정 owner를 보관한다.
        _nativeBattleClockSynchronization = synchronization;
    }
}
