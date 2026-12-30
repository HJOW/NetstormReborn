using System.Buffers.Binary;
using System.Globalization;
using System.Runtime.InteropServices;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

// 실제 마나 프로세스의 전체 필드·raw31슬롯·전역·모든 효과와 연속 호출을 대조한다.
namespace Netstorm.Client.Tests;

// 독립642입력과 경계 계약을 검사한다.
public sealed class X86CursorManaTests
{
    /// <summary>원문 십진 DWORD 목록이다.</summary>
    private static uint[] Numbers(string text) => text.Split(',').Select(X86Fixture.UInt).ToArray();

    /// <summary>원문의 각 입력을 같은 물리/고정 상태에 독립 준비한다.</summary>
    private sealed class Scene
    {
        /// <summary>부모·표시 객체가 공유하는 실제 풀이다.</summary>
        public readonly RawSidPool Pool = new(24000, false);

        /// <summary>현재 TYPE 입력이다.</summary>
        public readonly OriginalTypeRecord[] Types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();

        /// <summary>Host와 같은 double 시각의 독립 입력이다.</summary>
        public readonly SquidProcessState Clock = new();

        /// <summary>실제 단일 전역·커서·필드 저장소다.</summary>
        public readonly CursorManaGlobals Globals = new();

        /// <summary>같은 현재 커서 토큰을 빌린다.</summary>
        public readonly CursorDropState Cursor = new();

        /// <summary>실제 단일 필드 저장소다.</summary>
        public readonly CursorManaFields Fields = new();

        /// <summary>저장된36DWORD 입력이다.</summary>
        public uint[] Input = [];

        /// <summary>모든 가상 효과와 각 실제 호출 후 전체 필드다.</summary>
        public string Trace = string.Empty, Steps = string.Empty;

        /// <summary>외부 할당/콜백 입력의 현재 상태다.</summary>
        public int Created, Returned;

        /// <summary>첫 선택된 외부 효과만 현재 개수/시간을 바꾸는 명시 입력이다.</summary>
        public bool Mutated;

        /// <summary>raw 입력 슬롯을 실제 Pool에서 확보한다. 검사는 게임/장치를 열지 않는다.</summary>
        public Scene()
        {
            // 부모·표시 객체의 모든 후보가 같은 실제 풀을 사용한다.
            for (int sid = 5; sid <= 150; sid++) Assert.Equal(sid, Pool.Allocate(SidAllocation.Client));
        }

        /// <summary>free/dead 입력도 준비하는 검사 전용 실제 뷰다.</summary>
        public Span<byte> Raw(int sid) => MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(Pool.Slot(sid)), Pool.SlotStride);

        /// <summary>DWORD 입력을 원본 순서대로 읽으며 기대값은 계산하지 않는다.</summary>
        private static void Put(Span<byte> bytes, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.Slice(offset, 4), value);

        /// <summary>원본의 가상 경계 사건 형식을 유지한다.</summary>
        public void Event(string kind, params uint[] values) => Trace += (Trace.Length == 0 ? "" : ";") + kind + (values.Length == 0 ? "" : ":" + string.Join(':', values.Select(value => value.ToString(CultureInfo.InvariantCulture))));

        /// <summary>최초 선택된 외부 효과만 현재 개수/시간을 바꾸는 명시 입력이다.</summary>
        public void Mutate(string kind)
        {
            // 한 번만 바꾸며 모드와 종류가 맞을 때만 적용한다.
            if (Mutated) return;
            uint mode = Input[19];
            if (!((mode == 1 && kind == "D") || (mode == 2 && kind == "V") || (mode == 3 && kind == "X") || (mode == 4 && kind == "D") || (mode == 5 && kind == "O") || (mode == 6 && kind == "A"))) return;
            Mutated = true;
            if (mode >= 1 && mode <= 5) Put(Fields.Bytes, 0x84, 1);
            if (mode == 4) Put(Fields.Bytes, 0xd8, 0);
            Clock.Now += mode == 1 ? .125 : mode == 2 ? .25 : mode == 5 ? .5 : mode == 6 ? 1.25 : 0;
        }

        /// <summary>입력의 두 DWORD를 원본 double 시각으로 읽는다.</summary>
        private static double InputTime(uint[] input, int index) => BitConverter.UInt64BitsToDouble(((ulong)input[index + 1] << 32) | input[index]);

