using Netstorm.Core.Original;

namespace Netstorm.Client; // 메시지와 후속 로그인 소비자가 공유할 원문 CRT stamp/origin 영역이다.

/// <summary>게임 FrameTime과 구별하는 원문00594fb0/00594fb4의 실제 두 DWORD owner다.</summary>
public sealed partial class ClientGameplayGlobals
{
    /// <summary>004a68b0이 clock 복귀 뒤 쓰는 최초 BSS0 stamp다.</summary>
    public UIntBox BattleClockStamp { get; } = new();
    /// <summary>00594fc0은 게임 화면 DWORD이며 T/t 키가 전투 중 게임 시간 표시를 0/1로 바꾼다.</summary>
    /// <remarks>사용법은 T 키 처리와 전투 프레임의 게임 시간 안내 표시 조건에서 읽고 쓴다. 2026-12-22 DN-BRKEY-1-02에서 추가했다.</remarks>
    public UIntBox ShowGameTime { get; } = new();
    /// <summary>같은 계산에서 clock 콜백 복귀 뒤 읽는 최초 BSS0 원점이다.</summary>
    public UIntBox BattleClockOrigin { get; } = new();
    /// <summary>원문 signed DWORD 밀리초 감김/정수 나눗셈과 stamp 쓰기 위치를 보존한다.</summary>
    public int ReadGameTimeSeconds(Func<uint> clock)
    {
        ArgumentNullException.ThrowIfNull(clock); uint now = clock(), origin = BattleClockOrigin.Value;
        BattleClockStamp.Value = now; return unchecked((int)(now - origin)) / 1000;
    }
}
