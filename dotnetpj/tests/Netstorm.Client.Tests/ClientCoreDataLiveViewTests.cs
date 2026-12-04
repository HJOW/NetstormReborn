using System.Buffers.Binary;
using Netstorm.Client.Player;
using Netstorm.Core.Original;

// 실제 Client CoreData의 참조·재진입·예외 접두를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>원문 Borrow의 같은 필드 쓰기와 진단 뒤 현재 주소 재조회를 검증한다.</summary>
public sealed class ClientCoreDataLiveViewTests
{
    /// <summary>빌린 뷰는 실제 owner·active·포인터·Player 슬롯과 고정 캐시 별칭을 유지한다.</summary>
    [Fact]
    public void BorrowFollowsActualOwnersAndCurrentSlots()
    {
        var core = new ClientCoreDataGlobals(); var player = new PlayerWorldState(); uint metamap = 0;
        PlayerCoreDataGlobals view = core.Borrow(player, () => metamap);
        view.TemplateOwner = 7; view.BattleOwner = 3; view.PlayerKnown = 1; view.Active = 9;
        Assert.Equal(7u, player.TemplateOwner); Assert.Equal(3u, player.BattleOwner); Assert.Equal(1u, player.PlayerKnown); Assert.Equal(9u, core.Active);
        player.BattleOwner = 4; core.Active = 11; metamap = 1; byte[] replacement = new byte[1620]; core.Players = replacement;
        Assert.Equal(4u, view.BattleOwner); Assert.Equal(11u, view.Active); Assert.Equal(1u, view.Metamap); Assert.Equal((Memory<byte>)replacement, view.Players);
        view.Current = replacement.AsMemory(108, 10); Assert.Equal(view.Current, core.Current);
        Assert.Same(core.Cached(), view.Cached); view.Cached[2] = 0x71; Assert.Equal(0x71, core.Cached()[2]);
    }

    /// <summary>잘못된 비영 owner의 물리 실패에도 앞선 두 owner·known 쓰기를 실제 전역에서 보존한다.</summary>
    [Fact]
    public void SelectFailurePreservesEarlierWrites()
    {
        var core = new ClientCoreDataGlobals { Players = new byte[1620], Current = new byte[10], Active = 9 };
        var player = new PlayerWorldState { BattleOwner = 1, TemplateOwner = 1 }; Memory<byte> current = core.Current;
        Assert.Throws<ArgumentOutOfRangeException>(() => core.Select(player, 0, 10, 77));
        Assert.Equal(10u, player.BattleOwner); Assert.Equal(77u, player.TemplateOwner); Assert.Equal(1u, player.PlayerKnown);
        Assert.Equal(9u, core.Active); Assert.Equal(current, core.Current);
    }

    /// <summary>진단이 바꾼 실제 Player 뷰/owner와 Chat 재진입의 포인터 쓰기를 정상·예외 모두 되돌리지 않는다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RestoreUsesCurrentPlayerViewAndPreservesChatWrites(bool throwChat)
    {
        byte[] original = new byte[1620], replacement = new byte[1620], external = new byte[10];
        var core = new ClientCoreDataGlobals { Players = original, Current = original.AsMemory(108, 10) };
        var player = new PlayerWorldState { BattleOwner = 1, TemplateOwner = 1 }; uint saved = 0; bool chatted = false;
        byte[] data = [0x10, 0x11, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x18, 0x19]; core.StoreMetadata(2, 11, data);
        BinaryPrimitives.WriteUInt32LittleEndian(original.AsSpan(2 * 180 + 0x2c), 99); original[2 * 180 + 0x71] = 0xa7;
        var state = new PlayerCoreRestoreState { Checking = new(() => 1u), SavedGame = new(() => saved) };
        var hooks = new PlayerCoreRestoreHooks
        {
            Assertion = (_, _, _) =>
            {
                Assert.Equal(1u, core.Active); core.Players = replacement; core.Active = 9;
                player.BattleOwner = 3; player.TemplateOwner = 7; player.PlayerKnown = 1; saved = 1;
            },
            InitializeChat = () =>
            {
                Assert.Equal(replacement.AsMemory(3 * 180 + 0x6c, 10), core.Current); Assert.Equal(9u, core.Active);
                Assert.Equal(0xa7, replacement[2 * 180 + 0x71]);
                player.BattleOwner = 4; core.Current = external; chatted = true;
                if (throwChat) throw new InvalidOperationException("실제 Chat 중단");
            },
        };
        if (throwChat) Assert.Equal("실제 Chat 중단", Assert.Throws<InvalidOperationException>(() => core.Restore(OriginalEdition.Patch1078, player, 0, state, 2, hooks)).Message);
        else core.Restore(OriginalEdition.Patch1078, player, 0, state, 2, hooks);
        Assert.True(chatted); Assert.Equal(4u, player.BattleOwner); Assert.Equal(7u, player.TemplateOwner); Assert.Equal(1u, player.PlayerKnown);
        Assert.Equal(9u, core.Active); Assert.Equal((Memory<byte>)external, core.Current); Assert.Equal((Memory<byte>)replacement, core.Players);
        Assert.Equal(new byte[] { 0x10, 0x11, 0x12, 0x13, 0x14, 0xa7, 0x16, 0x17, 0x18, 0x19 }, replacement.AsSpan(2 * 180 + 0x6c, 10).ToArray());
        Assert.Equal(new byte[5], original.AsSpan(2 * 180 + 0x6c, 5).ToArray());
    }

    /// <summary>복원 진단에서 중단해도 선행 active=1을 실제 Client에 남기고 Core 복사는 앞당기지 않는다.</summary>
    [Fact]
    public void RestoreAssertionFailureKeepsActivePrefix()
    {
        byte[] players = new byte[1620]; var core = new ClientCoreDataGlobals { Players = players };
        var player = new PlayerWorldState { BattleOwner = 1 }; var state = new PlayerCoreRestoreState { Checking = new(() => 1u) };
        core.StoreMetadata(2, 11, new byte[10]);
        Assert.Throws<InvalidOperationException>(() => core.Restore(OriginalEdition.Patch1078, player, 0, state, 2,
            new() { Assertion = (_, _, _) => throw new InvalidOperationException("진단 중단") }));
        Assert.Equal(1u, core.Active); Assert.Equal(new byte[10], players.AsSpan(2 * 180 + 0x6c, 10).ToArray());
    }

    /// <summary>메타 포인터 진단 뒤 실제 현재 슬롯을 다시 읽으며 별도 사본 주소를 반환하지 않는다.</summary>
    [Fact]
    public void ReadRequeriesCurrentAfterAssertion()
    {
        var core = new ClientCoreDataGlobals { Current = new byte[10] }; var player = new PlayerWorldState(); byte[] replacement = new byte[10];
        Memory<byte> actual = core.Read(player, 1, new() { Assertion = _ => core.Current = replacement });
        Assert.Equal((Memory<byte>)replacement, actual); Assert.Equal(actual, core.Current);
    }
}
