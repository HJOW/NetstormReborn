using Netstorm.Core.Original;
using Netstorm.Net;

// 일반 로그인 서버의 실제 파일·SP·표시와 계속 진행하는 원문 진단을 같은 Game에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignSessionLogin.inc의 기존 파일/SP/진단 경계다. 재접속 정리·미션 World 설치는 해당 후속 부모가 제공한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 준비 Session의 장치를 값으로 구성하며 파일·SP·로그 출력은 선택된 호출 때만 실행한다.</summary>
    public MissionLoginHooks<PacketConnection> CreateNativeGeneralBattleLoginServerEffects(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        return new()
        {
            LoadCurrentFort = owner => ReloadNativeGeneralBattleFort(session, owner),
            LoadFortImage = (owner, image) => { OpenNativeGeneralBattleRemoteFort(session, owner); ReadNativeGeneralBattleRemoteFort(session, owner, image.Span); },
            SetSp = (owner, amount) =>
            {
                RequireNativeGeneralBattleFortSession(session);
                RawFortMoneyLoad.SetPlayerSpAmount(unchecked((int)owner), amount, session.Sp, new()
                {
                    ClientActive = () => _gameplay.Player.PlayerKnown, LocalOwner = () => _gameplay.Player.BattleOwner,
                    Editor = () => _gameplay.World.Editor != 0 ? 1u : 0u,
                }, RefreshNativeGeneralBattleLogin);
            },
            Assertion = WriteNativeGeneralBattleLoginAssertion,
            Log = text => Console.Error.Write(text),
        };
    }
    /// <summary>원문 std::clog처럼 필터 없이 진단을 출력하고 현재 게임 값을 바꾸거나 예외를 던지지 않는다.</summary>
    private static void WriteNativeGeneralBattleLoginAssertion(string expression) => Console.Error.WriteLine("AI 원본 진단: " + expression);
    /// <summary>로그인 refresh의 전체 무효화 뒤 현재 메뉴 Refresh의 다시 그리기/전체 무효화를 원문 순서로 실행한다.</summary>
    private void RefreshNativeGeneralBattleLogin()
    {
        NativeRenderer.InvalidateAll();
        if (_mainMenu is not null) { _menuDirty = true; NativeRenderer.InvalidateAll(); }
    }
}
