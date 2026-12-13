using System.Buffers.Binary;
using System.Text;
using Netstorm.Client.Gump;
using Netstorm.Tests;

namespace Netstorm.Client.Tests; // 현재 Player 목록 작성의 독립 원본을 대조한다.

/// <summary>일반·중앙 목록의 원본 530행과 현재 Player 조회 순서를 확인한다.</summary>
public sealed class GameMenuPlayersTests
{
    /// <summary>한 원본 입력의 현재 Player, GUI와 관측 효과다.</summary>
    private sealed class Scene
    {
        /// <summary>원본의 20개 입력 DWORD다.</summary>
        private readonly uint[] _input;
        /// <summary>현재 원본 전역과 관전자 표다.</summary>
        private readonly Dictionary<uint, uint> _globals = [];
        /// <summary>실제 아홉 Player의 원시 기록이다.</summary>
        private readonly byte[][] _players = Enumerable.Range(0, 9).Select(_ => new byte[180]).ToArray();
        /// <summary>현재 controlled 메뉴 스택이다.</summary>
        private readonly Stack<uint> _stack = new();
        /// <summary>생성한 메뉴 수다.</summary>
        private uint _created;
        /// <summary>실제 경계의 순서다.</summary>
        private readonly List<string> _trace = [];
        /// <summary>중앙 배치가 조회하는 현재 메뉴 크기다.</summary>
        private readonly GumpCreateNode _node = new() { BaseWidth = 130.5f, BaseHeight = 201.25f };
        /// <summary>원본 입력과 같은 Player 및 상태를 만든다.</summary>
        public Scene(string input)
        {
            _input = input.Split(',').Select(X86Fixture.UInt).ToArray(); Assert.Equal(20, _input.Length);
            uint[] addresses = [0x5c85a4, 0x594fbc, 0x594fa4, 0x594fb8, 0x594fc8, 0x594fa0, 0x59507c, 0x595344, 0x531860, 0x531864, 0x5c78d4, 0x5c7b14, 0x531900, 0x531904, 0x55b4b0];
            int[] indices = [1, 2, 3, 4, 5, 6, 9, 10, 11, 12, 13, 14, 15, 16, 17];
            // 실제 전역마다 같은 입력 필드를 유지한다.
            for (int index = 0; index < addresses.Length; index++) _globals[addresses[index]] = _input[indices[index]];
            _globals[0x563e38] = 0x01001234;
            // 현재 Player 몸체의 subscriber·flags·이름과 관전 상태를 원본 시험과 같이 준비한다.
            for (uint owner = 0; owner < 9; owner++)
            {
                bool active = owner != 0 && ((_input[18] >> (int)(owner - 1)) & 1) != 0;
                byte[] player = _players[owner]; BinaryPrimitives.WriteUInt32LittleEndian(player.AsSpan(0x2c, 4), active ? owner * 100 : 0);
                player[0x50] = (byte)((owner % 2 != 0 ? 1u : 0x20u) | (owner % 3 == 0 ? 8u : 0u));
                Encoding.ASCII.GetBytes("Player" + owner).CopyTo(player, 0x0c); _globals[0x52f81e + owner] = (_input[15] >> (int)owner) & 1;
            }
        }
        /// <summary>원본 라벨 바이트를 소문자 16진수로 바꾼다.</summary>
        private static string Hex(string value) => Convert.ToHexStringLower(Encoding.Latin1.GetBytes(value));
        /// <summary>현재 관측과 동일한 게임·UI 장치를 만든다.</summary>
        private GameMenuGameHooks Hooks() => new()
        {
            Global = address => _globals[address], Player = owner => _players[owner],
            Translate = text => { _trace.Add("T," + Hex(text)); return text; },
            Vertical = () => { _trace.Add("V"); _stack.Push(0x01001000u + ++_created * 0x100); },
            Fancy = () => { _trace.Add("F"); _stack.Push(0x01001000u + ++_created * 0x100); },
            Title = text => _trace.Add("TITLE," + Hex(text)),
            RefreshPriest = owner => { _trace.Add("RF," + owner); if ((_input[19] & 16) != 0) _players[owner][0x50] ^= 0x21; },
            Rank = index => { _trace.Add("RANK," + index); return unchecked((int)index + 3); },
            RankPicture = rank => { _trace.Add("PIC," + rank); return "~[Iicon.B" + rank + "]"; },
            Level = owner => { _trace.Add("LEVEL," + owner); if ((_input[19] & 32) != 0) _globals[0x594fa4] = 1; return unchecked((int)(0x100 + owner + 4)); },
            Format = (pattern, value) => { _trace.Add("FMT," + Hex(pattern) + "," + value); return pattern.Replace("%d", value.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal); },
            PlayerMenu = subscriber => { _trace.Add("PM," + subscriber); return 200 + subscriber / 100; },
            Submenu = (label, child, enabled, check) => _trace.Add($"S,{Hex(label)},{child},{enabled},{check}"),
            Current = () => { _trace.Add("N"); return _stack.Peek(); }, Take = () => { _trace.Add("Q"); return _stack.Pop(); },
            Node = token => { Assert.Equal(_stack.Peek(), token); return _node; },
            AttachCurrent = (x, y, parent) => { _trace.Add($"A,{unchecked((uint)x)},{unchecked((uint)y)},{parent}"); _stack.Pop(); }
        };
        /// <summary>제품 본체의 토큰과 전체 효과를 원본 관측 형식으로 돌려준다.</summary>
        public string Run()
        {
            uint token = new RawGameMenuPlayers(Hooks()).Open(_input[7] != 0); Assert.Empty(_stack);
            return token + "|" + string.Join(';', _trace);
        }
    }

    /// <summary>목록·관전·미션과 fancy 위치의 독립 원본 530행을 모두 비교한다.</summary>
    [Fact]
    public void PlayersMenuMatchesNative530()
    {
        string[][] rows = X86Fixture.Read("player-list-menu"); Assert.Equal(530, rows.Length);
        X86Fixture.CheckRows(rows, row => new Scene(row[1]).Run() == row[2]);
    }
}
