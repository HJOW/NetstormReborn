using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 현재 카메라와 커서 전역을 빌려 원본 정수 마우스 위치를 갱신한다.
namespace Netstorm.Client.Input;

/// <summary>커서 이동의 실제 정리·미리보기 생성·선택 효과다.</summary>
public sealed class CursorPositionHooks
{
    /// <summary>이전 미리보기를 정리한다.</summary>
    public Action<uint>? Activate { get; set; }
    /// <summary>현재 미리보기를 만든다.</summary>
    public Action? CreatePreviews { get; set; }
    /// <summary>현재 합법 Gump에 따른 하드웨어 커서를 선택한다.</summary>
    public Action<uint>? SelectCursor { get; set; }
    /// <summary>연결 당시 함수 값만 복사한다.</summary>
    internal CursorPositionHooks Copy() => (CursorPositionHooks)MemberwiseClone();
}

/// <summary>10.78의 정수 화면점·역투영·스냅과 커서 이동 효과를 수행한다.</summary>
public sealed class RawCursorPosition
{
    /// <summary>실제 현재 위치와 잠금이다.</summary>
    private readonly CursorDropState _drop;
    /// <summary>현재 첫 그림의 크기와 기준점이다.</summary>
    private readonly CursorPlacementState _placement;
    /// <summary>현재 스냅 DWORD를 직접 읽는 주소다.</summary>
    private readonly UIntBox _snap;
    /// <summary>현재 카메라 월드 비트를 직접 읽는 주소다.</summary>
    private readonly RawCameraViewState _camera;
    /// <summary>연결 당시의 외부 효과다.</summary>
    private readonly CursorPositionHooks _hooks;

    /// <summary>같은 커서·스냅·카메라를 빌리며 다른 판본은 거부한다.</summary>
    public RawCursorPosition(CursorDropState drop, CursorPlacementState placement, UIntBox snap, RawCameraViewState camera,
        CursorPositionHooks hooks, OriginalEdition edition = OriginalEdition.Patch1078)
    {
        ArgumentNullException.ThrowIfNull(drop); ArgumentNullException.ThrowIfNull(placement); ArgumentNullException.ThrowIfNull(snap);
        ArgumentNullException.ThrowIfNull(camera); ArgumentNullException.ThrowIfNull(hooks);
        if (edition != OriginalEdition.Patch1078) throw new ArgumentException("커서 위치 갱신 10.78 판본 계약 오류", nameof(edition));
        _drop = drop; _placement = placement; _snap = snap; _camera = camera; _hooks = hooks.Copy();
    }
    /// <summary>선택된 실제 효과가 빠지면 도달한 위치에서 거부한다.</summary>
    private static T Need<T>(T? effect) where T : Delegate => effect ?? throw new InvalidOperationException("커서 위치 갱신 의존 동작 누락");
    /// <summary>signed64 절삭의 하위 signed DWORD를 다시 단정도로 저장한다.</summary>
    public static (float X, float Y) TruncatePoint(float x, float y) => (RawCameraView.FtolLow(x), RawCameraView.FtolLow(y));
    /// <summary>현재 그림/카메라로 입력을 바꾸고 위치가 달라질 때만 정리·생성한다.</summary>
    public void Update(int mouseX, int mouseY)
    {
        _drop.ScreenX = unchecked(mouseX + (_placement.HotspotX - _placement.ImageWidth / 2) - 16);
        _drop.ScreenY = unchecked(mouseY + (_placement.HotspotY - _placement.ImageHeight / 2) - 11);
        (float x, float y) = RawCameraView.CursorToWorld(_camera, mouseX, mouseY, _drop.ScreenX - mouseX, _drop.ScreenY - mouseY);
        if (_snap.Value != 0) (x, y) = TruncatePoint(x, y);
        if (x != _drop.X || y != _drop.Y)
        {
            if (_drop.LockDepth == 0) Need(_hooks.Activate)(0);
            _drop.X = x; _drop.Y = y;
            if (_drop.LockDepth == 0) { Need(_hooks.CreatePreviews)(); Need(_hooks.SelectCursor)(_drop.LegalGump != 0 ? 3u : 2u); }
        }
    }
    /// <summary>같은 풀의 수명·미리보기와 실제 선택기를 이동 효과로 묶는다.</summary>
    public static CursorPositionHooks MakeHooks(RawCursorLifecycle lifecycle, RawCursorPreviews previews, Action<uint> selectCursor)
    {
        ArgumentNullException.ThrowIfNull(lifecycle); ArgumentNullException.ThrowIfNull(previews); ArgumentNullException.ThrowIfNull(selectCursor);
        if (!ReferenceEquals(lifecycle.Pool, previews.Pool)) throw new ArgumentException("커서 위치 갱신 단일 풀 연결 오류");
        return new() { Activate = lifecycle.Activate, CreatePreviews = previews.Create, SelectCursor = selectCursor };
    }
    /// <summary>같은 수명의 마지막 위치 갱신 경계에 이 몸체를 연결한다.</summary>
    public void BindLifecycle(CursorLifecycleHooks hooks) { ArgumentNullException.ThrowIfNull(hooks); hooks.UpdatePosition = Update; }
}
