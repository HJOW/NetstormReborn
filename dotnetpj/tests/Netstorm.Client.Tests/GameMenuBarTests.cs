using System.Text;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;
using Netstorm.Tests;

namespace Netstorm.Client.Tests; // 게임 메뉴의 원본 전체 효과 순서를 확인한다.

/// <summary>공유 SP 검산과 메뉴 생성의 독립 원본 510행을 대조한다.</summary>
public sealed class GameMenuBarTests
{
    /// <summary>한 관측의 실제 전역과 순서 기록을 소유한다.</summary>
    private sealed class Scene
    {
        /// <summary>모드·검산·도움말·화면·변이 입력이다.</summary>
        private readonly uint[] _input;
        /// <summary>세션과 공유하는 검산 주소다.</summary>
        public readonly IntBox Tracking = new();
        /// <summary>동일 주소를 빌리는 제품 상태다.</summary>
        public readonly GameMenuBarState State;
        /// <summary>메뉴 꺼내기 횟수다.</summary>
        private uint _takes;
        /// <summary>부착 후 조회할 현재 생성순번이다.</summary>
        private uint _serial = 77;
        /// <summary>실제 호출 순서다.</summary>
        public readonly List<string> Trace = [];
        /// <summary>독립 입력 행으로 상태를 초기화한다.</summary>
        public Scene(string input)
        {
            _input = input.Split(',').Select(X86Fixture.UInt).ToArray(); Assert.Equal(9, _input.Length);
            Tracking.Value = unchecked((int)_input[4]); State = new(Tracking) { MenuSerial = 0xa5a5a5a5 };
        }
        /// <summary>원본 라벨 바이트를 기대값의 소문자 16진수로 바꾼다.</summary>
        private static string Hex(string text) => Convert.ToHexStringLower(Encoding.Latin1.GetBytes(text));
        /// <summary>각 접근 시 현재 전역을 읽는다.</summary>
        private uint Read(GameMenuBarValue value) => value switch
        {
            GameMenuBarValue.Editor => _input[0], GameMenuBarValue.Battle => _input[1],
            GameMenuBarValue.Cheat => _input[2], GameMenuBarValue.Mission => _input[3],
            GameMenuBarValue.Width => _input[6], GameMenuBarValue.Left => _input[7],
            GameMenuBarValue.Root => 0x01001234, _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
        /// <summary>호출 중 전역과 검산을 바꿀 수 있는 실제 관측 장치를 만든다.</summary>
        public GameMenuBarHooks Hooks() => new()
        {
            Read = Read, Prepare = () => Trace.Add("P"),
            Translate = text => { Trace.Add("T," + Hex(text)); return text; }, About = () => "About NetStorm",
            Horizontal = () => { Trace.Add("H"); return 0x01001000; }, Vertical = () => Trace.Add("V"), Separator = () => Trace.Add("X"),
            Take = () => { Trace.Add("Q"); return ++_takes == 1 ? 7u : 0x01001000; },
            Child = kind =>
            {
                uint index = (uint)kind; Trace.Add("C," + index);
                if ((_input[8] & 1) != 0 && index == 0) _input[0] ^= 1;
                if ((_input[8] & 2) != 0 && index == 3) { _input[1] ^= 1; Tracking.Value = 9599; }
                return index == 5 ? ((_input[8] & 32) != 0 ? 0u : 8u) : index + 2;
            },
            Submenu = (text, child) => Trace.Add("S," + Hex(text) + "," + child),
            Item = (text, code, parameter, include) => Trace.Add("I," + Hex(text) + "," + code + "," + Hex(parameter) + "," + include + ",1,0"),
            TechnicalHelp = () => { Trace.Add("D"); if ((_input[8] & 4) != 0) { _input[2] ^= 1; _input[3] ^= 1; } return _input[5]; },
            Width = (token, width) => { Trace.Add("W," + token + "," + BitConverter.SingleToUInt32Bits(width)); if ((_input[8] & 8) != 0) _input[7] = 123; },
            Attach = (token, x, y, parent, mode) => { Trace.Add($"A,{token},{BitConverter.SingleToUInt32Bits(x)},{BitConverter.SingleToUInt32Bits(y)},{parent},{mode}"); if ((_input[8] & 16) != 0) _serial = 991; },
            Serial = token => { Assert.Equal(0x01001000u, token); return _serial; }
        };
        /// <summary>실제 본체를 실행하고 최종 상태와 효과열을 직렬화한다.</summary>
        public string Run()
        {
            Assert.Equal(0x01001000u, new RawGameMenuBar(State, Hooks()).Open()); Assert.Equal(2u, _takes);
            Assert.Same(Tracking, State.Checksum);
            return unchecked((uint)Tracking.Value) + "|" + State.MenuSerial + "|" + string.Join(';', Trace);
        }
    }
    /// <summary>모드·정수 감김·호출 중 변이에 대한 원본 510행 전체를 확인한다.</summary>
    [Fact]
    public void MenuBarMatchesNative510()
    {
        string[][] rows = X86Fixture.Read("game-menu-bar"); Assert.Equal(510, rows.Length);
        X86Fixture.CheckRows(rows, row => new Scene(row[1]).Run() == row[2]);
    }
    /// <summary>첫 하위 장치가 없으면 선행 호출을 유지한 채 명시적으로 실패한다.</summary>
    [Fact]
    public void MissingChildKeepsEarlierEffects()
    {
        var scene = new Scene("0,1,0,1,0,1,1024,85,0"); var hooks = scene.Hooks(); hooks.Child = null;
        Assert.Throws<InvalidOperationException>(() => new RawGameMenuBar(scene.State, hooks).Open());
        Assert.Equal("P;H;T,47616d65", string.Join(';', scene.Trace));
    }
}
