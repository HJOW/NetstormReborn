// 실제 Game의 Fort writer·MessageBoard·일반 입력 큐를 Login 일반 완료에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 일반 전투의 동일 Session 장치로만 시작 초기화를 실행한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>CoreData 실제 저장/Changed와 상태9 안내·동맹 명령 예약을 원문 부모에 제공한다.</summary>
    public void InitializeNativeGeneralBattleStart(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        session.InitializeGeneralBattleStart(owner => CreateNativeFortSnapshot().CoreData(owner, _spGlobals, _stateResources.FortCoreSeed),
            (kind, owner, parameter) => NativeWarnings.BattleStatus(unchecked((int)kind), unchecked((int)owner), unchecked((int)parameter)),
            packed => { int value = unchecked((int)packed); _driver.Input.PushCommand(0x02000122, value, value); },
            (level, text) => WriteNativeDiagnosticLog(unchecked((int)level), text), text => WriteNativeDiagnosticLog(29, text));
    }
}
