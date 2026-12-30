using System.Buffers.Binary;
using System.Text.Json;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 대본 DestroyAt·CreateAt의 위치 해석과 삭제·생성 부모를 원본 기계어 관측과 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>원본 관측 16건의 문자열 해석, 804건의 삭제, 580건의 생성을 확인한다.</summary>
/// <remarks>2026-12-25 DN 2.462에서 추가했다. cpppj tests/DestroyAtTests.cpp·CreateAtTests.cpp와 같은 자료·장치다.</remarks>
public sealed class DestroyCreateAtTests
{
    /// <summary>호출 하나를 세미콜론으로 이어 적는다.</summary>
    private static void Trace(List<string> trace, string entry) => trace.Add(entry);

    /// <summary>기록이 없으면 원본 자료처럼 "-"로 적는다.</summary>
    private static string Joined(List<string> trace) => trace.Count == 0 ? "-" : string.Join(';', trace);

    /// <summary>타입 이름을 자료의 16진 표기로 바꾼다.</summary>
    private static string NameTrace(string name) => "type:" + (name.Length == 0 ? "-" : Convert.ToHexStringLower(System.Text.Encoding.Latin1.GetBytes(name)));

    /// <summary>위치 문자열의 구분자·따옴표·길이·NUL 처리가 원본과 같다.</summary>
    [Fact]
    public void ParsesSixteenNativeLocations()
    {
        string[][] rows = X86Fixture.ReadFile("destroy-at-parse-x86.tsv")[1..];
        Assert.Equal(16, rows.Length);
        // 각 행의 문자열만 입력으로 쓰고 나머지 칸은 기대값으로 비교한다.
        foreach (string[] row in rows)
        {
            var trace = new List<string>();
            DestroyAtLocation result = RawDestroyAt.ParseLocation(X86Fixture.Text(row[0]), name =>
            {
                Trace(trace, NameTrace(name));
                return name.Length == 0 ? 0 : name.ToLowerInvariant() switch { "suncannon" => 128, "buildmana" => 134, _ => -1 };
            });
            Assert.Equal((row[1], row[2], row[3], row[4], row[5], row[6]), (unchecked((uint)result.X).ToString(), unchecked((uint)result.Y).ToString(),
                result.Type.ToString(), unchecked((uint)result.Radius).ToString(), result.Owner.ToString(), Joined(trace)));
        }
    }

