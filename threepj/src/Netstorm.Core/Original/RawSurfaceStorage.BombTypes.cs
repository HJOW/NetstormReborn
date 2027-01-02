// RawSurfaceBomb.cpp의 실제 Native TYPE+1b8/+1c8 저장소를 최초 자산 owner에서 준비한다.
namespace Netstorm.Core.Original;

/// <summary>Session/World 교체에서 초기화하지 않는 주문 시전 시간·생성 개수의 공유 장기 owner다.</summary>
public sealed partial class RawSurfaceStorage
{
    /// <summary>현재188TYPE+1b8의 유일한 signedDWORD 배열이다.</summary>
    private readonly int[] _bombCastTimes = new int[188];
    /// <summary>실제 casttime 최초 읽기가 정상 복귀했는지 구분한다.</summary>
    private bool _bombCastTimesLoaded;
    /// <summary>현재188TYPE+1c8의 유일한 signedDWORD 배열이다.</summary>
    private readonly int[] _bombSpawns = new int[188];
    /// <summary>실제 spawns 최초 읽기가 정상 복귀했는지 구분한다.</summary>
    private bool _bombSpawnsLoaded;
    /// <summary>현재188TYPE+1cc의 실제 signed 효과 시간이며 Session 교체 때 보존한다.</summary>
    private readonly int[] _bombEffectTimes = new int[188];
    /// <summary>effecttime 최초 적재가 정상 반환했는지다.</summary>
    private bool _bombEffectTimesLoaded;

    /// <summary>첫 성공 때만 실제 casttime을 읽고 이후 같은 수정 가능한 현재188DWORD를 빌린다.</summary>
    public int[] BombCastTimes()
    {
        IRawSurfaceSpellAssetSource source = RequireBombTypeSource();
        if (!_bombCastTimesLoaded) { LoadBombTypeNumbers(source, "casttime", _bombCastTimes); _bombCastTimesLoaded = true; }
        return _bombCastTimes;
    }
    /// <summary>첫 성공 때만 실제 spawns를 읽고 이후 소환/후속 처리가 같은 현재188DWORD를 빌린다.</summary>
    public int[] BombSpawns()
    {
        IRawSurfaceSpellAssetSource source = RequireBombTypeSource();
        if (!_bombSpawnsLoaded) { LoadBombTypeNumbers(source, "spawns", _bombSpawns); _bombSpawnsLoaded = true; }
        return _bombSpawns;
    }
    /// <summary>실제 자산 effecttime을 최초 한 번 읽고 이후 같은 현재188DWORD를 빌린다.</summary>
    public int[] BombEffectTimes()
    {
        IRawSurfaceSpellAssetSource source = RequireBombTypeSource();
        if (!_bombEffectTimesLoaded) { LoadBombTypeNumbers(source, "effecttime", _bombEffectTimes); _bombEffectTimesLoaded = true; }
        return _bombEffectTimes;
    }
    /// <summary>Native PATCH/현재188TYPE와 명시 실제 정의 owner 없이 빈 표를 합성하지 않는다.</summary>
    private IRawSurfaceSpellAssetSource RequireBombTypeSource()
    {
        if (!UsesNativeTransmissionDevices() || Pool.Edition != OriginalEdition.Patch1078 || Types.Count != 188 || Source() is not IRawSurfaceSpellAssetSource source)
            throw new InvalidOperationException("장기 Bomb의 같은 실제 TYPE 정의 owner 미연결");
        return source;
    }
    /// <summary>실제 로딩 순서의 block+70에 유한/signed 범위 숫자를0방향 절삭한다. 실패 전 쓰기는 되돌리지 않는다.</summary>
    private static void LoadBombTypeNumbers(IRawSurfaceSpellAssetSource source, string property, int[] current)
    {
        IReadOnlyList<RiftTypeDefinition> definitions = source.Definitions ?? throw new InvalidOperationException("장기 Bomb의 실제 TYPE 정의 목록 미연결");
        // TYPE가 없는 process/BSS 구간은 그대로 두고 실제 파일의 속성만 한 번 읽는다.
        for (int block = 0; block < definitions.Count; block++)
        {
            double value = definitions[block].Number(property) ?? 0.0; int type = block + RiftTypeTable.FirstAssetTypeNumber;
            if (type >= current.Length || !double.IsFinite(value) || value < int.MinValue || value > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(source), "장기 Bomb 현재 " + property + " TYPE/정수 범위");
            current[type] = (int)value;
        }
    }
}
