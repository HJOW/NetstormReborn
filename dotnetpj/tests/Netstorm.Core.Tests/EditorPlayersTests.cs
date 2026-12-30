using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using Netstorm.Core.Original;

// 독립 x86 관측의 입력만으로 Editor Player 본체를 실행한다.
namespace Netstorm.Core.Tests;

/// <summary>004904b0의666관측·부분 중단과 선택된 직접 생성 계약이다.</summary>
public sealed class EditorPlayersTests
{
    /// <summary>명시 하위 효과 중단을 제품 오류와 구별한다.</summary>
    private sealed class Stop(string cause) : Exception(cause);

    /// <summary>기대 출력과 분리한 입력·현재 두 물리표·명시 외부 효과다.</summary>
    private sealed class Devices
    {
        /// <summary>매 조건에서 제품이 다시 읽을 signed TYPE 개수다.</summary>
        public int Count;
        /// <summary>고정 TYPE/언어/초기 flags/기술 부모 선택 입력이다.</summary>
        private readonly uint _variant, _language, _flags, _parentMode;
        /// <summary>현재 Player/handle/Pool 주소 별칭과 owner다.</summary>
        public uint PlayerBase, HandleBase, PoolBase, Owner;
        /// <summary>현재 외부 경계의 실제 호출 횟수다.</summary>
        public uint ParentCalls, Creates, FinishCalls, CountReads, RecordCalls, PlayerReads, HandleReads;
        /// <summary>TYPE getter와 번역 앞의 캡처 주소다.</summary>
        private uint _typeIndex, _capturedBase;
        /// <summary>입력으로 지정한 하위 변이와 누적 실제 사건 순서다.</summary>
        private readonly string _mutation;
        /// <summary>순서/인자를 관측하는 소유 목록이다.</summary>
        private readonly List<string> _trace = [];
        /// <summary>두 고정 Player 표이며 callback 후에도 캡처 Memory의 물리를 유지한다.</summary>
        public readonly byte[][] Players = [new byte[9 * 180], new byte[9 * 180]];
        /// <summary>현재 Client handle 두 물리와 이름 뒤 미변경 바이트다.</summary>
        public readonly byte[][] Handles = [new byte[64], new byte[64]];
        /// <summary>getter 후 변이를 같은 기록에서 읽는 실제 TYPE 입력이다.</summary>
        private readonly OriginalTypeRecord[] _types = new OriginalTypeRecord[32];
        /// <summary>각 번역 결과의 NUL 포함 수명을 별도로 소유한다.</summary>
        private readonly byte[][] _translations = new byte[3][];

