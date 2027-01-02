using Netstorm.Core.Original;

// Session 교체와 관계없이 같은 Client의 CRT DWORD와 ID 최초시드 상태를 빌린다.
namespace Netstorm.Client;

/// <summary>cpppj ClientRandomGlobals의 실제 난수 정체성을 기존 DN 장기 저장소에 연결한다.</summary>
public sealed class ClientRandomGlobals
{
    /// <summary>메뉴 구름/현재 Session이 공유하는 같은 게임 난수다.</summary>
    public GameRandom Game { get; }
    /// <summary>Seed/지형과 Subscriber가 동시에 읽고 쓰는 유일한 CRT holdrand DWORD다.</summary>
    public UIntBox CrtState { get; }
    /// <summary>같은 DWORD를 직접 빌리는 장기 CRT wrapper다.</summary>
    public CrtRandom Crt { get; }
    /// <summary>005c89a8의 실제 모드 DWORD이며 임시 재시드가 정상/예외 뒤 복원한다.</summary>
    public UIntBox GameMode { get; }
    /// <summary>004b3920/CoreWrite/State 정리가 함께 쓰는005c89b4 전체 DWORD다.</summary>
    public UIntBox FortCoreSeed { get; }
    /// <summary>005c89a4의 최초 BSS0이며 Session/등록 서비스 재조립으로 초기화하지 않는다.</summary>
    public UIntBox SubscriberIdInitialized { get; } = new();

    /// <summary>기존 실제 장기 소유자를 빌리며 srand/Next/시각 조회 또는 새 SP 초기화를 실행하지 않는다.</summary>
    public ClientRandomGlobals(GameRandom game, UIntBox crtState, UIntBox gameMode, UIntBox fortCoreSeed)
    {
        ArgumentNullException.ThrowIfNull(game); ArgumentNullException.ThrowIfNull(crtState);
        ArgumentNullException.ThrowIfNull(gameMode); ArgumentNullException.ThrowIfNull(fortCoreSeed);
        Game = game; CrtState = crtState; GameMode = gameMode; FortCoreSeed = fortCoreSeed;
        Crt = CrtRandom.Borrow(crtState);
    }
}
