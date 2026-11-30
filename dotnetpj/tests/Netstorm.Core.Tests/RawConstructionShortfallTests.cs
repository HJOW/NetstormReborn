using System.Buffers.Binary;
using System.Text;
using Netstorm.Core.Original;
using static Netstorm.Core.Tests.RawPathProcessTests;

// 건설 비용 부족·취소 통지의 독립 PE 관측과 현재 Player 기록 소비 순서를 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>PATCH 비용 부족292입력·취소24입력과 현재 소유자/물리 경계를 대조한다.</summary>
public sealed class RawConstructionShortfallTests
{
    /// <summary>세 PE fixture 중 PATCH 전용 비용 부족292입력의 효과·표시 DWORD를 대조한다.</summary>
    [Fact]
    public void ChargeMatches292OriginalObservations()
    {
        int count = 0;
        // 미이식 Place 관측은 직접 비용 부족 본체의 관측 수에 포함하지 않는다.
        foreach (string[] row in Rows("constructionplace-x86.tsv").Where(row => row[0] == "Charge"))
        {
            uint[] v = row[2].Split(',').Select(U).ToArray(); var types = Types(); types[v[0]].Cost = F(v[6].ToString());
            var state = new ConstructionPlaceState { LocalPlayer = v[2], Authority = v[3] != 0, BattleShown = v[5] != 0 };
            // 홀수 Player의 비용 부족 비트 밖 입력은 원문 실행기와 같이 모두 켠다.
            for (uint player = 0; player < 9; player++) { state.PlayerFlags[player] = (player % 2 != 0 ? 0xfffffbffu : 0u) | (v[4] != 0 ? 0x400u : 0u); state.PlayerNames[player] = $"P{player}"; }
            var events = new List<string>(); var body = new RawConstructionPlace(new(24000, false), types, state, Hooks(events));
            body.ChargeShortfall(v[0], v[1], F(v[7].ToString()), F(v[8].ToString()), v[9], v[10]);
            Assert.Equal(row[3], Join(events)); Assert.Equal("-", row[4]); Assert.Equal(U(row[5]), state.PlayerFlags[v[1]]); count++;
        }
        Assert.Equal(292, count);
    }

    /// <summary>환불 뒤11BYTE 취소 본문이 나오는24개 원문 입력을 바이트와 사건 순서로 대조한다.</summary>
    [Fact]
    public void RejectMatches24OriginalObservations()
    {
        int count = 0;
        // 원본 취소 입력의 NaN 좌표와 큰 인자도 비트 그대로 전송한다.
        foreach (string[] row in Rows("constructionplace-x86.tsv").Where(row => row[0] == "Reject"))
        {
            uint[] v = row[2].Split(',').Select(U).ToArray(); var types = Types(); types[v[0]].Cost = F(v[4].ToString());
            var events = new List<string>(); var state = new ConstructionPlaceState { LocalPlayer = v[2], BattleShown = v[3] != 0 };
            var body = new RawConstructionPlace(new(24000, false), types, state, Hooks(events));
            body.Reject(v[0], v[1], F(v[5].ToString()), F(v[6].ToString()), v[7], v[8]);
            Assert.Equal(row[3], Join(events)); Assert.Equal("-", row[4]); Assert.Equal("-", row[5]); count++;
        }
        Assert.Equal(24, count);
    }

    /// <summary>현재 base를 한 번 고른 뒤 가산이 base를 바꿔도 원래 메모리의 현재 이름을 읽는다.</summary>
    [Fact]
    public void SelectedBaseSurvivesRebaseAndNameIsReadAfterDebit()
    {
        var before = new byte[1620]; var after = new byte[1620]; Memory<byte> current = before; int reads = 0, charges = 0;
        var types = Types(); types[100].Cost = 250; var state = new ConstructionPlaceState { Authority = false, LocalPlayer = 1 };
        var names = new List<string>(); var events = new List<string>();
        var hooks = Hooks(events) with
        {
            AddPlayerSp = (owner, delta) => { Assert.Equal(2u, owner); Assert.Equal(-250f, delta); charges++; if (charges == 1) { Name(before, 2, "KEPT"); current = after; } else Name(after, 2, "AFTER"); },
            Format = (_, name) => { names.Add(name); return "message"; },
        };
        var body = new RawConstructionPlace(new(24000, false), types, state, hooks);
        body.BindPlayerRecords(after); body.BindCurrentPlayers(() => { reads++; return current; }); Assert.Equal(0, reads);
        body.ChargeShortfall(100, 2, 20, 20, 0, 0); body.ChargeShortfall(100, 2, 20, 20, 0, 0);
        Assert.Equal(new[] { "KEPT", "AFTER" }, names); Assert.Equal(2, reads); Assert.Equal(2, charges);
        Assert.Equal(0x400u, Flags(before, 2)); Assert.Equal(0x400u, Flags(after, 2)); Assert.Equal(0u, state.PlayerFlags[2]);
    }

