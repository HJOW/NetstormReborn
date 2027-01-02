using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Host; // 튜토리얼 3~6에 현재 세션의 실제 자료를 읽도록 연결한다.

/// <summary>튜토리얼 3~6이 현재 화면에서 빌리는 시계·선택·안내다.</summary>
public sealed class HostTutorialLaterUi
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

/// <summary>튜토리얼 3~6의 실제 세션 판정기를 조립한다.</summary>
public sealed partial class HostSession
{
    /// <summary>실제 사거리 표시 사건 토큰이다. 근거: cpppj RawCampaignSession.cpp 3077행의 PATCH005429c4 초기 수입 명령이다.</summary>
    private const uint TutorialRangeCommand = 0x020000b4;
    /// <summary>실제 배치 완료 사건 토큰이다. 근거: cpppj RawCampaignAssetBindings.h 19행의 두 PE 초기값 030000b0이다.</summary>
    private const uint TutorialPlacedCommand = 0x030000b0;
    /// <summary>실제 내용물 통지 사건 토큰이다. 근거: cpppj RawCampaignSession.cpp 721행의 5429b8 실제 큐 사건이다.</summary>
    private const uint TutorialContainedCommand = 0x030000b1;
    /// <summary>실제 기술 이전 사건 토큰이다. 근거: cpppj RawCampaignSession.cpp 721행의 5429c8 실제 큐 사건이다.</summary>
    private const uint TutorialTechnologyCommand = 0x020000b5;
    /// <summary>실제 포획 사건 토큰이다. 근거: cpppj RawCampaignSession.cpp 721행의 542a50 실제 큐 사건이다.</summary>
    private const uint TutorialCaptureCommand = 0x020000d7;
    /// <summary>실제 상승 사건 토큰이다. 근거: cpppj RawCampaignSession.cpp 721행의 542a70 실제 큐 사건이다.</summary>
    private const uint TutorialAscendCommand = 0x020000df;

    /// <summary>같은 실제 월드·옵션·생산과 게이트에 현재 화면을 연결한다.</summary>
    /// <param name="gate">현재 미션의 공통 프레임 게이트다.</param>
    /// <param name="ui">같은 화면의 시계·선택·안내다.</param>
    public TutorialLater MakeTutorialLater(MissionFrameGate gate, HostTutorialLaterUi ui)
    {
        ArgumentNullException.ThrowIfNull(gate); ArgumentNullException.ThrowIfNull(ui);
        if (ui.GameSeconds is null || ui.Selected is null || ui.ResetSelection is null || ui.ClearSelection is null || ui.Tell is null || ui.CloseTransient is null)
            throw new ArgumentException("튜토리얼 3~6의 실제 화면 장치 누락", nameof(ui));
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("튜토리얼 3~6의 실제 표면 미설치");
        RawPlayerPlacementAnchor anchor = _motionAnchor ?? throw new InvalidOperationException("튜토리얼 3~6의 실제 그래프 미설치");
        if (PlayerRecordViewsReleased || !ReferenceEquals(storage.Pool, Pool) || !ReferenceEquals(storage.TotalMade, TotalMade))
            throw new InvalidOperationException("튜토리얼 3~6의 실제 세션 수명 또는 장부 불일치");
        var totals = new TotalMade(storage.Types, TotalMade, Gameplay.ProductionRestrictions);
        // 판정기가 빌린 세션의 Player와 표면 수명을 매 효과 위치에서 확인한다.
        void RequireCurrent()
        {
            if (PlayerRecordViewsReleased) throw new ObjectDisposedException(nameof(HostSession), "튜토리얼 3~6 Player 뷰 반납");
            if (!ReferenceEquals(_surfaceStorage, storage) || !ReferenceEquals(_motionAnchor, anchor))
                throw new InvalidOperationException("튜토리얼 3~6의 실제 World 장치 반납");
        }
        return new TutorialLater(Pool, storage.Types, PlayerRecords, totals, gate, new MissionStartState(), new()
        {
            BattleOptions = BattleOptions, LocalOwner = () => { RequireCurrent(); return MissionPlayer.BattleOwner; },
            Type = address => { RequireCurrent(); return TutorialLater.TypeGlobals[address]; },
            RangeCommand = () => TutorialRangeCommand, PlacedCommand = () => TutorialPlacedCommand, ContainedCommand = () => TutorialContainedCommand,
            TechnologyCommand = () => TutorialTechnologyCommand, CaptureCommand = () => TutorialCaptureCommand, AscendCommand = () => TutorialAscendCommand
        }, new()
        {
            FindPriest = player => { RequireCurrent(); return FindPriestParticipation(player); },
            GraphFor = sid => { RequireCurrent(); return anchor.GraphFor(sid); },
            ProductionContains = type => { RequireCurrent(); return WorldProduction.Contains(type); },
            IndicateTechnology = type => { RequireCurrent(); IndicateTechnology(type); },
            RegionFor = (x, y) => { RequireCurrent(); return ExistingFortRegionAt(x, y); },
            Nearby = (x, y, mask) => { RequireCurrent(); return unchecked((uint)storage.DamageablePost().GenusAt(x, y, mask)); },
            PriestCaptured = sid =>
            {
                RequireCurrent();
                uint owner = sid == 0 || sid >= (uint)Pool.Capacity ? 0u : Pool.Slot((int)sid)[34];
                return AiPriestCaptured(owner);
            },
            GameSeconds = () => { RequireCurrent(); return ui.GameSeconds(); },
            Selected = () => { RequireCurrent(); return ui.Selected(); },
            ResetSelection = () => { RequireCurrent(); ui.ResetSelection(); }, ClearSelection = () => { RequireCurrent(); ui.ClearSelection(); },
            Tell = name => { RequireCurrent(); return ui.Tell(name); }, CloseTransientGumps = () => { RequireCurrent(); ui.CloseTransient(); }
        });
    }
}
