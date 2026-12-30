using System.Text;
using Netstorm.Core.Original;
using Xunit;

// LAN 희생 사망 안내 Tell과 noIsland 랭크 상승(0044fa00) 순서 시험이다. (2026-12-24 DN 2.444에서 추가)
namespace Netstorm.Core.Tests;

/// <summary>cpppj DaisMultiplayerTests(CP1564)와 같은 값·순서를 고정한다.</summary>
/// <remarks>근거: cpppj o/RawDaisMultiplayer.cpp. 2026-12-24 DN 2.444에서 추가했다.</remarks>
public sealed class RawDaisMultiplayerTests
{
    /// <summary>9 Player 표(180BYTE씩)의 +12에 이름을 쓴다.</summary>
    private static byte[] Players(params (int Owner, string Name)[] names)
    {
        byte[] bytes = new byte[9 * 180];
        // 소유자별 플레이어 이름을 기록에 써 넣는다.
        foreach ((int owner, string name) in names) Encoding.Latin1.GetBytes(name + "\0").CopyTo(bytes, owner * 180 + 12);
        return bytes;
    }

    /// <summary>고정 두 섹션과 로컬·제삼자 사망 안내를 원문 서식·색으로 만든다.</summary>
    [Fact]
    public void SacrificeTellUsesOriginalSectionsAndColors()
    {
        byte[] players = Players((2, "Host"), (8, "Peer"));
        Assert.Equal("SacrificeForStormpower", RawDaisMultiplayer.SacrificeTell(new DaisChat { Kind = DaisChatKind.Stormpower }, players));
        Assert.Equal("AltarUpgrade", RawDaisMultiplayer.SacrificeTell(new DaisChat { Kind = DaisChatKind.Upgrade }, players));
        Assert.Equal("MultiplayerPriestDead(~r,Host,1)", RawDaisMultiplayer.SacrificeTell(new DaisChat { Kind = DaisChatKind.LocalPriestDead, OriginalOwner = 8, CurrentOwner = 2, Status = 1 }, players));
        Assert.Equal("MultiplayerOtherPriestDead(~a,Peer,~r,Host)", RawDaisMultiplayer.SacrificeTell(new DaisChat { Kind = DaisChatKind.OtherPriestDead, OriginalOwner = 8, CurrentOwner = 2 }, players));
        Assert.Throws<InvalidDataException>(() => RawDaisMultiplayer.SacrificeTell(new DaisChat { Kind = DaisChatKind.LocalPriestDead, CurrentOwner = 3 }, Enumerable.Repeat((byte)65, 9 * 180).ToArray()));
    }

    /// <summary>인수 0은 전체 순서, 비영 인수는 rank·접두만, 최대 rank에서는 올리지 않는다.</summary>
    [Fact]
    public void AdvanceLocalRankFollowsOriginalOrder()
    {
        // 순위 값을 주고 한 단계 올림을 실행해 결과와 호출 기록을 돌려준다.
        (byte Rank, List<string> Calls) Run(uint argument, byte rank, int maximum)
        {
            byte[] core = new byte[10]; core[4] = rank; var calls = new List<string>();
            RawDaisMultiplayer.AdvanceLocalRank(argument, new LocalRankAdvanceHooks
            {
                Core = () => core, MaximumRank = () => maximum, RefreshRank = () => calls.Add("rank"), ClearTechnology = () => calls.Add("clear"),
                EnsureBaseTechnology = index => calls.Add("base" + index), Subscriber = () => 7, EnsureThemeTechnology = theme => calls.Add("theme" + theme),
                Tell = name => calls.Add(name), Snapshot = () => calls.Add("snapshot"), SaveReconnect = () => calls.Add("save"),
            });
            return (core[4], calls);
        }
        (byte rank, List<string> calls) = Run(0, 2, 8);
        Assert.Equal(3, rank);
        Assert.Equal(["rank", "clear", "base0", "base1", "base2", "theme1", "NewRank(4)", "snapshot", "save"], calls);
        Assert.Equal(["rank"], Run(5, 2, 8).Calls);
        Assert.Equal(8, Run(0, 8, 8).Rank);
    }
}