    /// <summary>표시 비트 쓰기 후 권한을 읽고 안내 효과 뒤 Refund가 현재 TYPE 비용을 다시 읽는다.</summary>
    [Fact]
    public void AuthoritySeesWrittenFlagsAndRefundRereadsCurrentCost()
    {
        var raw = new byte[1620]; Name(raw, 2, "P2"); BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(2 * 180 + 0x54), 0xa0000001);
        var types = Types(); types[100].Cost = 250; var state = new ConstructionPlaceState { SharedAuthority = () => { Assert.Equal(0xa0000401u, Flags(raw, 2)); return true; } };
        var events = new List<string>(); var hooks = Hooks(events) with { TellPlayer = (owner, _) => { Assert.Equal(2u, owner); events.Add("changed"); types[100].Cost = 31.75f; } };
        var body = new RawConstructionPlace(new(24000, false), types, state, hooks); body.BindPlayerRecords(raw);
        body.ChargeShortfall(100, 2, 20, 30, 0x1ff, 0x2fe);
        Assert.Equal(new[] { "F:ClientCheated(%s):P2", "X:2:cheat-token", "changed", $"A:2:{BitConverter.SingleToUInt32Bits(31f)}", "M:2:money:0202011f000000", "M:2:reject:0000a0410000f04164fffe" }, events);
    }

    /// <summary>이미 보고한 경로는 종료 없는 이름을 읽지 않고 비권한 차감을 계속하며 표시 밖 비트를 유지한다.</summary>
    [Fact]
    public void RepeatedReportSkipsNameAndPreservesOtherBits()
    {
        var raw = Enumerable.Repeat((byte)0xff, 1620).ToArray(); var types = Types(); types[100].Cost = 12;
        var events = new List<string>(); var body = new RawConstructionPlace(new(24000, false), types, new() { Authority = false }, Hooks(events)); body.BindPlayerRecords(raw);
        body.ChargeShortfall(100, 2, float.NaN, 256, 0, 0);
        Assert.Equal(new[] { $"A:2:{BitConverter.SingleToUInt32Bits(-12f)}" }, events); Assert.Equal(uint.MaxValue, Flags(raw, 2));
    }

    /// <summary>이름 NUL 오류는 비권한 차감 후 발생하며 그 전 표시 쓰기를 되돌리지 않는다.</summary>
    [Fact]
    public void MissingNameTerminatorPreservesDebitPrefix()
    {
        var raw = new byte[1620]; raw.AsSpan(2 * 180 + 0xc, 32).Fill(0xff); var types = Types(); types[100].Cost = 7;
        var events = new List<string>(); var body = new RawConstructionPlace(new(24000, false), types, new() { Authority = false }, Hooks(events)); body.BindPlayerRecords(raw);
        Assert.Throws<ArgumentOutOfRangeException>(() => body.ChargeShortfall(100, 2, 20, 20, 0, 0));
        Assert.Equal(new[] { $"A:2:{BitConverter.SingleToUInt32Bits(-7f)}" }, events); Assert.Equal(0x400u, Flags(raw, 2));
    }

    /// <summary>조회기 물리 검사는 TYPE보다 먼저이며 설치 중 조회·중복 설치·잘못된 Player 쓰기를 허용하지 않는다.</summary>
    [Fact]
    public void PlayerBindingChecksPhysicalRangeAndEntryOrder()
    {
        var events = new List<string>(); var state = new ConstructionPlaceState(); var body = new RawConstructionPlace(new(24000, false), Types(), state, Hooks(events));
        Assert.Throws<ArgumentException>(() => body.BindPlayerRecords(new byte[1619])); Assert.Throws<ArgumentException>(() => body.BindCurrentPlayers(null!));
        int reads = 0; body.BindCurrentPlayers(() => { reads++; return new byte[1]; }); Assert.Equal(0, reads);
        var failure = Assert.Throws<ArgumentOutOfRangeException>(() => body.ChargeShortfall(188, 9, 20, 20, 0, 0)); Assert.Equal("result", failure.ParamName); Assert.Equal(1, reads);
        Assert.Throws<ArgumentException>(() => body.BindCurrentPlayers(() => new byte[1620])); Assert.Empty(events);
        var direct = new RawConstructionPlace(new(24000, false), Types(), state, Hooks(events));
        Assert.Throws<ArgumentOutOfRangeException>(() => direct.ChargeShortfall(100, uint.MaxValue, 20, 20, 0, 0)); Assert.All(state.PlayerFlags, value => Assert.Equal(0u, value));
    }

    /// <summary>CD는 PATCH 비용 함수와 Player 결합을 거부하고 기존 통지 전용 환불을 유지한다.</summary>
    [Fact]
    public void CdRejectsPatchOnlyFinancialEntries()
    {
        var events = new List<string>(); var pool = new RawSidPool(24000, false, edition: OriginalEdition.Cd1072);
        var body = new RawConstructionPlace(pool, Enumerable.Range(0, 171).Select(_ => new OriginalTypeRecord()).ToArray(), new(), Hooks(events));
        Assert.Throws<InvalidOperationException>(() => body.ChargeShortfall(100, 2, 20, 20, 0, 0)); Assert.Throws<InvalidOperationException>(() => body.Reject(100, 2, 20, 20, 0, 0));
        Assert.Throws<InvalidOperationException>(() => body.BindPlayerRecords(new byte[1620])); Assert.Throws<InvalidOperationException>(() => body.BindCurrentPlayers(() => new byte[1620])); Assert.Empty(events);
    }

    /// <summary>행마다 같은 레코드를 공유할 수 있는 PATCH188개의 TYPE를 준비한다.</summary>
    private static OriginalTypeRecord[] Types() => Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
    /// <summary>빈 사건 목록도 fixture의 하이픈 형식으로 맞춘다.</summary>
    private static string Join(List<string> events) => events.Count == 0 ? "-" : string.Join(';', events);
    /// <summary>현재 Player 이름을32BYTE 안의 NUL 종료 문자열로 쓴다.</summary>
    private static void Name(byte[] raw, int player, string name) { raw.AsSpan(player * 180 + 0xc, 32).Clear(); Encoding.Latin1.GetBytes(name).CopyTo(raw.AsSpan(player * 180 + 0xc)); }
    /// <summary>현재 Player의 비정렬 비용 부족 DWORD를 읽는다.</summary>
    private static uint Flags(byte[] raw, int player) => BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(player * 180 + 0x54));
    /// <summary>원문 실행기의 사건 문자열과7/11BYTE 통지를 만드는 명시 경계를 준비한다.</summary>
    internal static ConstructionPlaceHooks Hooks(List<string> events) => new()
    {
        StoredSp = _ => throw new InvalidOperationException("직접 비용 부족은 잔액을 조회하지 않는다"),
        AddLocalSp = delta => events.Add($"L:{BitConverter.SingleToUInt32Bits(delta)}"),
        AddPlayerSp = (owner, delta) => events.Add($"A:{owner}:{BitConverter.SingleToUInt32Bits(delta)}"),
        SendMoney = (owner, notice) => { var raw = new byte[7]; raw[0] = notice.Player; raw[1] = notice.Source; raw[2] = notice.Kind; BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(3), notice.Amount); events.Add($"M:{owner}:money:{Convert.ToHexString(raw).ToLowerInvariant()}"); },
        Format = (key, name) => { events.Add($"F:{key}:{name}"); return "cheat-token"; },
        TellOthers = (owner, text) => events.Add($"X:{owner}:{text}"),
        TellPlayer = (owner, text) => events.Add($"Y:{owner}:{text}"),
        Tell = text => events.Add($"D:{text}"),
        SendReject = (owner, notice) => { var raw = new byte[11]; BinaryPrimitives.WriteSingleLittleEndian(raw, notice.X); BinaryPrimitives.WriteSingleLittleEndian(raw.AsSpan(4), notice.Y); raw[8] = notice.Type; raw[9] = notice.Argument; raw[10] = notice.Direction; events.Add($"M:{owner}:reject:{Convert.ToHexString(raw).ToLowerInvariant()}"); },
    };
}
