using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 제단의 실제 Kernel 프로세스 순회와 완료 중 링크 변경을 검증한다.
namespace Netstorm.Core.Tests;

/// <summary>공유·일반 24 사건만 다이스 희생 완료로 전달하는지 검사한다.</summary>
public sealed class RawDaisFinishFormsTests
{
    /// <summary>실제 Host에 연결된 두 24와 다른 사건을 순회하고 저장한 다음 링크를 유지한다.</summary>
    [Fact]
    public void UsesActualHostAndSavedNext()
    {
        var pool = new RawSidPool(24000, false); var hash = new RawSquidHash(); byte[] spots = new byte[65536];
        OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        types[80].ConstructorAddress = OriginalConstructors.Address(OriginalEdition.Patch1078, 2);
        var unpop = new RawUnpop(pool, hash, spots); var factory = new RawSquidFactory(pool, types, false, unpop);
        factory.BindDiagnostics(new() { Assertion = (expression, file, line) => throw new InvalidOperationException($"{expression} {file}:{line}") });
        int altar = pool.Allocate(SidAllocation.Client); pool.RawSlot(altar).Clear(); pool.RawSlot(altar)[10] = 164;
        var kernel = new Kernel(); var clock = new SquidProcessState { CurrentProcessFormType = new UIntBox { Value = 80 } };
        var host = new SquidProcessHost(pool, types, kernel, new RawSquidDestroy(pool, unpop, types), clock);
        host.BindFormFactory(factory);
        Assert.NotNull(host.AddRegular(altar, 24, 1));
        Assert.NotNull(host.AddSharedRegular(altar, 23, 1));
        Assert.NotNull(host.AddSharedRegular(altar, 24, 1));
        int head = BinaryPrimitives.ReadUInt16LittleEndian(pool.Slot(altar)[6..]);
        Assert.Equal(24u, Assert.IsType<RegularProcess>(host.FromForm(head)).Event());
        ushort next = BinaryPrimitives.ReadUInt16LittleEndian(pool.Slot(head)[4..]);
        var completed = new List<int>();
        try
        {
            RawDaisFinishForms.Run(pool, host, 42, altar, () => 46, () => 61, sid =>
            {
                completed.Add(sid);
                if (completed.Count == 1) BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(head)[4..], 0);
            });
            Assert.Equal(new[] { 42, 42 }, completed);
            // 현재 일반 정기 TYPE이 첫 완료 뒤 바뀌면 다음 후보부터 그 값을 읽는다.
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(head)[4..], next);
            uint regularType = 46; completed.Clear();
            RawDaisFinishForms.Run(pool, host, 42, altar, () => regularType, () => 61, sid => { completed.Add(sid); regularType = 99; });
            Assert.Equal(new[] { 42 }, completed);
        }
        finally
        {
            // 실제 Kernel 정리가 원래 링크를 사용하는 동안 독립 입력을 복구한다.
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(head)[4..], next);
            kernel.DrainOwnedForShutdown();
        }
    }

    /// <summary>잘못된 process TYPE은 임의로 생략하지 않고 진단 경계에서 중단한다.</summary>
    [Fact]
    public void RejectsInvalidProcessType()
    {
        var pool = new RawSidPool(24000, false); var hash = new RawSquidHash();
        OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        var unpop = new RawUnpop(pool, hash, new byte[65536]);
        var host = new SquidProcessHost(pool, types, new Kernel(), new RawSquidDestroy(pool, unpop, types), new SquidProcessState());
        BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(5)[6..], 6); pool.RawSlot(6)[10] = 9;
        Assert.Throws<InvalidOperationException>(() => RawDaisFinishForms.Run(pool, host, 5, 5, () => 46, () => 61, null));
    }
}
