using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 같은 실제 Native 장치의 힐/하드너·버스트와 현재 역할/반납 경계를 창 없이 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>기존 실제 상태 장면에 같은 세션의 힐 장치를 설치한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>제품의 첫 Client 자원 장치처럼 같은 게임 난수를 제공한다. 선택하지 않는 간헐천 경계는 예외로 남긴다.</summary>
    private static void PrepareHealingWorld(BombStatusContext scene)
    {
        HostSession session = scene.Session;
        scene.Surface.Storage.BindResourceDevices(new()
        {
            Random = () => session.Game, CarrierCheck = session.CheckCarrierPostPop,
            DamageableRegular = session.HandleDamageableResourceRegular, StartConstruction = session.StartResourceConstruction,
            Destroy = session.DestroyResourceObject, CarrierRegular = session.HandleCarrierResourceRegular,
            GeyserRegistration = (_, _) => throw new InvalidOperationException("힐 검사에서 예상 밖 간헐천 등록"),
        });
        session.BuildBombHealingWorldDevices();
    }
    /// <summary>현재 raw의 HP/프레임 DWORD를 원래 비트로 읽는다.</summary>
    private static uint HealingWord(HostSession session, int sid, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(sid)[offset..]);
    /// <summary>설치는 풀/Player/난수/시계/Kernel을 보존하고 같은 역할 owner를 한 번만 준비한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombHealingPreparationPreservesCurrentWorld()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStatusContext(); HostSession session = scene.Session;
        Assert.Throws<InvalidOperationException>(() => session.ApplyWorldBombHeal(0, 0));
        byte[] players = session.PlayerRecords.ToArray(); uint random = session.Game.State(), free = session.Pool.FreeCount; int kernel = session.Kernel.Size(); double now = session.ProcessTime.Value;
        PrepareHealingWorld(scene);
        Assert.Equal(players, session.PlayerRecords); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(kernel, session.Kernel.Size()); Assert.Equal(now, session.ProcessTime.Value);
        Assert.Equal(176u, session.WorldHealBurstType.Value); Assert.Equal(136u, session.WorldGunTargetState.SunFenceType);
        Assert.Throws<InvalidOperationException>(session.BuildBombHealingWorldDevices);
    }
    /// <summary>실제 사제의 HP 평균·상태/공간 재등록과 현재 효과 TYPE의 공장/Pop을 확인한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombHealUsesLiveHealthSpaceAndCurrentBurstRole()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStatusContext(); HostSession session = scene.Session; PrepareHealingWorld(scene); var actors = BombStatusActors(scene);
        int parent = session.BuildPlayerWorldHooks().Create!(116, 2), target = actors.Target;
        RawHp(session, target, 100); session.Pool.AllocatedBytes(target)[40] |= 0x30; int maximum = session.Reward.MaxHitPoints(target);
        Assert.Equal(scene.Types[158].Flags2 & 0x81574204u, session.MayTargetWorldBombHeal(target));
        session.ApplyWorldBombHeal(parent, target);
        Assert.Equal(unchecked((uint)((100 + maximum) / 2)), HealingWord(session, target, 26)); Assert.Equal(0, session.Pool.Slot(target)[40] & 0x30); Assert.Equal(0, session.Pool.Slot(target)[11] & 7);
        int effect = Enumerable.Range(1, session.Pool.Capacity - 1).Single(sid => session.Pool.Slot(sid)[10] == 176 && (session.Pool.Slot(sid)[11] & 7) == 0);
        Assert.Equal(0x502cf0u, HealingWord(session, effect, 0)); Assert.Equal((float)(50 - scene.Types[158].FootX * .5), BitConverter.UInt32BitsToSingle(HealingWord(session, effect, 14)));
        Assert.Equal((float)(60 - scene.Types[158].FootY * .5), BitConverter.UInt32BitsToSingle(HealingWord(session, effect, 18)));
        session.WorldHealBurstType.Value = 177; session.ApplyWorldBombHeal(parent, target);
        Assert.Contains(Enumerable.Range(1, session.Pool.Capacity - 1), sid => session.Pool.Slot(sid)[10] == 177 && (session.Pool.Slot(sid)[11] & 7) == 0);
        byte[] before = session.Pool.Slot(target).ToArray(); BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(parent)[12..], (ushort)target);
        session.ApplyWorldBombHeal(parent, target); Assert.Equal(before, session.Pool.Slot(target).ToArray());
    }
    /// <summary>힐의 GunTarget 역할과 실제 펜스 부모의 장기 역할은 서로 다른 현재 DWORD다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombHealKeepsDistinctCurrentFenceRoleOwners()
    {
        if (!OperatingSystem.IsWindows()) return;
        List<uint> lines = []; using var scene = new BombStatusContext((_, _, line) => lines.Add(line)); HostSession session = scene.Session; PrepareHealingWorld(scene);
        int parent = session.BuildPlayerWorldHooks().Create!(116, 2), target = session.BuildPlayerWorldHooks().Create!(136, 2); session.Pool.AllocatedBytes(target)[40] |= 1;
        session.Gameplay.AiDebug.Checking.Value = 1; session.GameAux.SunFenceTypeBox.Value = 0xffffff88; session.ApplyWorldBombHeal(parent, target); Assert.Equal(new uint[] { 0x60f }, lines);
        session.WorldGunTargetState.SunFenceType = 0xffffff88; session.GameAux.SunFenceTypeBox.Value = 136; session.ApplyWorldBombHeal(parent, target); Assert.Single(lines);
    }
    /// <summary>실제 다리의 현재 방향 강화 후보를 같은 게임 난수와 프레임 지정기에 연결한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombHardenerUsesActualFrameRandomAndFlare()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStatusContext(); HostSession session = scene.Session; PrepareHealingWorld(scene);
        int parent = session.BuildPlayerWorldHooks().Create!(119, 2), target = session.BuildPlayerWorldHooks().Create!(82, 2);
        int frame = unchecked((int)HealingWord(session, target, 36)), side = RawPathAnimation.Side(session.WorldFrames[82], frame);
        int[] candidates = session.WorldFrames[82].Codes.Select((code, index) => (code, index)).Where(item => item.code.Side == unchecked((byte)side) && item.code.Variant == (byte)'P' && (item.code.Flags & 0x40) != 0).Take(256).Select(item => item.index).ToArray();
        Assert.NotEmpty(candidates); var random = new GameRandom(session.Game.State()); int expected = candidates[(int)random.Next((uint)candidates.Length)];
        Assert.Equal(4u, session.MayTargetWorldBombHardener(target)); session.ApplyWorldBombHardener(parent, target);
        Assert.Equal(unchecked((uint)expected), HealingWord(session, target, 36));
        Assert.Contains(Enumerable.Range(1, session.Pool.Capacity - 1), sid => session.Pool.Slot(sid)[10] == 106 && (session.Pool.Slot(sid)[11] & 7) == 0);
        // 플레어도 실제 난수를 소비하므로 QA 제외 분기는 별도의 현재 난수/슬롯 불변으로 확인한다.
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(parent)[12..], (ushort)target); uint before = session.Game.State(); byte[] raw = session.Pool.Slot(target).ToArray();
        session.ApplyWorldBombHardener(parent, target); Assert.Equal(before, session.Game.State()); Assert.Equal(raw, session.Pool.Slot(target).ToArray());
    }
    /// <summary>현재 세 효과 VT의 정기는 사건 번호와 무관하게 실제 프레임을 전진시키고 종료 시 실제 삭제한다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(174)]
    [InlineData(176)]
    [InlineData(177)]
    public void NativeBombBurstRoutesActualFramesAndDestruction(int type)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStatusContext(); HostSession session = scene.Session; PrepareHealingWorld(scene);
        int sid = session.BuildPlayerWorldHooks().Create!((uint)type, 2); session.PopWorldObject(sid, 50, 60, 0);
        RegularHandler handler = session.PlayerProcesses.Regular()!; float payload = BitConverter.UInt32BitsToSingle(0x7fc12345); uint frame = HealingWord(session, sid, 36);
        Assert.Equal(0x7fc12345u, BitConverter.SingleToUInt32Bits(handler(sid, 0xffffffff, 0, payload))); Assert.Equal(frame + 1, HealingWord(session, sid, 36));
        if (type == 174) BinaryPrimitives.WriteUInt32LittleEndian(session.Pool.AllocatedBytes(sid)[36..], 0);
        Assert.Equal(-1, handler(sid, 999, (uint)(session.WorldFrames[type].Run((byte)'A').Count - 1), .05f)); Assert.Equal(1, session.Pool.Slot(sid)[11] & 1);
    }
    /// <summary>Host/Player 반납 뒤 저장해 둔 정기와 공개 효과가 첫 쓰기/난수 소비 전에 거부된다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(false)]
    [InlineData(true)]
    public void NativeBombHealingRejectsRetiredWorld(bool players)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStatusContext(); HostSession session = scene.Session; PrepareHealingWorld(scene); var actors = BombStatusActors(scene);
        RegularHandler handler = session.PlayerProcesses.Regular()!; if (players) session.ReleasePlayerRecordViews(); else session.ReleasePlayerProcesses();
        byte[] raw = session.Pool.Slot(actors.Target).ToArray(); uint random = session.Game.State();
        Assert.Throws<ObjectDisposedException>(() => session.ApplyWorldBombHeal(actors.Invisible, actors.Target)); Assert.Throws<ObjectDisposedException>(() => session.ApplyWorldBombHardener(actors.Invisible, actors.Target)); Assert.Throws<ObjectDisposedException>(() => handler(actors.Target, 0, 0, 0));
        Assert.Equal(raw, session.Pool.Slot(actors.Target).ToArray()); Assert.Equal(random, session.Game.State());
    }
}
