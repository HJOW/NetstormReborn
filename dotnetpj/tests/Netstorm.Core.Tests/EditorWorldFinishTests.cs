using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 보존된 원문 관측과 실제 현재 물리/쓰기/호출 순서를 비교한다.
namespace Netstorm.Core.Tests;

/// <summary>Editor 마지막 맵 처리의618관측·선택 장치·실제 부분 쓰기 계약이다.</summary>
public sealed class EditorWorldFinishTests
{
    /// <summary>원문 격리 입력의 두 독립 Pool 기준 주소다.</summary>
    private static readonly uint[] PoolBases = [0x12001000, 0x12001000 + 16000];
    /// <summary>전체 Pool/WORD 표/spot 표의 입력 물리 폭이다.</summary>
    private const int PoolBytes = 32 * 50, MapBytes = 256 * 256 * 2, SpotBytes = 256 * 256;
    /// <summary>명시 입력/관측의 전체 DWORD 십진수를 읽는다.</summary>
    private static uint Number(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>입력 또는 관측 필드의 지정 폭만 기록한다.</summary>
    private static void Put(byte[] bytes, int at, uint value, int width = 4)
    {
        // 선언된 입력 효과의 BYTE만 쓰고 주위 패턴을 유지한다.
        for (int index = 0; index < width; index++) bytes[at + index] = unchecked((byte)(value >> (index * 8)));
    }
    /// <summary>실제 표 관측의 BYTE/WORD를 읽는다.</summary>
    private static uint Read(byte[] bytes, int at, int width) => width == 1 ? bytes[at] : BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(at, width));
    /// <summary>모든 raw BYTE를 소문자 hex로 관측한다.</summary>
    private static string Hex(ReadOnlySpan<byte> bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
    /// <summary>원문 fixture의 zlib Adler32와 같은 전체 표 체크섬이다.</summary>
    private static uint Adler(byte[] bytes)
    {
        uint first = 1, second = 0;
        // 전체 표를 관측하며 제품이 쓰지 않은 칸도 포함한다.
        foreach (byte value in bytes) { first = (first + value) % 65521; second = (second + first) % 65521; }
        return (second << 16) | first;
    }
    /// <summary>원문 경계의 명시 중단을 다른 제품 예외와 구별한다.</summary>
    private sealed class BoundaryStop(string cause) : Exception(cause);

    /// <summary>기대 trace는 쓰기 후 읽을 위치 선택에만 사용한다. 제품 입력/표/응답은 변경하지 않는다.</summary>
    private sealed class TableObserver(string expected)
    {
        /// <summary>쓰기 관측 위치를 고르는 별도 읽기 전용 원문 사건 목록이다.</summary>
        private readonly string[] _expected = expected.Length == 0 ? [] : expected.Split(';');
        /// <summary>실제 하위 호출과 표 쓰기 후 읽은 값이다.</summary>
        public readonly List<string> Events = [];
        /// <summary>아직 다음 경계가 오지 않은 실제 표 대여다.</summary>
        private byte[]? _pending, _before;
        /// <summary>현재 관측할 표 종류/번호/인덱스이며 제품에 전달하지 않는다.</summary>
        private char _kind;
        /// <summary>원문 주소에서 읽을 현재 표 번호와 칸이다.</summary>
        private uint _table, _index;
        /// <summary>대여한 표의 실제 쓰기와 그 밖 모든 BYTE 보존을 읽기만 한다.</summary>
        public void Flush()
        {
            if (_pending is not { } bytes || _before is not { } before) return;
            int width = _kind == 'S' ? 2 : 1, at = checked((int)(_index * (uint)width));
            Assert.True(bytes.AsSpan(0, at).SequenceEqual(before.AsSpan(0, at)));
            Assert.True(bytes.AsSpan(at + width).SequenceEqual(before.AsSpan(at + width)));
            Events.Add($"{_kind}:{_table}:{_index}:{Read(bytes, at, width)}"); _pending = _before = null;
        }
        /// <summary>실제 현재 표를 그대로 돌려주고, 기대값은 관측용 복사/주소에만 남긴다.</summary>
        public Span<byte> Borrow(char kind, uint selected, byte[][] tables)
        {
            Flush(); byte[] current = tables[selected];
            if (Events.Count >= _expected.Length || _expected[Events.Count][0] != kind) return current;
            string[] fields = _expected[Events.Count].Split(':'); Assert.Equal(Number(fields[1]), selected);
            _kind = kind; _table = selected; _index = Number(fields[2]); _pending = current; _before = current.ToArray(); return current;
        }
        /// <summary>직전 표 쓰기를 먼저 읽고 실제 외부 호출을 기록한다.</summary>
        public void Record(string value) { Flush(); Events.Add(value); }
    }

    /// <summary>앞 입력5칸과 명시 하위 응답만 구성하는 독립 효과 장치다.</summary>
    private sealed class Devices
    {
        /// <summary>서로 다른 현재 Pool/표/spot의 실제 입력 배열이다.</summary>
        public readonly byte[][] Pools = [new byte[PoolBytes], new byte[PoolBytes]], Maps = [new byte[MapBytes], new byte[MapBytes]], Spots = [new byte[SpotBytes], new byte[SpotBytes]];
        /// <summary>원문 전역의 현재 주소 선택/개수/TYPE이다.</summary>
        public uint Pool, Map, Spot, Capacity = 16, NoIsland = 157, Island = 94;
        /// <summary>원문 보드 폭의 signed 전역이다.</summary>
        public int Board = 256;
        /// <summary>명시 Finder 결과 모드와 callback 변이다.</summary>
        private readonly uint _neighbors;
        /// <summary>원문 경계에서 적용할 고정 입력이다.</summary>
        private readonly string _mutation;
        /// <summary>현재 callback이 받은 같은 캡처 객체다.</summary>
        private EditorWorldFinishForm _form;
        /// <summary>제품 동작과 구별한 별도 관측기다.</summary>
        public TableObserver Observer = new("");
        /// <summary>제품 기대열 없이 앞 입력만으로 모든 초기 물리를 채운다.</summary>
        public Devices(string input)
        {
            string[] values = input.Split(','); Assert.Equal(5, values.Length);
            uint profile = Number(values[0]), x = Number(values[1]), y = Number(values[2]); _neighbors = Number(values[3]); _mutation = values[4];
            Capacity = profile == 5 ? 2u : 16u; NoIsland = profile == 4 ? 413u : 157u;
            // 두 물리 모두 원문 입력의 독립 주변 패턴을 보존한다.
            for (int table = 0; table < 2; table++)
            {
                // raw 슬롯의 미변경 부분을 구별하는 입력 패턴이다.
                for (int at = 0; at < PoolBytes; at++) Pools[table][at] = unchecked((byte)(at * 13 + 0xa5 + table * 7));
                // WORD 표의 전체 초기값이며 예상 삭제 칸으로 미리 보정하지 않는다.
                for (int at = 0; at < MapBytes; at++) Maps[table][at] = unchecked((byte)(at % 2 != 0 ? 0xa5 : 0x1d + table));
                Array.Fill(Spots[table], (byte)(0xb3 + table));
                // 입력 profile의 활성/비활성 슬롯과 두 좌표만 채운다.
                for (int sid = 0; sid < 32; sid++)
                {
                    Put(Pools[table], sid * 50, 0x14000000); Pools[table][sid * 50 + 10] = 85; Pools[table][sid * 50 + 11] = sid < 16 ? (byte)0 : (byte)1;
                    Put(Pools[table], sid * 50 + 14, x); Put(Pools[table], sid * 50 + 18, y);
                }
                if (profile != 0)
                {
                    Pools[table][2 * 50 + 10] = 157;
                    if (profile is 2 or 3) { Pools[table][3 * 50 + 10] = 157; Pools[table][4 * 50 + 10] = 157; Pools[table][3 * 50 + 11] = 1; }
                    if (profile == 2) Pools[table][1 * 50 + 10] = 157;
                    if (profile == 3) Pools[table][16 * 50 + 10] = 157;
                }
                Pools[table][5 * 50 + 10] = table != 0 ? (byte)42 : (byte)94; Pools[table][6 * 50 + 10] = 42; Pools[table][7 * 50 + 10] = 94;
            }
        }
        /// <summary>실제 경계에서 입력으로 지정한 전역/캡처 물리만 바꾼다.</summary>
        private void Mutate(string boundary)
        {
            if (_mutation == boundary + "-stop") throw new BoundaryStop(boundary);
            if (_mutation == boundary + "-pool1") Pool = 1; if (_mutation == boundary + "-map1") Map = 1; if (_mutation == boundary + "-spots1") Spot = 1;
            if (_mutation == boundary + "-island") Island = 42; if (_mutation == boundary + "-board0") Board = 0;
            if (_mutation == boundary + "-coordinate")
            {
                // 원문 주소에 대응하는 같은 캡처 물리만 수정한다. 현재 Pool로 바꾸지 않는다.
                for (int table = 0; table < 2; table++)
                    if (_form.Address >= PoolBases[table] && _form.Address < PoolBases[table] + PoolBytes)
                    { int at = checked((int)(_form.Address - PoolBases[table])); Put(Pools[table], at + 14, 0); Put(Pools[table], at + 18, BitConverter.SingleToUInt32Bits(2.75f)); }
            }
            if (_mutation == boundary + "-cap3") Capacity = 3; if (_mutation == boundary + "-cap20") Capacity = 20;
            if (_mutation == boundary + "-next-free") Pools[0][3 * 50 + 11] = 0;
        }
        /// <summary>현재 저장소·명시 Finder/가상/반납/Graph 응답만 공급한다.</summary>
        public EditorWorldFinishHooks Hooks() => new()
        {
            Pool = () => new(Pools[Pool], PoolBases[Pool], Capacity), NoIslandType = () => NoIsland, IslandType = () => Island, BoardSize = () => Board,
            Surfaces = () => Observer.Borrow('S', Map, Maps), Spots = () => Observer.Borrow('P', Spot, Spots),
            Begin = (form, left, top, right, bottom) =>
            {
                _form = form; Observer.Record($"B:{left}:{top}:{right}:{bottom}"); Mutate("begin");
                uint[] values = _neighbors == 0 ? [] : _neighbors == 1 ? [5] : [6, 5, 7]; int index = 0; uint calls = 0;
                return new(() => index < values.Length ? values[index] : 0, () => { Observer.Record("N:" + values[index]); Mutate("next" + ++calls); index++; });
            },
            Unpop = (form, flags) => { _form = form; Observer.Record($"U:{unchecked((int)(form.Address - PoolBases[0]))}:{flags}"); Mutate("unpop"); },
            Release = sid => { Observer.Record("R:" + sid); Mutate("release"); }, Graph = flags => { Observer.Record("G:" + flags); Mutate("graph"); },
        };
        /// <summary>실행 뒤 현재7전역을 raw DWORD 형식으로 관측한다.</summary>
        public uint[] Globals => [Pool, Map, Spot, Capacity, NoIsland, Island, unchecked((uint)Board)];
    }

    /// <summary>두 정밀도의618관측·부분 중단46을 현재 전역/모든 Pool/전체 표 체크섬/trace로 대조한다.</summary>
    [Fact]
    public void IndependentNative618()
    {
        int rows = 0, stops = 0;
        // 기대열은 제품 입력에 넣지 않고 별도 쓰기 후 관측 위치와 실행 후 비교에만 쓴다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "editor-world-finish-v2-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] columns = line.Split('\t'); Assert.Equal(7, columns.Length);
            var scene = new Devices(columns[1]) { Observer = new(columns[6]) }; string completed = "1";
            try { RawEditorWorldFinish.Finish(scene.Hooks()); scene.Observer.Flush(); }
            catch (BoundaryStop stop) { completed = stop.Message; }
            catch (ArgumentOutOfRangeException) { completed = "surface-range"; }
            Assert.Equal(columns[2], completed); if (completed != "1") stops++;
            Assert.Equal(columns[3].Split(',').Select(Number), scene.Globals); Assert.Equal(columns[4], Hex(scene.Pools[0]) + ':' + Hex(scene.Pools[1]));
            Assert.Equal(columns[5].Split(',').Select(Number), new[] { Adler(scene.Maps[0]), Adler(scene.Maps[1]), Adler(scene.Spots[0]), Adler(scene.Spots[1]) });
            Assert.Equal(columns[6], string.Join(';', scene.Observer.Events)); rows++;
        }
        Assert.Equal(618, rows); Assert.Equal(46, stops);
    }
    /// <summary>빈 Pool은 Finder/Unpop/Release를 요구하지 않고 실제 Graph(0)만 요구한다.</summary>
    [Fact]
    public void EmptyPoolRequiresOnlyFinalGraph()
    {
        int graphs = 0; var hooks = new EditorWorldFinishHooks { Pool = () => new(ReadOnlyMemory<byte>.Empty, 0x12001000, 0), Graph = flags => { Assert.Equal(0u, flags); graphs++; } };
        RawEditorWorldFinish.Finish(hooks); Assert.Equal(1, graphs); hooks.Graph = null; Assert.Throws<InvalidOperationException>(() => RawEditorWorldFinish.Finish(hooks));
    }
    /// <summary>기대 trace 주소도 없이 실제 대여 표와 Unpop/Release 중 현재 주소 교체의 부분 쓰기를 확인한다.</summary>
    [Fact]
    public void ActualPartialWritesAndCurrentAddresses()
    {
        byte[] raw = new byte[3 * 50], surface0 = new byte[MapBytes], surface1 = new byte[MapBytes], spot0 = new byte[SpotBytes], spot1 = new byte[SpotBytes];
        Array.Fill(surface0, (byte)0xa5); Array.Fill(surface1, (byte)0xa5); Array.Fill(spot0, (byte)0xa5); Array.Fill(spot1, (byte)0xa5);
        raw[2 * 50 + 10] = 157; Put(raw, 2 * 50 + 14, BitConverter.SingleToUInt32Bits(3.75f)); Put(raw, 2 * 50 + 18, BitConverter.SingleToUInt32Bits(4.25f));
        // 입력 좌표(3,4)가 가리키는 실제 고정 표 칸이다.
        const int cell = 4 * 256 + 3; uint address = 0x12001000; bool map = false, spot = false; List<string> order = [];
        var hooks = new EditorWorldFinishHooks
        {
            Pool = () => new(raw, address, 3), NoIslandType = () => 157, Surfaces = () => map ? surface1 : surface0, Spots = () => spot ? spot1 : spot0,
            Begin = (form, left, top, right, bottom) => { Assert.True(form.Bytes.Equals((ReadOnlyMemory<byte>)raw.AsMemory(100, 50))); Assert.Equal(0x12001064u, form.Address); Assert.Equal((3, 4, 3, 4), (left, top, right, bottom)); order.Add("begin"); return new(() => 0, null); },
            Unpop = (form, flags) => { Assert.Equal(0u, flags); Assert.Equal(2u, Read(surface0, cell * 2, 2)); Assert.Equal(0xa5, spot0[cell]); Assert.Equal(0xa5, spot1[cell]); order.Add("unpop"); address += 50; map = spot = true; },
            Release = sid => { Assert.Equal(1, sid); Assert.Equal(0, spot1[cell]); Assert.Equal(0xa5, spot0[cell]); Assert.Equal(2u, Read(surface0, cell * 2, 2)); Assert.Equal(0xa5a5u, Read(surface1, cell * 2, 2)); order.Add("release"); map = false; },
            Graph = flags => { Assert.Equal(0u, flags); Assert.Equal(0u, Read(surface0, cell * 2, 2)); Assert.Equal(0xa5a5u, Read(surface1, cell * 2, 2)); order.Add("graph"); },
        };
        RawEditorWorldFinish.Finish(hooks); Assert.Equal(new[] { "begin", "unpop", "release", "graph" }, order);
    }
}
