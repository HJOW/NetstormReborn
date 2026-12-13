using System.Text;
using Netstorm.Client.Gump;
using Netstorm.Tests;

namespace Netstorm.Client.Tests; // Game 하위 메뉴의 원본 순서와 분기를 대조한다.

/// <summary>Game 하위 메뉴의 독립 원본 관측을 검사한다.</summary>
public sealed class GameMenuGameTests
{
    /// <summary>한 원본 행의 전역·Player와 실제 효과열이다.</summary>
    private sealed class Scene
    {
        /// <summary>원본의 20개 입력 DWORD다.</summary>
        private readonly uint[] _input;
        /// <summary>각 주소의 현재 원본 전역이다.</summary>
        private readonly Dictionary<uint, uint> _globals = [];
        /// <summary>같은 현재 Player의 원시 몸체다.</summary>
        private readonly byte[][] _players = Enumerable.Range(0, 9).Select(_ => new byte[180]).ToArray();
        /// <summary>현재 controlled 생성과 꺼내기의 수다.</summary>
        private uint _created;
        /// <summary>실제 호출 순서다.</summary>
        private readonly List<string> _trace = [];
        /// <summary>독립 관측의 입력과 보호 PE 명령 전역을 준비한다.</summary>
        public Scene(string input)
        {
            _input = input.Split(',').Select(X86Fixture.UInt).ToArray(); Assert.Equal(20, _input.Length);
            uint[] addresses = [0x5c85a4, 0x594fbc, 0x594fa4, 0x594fb8, 0x594fc8, 0x594fa0, 0x59507c, 0x595344];
            int[] indices = [1, 2, 3, 4, 5, 6, 9, 10];
            // 서로 다른 원본 전역과 현재 입력을 주소별로 보존한다.
            for (int index = 0; index < addresses.Length; index++) _globals[addresses[index]] = _input[indices[index]];
            _globals[0x540c70] = 1;
            _globals[0x5429fc] = 0x020000c2; _globals[0x542948] = 0x02000095;
            _globals[0x542938] = 0x02000091; _globals[0x542928] = 0x0200008d;
            _globals[0x542924] = 0x0200008c; _globals[0x542a60] = 0x020000db;
            _globals[0x542a08] = 0x020000c5; _globals[0x542944] = 0x02000094;
        }
        /// <summary>라벨의 원본 바이트를 관측과 같은 소문자 16진수로 바꾼다.</summary>
        private static string Hex(string text) => Convert.ToHexStringLower(Encoding.Latin1.GetBytes(text));
        /// <summary>문자열과 숫자 메뉴 인자를 관측 형식으로 구별한다.</summary>
        private static string Parameter(GameMenuParameter parameter) => parameter.Text is null ? "n" + parameter.Number : "s" + Hex(parameter.Text);
        /// <summary>관측의 실제 게임과 UI 장치를 만든다.</summary>
        private GameMenuGameHooks Hooks() => new()
        {
            Global = address => _globals[address], Player = owner => _players[checked((int)owner)],
            Translate = text => { _trace.Add("T," + Hex(text)); return text; },
            Vertical = () => { _trace.Add("V"); _created++; }, Separator = () => _trace.Add("X"),
            Take = () => { _trace.Add("Q"); return 0x01001000u + _created * 0x100; },
            Item = (text, code, parameter, include, enabled) => _trace.Add($"I,{Hex(text)},{code},{Parameter(parameter)},{include},{enabled},0"),
            Checked = (check, text, code, parameter, enabled) => _trace.Add($"K,{check},{Hex(text)},{code},{Parameter(parameter)},1,{enabled}"),
            EditingMission = () => { _trace.Add("E"); return _input[7]; }, Demo = () => { _trace.Add("D"); return _input[8]; },
            LoggedIn = () => { _trace.Add("L"); return 2; }, Priest = owner => { _trace.Add("P," + owner); return 99; },
            Money = owner => { _trace.Add("M," + owner); return 10000; }, TempleCost = () => { _trace.Add("COST"); return 1500; },
            PriestBusy = sid => { _trace.Add("B," + sid); return 0; }, Ritual = () => { _trace.Add("RI"); return 0; },
            OtherRitual = () => { _trace.Add("RO,0"); return 0; }, Captured = owner => { _trace.Add("CA," + owner); return 0; }
        };
        /// <summary>제품 본체의 토큰과 호출 순서를 원본 관측 형식으로 돌려준다.</summary>
        public string Run() => new RawGameMenuGame(Hooks()).Open() + "|" + string.Join(';', _trace);
    }

    /// <summary>미션·편집·전투 조건의 Game 하위 198행을 원본과 비교한다.</summary>
    [Fact]
    public void GameMenuMatchesNative198()
    {
        string[][] rows = X86Fixture.Read("game-menus").Where(row => row[1].StartsWith("0,", StringComparison.Ordinal)).ToArray();
        Assert.Equal(198, rows.Length); X86Fixture.CheckRows(rows, row => new Scene(row[1]).Run() == row[2]);
    }
}
