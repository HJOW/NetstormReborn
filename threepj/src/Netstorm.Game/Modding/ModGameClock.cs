// 모드에 보이는 게임 시각이다. 게임 시계 자체는 바꾸지 않는다.
namespace Netstorm.Client.Host.Modding;

/// <summary>
/// LAN에서는 게임 시계가 상대에 맞춰 잠깐 뒤로 갈 수 있다. 모드에는 그동안 마지막 시각을 보여 뒤로 가지 않게 한다.
/// 미션마다 <see cref="Reset"/>하고 조회할 때마다 <see cref="Observe"/>를 부른다.
/// </summary>
/// <remarks>2026-12-25 MOD-4a(2.455)에서 cpppj <c>client/ModGameClock</c>을 옮겼다.</remarks>
public sealed class ModGameClock
{
    /// <summary>지금까지 보여 준 가장 늦은 시각이다.</summary>
    private double _published;
    /// <summary>시각을 붙잡아 둔 횟수다. 진단에만 쓴다.</summary>
    public long HeldObservations { get; private set; }
    /// <summary>게임 시각을 받아 모드에 보일 시각을 돌려준다.</summary>
    /// <param name="nativeSeconds">현재 게임 시각이다.</param>
    public double Observe(double nativeSeconds)
    {
        double value = Math.Max(0, nativeSeconds);
        if (value < _published) HeldObservations++;
        return _published = Math.Max(_published, value);
    }
    /// <summary>새 미션을 위해 처음으로 되돌린다.</summary>
    public void Reset() { _published = 0; HeldObservations = 0; }
}
