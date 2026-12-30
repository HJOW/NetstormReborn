using System.Globalization;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 TechnologyListMenuTests, Scene 형식이 있다.
namespace Netstorm.Tests;

/// <summary>희생 보상 창의 기술 목록과 선택 요청을 원본 관측 자료와 대조한다.</summary>
/// <remarks>cpppj tests/TechnologyListMenuTests.cpp와 같은 두 fixture를 쓴다. 2026-12-25 DN 2.460에서 추가했다.</remarks>
public sealed class TechnologyListMenuTests
{
    /// <summary>쉼표로 나눈 수를 DWORD로 읽는다. 음수도 같은 비트로 읽는다.</summary>
    private static uint[] Numbers(string text) => text.Split(',').Select(value => unchecked((uint)long.Parse(value, CultureInfo.InvariantCulture))).ToArray();

    /// <summary>관측 입력 한 줄로 만든 TYPE 표와 호출 기록이다.</summary>
    private sealed class Scene
    {
        /// <summary>기록할 수 있는 80개 TYPE이다.</summary>
        private readonly OriginalTypeRecord[] _types = Enumerable.Range(0, 80).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>현재 관측 입력이다.</summary>
        public uint[] Row { get; }
        /// <summary>원본과 비교할 호출 순서다.</summary>
        public List<string> Trace { get; } = [];

        /// <summary>입력에서 정해진 규칙으로 TYPE을 만든다.</summary>
        public Scene(string row)
        {
            Row = Numbers(row);
            // 원본 관측 때와 같은 단계·원소·묶음이다.
            for (int type = 0; type < _types.Length; type++) { _types[type].Level = type % 4 - 1; _types[type].Theme = type % 6; _types[type].Group = type % 11 != 0 ? 0 : 10; }
        }

        /// <summary>호출 이름과 인자를 적는다.</summary>
        private void Event(string name, params uint[] values) => Trace.Add(string.Join(':', values.Select(value => value.ToString(CultureInfo.InvariantCulture)).Prepend(name)));

        /// <summary>목록 본체가 빌리는 장치다. 전체 목록이면 번역·서식까지 기록한다.</summary>
        public TechnologyListMenu Menu(bool all) => new(new TechnologyListMenuHooks
        {
            TypeCount = () => (int)Row[3], Type = number => _types[number], PriestType = () => 5, TempleProduct = () => 9, NuggetType = () => 154,
            CurrentTechnology = () => { Event("T"); return 50; },
            Level = target => { Assert.Equal(10u, target); Event("L", target); return unchecked(Row[2] + 1); },
            Owns = (parent, type) => { Event("O", parent, type); return Row[4] != 0 && type % 3 == 1 ? type : 0; },
            Translate = text => { Event(all ? "X:" + text : "X"); return text; },
            Description = type => { Event("D", type); if (Row[6] != 0) _types[type].Level = 7; return "T" + type; },
            Format = (_, name, level) => { Event("F", uint.Parse(name[1..], CultureInfo.InvariantCulture), (uint)level); return $"{name} (Level {level})"; },
            Item = (label, command, value, enabled) => Event(all ? "I:" + label : "I", command, value, enabled ? 1u : 0),
            Assertion = line => Event("A", line), Reference = target => { Event("C"); Event("B", target); },
            ThemeName = theme => { Event("E", (uint)theme); return "E" + theme; }, Separator = () => Event("S"),
            FormatString = (pattern, value) => { Event($"FS:{pattern}:{value}"); return pattern.Replace("%s", value, StringComparison.Ordinal); },
            FormatNumber = (pattern, value) => { Event("FN:" + pattern, unchecked((uint)value)); return pattern.Replace("%d", value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal); },
            Surface = _ =>
            {
                double x = Math.Truncate(BitConverter.UInt32BitsToSingle(Row[7]) + 0.99989998340606689453125), y = Math.Truncate(BitConverter.UInt32BitsToSingle(Row[8]) + 0.99989998340606689453125);
                return x < 0 || y < 0 || x > 255 || y > 255 ? 0 : Row[9];
            },
            PoolCapacity = () => 64, HomeIsland = () => () => Row[10], Island = surface => { Event("J", surface); if (Row[12] != 0) Row[10] = 99; return Row[11]; },
        });
    }

