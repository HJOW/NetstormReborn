using Netstorm.Core.Original;

// 실제 Host의 장기 SP/Player와 건설 환불의 연결을 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>기존 실제 자료 구성기를 사용해 환불 본체의 세션 소유권을 검사한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 TYPE/PlayerKnown·로컬 번호와 같은 SP 저장소를 사용하며 반납 뒤 API를 거부한다.</summary>
    [Fact]
    public void ActualConstructionRefundUsesCurrentSpAndPlayerGlobals()
    {
        var (session, types, surface) = SquidPacketScene(); var notices = new List<(uint Player, ConstructionMoneyNotice Notice)>();
        session.BindSquidPacketDevices(surface.Storage, SquidPacketNames(session, types), new() { ConstructionMoney = (player, notice) => notices.Add((player, notice)) });
        Assert.Same(session.Pool, session.ConstructionRefund.Pool); types[100].Cost = 37.75f;
        session.Sp.Set(2, BitConverter.SingleToUInt32Bits(100));
        session.ConstructionRefund.Refund(100, 2); Assert.Equal(137f, BitConverter.UInt32BitsToSingle(session.Sp.Get(2)));
        session.MissionPlayer.BattleOwner = 2; session.MissionPlayer.PlayerKnown = 2;
        session.ConstructionRefund.Refund(100, 2); Assert.Equal(137f, BitConverter.UInt32BitsToSingle(session.Sp.Get(2)));
        session.MissionPlayer.PlayerKnown = 0;
        session.ConstructionRefund.Refund(100, 2); Assert.Equal(174f, BitConverter.UInt32BitsToSingle(session.Sp.Get(2)));
        Assert.Equal(3, notices.Count); Assert.All(notices, item => { Assert.Equal(2u, item.Player); Assert.Equal(37, item.Notice.Amount); });
        session.ReleasePlayerProcesses(); Assert.Throws<InvalidOperationException>(() => session.ConstructionRefund);
    }
    /// <summary>실제 통지 장치 미설치는 양수 환불의 원문 가산 이후 위치에서 드러나고 너겟 제외는 소비하지 않는다.</summary>
    [Fact]
    public void MissingConstructionMoneyDeviceFailsOnlyWhenSelected()
    {
        var (session, types, surface) = SquidPacketScene(); session.BindSquidPacketDevices(surface.Storage, SquidPacketNames(session, types), new());
        session.MissionPlayer.PlayerKnown = 0; types[100].Cost = 4; session.Sp.Set(1, BitConverter.SingleToUInt32Bits(10));
        Assert.Throws<InvalidOperationException>(() => session.ConstructionRefund.Refund(100, 1)); Assert.Equal(14f, BitConverter.UInt32BitsToSingle(session.Sp.Get(1)));
        session.GameAux.NuggetTypeBox.Value = 100; session.ConstructionRefund.Refund(100, 1); Assert.Equal(14f, BitConverter.UInt32BitsToSingle(session.Sp.Get(1)));
        session.ReleasePlayerProcesses();
    }

    /// <summary>비용 부족은 현재 Player 물리와 권한을 읽고 원문 순서로 안내·환불·취소한다.</summary>
    [Fact]
    public void ConstructionShortfallUsesCurrentPlayerRecordsAndAuthority()
    {
        var (session, types, surface) = SquidPacketScene(); var calls = new List<string>();
        session.BindSquidPacketDevices(surface.Storage, SquidPacketNames(session, types), new()
        {
            ConstructionMoney = (player, notice) => calls.Add($"money:{player}:{notice.Amount}"),
            ConstructionFinancial = new()
            {
                Format = (format, name) => $"{format}:{name}",
                TellOthers = (player, message) => calls.Add($"others:{player}:{message}"),
                TellPlayer = (player, message) => calls.Add($"player:{player}:{message}"),
                Tell = message => calls.Add($"tell:{message}"),
                SendReject = (player, notice) => calls.Add($"reject:{player}:{notice.X}:{notice.Y}"),
            },
        });
        types[100].Cost = 10; session.Sp.Set(2, BitConverter.SingleToUInt32Bits(20));
        "Alice"u8.CopyTo(session.PlayerRecords.AsSpan(2 * 180 + 12));
        session.Gameplay.Authority.Boss = true;
        session.ConstructionRefund.ChargeShortfall(100, 2, 4, 5, 0, 0);
        Assert.Equal(0x400u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(session.PlayerRecords.AsSpan(2 * 180 + 0x54)) & 0x400u);
        Assert.Equal(30f, BitConverter.UInt32BitsToSingle(session.Sp.Get(2)));
        Assert.Equal(new[] { "others:2:ClientCheated(%s):Alice", "player:2:ServerThinksYouCheated", "money:2:10", "reject:2:4:5" }, calls);
        calls.Clear(); session.Gameplay.Authority.Boss = false;
        session.ConstructionRefund.ChargeShortfall(100, 2, 4, 5, 0, 0);
        Assert.Equal(20f, BitConverter.UInt32BitsToSingle(session.Sp.Get(2))); Assert.Empty(calls);
        session.PlayerRecords[2 * 180 + 0x55] = 0;
        session.ConstructionRefund.ChargeShortfall(100, 2, 4, 5, 0, 0);
        Assert.Equal(10f, BitConverter.UInt32BitsToSingle(session.Sp.Get(2)));
        Assert.Equal(new[] { "tell:ServerCheated(%s):Alice" }, calls);
        session.ReleasePlayerProcesses();
    }
}
