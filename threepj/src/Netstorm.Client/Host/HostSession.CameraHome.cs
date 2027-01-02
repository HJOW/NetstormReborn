// 미션 입장 카메라를 내 사제·월드 가운데로 옮긴다.
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

// 실제 지도 영역의 저장·Commit·Present·Pan을 같은 세션 카메라에서 실행한다.
public sealed partial class HostSession
{
    /// <summary>미니맵의 월드 좌표를 현재 카메라 목표로 요청하고 실제 적용은 프레임에 맡긴다.</summary>
    /// <param name="x">미니맵에서 선택한 월드 X 좌표다.</param>
    /// <param name="y">미니맵에서 선택한 월드 Y 좌표다.</param>
    /// <param name="screenWidth">현재 논리 화면의 가로 크기다.</param>
    /// <param name="screenHeight">현재 논리 화면의 세로 크기다.</param>
    /// <remarks>카메라 요청의 005c85dc는 메타 갱신이며 미니맵 전체 갱신 005949d4와 다르다. 2026-11-27 실제 드래그 대조에서 교정했다.</remarks>
    public void RequestMinimapCenter(float x, float y, int screenWidth, int screenHeight)
    {
        Gameplay.Camera.RequestCenter(x, y, screenWidth, screenHeight, LocalState.MetaRebuild);
    }

    /// <summary>미션 입장 카메라를 내 사제·월드 가운데로 옮긴다. 목표만 쓰고 즉시 뒤집기는 매 프레임에 맡긴다.</summary>
    /// <param name="state">현재 모드·소유자·화면·갱신 전역이다.</param>
    /// <param name="types">미션 타입 표다.</param>
    /// <param name="screenWidth">중심 이동 때 읽는 실제 화면 가로 크기다.</param>
    /// <param name="screenHeight">중심 이동 때 읽는 실제 화면 세로 크기다.</param>
    /// <remarks>cpppj ClientRendererFrame.cpp의 ResetCamera가 세션 카메라를 고향으로 옮긴 뒤 메뉴에서 CommitCameraNow를 부르는 결선이다. DN 제품은 매 프레임 Commit하므로 목표 쓰기까지만 수행한다. 입장 Reset 경로에서는 Carrier preview에 닿지 않아 억제 깊이를 독립 카운터로 둔다. 2026-11-27 카메라 요청의 갱신 변수를 메타 전용으로 교정했다.</remarks>
    public void ResetMissionCamera(CameraHomeState state, IReadOnlyList<OriginalTypeRecord> types, int screenWidth, int screenHeight)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(types);
        uint suppression = 0;
        var home = new RawCameraHome(Pool, types, state, (x, y) =>
        {
            CameraWorldRedraw.Value = unchecked(CameraWorldRedraw.Value + 1);
            Gameplay.Camera.RequestCenter(x, y, screenWidth, screenHeight, LocalState.MetaRebuild);
        }, new CameraHomeHooks
        {
            SuppressionDepth = () => suppression,
            SetSuppressionDepth = value => suppression = value,
        });
        home.Reset();
    }
    /// <summary>현재 Native 일반 전투 풀/TYPE·모드·공유 적재 깊이로 고향을 고르고 같은 화면 Commit을 동기 실행한다.</summary>
    public void ResetGeneralBattleCamera(int width, int height, Action commit)
    {
        ArgumentNullException.ThrowIfNull(commit); RequireGeneralBattleTerrainWorld();
        var state = new CameraHomeState
        {
            LocalPlayer = MissionPlayer.BattleOwner, Fort = OwnerMode.Fort, Battle = OwnerMode.Battle,
            Challenge = OwnerMode.Challenge, Width = width, Height = height,
        };
        new RawCameraHome(Pool, _surfaceStorage!.Types, state,
            (x, y) => Gameplay.Camera.CenterImmediately(x, y, width, height, CameraWorldRedraw, LocalState.MetaRebuild, commit), new()
        {
            SuppressionDepth = () => _islandLoadingDepth.Value, SetSuppressionDepth = SetWorldLoadingDepth,
            ContentPreview = sid => RawSquidSelection.StartContentPreview(Pool, sid, _islandLoadingDepth.Value,
                (parent, @event, payload) => { _ = PlayerProcesses.AddRegular(parent, @event, payload); },
                () => throw new InvalidOperationException("일반 전투 카메라 내용물 표시의 실제 Form 진단")),
        }).Reset();
    }

    /// <summary>현재 실제 SID의 발자국 중심으로 카메라를 즉시 옮기고 운반체 내용물 표시도 연결한다.</summary>
    /// <param name="sid">선택된 현재 실제 객체 번호다. 0은 아무 작업도 하지 않는다.</param>
    /// <param name="width">현재 논리 화면 폭이다.</param>
    /// <param name="height">현재 논리 화면 높이다.</param>
    /// <param name="commit">같은 현재 카메라와 변경된 월드 뷰를 적용한다.</param>
    public void CenterMenuObject(uint sid, int width, int height, Action commit)
    {
        if (sid == 0) return;
        ArgumentNullException.ThrowIfNull(commit); RequireWorldEffectLifetime();
        if (sid > ushort.MaxValue || sid >= Pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "메뉴 카메라의 실제 SID 범위 오류");
        var storage = _surfaceStorage ?? throw new InvalidOperationException("메뉴 카메라의 실제 표면 없음");
        var state = new CameraHomeState { Width = width, Height = height };
        new RawCameraHome(Pool, storage.Types, state,
            (x, y) => Gameplay.Camera.CenterImmediately(x, y, width, height, CameraWorldRedraw, LocalState.MetaRebuild, commit), new()
        {
            SuppressionDepth = () => _islandLoadingDepth.Value, SetSuppressionDepth = SetWorldLoadingDepth,
            ContentPreview = target => RawSquidSelection.StartContentPreview(Pool, target, _islandLoadingDepth.Value,
                (parent, @event, payload) => { _ = PlayerProcesses.AddRegular(parent, @event, payload); },
                () => throw new InvalidOperationException("메뉴 카메라 내용물 표시의 실제 Form 진단")),
        }).CenterOn(unchecked((int)sid));
    }

    /// <summary>현재 사제 참여 조회의 실제 SID를 같은 카메라로 본다.</summary>
    /// <param name="owner">조회할 실제 소유자다.</param>
    /// <param name="width">현재 논리 화면 폭이다.</param>
    /// <param name="height">현재 논리 화면 높이다.</param>
    /// <param name="commit">같은 현재 카메라와 변경된 월드 뷰를 적용한다.</param>
    public void ViewMenuPriest(uint owner, int width, int height, Action commit)
    {
        uint sid = FindPriestParticipation(owner);
        if (sid != 0) CenterMenuObject(sid, width, height, commit);
    }

}
