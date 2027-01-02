using Netstorm.Core.Original;

// 비행 유닛이 죽었을 때 홈 비행장에 보내는 세 가상34 통지를 같은 세션의 실제 프로세스에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>cpppj <c>client/RawSurfaceAssetNotice.cpp</c>의 NotifyAviaryHome 본문이다.</summary>
public sealed partial class HostSession
{
    /// <summary>원문 훨리베이스 홈 통지의 가상34 주소다.</summary>
    private const uint SunAviaryHomeNotice = 0x0045b4a0u;
    /// <summary>원문 맨 오 워 홈 통지의 가상34 주소다.</summary>
    private const uint RainAviaryHomeNotice = 0x0045b5b0u;
    /// <summary>원문 데빌메이커 홈 통지의 가상34 주소다.</summary>
    private const uint WindAviaryHomeNotice = 0x0045b680u;

    /// <summary>서버일 때 홈의 현재 비행장 프로세스에 비행 유닛 사망을 알린다.</summary>
    /// <param name="home">죽은 유닛의 홈 비행장 자산 번호다.</param>
    /// <param name="method">장기 자산 표가 고른 가상34 주소다.</param>
    /// <remarks>사용법은 장기 저장소의 비행장 홈 통지 장치가 현재 Runtime을 빌린 채 부른다. 서버가 아니면 원문처럼
    /// Host·TYPE·시각·난수를 읽지 않는다. 프로세스가 없는 경우는 원문 경계이므로 명시 오류다. 2026-12-19 2.293에서 추가했다.</remarks>
    public void RunNativeAviaryHomeNotice(ushort home, uint method)
    {
        if (!Gameplay.Authority.Server) return;
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("비행장 홈 통지 실제 저장소 미연결");
        var lookup = new RawContainedLookup(Pool, DestroyWorldObject);
        if (method == SunAviaryHomeNotice)
        {
            int form = lookup.Find(home, GameAux.SunAviaryProcessTypeBox.Value);
            SunAviaryProcess? process = form != 0 ? PlayerProcesses.FromForm(form) as SunAviaryProcess : null;
            RawSunAviaryProcess.FlyerDiedIn(Pool, process?.Fields, home,
                // 비행장 후처리는 세션 월드 분배에 있다. 저장소 자원 분배로 다시 놓으면 종료돼 2026-12-19 2.309에서 월드 Pop으로 바꿨다.
                (sid, flags) => UnpopWorldObject(sid, flags), (sid, flags) => RepopWorldObject(sid, flags),
                fields => PlayerProcesses.RefreshForm(CurrentSunAviary(fields)), nativePhysical: true);
            return;
        }

        if (method == RainAviaryHomeNotice)
        {
            int form = lookup.Find(home, GameAux.RainAviaryProcessTypeBox.Value);
            RainAviaryProcess process = (form != 0 ? PlayerProcesses.FromForm(form) as RainAviaryProcess : null)
                ?? throw new InvalidOperationException("맨 오 워 홈 통지의 현재 프로세스 NULL 원본 경계");
            RawRainAviaryProcess.FlyerDiedIn(process.Fields, () => PlayerProcessClock.Now, () => Game, fields =>
            {
                if (PlayerProcesses.FromForm(fields.Form()) is not RainAviaryProcess current || !ReferenceEquals(current.Fields, fields))
                    throw new InvalidOperationException("장기 맨 오 워 홈 통지의 Host/raw 이미지 불일치");
                PlayerProcesses.RefreshForm(current);
            });
            return;
        }

        if (method == WindAviaryHomeNotice)
        {
            int form = lookup.Find(home, GameAux.WindAviaryProcessTypeBox.Value);
            WindAviaryProcess process = (form != 0 ? PlayerProcesses.FromForm(form) as WindAviaryProcess : null)
                ?? throw new InvalidOperationException("데빌메이커 홈 통지의 현재 프로세스 NULL 원본 경계");
            RawWindAviaryProcess.FlyerDiedIn(process.Fields, fields => PlayerProcesses.RefreshForm(CurrentWindAviary(fields)));
            return;
        }

        throw new InvalidOperationException("장기 홈 통지의 실제 가상34 주소 오류");
    }
}
