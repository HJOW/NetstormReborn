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

    /// <summary>현재 전투 옵션의 파생값(공급 반경·간헐천 기본량·환불 비율)을 월드 적재 전에 실제 전역에 적용한다.</summary>
    /// <remarks>
    /// 사용법: 단일 미션·데모·스커미시가 옵션을 초기화한 뒤 월드를 적재하기 직전에 한 번 부른다.
    /// 원문은 단일 미션도 자기 자신에게 로그인하며 0x67 전투 옵션을 받아(RawMissionLogin::ReceiveDirect → ReceiveStateBattleOptions)
    /// 요새·월드 적재보다 먼저 이 세 값을 정한다. DN 단일 미션은 로그인 앞부분을 거치지 않아 공급 반경 22·간헐천 2000·환불 25%인
    /// 초기값으로 진행했다. 원문 값은 30·3000(난이도 적용)·50%다. 2026-12-25 2.468에서 추가했다.
    /// </remarks>
    public void ApplyMissionBattleOptions()
    {
        var types = (_surfaceStorage ?? throw new InvalidOperationException("전투 옵션 적용의 실제 표면 저장소 미연결")).Types.Memory;
        // 원문 수신 순서대로 공급 반경, 간헐천 기본량, 환불 비율을 쓴다
        RawMissionBattleOptions.UpdateSupplyRange(BattleOptions, Gameplay.ManaRanges,
            new(() => Gameplay.ManaRadius, value => Gameplay.ManaRadius = value),
            new(() => EnergyState.RadiusSquared, value => EnergyState.RadiusSquared = value));
        int original = RawMissionBattleOptions.OptionTypeCost(BattleOptions);
        uint type = GameAux.GeyserType;
        if (type >= (uint)types.Length) throw new InvalidOperationException("전투 옵션 적용의 실제 간헐천 TYPE 미확정");
        types.Span[(int)type].Cost = Gameplay.DifficultyGeyserCapacity?.Invoke(original) ?? original;
        GameAux.RefundPercent = RawMissionBattleOptions.OptionRefundPercent(BattleOptions);
    }
}
