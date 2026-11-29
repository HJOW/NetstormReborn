using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 기존 독립 원문860행의 전체352BYTE/난수/현재 전역/선택 trace를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>CPP DeckRestoreTests의 원문 입력을 공유하며 결과를 제품으로 생성하지 않는다.</summary>
public sealed class RawDeckRestoreTests
{
    /// <summary>선택된 외부 진단/TYPE 경계에서만 중단하는 검사 표식이다.</summary>
    private sealed class RestoreStop : Exception { }
    /// <summary>현재 원시 입력과 TYPE/진단의 명시 효과만 보유한다.</summary>
    private sealed class Devices
    {
        /// <summary>원본에 공급한12 DWORD 입력이다.</summary>
        public readonly uint[] Input;
        /// <summary>같은 실제 원시 Deck이다.</summary>
        public readonly byte[] Deck = new byte[352];
        /// <summary>Open/FullDeck이 공유하는 현재 게임 난수다.</summary>
        public readonly GameRandom Random;
        /// <summary>매 반복 끝 재조회할 현재 signed 타입 수다.</summary>
        public int TypeCount;
        /// <summary>짧은 평가에서 재조회하는 너겟 예외다.</summary>
        public uint ExcludedA;
        /// <summary>짧은 평가에서 재조회하는 간헐천 예외다.</summary>
        public uint ExcludedB;
        /// <summary>같은 타입을 다시 읽을 수 있는 실제 입력표다.</summary>
        private readonly FullDeckType[] _types = new FullDeckType[260];
        /// <summary>명시 효과 선택 문자열이다.</summary>
        private readonly string _mutation;
        /// <summary>외부 TYPE/진단의 실제 호출 순서다.</summary>
        public readonly List<string> Trace = [];
        /// <summary>진단 효과의1기반 횟수다.</summary>
        private int _assertions;
        /// <summary>TYPE 효과의1기반 횟수다.</summary>
        private int _typeCalls;
        /// <summary>현재 TYPE 효과가 바꿀 항목 번호다.</summary>
        private uint _currentType;
        /// <summary>기대값을 계산하지 않고 네이티브와 같은 물리 입력만 구성한다.</summary>
        public Devices(string input)
        {
            string[] fields = input.Split(','); Input = fields.Take(12).Select(value => unchecked((uint)X86Fixture.Long(value))).ToArray();
            _mutation = fields[12]; Random = new(Input[1]); TypeCount = unchecked((int)Input[8]); ExcludedA = Input[10]; ExcludedB = Input[11];
            Deck.AsSpan().Fill(0xa7); byte[] storedTypes = [0, 71, 158, 255], powers = [255, 0, 1, 128, 127];
            // 독립 원문 입력의66항목을 구성하며 미정 꼬리는 유지한다.
            for (int index = 0; index < 66; index++)
            {
                int at = index * 5; Deck[at] = storedTypes[index % 4]; Deck[at + 1] = (byte)(index % 7 + 1);
                Deck[at + 2] = powers[index % 5]; Deck[at + 3] = 37; Deck[at + 4] = (byte)index;
            }
            Put(Deck, 332, Input[7]); Put(Deck, 336, 0x12345678); Put(Deck, 340, 0x23456789); Put(Deck, 344, 0x3456789a); Put(Deck, 348, 0x456789ab);
            // 프로필은 원시group/flags 입력만 구성하며 제품 선택 규칙을 미리 실행하지 않는다.
            for (int index = 0; index < _types.Length; index++) _types[index] = new(Input[9] == 1 && index % 2 == 0 ? 9 : 10, Input[9] == 2 ? 256u : 0u);
        }
        /// <summary>현재 전역을 사본으로 고정하지 않고 원문 위치마다 읽게 한다.</summary>
        public FullDeckGlobals Globals() => new() { TypeCount = () => TypeCount, NuggetType = () => ExcludedA, GeyserType = () => ExcludedB };
        /// <summary>일치한 외부 경계의 지정 효과만 수행하며 제품 분기를 대신하지 않는다.</summary>
        private void Mutate(string boundary)
        {
            int separator = _mutation.IndexOf('-'); if (separator < 0 || _mutation[..separator] != boundary) return;
            string action = _mutation[(separator + 1)..];
            if (action == "stop") throw new RestoreStop();
            if (action.StartsWith("count", StringComparison.Ordinal))
            {
                uint value = X86Fixture.UInt(action[5..]); if (boundary.StartsWith("type", StringComparison.Ordinal)) TypeCount = unchecked((int)value); else Put(Deck, 332, value);
            }
            else if (action.StartsWith("sum", StringComparison.Ordinal)) Put(Deck, 336, X86Fixture.UInt(action[3..]));
            else if (action == "power0") Deck[2] = 0;
            else if (action == "chance0") Deck[1] = 0;
            else if (action == "group9") _types[_currentType] = _types[_currentType] with { Group = 9 };
            else if (action == "flags256") _types[_currentType] = _types[_currentType] with { Flags2 = 256 };
            else if (action == "excluded0") ExcludedA = 0;
            else if (action == "random0") Random.SetState(0);
            else throw new InvalidOperationException("Deck 원문 검사 효과 미해석");
        }
        /// <summary>현재 경계를 기록한 뒤 명시 효과를 적용하고 실제 TYPE를 반환한다.</summary>
        public DeckRestoreHooks Hooks() => new()
        {
            Assertion = line => { Trace.Add("A:" + (uint)line); Mutate("assert" + ++_assertions); },
            Type = index => { _currentType = index; Trace.Add("T:" + index); Mutate("type" + ++_typeCalls); return _types[index]; },
        };
    }
    /// <summary>지정 DWORD만 기록하는 독립 입력/검사 보조다.</summary>
    private static void Put(Span<byte> bytes, int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes[at..], value);
    /// <summary>지정 DWORD의 현재 바이트를 읽는 검사 보조다.</summary>
    private static uint Read(ReadOnlySpan<byte> bytes, int at) => BinaryPrimitives.ReadUInt32LittleEndian(bytes[at..]);