    /// <summary>권한 진단·점 좌표·필터 순서·삭제 뒤 다음 조회가 원본 804건과 같다.</summary>
    [Fact]
    public void DestroysLikeNativeParents()
    {
        string[][] rows = X86Fixture.ReadFile("destroy-at-parent-x86.tsv")[1..];
        Assert.Equal(804, rows.Length);
        uint[][] orders = [[1, 2, 3, 0], [0], [4, 1, 0], [1, 4, 2, 0]];
        // 행마다 권한·검색 순서·도중 변경을 바꿔 전체 기록과 풀을 비교한다.
        foreach (string[] row in rows)
        {
            var location = new DestroyAtLocation(X86Fixture.Int(row[0]), X86Fixture.Int(row[1]), X86Fixture.UInt(row[2]), X86Fixture.Int(row[3]), X86Fixture.UInt(row[4]));
            uint bossMode = X86Fixture.UInt(row[5]), mutation = X86Fixture.UInt(row[7]), capacity = 4; uint[] order = orders[X86Fixture.Int(row[6])];
            bool boss = bossMode == 1; int cursor = 0; var trace = new List<string>(); byte[] pool = new byte[200];
            // 세 객체의 가상 표·타입·상태·소유자만 채운다.
            for (int sid = 1; sid < 4; sid++)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(pool.AsSpan(sid * 50), 0x12001000);
                pool[sid * 50 + 10] = (byte)(99 + sid); pool[sid * 50 + 11] = (byte)sid; pool[sid * 50 + 34] = (byte)(sid == 2 ? 2 : 1);
            }

            RawDestroyAt.DestroyObjectsAt("explicit parser boundary", new()
            {
                Boss = () => boss, Assertion = where => { Trace(trace, "assert:" + where); if (bossMode == 2) boss = true; },
                Parse = _ => { Trace(trace, "parse"); return location; },
                Begin = (left, top, right, bottom) => { Trace(trace, $"begin:{(uint)left}:{(uint)top}:{(uint)right}:{(uint)bottom}"); return order[0]; },
                Next = () => { uint next = order[++cursor]; Trace(trace, "next:" + next); return next; }, Capacity = () => capacity,
                SlotByte = (sid, offset) => pool[sid * 50 + offset],
                Genus = sid =>
                {
                    uint flags = pool[sid * 50 + 10] switch { 100 => 0x100u, 101 => 0x2000u, _ => 0x80u };
                    Trace(trace, $"genus:{sid}:{flags}"); if (mutation == 2) pool[sid * 50 + 34] = 2; return flags;
                },
                Destroy = (sid, flags) =>
                {
                    Trace(trace, $"delete:{sid}:{flags}"); pool[sid * 50 + 11] = 1;
                    if (mutation == 1) { pool[110] = 100; pool[134] = 1; }
                    if (mutation == 3) capacity = 2;
                },
            });
            Assert.Equal((row[8], row[9]), (Joined(trace), Convert.ToHexStringLower(pool)));
        }
    }

    /// <summary>권한·지면 소유자·최대 HP·방향 프레임·배치 순서가 원본 580건과 같다.</summary>
    [Fact]
    public void CreatesLikeNativeParents()
    {
        string[][] rows = X86Fixture.ReadFile("create-at-parent-x86.tsv");
        Assert.Equal(580, rows.Length);
        // 첫 칸의 입력만 넘기고 결과·호출 순서·50바이트를 비교한다.
        foreach (string[] row in rows)
        {
            using JsonDocument document = JsonDocument.Parse(row[0]); JsonElement input = document.RootElement;
            uint bossMode = input[1].GetUInt32(), hp = input[2].GetUInt32(), terrain = input[3].GetUInt32(), mutation = input[4].GetUInt32(), nullObject = input[5].GetUInt32(), maximum = 0;
            bool boss = bossMode == 1; byte[] raw = new byte[50]; raw.AsSpan().Fill(0xcd); var trace = new List<string>(); string outcome = "ok";
            // 객체 바이트의 지정 오프셋에 DWORD를 쓴다.
            void Word(int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(offset), value);
            try
            {
                RawCreateAt.CreateObjectAt(input[0].GetString()!, new()
                {
                    Boss = () => boss, Assertion = where => { Trace(trace, "assert:" + where); if (bossMode == 2) boss = true; },
                    Parse = text => RawDestroyAt.ParseLocation(text, name =>
                    {
                        Trace(trace, NameTrace(name));
                        return name.ToLowerInvariant() switch { "" => 0, "provider" => 76, "suncannon" => 131, "special2" => 129, "special3" => 140, "special4" => 142, _ => -1 };
                    }),
                    Create = (type, flags) =>
                    {
                        Trace(trace, $"create:{type}:{flags}"); if (nullObject != 0) return 0;
                        Array.Clear(raw); Word(0, 0x12001000); raw[10] = (byte)type; raw[11] = 4; Word(36, 0xdeadbeef); maximum = type == 76 ? 203u : 503u; return 1;
                    },
                    Surface = (x, y) => { Trace(trace, $"surface:{(uint)x}:{(uint)y}"); return terrain != 0 && x == 20 && y == 21 ? 2u : 0u; }, SurfaceOwner = _ => 3,
                    Owner = (_, owner) =>
                    {
                        Trace(trace, "owner:" + owner); raw[34] = unchecked((byte)owner);
                        if (mutation == 1) { raw[10] = 76; maximum = 203; }
                        if (mutation == 2) maximum = 701;
                    },
                    HasHitPoints = _ => { Trace(trace, "hasHp"); return hp != 0; }, MaximumHitPoints = _ => { Trace(trace, "maxHp"); return unchecked((int)maximum); },
                    HitPoints = (_, value) => { Trace(trace, "hp:" + value); Word(26, unchecked((uint)value)); },
                    Directional = type => { Trace(trace, "directional:" + type); return type is 129 or 131 or 140 or 142; },
                    FrameField = (_, offset) => { Trace(trace, "frameField:" + offset); return RawCreateAt.FrameField(Frames(raw[10] == 76), offset); },
                    Frame = (_, value) => Word(36, value),
                    Pop = (_, x, y, flags) =>
                    {
                        uint left = BitConverter.SingleToUInt32Bits(x), top = BitConverter.SingleToUInt32Bits(y);
                        Trace(trace, $"pop:{left}:{top}:{flags}"); Word(14, left); Word(18, top);
                    },
                });
            }
            catch (OutOfMemoryException) { outcome = "null"; Trace(trace, "NULL"); }

            Assert.Equal((row[1], row[2], row[3]), (outcome, Joined(trace), Convert.ToHexStringLower(raw)));
        }
    }

    /// <summary>복원하지 않은 타입 표 필드는 거부하고, 도달하지 않은 장치는 요구하지 않는다.</summary>
    [Fact]
    public void RejectsUnknownFieldsAndOnlyNeedsReachedDevices()
    {
        RiftTypeFrames frames = Frames(true);
        Assert.Equal(unchecked((uint)frames.Run((byte)'L').First), RawCreateAt.FrameField(frames, 0x15c)); Assert.Equal(16u, RawCreateAt.FrameField(frames, 0x12c));
        Assert.Throws<ArgumentOutOfRangeException>(() => RawCreateAt.FrameField(frames, 0x124));
        int notes = 0; RawDestroyAt.DestroyObjectsAt("", new() { Boss = () => false, Assertion = _ => notes++ }); RawCreateAt.CreateObjectAt("", new() { Boss = () => false, Assertion = _ => notes++ });
        Assert.Equal(2, notes); Assert.Throws<InvalidOperationException>(() => RawDestroyAt.DestroyObjectsAt("", new() { Boss = () => true }));
        Assert.Throws<ArgumentException>(() => RawCreateAt.CreateObjectAt(new string('a', 256), new() { Boss = () => true }));
    }

    /// <summary>원본 자료를 만들 때 쓴 16방향 프레임 입력이다.</summary>
    /// <param name="reverse">방향 순서를 뒤집으면 참이다.</param>
    private static RiftTypeFrames Frames(bool reverse)
    {
        var codes = new List<RiftFrameCode>();
        // 방향마다 1~3개의 프레임을 순서대로 놓는다.
        for (int index = 0; index < 16; index++)
        {
            int side = reverse ? 15 - index : index;
            // 방향에 따라 1~3개의 프레임 코드를 추가한다.
            for (int number = 0; number < 1 + side % 3; number++) codes.Add(new((byte)('A' + side), (byte)'A', (byte)number, 0));
        }

        return new(codes);
    }
}
