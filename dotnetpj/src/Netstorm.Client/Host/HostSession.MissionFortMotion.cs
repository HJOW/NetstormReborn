using Netstorm.Assets;
using Netstorm.Core.Original;

// 미션 Fort 로그인 뒤 게임 모듈 적재의 운동 본체를 두는 네임스페이스다. 2026-12-08 1.936에서 R6 SL-9 (d)용으로 추가했다.
namespace Netstorm.Client.Host;

/// <summary>미션 로그인 체인 뒤 `Load`의 Motion 본체를 잇는 세션 부분이다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 세션의 섬·기준점·프레임으로 실제 운동 부모를 한 번 설치한다.</summary>
    /// <param name="definitions">같은 순서의 실제 자산 정의다. 경로 Metadata의 속도·회전·기본 프레임을 읽는다.</param>
    /// <param name="effects">실제 하위 장치 묶음이다. 호출자가 실제 Game 장치를 공급한다.</param>
    /// <returns>같은 실제 Pool/시계/공간의 시작 본체다. 입력이 없으면 게임 효과를 내지 않는다.</returns>
    /// <remarks>2026-12-08 1.936에서 추가했다. 근거: cpppj `src/client/RawCampaignSession.cpp` 3789~3790행의 `ConnectMotion` 조립과
    /// `BuildMotionRootDevices`(1.035)의 섬·기준점·프레임 묶음이다. 정리 예약·의식은 호출자 묶음을 쓰고,
    /// 게임 효과(회피·건설 도착·의식 목표점)는 호출자·R6에서 잇는다.
    /// 적재 `Load`의 Motion 몸체는 이 설치 뒤에 잇는다.</remarks>
    public RawPathStart BuildMissionFortMotionDevices(IReadOnlyList<RiftTypeDefinition> definitions, HostMotionEffects effects)
    {
        // 묶음 인자가 없으면 운동 부모를 설치하지 않는다
        ArgumentNullException.ThrowIfNull(definitions);
        ArgumentNullException.ThrowIfNull(effects);
        RawIslandRuntime islands = TerrainBinding?.Islands ?? throw new InvalidOperationException("미션 운동 설치 전 지형 바인딩 미연결");
        IReadOnlyList<OriginalTypeRecord> types = FixedPacketNeed(_terrainPopTypes);
        var anchor = new RawPlayerPlacementAnchor(Pool, types, FixedPacketNeed(_terrainHash).BorrowEntries(0), TerrainBookkeeping, SidLists.Outposts, ProductionFinder, new PlayerPlacementAnchorState { GraphReady = _worldGraph is not null ? 1u : 0u, FenceType = 90, WindArcherType = 140 });
        // 월드 프레임 순서대로 타입별 프레임 표를 만든다
        PriestPlainCanonType[] frames = WorldFrames.Select((frames, index) => new PriestPlainCanonType { Frames = frames, DefaultFrame = index < 70 || index - 70 >= definitions.Count ? 0 : definitions[index - 70].SpecialFrames.DefaultFrame }).ToArray();
        RawPathStart starter = BuildMotionWorldDevices(islands, anchor, frames, new HostMotionState(), effects);
        BuildCarrierEscapeWorldDevices();
        return starter;
    }

    /// <summary>같은 세션에서 조립한 운동 시작 본체를 확인한다.</summary>
    /// <remarks>2026-12-08 1.936에서 추가했다. 운동 본체는 <c>BuildMissionFortMotionDevices</c>가 조립하므로,
    /// 여기서는 조립 확인만 하고 본체 적재로 바꾸지 않는다.</remarks>
    private void AssertMissionFortMotionAssembled()
    {
        // 운동 시작 본체가 없으면 운동 미조립으로 거부한다
        if (_pathStart is null)
        {
            throw new InvalidOperationException("미션 적재 Motion 미조립(R6)");
        }
    }
}
