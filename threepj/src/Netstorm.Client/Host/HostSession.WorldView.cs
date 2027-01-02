// 3D 월드 화면이 읽는 세션 정보다. 2027-01-02 threepj TP-2에서 추가했다.
namespace Netstorm.Client.Host;

public sealed partial class HostSession
{
    /// <summary>효과 하나를 따로 그리는 동안의 카메라 자리다. 꼬리 효과의 끝점이 읽는다. 평소에는 null이다.</summary>
    public (int X, int Y)? EffectCamera { get; set; }

    /// <summary>건설 중인 건물 그림을 조금씩 드러내는 효과인지다. 3D 화면은 모델을 직접 드러내므로 그리지 않는다.</summary>
    /// <param name="token">효과의 등록 번호다.</param>
    public bool IsConstructionEffect(uint token) => _worldConstruction?.Contains(token) == true;

    /// <summary>지면을 따라 길게 이어지는 효과(번개·악의 광선·불꼬리·섬광 꼬리)인지다.</summary>
    /// <param name="token">효과의 등록 번호다.</param>
    public bool IsBeamEffect(uint token) => _worldLightning?.Contains(token) == true || _worldEvilRay?.Contains(token) == true || _worldFieryTail?.Contains(token) == true || _worldStreak?.Contains(token) == true;
}
