using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 원문 생성/공유 색/경로와 반납 순서를 같은 공통 표시 등록소에 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>55개 고유 생성/반납 관측과 직접 화면 생성의 실패 접두를 확인한다.</summary>
public sealed class LightningLifetimeOracleTests
{
    /// <summary>원문 DWORD 인자를 읽는다.</summary>
    private static uint N(string text) => uint.Parse(text, CultureInfo.InvariantCulture);
    /// <summary>원문 signed 인자를 읽는다.</summary>
    private static int I(string text) => int.Parse(text, CultureInfo.InvariantCulture);
    /// <summary>정확한 원문 little endian 폭으로 값을 기록한다.</summary>
    private static void Append(List<byte> bytes, ulong value, int width = 4)
    {
        // signed 상위 확장 없이 지정한 원문 폭만 기록한다.
        for (int index = 0; index < width; index++) bytes.Add((byte)(value >> (index * 8)));
    }
    /// <summary>원문88BYTE 의미 필드이며 반납 뒤에도 기존 할당 개수의 포인터 의미를 보존한다.</summary>
    private static byte[] Fields(LightningFrameFields fields, int allocated)
    {
        List<byte> bytes = []; RenderProcessFields reg = fields.Registration; Append(bytes, unchecked((uint)reg.Form)); Append(bytes, unchecked((uint)reg.Parent));
        // 공통 영역의 네 float 비트를 유지한다.
        foreach (float value in new[] { reg.Left, reg.Top, reg.Right, reg.Bottom }) Append(bytes, BitConverter.SingleToUInt32Bits(value));
        Append(bytes, unchecked((uint)reg.Slot)); Append(bytes, unchecked((uint)reg.ZOrder)); Append(bytes, (uint)allocated); Append(bytes, unchecked((uint)fields.Particles.Total));
        Append(bytes, BitConverter.DoubleToUInt64Bits(fields.LastTime), 8); Append(bytes, BitConverter.DoubleToUInt64Bits(fields.Elapsed), 8); Append(bytes, BitConverter.SingleToUInt32Bits(fields.Delta)); Append(bytes, BitConverter.SingleToUInt32Bits(fields.ScaledDelta));
        Append(bytes, fields.First ? 1u : 0u); Append(bytes, fields.Palette); Append(bytes, unchecked((uint)fields.FirstLive)); Append(bytes, fields.PathAllocated ? 2u : 0u); Append(bytes, BitConverter.SingleToUInt32Bits(fields.Jitter)); Append(bytes, fields.Sound is null ? 0u : 3u); return bytes.ToArray();
    }
    /// <summary>빈 칸을 생략하지 않고 실제 공통 슬롯 전체를 기록한다.</summary>
    private static string Slots(RawRenderRegistry registry) => registry.Slots.Length == 0 ? "-" : string.Join(',', registry.Slots.ToArray());
    /// <summary>기본53비트 원문55입력의 전체 생성·색·등록·반납 결과가 일치한다.</summary>
    [Fact]
    public void Native55LifetimesMatchEveryByteAndReleaseOrder()
    {
        int count = 0, extended = 0;
        // 보존한64비트 행은 고유 입력 수에 중복 가산하지 않는다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "lightning-lifetime-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(13, row.Length); if (N(row[1]) == 0x37f) { extended++; continue; } Assert.Equal(0x27fu, N(row[1]));
            string[] args = row[2].Split(','); Assert.Equal(9, args.Length); bool warm = N(args[1]) != 0, sound = N(args[7]) != 0; int capacity = I(args[2]), hole = I(args[3]), parent = I(args[4]), depth = I(args[5]), mutate = I(args[6]);
            var pool = new RawSidPool(32768);
            // 부착 전/후 부모와 대상을 독립 원문 실험의 물리 값으로 준비한다.
            foreach (var input in new[] { (Sid: 0, Type: 149, Depth: 255), (Sid: 50, Type: 148, Depth: depth), (Sid: 51, Type: 144, Depth: 127), (Sid: 52, Type: 149, Depth: 0) })
            {
                Span<byte> raw = pool.RawSlot(input.Sid); raw.Clear(); raw[6] = 1; raw[10] = (byte)input.Type; raw[35] = unchecked((byte)input.Depth);
                float x = input.Sid == 0 ? 1.5f : input.Sid == 50 ? 20.5f : input.Sid == 51 ? -7.75f : 40.125f;
                float y = input.Sid == 0 ? 1.5f : input.Sid == 50 ? 21.25f : input.Sid == 51 ? 8.25f : 35.375f;
                BinaryPrimitives.WriteSingleLittleEndian(raw[14..], x); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], y);
            }
            uint[] initial = Enumerable.Range(0, capacity).Select(slot => slot == hole ? 0u : (uint)(100 + slot)).ToArray(); List<string> events = [];
            var registry = new RawRenderRegistry(pool, new()
            {
                Reserve = bytes => { events.Add($"N:{bytes}"); return true; }, ReleaseArray = () => events.Add("F:R"),
                Attach = (fields, type, target, flags) =>
                {
                    events.Add($"B:{type}:{target}:0:{flags}:{fields.Slot}:{fields.ZOrder}"); fields.Form = 7; fields.Parent = mutate == 2 ? 51 : target;
                    if (mutate == 1) pool.RawSlot(target)[35] = 128;
                },
            }, initial);
            var path = new RawLightningPath(pool, new(1), new(), sid =>
            {
                ReadOnlySpan<byte> raw = pool.Slot(sid); int foot = raw[10] == 144 ? 2 : 3;
                return ((float)((double)BinaryPrimitives.ReadSingleLittleEndian(raw[14..]) - foot * .5), (float)((double)BinaryPrimitives.ReadSingleLittleEndian(raw[18..]) - foot * .5));
            });
            var state = new LightningLifetimeState { Palette = warm ? 1u : 0u }; uint[] colors = warm ? Enumerable.Range(31, 11).Select(value => (uint)value).ToArray() : [];
            byte[] rgbx = Convert.FromHexString(row[3]); Assert.Equal(1024, rgbx.Length); uint[] palette = new uint[256];
            // 원문 RGBX는 수치 재계산 없이 각 DWORD를 그대로 읽는다.
            for (int index = 0; index < palette.Length; index++) palette[index] = BinaryPrimitives.ReadUInt32LittleEndian(rgbx.AsSpan(index * 4));
            var lifetime = new RawLightningLifetime(pool, registry, path, state, new()
            {
                Reserve = bytes => { events.Add($"N:{bytes}"); return true; }, CreatePalette = () => 1,
                BuildPalette = token => { Assert.Equal(1u, token); events.Add("N:44"); colors = ParticleGradients.Lightning(palette); },
            });
            var fields = new LightningFrameFields { Delta = BitConverter.UInt32BitsToSingle(0xa5a5a5a5), ScaledDelta = BitConverter.UInt32BitsToSingle(0xa5a5a5a5) }; fields.Path.Bytes.AsSpan().Fill(0xa5);
            lifetime.Initialize(fields, 1, parent, 52, sound ? "shortZap.wav" : null); int allocated = fields.Particles.Values.Length;
            Assert.Equal(Convert.FromHexString(row[4]), Fields(fields, allocated)); Assert.Equal(Convert.FromHexString(row[5]), fields.Path.Bytes);
            Assert.Equal(120, allocated); Assert.All(fields.Particles.Values, particle => Assert.Equal(default, particle)); Assert.Equal(new byte[allocated * 24], Convert.FromHexString(row[6]));
            Assert.Equal(row[8], Slots(registry)); Assert.Equal(row[9], string.Join(';', events)); Assert.Equal(1u, state.Palette); List<byte> colorBytes = [];
            // 실제 공유 색11개를 같은 순서로 기록한다.
            foreach (uint color in colors) Append(colorBytes, color);
            Assert.Equal(Convert.FromHexString(row[7]), colorBytes.ToArray()); events.Clear();
            lifetime.Destroy(fields, N(args[8]), released =>
            {
                Assert.Equal(released == LightningRelease.Object ? 0u : 1u, registry.Slots[fields.Registration.Slot]); events.Add(released == LightningRelease.Path ? "F:L" : released == LightningRelease.Particles ? "F:P" : "F:O");
            });
            Assert.Empty(fields.Particles.Values); Assert.Equal(Convert.FromHexString(row[10]), Fields(fields, allocated)); Assert.Equal(row[11], Slots(registry)); Assert.Equal(row[12], string.Join(';', events)); Assert.Equal(1u, state.Palette); count++;
        }
        Assert.Equal(55, count); Assert.Equal(55, extended);
    }
    /// <summary>실제 확보 실패는 등록/입자 접두를 보존하며 직접 생성과 wrapper의 감김을 유지한다.</summary>
    [Fact]
    public void AllocationPrefixDirectCoordinatesAndWrappedCameraStayDistinct()
    {
        var pool = new RawSidPool(24000); var registry = new RawRenderRegistry(pool, new() { Reserve = _ => true, ReleaseArray = () => { }, Attach = (fields, _, parent, _) => { fields.Form = 7; fields.Parent = parent; } });
        var path = new RawLightningPath(pool, new(), new(), _ => throw new InvalidOperationException("직접 생성은 중심 조회를 읽지 않는다")); var state = new LightningLifetimeState { Palette = 9 }; List<uint> reserves = [];
        var lifetime = new RawLightningLifetime(pool, registry, path, state, new() { Reserve = bytes => { reserves.Add(bytes); return bytes != 64; } }); var fields = new LightningFrameFields();
        Assert.Throws<OutOfMemoryException>(() => lifetime.InitializePoints(fields, 1, 50, (0, 0), (3, 4), 5, null)); Assert.Equal(new uint[] { 2880, 64 }, reserves); Assert.Equal(120, fields.Particles.Values.Length); Assert.Equal(9u, fields.Palette); Assert.Equal(-25, fields.Registration.ZOrder); Assert.False(fields.PathAllocated); Assert.Equal(1u, registry.Slots[0]);
        List<LightningRelease> released = []; lifetime.Destroy(fields, 1, released.Add); Assert.Equal(new[] { LightningRelease.Particles, LightningRelease.Object }, released);
        lifetime = new(pool, registry, path, state, new() { Reserve = _ => true }); fields = new(); lifetime.InitializePoints(fields, 2, 50, (0, 0), (3, 4), 5, "shortZap.wav"); Assert.Equal(5f, fields.Path.Float(32)); Assert.Equal(5f, fields.Path.Float(24)); Assert.True(fields.PathAllocated); lifetime.Destroy(fields, 1, _ => { });
        object result = new(); Assert.Same(result, RawLightningCreate.CreateAtScreen<object>(50, (int.MaxValue, -1), (int.MinValue, 0), 5, 1, int.MinValue, (parent, from, to, life, name) =>
        {
            Assert.Equal((ushort)50, parent); Assert.Equal((int.MinValue, int.MaxValue), from); Assert.Equal((int.MinValue + 1, int.MinValue), to); Assert.Equal(5f, life); Assert.Equal("shortZap.wav", name); return result;
        }));
    }
}
