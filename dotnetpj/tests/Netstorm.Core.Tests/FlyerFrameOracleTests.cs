using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 기존 독립 원문 fixture의744입력을 전체 이미지·전역·호출 순서로 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>cpppj/tests/FlyerFrameTests.cpp와 같은 입력·경계 변이만 공급한다.</summary>
public sealed class FlyerFrameOracleTests
{
    /// <summary>원문 숫자는 부호를 바꾸지 않고 DWORD로 읽는다.</summary>
    private static uint N(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>원문 WORD/DWORD 입력 폭만 기록한다.</summary>
    private static void Put(Span<byte> raw, int at, uint value, int width = 4) { if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(raw[at..], (ushort)value); else BinaryPrimitives.WriteUInt32LittleEndian(raw[at..], value); }
    /// <summary>원문 float 입력의 IEEE 비트만 기록한다.</summary>
    private static void Float(Span<byte> raw, int at, float value) => BinaryPrimitives.WriteSingleLittleEndian(raw[at..], value);
    /// <summary>검사하는 일곱 실제 객체의 순서다.</summary>
    private static readonly ushort[] Ids = [50, 51, 60, 61, 62, 63, 70];
    /// <summary>출력하는 다섯 같은 TYPE 소리 장부의 순서다.</summary>
    private static readonly int[] Kinds = [72, 73, 80, 138, 144];
    /// <summary>Native와 같은 최초350BYTE·필드·전역과 명시 외부 결과의 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>관찰 대상까지 실제 확보한 같은 PATCH 풀이다.</summary>
        public RawSidPool Pool { get; } = new(24000);
        /// <summary>원문과 같은 현재112BYTE다.</summary>
        public FlyerProcessFields Fields { get; } = new(0xa5);
        /// <summary>착륙 경계가 빌리는 실제48BYTE다.</summary>
        public SunAviaryProcessFields Sun { get; } = new(0x5a);
        /// <summary>원문 TYPE 발자국의 입력이다.</summary>
        public OriginalTypeRecord[] Types { get; } = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>원문 사거리·소리의 입력이다.</summary>
        public FlyerFrameType[] Details { get; } = new FlyerFrameType[188];
        /// <summary>현재 공유 소리 장부다.</summary>
        public uint[] Stamps { get; } = new uint[188];
        /// <summary>각 경계 뒤 다시 읽는 현재 서버다.</summary>
        public bool Server = true;
        /// <summary>각 경계 뒤 다시 읽는 현재 삭제 권한이다.</summary>
        public bool Boss = true;
        /// <summary>각 경계 뒤 다시 읽는 현재 시각이다.</summary>
        public double Now = 100;
        /// <summary>Native의 명시 경계 변이 번호다.</summary>
        private uint _mutation;
        /// <summary>외부 자격 함수의 명시 반환이다.</summary>
        private int _may = 1;
        /// <summary>외부 가까운 수 함수의 명시 반환이다.</summary>
        private int _closer;
        /// <summary>실제 발생한 외부 호출 순서다.</summary>
        private readonly List<string> _trace = [];
        /// <summary>출력까지 같은 실제 본체를 사용한다.</summary>
        public RawFlyerFrame Body { get; }
        /// <summary>기대값을 계산하지 않고 원문 검사와 같은 raw 입력만 준비한다.</summary>
        public Scene(char kind, string[] input)
        {
            // 일곱 관찰 슬롯까지 같은 일반Client 확보를 수행한다.
            while (Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client) is var sid && sid != 70) if (sid == 0 || sid > 70) throw new InvalidOperationException("비행 검사 SID 준비 오류");
            // 원문 전체 기록의 입력을 같은 순서로 구성한다.
            foreach (ushort value in Ids)
            {
                Span<byte> raw = Pool.AllocatedBytes(value); raw.Fill(0xa5); Put(raw, 0, 0x50a388); Put(raw, 4, 0, 2); Put(raw, 6, 0, 2); Put(raw, 8, 0, 2);
                raw[10] = (byte)(value < 60 ? 144 : value == 61 ? 72 : 80); raw[11] = (byte)(value == 62 ? 1 : value == 63 ? 2 : 0); Put(raw, 12, value == 61 ? 50u : 17u, 2);
                Float(raw, 14, value < 60 ? 50.25f : 60.25f); Float(raw, 18, value < 60 ? 50.5f : 60.5f); raw[34] = 1; raw[40] = 0; Put(raw, 36, 0); Put(raw, 42, 50); Put(raw, 46, 50);
            }
            Put(Pool.AllocatedBytes(50), 6, 70, 2); Put(Pool.AllocatedBytes(51), 6, 70, 2); Pool.AllocatedBytes(70)[10] = 31; Pool.AllocatedBytes(70)[11] = 8; Put(Pool.AllocatedBytes(51), 36, 3);
            // 다섯 TYPE의 불변 입력이며 결과에서 역산하지 않는다.
            foreach (int type in Kinds) { Types[type].FootX = 2; Types[type].FootY = 2; Details[type] = new(100, (uint)(400 + type)); }
            Put(Fields.Bytes, 0, 0x509f60); Fields.Bytes[8] = 0x10; Put(Fields.Bytes, 10, 61, 2); Put(Fields.Bytes, 12, 0, 2); Float(Fields.Bytes, 16, .75f); Float(Fields.Bytes, 20, .5f);
            Time(32, 99.75); Time(40, 0); Put(Fields.Bytes, 48, 0x509f40); Put(Fields.Bytes, 52, 70); Put(Fields.Bytes, 56, 50); Time(64, 0); Time(72, 101); Put(Fields.Bytes, 80, 0); Put(Fields.Bytes, 84, 1); Put(Fields.Bytes, 88, 0); Time(96, 101); Time(104, 160); Put(Sun.Bytes, 24, 8);
            if (kind == 'I') { Array.Fill(Fields.Bytes, (byte)N(input[2])); Now = new double[] { 0, 100.25, -5.25 }[N(input[1])]; }
            else if (kind == 'A') { Put(Pool.AllocatedBytes(50), 36, N(input[0])); Time(96, new double[] { 99, 100, 101 }[N(input[1])]); Put(Fields.Bytes, 12, N(input[2]), 2); Put(Fields.Bytes, 80, N(input[3])); Stamps[144] = N(input[4]); _mutation = N(input[5]); }
            else if (kind is 'C' or 'N' or 'D')
            {
                Server = N(input[0]) != 0; Boss = N(input[1]) != 0; Put(Fields.Bytes, 12, N(input[2]), 2); Put(Fields.Bytes, 10, N(input[3]), 2); Pool.RawSlot(50)[10] = (byte)N(input[4]); Pool.RawSlot(61)[11] = (byte)N(input[5]); _mutation = N(input[8]);
            }
            else
            {
                Server = N(input[1]) != 0; Boss = N(input[2]) != 0; Pool.RawSlot(50)[11] = (byte)N(input[3]); Pool.RawSlot(50)[40] = (byte)N(input[4]);
                Put(Fields.Bytes, 12, N(input[5]), 2); Put(Fields.Bytes, 84, N(input[8])); Put(Fields.Bytes, 80, N(input[9])); Put(Fields.Bytes, 88, N(input[10]));
                Time(32, 100 - new double[] { 0, .025, .25, 1, -.25 }[N(input[7])]); Time(40, new double[] { 0, 99, 101 }[N(input[11])]); Time(64, new double[] { 99, 100, 101 }[N(input[12])]); _may = unchecked((int)N(input[13])); _closer = unchecked((int)N(input[14])); Time(96, new double[] { 99, 101 }[N(input[15])]); _mutation = N(input[16]);
                var point = new (float X, float Y)[] { (60.25f, 60.5f), (50.25f, 51.5f), (50.5f, 51.5f), (50.75f, 51.5f), (300, 300) }[N(input[6])];
                // free/dead 입력도 이미 확보한 같은 물리의 바이트만 변경한다.
                foreach (int target in new[] { 60, 61, 62, 63 }) { Float(Pool.RawSlot(target), 14, point.X); Float(Pool.RawSlot(target), 18, point.Y); }
                if (N(input[10]) == 2) Put(Sun.Bytes, 24, 9); if (N(input[11]) == 1 || N(input[5]) == 61) Pool.RawSlot(50)[10] = 73;
                if (_mutation is >= 13 and <= 15) Time(104, 99 + _mutation - 13.0); if (_mutation == 16) Put(Pool.AllocatedBytes(61), 12, 51, 2);
                if (_mutation is >= 17 and <= 19) Pool.AllocatedBytes(70)[11] = (byte)(_mutation == 17 ? 12 : _mutation == 18 ? 10 : 9);
            }
            Body = new(Pool, Types, Details, Stamps, Globals(), Hooks());
        }
        /// <summary>원문 현재 전역 owner를 빌린다.</summary>
        public FlyerFrameGlobals Globals() => new() { Server = () => Server, Boss = () => Boss, Now = () => Now, Frame = () => 7, SunType = new() { Value = 73 }, WindType = new() { Value = 138 }, RainType = new() { Value = 144 }, SunAviaryProcess = new() { Value = 32 }, SoundProcess = new() { Value = 47 } };
        /// <summary>동일 이미지의 원문 double 입력만 기록한다.</summary>
        public void Time(int at, double value) => BinaryPrimitives.WriteDoubleLittleEndian(Fields.Bytes.AsSpan(at), value);
        /// <summary>제품 제어의 출력은 계산하지 않고 실제 호출만 기록한다.</summary>
        private void Event(string value) => _trace.Add(value);
        /// <summary>두 실제 갱신 위치에 공급하는 동일 재진입 입력이다.</summary>
        private void MutateRefresh() { if (_mutation == 4) { Put(Fields.Bytes, 12, 60, 2); Fields.Bytes[8] = 0; Now = 200; } }
        /// <summary>Native와 같은 외부 반환·효과 뒤 입력 변경만 공급한다.</summary>
        public FlyerFrameHooks Hooks() => new()
        {
            Assertion = line => Event($"Assert,{line}"), Robust = _ => { Event("Robust"); return true; },
            SidRobust = (sid, live) => { Event($"Sid,{sid},{(live ? 1 : 0)}"); return sid > 0 && sid < ushort.MaxValue; }, CheckForms = sid => { Event($"Check,{sid}"); return Body.CheckForms(sid); },
            RunCount = sid => { Event($"Count,{sid}"); return 16; }, Destroy = (sid, flags) => Event($"Destroy,{sid},{flags}"), Finish = _ => Event("Finish"),
            Launch = (sid, target, flags) => { Event($"Launch,{sid},{target},{flags}"); if (_mutation == 2) { Pool.AllocatedBytes(50)[10] = 138; Put(Pool.AllocatedBytes(50), 36, 9); Put(Fields.Bytes, 56, 51); Now = 200; } },
            Sound = (x, y, token) => { Event($"Sound,{BitConverter.SingleToUInt32Bits(x)},{BitConverter.SingleToUInt32Bits(y)},{token}"); if (_mutation == 11) { Put(Pool.AllocatedBytes(50), 36, 9); Put(Fields.Bytes, 56, 51); } },
            RemoveDepend = (form, target) => { Event($"Remove,{form},{target}"); if (_mutation == 3) { Put(Fields.Bytes, 12, 60, 2); Put(Fields.Bytes, 52, 71); Fields.Bytes[8] = 2; Now = 200; } }, AddDepend = (target, form) => Event($"Add,{target},{form}"),
            RefreshForm = _ => { Event("Refresh"); MutateRefresh(); }, RefreshSun = _ => { Event("RefreshSun"); MutateRefresh(); },
            RefreshTime = sid => { Event($"Time,{sid}"); if (_mutation == 12) { Float(Fields.Bytes, 20, 4); Put(Fields.Bytes, 12, 61, 2); Boss = false; } },
            Hit = (sid, target) => { Event($"Hit,{sid},{target}"); if (_mutation == 9) { Put(Fields.Bytes, 80, 7); Put(Pool.AllocatedBytes(50), 36, 6); Now = 200; } },
            Offset = (_, _) => { if (_mutation == 8) { Put(Fields.Bytes, 10, 0, 2); Put(Fields.Bytes, 12, 61, 2); } return (1, 0); }, Scatter = (sid, parent) => { Event($"Scatter,{sid},{parent}"); return (0, 0); },
            Unpop = (sid, flags) => { Event($"Unpop,{sid},{flags}"); if (_mutation == 1) { Float(Pool.AllocatedBytes(50), 14, 71.25f); Float(Pool.AllocatedBytes(50), 18, 72.5f); Put(Fields.Bytes, 56, 51); Now = 200; } },
            Pop = (sid, x, y, flags) => { Event($"Pop,{sid},{BitConverter.SingleToUInt32Bits(x)},{BitConverter.SingleToUInt32Bits(y)},{flags}"); Float(Pool.AllocatedBytes(sid), 14, x); Float(Pool.AllocatedBytes(sid), 18, y); },
            Repop = (sid, flags) => Event($"Repop,{sid},{flags}"), MovedCell = sid => Event($"Cell,{sid}"), HomeNotice = (sid, a, b) => Event($"Home,{sid},{a},{b}"),
            MayTarget = (sid, target) => { Event($"May,{sid},{target}"); if (_mutation == 5) { Put(Fields.Bytes, 12, 0, 2); Put(Fields.Bytes, 10, 0, 2); } return _may != 0; }, CloserCount = (target, sid) => { Event($"Closer,{target},{sid}"); return _closer; }, Capacity = sid => { Event($"Capacity,{sid}"); return 3; },
            FindTarget = _ => { Event("Find"); if (_mutation == 6) Put(Fields.Bytes, 12, 60, 2); if (_mutation == 7) Now = 200; }, RemoveSound = (sid, type) => Event($"RemoveSound,{sid},{type}"),
            SunProcess = (sid, type) => { Event($"Sun,{sid},{type}"); return Sun; }, ReturnDelay = _ => { Event("Delay"); return 10000000.0; }, Command = (sid, command) => { Event($"Command,{sid},{command}"); if (_mutation == 10) Put(Fields.Bytes, 12, 0, 2); },
        };
        /// <summary>실제 전체350BYTE를 같은 원문 순서로 읽는다.</summary>
        public byte[] Objects() => Ids.SelectMany(sid => Pool.Slot(sid).ToArray()).ToArray();
        /// <summary>현재 두 권한·시각·프레임의20BYTE를 읽는다.</summary>
        public byte[] GlobalImage() { byte[] raw = new byte[20]; Put(raw, 0, Server ? 1u : 0u); Put(raw, 4, Boss ? 1u : 0u); BinaryPrimitives.WriteDoubleLittleEndian(raw.AsSpan(8), Now); Put(raw, 16, 7); return raw; }
        /// <summary>공유 장부 다섯DWORD를 같은 순서로 읽는다.</summary>
        public byte[] StampImage()
        {
            byte[] raw = new byte[20];
            // 원문 다섯 TYPE의 공유 stamp를 지정 순서로 읽는다.
            for (int index = 0; index < Kinds.Length; index++) Put(raw, index * 4, Stamps[Kinds[index]]);
            return raw;
        }
        /// <summary>실제로 관측한 순서를 원문 빈 표현과 함께 출력한다.</summary>
        public string Trace => _trace.Count == 0 ? "-" : string.Join(';', _trace);
    }
    /// <summary>초기화·애니메이션·해제·통지·홈·제어744입력의 모든 바이트/순서를 대조한다.</summary>
    [Theory]
    [InlineData('I', 18)] [InlineData('A', 122)] [InlineData('C', 26)] [InlineData('N', 74)] [InlineData('D', 30)] [InlineData('F', 474)]
    public void NativeFlyerControlMatchesEveryByte(char kind, int expected)
    {
        int count = 0;
        // 기대값을 제품 출력으로 만들지 않고 기존 독립 원문 입력을 재생한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "flyer-frame-x86.tsv")).Skip(1))
        {
            string[] row = line.Split('\t'); Assert.Equal(9, row.Length); if (row[0] != kind.ToString()) continue; string[] input = row[1].Split(','); var scene = new Scene(kind, input); string result = "-";
            if (kind == 'I') scene.Body.Initialize(scene.Fields, N(input[0]) != 0); else if (kind == 'A') result = scene.Body.RainFrame(scene.Fields).ToString(CultureInfo.InvariantCulture); else if (kind == 'C') scene.Body.ClearTarget(scene.Fields); else if (kind == 'N') scene.Body.Notify(scene.Fields, N(input[6]), 777, N(input[7])); else if (kind == 'D') scene.Body.ParentDying(scene.Fields); else if (N(input[0]) != 0) scene.Body.Frame(scene.Fields); else scene.Body.BaseFrame(scene.Fields);
            Assert.True(Convert.FromHexString(row[2]).SequenceEqual(scene.Fields.Bytes), $"{kind}/{row[1]} fields; {scene.Trace}"); Assert.True(Convert.FromHexString(row[3]).SequenceEqual(scene.Objects()), $"{kind}/{row[1]} objects; {scene.Trace}"); Assert.Equal(Convert.FromHexString(row[4]), scene.GlobalImage()); Assert.Equal(Convert.FromHexString(row[5]), scene.StampImage()); Assert.Equal(Convert.FromHexString(row[6]), scene.Sun.Bytes); Assert.Equal(row[7], result); Assert.Equal(row[8], scene.Trace); count++;
        }
        Assert.Equal(expected, count);
    }
    /// <summary>미선택 하위는 요구하지 않고 선택된 누락의 앞선 효과/불변을 보존한다.</summary>
    [Fact]
    public void NativeFlyerMissingBoundariesKeepOriginalPrefix()
    {
        var scene = new Scene('A', "0,1,0,0,0,0".Split(',')); FlyerFrameHooks hooks = scene.Hooks(); hooks.RunCount = null; var missing = new RawFlyerFrame(scene.Pool, scene.Types, scene.Details, scene.Stamps, scene.Globals(), hooks); byte[] before = scene.Fields.Bytes.ToArray();
        Assert.Throws<InvalidOperationException>(() => missing.RainFrame(scene.Fields)); Assert.False(before.SequenceEqual(scene.Fields.Bytes)); Assert.Equal("-", scene.Trace); scene.Time(96, 101); Assert.Equal(0, missing.RainFrame(scene.Fields));
        hooks = scene.Hooks(); hooks.RemoveDepend = null; var depend = new RawFlyerFrame(scene.Pool, scene.Types, scene.Details, scene.Stamps, scene.Globals(), hooks); Put(scene.Fields.Bytes, 12, 60, 2); before = scene.Fields.Bytes.ToArray(); Assert.Throws<InvalidOperationException>(() => depend.ClearTarget(scene.Fields)); Assert.Equal(before, scene.Fields.Bytes);
    }
}
