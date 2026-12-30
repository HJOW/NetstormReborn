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
        /// <summary>현재 controlled 생성 수다.</summary>
        private uint _created;
        /// <summary>현재 controlled 메뉴의 생성 순서 스택이다.</summary>
        private readonly Stack<uint> _stack = new();
        /// <summary>실제 호출 순서다.</summary>
        private readonly List<string> _trace = [];
        /// <summary>같은 현재 언어의 표시 번역이다. 독립 원본 행은 그대로 둔다.</summary>
        private readonly Func<string, string> _translate;
        /// <summary>C++ 호환 관측이면 참이다. 원본 행은 거짓으로 둔다.</summary>
        private readonly bool _compat;
        /// <summary>C++ 호환 관측의 현재 언어 번호다.</summary>
        private readonly uint _language;
        /// <summary>설정별 현재 조회 횟수다.</summary>
        private readonly Dictionary<string, uint> _reads = [];
        /// <summary>독립 관측의 입력과 보호 PE 명령 전역을 준비한다.</summary>
        public Scene(string input, Func<string, string>? translate = null, uint language = 0, bool compat = false)
        {
            _input = input.Split(',').Select(X86Fixture.UInt).ToArray(); Assert.Equal(20, _input.Length);
            _translate = translate ?? (text => text); _language = language; _compat = compat;
            uint[] addresses = [0x5c85a4, 0x594fbc, 0x594fa4, 0x594fb8, 0x594fc8, 0x594fa0, 0x59507c, 0x595344];
            int[] indices = [1, 2, 3, 4, 5, 6, 9, 10];
            // 서로 다른 원본 전역과 현재 입력을 주소별로 보존한다.
            for (int index = 0; index < addresses.Length; index++) _globals[addresses[index]] = _input[indices[index]];
            _globals[0x540c70] = 1; _globals[0x59a8ac] = 1; _globals[0x5c7910] = 1;
            _globals[0x531860] = _input[11]; _globals[0x531864] = _input[12]; _globals[0x5c78d4] = _input[13];
            _globals[0x5c7b14] = _input[14]; _globals[0x531900] = _input[15]; _globals[0x531904] = _input[16]; _globals[0x55b4b0] = _input[17];
            _globals[0x5429fc] = 0x020000c2; _globals[0x542948] = 0x02000095;
            _globals[0x542938] = 0x02000091; _globals[0x542928] = 0x0200008d;
            _globals[0x542924] = 0x0200008c; _globals[0x542a60] = 0x020000db;
            _globals[0x542a08] = 0x020000c5; _globals[0x542944] = 0x02000094;
            _globals[0x5428dc] = 0x02000079; _globals[0x542780] = 0x02000022; _globals[0x542a4c] = 0x020000d6;
            _globals[0x542914] = 0x02000088; _globals[0x542a0c] = 0x020000c6; _globals[0x542ab8] = 0x020000f1;
            _globals[0x5429ac] = 0x020000ae; _globals[0x5429d4] = 0x020000b8; _globals[0x542974] = 0x020000a0;
            _globals[0x5428ac] = 0x0200006d; _globals[0x542ab4] = 0x020000f0;
            _globals[0x5427b8] = 0x02000030; _globals[0x542a8c] = 0x020000e6; _globals[0x542a90] = 0x020000e7; _globals[0x542a30] = 0x020000cf;
            _globals[0x542988] = 0x020000a5;
        }
        /// <summary>라벨의 원본 바이트를 관측과 같은 소문자 16진수로 바꾼다.</summary>
        private static string Hex(string text) => Convert.ToHexStringLower(Encoding.Latin1.GetBytes(text));
        /// <summary>문자열과 숫자 메뉴 인자를 관측 형식으로 구별한다.</summary>
        private static string Parameter(GameMenuParameter parameter) => parameter.Text is null ? "n" + parameter.Number : "s" + Hex(parameter.Text);
        /// <summary>원본 설정 비트와 현재 조회 횟수에 따른 변이를 계산한다.</summary>
        private int Config(string key)
        {
            int index = key switch
            {
                "theammode" => 0, "useBanners" => 1, "sound" => 2, "music" => 3, "playWind" => 4,
                "swapLeftRightSpeakers" => 5, "edgeScroll" => 6, "cursorSnapToGrid" => 7, "autoDemo" => 8,
                "tellTips" => 9, "rotmode" => 10, "passedDiags" => 11, _ => throw new ArgumentOutOfRangeException(nameof(key))
            };
            uint count = _reads.GetValueOrDefault(key) + 1; _reads[key] = count;
            return unchecked((int)(((_input[18] >> index) & 1u) ^ ((_input[19] & 4) != 0 ? (count - 1) & 1u : 0u)));
        }
        /// <summary>관측의 실제 게임과 UI 장치를 만든다.</summary>
        private GameMenuGameHooks Hooks() => new()
        {
            CompatibilityResolutions = _compat ? GameMenuCompatibility.Resolutions : [],
            CompatibilityLanguages = _compat ? GameMenuCompatibility.LanguageChoices(_language) : [],
            Global = address => { if (address == 0x55b4b0) _trace.Add("PA"); return _globals[address]; }, Player = owner => _players[checked((int)owner)],
            Translate = text =>
            {
                // 조회 중 변이는 원문 키로 판정한 뒤 번역한다. 번역된 키로는 변이가 걸리지 않는다.
                if ((_input[19] & 1) != 0 && text == "Hide/Show chat - ~iF3~.") _globals[0x594fa4] ^= 1;
                if ((_input[19] & 2) != 0 && text == "Direct Draw / Full Screen") _globals[0x5c7910] ^= 1;
                if ((_input[19] & 8) != 0 && text == "View Your Priest - ~iF5~.") _globals[0x540c70] = 2;
                text = _translate(text); _trace.Add("T," + Hex(text));
                return text;
            },
            Config = key => { _trace.Add("G," + key); return Config(key); },
            ReadInt = (string key, ref int value) => { _trace.Add("R," + key); value = Config(key); },
            Vertical = () => { _trace.Add("V"); _stack.Push(0x01001000u + ++_created * 0x100); }, Separator = () => _trace.Add("X"),
            Take = () => { _trace.Add("Q"); return _stack.Pop(); },
            Item = (text, code, parameter, include, enabled) => _trace.Add($"I,{Hex(text)},{code},{Parameter(parameter)},{include},{enabled},0"),
            Checked = (check, text, code, parameter, enabled) => _trace.Add($"K,{check},{Hex(text)},{code},{Parameter(parameter)},1,{enabled}"),
            Submenu = (text, child, enabled, check) => _trace.Add($"S,{Hex(text)},{child},{enabled},{check}"),
            EditingMission = () => { _trace.Add("E"); return _input[7]; }, Demo = () => { _trace.Add("D"); return _input[8]; },
            LoggedIn = () => { _trace.Add("L"); return 2; }, Priest = owner => { _trace.Add("P," + owner); return 99; },
            Money = owner => { _trace.Add("M," + owner); return 10000; }, TempleCost = () => { _trace.Add("COST"); return 1500; },
            PriestBusy = sid => { _trace.Add("B," + sid); return 0; }, Ritual = () => { _trace.Add("RI"); return 0; },
            OtherRitual = () => { _trace.Add("RO,0"); return 0; }, Captured = owner => { _trace.Add("CA," + owner); return 0; }
        };
        /// <summary>제품 본체의 토큰과 호출 순서를 원본 관측 형식으로 돌려준다.</summary>
        public string Run() => new RawGameMenuGame(Hooks()).Open() + "|" + string.Join(';', _trace);
        /// <summary>편집 부모의 토큰과 호출 순서를 원본 관측 형식으로 돌려준다.</summary>
        public string RunEdit(uint? scenario = null)
        {
            GameMenuGameHooks hooks = Hooks(); hooks.ScenarioCommand = scenario;
            return new RawGameMenuEdit(hooks).Open() + "|" + string.Join(';', _trace);
        }
        /// <summary>보기 부모의 토큰과 호출 순서를 원본 관측 형식으로 돌려준다.</summary>
        public string RunView() => new RawGameMenuView(Hooks()).Open() + "|" + string.Join(';', _trace);
        /// <summary>옵션 부모의 토큰과 호출 순서를 원본 관측 형식으로 돌려준다.</summary>
        public string RunOptions() => new RawGameMenuOptions(Hooks()).Open() + "|" + string.Join(';', _trace);
    }

    /// <summary>미션·편집·전투 조건의 Game 하위 198행을 원본과 비교한다.</summary>
    [Fact]
    public void GameMenuMatchesNative198()
    {
        string[][] rows = X86Fixture.Read("game-menus").Where(row => row[1].StartsWith("0,", StringComparison.Ordinal)).ToArray();
        Assert.Equal(198, rows.Length); X86Fixture.CheckRows(rows, row => new Scene(row[1]).Run() == row[2]);
    }

    /// <summary>편집 메뉴와 다리 상태 하위의 독립 원본 168행을 비교한다.</summary>
    [Fact]
    public void EditMenuMatchesNative168()
    {
        string[][] rows = X86Fixture.Read("game-menus").Where(row => row[1].StartsWith("1,", StringComparison.Ordinal)).ToArray();
        Assert.Equal(168, rows.Length); X86Fixture.CheckRows(rows, row => new Scene(row[1]).RunEdit() == row[2]);
    }

    /// <summary>시나리오 명령을 명시한 편집기만 추가 행을 출력한다.</summary>
    [Fact]
    public void EditMenuAddsScenarioOnlyWhenRequested()
    {
        // 편집 메뉴 장면에 넘기는 쉼표 구분 입력 값 묶음이다.
        const string input = "1,0,0,0,0,0,0,0,0,0,1,1024,768,0,1,3,4,0,0,0";
        Assert.DoesNotContain("5363656e6172696f2e2e2e", new Scene(input).RunEdit());
        Assert.Contains("I,5363656e6172696f2e2e2e,123,n0,1,1,0", new Scene(input).RunEdit(123));
    }

    /// <summary>현재 모드·설정과 조회 중 변이의 View 부모 168행을 비교한다.</summary>
    [Fact]
    public void ViewMenuMatchesNative168()
    {
        string[][] rows = X86Fixture.Read("game-menus").Where(row => row[1].StartsWith("2,", StringComparison.Ordinal)).ToArray();
        Assert.Equal(168, rows.Length); X86Fixture.CheckRows(rows, row => new Scene(row[1]).RunView() == row[2]);
    }

    /// <summary>화면·음량·설정의 원본 Options 부모 384행을 비교한다.</summary>
    [Fact]
    public void OptionsMenuMatchesNative384()
    {
        string[][] rows = X86Fixture.Read("game-menus").Where(row => row[1].StartsWith("3,", StringComparison.Ordinal)).ToArray();
        Assert.Equal(384, rows.Length); X86Fixture.CheckRows(rows, row => new Scene(row[1]).RunOptions() == row[2]);
    }

    /// <summary>C++ 호환 관측의 Options 부모 384행을 비교한다.</summary>
    /// <remarks>입력 첫 값 4는 C++ 관측 표식이며 앞 20개에서 첫 값만 3으로 바꾸면 기존 Options 입력 형식, 마지막 21번째 값은 현재 언어 번호다. 근거: docs/exe/cpp-game-menus-fixture-20261215.md. 2026-12-15 R6-G5a1d에서 추가했다.</remarks>
    [Fact]
    public void OptionsMenuMatchesCppCompat384()
    {
        string[][] rows = X86Fixture.Read("game-menus").Where(row => row[1].StartsWith("4,", StringComparison.Ordinal)).ToArray();
        Assert.Equal(384, rows.Length);
        // 표에 없는 한자는 프로세스에서 처음 만난 순서대로 번호를 받는다. 다른 시험이 먼저 한자를 쓰면 번호가 밀리므로 관측 때(첫 세 번호)의 바이트로 되돌려 비교한다. 2026-12-29 DN 2.505
        const string observed = "1f1615051f1615061f161507"; string current = Convert.ToHexStringLower(Encoding.Latin1.GetBytes(GameMenuCompatibility.FontBytes("日本語")));
        X86Fixture.CheckRows(rows, row =>
        {
            uint language = CompatLanguage(row[1]);
            return new Scene(CompatInput(row[1]), null, language, compat: true).RunOptions().Replace(current, observed, StringComparison.Ordinal) == row[2];
        });
    }

    /// <summary>C++ 호환 입력 21값을 기존 Options 입력 20값으로 바꾼다.</summary>
    /// <param name="input">첫 값 4·마지막 언어 번호의 21값 입력이다.</param>
    /// <returns>첫 값 3의 20값 입력이다.</returns>
    private static string CompatInput(string input)
    {
        string[] values = input.Split(','); Assert.Equal(21, values.Length);
        values[0] = "3"; return string.Join(',', values, 0, 20);
    }

    /// <summary>C++ 호환 행의 언어 번호를 읽는다.</summary>
    /// <param name="input">마지막 값이 현재 언어 번호인 21값 입력이다.</param>
    /// <returns>현재 언어 번호다. T 라벨 번역에는 쓰지 않는다.</returns>
    /// <remarks>호환 관측의 T 라벨은 전 언어에서 영어 원문 그대로이므로 Translate 갈고리는 그대로 둔다. 언어 번호는 호환 언어 체크에만 쓴다. 근거: docs/exe/cpp-game-menus-fixture-20261215.md. 2026-12-15 R6-G5a1d에서 추가했다.</remarks>
    private static uint CompatLanguage(string input) => X86Fixture.UInt(input.Split(',')[20]);
}
