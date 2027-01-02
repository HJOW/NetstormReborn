// 3D 장면의 지도·지형·모델·카메라 계산을 담는 네임스페이스다.
namespace Netstorm.Three.Scene;

/// <summary>
/// 원본 그림의 방향 글자와 번호를 3D 자세로 바꾼다. 각도는 라디안이며, 수평 방향 0은 화면 아래쪽(남)이고 동쪽이 +90도다.
/// 게임 규칙은 원본 그림 번호를 그대로 쓰므로, 3D에서는 그 번호가 뜻하는 방향으로 모델을 돌린다. 2027-01-02 TP-2에서 추가했다.
/// </summary>
public static class UnitPose
{
    /// <summary>썬 캐논 그림 28장이 포신을 든 각도(도)다. 방향을 바꿀 때 포신을 거의 세웠다가 내린다.</summary>
    private static readonly float[] CannonPitch =
    [
        4, 4, 4, 4,  15, 34, 54, 72, 86,  70, 46, 22,  14, 34, 54, 72, 86,  66, 46, 22,  84, 84, 84, 84,  4, 4, 4, 4,
    ];
    /// <summary>같은 그림 28장의 수평 방향(도)이다. 세운 채 도는 네 장(20~23)은 이웃 방향의 사이 값이다.</summary>
    private static readonly float[] CannonYaw =
    [
        0, 180, -90, 90,  0, 0, 0, 0, 0,  180, 180, 180,  -90, -90, -90, -90, -90,  90, 90, 90,  0, 30, 60, 90,  0, 180, -90, 90,
    ];

    /// <summary>걷는 유닛의 방향 글자 A~H(북쪽부터 시계 방향)를 수평 방향으로 바꾼다. 다른 글자는 null이다.</summary>
    /// <param name="side">그림의 방향 글자다.</param>
    public static float? Walker(char side) => side is >= 'A' and <= 'H' ? MathF.PI - (side - 'A') * MathF.PI / 4 : null;

    /// <summary>네 방향 글자 L(북)·M(동)·N(남)·O(서)를 수평 방향으로 바꾼다. 다른 글자는 null이다.</summary>
    /// <param name="side">그림의 방향 글자다.</param>
    public static float? Quarter(char side) => side switch { 'L' => MathF.PI, 'M' => MathF.PI / 2, 'N' => 0, 'O' => -MathF.PI / 2, _ => null };

    /// <summary>썬 캐논 그림 번호의 수평 방향과 포신 각도다.</summary>
    /// <param name="frame">그림 번호다. 범위 밖은 기본 자세(세운 포신)로 본다.</param>
    public static (float Yaw, float Pitch) Cannon(int frame)
    {
        if ((uint)frame >= CannonPitch.Length) frame = 16;
        return (CannonYaw[frame] * MathF.PI / 180, CannonPitch[frame] * MathF.PI / 180);
    }

    /// <summary>썬 디스크 발사기 그림의 포구 자리에서 팔의 수평 방향을 구한다.</summary>
    /// <param name="muzzleX">그림 머리글의 포구 가로 픽셀이다.</param>
    /// <param name="muzzleY">포구 세로 픽셀이다.</param>
    /// <remarks>포구 32개는 (-20.5, -19.5)를 가운데로 도는 타원 위에 있다. 세로는 화면 비율 11:16만큼 눌려 있다.</remarks>
    public static float ArcherArm(int muzzleX, int muzzleY) => MathF.Atan2(muzzleX + 20.5f, (muzzleY + 19.5f) * 16 / 11);

    /// <summary>각도를 정해진 빠르기로 목표에 가깝게 옮긴다. 늘 가까운 쪽으로 돈다.</summary>
    /// <param name="from">지금 각도다.</param>
    /// <param name="to">목표 각도다.</param>
    /// <param name="rate">0이면 그대로, 1이면 바로 목표다.</param>
    public static float Approach(float from, float to, float rate) => from + MathF.IEEERemainder(to - from, MathF.Tau) * Math.Clamp(rate, 0, 1);
}
