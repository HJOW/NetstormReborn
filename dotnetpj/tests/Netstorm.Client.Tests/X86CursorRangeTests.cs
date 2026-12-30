using System.Buffers.Binary;
using System.Globalization;
using System.Runtime.InteropServices;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

// 실제 사정거리의 필드512바이트·raw102슬롯·전역·모든 효과와 연속 호출을 대조한다.
namespace Netstorm.Client.Tests;

// 두 실제 원문 중 기본53비트 전체 바이트·전역·효과를 대조한다.
public sealed class X86CursorRangeTests
{
    /// <summary>원문 DWORD를 입력 순서대로 읽는다. 기대값은 재계산하지 않는다.</summary>
    private static uint[] Numbers(string text) => text.Split(',').Select(X86Fixture.UInt).ToArray();

    /// <summary>몸체가 사용하는 것과 같은 현재 Pool/TYPE/총 자료다. 외부 효과만 독립 입력으로 공급한다.</summary>
    private sealed class Scene
    {
        /// <summary>실제 단일 레이아웃이다.</summary>
        public readonly RawSidPool Pool = new(24000, false);

        /// <summary>현재 실제 총 검색 공간이다.</summary>
        public readonly RawSquidHash Hash = new();

        /// <summary>현재 부모 TYPE/그룹/핫스팟이다.</summary>
        public readonly OriginalTypeRecord[] Types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();

        /// <summary>현재 사거리/테마/방향 프레임이다.</summary>
        public readonly GunTargetType[] GunTypes = Enumerable.Range(0, 188).Select(_ => new GunTargetType()).ToArray();

        /// <summary>실제 총 모듈의 타입 번호 계약이다.</summary>
        public readonly SquidDisplayShape[] Shapes = Enumerable.Range(0, 188).Select(_ => new SquidDisplayShape()).ToArray();

        /// <summary>픽셀/Wind/맵은 같은 현재 저장소다.</summary>
        public readonly GunTargetState Target = new();

        /// <summary>생성 시 마나 전역과 연결해 같은 주소를 읽는다.</summary>
        public readonly CursorManaGlobals Coordinates = new();

        /// <summary>마나와 총의 같은 좌표/픽셀/Wind 전역이다.</summary>
        public readonly CursorRangeGlobals Globals;

        /// <summary>Host와 같은 double 시각의 독립 입력이다.</summary>
        public readonly SquidProcessState Clock = new();

        /// <summary>같은 현재 커서 토큰을 빌린다.</summary>
        public readonly CursorDropState Cursor = new();

        /// <summary>실제 단일 필드 저장소다.</summary>
        public readonly CursorRangeFields Fields = new();

        /// <summary>저장 입력58열이다.</summary>
        public uint[] Input = [];

        /// <summary>모든 호출 순서와 단계 결과다.</summary>
        public string Trace = string.Empty, Steps = string.Empty;

        /// <summary>외부 할당/콜백 입력의 현재 상태다.</summary>
        public int Created, Returned;

        /// <summary>원본 실행기에 공급했던 명시 외부 효과 입력만 상태를 바꾼다.</summary>
        public bool Mutated, Killed;

        /// <summary>방향/발자국을 검사 전용 식으로 대신하지 않는 실제 모듈이다.</summary>
        public readonly RawGunTarget Gun;

        /// <summary>fixture에서 쓰는 모든 슬롯을 실제 Pool에서 확보한다.</summary>
        public Scene()
        {
            // 부모·표시 객체의 모든 후보가 같은 실제 풀을 사용한다.
            for (int sid = 5; sid <= 300; sid++) Assert.Equal(sid, Pool.Allocate(SidAllocation.Client));
            Globals = new() { Coordinates = Coordinates, Targeting = Target };
            Gun = new RawGunTarget(Pool, Hash, Types, GunTypes, Shapes, Target);
        }

        /// <summary>free/dead 입력도 준비하는 검사 전용 실제 뷰다.</summary>
        public Span<byte> Raw(int sid) => MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(Pool.Slot(sid)), Pool.SlotStride);

