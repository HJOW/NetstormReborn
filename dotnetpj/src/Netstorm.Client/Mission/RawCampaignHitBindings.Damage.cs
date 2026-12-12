using System.Buffers.Binary;
using Netstorm.Core.Original;

// cpppj/src/client/RawCampaignHitBindings.cpp의 현재 가상98 통지/반환 분배를 같은 실제 몸체에 연결한다.
namespace Netstorm.Client.Mission;

/// <summary>같은 풀/현재 표·이미 조립된 일반/사제 피격과 특수 하위를 공유하는 캠페인 분배다.</summary>
public sealed partial class RawCampaignHitBindings
{
    /// <summary>현재 표적/공격자 raw의 같은 실제 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>불워크가 선택 위치에서 읽는 같은 현재 TYPE다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>제단/다이스가 현재 방향을 읽는 같은 프레임 표다.</summary>
    private readonly IReadOnlyList<RiftTypeFrames> _frames;
    /// <summary>기본/일반 피해가 같은 HP/권한/소유자/연소를 사용하는 실제 본체다.</summary>
    private readonly RawDamageableHit _generalDamage;
    /// <summary>같은 실제 사제 HP/의존 감시의 본체다.</summary>
    private readonly RawPriestDamage _priestDamage;
    /// <summary>실제 건설 Form/끝 시각/표시 하위의 함수 값 사본이다.</summary>
    private readonly VortexDamageHooks _vortex;