        /// <summary>실행 전 입력만 준비하며 이전 행의 결과는 공유하지 않는다.</summary>
        public void Prepare(uint[] values)
        {
            // 36DWORD 입력과 0xa5 표식을 설치한다.
            Assert.Equal(36, values.Length);
            Input = values; Trace = Steps = string.Empty; Created = Returned = 0; Mutated = false;
            Fields.Bytes.AsSpan().Fill(0xa5);
            Cursor.CursorGump = values[17]; Globals.MapLimit = () => unchecked((int)values[18]); Globals.RadiusLimit = () => BitConverter.UInt32BitsToSingle(values[34]); Globals.InvalidPoint = BitConverter.UInt32BitsToSingle(values[35]);
            Clock.Now = InputTime(values, 22);
            Types[100].Theme = unchecked((int)values[1]); Types[100].FootX = unchecked((int)values[2]); Types[100].FootY = unchecked((int)values[3]);
            // raw 슬롯의 무관한 바이트도 표식으로 채워 실제 쓰기 범위를 검사한다.
            for (int sid = 50; sid <= 150; sid++)
            {
                if (sid >= 80 && sid != 150) continue;
                Span<byte> bytes = Raw(sid);
                bytes.Fill(0xa5); Put(bytes, 0, 1); bytes[10] = (byte)(sid == 150 ? 100 : 103);
                bytes[11] = (byte)(sid == 150 ? 0 : values[13] | ((values[15] >> (sid - 50) & 1u) != 0 ? 4u : 0u) | ((values[16] >> (sid - 50) & 1u) != 0 ? 2u : 0u));
                Put(bytes, 6, sid == 150 ? 90u : 0u, 2); Put(bytes, 14, sid == 150 ? values[28] : values[30]); Put(bytes, 18, sid == 150 ? values[29] : values[31]);
            }
            Put(Fields.Bytes, 0, 0x50c468u); Put(Fields.Bytes, 4, 90); Put(Fields.Bytes, 8, 150);
            // SID0은 명시 입력이며 생성/판정의 기대값을 만들지 않는다.
            for (int index = 0; index < 30; index++) Put(Fields.Bytes, 12 + 4 * index, (values[14] >> index & 1) != 0 ? 0u : unchecked((uint)(50 + index)));
            Put(Fields.Bytes, 0x84, values[4]); Put(Fields.Bytes, 0x88, values[5]); Put(Fields.Bytes, 0x98, values[6]); Put(Fields.Bytes, 0x90, values[7]); Put(Fields.Bytes, 0x8c, values[8]); Put(Fields.Bytes, 0x94, values[9]); Put(Fields.Bytes, 0xd8, values[10]);
            // 사각 위상은 fixture 생성기의 명시 입력이며 출력 보간을 대체하지 않는다.
            for (int index = 0; index < 7; index++) Put(Fields.Bytes, 0x9c + 4 * index, BitConverter.SingleToUInt32Bits(.25f * (index + 1)));
            Put(Fields.Bytes, 0xbc, BitConverter.SingleToUInt32Bits(Types[100].FootX - 1)); Put(Fields.Bytes, 0xb8, BitConverter.SingleToUInt32Bits(Types[100].FootY - 1));
            double previous = InputTime(values, 24);
            PutDouble(Fields.Bytes, 0xc0, previous); PutDouble(Fields.Bytes, 0xc8, 3.25); PutDouble(Fields.Bytes, 0xd0, InputTime(values, 26));
        }

        /// <summary>double 시각을 중간 float 변환 없이 쓴다.</summary>
        private static void PutDouble(byte[] bytes, int offset, double value) => BinaryPrimitives.WriteUInt64LittleEndian(bytes.AsSpan(offset, 8), BitConverter.DoubleToUInt64Bits(value));

        /// <summary>2바이트 폭의 WORD 쓰기다.</summary>
        private static void Put(Span<byte> bytes, int offset, uint value, int width)
        {
            // 2바이트만 쓸 때는 하위 WORD만 둔다.
            if (width == 2) { BinaryPrimitives.WriteUInt16LittleEndian(bytes[offset..], unchecked((ushort)value)); return; }
            BinaryPrimitives.WriteUInt32LittleEndian(bytes[offset..], value);
        }

