using System.Buffers.Binary;
using System.Text;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;
using Netstorm.Tests;

namespace Netstorm.Client.Tests; // 참가자 하위 메뉴의 독립 원본 효과열을 대조한다.

/// <summary>원본 Player 메뉴의 상태·정적 버퍼·조회와 작성 순서를 검사한다.</summary>
public sealed class RawPlayerMenuTests
{
    /// <summary>원본 입력 한 행과 같은 Player·메타·메뉴 효과를 소유한다.</summary>
    private sealed class Scene
    {
        /// <summary>원본의 독립 입력 13개다.</summary>
        private readonly uint[] _input;
        /// <summary>원본 Player 9개의 공유 바이트다.</summary>
        private readonly byte[] _players = new byte[1620];
        /// <summary>원본 메타 참가자 40개의 공유 바이트다.</summary>
        private readonly byte[] _meta;
        /// <summary>CS의 실제 부분 뷰가 시작하는 바이트 위치다.</summary>
        private readonly int _metaOffset;
        /// <summary>원본 채팅 기록이다.</summary>
        private readonly byte[] _chat = new byte[4800];
        /// <summary>방향별 동맹 상태다.</summary>
        private readonly uint[] _alliances = new uint[81];
        /// <summary>같은 관전자 상태다.</summary>
        private readonly byte[] _hidden = new byte[9];
        /// <summary>같은 사제 참여 상태다.</summary>
        private readonly uint[] _priests = new uint[9];
        /// <summary>현재 실제 식별자다.</summary>
        private readonly RawPlayerIdentity _identity;
        /// <summary>정적 송금 버퍼와 원본 명령이다.</summary>
        private readonly PlayerMenuState _state = new();
        /// <summary>조회와 작성 경계다.</summary>
        private readonly PlayerMenuHooks _hooks;
        /// <summary>입력에서 선택한 실제 owner다.</summary>
        private readonly uint _owner;
        /// <summary>현재 메뉴에 전달할 구독자다.</summary>
        private readonly uint _subscriber;
        /// <summary>꺼낸 controlled 메뉴 수다.</summary>
        private uint _taken;
        /// <summary>실제 경계의 호출 순서다.</summary>
        private readonly List<string> _trace = [];

