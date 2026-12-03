using Netstorm.Core.Original;

// 메타 전투 슬롯의 실제 표면·카메라·지면과 음향을 한 번의 효과에 연결한다.
namespace Netstorm.Client;

/// <summary>0x22가 선택한 전투 슬롯의 지면 효과와 같은 위치의 음향이다.</summary>
public static class ClientMetaSlotEffects
{
    /// <summary>실제 현재 CS·Pool·snapshot·Session을 효과 호출 시점에 빌린다.</summary>
    public static void Explode(ClientChallengeGlobals challenge, ClientGameplayGlobals game, RawSurfaceStorage storage, uint battle, uint slot, Action<float, float, string> sound)
    {
        ClientMetaParticipantMove.Explode(challenge, unchecked((int)battle), unchecked((int)slot), game.Camera.Snapshot, new()
        {
            // DWORD SID의 실제 물리 범위만 검사하고 현재 슬롯을 빌린다.
            Raw = sid =>
            {
                if (sid > ushort.MaxValue || sid >= storage.Pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "메타 슬롯 효과의 실제 DWORD SID 물리 범위");
                _ = storage.Pool.Slot((int)sid);
                return storage.Pool.PhysicalMemory.Slice(checked((int)sid * storage.Pool.SlotStride), storage.Pool.SlotStride);
            },
            // 같은 현재 TYPE의 C 프레임과 SHP 포구를 원문 검사 뒤 조회한다.
            FirstFrame = type => unchecked((uint)NativeMetaSeatPosition.CurrentFirstFrame(storage, type)),
            Muzzle = (type, frame) => NativeMetaSeatPosition.CurrentMuzzle(storage, type, frame),
            Assertion = storage.AssertDisplay,
            // 실제 현재 Runtime을 지면 효과가 끝날 때까지 보유한다.
            Ground = (x, y) =>
            {
                var session = game.RequireSession(); using IDisposable pin = game.PinCurrentRuntime(session);
                session.EmitGroundGunImpact(x, y);
            },
            // 지면 효과 다음 같은 위치의 원문 음향을 고른다.
            Sound = (x, y) => (sound ?? throw new InvalidOperationException("메타 슬롯 효과의 실제 위치 음향 미연결"))(x, y, "explodeSlot.wav"),
        });
    }
}
