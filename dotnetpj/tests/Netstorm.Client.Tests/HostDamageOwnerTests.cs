using System.Buffers.Binary;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 같은 실제 Session의 현재 피해 전역·Player AI 메모리와 반납을 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>기존 실제 물리 장면에서 피해 소유자 조립을 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 Native/typed 주소를 같이 읽으며 설치 때 Player/난수/모드를 쓰지 않는다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DamageOwnerSharesLiveGlobalsWithoutInitialization(bool native)
    {
        var (session, _, _) = WorldDeletionRootScene(sharedNative: native, bindPackets: false); byte[] before = session.PlayerRecords.ToArray(); uint random = session.Game.State(); List<string> logs = [];
        try
        {
            session.BuildDamageOwnerWorldDevices((group, text) => logs.Add($"{group}:{text}")); var priest = session.WorldPriestDamageState; var general = session.WorldGeneralDamageState; Assert.Same(priest, general.Levels); Assert.Equal(before, session.PlayerRecords); Assert.Equal(random, session.Game.State());
            session.GameAux.MissionSettings[2] = 0x80000000; Assert.True(priest.GetInvulnerable()); session.GameAux.MissionSettings[2] = 0; Assert.False(priest.GetInvulnerable()); session.WorldGlobals.MissionPost = true; Assert.True(priest.GetLevelCorrectionDisabled()); session.WorldGlobals.MissionPost = false; Assert.False(priest.GetLevelCorrectionDisabled()); session.Gameplay.Authority.Boss = false; Assert.False(priest.GetBoss()); session.Gameplay.Authority.Server = false; Assert.False(general.ServerRead!()); session.MissionPlayer.BattleOwner = 8; Assert.Equal(8, general.LocalOwnerRead!()); BinaryPrimitives.WriteInt32LittleEndian(session.PlayerRecords.AsSpan(8 * 180 + 0x78), -123); Assert.Equal(-123, general.PrimaryIslandRead!(8)); Assert.Throws<InvalidOperationException>(() => session.BuildDamageOwnerWorldDevices((_, _) => { }));
            session.NoticeWorldOwnerDamage(1, 20000, 20001); Assert.Empty(logs);
        }
        finally { session.ReleasePlayerRecordViews(); }
        Assert.Throws<ObjectDisposedException>(() => session.NoticeWorldOwnerDamage(1, 0, 0)); Assert.Throws<ObjectDisposedException>(() => session.WorldPriestDamageState); Assert.Throws<ObjectDisposedException>(() => session.WorldGeneralDamageState);
    }
    /// <summary>실제 Player AI 주소를 같은 소유 메모리의 hate/very 목록과 로그 본체로 전달한다.</summary>
    [Fact]
    public void DamageOwnerUsesActualAiListsAndCurrentLogSwitch()
    {
        var (session, types, _) = WorldDeletionRootScene(sharedNative: true, bindPackets: false); List<string> logs = []; List<uint> owned = [];
        try
        {
            session.BuildDamageOwnerWorldDevices((group, text) => logs.Add($"{group}:{text}")); uint brain = session.AiBrainMemory.Allocate(RawAiBrainConstructor.BytesCount); owned.Add(brain); byte[] body = session.AiBrainMemory.Bytes(brain);
            // 네 실제 목록의 같은 backing 저장소를 명시 입력으로 확보한다.
            foreach (int at in new[] { 0x360, 0x36c, 0x378, 0x384 })
            {
                uint block = session.AiBrainMemory.Allocate(12); owned.Add(block); BinaryPrimitives.WriteUInt32LittleEndian(body.AsSpan(at), block); BinaryPrimitives.WriteUInt32LittleEndian(body.AsSpan(at + 4), 3);
            }
            BinaryPrimitives.WriteUInt32LittleEndian(body.AsSpan(0xb00), 1); BinaryPrimitives.WriteInt32LittleEndian(body.AsSpan(0x260), 2); BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(2 * 180 + 0xb0), brain);
            PlayerWorldHooks world = session.BuildPlayerWorldHooks(); int victim = world.Create!(164, 2), attacker = world.Create!(128, 2); types[128].Name = "current cannon"; types[128].Flags2 &= ~0x100000u; BinaryPrimitives.WriteSingleLittleEndian(session.Pool.AllocatedBytes(attacker)[14..], 3.5f); BinaryPrimitives.WriteSingleLittleEndian(session.Pool.AllocatedBytes(attacker)[18..], -2.75f);
            session.NoticeWorldOwnerDamage(2, victim, attacker); Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x374))); Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x380))); uint hate = BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x36c)); Assert.Equal((uint)attacker, BinaryPrimitives.ReadUInt32LittleEndian(session.AiBrainMemory.Bytes(hate))); Assert.Contains(logs, text => text == "29:AI2: I hate current cannon at (3,-2)\n\n");
            int before = logs.Count; BinaryPrimitives.WriteUInt32LittleEndian(body.AsSpan(0xb00), 0); int secondAttacker = world.Create!(128, 2); session.NoticeWorldOwnerDamage(2, victim, secondAttacker); Assert.Equal(before, logs.Count); Assert.Equal(2u, BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan(0x374))); session.OwnerMode.Challenge = true; session.NoticeWorldOwnerDamage(99, 0, 0);
        }
        finally
        {
            BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(2 * 180 + 0xb0), 0);
            // 이 입력에서 명시 확보한 블록만 실제 소유자에게 반납한다.
            foreach (uint token in owned) session.AiBrainMemory.Free(token);
            session.ReleasePlayerRecordViews();
        }
    }
}