    /// <summary>양쪽 PE의 모든 정상/진단 뒤 계속/부분 중단860행을 전체 바이트와 현재 전역/trace로 대조한다.</summary>
    [Fact]
    public void IndependentNative860()
    {
        string[][] rows = X86Fixture.Read("deck-restore"); Assert.Equal(860, rows.Length);
        // 매 행마다 새 물리 입력과 공유 난수를 공급하며 이전 실행 결과를 재사용하지 않는다.
        foreach (string[] row in rows)
        {
            Assert.Equal(6, row.Length); var d = new Devices(row[1]); DeckRestoreHooks hooks = d.Hooks(); bool completed = true;
            try
            {
                if (d.Input[0] == 0) RawDeckRestore.OpenRestoredDeck(d.Deck, d.Random, d.Input[2]);
                else if (d.Input[0] == 1) RawDeckRestore.AppendRestoredDeckEntry(d.Deck, d.Input[3], d.Input[4], d.Input[5], d.Input[6], hooks);
                else { Assert.Equal(2u, d.Input[0]); RawDeckRestore.LoadFullDeck(d.Deck, d.Random, d.Globals(), hooks); }
            }
            catch (RestoreStop) { completed = false; }
            Assert.Equal(row[2] == "1", completed); uint[] state = row[3].Split(',').Select(X86Fixture.UInt).ToArray();
            Assert.Equal(state, new[] { d.Random.State(), unchecked((uint)d.TypeCount), d.ExcludedA, d.ExcludedB });
            Assert.Equal(row[4], Convert.ToHexString(d.Deck).ToLowerInvariant()); Assert.Equal(row[5], d.Trace.Count == 0 ? "-" : string.Join(';', d.Trace));
        }
    }

    /// <summary>선택된 누락은 Entry 쓰기 뒤 실패하고 실제352BYTE 경계와 빈 FullDeck의 세 초기화를 보존한다.</summary>
    [Fact]
    public void SelectedEffectsAndPhysicalStorage()
    {
        byte[] deck = new byte[352]; var random = new GameRandom(1); uint before = random.State();
        RawDeckRestore.OpenRestoredDeck(deck, random, 123); Assert.Equal(before, random.State()); Assert.Equal(123u, Read(deck, 344)); Assert.Equal(1u, Read(deck, 348) & 1);
        RawDeckRestore.OpenRestoredDeck(deck, random, 0); Assert.NotEqual(before, random.State());
        RawDeckRestore.AppendRestoredDeckEntry(deck, 75, 7, 0xffffff80, 255, new()); Assert.Equal(1u, Read(deck, 332)); Assert.Equal(128, deck[2]);
        Assert.Throws<InvalidOperationException>(() => RawDeckRestore.AppendRestoredDeckEntry(deck, 256, 7, 1, 255, new()));
        Assert.Equal(0, deck[5]); Assert.Equal(1u, Read(deck, 332));
        Put(deck, 332, 70); Assert.Throws<ArgumentOutOfRangeException>(() => RawDeckRestore.AppendRestoredDeckEntry(deck, 256, 7, 1, 255, new() { Assertion = _ => { } }));
        Put(deck, 332, 9); RawDeckRestore.LoadFullDeck(deck, random, new() { TypeCount = () => 0, NuggetType = () => throw new RestoreStop(), GeyserType = () => throw new RestoreStop() }, new());
        Assert.Equal(0u, Read(deck, 332)); Assert.Equal(0u, Read(deck, 336)); Assert.Equal(0u, Read(deck, 340));
    }

    /// <summary>FullDeck 명령의 mode1 선행 store와 실패 시 dirty 보존/정상 후 dirty1을 같은 실제 Deck/난수에서 확인한다.</summary>
    [Fact]
    public void FullDeckCommandKeepsPartialStoresAndCurrentOwner()
    {
        var full = new UIntBox(); var dirty = new UIntBox { Value = 77 }; var random = new GameRandom(1); byte[] deck = new byte[352];
        var globals = new FullDeckGlobals { TypeCount = () => 0, NuggetType = () => 0, GeyserType = () => 0 };
        Assert.Throws<InvalidOperationException>(() => RawDeckRestore.GetFullDeckCommand(full, () => 1, dirty, null, random, globals, new()));
        Assert.Equal(1u, full.Value); Assert.Equal(77u, dirty.Value);
        full.Value = 0; RawDeckRestore.GetFullDeckCommand(full, () => { Assert.Equal(1u, full.Value); return 3; }, dirty,
            owner => { Assert.Equal(3u, owner); return deck; }, random, globals, new());
        Assert.Equal(1u, dirty.Value); Assert.Equal(1u, random.State());
    }
}
