using System.Text;
using Netstorm.Client.Gump;
using Xunit;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HtmlZsendTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>서버 메뉴의 송신 패킷과 입력창을 확인한다. 2026-12-25 DN 2.461에서 추가했다.</summary>
public sealed class HtmlZsendTests
{
    /// <summary>세 문자열이 원문 칸에 NUL까지 들어가고 나머지는 0이다.</summary>
    [Fact]
    public void PacketWritesThreeFields()
    {
        byte[] expected = new byte[274]; new byte[] { 1, 0x87, 0x12, 1 }.CopyTo(expected, 0);
        "GUILDNEW"u8.CopyTo(expected.AsSpan(0x22)); new byte[] { 0xb0, 0xa1 }.CopyTo(expected, 0x72); "1"u8.CopyTo(expected.AsSpan(0xc2));
        Assert.Equal(expected, HtmlZsend.Packet("GUILDNEW", "\u00b0\u00a1\0뒤", "1"));
        Assert.Equal(79, HtmlZsend.Packet(new string('a', 79), "", "").Count(value => value == (byte)'a'));
        Assert.Throws<ArgumentOutOfRangeException>(() => HtmlZsend.Packet(new string('a', 80), "", ""));
    }

    /// <summary>GET 뒤에 섹션을 써서 긴 섹션은 GET 칸을 덮는다.</summary>
    [Fact]
    public void RequestMenuKeepsOriginalWriteOrder()
    {
        byte[] packet = HtmlZsend.RequestMenuPacket("Guild");
        Assert.Equal("Guild\0"u8.ToArray(), packet[4..10]); Assert.Equal("GET\0"u8.ToArray(), packet[0x22..0x26]);
        byte[] longer = HtmlZsend.RequestMenuPacket(new string('b', 40));
        Assert.Equal((byte)'b', longer[0x22]); Assert.Equal(0, longer[44]);
        Assert.Throws<ArgumentOutOfRangeException>(() => HtmlZsend.RequestMenuPacket(new string('b', 270)));
    }

    /// <summary>입력창 글자는 첫 줄만 다음 섹션의 인자가 된다.</summary>
    [Theory]
    [InlineData("REGGUILD1", "Storm\nx", "REGGUILD1(Storm)")]
    [InlineData("REGGUILD1", "", "REGGUILD1()")]
    [InlineData("A\0B", "c\0d", "A(c)")]
    public void InputSectionUsesFirstLine(string section, string text, string expected) => Assert.Equal(expected, HtmlZsend.InputSection(section, text));

    /// <summary>입력창의 배치와 제한이 원문과 같다.</summary>
    [Theory]
    [InlineData(1u, "Enter Text", 120f, 200f)]
    [InlineData(2u, "Enter Number", 300f, 332f)]
    public void ShowInputCreatesOriginalLayout(uint mode, string hint, float titleWidth, float width)
    {
        var state = new GumpCreateState { ScreenWidth = 1024, ScreenHeight = 768 }; state.Entries[0] = 99;
        var nodes = new Dictionary<uint, GumpCreateNode>(); uint next = 0, modal = 0; string initial = "", label = ""; float labelWidth = 0; var titleModes = new List<uint>();
        var dialog = new SaveFortNameDialog(state, new SaveFortNameDialogHooks
        {
            Node = t => nodes[t] as SaveFortNameDialogNode, Base = t => nodes[t], Entry = t => nodes[t] as TextEntryGumpNode,
            Allocate = size => { uint t = ++next; nodes[t] = size switch { 0x128 => new SaveFortNameDialogNode(), 0x110 => new TextEntryGumpNode(), _ => new GumpCreateNode() }; return t; },
            Decoration = (t, w, h) => { nodes[t].BaseWidth = w; nodes[t].BaseHeight = h; nodes[t].Scale = 1; },
            TextEntry = (t, w, h, value) => { nodes[t].BaseWidth = w; nodes[t].BaseHeight = h; initial = value; },
            Background = (t, w, h) => { nodes[t].BaseWidth = w; nodes[t].BaseHeight = h; },
            InputTitle = (_, w, value) => { labelWidth = w; label = value; }, FitTitle = t => nodes[t].BaseWidth = titleWidth,
            Stone = (t, _) => { nodes[t].BaseWidth = 70; nodes[t].Flags = 8; }, FitStone = _ => { }, Push = _ => { }, Translate = s => "<" + s + ">",
            Attach = (t, x, y, parent, m) => { nodes[t].X = x; nodes[t].Y = y; nodes[t].Parent = parent; if (t == 4) titleModes.Add(m); },
            Depth = (_, _) => { }, Modal = t => modal = t,
        });
        var root = (SaveFortNameDialogNode)nodes[dialog.ShowInput(mode, "Name")]; var entry = (TextEntryGumpNode)nodes[root.Entry];
        Assert.Equal((hint, "<Name>", 20f), (initial, label, labelWidth)); Assert.Equal((0x29, 0u, 160f, 20f, 45f), (entry.MaxLength, entry.Multiline, entry.BaseWidth, entry.X, entry.Y));
        Assert.Equal((mode, 1u, 0x00517d00u, 68u), (root.FortMode, root.CanCancel, root.Vtable, root.Command));
        Assert.Equal((width, 104f, (1024 - width) / 2, 332f, 1u), (root.BaseWidth, root.BaseHeight, root.X, root.Y, modal)); Assert.Equal([0u, 2u], titleModes);
    }
}