    /// <summary>관측 자료의 줄을 읽는다.</summary>
    private static string[][] Rows(string name) => File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", name))
        .Where(line => line.Length != 0 && line[0] != '#').Select(line => line.Split('\t')).ToArray();

    /// <summary>원소별 목록과 두 세기의 367입력이 반환·저장 수·40칸·호출 순서까지 원본과 같다.</summary>
    [Fact]
    public void ThemeListReplaysOriginal()
    {
        string[][] rows = Rows("technology-list-menu-x86.tsv"); Assert.Equal(367, rows.Length);
        // 원본 입력 한 줄씩 같은 갈래를 부른다.
        foreach (string[] fields in rows)
        {
            var scene = new Scene(fields[0]); TechnologyListMenu menu = scene.Menu(false);
            uint[] output = Enumerable.Repeat(0xa5a5a5a5u, 40).ToArray(); int stored = 0, result = 0, theme = unchecked((int)scene.Row[1]), level = unchecked((int)scene.Row[2]);
            Span<uint> room = output.AsSpan(0, (int)scene.Row[5]);
            if (scene.Row[0] == 2) menu.AppendTheme(10, theme);
            else result = scene.Row[0] == 0 ? menu.CountKnown(room, ref stored, theme, level) : menu.CountCandidates(room, ref stored, theme, level);
            Assert.Equal(fields[1], scene.Trace.Count == 0 ? "-" : string.Join(';', scene.Trace));
            Assert.Equal(Numbers(fields[2]), output.Prepend((uint)stored).Prepend((uint)result));
        }
    }

    /// <summary>전체 목록 100입력의 행·활성 여부·호출 순서가 원본과 같다.</summary>
    [Fact]
    public void WholeListReplaysOriginal()
    {
        string[][] rows = Rows("technology-all-menu-x86.tsv"); Assert.Equal(100, rows.Length);
        // 제단 번호의 상위 WORD는 원본처럼 버린다.
        foreach (string[] fields in rows)
        {
            var scene = new Scene(fields[0]); scene.Menu(true).AppendAll(0x1234000a);
            Assert.Equal(fields[1], string.Join(';', scene.Trace));
        }
    }

    /// <summary>세 선택은 같은 6B 요청을 만들고 뗌은 보내지 않는다.</summary>
    [Fact]
    public void ChoiceSendsOriginalRequest()
    {
        var sent = new List<string>(); var asserted = new List<uint>(); uint dais = 0x1234;
        var hooks = new RitualChoiceInputHooks { Dais = () => dais, NuggetType = () => 154, DaisType = () => 135, Assertion = asserted.Add, Send = (target, packet) => sent.Add(target + ":" + Convert.ToHexString(packet)) };
        Assert.True(RitualChoiceInput.Dispatch(new(GameMenuCommands.GetNewTechCommand, 0, 0x01020304), hooks));
        Assert.True(RitualChoiceInput.Dispatch(new(GameMenuCommands.RequestStormpowerCommand, 0, 7), hooks));
        Assert.True(RitualChoiceInput.Dispatch(new(GameMenuCommands.UpgradeAltarCommand, 0, 0x00054321), hooks));
        Assert.True(RitualChoiceInput.Dispatch(new(GameMenuCommands.GetNewTechCommand | InputCode.Release, 0, 1), hooks));
        Assert.False(RitualChoiceInput.Dispatch(new('A', 0, 0), hooks));
        Assert.Equal(["9:016B0A00341204030201", "9:016B0A0034129A000000", "9:016B0A00214387000000"], sent); Assert.Empty(asserted);
        dais = 0; Assert.True(RitualChoiceInput.Dispatch(new(GameMenuCommands.RequestStormpowerCommand, 0, 0), hooks)); Assert.Equal([0x838u], asserted); Assert.Equal(4, sent.Count);
    }

    /// <summary>보상 창 이름의 세 인자는 제단·단계·업그레이드 가능 여부다.</summary>
    [Fact]
    public void SectionCarriesAltarAndLevel()
    {
        Assert.Equal("SacrificeMenu(300,1,1)", HostSession.SacrificeMenuSection(300, 1));
        Assert.Equal("SacrificeMenu(300,3,0)", HostSession.SacrificeMenuSection(300, 3));
    }
}