    /// <summary>현재 PATCH 물리와 이미 존재하는 같은 풀의 실제 본체만 빌리며 게임값을 초기화하지 않는다.</summary>
    public RawCampaignHitBindings(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames,
        RawDamageableHit generalDamage, RawPriestDamage priestDamage, VortexDamageHooks vortex)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(frames);
        ArgumentNullException.ThrowIfNull(generalDamage); ArgumentNullException.ThrowIfNull(priestDamage); ArgumentNullException.ThrowIfNull(vortex);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || frames.Count != 188
            || !ReferenceEquals(pool, generalDamage.Pool) || !ReferenceEquals(pool, priestDamage.Pool)) throw new ArgumentException("캠페인 피격의 같은 실제 PATCH Pool/표 필요", nameof(pool));
        Pool = pool; _types = types; _frames = frames; _generalDamage = generalDamage; _priestDamage = priestDamage;
        _vortex = new()
        {
            ConstructionType = vortex.ConstructionType, Find = vortex.Find, ResetEnd = vortex.ResetEnd, Refresh = vortex.Refresh,
            General = (victim, amount, owner, attacker) => _generalDamage.Hit(victim, amount, owner, attacker),
        };
    }
    /// <summary>현재 가상표의 실제 여섯 진입 주소만 찾고 미등록 주소는0으로 남긴다.</summary>
    private static uint Address(uint table)
    {
        // 첫 실제 대응을 고르고 TYPE 이름으로 주소를 추정하지 않는다.
        foreach (DamageableHitEntry entry in CampaignDamageVtables.Hits.Span)
            if (entry.Vtable == table) return entry.Address;
        return 0;
    }
    /// <summary>같은 원문4ad710의 방향11/12는 피해 없이1, 나머지는 같은 일반 몸체를 호출한다.</summary>
    private uint AltarHit(int victim, int amount, uint owner, int attacker)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(victim);
        if (raw[10] >= _frames.Count) throw new ArgumentOutOfRangeException(nameof(victim), "현재448b70 피해의TYPE 프레임 물리 부족");
        int direction = RawPathAnimation.Direction(_frames[raw[10]], BinaryPrimitives.ReadInt32LittleEndian(raw[36..]));
        if (direction is 11 or 12) return 1;
        return _generalDamage.Hit(victim, amount, owner, attacker) ? 1u : 0u;
    }
    /// <summary>기존 일반 피격 뒤에 특수 VT를 감싸고 원문 외곽 TYPE158 사제 관문을 마지막에 설치한다.</summary>
    public GunHitHooks DamageHooks(GunHitHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks); var result = hooks.Copy(); var fallback = result.Damage;
        Action<int, int, byte, int> general = _generalDamage.MakeDamageableGunHitCallback(CampaignDamageVtables.Hits,
            fallback is null ? null : (victim, amount, owner, attacker) => fallback(checked((ushort)victim), amount, owner, checked((ushort)attacker)));
        result.Damage = (victim, amount, owner, attacker) =>
        {
            // C++ MakePriestGunHitHooks의 외곽 TYPE 관문과 반환형 VT 분배는 서로 다른 실제 경로다.
            if (Pool.Slot(victim)[10] == 158) { _priestDamage.Hit(victim, amount, owner, attacker); return; }
            uint address = Address(BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(victim)));
            if (address == 0x4dba40) { RawSpecialDamage.Vortex(Pool, victim, amount, owner, attacker, _vortex); return; }
            if (address == 0x48ef20) { RawBulwarkHit.Run(Pool, _types, victim, amount, owner, attacker, GeneralHit); return; }
            if (address == 0x448b70) { AltarHit(victim, amount, owner, attacker); return; }
            general(victim, amount, owner, attacker);
        };
        return result;
    }
    /// <summary>불워크가 도달한 같은 실제 일반 피해의 bool 반환을 원문 DWORD0/1로 전달한다.</summary>
    private uint GeneralHit(int victim, int amount, uint owner, int attacker) => _generalDamage.Hit(victim, amount, owner, attacker) ? 1u : 0u;
    /// <summary>예약 피해(가상98)의 실제 여섯 몸체를 호출자가 준 소유자 그대로 분배한다.</summary>
    /// <param name="victim">피해자 부모 번호다.</param>
    /// <param name="amount">피해량이다.</param>
    /// <param name="owner">피해 원인의 현재 소유자 번호다(사건 count 상위 2바이트).</param>
    /// <param name="attacker">피해 원인의 현재 부모 번호다. 모르면 0이다.</param>
    /// <returns>살아 있으면 1, 파괴됐으면 0이다.</returns>
    /// <remarks>2026-12-13 2.037에서 R4-4 잔여 연결 Dais 자산 HP 분배용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 1558~31행의 asset regular hitPoints 조립이다.
    /// DamageResult의 가상표→주소 대응을 빌리되 소유자는 슬롯 조회가 아니라 호출자가 준 값을 그대로 쓴다.
    /// 제단은 cpp 자산 경로에 없으나 DN 대응표에 있어 DamageResult와 같이 AltarHit으로 처리한다.</remarks>
    public uint AssetHitResult(int victim, int amount, uint owner, int attacker)
    {
        if (attacker is < 0 or > 65535) throw new ArgumentOutOfRangeException(nameof(attacker), "예약 피해의 공격자 SID 범위 오류");
        return Address(BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(victim))) switch
        {
            0x4add10 => _generalDamage.BaseHit(victim, amount, owner, attacker) ? 1u : 0u,
            0x44c8e0 => GeneralHit(victim, amount, owner, attacker),
            0x494380 => _priestDamage.Hit(victim, amount, owner, attacker) ? 1u : 0u,
            0x4dba40 => RawSpecialDamage.Vortex(Pool, victim, amount, owner, attacker, _vortex) ? 1u : 0u,
            0x48ef20 => RawBulwarkHit.Run(Pool, _types, victim, amount, owner, attacker, GeneralHit),
            0x448b70 => AltarHit(victim, amount, owner, attacker),
            _ => throw new InvalidOperationException("현재target+98의 실제 반환형 피해 장치 미연결"),
        };
    }
    /// <summary>현재 target VT 뒤 현재 source ownerBYTE를 읽어 실제 반환형 여섯 몸체를 선택한다.</summary>
    public uint DamageResult(int victim, int amount, int attacker)
    {
        uint table = BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(victim)); byte owner = Pool.Slot(attacker)[34];
        return Address(table) switch
        {
            0x4add10 => _generalDamage.BaseHit(victim, amount, owner, attacker) ? 1u : 0u,
            0x44c8e0 => GeneralHit(victim, amount, owner, attacker),
            0x494380 => _priestDamage.Hit(victim, amount, owner, attacker) ? 1u : 0u,
            0x4dba40 => RawSpecialDamage.Vortex(Pool, victim, amount, owner, attacker, _vortex) ? 1u : 0u,
            0x48ef20 => RawBulwarkHit.Run(Pool, _types, victim, amount, owner, attacker, GeneralHit),
            0x448b70 => AltarHit(victim, amount, owner, attacker),
            _ => throw new InvalidOperationException("현재target+98의 실제 반환형 피해 장치 미연결"),
        };
    }
}
