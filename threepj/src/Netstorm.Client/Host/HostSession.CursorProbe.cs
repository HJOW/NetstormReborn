using Netstorm.Client.Display;
using Netstorm.Client.Input;

// 4차 MCP 배치 가능 좌표 조회(DN-MCP-04)가 쓰는 커서 순수 판정이다(webpj RawCampaignCursor.probePlacement와 같은 화면→월드 변환).
// (2026-12-24 DN 2.425에서 추가)
namespace Netstorm.Client.Host;

/// <summary>화면점 하나의 배치 허용 판정 결과다.</summary>
/// <param name="Legal">배치 가능 여부다.</param>
/// <param name="CellX">반올림한 지도 칸 가로다.</param>
/// <param name="CellY">반올림한 지도 칸 세로다.</param>
public readonly record struct CursorProbeResult(bool Legal, int CellX, int CellY);

/// <summary>제품의 한 게임 세션을 담당하는 부분 클래스다.</summary>
public sealed partial class HostSession
{
    /// <summary>논리 마우스 좌표에 미리보기를 둘 때의 배치 허용을 게임 상태를 바꾸지 않고 계산한다. 집은 것이 없으면 null이다.</summary>
    /// <param name="mouseX">논리 마우스 가로 좌표다.</param>
    /// <param name="mouseY">논리 마우스 세로 좌표다.</param>
    /// <remarks>사용법은 MCP 후보 탐색이 칸마다 부른다. RawCursorPosition.Update와 같은 보정·역투영·스냅을 상태 쓰기 없이 한다. 2026-12-24 DN 2.425에서 추가했다.</remarks>
    public CursorProbeResult? ProbeCursorPlacement(int mouseX, int mouseY)
    {
        RawCursorPlacement placement = _cursorPlacement ?? throw new InvalidOperationException("커서 배치 판정 미연결");
        CursorPlacementState state = Gameplay.CursorGlobals.Placement;
        int screenX = unchecked(mouseX + (state.HotspotX - state.ImageWidth / 2) - 16), screenY = unchecked(mouseY + (state.HotspotY - state.ImageHeight / 2) - 11);
        (float x, float y) = RawCameraView.CursorToWorld(Gameplay.Camera.Snapshot, mouseX, mouseY, screenX - mouseX, screenY - mouseY);
        if (Gameplay.CursorGlobals.SnapToGrid.Value != 0) (x, y) = RawCursorPosition.TruncatePoint(x, y);
        bool? legal = placement.Probe(screenX, screenY, x, y);
        return legal is null ? null : new CursorProbeResult(legal.Value, (int)Math.Floor(x + 0.5), (int)Math.Floor(y + 0.5));
    }
}
