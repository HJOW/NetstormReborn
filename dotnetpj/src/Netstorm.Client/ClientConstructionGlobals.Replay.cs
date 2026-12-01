using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 장기 Client의 실제 재생 객체 조회/기록을 같은 수명으로 보유한다.
namespace Netstorm.Client;

// 같은 Client 수명의 실제 재생 객체와 재생 관문 공유다. 2026-12-02 H-1f1b21d에서 추가됐다.
public sealed partial class ClientConstructionGlobals
{
    /// <summary>현재 재생 위치다. 파일 판독 엔진은 후속 단위에서 잇는다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    public BuildReplayState ReplayState { get; } = new();

    /// <summary>실제 재생 객체 수명이다. 파일 엔진이 로드 뒤에 켠다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    public bool HasLiveReplayObject { get; set; }

    /// <summary>실제 재생 객체의 현재 라벨 여부를 조회한다. 수명이 없으면 원문 호스트 오류로 구별한다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    /// <param name="validPoint">현재 좌표의 원문 보드 판정이다.</param>
    public bool ReplayIsLabel(Func<float, float, bool> validPoint)
    {
        if (!HasLiveReplayObject) throw new InvalidOperationException("현재 건설 재생 객체의 호스트 수명 종료");
        return RawBuildReplay.IsBuildReplayLabel(ReplayState, validPoint);
    }

    /// <summary>첫 생성 SID를 같은 현재 재생 객체에 알린다. 수명이 없으면 원문 호스트 오류로 구별한다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    /// <param name="sid">알릴 첫 생성 SID다.</param>
    /// <param name="label">현재 선택 콜백이다. 없으면 자연 반환한다.</param>
    public void NotifyReplayLabel(int sid, Action<string, uint>? label, Func<float, float, bool> validPoint)
    {
        if (!HasLiveReplayObject) throw new InvalidOperationException("현재 건설 재생 객체의 호스트 수명 종료");
        RawBuildReplay.NotifyBuildReplayLabel(ReplayState, unchecked((uint)sid), validPoint, label);
    }

    /// <summary>같은 장기 재생 객체를 읽는 실제 기록 조회/통지 묶음이다. 빈 경계로 미연결 실패를 내지 않는다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    /// <param name="validPoint">현재 좌표의 원문 보드 판정이다.</param>
    /// <param name="label">현재 선택 콜백이다. 없으면 자연 반환한다.</param>
    public ConstructionReplayEffects ReplayEffects(Func<float, float, bool> validPoint, Action<string, uint>? label)
    {
        ArgumentNullException.ThrowIfNull(validPoint);
        return new() { Active = () => ReplayIsLabel(validPoint), Record = sid => NotifyReplayLabel(sid, label, validPoint) };
    }
}
