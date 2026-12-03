using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 슬롯 효과의 현재 Session과 포구·음향 결합을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>메타 슬롯 효과의 실제 지면·음향 장치 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 snapshot의 포구를 지면 효과에 먼저 전달하고 Runtime 반납 뒤 같은 위치의 소리를 낸다.</summary>
    [Fact]
    public void MetaSlotEffectUsesActualCurrentGroundAndSound()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true, bindPackets: false, actualTransmission: true);
        var game = surface.Gameplay; var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare());
        var calls = new List<string>(); float groundX = 0, groundY = 0;
        session.BuildWorldDeletionRootDevices();
        session.BuildGunImpactDevices((x, y) => { Assert.True(game.RuntimeCallActive(session)); groundX = x; groundY = y; calls.Add("지면"); });
        session.WorldLoginEnd.Value = 17.25; RawCameraView.Initialize(game.Camera.Snapshot);
        using (var runtime = HostMissionRuntime.Create(session, surface.Storage, []))
        {
            int sid = surface.Storage.CreateAsset(challenge.BattleType, 2); Assert.NotEqual(0, sid);
            Span<byte> raw = surface.Storage.Pool.AllocatedBytes(sid); BinaryPrimitives.WriteSingleLittleEndian(raw.Slice(0xe, 4), 50);
            BinaryPrimitives.WriteSingleLittleEndian(raw.Slice(0x12, 4), 50);
            Memory<byte> battle = challenge.Battle(2); battle.Span[0] = 1; BinaryPrimitives.WriteUInt32LittleEndian(battle.Span.Slice(0x20, 4), (uint)sid);
            int frame = surface.Storage.Frames[checked((int)challenge.BattleType)].Run((byte)'C').First + 4;
            var header = surface.Storage.Shapes[checked((int)challenge.BattleType)].Frames[frame];
            float expectedX = (float)(50.0 + header.MuzzleX / 16.0), expectedY = (float)(50.0 + header.MuzzleY / 11.0);
            ClientMetaSlotEffects.Explode(challenge, game, surface.Storage, 2, 0, (x, y, name) =>
            {
                Assert.False(game.RuntimeCallActive(session)); Assert.Equal("explodeSlot.wav", name);
                Assert.Equal(expectedX, x); Assert.Equal(expectedY, y); calls.Add("음향");
            });
            Assert.Equal(expectedX, groundX); Assert.Equal(expectedY, groundY); Assert.Equal(new[] { "지면", "음향" }, calls);
            session.DestroyWorldObject(sid, 0);
        }
        session.ReleasePlayerRecordViews();
    }
}