        /// <summary>실제 분기/산술 대신 외부 효과의 입력/출력과 현재 상태 변경만 제공한다.</summary>
        public CursorManaHooks Hooks() => new()
        {
            Create = (type, flags) => { int sid = 50 + Created++; Event("C", type, flags, unchecked((uint)sid)); return sid; },
            SetWord = (sid, value) => Put(Raw(sid), 12, value, 2),
            ThemeFrame = RawCursorMana.CursorManaThemeFrame,
            Detach = (sid, flags) => { Event("D", unchecked((uint)sid), flags); Raw(sid)[11] |= 4; Mutate("D"); },
            Unpop = (sid, flags) => { Event("U", unchecked((uint)sid), flags); Raw(sid)[11] &= unchecked((byte)~4); Mutate("U"); },
            Destroy = (sid, flags) => { Event("X", unchecked((uint)sid), flags); Raw(sid)[11] |= 2; Mutate("X"); },
            Position = (sid, x, y, flags) => { Event("V", unchecked((uint)sid), BitConverter.SingleToUInt32Bits(x), BitConverter.SingleToUInt32Bits(y), flags); Put(Raw(sid), 14, BitConverter.SingleToUInt32Bits(x)); Put(Raw(sid), 18, BitConverter.SingleToUInt32Bits(y)); Raw(sid)[11] &= unchecked((byte)~4); Mutate("V"); },
            Center = sid => { Event("O", unchecked((uint)sid)); Mutate("O"); return (BitConverter.UInt32BitsToSingle(Input[32]), BitConverter.UInt32BitsToSingle(Input[33])); },
        };

        /// <summary>실제 Attach의 Form/부모 쓰기와 외부 현재 시각 변경을 제공한다.</summary>
        public void Attach(CursorManaFields actual, int parent, int form, uint flags)
        {
            // 같은 필드 저장소에만 붙인다.
            Assert.Same(Fields, actual);
            Event("A", 50, unchecked((uint)parent), unchecked((uint)form), flags);
            Put(Fields.Bytes, 4, form != 0 ? unchecked((uint)form) : 90u); Put(Fields.Bytes, 8, unchecked((uint)parent));
            Mutate("A");
        }

        /// <summary>한 실제 함수 호출 뒤224바이트 전부를 보존한다.</summary>
        public void Snapshot() => Steps += (Steps.Length == 0 ? "" : "|") + Convert.ToHexString(Fields.Bytes).ToLowerInvariant();

        /// <summary>같은 실제 몸체에 저장 입력의 단일/연속 호출을 재생한다.</summary>
        public void Run(RawCursorMana logic)
        {
            // 한 프레임 뒤 전체 필드를 보존한다.
            void Frame() { logic.Frame(Fields, () => { Event("K", 0); logic.Destroy(Fields, 1); }); Snapshot(); }
            if (Input[0] == 0 || Input[0] == 5)
            {
                logic.Construct(Fields, 150, 0, Attach); Snapshot();
                if (Input[0] == 5)
                {
                    // 생성 결과를 그대로 이어 실제 여러 프레임과 종료/소멸을 실행한다.
                    for (uint index = 0; index < Input[21]; index++) { Clock.Now += .125; Frame(); }
                    logic.Notify(Fields, 3, 0, 0); Snapshot(); logic.Destroy(Fields, 1); Snapshot();
                }
            }
            else if (Input[0] == 1) Frame();
            else if (Input[0] == 2) { logic.Notify(Fields, Input[11], Input[12], 0x87654321u); Snapshot(); }
            else if (Input[0] == 3) { logic.Destroy(Fields, 1); Snapshot(); }
            else if (Input[0] == 4) { Event("N", 0xe0); if (Input[20] != 0) { logic.Construct(Fields, 150, 0, Attach); Returned = 1; } Snapshot(); }
        }

        /// <summary>현재 raw31슬롯을 원문과 같은 순서로 읽는다.</summary>
        public string RawSnapshot()
        {
            // 50~79와 150만 포함한다.
            string result = string.Empty;
            // SID 50~79와 150의 슬롯 바이트를 16진 문자열로 이어 붙인다.
            for (int sid = 50; sid <= 150; sid++) if (sid < 80 || sid == 150) result += Convert.ToHexString(Pool.Slot(sid)).ToLowerInvariant();
            return result;
        }

