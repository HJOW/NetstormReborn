using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Host; // 튜토리얼 2에 현재 세션의 실제 옵션과 생산 장치를 제공한다.

/// <summary>튜토리얼 2가 현재 화면에서 빌리는 시계·선택·안내다.</summary>
public sealed class HostTutorialTwoUi
{
    /// <summary>현재 게임 시각이다.</summary>
    public required Func<double> GameSeconds { get; init; }
    /// <summary>현재 선택 SID를 조회한다.</summary>
    public required Func<uint> Selected { get; init; }
    /// <summary>원본 선택 초기화를 실행한다.</summary>
    public required Action ResetSelection { get; init; }
    /// <summary>원본 후속 선택 해제를 실행한다.</summary>
    public required Action ClearSelection { get; init; }
    /// <summary>현재 미션 안내를 표시한다.</summary>
    public required Func<string, bool> Tell { get; init; }
    /// <summary>표시 뒤 현재 일시 팝업을 닫는다.</summary>
    public required Action CloseTransient { get; init; }
}

/// <summary>튜토리얼 2의 실제 세션 판정기를 조립한다.</summary>
public sealed partial class HostSession
{
    /// <summary>보호판 현재 선 워크샾 TYPE의 초기값이다.</summary>
    private const uint TutorialWorkshopType = 85;
    /// <summary>보호판 현재 선 디스크 발사기 TYPE의 초기값이다.</summary>
    private const uint TutorialArcherType = 71;
    /// <summary>보호판 회수 완료 입력 명령이다.</summary>
    private const uint TutorialSalvageCommand = 0x0200005d;

    /// <summary>같은 실제 월드·옵션·생산과 게이트에 현재 화면을 연결한다.</summary>
    /// <param name="gate">현재 미션의 공통 프레임 게이트다.</param>
    /// <param name="ui">같은 화면의 시계·선택·안내다.</param>
    public TutorialTwo MakeTutorialTwo(MissionFrameGate gate, HostTutorialTwoUi ui)
    {
        ArgumentNullException.ThrowIfNull(gate); ArgumentNullException.ThrowIfNull(ui);
        if (ui.GameSeconds is null || ui.Selected is null || ui.ResetSelection is null || ui.ClearSelection is null || ui.Tell is null || ui.CloseTransient is null)
            throw new ArgumentException("튜토리얼 2의 실제 화면 장치 누락", nameof(ui));
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("튜토리얼 2의 실제 표면 미설치");
        if (PlayerRecordViewsReleased || !ReferenceEquals(storage.Pool, Pool) || !ReferenceEquals(storage.TotalMade, TotalMade))
            throw new InvalidOperationException("튜토리얼 2의 실제 세션 수명 또는 장부 불일치");
        var totals = new TotalMade(storage.Types, TotalMade, Gameplay.ProductionRestrictions);
        // 판정기가 빌린 세션의 Player와 표면 수명을 매 효과 위치에서 확인한다.
        void RequireCurrent()
        {
            if (PlayerRecordViewsReleased) throw new ObjectDisposedException(nameof(HostSession), "튜토리얼 2 Player 뷰 반납");
            if (!ReferenceEquals(_surfaceStorage, storage)) throw new InvalidOperationException("튜토리얼 2의 실제 표면 반납");
        }
        return new TutorialTwo(Pool, storage.Types, totals, gate, new()
        {
            BattleOptions = BattleOptions, DenySalvage = Gameplay.DenySalvageBox, RequireCurrent = RequireCurrent,
            WorkshopType = () => { RequireCurrent(); return TutorialWorkshopType; },
            ArcherType = () => { RequireCurrent(); return TutorialArcherType; },
            SalvageCommand = () => { RequireCurrent(); return TutorialSalvageCommand; }
        }, new()
        {
            GameSeconds = () => { RequireCurrent(); return ui.GameSeconds(); },
            RefreshEnergyRange = () =>
            {
                RequireCurrent(); RawMissionBattleOptions.UpdateSupplyRange(BattleOptions, Gameplay.ManaRanges,
                    new FloatBox(() => Gameplay.ManaRadius, value => Gameplay.ManaRadius = value),
                    new FloatBox(() => EnergyState.RadiusSquared, value => EnergyState.RadiusSquared = value));
            },
            Selected = () => { RequireCurrent(); return ui.Selected(); },
            ProductionContains = type => { RequireCurrent(); return WorldProduction.Contains(type); },
            ResetSelection = () => { RequireCurrent(); ui.ResetSelection(); }, ClearSelection = () => { RequireCurrent(); ui.ClearSelection(); },
            Tell = name => { RequireCurrent(); return ui.Tell(name); }, CloseTransient = () => { RequireCurrent(); ui.CloseTransient(); }
        });
    }
}
