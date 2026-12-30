using System.Buffers.Binary;
using Netstorm.Core.Original;
using Xunit;

// 냉각 연기 RawSmokeLifetime·RawSmokeFrame을 실제 PE 관측 fixture로 대조한다(cpppj tests/SmokeEffectTests.cpp의 SmokeScene/ReplaySmoke, webpj smoke-effect.test.mjs와 같은 재생).
// (2026-12-24 DN 2.423 R6-01에서 추가)
namespace Netstorm.Tests;

/// <summary>cpppj smoke-effect-x86.tsv의 입력 11열 뒤 원문 출력 8열을 같은 C# 이식으로 재생해 비트 단위로 비교한다.</summary>
public sealed class RawSmokeEffectTests
{
    /// <summary>입력 열 위치다(cpppj SmokeColumn).</summary>
    private const int Kind = 0, Fields = 1, Particles = 2, Parent = 3, State = 4, Palette = 5, Seed = 6, Warm = 7, HotX = 9, HotY = 10, Output = 11;
    /// <summary>cpppj RawSceneSupport의 장면 풀 용량이다.</summary>
    private const int Capacity = 24000;

    /// <summary>리틀엔디언 DWORD다.</summary>
    private static uint Get(byte[] bytes, int at) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(at, 4));
    /// <summary>float 비트다.</summary>
    private static float F(byte[] bytes, int at) => BitConverter.UInt32BitsToSingle(Get(bytes, at));
    /// <summary>double 비트다.</summary>
    private static double D(byte[] bytes, int at) => BitConverter.UInt64BitsToDouble(BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(at, 8)));
    /// <summary>DWORD를 바이트 목록에 붙인다.</summary>
    // DWORD의 4바이트를 낮은 자리부터 목록에 붙인다.
    private static void Put(List<byte> bytes, uint value) { for (int index = 0; index < 4; index++) bytes.Add((byte)(value >> (index * 8))); }
    /// <summary>float 비트를 붙인다.</summary>
    private static void PutF(List<byte> bytes, float value) => Put(bytes, BitConverter.SingleToUInt32Bits(value));
    /// <summary>double 비트를 붙인다.</summary>
    private static void PutD(List<byte> bytes, double value) { ulong bits = BitConverter.DoubleToUInt64Bits(value); Put(bytes, (uint)bits); Put(bytes, (uint)(bits >> 32)); }
    /// <summary>소문자 16진이다(비면 '-').</summary>
    private static string Hex(List<byte> bytes) => bytes.Count == 0 ? "-" : Convert.ToHexString(bytes.ToArray()).ToLowerInvariant();

    /// <summary>원문의 실제 112바이트 순서로 의미 필드만 직렬화한다(cpppj SmokeFieldsHex).</summary>
    private static string FieldsHex(SmokeFields fields)
    {
        RenderProcessFields r = fields.Registration; var bytes = new List<byte>();
        Put(bytes, (uint)r.Form); Put(bytes, (uint)r.Parent); PutF(bytes, r.Left); PutF(bytes, r.Top); PutF(bytes, r.Right); PutF(bytes, r.Bottom);
        Put(bytes, (uint)r.Slot); Put(bytes, (uint)r.ZOrder); Put(bytes, (uint)fields.Capacity); Put(bytes, (uint)fields.Total);
        PutD(bytes, fields.LastTime); PutD(bytes, fields.Elapsed); PutF(bytes, fields.Delta); PutF(bytes, fields.ScaledDelta); Put(bytes, fields.First ? 1u : 0u);
        PutF(bytes, fields.Due); PutF(bytes, fields.WindX); PutF(bytes, fields.WindY); Put(bytes, (uint)fields.HotspotX); Put(bytes, (uint)fields.HotspotY); Put(bytes, (uint)fields.Remaining);
        PutF(bytes, fields.MaximumLife); PutF(bytes, fields.Velocity); PutF(bytes, fields.Spread); PutF(bytes, fields.Period); PutF(bytes, fields.Noise);
        Assert.Equal(112, bytes.Count); return Hex(bytes);
    }

    /// <summary>실제 입출력 형식의 전체 입자 배열이다.</summary>
    private static string ParticleHex(FieryTailParticle[] particles)
    {
        var bytes = new List<byte>();
        // 남은 배열 전체를 직렬화한다.
        foreach (FieryTailParticle particle in particles) { PutF(bytes, particle.X); PutF(bytes, particle.Y); PutF(bytes, particle.VelocityX); PutF(bytes, particle.VelocityY); PutF(bytes, particle.Life); Put(bytes, particle.Spare); }
        return Hex(bytes);
    }

    /// <summary>입력 원문을 의미 필드·부모·전역·색 표·난수에 설치하고 수명 또는 프레임/출력을 실행해 출력 8열을 돌려준다(cpppj SmokeScene).</summary>
    private static string[] Run(RawSidPool pool, string[] row)
    {
        Assert.Equal(Output + 8, row.Length);
        byte[] raw = X86Fixture.Bytes(row[Fields]); Assert.Equal(128, raw.Length);
        var fields = new SmokeFields(); RenderProcessFields r = fields.Registration;
        r.Token = 1; r.Form = (int)Get(raw, 4); r.Parent = (int)Get(raw, 8); r.Left = F(raw, 12); r.Top = F(raw, 16); r.Right = F(raw, 20); r.Bottom = F(raw, 24); r.Slot = (int)Get(raw, 28); r.ZOrder = (int)Get(raw, 32);
        fields.Capacity = (int)Get(raw, 36); fields.Total = (int)Get(raw, 40); fields.HasStorage = Get(raw, 44) != 0; fields.LastTime = D(raw, 48); fields.Elapsed = D(raw, 56); fields.Delta = F(raw, 64); fields.ScaledDelta = F(raw, 68);
        fields.First = Get(raw, 72) != 0; fields.Due = F(raw, 80); fields.WindX = F(raw, 84); fields.WindY = F(raw, 88); fields.HotspotX = (int)Get(raw, 92); fields.HotspotY = (int)Get(raw, 96); fields.Remaining = (int)Get(raw, 100);
        fields.MaximumLife = F(raw, 104); fields.Velocity = F(raw, 108); fields.Spread = F(raw, 112); fields.Period = F(raw, 116); fields.Noise = F(raw, 120);
        byte[] particles = X86Fixture.Bytes(row[Particles]); Assert.Equal(fields.Capacity * 24, particles.Length);
        var array = new FieryTailParticle[fields.Capacity];
        // 사용 꼬리 밖의 속도/Spare도 같은 비트로 보존한다.
        for (int index = 0; index < array.Length; index++)
        {
            int at = index * 24; array[index] = new FieryTailParticle { X = F(particles, at), Y = F(particles, at + 4), VelocityX = F(particles, at + 8), VelocityY = F(particles, at + 12), Life = F(particles, at + 16), Spare = Get(particles, at + 20) };
        }
        fields.Particles = array;
        X86Fixture.Bytes(row[Parent]).CopyTo(pool.RawSlot(50));
        byte[] globals = X86Fixture.Bytes(row[State]);
        var state = new FieryTailFrameState { Now = D(globals, 0), PixelScaleX = F(globals, 8), PixelScaleY = F(globals, 12), Rate = F(globals, 16), CameraX = F(globals, 20), CameraY = F(globals, 24) };
        var random = new GameRandom(); random.SetState(uint.Parse(row[Seed]));
        byte[] color = X86Fixture.Bytes(row[Palette]); uint[] colors = new uint[64];
        // 실제 공급한 인접 DWORD까지 옮기며 새 색으로 해석하지 않는다.
        for (int index = 0; index < colors.Length; index++) colors[index] = Get(color, 4 + index * 4);
        var palette = new FieryTailFramePalette { Count = (int)Get(color, 0), Readable = colors };
        var events = new List<string>(); var dirty = new List<byte>(); var lines = new List<byte>();
        var registry = new RawRenderRegistry(pool, new RenderRegistryHooks
        {
            Reserve = bytes => { events.Add($"N:{bytes}"); return true; }, ReleaseArray = () => events.Add("F:R"),
            Attach = (target, type, parent, flags) => { events.Add($"B:{type}:{parent}:0:{flags}"); target.Form = 81; target.Parent = parent; },
        });
        var lifetimeState = new SmokeLifetimeState { Palette = row[Warm] != "0" ? 1u : 0u };
        var lifetime = new RawSmokeLifetime(pool, registry, lifetimeState, new SmokeLifetimeHooks
        {
            Reserve = bytes => { events.Add($"N:{bytes}"); return true; }, CreatePalette = () => 1,
            BuildPalette = token => { Assert.Equal(1u, token); events.Add("N:48"); RawSmokeMath.BuildPalette().CopyTo(colors, 0); palette.Count = 12; },
        });
        var frame = new RawSmokeFrame(pool, random, state, palette, new SmokeFrameHooks
        {
            // 무효화 사각형의 네 좌표와 0을 기록한다.
            Invalidate = rect => { foreach (int value in new[] { rect.Left, rect.Top, rect.Right, rect.Bottom, 0 }) Put(dirty, (uint)value); },
            // 선의 양 끝 좌표와 색을 기록한다.
            Line = line => { foreach (uint value in new[] { (uint)line.X1, (uint)line.Y1, (uint)line.X2, (uint)line.Y2, line.Color }) Put(lines, value); },
            Kill = flags => events.Add($"K:{flags}"),
        });
        string kind = row[Kind]; bool constructed = kind is "ctor" or "cold" or "wrapper";
        if (constructed)
        {
            int hotX = int.Parse(row[HotX]), hotY = int.Parse(row[HotY]);
            if (kind == "ctor") lifetime.Initialize(fields, 1, new SmokeRequest { Parent = 50, HotspotX = hotX, HotspotY = hotY, WindX = fields.WindX, WindY = fields.WindY, MaximumLife = fields.MaximumLife, Velocity = fields.Velocity, Spread = fields.Spread, Period = fields.Period, Noise = fields.Noise });
            else
            {
                if (kind == "wrapper") { byte[] parentBytes = pool.Slot(50).ToArray(); events.Add($"H:{parentBytes[40] & 1}:{Get(parentBytes, 36)}"); }
                lifetime.InitializeCooling(fields, 1, 50, hotX, hotY);
            }
        }
        else
        {
            if (kind == "spawn") frame.Emit(fields, -7.75f, 31.125f, 100); else frame.Step(fields);
            frame.Draw(fields);
        }
        // 팔레트 색 개수와 색 값들을 바이트 목록에 담는다.
        var colorBytes = new List<byte>(); Put(colorBytes, (uint)palette.Count); foreach (uint value in colors) Put(colorBytes, value);
        var result = new List<string> { FieldsHex(fields), ParticleHex(fields.Particles), Hex(colorBytes), random.State().ToString(), Hex(dirty), Hex(lines) };
        if (constructed)
        {
            lifetime.Destroy(fields, 1, what => events.Add(what == SmokeRelease.Particles ? "F:P" : "F:O")); result.Add(FieldsHex(fields)); Assert.Equal(1u, lifetimeState.Palette);
        }
        else result.Add("-");
        result.Add(string.Join(';', events));
        return [.. result];
    }

    /// <summary>같은 종류의 모든 독립 입력을 대조하고 행 수를 돌려준다(cpppj ReplaySmoke, 같은 장면 풀을 행 사이에 재사용).</summary>
    private static int Replay(string kind)
    {
        var pool = new RawSidPool(Capacity, false); int count = 0; string[][] rows = X86Fixture.Read("smoke-effect");
        // 같은 종류의 행만 순서대로 재생한다.
        for (int index = 0; index < rows.Length; index++)
        {
            if (rows[index][Kind] != kind) continue; string[] actual = Run(pool, rows[index]); count++;
            // 출력 8열을 허용오차 없이 비교한다.
            for (int column = 0; column < actual.Length; column++) Assert.True(actual[column] == rows[index][Output + column], $"연기 원문 차이 kind={kind} row={index} column={column}\n기대 {rows[index][Output + column]}\n실제 {actual[column]}");
        }
        return count;
    }

    /// <summary>프레임/출력: 전체 delta·동적 분열·가득 찬 꼬리·dirty/선·색 841입력이다.</summary>
    [Fact] public void FrameMatchesPe() => Assert.Equal(841, Replay("frame"));
    /// <summary>방출: 슬롯 확보 실패의 난수 보존과 죽은 슬롯 재사용 28입력이다.</summary>
    [Fact] public void SpawnMatchesPe() => Assert.Equal(28, Replay("spawn"));
    /// <summary>냉각 생성: 200입자·공유 색·10회/3간격과 실제 소멸 8입력이다.</summary>
    [Fact] public void CoolingConstructorMatchesPe() => Assert.Equal(8, Replay("cold"));
    /// <summary>wrapper: 현재 SHP 조회 인자/signed 포구 오프셋 8입력이다.</summary>
    [Fact] public void WrapperMatchesPe() => Assert.Equal(8, Replay("wrapper"));
    /// <summary>기본 생성자: 8회 방출 기본값과 쓰지 않는 delta 입력 보존 8입력이다.</summary>
    [Fact] public void ConstructorMatchesPe() => Assert.Equal(8, Replay("ctor"));
}