        /// <summary>독립 입력으로 같은 실제 기록과 조회를 구성한다.</summary>
        public Scene(string[] row, bool slicedMeta = false)
        {
            _metaOffset = slicedMeta ? 11 : 0; _meta = new byte[_metaOffset + 40 * 460 + (slicedMeta ? 7 : 0)];
            _input = row.Take(13).Select(X86Fixture.UInt).ToArray();
            _owner = _input[0] == 0 ? 1u : 2u;
            _subscriber = _input[0] == 0 ? 0xfedcba98u : _input[0] == 1 ? 0x80000002u : 0xdeadbeefu;
            Put(_players, 180 + 44, 0xfedcba98); Text(_players, 180 + 12, "Local1"); _players[180 + 80] = 0x23;
            Put(_players, 2 * 180 + 44, 0x80000002); Text(_players, 2 * 180 + 12, "Alpha"); Put(_players, 8 * 180 + 44, 0xfffffff0); Text(_players, 8 * 180 + 12, "LAST");
            Put(_players, 3 * 180 + 44, 0x80000003); Text(_players, 3 * 180 + 12, "Buddy"); _players[3 * 180 + 80] = 0x23;
            _players[(int)_owner * 180 + 80] = (byte)_input[2]; _priests[_owner] = _input[3]; Put(_players, 180 + 84, (_input[4] & 16) != 0 ? 1u << (int)_owner : 0);
            // 원본 입력의 관전자와 두 방향 동맹을 같은 물리에 채운다.
            for (int index = 0; index < 9; index++) _hidden[index] = (_input[5] & (1u << index)) != 0 ? (byte)1 : (byte)0;
            _alliances[_owner * 9 + 3] = (_input[4] & 1) != 0 ? 1u : 0; _alliances[3 * 9 + _owner] = (_input[4] & 2) != 0 ? 1u : 0;
            _alliances[_owner * 9 + 8] = (_input[4] & 4) != 0 ? 1u : 0; _alliances[8 * 9 + _owner] = (_input[4] & 8) != 0 ? 1u : 0;
            // 두 메타 기록의 버전·이름·주소를 원본 배치에 쓴다.
            for (int index = 1; index <= 2; index++)
            {
                int start = _metaOffset + index * 460; Put(_meta, start, (uint)index); Put(_meta, start + 4, index == 1 ? 0xfedcba98u : 0x80000002u);
                Text(_meta, start + 38, index == 1 ? "LocalUser" : "Meta2"); _meta[start + 100] = 1;
                Put(_meta, start + 176, 1, 2); Put(_meta, start + 178, 78, 2); Put(_meta, start + 84, _input[10], 2); Text(_meta, start + 416, "udp,127.0.0.1:6800");
            }
            if (_input[11] != 0) Text(_players, (int)_owner * 180 + 48, "zlocal,127.0.0.1:6800");
            var reads = new PlayerIdentityReads
            {
                LocalOwner = () => 1, Subscriber = () => 0xfedcba98, Address = () => 0xc0a8005e, Name = () => "LocalUser",
                Battle = () => (_input[1] & 1) != 0, Editor = () => (_input[1] & 8) != 0,
                Metamap = () => (_input[1] & 4) != 0, UnknownName = () => "SOMEONE"
            };
            if (slicedMeta) reads.MetaView = () => _meta.AsMemory(_metaOffset, 40 * 460);
            _identity = new RawPlayerIdentity(OriginalEdition.Patch1078, _players, slicedMeta ? [] : _meta, _chat, reads);
            Array.Fill(_state.SendMission, (byte)0xa5); Array.Fill(_state.SendLobby, (byte)0x5a);
            Text(_state.SendMission, 0, "OLD_MISSION"); Text(_state.SendLobby, 0, "OLD_LOBBY");
            _hooks = new PlayerMenuHooks
            {
                Mission = () => (_input[1] & 2) != 0, Fort = () => (_input[1] & 16) != 0,
                AllowSend = () => (_input[6] & 1) != 0, AllowOffer = () => (_input[6] & 2) != 0, AllowBreak = () => (_input[6] & 4) != 0,
                Assertion = kind => Add("!," + (kind == PlayerMenuAssertion.MetamapNumber ? 1 : 0)),
                ParseAddress = (text, port) => Add("A," + Hex(text) + "," + port),
                Reliability = index => { Add("R," + index); if ((_input[12] & 8) != 0) _input[1] &= ~4u; return 90 + index; },
                Ignored = value => { Add("G," + value); return _input[8] != 0; },
                Whispered = value => { Add("W," + value); return (byte)_input[9]; },
                Money = value => { Add("$," + value); if ((_input[12] & 4) != 0) { _players[(int)_owner * 180 + 80] = 0; _input[6] &= ~1u; } return BitConverter.UInt32BitsToSingle(_input[7]); },
                Translate = key => { Add("T," + Hex(key)); if ((_input[12] & 1) != 0 && key == "Allied with ~i%s~.") Text(_players, 3 * 180 + 12, "Changed"); if ((_input[12] & 2) != 0 && key == "Version: ~i%d.%d~.\n") Put(_meta, _metaOffset + (int)_owner * 460 + 176, 9, 2); return key; },
                Print = PlayerMenuText.Format, BeginFancy = () => Add("F"), BeginVertical = () => Add("V"), Separator = () => Add("X"),
                Title = text => Add("D," + Hex(text)), Header = text => Add("H," + Hex(text)),
                Item = (text, command, parameter, include, enabled) => Add($"I,{Hex(text)},{command},{parameter},{include},{enabled}"),
                Checked = (check, text, command, parameter) => Add($"C,{check},{Hex(text)},{command},{parameter}"),
                TakeMenu = () => { uint token = 100 + ++_taken; Add("K," + token); return token; },
                Submenu = (text, child) => Add("S," + Hex(text) + "," + child)
            };
        }
        /// <summary>원본 리틀엔디언 WORD 또는 DWORD를 쓴다.</summary>
        private static void Put(byte[] bytes, int offset, uint value, int width = 4)
        { if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset, 2), (ushort)value); else BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(offset, 4), value); }
        /// <summary>NUL 종료 표시 바이트를 지정 위치에 쓴다.</summary>
        private static void Text(byte[] bytes, int offset, string text) { byte[] encoded = Encoding.Latin1.GetBytes(text); encoded.CopyTo(bytes, offset); bytes[offset + encoded.Length] = 0; }
        /// <summary>효과의 문자열을 원본 표의 소문자 16진수로 만든다.</summary>
        private static string Hex(string text) => Convert.ToHexStringLower(Encoding.Latin1.GetBytes(text));
        /// <summary>현재 조회와 작성 효과를 순서대로 기록한다.</summary>
        private void Add(string value) => _trace.Add(value);
        /// <summary>같은 실제 표와 효과로 메뉴를 실행하고 원본 대조값을 만든다.</summary>
        public (uint Result, string Buffers, string Trace) Run()
        {
            uint result = new RawPlayerMenu(_identity, _alliances, _hidden, _priests, _state, _hooks).Open(_subscriber);
            return (result, Convert.ToHexStringLower(_state.SendMission) + Convert.ToHexStringLower(_state.SendLobby), _trace.Count == 0 ? "-" : string.Join(';', _trace));
        }
        /// <summary>같은 정적 토큰이 이후 소유자 변경과 새 문자열을 반영하는지 확인한다.</summary>
        public void CheckStaticLifetime()
        {
            var menu = new RawPlayerMenu(_identity, _alliances, _hidden, _priests, _state, _hooks);
            Assert.NotEqual(0u, menu.Open(_subscriber)); uint token = _state.MissionTextToken;
            Assert.Equal("asksend(2)", menu.TextParameter(token));
            Put(_players, 2 * 180 + 44, 0); Put(_players, 8 * 180 + 44, _subscriber);
            Assert.NotEqual(0u, menu.Open(_subscriber)); Assert.Equal("asksend(8)", menu.TextParameter(token));
        }
        /// <summary>선택된 실제 SP 조회가 없으면 성공한 메뉴로 바꾸지 않는지 확인한다.</summary>
        public void CheckRequiredMoney()
        {
            _hooks.Money = null;
            Assert.Throws<InvalidOperationException>(() => new RawPlayerMenu(_identity, _alliances, _hidden, _priests, _state, _hooks).Open(_subscriber));
        }
    }

    /// <summary>원본 292행의 반환·정적 버퍼와 모든 조회·작성 효과를 대조한다.</summary>
    [Fact]
    public void PlayerMenuMatchesNative292() => CheckNativeRows(false);

    /// <summary>CS 부분 뷰도 사본 없이 같은 원본 292행의 현재 조회와 변이를 보존한다.</summary>
    [Fact]
    public void PlayerMenuSharedMetaSliceMatchesNative292() => CheckNativeRows(true);

    /// <summary>선택한 실제 메타 저장소로 원본 효과를 일괄 대조한다.</summary>
    private static void CheckNativeRows(bool slicedMeta)
    {
        string[][] rows = X86Fixture.Read("player-menu").Skip(1).ToArray(); Assert.Equal(292, rows.Length);
        // 첫 실패도 입력과 실제 효과를 함께 제공해 호출 순서를 추적한다.
        foreach (string[] row in rows)
        {
            var actual = new Scene(row, slicedMeta).Run();
            Assert.True(actual.Result.ToString() == row[13] && actual.Buffers == row[14] && actual.Trace == row[15],
                $"입력 {string.Join(',', row.Take(13))}\n실제 결과 {actual.Result}\n실제 버퍼 {actual.Buffers}\n실제 효과 {actual.Trace}\n원본 효과 {row[15]}");
        }
    }

    /// <summary>정적 송금 토큰의 수명과 필수 SP 조회 실패를 검사한다.</summary>
    [Fact]
    public void PlayerMenuKeepsStaticTokenAndRequiresSelectedMoney()
    {
        string[] first = X86Fixture.Read("player-menu")[1];
        new Scene(first).CheckStaticLifetime(); new Scene(first).CheckRequiredMoney();
    }
}
