using Netstorm.Core.Original;
using Netstorm.Net;

// 일반 전투 Login의 옵션 장치를 실제 현재 TYPE/옵션/범위/사용표에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>Login 생성의 옵션 준비 부분이며 옵션 초기화·파생값 적용·로그인 완료를 합성하지 않는다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 실제 Native Session 수명에서 Login이 사용하는 옵션 본체다.</summary>
    private RawMissionBattleOptions? _generalBattleOptions;
    /// <summary>실제 생성된 옵션 본체만 빌리며 준비 전에는 거부한다.</summary>
    public RawMissionBattleOptions GeneralBattleOptions => _generalBattleOptions ?? throw new InvalidOperationException("일반 전투 Login 옵션 장치 미설치");

    /// <summary>현재 State7의 실제 준비된 Session에서 Zone 설치 전에 옵션 본체를 한 번 생성한다. 시각/난수/전역 값은 변경하지 않는다.</summary>
    public RawMissionBattleOptions PrepareGeneralBattleOptionDevices()
    {
        RequireGeneralBattleWorld();
        if (!_nativeLoaded || _generalBattleModulesPreparing || _generalBattleZoneStarted || _generalBattleRequest is null || _generalBattleOptions is not null
            || _campaignTransport is null || _campaignTransport.Transport.Role is not (CompositeTransportRole.LanHost or CompositeTransportRole.LanClient))
            throw new InvalidOperationException("일반 전투 Login 옵션의 실제 준비/수송/한 번 생성 계약");
        var state = new MissionBattleOptionState
        {
            Options = BattleOptions, Types = _surfaceStorage!.Types.Memory, TypeUse = GameAux.TypeUse,
            RangeTable = Gameplay.ManaRanges, SelectedType = () => GameAux.GeyserType,
            Range = new(() => Gameplay.ManaRadius, value => Gameplay.ManaRadius = value),
            RangeSquared = new(() => EnergyState.RadiusSquared, value => EnergyState.RadiusSquared = value), Value = GameAux.RefundPercentBox,
        };
        return _generalBattleOptions = new RawMissionBattleOptions(OriginalEdition.Patch1078, state);
    }
}
