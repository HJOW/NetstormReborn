// 실제 Client의 같은 NoDamage DWORD와 현재 MissionPost를 피해 소비 위치에서 읽는다.
namespace Netstorm.Core.Original;

/// <summary>cpppj/o/RawPriestDamage.h의 현재 진단 뷰/미션 getter를 독립 값과 구별한다.</summary>
public sealed partial class PriestDamageState
{
    /// <summary>같은 실제55a48c를 읽는 값 복사된 비소유 뷰다.</summary>
    private RawCheckingFlag? _sharedInvulnerable;
    /// <summary>Native Client는 같은 NoDamage 주소를 빌리며 독립 입력은 기존 bool을 사용한다.</summary>
    public RawCheckingFlag? SharedInvulnerable
    {
        get => _sharedInvulnerable;
        set => _sharedInvulnerable = value is null ? null : new(value);
    }
    /// <summary>현재00594fa4를 선택 위치에서 읽으며 초기 값 사본으로 고정하지 않는다.</summary>
    public Func<bool>? LevelCorrectionDisabledRead { get; set; }
    /// <summary>현재 NoDamage DWORD의 비영 의미 또는 기존 독립 bool을 읽는다.</summary>
    public bool GetInvulnerable() => _sharedInvulnerable is { } current ? current.Read() != 0 : Invulnerable;
    /// <summary>현재 미션 보정 차단 또는 기존 독립 bool을 읽는다.</summary>
    public bool GetLevelCorrectionDisabled() => LevelCorrectionDisabledRead?.Invoke() ?? LevelCorrectionDisabled;
}
