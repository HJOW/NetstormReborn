using Netstorm.Client.Mission;

// 실제 사제 보호막 안내를 같은 Game의 현재 번역/Tell와 기존 음향에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>마비/저HP 사제의 실제 보호막 소리·안내를 두 Session factory가 공유한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>장치를 빌리기만 하며 보호막/안내/소리를 미리 실행하지 않는다.</summary>
    private RawPriestWorldEffects MakeNativePriestEffects(HostMissionAudio audio, HostSession session)
    {
        var input = _menuInput ?? throw new InvalidOperationException("사제 보호막의 실제 Tell 소비자 없음");
        var effects = audio.BindPriest(session);
        effects.Shield.Translate = TranslateNativeChatText; effects.Shield.Tell = input.ShowTell;
        return effects;
    }
}