        /// <summary>현재 커서 토큰·double 시각·new 반환 식별값이다.</summary>
        public string GlobalsText()
        {
            // 시각64비트를 두 DWORD로 나눈다.
            ulong bits = BitConverter.DoubleToUInt64Bits(Clock.Now);
            return string.Join(',', Cursor.CursorGump.ToString(CultureInfo.InvariantCulture), unchecked((uint)bits).ToString(CultureInfo.InvariantCulture), unchecked((uint)(bits >> 32)).ToString(CultureInfo.InvariantCulture), Returned.ToString(CultureInfo.InvariantCulture));
        }
    }

    /// <summary>기본53비트와64비트 원문이 모두 같았던642입력의 전체 상태와 효과를 대조한다.</summary>
    [Fact]
    public void NativeCursorManaMatchesOriginalStatesAndEffects()
    {
        string[][] rows = X86Fixture.Read("cursor-mana");
        Assert.Equal(642, rows.Length);
        var scene = new Scene();
        X86Fixture.CheckRows(rows, row =>
        {
            Assert.Equal(11, row.Length);
            uint[] input = Numbers(row[0]);
            Assert.Equal(36, input.Length);
            scene.Prepare(input);
            var logic = new RawCursorMana(scene.Pool, scene.Types, scene.Clock, scene.Globals, scene.Cursor, scene.Hooks());
            scene.Run(logic);
            string trace = scene.Trace.Length == 0 ? "-" : scene.Trace;
            string fields = Convert.ToHexString(scene.Fields.Bytes).ToLowerInvariant();
            string globals = scene.GlobalsText();
            string raw = scene.RawSnapshot();
            bool same = trace == row[1] && fields == row[2] && globals == row[3] && raw == row[4] && scene.Steps == row[5];
            bool consistent = row[1] == row[6] && row[2] == row[7] && row[3] == row[8] && row[4] == row[9] && row[5] == row[10];
            return same && consistent;
        });
    }

    /// <summary>미복원 경계를 생략하지 않으며 잘못된 판본/타입과 목록/테마 범위를 거부한다.</summary>
    [Fact]
    public void CursorManaContractsAndCurrentFieldBounds()
    {
        var scene = new Scene();
        scene.Prepare(Numbers(X86Fixture.Read("cursor-mana")[0][0]));
        var logic = new RawCursorMana(scene.Pool, scene.Types, scene.Clock, scene.Globals, scene.Cursor, scene.Hooks());
        Assert.Same(scene.Pool, logic.Pool);
        Assert.Equal(50u, logic.ProcessType);
        Assert.Throws<ArgumentOutOfRangeException>(() => RawCursorMana.CursorManaThemeFrame(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => RawCursorMana.CursorManaThemeFrame(11));
        var cd = new RawSidPool(24000, false, null, OriginalEdition.Cd1072);
        Assert.Throws<ArgumentException>(() => new RawCursorMana(cd, scene.Types, scene.Clock, scene.Globals, scene.Cursor, scene.Hooks()));
        Assert.Throws<ArgumentException>(() => new RawCursorMana(scene.Pool, scene.Types.Take(187).ToArray(), scene.Clock, scene.Globals, scene.Cursor, scene.Hooks()));
        var missing = new RawCursorMana(scene.Pool, scene.Types, scene.Clock, scene.Globals, scene.Cursor, new CursorManaHooks());
        Assert.Throws<InvalidOperationException>(() => missing.Construct(scene.Fields, 150, 0, scene.Attach));
        PutU32(scene.Fields.Bytes, 8, 150); PutU32(scene.Fields.Bytes, 0x98, 0); PutU32(scene.Fields.Bytes, 0xd8, 1); PutU32(scene.Fields.Bytes, 0x94, 0); PutU32(scene.Fields.Bytes, 0x84, 31);
        Assert.Throws<ArgumentOutOfRangeException>(() => logic.Destroy(scene.Fields, 1));
    }

    /// <summary>DWORD 칸을 쓴다.</summary>
    private static void PutU32(byte[] bytes, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(offset, 4), value);
}
