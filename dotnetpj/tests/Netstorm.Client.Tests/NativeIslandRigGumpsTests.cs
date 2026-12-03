using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Gump;

// 종속 Form 순회와 원본 필터·파괴 중 진단을 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>섬 Rig의 실제 Gump 조회·표시·삭제 순서 검사다.</summary>
public sealed class NativeIslandRigGumpsTests
{
    /// <summary>지정 위치에 원본 WORD를 저장한다.</summary>
    private static void Word(byte[] raw, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(offset, 2), value);
    /// <summary>지정 위치에 원본 DWORD를 저장한다.</summary>
    private static void Dword(byte[] raw, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(offset, 4), value);

    /// <summary>Gump를 죽여 Form을 지워도 선저장한 다음 Form까지 선택한다.</summary>
    [Fact]
    public void DeletionUsesNextCapturedBeforeEffect()
    {
        var raw = new Dictionary<uint, byte[]> { [1] = new byte[50], [2] = new byte[50], [3] = new byte[50] };
        Word(raw[1], 6, 2); Word(raw[2], 4, 3); raw[2][10] = 1; raw[3][10] = 2; Dword(raw[2], 0x12, 100); Dword(raw[3], 0x12, 101);
        var calls = new List<uint>(); var node = new GumpCreateNode();
        var hooks = new NativeIslandRigGumpHooks
        {
            Raw = id => raw[id], Checking = () => false, Metamap = () => false, Boss = () => false,
            ExcludedType = () => 7, ProcessTypeEnd = () => 20, FindGump = _ => node,
            KillGump = id => { calls.Add(id); if (id == 100) { Word(raw[2], 4, 0); raw.Remove(2); } },
            Assertion = (_, _, _) => throw new InvalidOperationException(),
        };
        NativeIslandRigGumps.Apply(1, -1, hooks); Assert.Equal(new uint[] { 100, 101 }, calls);
    }

    /// <summary>종속 TYPE 필터와 현재 Gump의 비트만 갱신한다.</summary>
    [Fact]
    public void FiltersFormsAndUpdatesCurrentNode()
    {
        var raw = new Dictionary<uint, byte[]> { [1] = new byte[50] };
        ushort[] ids = [2, 3, 4, 5, 6]; byte[] types = [9, 15, 70, 7, 20];
        Word(raw[1], 6, ids[0]); var nodes = new Dictionary<uint, GumpCreateNode>();
        // 다섯 현재 Form을 연결하고 각 Gump를 별도로 준비한다.
        for (int i = 0; i < ids.Length; i++)
        {
            raw[ids[i]] = new byte[50]; raw[ids[i]][10] = types[i]; Dword(raw[ids[i]], 0x12, ids[i]);
            if (i + 1 < ids.Length) Word(raw[ids[i]], 4, ids[i + 1]);
            nodes[ids[i]] = new GumpCreateNode { Flags = 0x80 };
        }
        var hooks = new NativeIslandRigGumpHooks
        {
            Raw = id => raw[id], Checking = () => false, Metamap = () => false, Boss = () => false,
            ExcludedType = () => 7, ProcessTypeEnd = () => 20, FindGump = id => nodes[id],
            KillGump = _ => throw new InvalidOperationException(), Assertion = (_, _, _) => throw new InvalidOperationException(),
        };
        NativeIslandRigGumps.Apply(1, 1, hooks);
        Assert.Equal(0x81u, nodes[2].Flags); Assert.Equal(0x80u, nodes[3].Flags); Assert.Equal(0x80u, nodes[4].Flags);
        Assert.Equal(0x80u, nodes[5].Flags); Assert.Equal(0x81u, nodes[6].Flags);
        NativeIslandRigGumps.Apply(1, 0, hooks); Assert.Equal(0x80u, nodes[2].Flags); Assert.Equal(0x80u, nodes[6].Flags);
    }

    /// <summary>파괴 중 진단이 복귀하면 순회하며 손상된 순환은 거부한다.</summary>
    [Fact]
    public void ReturningDiagnosticContinuesAndCycleFails()
    {
        var owner = new byte[50]; var child = new byte[50]; owner[11] = 2; Word(owner, 6, 2); Word(child, 4, 2);
        var messages = new List<uint>();
        var hooks = new NativeIslandRigGumpHooks
        {
            Raw = id => id == 1 ? owner : child, Checking = () => true, Metamap = () => false, Boss = () => false,
            ExcludedType = () => 7, ProcessTypeEnd = () => 20, FindGump = _ => null, KillGump = _ => { },
            Assertion = (_, _, line) => messages.Add(line),
        };
        Assert.Throws<InvalidOperationException>(() => NativeIslandRigGumps.Apply(1, 1, hooks));
        Assert.Equal(new uint[] { 0x158 }, messages);
    }
}
