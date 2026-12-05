using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 독립 x86 전체 함수의304입력과 같은 풀/목록/공간 및 공유9DWORD를 검증한다.
namespace Netstorm.Core.Tests;

/// <summary>live 우선·실제 Carrier/typed Dais 조회·현재 역할과 결과 표의 물리를 검사한다.</summary>
public sealed class PriestParticipationTests
{
    /// <summary>부호 있는 입력과 DWORD 원문 비트를 같은 정수 목록으로 읽는다.</summary>
    private static long[] Values(string text) => text.Split(',').Select(value => long.Parse(value, CultureInfo.InvariantCulture)).ToArray();
    /// <summary>독립 원문 자료와 비교할 표준 Adler32이며 조회 결과를 재계산하지 않는다.</summary>
    private static uint Adler(ReadOnlySpan<byte> bytes)
    {
        uint first = 1, second = 0;
        // 물리 꼬리까지 바이트 순서대로 체크섬에 포함한다.
        foreach (byte value in bytes) { first = (first + value) % 65521; second = (second + first) % 65521; }
        return (second << 16) | first;
    }
    /// <summary>같은 전체24000슬롯과 실제 종속 조회기를 재사용하는 입력 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>원문 관찰과 같은 전체 물리 풀이다.</summary>
        internal readonly RawSidPool Pool = new(24000, false);
        /// <summary>현재 네 단계 해시다.</summary>
        internal readonly RawSquidHash Hash = new();
        /// <summary>행마다 같은 칸의 genus/발자국을 변경한다.</summary>
        internal readonly OriginalTypeRecord[] Types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>실제 live 목록과 결과 표다.</summary>
        internal readonly PriestPostPopState Priests = new();
        /// <summary>실제 Carrier/Contained가 읽는 현재 전역이다.</summary>
        internal readonly ContainedFinderState Contained = new();
        /// <summary>현재 세 역할 주소다.</summary>
        internal readonly PriestParticipationState Roles = new() { PriestType = new() { Value = 158 }, AltarType = new() { Value = 164 }, DaisType = new() { Value = 165 } };
        /// <summary>삭제 효과를 대체하지 않은 실제 종속 조회기다.</summary>
        internal readonly RawCarrierPreDestroy Carrier;
        /// <summary>원문 전체 부모다.</summary>
        internal readonly RawPriestParticipation Body;
        /// <summary>조회가 삭제 장치를 호출하면 즉시 실패하게 하고 실제 동일 풀을 결합한다.</summary>
        internal Scene()
        {
            Carrier = new(Pool, Contained, new() { ValidateDamageable = (_, _) => throw new IOException("참여 조회의 삭제 선검사"), DamageablePre = (_, _) => throw new IOException("참여 조회의 삭제"), DependentFound = () => throw new IOException("참여 조회의 후처리") });
            Body = new(Pool, Hash, Types, Priests, Carrier, Roles);
        }
        /// <summary>원본 입력 열만 같은 물리에 쓰며 선택/포획 결과는 공급하지 않는다.</summary>
        internal void Prepare(string[] row)
        {
            long[] roles = Values(row[3]); Roles.PriestType.Value = (uint)roles[0]; Roles.AltarType.Value = (uint)roles[1]; Roles.DaisType.Value = (uint)roles[2]; Contained.ContainedType = (uint)roles[3]; Contained.Boss = roles[4] != 0; Contained.CheckingDead.Set(false);
            Priests.Priests.Entries = Values(row[2]).Select(value => (uint)value).ToArray(); Priests.Priests.Count = X86Fixture.UInt(row[1]);
            // 예약0을 포함한 실제 초기9DWORD를 준비한다.
            for (int index = 0; index < 9; index++) Priests.OwnerState[index] = (uint)(0x9000 + index);
            Pool.PhysicalMemory.Span.Clear(); Hash.Reset();
            // 미사용 꼬리 전체를 free로 두고 풀 범위를 축소하지 않는다.
            for (int sid = 0; sid < Pool.Capacity; sid++) Pool.RawSlot(sid)[11] = 1;
            // C++ 값 초기화와 같은 빈 TYPE 표를 입력한다.
            for (int index = 0; index < Types.Length; index++) Types[index] = new() { FootX = 0, FootY = 0 };
            // 명시 입력 순서대로 링크/종속/버킷 머리를 쓰며 판정은 실제 본체에 맡긴다.
            foreach (string entry in row[4].Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                long[] node = Values(entry); Assert.Equal(16, node.Length); int sid = (int)node[0], type = (int)node[1]; Span<byte> raw = Pool.RawSlot(sid); raw.Clear(); raw[10] = (byte)type; raw[11] = (byte)node[2]; raw[34] = (byte)node[3]; raw[40] = (byte)node[5];
                BinaryPrimitives.WriteUInt16LittleEndian(raw[12..], (ushort)node[4]); BinaryPrimitives.WriteUInt16LittleEndian(raw[6..], (ushort)node[6]); BinaryPrimitives.WriteUInt16LittleEndian(raw[4..], (ushort)node[7]); BinaryPrimitives.WriteUInt32LittleEndian(raw[14..], (uint)node[10]); BinaryPrimitives.WriteUInt32LittleEndian(raw[18..], (uint)node[11]);
                if (node[8] != 0 || node[9] != 0 || type == Contained.ContainedType) { BinaryPrimitives.WriteUInt16LittleEndian(raw[18..], (ushort)node[8]); BinaryPrimitives.WriteUInt16LittleEndian(raw[20..], (ushort)node[9]); }
                Types[type].Flags2 = (uint)node[15]; Types[type].FootX = (int)node[13]; Types[type].FootY = (int)node[14];
                if (node[12] >= 0)
                {
                    int level = (int)node[12]; ref ushort head = ref Hash.Bucket(level, BitConverter.Int32BitsToSingle((int)node[10]), BitConverter.Int32BitsToSingle((int)node[11])); BinaryPrimitives.WriteUInt16LittleEndian(raw[4..], head); head = (ushort)sid; raw[33] = (byte)level;
                }
            }
        }
    }
    /// <summary>원문 반환·9DWORD·풀/목록 체크섬 전부를 대조하고 전체 해시/물리가 읽기 전용인지 확인한다.</summary>
    [Fact]
    public void Original304InputsMatchFullFindRefreshAndAllPhysicalOutputs()
    {
        var scene = new Scene(); int count = 0;
        // 각 행에서 원문 입력만 새로 준비하고 이전 행의 출력에 의존하지 않는다.
        foreach (string[] row in X86Fixture.Read("priest-participation"))
        {
            Assert.Equal(9, row.Length); scene.Prepare(row); uint owner = X86Fixture.UInt(row[0]); byte[] before = scene.Pool.Bytes.ToArray(); uint[] list = scene.Priests.Priests.Entries.ToArray(), states = scene.Priests.OwnerState.ToArray(); ushort[][] heads = Enumerable.Range(0, 4).Select(level => scene.Hash.Entries(level).ToArray()).ToArray();
            Assert.Equal(X86Fixture.UInt(row[5]), scene.Body.Find(owner)); Assert.Equal(states, scene.Priests.OwnerState); scene.Body.Refresh(owner);
            Assert.Equal(row[6], string.Join(',', scene.Priests.OwnerState)); Assert.Equal(before, scene.Pool.Bytes.ToArray()); Assert.Equal(X86Fixture.UInt(row[7]), Adler(scene.Pool.Bytes)); Assert.Equal(X86Fixture.UInt(row[1]), scene.Priests.Priests.Count); Assert.Equal(list, scene.Priests.Priests.Entries);
            byte[] listBytes = new byte[16];
            // 활성 개수 밖 목록 꼬리도 원문 체크섬에 포함한다.
            for (int index = 0; index < list.Length; index++) BinaryPrimitives.WriteUInt32LittleEndian(listBytes.AsSpan(index * 4), list[index]);
            Assert.Equal(X86Fixture.UInt(row[8]), Adler(listBytes));
            // 네 단계 전체 버킷 머리도 그대로 보존된다.
            for (int level = 0; level < 4; level++) Assert.Equal(heads[level], scene.Hash.Entries(level).ToArray());
            Assert.Same(scene.Pool, scene.Body.Pool); Assert.Same(scene.Priests, scene.Body.Priests); count++;
        }
        Assert.Equal(304, count);
    }
    /// <summary>live 이른 반환·전체 DWORD owner와 선택된 손상만 검사하고 무효 owner의 쓰기를 생략한다.</summary>
    [Fact]
    public void LiveFirstKeepsLazyReadsAndFullOwnerWidth()
    {
        var s = new Scene(); s.Priests.Priests.Entries = [50, 0x10032]; s.Priests.Priests.Count = 2; Span<byte> raw = s.Pool.RawSlot(50); raw.Clear(); raw[10] = 255; raw[11] = 9; raw[34] = 1; s.Roles.DaisType.Value = uint.MaxValue;
        Assert.Equal(50u, s.Body.Find(1)); s.Body.Refresh(1); Assert.Equal(1u, s.Priests.OwnerState[1]); Assert.Throws<ArgumentOutOfRangeException>(() => s.Body.Find(257));
        s.Priests.Priests.Count = 0; raw[11] = 0; Assert.Throws<ArgumentOutOfRangeException>(() => s.Body.Find(1));
        s.Pool.PhysicalMemory.Span.Clear();
        // 무효 소유자의 실제 Find가 잘못된 미사용 TYPE를 만나지 않도록 풀 입력을 free로 둔다.
        for (int sid = 0; sid < s.Pool.Capacity; sid++) s.Pool.RawSlot(sid)[11] = 1;
        s.Priests.OwnerState.AsSpan().Fill(77); s.Body.Refresh(0); s.Body.Refresh(9); s.Body.Refresh(uint.MaxValue); Assert.All(s.Priests.OwnerState, value => Assert.Equal(77u, value));
    }
    /// <summary>같은 공유9DWORD만 쓰고 독립 fallback/목록·예약0은 보존한다.</summary>
    [Fact]
    public void SharedOwnerTableKeepsFallbackAndList()
    {
        var s = new Scene(); uint[] shared = Enumerable.Repeat(31u, 9).ToArray(); s.Priests.SharedOwnerState = shared; s.Priests.OwnerState.AsSpan().Fill(77); s.Priests.Priests.Entries = [50, 60, 77]; s.Priests.Priests.Count = 1; Span<byte> raw = s.Pool.RawSlot(50); raw.Clear(); raw[10] = 158; raw[34] = 1;
        s.Body.Refresh(1); Assert.Equal(0u, shared[1]); Assert.Equal(31u, shared[0]); raw[10] = 82; s.Body.Refresh(1); Assert.Equal(1u, shared[1]); Assert.All(s.Priests.OwnerState, value => Assert.Equal(77u, value)); Assert.Equal(new uint[] { 50, 60, 77 }, s.Priests.Priests.Entries); Assert.Equal(1u, s.Priests.Priests.Count);
    }
    /// <summary>서로 다른 풀/표 폭을 거부하고 실제 도달한 종속 순환을 빈 결과로 바꾸지 않는다.</summary>
    [Fact]
    public void ForeignPoolAndActualContainedCycleAreRejected()
    {
        var s = new Scene(); var foreign = new RawCarrierPreDestroy(new(24000, false), s.Contained, new() { ValidateDamageable = (_, _) => throw new IOException("선택되지 않은 삭제 선검사"), DamageablePre = (_, _) => throw new IOException("선택되지 않은 삭제"), DependentFound = () => throw new IOException("선택되지 않은 후처리") }); Assert.Throws<ArgumentException>(() => new RawPriestParticipation(s.Pool, s.Hash, s.Types, s.Priests, foreign, s.Roles));
        Span<byte> parent = s.Pool.RawSlot(5); parent.Clear(); parent[10] = 82; BinaryPrimitives.WriteUInt16LittleEndian(parent[6..], 10); s.Types[82].Flags2 = 0x10000;
        Span<byte> child = s.Pool.RawSlot(10); child.Clear(); child[10] = 6; BinaryPrimitives.WriteUInt16LittleEndian(child[4..], 10); BinaryPrimitives.WriteUInt16LittleEndian(child[18..], 157); BinaryPrimitives.WriteUInt16LittleEndian(child[20..], 0x20); Assert.Throws<InvalidOperationException>(() => s.Body.Find(1));
    }
}
