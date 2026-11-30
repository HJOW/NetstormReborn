// SoundProcessState의 원문 장부를 Core/실제 음향/공격 정기가 같은 주소로 빌린다.
namespace Netstorm.Core.Original;

/// <summary>RawSurfaceAttack.cpp의 장기SoundState이며 새 World가 값을 초기화하지 않는다.</summary>
public class RawSoundProcessState
{
    /// <summary>현재 출력 프레임의 전체DWORD다.</summary>
    public uint Frame { get; set; }
    /// <summary>독립 원문 입력의 소리 프로세스TYPE다.</summary>
    public uint ProcessType { get; set; } = 47;
    /// <summary>실제GameAux의 현재 역할DWORD 주소다.</summary>
    public UIntBox? SharedProcessType { get; set; }
    /// <summary>부착 시점의 현재 전체 역할DWORD다.</summary>
    public uint CurrentProcessType() => SharedProcessType?.Value ?? ProcessType;
    /// <summary>두 진단 보고 사이에도 다시 읽는 현재checking 뷰다.</summary>
    public RawCheckingFlag Debug { get; set; } = new();
    /// <summary>모든 실제 소리/비행 요청이 공유하는256개 최근 재생 프레임이다.</summary>
    public uint[] TypeFrames { get; } = new uint[256];
}