        /// <summary>DWORD 입력을 원문 순서대로 읽으며 기대값은 계산하지 않는다.</summary>
        private static void Put(Span<byte> bytes, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.Slice(offset, 4), value);

        /// <summary>WORD 입력을 원문 순서대로 쓴다.</summary>
        private static void PutWord(Span<byte> bytes, int offset, uint value) => BinaryPrimitives.WriteUInt16LittleEndian(bytes.Slice(offset, 2), unchecked((ushort)value));

        /// <summary>double 시각의 전체64비트를 쓴다.</summary>
        private static void PutDouble(byte[] bytes, int offset, double value) => BinaryPrimitives.WriteUInt64LittleEndian(bytes.AsSpan(offset, 8), BitConverter.DoubleToUInt64Bits(value));

        /// <summary>모든 DWORD/float 인수와 호출 순서를 원문 형식으로 기록한다.</summary>
        public void Event(string kind, params uint[] values) => Trace += (Trace.Length == 0 ? "" : ";") + kind + (values.Length == 0 ? "" : ":" + string.Join(':', values.Select(value => value.ToString(CultureInfo.InvariantCulture))));

        /// <summary>원본 실행기에 공급했던 명시 외부 효과 입력만 상태를 바꾼다.</summary>
        public void Mutate(string kind)
        {
            // 한 번만 바꾸며 모드와 종류가 맞을 때만 적용한다.
            if (Mutated) return;
            uint mode = Input[19];
            if (!((mode == 1 && kind == "D") || (mode == 2 && kind == "V") || (mode == 3 && kind == "X") || (mode == 4 && kind == "D") || (mode == 5 && kind == "O") || (mode == 6 && kind == "A"))) return;
            Mutated = true;
            if (mode >= 1 && mode <= 5) { Put(Fields.Bytes, 0x1a4, 1); Put(Fields.Bytes, 0x1a8, 1); }
            if (mode == 4) Put(Fields.Bytes, 0x1e8, 0);
            Clock.Now += mode == 1 ? .125 : mode == 2 ? .25 : mode == 5 ? .5 : mode == 6 ? 1.25 : 0;
        }

        /// <summary>명시 입력의 두 DWORD를 double로 읽는다.</summary>
        private static double InputTime(uint[] input, int offset) => BitConverter.UInt64BitsToDouble(((ulong)input[offset + 1] << 32) | input[offset]);

