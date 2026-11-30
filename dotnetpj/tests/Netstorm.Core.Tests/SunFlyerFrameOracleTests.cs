using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 독립 원문의 훨리기그410입력과 전체DWORD 폭탄정리30경계를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>cpppj/tests/SunFlyerFrameTests.cpp와 같은 입력/기존 공통몸체를 사용한다.</summary>
public sealed class SunFlyerFrameOracleTests
{
    /// <summary>원문WORD/DWORD 입력 폭만 기록한다.</summary>
    private static void Put(Span<byte> raw, int at, uint value, int width = 4) { if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(raw[at..], (ushort)value); else BinaryPrimitives.WriteUInt32LittleEndian(raw[at..], value); }
    /// <summary>원문float 입력 비트만 기록한다.</summary>
    private static void Float(Span<byte> raw, int at, float value) => BinaryPrimitives.WriteSingleLittleEndian(raw[at..], value);
    /// <summary>원문 관찰9객체의 출력순서다.</summary>
    private static readonly ushort[] Ids = [50, 51, 60, 61, 62, 63, 70, 80, 81];
    /// <summary>선언한 원문입력과 실제 기존 공통통지를 같은 저장소에 연결한다.</summary>
    private sealed class Scene
    {
        /// <summary>모든 관찰번호까지 실제 확보한 풀이다.</summary>
        public RawSidPool Pool { get; } = new(24000);
        /// <summary>빈표적 검사의 실제해시다.</summary>
        public RawSquidHash Hash { get; } = new();
        /// <summary>현재 공통TYPE의 입력이다.</summary>
        public OriginalTypeRecord[] Types { get; } = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord { FootX = 2, FootY = 2 }).ToArray();
        /// <summary>현재SHP 실제월드폭 입력이다.</summary>
        public SquidDisplayShape[] Shapes { get; } = Enumerable.Range(0, 188).Select(_ => new SquidDisplayShape()).ToArray();
        /// <summary>같은136BYTE의 두 물리영역이다.</summary>
        public FlyerProcessFields Fields { get; } = new(0xa5);
        /// <summary>현재 서버권한 입력이다.</summary>
        public bool Server = true;
        /// <summary>현재 삭제권한 입력이다.</summary>
        private bool _boss = true;
        /// <summary>현재 중첩정지 입력의 비영양수 판정이다.</summary>
        private bool _paused;
        /// <summary>각효과 뒤 다시읽는 현재시각이다.</summary>
        public double Now = 100;
        /// <summary>원문 경계 변이 입력이다.</summary>
        public uint Mutation;
        /// <summary>외부프레임개수의 명시반환이다.</summary>
        private uint _count = 9;
        /// <summary>외부자격의 명시반환이다.</summary>
        private uint _may;
        /// <summary>실제로 발생한 외부호출 순서다.</summary>
        public List<string> Events { get; } = [];
        /// <summary>실제 기존 공통통지/홈본체다.</summary>
        private readonly RawFlyerFrame _common;
        /// <summary>대조하는 같은 현재자료의 전용본체다.</summary>
        public RawSunFlyerFrame Body { get; }
        /// <summary>기대결과를 계산하지 않고 원문과 같은 현재값만 구성한다.</summary>
        public Scene(char kind, ulong[] v)
        {
            // 마지막관찰번호까지 실제Client 슬롯을 확보한다.
            while (Pool.Allocate(SidAllocation.Client) is var sid && sid != 81) if (sid == 0 || sid > 81) throw new InvalidOperationException("훨리기그 Frame 검사 SID 준비 오류");
            // 원문 모든관찰객체의 초기50BYTE를 구별한다.
            foreach (ushort sid in Ids)
            {
                Span<byte> raw = Pool.AllocatedBytes(sid); raw.Fill(0xa5); Put(raw, 0, sid < 60 ? 0x50a1e8u : sid >= 80 ? 0x509b98u : 0x501dd0u); Put(raw, 4, 0, 2); Put(raw, 6, sid is 50 or 51 ? 70u : 0, 2); Put(raw, 8, 0, 2); raw[10] = (byte)(sid < 60 ? 73 : sid >= 80 ? 163 : 72); raw[11] = 0; Put(raw, 12, sid == 61 ? 50u : 0, 2); Float(raw, 14, 50.25f); Float(raw, 18, 50.5f); Put(raw, 36, 0); raw[34] = 1; raw[40] = 0;
            }
            Shapes[73].Loaded = true; Shapes[73].FrameCount = 20;
            // TYPE발자국과 다른 실제물리헤더 폭을 준비한다.
            for (int index = 0; index < 20; index++) Shapes[73].Frames.Add(new() { CellWidth = 2.25f + index * .125f });
            var data = new SunFlyerFrameType[188];
            // 현재원문타입의 불변 폭탄프레임/소리 입력이다.
            for (int type = 0; type < data.Length; type++) data[type] = new(3, 4, 6, type == 163 ? 881u : 882u);
            Put(Fields.Bytes, 0, 0x509f24); Fields.Bytes[8] = 0x10; Put(Fields.Bytes, 10, 61, 2); Put(Fields.Bytes, 12, 60, 2); Put(Fields.Bytes, 48, 0x509f04); Put(Fields.Bytes, 52, 70); Put(Fields.Bytes, 56, 50); Put(Fields.Bytes, 80, 1); Put(Fields.Bytes, 84, 1); Put(Fields.Bytes, 88, 0); Put(Fields.Bytes, 92, 0); Put(Fields.Bytes, 96, 0); Time(104, 100); Time(112, 0); Time(120, 100); Write(128, BitConverter.SingleToUInt32Bits(-10000)); Write(132, BitConverter.SingleToUInt32Bits(-10000));
            if (kind == 'I') { Now = BitConverter.UInt64BitsToDouble(v[0]); Array.Fill(Fields.Bytes, (byte)v[1]); Array.Fill(Fields.SunTail, (byte)v[1]); }
            else if (kind == 'A') { Now = BitConverter.UInt64BitsToDouble(v[0]); Put(Fields.Bytes, 52, (uint)v[1]); _count = (uint)v[2]; }
            else if (kind == 'N') { Server = v[0] != 0; Put(Fields.Bytes, 12, (uint)v[3], 2); Mutation = (uint)v[5]; }
            else if (kind == 'P') { Server = v[0] != 0; Put(Fields.Bytes, 10, (uint)v[1], 2); Pool.AllocatedBytes(61)[11] = (byte)v[2]; Write(96, (uint)v[3]); }
            else if (kind == 'C') { Write(96, (uint)v[0]); Mutation = (uint)v[1]; }
            else if (kind == 'E') { Server = v[0] != 0; Mutation = (uint)v[1]; }
            else if (kind == 'F')
            {
                Write(84, (uint)v[0]); Pool.AllocatedBytes(50)[40] = (byte)v[1]; _boss = v[2] != 0; _paused = unchecked((int)(uint)v[3]) > 0; Write(96, (uint)v[4]); Put(Pool.AllocatedBytes(80), 36, (uint)v[5]); Pool.AllocatedBytes(80)[11] = (byte)v[6]; Time(104, 100 - new double[] { 0, .25, 1 }[v[7]]); Time(120, v[8] != 0 ? 99 : 101); _may = (uint)v[9]; Time(112, new double[] { 0, 99, 100, 101 }[v[10]]); Write(132, BitConverter.SingleToUInt32Bits(v[11] != 0 ? 49f : 51f)); Mutation = (uint)v[12];
            }
            _common = new(Pool, Types, new FlyerFrameType[188], new uint[188], new() { Server = () => Server, Boss = () => _boss, Now = () => Now, Frame = () => 7, SunType = new() { Value = 73 }, WindType = new() { Value = 138 }, RainType = new() { Value = 144 }, SunAviaryProcess = new() { Value = 32 }, SoundProcess = new() { Value = 47 } }, new()
            {
                Assertion = line => Event($"Assert,{line}"), RemoveDepend = (form, target) => Event($"Remove,{form},{target},0"), RefreshForm = _ => Event("Refresh"), HomeNotice = (home, first, second) => Event($"Home,{home},{first},{second}"), SunNotify = (live, message, first, second) => Body!.Notify(live, message, first, second),
            });
            Body = new(Pool, Shapes, data, new() { Boss = () => _boss, Paused = () => _paused, Now = () => Now, BombType = new() { Value = 163 } }, Hooks());
        }
        /// <summary>같은실제136BYTE에서선택DWORD만쓴다.</summary>
        public void Write(int at, uint value) { if (at < 112) Put(Fields.Bytes, at, value); else Put(Fields.SunTail, at - 112, value); }
        /// <summary>원문double의 두DWORD 입력만쓴다.</summary>
        private void Time(int at, double value) { ulong bits = BitConverter.DoubleToUInt64Bits(value); Write(at, (uint)bits); Write(at + 4, (uint)(bits >> 32)); }
        /// <summary>실제사건을 생략/중복제거 없이기록한다.</summary>
        public void Event(string value) => Events.Add(value);
        /// <summary>원문observer와같은외부반환/효과뒤변경입력만제공한다.</summary>
        private SunFlyerFrameHooks Hooks() => new()
        {
            Assertion = line => Event($"Assert,{line}"), Robust = (sid, checking) => { Event($"Sid,{sid},{(checking ? 1 : 0)}"); return sid > 0 && sid < ushort.MaxValue; }, Destroy = (sid, flags) => { Event($"Destroy,{sid},{flags}"); if (Mutation == 6) Write(96, 81); },
            Unpop = (sid, flags) => { Event($"Unpop,{sid},{flags}"); if (Mutation == 1 && sid == 50) { Float(Pool.AllocatedBytes(50), 14, 71.25f); Float(Pool.AllocatedBytes(50), 18, 72.5f); Write(56, 51); Now = 200; } },
            Pop = (sid, x, y, flags) => { Event($"Pop,{sid},{BitConverter.SingleToUInt32Bits(x)},{BitConverter.SingleToUInt32Bits(y)},{flags}"); Float(Pool.AllocatedBytes(sid), 14, x); Float(Pool.AllocatedBytes(sid), 18, y); if (Mutation == 4 && sid == 80) Float(Pool.AllocatedBytes(50), 18, 52.5f); }, Repop = (sid, flags) => { Event($"Repop,{sid},{flags}"); if (Mutation == 5) Write(96, 0); },
            MayTarget = (parent, target) => { Event($"May,{parent},{target}"); if (Mutation == 3) { Write(56, 51); Put(Fields.Bytes, 12, 61, 2); } return _may != 0; }, Create = (type, flags) => { Event($"Create,{type},{flags}"); Pool.AllocatedBytes(80)[10] = (byte)type; if (Mutation == 7) Write(96, 81); if (Mutation == 8) Pool.AllocatedBytes(80)[10] = 164; return 80; },
            Sound = (x, y, sound) => { Event($"Sound,{BitConverter.SingleToUInt32Bits(x)},{BitConverter.SingleToUInt32Bits(y)},{sound}"); if (Mutation == 2) Now = 200; }, RunCount = parent => { Event($"Count,{parent}"); return unchecked((int)_count); }, BaseFrame = _ => Event("Base"), BaseNotify = (live, message, first, second) => _common.BaseNotify(live, message, first, second), BaseParentDying = live => _common.ParentDying(live),
        };
        /// <summary>같은136BYTE 전체를읽는다.</summary>
        public byte[] Image() => Fields.Bytes.Concat(Fields.SunTail).ToArray();
        /// <summary>현재9객체450BYTE를같은순서로읽는다.</summary>
        public byte[] Objects() => Ids.SelectMany(sid => Pool.Slot(sid).ToArray()).ToArray();
        /// <summary>현재권한/원문정지DWORD/시각의20BYTE다.</summary>
        public byte[] Globals(uint pause) { byte[] raw = new byte[20]; Put(raw, 0, Server ? 1u : 0); Put(raw, 4, _boss ? 1u : 0); Put(raw, 8, pause); BinaryPrimitives.WriteDoubleLittleEndian(raw.AsSpan(12), Now); return raw; }
        /// <summary>관찰한사건과원문빈표현을읽는다.</summary>
        public string Trace => Events.Count == 0 ? "-" : string.Join(';', Events);
    }
    /// <summary>원문의410입력·현재136BYTE/450BYTE/전역/반환/순서를전수대조한다.</summary>
    [Fact]
    public void NativeSunFlyerFrameMatchesEveryByte()
    {
        int count = 0;
        // 기대값은제품출력에서만들지않고독립원문입력을재생한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "sun-flyer-frame-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(7, row.Length); char kind = row[0][0]; ulong[] v = row[1].Length == 0 ? [] : row[1].Split(',').Select(s => ulong.Parse(s, CultureInfo.InvariantCulture)).ToArray(); var scene = new Scene(kind, v); string result = "-";
            if (kind == 'I') scene.Body.Initialize(scene.Fields); else if (kind == 'A') result = unchecked((uint)scene.Body.Animation(scene.Fields)).ToString(CultureInfo.InvariantCulture); else if (kind == 'N') scene.Body.Notify(scene.Fields, (uint)v[1], (uint)v[2], (uint)v[4]); else if (kind == 'P') scene.Body.ParentDying(scene.Fields); else if (kind == 'C') scene.Body.ClearBomb(scene.Fields); else if (kind == 'R') result = BitConverter.DoubleToUInt64Bits(RawSunFlyerFrame.ReturnDelay()).ToString(CultureInfo.InvariantCulture);
            else if (kind == 'E')
            {
                var logic = new RawFlyerProcess(scene.Pool, scene.Types, new(() => scene.Server, () => scene.Now, new() { Value = 31 }), new() { Assertion = n => scene.Event($"Assert,{n}"), Pieces = parent => { scene.Event($"Pieces,{parent}"); if (scene.Mutation == 9) scene.Write(56, 51); }, Destroy = (parent, flags) => scene.Event($"Destroy,{parent},{flags}") }); logic.Finish(scene.Fields);
            }
            else if (kind == 'Z')
            {
                var logic = new RawGunTarget(scene.Pool, scene.Hash, scene.Types, Enumerable.Range(0, 188).Select(_ => new GunTargetType()).ToArray(), scene.Shapes, new()); result = logic.MayTarget(new() { X = 50.25f, Y = 50.5f, CenterX = 49.25f, CenterY = 49.5f, Type = 73, Owner = 1 }, 0) ? "1" : "0";
            }
            else scene.Body.Frame(scene.Fields);
            Assert.True(Convert.FromHexString(row[2]).SequenceEqual(scene.Image()), $"{kind}/{row[1]} fields; {scene.Trace}"); Assert.True(Convert.FromHexString(row[3]).SequenceEqual(scene.Objects()), $"{kind}/{row[1]} objects; {scene.Trace}"); Assert.Equal(Convert.FromHexString(row[4]), scene.Globals(kind == 'F' ? (uint)v[3] : 0)); Assert.Equal(row[5], result); Assert.Equal(row[6], scene.Trace); count++;
        }
        Assert.Equal(410, count);
    }
    /// <summary>첫Frame전미정전체DWORD의30경계를좁히지않고순수진단밖효과로대조한다.</summary>
    [Fact]
    public void NativeSunFlyerFullDwordBombCleanupMatchesEveryByte()
    {
        int count = 0;
        // 기존410입력과분리한원문30경계도모두읽는다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "sun-flyer-clear-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(7, row.Length); char kind = row[0][0]; ulong[] v = row[1].Split(',').Select(s => ulong.Parse(s, CultureInfo.InvariantCulture)).ToArray(); var scene = new Scene(kind, v); if (kind == 'P') scene.Body.ParentDying(scene.Fields); else scene.Body.ClearBomb(scene.Fields);
            string[] effects = scene.Events.Where(s => !s.StartsWith("Sid,", StringComparison.Ordinal)).ToArray(); Assert.Equal(Convert.FromHexString(row[2]), scene.Image()); Assert.Equal(Convert.FromHexString(row[3]), scene.Objects()); Assert.Equal(Convert.FromHexString(row[4]), scene.Globals(0)); Assert.Equal(row[6], effects.Length == 0 ? "-" : string.Join(';', effects)); count++;
        }
        Assert.Equal(30, count);
    }
}
