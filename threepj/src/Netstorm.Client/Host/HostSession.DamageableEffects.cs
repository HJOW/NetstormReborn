using System.Buffers.Binary;
using Netstorm.Core.Original;

// 현재 피해 삭제가 기존 실제 파편·anim·사제·섬 정리 모듈을 호출하게 한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignSession ConnectDamageable의 실제 큰 효과와 사제 전처리 조립이다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 장기 Damageable 전처리를 사제 파생 삭제에 한 번 연결한다.</summary>
    public void BindNativeDamageableWorld()
    {
        RequireWorldEffectLifetime();
        var storage = _surfaceStorage ?? throw new InvalidOperationException("피해 삭제의 실제 장기 Surface 미연결");
        if (!storage.UsesNativeTransmissionDevices()) throw new InvalidOperationException("피해 삭제의 실제 Native 장치 미연결");
        PriestWorld.BindDamageable(storage.DamageablePre());
    }

    /// <summary>실제 공통 파편 시스템에 원문 붕괴 종류를 생성한다. 확보 실패만 기존 null 반환을 따른다.</summary>
    public void EmitDamageableCollapse(int sid)
    {
        RequireWorldEffectLifetime(); _ = AddWorldShrapnel(sid, ShrapnelKind.Collapse);
    }

    /// <summary>현재 억제/Kernel 한도 안에서는 발자국 중심 anim B를 만들고 이후 실제 폭발 파편을 생성한다.</summary>
    public void EmitDamageableExplosion(int sid)
    {
        RequireWorldEffectLifetime(); GunImpactState impact = WorldGunImpactState;
        if (impact.CurrentSuppressedTime == 0 && impact.Suppressed == 0 && Kernel.Size() < 30001)
        {
            ReadOnlySpan<byte> raw = Pool.Slot(sid);
            var types = _terrainPopTypes ?? throw new InvalidOperationException("폭발 효과의 실제 현재 TYPE 미연결");
            if (raw[10] >= types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "폭발 효과의 현재 타입 범위");
            float x = BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), y = BinaryPrimitives.ReadSingleLittleEndian(raw[18..]);
            float foot = (float)types[raw[10]].FootX;
            EmitGunImpact((float)((double)x - (double)foot * .5), y, 1, BitConverter.UInt32BitsToSingle(0x3d23d70a));
        }
        _ = AddWorldShrapnel(sid, ShrapnelKind.Explosion);
    }

    /// <summary>같은 실제 사제 생성기에 원문 현재 좌표·타입·WORD 전체를 전달한다.</summary>
    public void SpawnReleasedPriest(float x, float y, uint type, ushort word)
    {
        RequireWorldEffectLifetime(); _worldConstructionConfirmOwner?.RefreshPriestPlacement(); PriestWorld.Spawn.Spawn(x, y, type, word);
    }
}
