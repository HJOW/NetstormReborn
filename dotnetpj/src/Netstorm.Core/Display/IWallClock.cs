// 원본 패킷 수송이 현재 Client 시계의 벽시각을 직접 읽는다.
namespace Netstorm.Core.Display;

/// <summary>현재 DWORD 밀리초에서 원본 벽시각을 계산하는 실제 시계다.</summary>
public interface IWallClock
{
    /// <summary>같은 현재 시계의 원점으로 벽시각을 초 단위로 반환한다.</summary>
    double WallSeconds(uint milliseconds);
}