        /// <summary>이전 행의 결과를 넘기지 않고 입력 바이트만 준비한다.</summary>
        public void Prepare(uint[] values)
        {
            Assert.Equal(58, values.Length);
            Input = values; Trace = Steps = string.Empty; Created = Returned = 0; Mutated = Killed = false;
            Fields.Bytes.AsSpan().Fill(0xa5);
            Cursor.CursorGump = values[16];
            Coordinates.MapLimit = () => unchecked((int)values[18]);
            Coordinates.InvalidPoint = BitConverter.UInt32BitsToSingle(values[35]);
            Target.ScaleX = BitConverter.UInt32BitsToSingle(values[47]);
            Target.ScaleY = BitConverter.UInt32BitsToSingle(values[48]);
            Target.WindHalfAngle = BitConverter.UInt32BitsToSingle(values[53]);
            Clock.Now = InputTime(values, 22);
            // TYPE/총 값은 입력이며 getter/판정은 실제 모듈이 실행한다.
            foreach (uint number in new uint[] { 100, 101, 128, 140 })
            {
                Types[number].Group = unchecked((int)values[1]);
                Types[number].Theme = unchecked((int)values[2]);
                Types[number].Flags2 = values[3];
                Types[number].FootX = unchecked((int)values[51]);
                Types[number].FootY = unchecked((int)values[52]);
                Types[number].HotspotX = unchecked((int)values[45]);
                Types[number].HotspotY = unchecked((int)values[46]);
                GunTypes[number].Range = number == values[54] ? BitConverter.UInt32BitsToSingle(values[57]) : BitConverter.UInt32BitsToSingle(values[5]);
                GunTypes[number].Theme = Types[number].Theme;
                GunTypes[number].DirectionFrames = [0, 1, 2, 3];
            }
            // 원문의 raw102개 전체 표식을 유지하며 TYPE/상태/좌표의 입력만 바꾼다.
            for (int sid = 50; sid <= 251; sid++)
            {
                if (sid >= 150 && sid < 250) continue;
                Span<byte> bytes = Raw(sid);
                bytes.Fill(0xa5); Put(bytes, 0, 1);
                bytes[10] = (byte)(sid == 250 ? values[4] : sid == 251 ? 6u : 104u);
                bytes[11] = sid >= 250 ? (byte)0 : (byte)values[13];
                bytes[34] = 1; bytes[40] = (byte)(sid == 250 ? values[17] : 0);
                PutWord(bytes, 6, sid == 250 ? (uint)300 : 0u);
                Put(bytes, 14, sid >= 250 ? values[28] : values[30]);
                Put(bytes, 18, sid >= 250 ? values[29] : values[31]);
                Put(bytes, 36, 2);
            }
            PutWord(Raw(251).Slice(18, 2), 0, values[54]);
            Put(Fields.Bytes, 0, 0x50c498u); Put(Fields.Bytes, 4, 300); Put(Fields.Bytes, 8, 250);
            Put(Fields.Bytes, 12, values[36]); Put(Fields.Bytes, 16, values[1] == 6 ? 1u : 0u);
            // SID0의 첫 칸/전체 칸 입력도 원문과 같은100칸 배열에 준비한다.
            for (int index = 0; index < 100; index++) Put(Fields.Bytes, 20 + 4 * index, (values[14] == 2 || (values[14] == 1 && index == 0)) ? 0u : unchecked((uint)(50 + index)));
            (int Offset, uint Value)[] initial = [(0x1a4, values[37]), (0x1a8, values[8]), (0x1ac, values[37]), (0x1b0, values[34]), (0x1b4, values[7]), (0x1b8, values[9]), (0x1bc, BitConverter.SingleToUInt32Bits(5f)), (0x1c0, values[39]), (0x1c4, values[40]), (0x1c8, values[41]), (0x1cc, values[42]), (0x1e8, values[10]), (0x1ec, values[38])];
            // 입력 필드만 바꾸며 다른 padding은 표식 그대로 둔다.
            foreach ((int offset, uint value) in initial) Put(Fields.Bytes, offset, value);
            PutDouble(Fields.Bytes, 0x1d0, InputTime(values, 24));
            PutDouble(Fields.Bytes, 0x1d8, InputTime(values, 55));
            PutDouble(Fields.Bytes, 0x1e0, InputTime(values, 26));
            // 네 방향의 허용은 frame 단독 실행의 명시 입력이다. 생성자는 실제 판정을 실행한다.
            for (int side = 0; side < 4; side++) Put(Fields.Bytes, 0x1f0 + 4 * side, ((values[15] & (1u << side)) != 0) ? 1u : 0u);
        }