        /// <summary>앞 입력6칸으로만 원시 주변 바이트/TYPE/번역을 준비한다.</summary>
        public Devices(string input)
        {
            string[] fields = input.Split(','); Assert.Equal(6, fields.Length);
            Count = int.Parse(fields[0], CultureInfo.InvariantCulture); _variant = uint.Parse(fields[1], CultureInfo.InvariantCulture);
            _language = uint.Parse(fields[2], CultureInfo.InvariantCulture); _flags = uint.Parse(fields[3], CultureInfo.InvariantCulture);
            _parentMode = uint.Parse(fields[4], CultureInfo.InvariantCulture); _mutation = fields[5];
            // 두 전체 물리의 서로 다른 입력 패턴과 각 owner의 flags만 채운다.
            for (int table = 0; table < 2; table++)
            {
                // 모든 Player 주변 바이트를 보존 여부가 드러나는 값으로 준비한다.
                for (int offset = 0; offset < Players[table].Length; offset++) Players[table][offset] = unchecked((byte)(0xa5 + offset * 13 + table * 7));
                // 초기 flags는 TYPE/제품의 지급 결과와 무관한 명시 입력이다.
                for (uint owner = 0; owner < 9; owner++) Put(Players[table], checked((int)owner * 180 + 0x50), _flags ^ (owner << 20) ^ ((uint)table << 28));
                // handle의 NUL 뒤 바이트도 전체 비교에 남긴다.
                for (int offset = 0; offset < Handles[table].Length; offset++) Handles[table][offset] = unchecked((byte)(0xd0 + offset + table * 7));
            }
            // 지급 가능성은 제품이 판정하며 검사기는 독립 TYPE 입력만 만든다.
            for (int number = 0; number < _types.Length; number++)
            {
                _types[number] = _variant == 0 ? new() { Group = number % 5 == 4 ? 10 : number % 4, Theme = number % 4 == 3 ? 5 : number % 4 }
                    : _variant == 1 ? new() { Group = number % 2 != 0 ? 10 : number % 4, Theme = number % 3 == 0 ? 5 : number % 4 }
                    : new() { Group = 10, Theme = 0 };
            }
            string[] english = ["Human Player", "Player", "Computer #%d"], other = ["Jöueur", "Moi", "Bot [%d]"];
            // CP1252 범위의 원시 번역을 UTF8 표시 문자열과 섞지 않는다.
            // 언어에 맞는 플레이어 이름 세 개를 널 종료 Latin1 바이트로 만든다.
            for (int index = 0; index < 3; index++) _translations[index] = Encoding.Latin1.GetBytes((_language == 0 ? english[index] : _language == 1 ? "" : other[index]) + '\0');
        }
        /// <summary>같은 물리의 지정4BYTE에만 명시 외부 효과를 쓴다.</summary>
        private static void Put(byte[] bytes, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(offset, 4), value);
        /// <summary>물리 전체를 원본 관측과 같은 소문자 hex로 읽는다.</summary>
        private static string Hex(ReadOnlySpan<byte> bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
        /// <summary>명시 입력의 callback 변이만 수행하며 제품 필드 쓰기를 복제하지 않는다.</summary>
        private void Mutate(string boundary)
        {
            if (_mutation == boundary + "-players1") PlayerBase = 1;
            else if (_mutation == "player-handle1" && boundary == "player") HandleBase = 1;
            else if (_mutation == "format2-flags" && boundary == "format2") Put(Players[_capturedBase], checked((int)Owner * 180 + 0x50), 0x5a5a01fc);
            else if (_mutation == "technology2-count3" && boundary == "technology2") Count = 3;
            else if (_mutation == "format2-count0" && boundary == "format2") Count = 0;
            else if (_mutation == "record1-count0" && boundary == "record1") Count = 0;
            else if ((_mutation == "record1-count12" || _mutation == "create1-count12") && boundary == _mutation.Split('-')[0]) Count = 12;
            else if (_mutation == "record1-eligible" && boundary == "record1") { _types[_typeIndex].Group = 0; _types[_typeIndex].Theme = 0; }
            else if (_mutation == "create1-pool1" && boundary == "create1") PoolBase = 1;
            else if (_mutation == "create1-parentrecord" && boundary == "create1") Put(Players[PlayerBase], checked((int)Owner * 180 + 0x9c), 999);
            else if (_mutation == boundary + "-stop") throw new Stop(boundary);
        }
        /// <summary>번역/기술 부모/서식/TYPE/직접 생성·tail만 연결한다.</summary>
        public EditorPlayersHooks Hooks() => new()
        {
            Translate = key =>
            {
                int index = key switch { "Human Player" => 0, "Player" => 1, "Computer #%d" => 2, _ => throw new InvalidOperationException("미등록 번역 키") };
                byte[] source = _translations[index]; _trace.Add($"T:{index}:{Hex(source.AsSpan(0, source.Length - 1))}"); if (index == 2) _capturedBase = PlayerBase;
                Mutate(index == 0 ? "human" : index == 1 ? "player" : "computer" + Owner); return source;
            },
            Players = () => { PlayerReads++; return Players[PlayerBase]; }, Handle = () => { HandleReads++; return Handles[HandleBase]; },
            Technology = owner =>
            {
                Owner = owner; ParentCalls++; uint parent = _parentMode != 0 ? owner == 2 ? 0u : 500 + owner : 100 + owner;
                _trace.Add($"P:{owner}:{parent}"); Put(Players[PlayerBase], checked((int)owner * 180 + 0x9c), parent); Mutate("technology" + owner); return new((ushort)parent);
            },
            Format = (capacity, source, number) =>
            {
                int end = source.Span.IndexOf((byte)0); if (end < 0 || capacity == 0) throw new ArgumentOutOfRangeException(nameof(source));
                _trace.Add($"M:{capacity}:{number}:{Hex(source.Span[..end])}"); Mutate("format" + Owner);
                string text = Encoding.Latin1.GetString(source.Span[..end]); int marker = text.IndexOf("%d", StringComparison.Ordinal);
                if (marker >= 0) text = text[..marker] + number.ToString(CultureInfo.InvariantCulture) + text[(marker + 2)..];
                if (text.Length >= capacity) text = text[..checked((int)capacity - 1)]; return Encoding.Latin1.GetBytes(text + '\0');
            },
            TypeCount = () => { CountReads++; _trace.Add($"N:{Owner}:{Count}"); return Count; },
            TypeAt = index =>
            {
                _typeIndex = (uint)index; OriginalTypeRecord kind = _types[index]; RecordCalls++; _trace.Add($"R:{index}:{kind.Group}:{kind.Theme}"); Mutate("record" + RecordCalls); return kind;
            },
            CreateContained = (parent, type, argument, flags, attach, quality) =>
            {
                Creates++; _trace.Add($"C:{PoolBase}:{parent.Value}:{type}:{argument}:{flags}:{attach}:{quality}"); Mutate("create" + Creates); return new(checked((ushort)(700 + Creates)));
            },
            Finish = () => { FinishCalls++; _trace.Add("F"); Mutate("finish"); },
        };
        /// <summary>제품 실행 뒤 현재8필드만 원문 형식으로 읽는다.</summary>
        public string State => $"{Count},{PlayerBase},{HandleBase},{PoolBase},{ParentCalls},{Creates},{FinishCalls},{CountReads}";
        /// <summary>두 전체 Player 표와 두 handle의 모든 바이트다.</summary>
        public string Raw => string.Join(':', Players.Concat(Handles).Select(bytes => Hex(bytes)));
        /// <summary>실제 실행에서 기록한 외부 사건 순서다.</summary>
        public string Trace => string.Join(';', _trace);
    }

