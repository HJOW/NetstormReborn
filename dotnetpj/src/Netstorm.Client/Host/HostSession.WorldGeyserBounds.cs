using Netstorm.Core.Original;

// 일반 Login과 간헐천 생성이 같은 실제 세계 범위·옵션·공유 여백을 빌린다.
namespace Netstorm.Client.Host;

/// <summary>세계 간헐천의 청크/섬 존재 진단과 현재 Player 예산을 실제 Host에 연결한다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 실제 World 수명만 빌리며 준비 시 지도나 전역을 변경하지 않는다.</summary>
    private RawWorldGeyserBounds CurrentWorldGeyserBounds()
    {
        RequireWorldEffectLifetime();
        var terrain = TerrainBinding ?? throw new InvalidOperationException("세계 간헐천 범위의 실제 지형 미설치");
        return new(Pool.Edition, new() { MissionPost = () => WorldGlobals.MissionPost, MapLimit = Gameplay.WorldCells, SpacingMargin = GameAux.WorldGeyserMarginBox }, new()
        {
            ChunkBounds = region =>
            {
                RequireWorldEffectLifetime();
                if (terrain.Islands.Exists(region) == 0) throw new InvalidOperationException("세계 간헐천 원본 ChunkMap.bounds의 섬 존재 진단");
                return World.Bounds(region);
            },
            Spacing = () => RawWorldGeyserSpacing.Spacing(BattleOptions[6]),
        });
    }
    /// <summary>현재 실제 지역0/1과 옵션을 조회해 전체 범위를 구한다. 공유 여백 쓰기는 본문의 원래 순서다.</summary>
    public FortRandomRectangle WorldGeyserWholeBounds() => CurrentWorldGeyserBounds().Whole();
    /// <summary>같은 청크 지도에서 원문 순서로 분할 범위를 구한다. 미션/fallback의 재조회도 유지한다.</summary>
    public FortRandomRectangle WorldGeyserPartitionBounds(int cell, int grid) => CurrentWorldGeyserBounds().Partition(cell, grid);
    /// <summary>현재 같은 Player/87BYTE 옵션으로 예산을 읽는다. 스커미시 인원·10차 단조 보정은 명시 선택한다.</summary>
    public int WorldGeyserBudget(uint assumedPlayers = 0, bool monotone = false)
    {
        RequireWorldEffectLifetime(); return RawWorldGeyserBounds.Budget(Pool.Edition, OwnerMode.Battle, PlayerRecords, BattleOptions, assumedPlayers, monotone);
    }
}
