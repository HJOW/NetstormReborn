using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 세션의 실제 커서 상태를 미리보기 수집·그리기에 빌려준다.
namespace Netstorm.Client.Host;

/// <summary>cpppj <c>client/RawCampaignCursorDisplay.cpp</c>의 현재 상태 결선이다.</summary>
public sealed partial class HostSession
{
    /// <summary>커서 장치를 설치할 때의 TYPE 표다. 설치 전에는 null이다.</summary>
    private IReadOnlyList<OriginalTypeRecord>? _cursorPreviewTypes;

    /// <summary>커서가 설치된 월드의 현재 미리보기 상태다. 설치 전이거나 반납 중이면 null이다.</summary>
    /// <remarks>사용법은 월드 수집·그리기가 매번 다시 읽는다. 2026-12-19 2.298에서 추가했다.</remarks>
    public CursorPreviewSource? CursorPreviewState
    {
        get
        {
            if (_cursorLifecycle is null || _cursorPreviewTypes is null || _surfaceStorage is null) return null;
            return new CursorPreviewSource
            {
                Pool = Pool, Types = _cursorPreviewTypes, Drop = Gameplay.Cursor, Lifecycle = Gameplay.CursorGlobals.Lifecycle,
                Placement = Gameplay.CursorGlobals.Placement, Surfaces = BridgeState, Spots = _surfaceStorage.Spots,
            };
        }
    }
}
