// 메타 State19에 현재 Game의 장기 전역을 직접 제공한다.
namespace Netstorm.Client.Host;

/// <summary>cpppj/src/client/UberMeta.inc의 실제 State19 전역 결선이다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 Game의 상태·화면·권한·Player·주변음·CS를 빌리며 상태를 변경하지 않는다.</summary>
    /// <returns>State19 본체가 그대로 사용할 실제 장기 전역이다.</returns>
    public ClientNativeMetaStateGlobals BindNativeMetaStateGlobals()
    {
        var parser = _htmlWindows?.Parser ?? throw new InvalidOperationException("State19의 실제 HTML 배경 없음");
        return new()
        {
            State = _localState.State, Background = parser.Globals.Background, CdPresent = _localState.MetaCdPresent,
            OwnerMode = _surfaceGlobals.Storage.OwnerMode, Authority = _gameplay.Authority, Pending = _localState.MetaPending,
            Player = _gameplay.Player, HudCommand = _localState.HudModeCommand, Ambient = _localState.AmbientSound,
            Challenge = _challenge,
        };
    }
}
