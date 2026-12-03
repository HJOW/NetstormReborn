using Netstorm.Core.Original;

// 메타 전투 Chat 대상과 참가자 갱신의 선택 순서를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 창·known·전투 마스터 조건의 실제 Chat 대상 변경이다.</summary>
public sealed class ClientMetaBattleChatModeTests
{
    /// <summary>창이 없으면 번역과 대상 장치 없이 참가자 목록만 갱신한다.</summary>
    [Fact]
    public void MissingWindowOnlyRefreshesMembers()
    {
        var calls = new List<string>(); var challenge = new ClientChallengeGlobals(); var game = new ClientGameplayGlobals(); var window = new ClientChatWindowGlobals();
        ClientMetaBattleChat.RefreshMode(challenge, game, window, 0, null, null, () => calls.Add("목록"));
        Assert.Equal(new[] { "목록" }, calls); Assert.Equal(0u, challenge.Current);
    }

    /// <summary>번역 중 창이 교체돼도 현재 창에 제거 명령을 보낸 뒤 참가자를 갱신한다.</summary>
    [Fact]
    public void LeavingRereadsCurrentWindowAfterTranslation()
    {
        var calls = new List<string>(); var challenge = new ClientChallengeGlobals(); var game = new ClientGameplayGlobals(); var window = new ClientChatWindowGlobals(); window.Current.Value = 7;
        ClientMetaBattleChat.RefreshMode(challenge, game, window, 0,
            value => { Assert.Equal("BATTLE", value); window.Current.Value = 9; calls.Add("번역"); return "Battle"; },
            (token, value, operation) => { Assert.Equal(9u, token); Assert.Equal("Battle", value); Assert.Equal(1u, operation); calls.Add("대상"); },
            () => calls.Add("목록"));
        Assert.Equal(new[] { "번역", "대상", "목록" }, calls);
    }

    /// <summary>known인 전투 마스터는 대상 접두 변경 없이 참가자 목록을 갱신한다.</summary>
    [Fact]
    public void KnownBattleMasterKeepsRecipient()
    {
        var challenge = new ClientChallengeGlobals(); challenge.Prepare(); var game = new ClientGameplayGlobals(); game.Player.PlayerKnown = 1; game.Player.BattleOwner = 3;
        challenge.Participant(3).Span[0x64] = 4; var window = new ClientChatWindowGlobals(); window.Current.Value = 7; int calls = 0;
        ClientMetaBattleChat.RefreshMode(challenge, game, window, 1, null, null, () => calls++);
        Assert.Equal(1, calls);
    }
}
