using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Host; // 튜토리얼 1이 현재 세션의 실제 자료를 읽도록 연결한다.

/// <summary>현재 세션의 튜토리얼 단계 판정기를 조립한다.</summary>
public sealed partial class HostSession
{
    /// <summary>원본 고향 보기 입력 명령이다.</summary>
    private const uint TutorialHomeCommand = 0x020000ae;
    /// <summary>원본 회수 입력 명령이다.</summary>
    private const uint TutorialReclaimCommand = 0x02000008;

    /// <summary>현재 World의 목록·장부·Player·그래프·SP와 같은 게이트를 빌려 튜토리얼 1 판정기를 만든다.</summary>
    /// <param name="gate">현재 미션의 공통 프레임과 같은 게이트다.</param>
    public TutorialOne MakeTutorialOne(MissionFrameGate gate)
    {
        ArgumentNullException.ThrowIfNull(gate);
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("튜토리얼 1의 실제 표면 미설치");
        RawPlayerPlacementAnchor anchor = _motionAnchor ?? throw new InvalidOperationException("튜토리얼 1의 실제 그래프 미설치");
        if (PlayerRecordViewsReleased || !ReferenceEquals(storage.Pool, Pool) || !ReferenceEquals(storage.TotalMade, TotalMade))
            throw new InvalidOperationException("튜토리얼 1의 실제 세션 수명 또는 장부 불일치");
        var totals = new TotalMade(storage.Types, TotalMade, Gameplay.ProductionRestrictions);
        // 반납이나 새 장치 교체 뒤 이전 판정기가 기존 표면을 사용하지 않도록 한다.
        void RequireCurrent()
        {
            if (PlayerRecordViewsReleased) throw new ObjectDisposedException(nameof(HostSession), "튜토리얼 1 Player 뷰 반납");
            if (!ReferenceEquals(_surfaceStorage, storage) || !ReferenceEquals(_motionAnchor, anchor))
                throw new InvalidOperationException("튜토리얼 1의 실제 World 장치 반납");
        }
        var state = new TutorialOneState
        {
            Stage = () => { RequireCurrent(); return gate.State.Stage; },
            CurrentLocalPlayer = () => { RequireCurrent(); return MissionPlayer.BattleOwner; },
            CurrentBattleShown = () => { RequireCurrent(); return MissionPlayer.PlayerKnown; },
            HomeCommand = TutorialHomeCommand, ReclaimCommand = TutorialReclaimCommand
        };
        return new TutorialOne(state, new RecentGeyserList(storage.RecentGeysers), new()
        {
            BuiltForGenus = genus => { RequireCurrent(); return totals.BuiltForGenus(genus); },
            GraphFor = sid => { RequireCurrent(); return anchor.GraphFor(sid); },
            Money = owner => { RequireCurrent(); return BitConverter.UInt32BitsToSingle(Sp.Get(owner)); },
            Advance = () => { RequireCurrent(); _ = gate.Advance(); },
            SpawnGeysers = () => { RequireCurrent(); GenerateLocalGeysers(); },
            TempleOf = owner => { RequireCurrent(); return BinaryPrimitives.ReadUInt32LittleEndian(PlayerRecords.AsSpan(checked((int)owner * 180 + 0x7c), 4)); }
        });
    }
}
