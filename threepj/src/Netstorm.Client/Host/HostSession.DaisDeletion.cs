using Netstorm.Core.Original;

// 다이스·제단 고유 삭제를 같은 세션의 실제 의식·공간·Damageable에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>장기 가상 삭제 분배기가 빌리는 현재 다이스·제단 삭제 몸체다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 장기 풀의 실제 피해 삭제 저장소만 반환한다.</summary>
    private RawSurfaceStorage CurrentDaisDeletionStorage()
    {
        RequireWorldEffectLifetime();
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("다이스 삭제의 실제 Surface 미연결");
        if (!storage.UsesNativeTransmissionDevices() || !ReferenceEquals(storage.Pool, Pool))
            throw new InvalidOperationException("다이스 삭제의 같은 Native 풀 필요");
        return storage;
    }

    /// <summary>제단 전처리를 현재 다이스 검색·가상 삭제·공통 Damageable에 연결한다.</summary>
    public void RunNativeAltarPreDestroy(int altar, uint flags)
    {
        RawSurfaceStorage storage = CurrentDaisDeletionStorage();
        RawDaisRegular dais = _daisRegular ?? throw new InvalidOperationException("제단 삭제의 다이스 본체 미연결");
        var body = new RawDaisDeletion(Pool, storage.Hash, storage.Types, storage.NeighborsExecutor(), new()
        {
            FindDais = dais.FindDaisAt, Boss = () => Gameplay.Authority.Boss,
            RuneType = () => GameAux.RuneTypeBox.Value, Destroy = DestroyWorldObject,
            Pre = (sid, value) => storage.DamageablePre().PreDestroy(sid, value),
        });
        body.AltarPre(altar, flags);
    }

    /// <summary>다이스 전처리의 제단 24·사제 중지·제단 삭제와 실제 공통 부모를 연결한다.</summary>
    public void RunNativeDaisPreDestroy(int sid, uint flags)
    {
        RawSurfaceStorage storage = CurrentDaisDeletionStorage();
        RawDaisRegular dais = _daisRegular ?? throw new InvalidOperationException("다이스 삭제의 현재 의식 본체 미연결");
        var body = new RawDaisPreDestroy(Pool, storage.Hash, storage.Types, storage.NeighborsExecutor(), new()
        {
            FindAltar = dais.FindAltarAt,
            FinishForms = (parent, altar) =>
            {
                if (altar <= 0 || altar >= Pool.Capacity) throw new InvalidOperationException("다이스 희생 삭제의 제단 프로세스 부모 누락");
                RawDaisFinishForms.Run(Pool, PlayerProcesses, parent, altar, () => GameAux.RegularProcessTypeBox.Value,
                    () => GameAux.SharedRegularProcessTypeBox.Value, dais.FinishSacrifice);
            },
            FindPriest = TempleRitual.FindStrongOwnedPriest, StopPriest = dais.StopPriestRitual,
            AltarType = () => GameAux.AltarTypeBox.Value, Destroy = DestroyWorldObject,
            RefreshOwner = RefreshPriestParticipation,
            Pre = (parent, value) => storage.DamageablePre().PreDestroy(parent, value),
        });
        body.PreDestroy(sid, flags);
    }

    /// <summary>같은 현재 Player 기록을 빌려 다이스 SID 쌍을 정리하고 실제 Damageable 후처리로 보낸다.</summary>
    public void RunNativeDaisPostDestroy(int sid, uint flags)
    {
        RawSurfaceStorage storage = CurrentDaisDeletionStorage();
        RawDaisPostDestroy.Run(Pool, sid, flags, new()
        {
            Players = () => { RequireWorldEffectLifetime(); return new PlayerRecordAccess(this, PlayerRecords); },
            Post = (parent, value) => storage.DamageablePost().PostDestroy(parent, value),
        });
    }
}