        /// <summary>계산 대신 실제 경계 인수/효과와 TYPE 자료만 공급한다.</summary>
        public CursorRangeHooks Hooks()
        {
            // float 값의 비트를 DWORD로 바꾼다.
            static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);
            return new()
            {
                World = new()
                {
                    Create = (type, flags) => { int sid = 50 + Created++; Event("C", type, flags, unchecked((uint)sid)); return sid; },
                    Detach = (sid, flags) => { Event("D", unchecked((uint)sid), flags); Raw(sid)[11] |= 4; Mutate("D"); },
                    Unpop = (sid, flags) => { Event("U", unchecked((uint)sid), flags); Raw(sid)[11] &= unchecked((byte)~4); Mutate("U"); },
                    Destroy = (sid, flags) => { Event("X", unchecked((uint)sid), flags); Raw(sid)[11] |= 2; Mutate("X"); },
                    Position = (sid, x, y, flags) => { Event("V", unchecked((uint)sid), Bits(x), Bits(y), flags); Put(Raw(sid), 14, Bits(x)); Put(Raw(sid), 18, Bits(y)); Raw(sid)[11] &= unchecked((byte)~4); Mutate("V"); },
                    Center = sid => { Event("O", unchecked((uint)sid)); Mutate("O"); return (BitConverter.UInt32BitsToSingle(Input[32]), BitConverter.UInt32BitsToSingle(Input[33])); },
                },
                Range = type => GunTypes[(int)type].Range,
                FirstContent = sid => { Event("T", unchecked((uint)sid), 1, 0, 0); return 251; },
                Mode = sid => { Event("M", unchecked((uint)sid)); return Input[6]; },
                Footprint = sid => { Event("P", unchecked((uint)sid)); return Gun.Footprint(sid, false); },
                CannonDirection = (query, direction) =>
                {
                    Event("B", Bits(query.X), Bits(query.Y), Bits(query.CenterX), Bits(query.CenterY), query.Type, unchecked((uint)query.Direction), query.Owner, unchecked((uint)query.Frame), unchecked((uint)direction));
                    return Gun.CannonDirection(query, direction);
                },
                DirectionFrame = (sid, direction) => { Event("F", unchecked((uint)sid), unchecked((uint)direction)); return Gun.DirectionFrame(Raw(sid)[10], direction); },
                FiringOffset = (type, frame) => { Event("H", type, 0, unchecked((uint)frame)); return (unchecked((short)Input[49]), unchecked((short)Input[50])); },
                FrameRun = (type, variant) =>
                {
                    if (type != 104 || variant >= 2) throw new ArgumentOutOfRangeException(nameof(type), "사정거리 Run 범위 오류");
                    return new RiftTypeFrames.LetterRun(unchecked((int)Input[43]) + unchecked((int)variant) * 10, unchecked((int)Input[44]) + unchecked((int)variant));
                },
                Diagnostic = (color, text) => { if (text != "Dead circle range!") throw new InvalidOperationException("사정거리 진단 문구 오류"); Event("Q", color); },
            };
        }

        /// <summary>실제 Host 부착의 필드 쓰기와 명시 현재 시각 변경을 공급한다.</summary>
        public void Attach(CursorRangeFields actual, int parent, int form, uint flags)
        {
            // 같은 필드 저장소에만 붙인다.
            Assert.Same(Fields, actual);
            Event("A", 51, unchecked((uint)parent), unchecked((uint)form), flags);
            Put(Fields.Bytes, 4, form != 0 ? unchecked((uint)form) : 300u);
            Put(Fields.Bytes, 8, unchecked((uint)parent));
            Mutate("A");
        }

        /// <summary>한 실제 호출 뒤 필드512바이트를 모두 기록한다.</summary>
        public void Snapshot() => Steps += (Steps.Length == 0 ? "" : "|") + Convert.ToHexString(Fields.Bytes).ToLowerInvariant();

        /// <summary>원문과 같은 단일/연속 호출을 실행한다.</summary>
        public void Run(RawCursorRange logic)
        {
            // 한 프레임 뒤 전체 필드를 보존한다.
            void Frame() { logic.Frame(Fields, () => { Event("K", 0); Killed = true; logic.Destroy(Fields, 1); }); Snapshot(); }
            if (Input[0] == 0 || Input[0] == 5)
            {
                logic.Construct(Fields, 250, 0, Attach); Snapshot();
                if (Input[0] == 5)
                {
                    // 생성 필드를 그대로 이어 정상 프레임을 실행한다.
                    for (uint index = 0; index < Input[21]; index++) { Clock.Now += .125; Frame(); }
                    logic.Notify(Fields, 3, 0, 0); Snapshot();
                    // 실제 종료의 즉시/사거리 축소/다음 프레임 자기 삭제를 이어 관찰한다.
                    for (uint index = 0; index < 3 && !Killed; index++) { Clock.Now += .25; Frame(); }
                    if (!Killed) { logic.Destroy(Fields, 1); Snapshot(); }
                }
            }
            else if (Input[0] == 1) Frame();
            else if (Input[0] == 2) { logic.Notify(Fields, Input[11], Input[12], 0x87654321u); Snapshot(); }
            else if (Input[0] == 3) { logic.Destroy(Fields, 1); Snapshot(); }
            else if (Input[0] == 4) { Event("N", 0x200); if (Input[20] != 0) { logic.Construct(Fields, 250, 0, Attach); Returned = 1; } Snapshot(); }
        }

        /// <summary>가상 표 토큰을 포함한 전체102개 raw 슬롯의 결과다.</summary>
        public string RawSnapshot()
        {
            // 50~149와 250~251만 포함한다.
            string result = string.Empty;
            // SID 50~149와 250~251의 슬롯 바이트를 16진 문자열로 이어 붙인다.
            for (int sid = 50; sid <= 251; sid++) if (sid < 150 || sid >= 250) result += Convert.ToHexString(Pool.Slot(sid)).ToLowerInvariant();
            return result;
        }

        /// <summary>현재 커서 토큰·double 시각·할당 반환값이다.</summary>
        public string GlobalsText()
        {
            // 시각64비트를 두 DWORD로 나눈다.
            ulong bits = BitConverter.DoubleToUInt64Bits(Clock.Now);
            return string.Join(',', Cursor.CursorGump.ToString(CultureInfo.InvariantCulture), unchecked((uint)bits).ToString(CultureInfo.InvariantCulture), unchecked((uint)(bits >> 32)).ToString(CultureInfo.InvariantCulture), Returned.ToString(CultureInfo.InvariantCulture));
        }
    }

    /// <summary>두 실제 원문 중 기본53비트 전체 바이트·전역·효과를 대조한다.</summary>
    [Fact]
    public void NativeCursorRangeMatchesOriginalStatesAndEffects()
    {
        string[][] rows = X86Fixture.Read("cursor-range");
        Assert.Equal(593, rows.Length);
        var scene = new Scene();
        X86Fixture.CheckRows(rows, row =>
        {
            Assert.Equal(11, row.Length);
            uint[] input = Numbers(row[0]);
            Assert.Equal(58, input.Length);
            scene.Prepare(input);
            var logic = new RawCursorRange(scene.Pool, scene.Types, scene.Clock, scene.Globals, scene.Cursor, scene.Hooks());
            scene.Run(logic);
            string trace = scene.Trace.Length == 0 ? "-" : scene.Trace;
            string fields = Convert.ToHexString(scene.Fields.Bytes).ToLowerInvariant();
            string globals = scene.GlobalsText();
            string raw = scene.RawSnapshot();
            return trace == row[1] && fields == row[2] && globals == row[3] && raw == row[4] && scene.Steps == row[5] && row[6] == "-";
        });
    }

    /// <summary>실제 공유 전역과 잘못된 판본/타입/목록/효과 계약을 확인한다.</summary>
    [Fact]
    public void CursorRangeContractsAndSharedState()
    {
        var scene = new Scene();
        scene.Prepare(Numbers(X86Fixture.Read("cursor-range")[0][0]));
        var logic = new RawCursorRange(scene.Pool, scene.Types, scene.Clock, scene.Globals, scene.Cursor, scene.Hooks());
        Assert.Same(scene.Pool, logic.Pool);
        Assert.Equal(51u, logic.ProcessType);
        Assert.Same(scene.Coordinates, logic.Globals.Coordinates);
        Assert.Same(scene.Target, logic.Globals.Targeting);
        var cd = new RawSidPool(24000, false, null, OriginalEdition.Cd1072);
        Assert.Throws<ArgumentException>(() => new RawCursorRange(cd, scene.Types, scene.Clock, scene.Globals, scene.Cursor, scene.Hooks()));
        Assert.Throws<ArgumentException>(() => new RawCursorRange(scene.Pool, scene.Types.Take(187).ToArray(), scene.Clock, scene.Globals, scene.Cursor, scene.Hooks()));
        var missing = new RawCursorRange(scene.Pool, scene.Types, scene.Clock, scene.Globals, scene.Cursor, new CursorRangeHooks());
        Assert.Throws<InvalidOperationException>(() => missing.Construct(scene.Fields, 250, 0, scene.Attach));
        PutU32(scene.Fields.Bytes, 20, 24000);
        Assert.Throws<ArgumentOutOfRangeException>(() => logic.Destroy(scene.Fields, 1));
    }

    /// <summary>DWORD 칸을 쓴다.</summary>
    private static void PutU32(byte[] bytes, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(offset, 4), value);
}