    /// <summary>333입력·두 정밀도의666관측을 현재8필드/물리/trace와 명시 중단40까지 대조한다.</summary>
    [Fact]
    public void IndependentNative666()
    {
        int compared = 0, stopped = 0; HashSet<string> unique = [];
        // 앞 입력만 제품에 전달하며 기대열은 실행이 끝난 뒤 비교에만 사용한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "editor-players-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(6, row.Length); Assert.True(unique.Add(row[0] + '\t' + row[1]));
            var devices = new Devices(row[1]); string completion = "1";
            try { RawEditorPlayers.Initialize(devices.Hooks()); } catch (Stop stop) { completion = stop.Message; stopped++; }
            Assert.Equal(row[2], completion); Assert.Equal(row[3], devices.State); Assert.Equal(row[4], devices.Raw); Assert.Equal(row[5], devices.Trace); compared++;
        }
        Assert.Equal(666, compared); Assert.Equal(40, stopped);
    }
    /// <summary>동일 기술의 반복 직접 지급·선택되지 않은 생성 장치·누락 경계와 부분 문자열 쓰기를 검증한다.</summary>
    [Fact]
    public void RepeatedCreationSelectedHooksAndPartialCopy()
    {
        var repeated = new Devices("1,0,0,4294967295,0,none"); RawEditorPlayers.Initialize(repeated.Hooks()); RawEditorPlayers.Initialize(repeated.Hooks());
        Assert.Equal(14u, repeated.Creates); Assert.Equal(14u, repeated.ParentCalls); Assert.Equal(2u, repeated.FinishCalls); Assert.Equal(16u, repeated.PlayerReads); Assert.Equal(2u, repeated.HandleReads);
        var excluded = new Devices("16,2,0,0,0,none"); var hooks = excluded.Hooks(); hooks.CreateContained = null; RawEditorPlayers.Initialize(hooks); Assert.Equal(0u, excluded.Creates); Assert.Equal(1u, excluded.FinishCalls);
        var missing = new Devices("0,0,0,0,0,none"); hooks = missing.Hooks(); hooks.Format = null; Assert.Throws<InvalidOperationException>(() => RawEditorPlayers.Initialize(hooks));
        Assert.Equal(1u, missing.ParentCalls); Assert.Equal(2u, BinaryPrimitives.ReadUInt32LittleEndian(missing.Players[0].AsSpan(2 * 180 + 0x2c, 4))); Assert.Equal(0u, missing.FinishCalls);
        byte[] small = new byte[0xc2]; hooks = new() { Translate = _ => new byte[] { 65, 66, 0 }, Players = () => small };
        Assert.Throws<ArgumentOutOfRangeException>(() => RawEditorPlayers.Initialize(hooks)); Assert.Equal(new byte[] { 65, 66 }, small[0xc0..]);
    }
}
