using System.Numerics;

// 3D 장면의 지도·지형·모델·카메라 계산을 담는 네임스페이스다.
namespace Netstorm.Three.Scene;

/// <summary>
/// 통짜로 만든 모델을 움직이는 부품으로 나눈다. 좌표는 모두 원래 모델의 좌표이므로, 움직이는 행렬 뒤에 모델을 놓는 행렬을 곱해 그린다.
/// 숫자는 모델을 재어 얻은 값이라 모델을 다시 만들면 함께 바꿔야 한다. 2027-01-02 썬 캐논과 훨리베이스를 넣으면서 추가했다.
/// </summary>
public static class UnitParts
{
    /// <summary>썬 캐논의 도는 바닥 가운데다.</summary>
    private static readonly Vector3 TurretCenter = new(-0.016f, 0, -0.020f);
    /// <summary>썬 캐논의 도는 바닥 반지름과, 바닥 아래쪽 한계 높이다.</summary>
    private const float TurretRadius = 0.353f, TurretBottom = -0.09f;
    /// <summary>받침 기둥의 아래쪽 한계 높이와 두 기둥의 가운데다.</summary>
    private const float PostBottom = -0.05f, PostLeft = -0.1095f, PostRight = 0.1555f, PostDepth = -0.0066f;
    /// <summary>포신 굴대를 얹을 높이와, 포신 모델을 받침 모델에 맞추는 비율이다.</summary>
    private const float AxleHeight = 0.165f, BarrelScale = 0.85f;
    /// <summary>포신 모델에서 굴대의 가로 자리다.</summary>
    private const float AxlePlace = -0.079f;

    /// <summary>훨리베이스 돔을 나누는 꽃잎 수다.</summary>
    public const int Petals = 8;
    /// <summary>훨리베이스 돔이 시작되는 높이와 반지름, 안쪽 어둠을 까는 높이다.</summary>
    private const float DomeBottom = 0.03f, DomeRadius = 0.41f, PitHeight = 0f;
    /// <summary>꽃잎이 완전히 열린 각도다. 원본의 마지막 그림처럼 끝이 바깥으로 조금 기운다.</summary>
    private const float PetalOpen = 75 * MathF.PI / 180;

    /// <summary>훨리기그의 날개와 몸통을 가르는 높이다.</summary>
    private const float RotorHeight = 0.335f;
    /// <summary>썬 바리케이트의 거울 부분을 가르는 높이와, 거울로 볼 최소 높이·반지름이다.</summary>
    private const float MirrorHeight = 0.26f, MirrorBottom = 0.19f, MirrorRadius = 0.10f;

    /// <summary>썬 캐논을 움직이지 않는 돌 받침, 도는 바닥, 위아래로 움직이는 포신으로 나눈다. 바닥과 포신은 도는 축이 원점이다.</summary>
    /// <param name="stand">받침 모델이다.</param>
    /// <param name="barrel">포신 모델이다. 포구는 +X, 굴대는 Y 방향이다.</param>
    public static (MeshData Ring, MeshData Turret, MeshData Barrel) Cannon(MeshData stand, MeshData barrel)
    {
        MeshData ring = stand.Pick(point => !IsTurret(point)), top = stand.Pick(IsTurret);
        var turret = new MeshData();
        turret.Append(top.Pick(point => point.Y <= PostBottom), Matrix4x4.CreateTranslation(-TurretCenter));
        // 기둥의 홈이 굴대와 나란하도록 저마다 제자리에서 90도 돌리고, 두 기둥의 가운데를 축에 맞춘다
        foreach (float side in new[] { PostLeft, PostRight })
        {
            turret.Append(top.Pick(point => point.Y > PostBottom && point.X > (PostLeft + PostRight) / 2 == (side == PostRight)),
                Matrix4x4.CreateTranslation(-side, 0, -PostDepth) * Matrix4x4.CreateRotationY(MathF.PI / 2) * Matrix4x4.CreateTranslation(side - (PostLeft + PostRight) / 2, 0, 0));
        }
        var gun = new MeshData();
        // 포구(+X)를 앞(+Z)으로, 굴대(Y)를 옆(X)으로 돌린다
        var turn = new Matrix4x4(0, 0, 1, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 1);
        gun.Append(barrel, Matrix4x4.CreateTranslation(-AxlePlace, 0, 0) * turn * Matrix4x4.CreateScale(BarrelScale));
        return (ring, turret, gun);

        // 돌 받침이 아닌 바닥과 기둥인지 본다
        static bool IsTurret(Vector3 point) => point.Y > TurretBottom && new Vector2(point.X - TurretCenter.X, point.Z - TurretCenter.Z).Length() < TurretRadius;
    }

    /// <summary>썬 캐논의 도는 바닥을 놓는 행렬이다.</summary>
    /// <param name="yaw">수평 방향이다. 0이면 화면 아래쪽을 겨눈다.</param>
    public static Matrix4x4 TurretPlace(float yaw) => Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(TurretCenter);

    /// <summary>썬 캐논의 포신을 놓는 행렬이다.</summary>
    /// <param name="yaw">수평 방향이다.</param>
    /// <param name="pitch">포구를 위로 든 각도다.</param>
    public static Matrix4x4 BarrelPlace(float yaw, float pitch) => Matrix4x4.CreateRotationX(-pitch) * Matrix4x4.CreateTranslation(0, AxleHeight, 0) * TurretPlace(yaw);

    /// <summary>훨리베이스를 몸통과 황금 꽃잎으로 나눈다. 꽃잎은 안쪽 면도 갖는다.</summary>
    /// <param name="model">돔이 닫힌 모델이다.</param>
    public static (MeshData Body, MeshData[] Petals) Whirlibase(MeshData model)
    {
        MeshData body = model.Slice(-Vector3.UnitY, -DomeBottom), dome = model.Slice(Vector3.UnitY, DomeBottom);
        var pit = new MeshData();
        pit.Disc(24, 0.01f, new Vector3(0.02f));
        body.Append(pit, Matrix4x4.CreateScale(DomeRadius + 0.02f) * Matrix4x4.CreateTranslation(0, PitHeight, 0));
        var petals = new MeshData[Petals];
        // 돔을 세로 면 두 개씩으로 잘라 한 조각씩 얻는다
        for (int i = 0; i < Petals; i++)
        {
            var (sin0, cos0) = MathF.SinCos(MathF.Tau * i / Petals);
            var (sin1, cos1) = MathF.SinCos(MathF.Tau * (i + 1) / Petals);
            petals[i] = dome.Slice(new Vector3(-sin0, 0, cos0), 0).Slice(new Vector3(sin1, 0, -cos1), 0);
            petals[i].AddInside(0.55f);
        }
        return (body, petals);
    }

    /// <summary>꽃잎을 여는 행렬이다. 돔 가장자리를 축으로 바깥쪽으로 눕힌다.</summary>
    /// <param name="index">꽃잎 번호다.</param>
    /// <param name="open">0이면 닫힘, 1이면 완전히 열림이다.</param>
    public static Matrix4x4 PetalPlace(int index, float open)
    {
        var (sin, cos) = MathF.SinCos(MathF.Tau * (index + 0.5f) / Petals);
        var outward = new Vector3(cos, 0, sin);
        Vector3 hinge = outward * DomeRadius + Vector3.UnitY * DomeBottom;
        return Matrix4x4.CreateTranslation(-hinge) * Matrix4x4.CreateFromAxisAngle(Vector3.Cross(Vector3.UnitY, outward), open * PetalOpen) * Matrix4x4.CreateTranslation(hinge);
    }

    /// <summary>훨리기그를 몸통과 날개로 나눈다. 날개의 축은 원점을 지나는 Y축이다.</summary>
    /// <param name="model">통짜 모델이다.</param>
    public static (MeshData Body, MeshData Rotor) Whirligig(MeshData model) => (model.Slice(-Vector3.UnitY, -RotorHeight), model.Slice(Vector3.UnitY, RotorHeight));

    /// <summary>썬 바리케이트를 받침과 도는 거울로 나눈다. 거울의 축은 원점을 지나는 Y축이다.</summary>
    /// <param name="model">통짜 모델이다.</param>
    public static (MeshData Body, MeshData Mirrors) Barricade(MeshData model)
    {
        return (model.Pick(point => !IsMirror(point)), model.Pick(IsMirror));

        // 기둥 윗부분과, 그보다 아래로 늘어진 거울인지 본다
        static bool IsMirror(Vector3 point) => point.Y > MirrorHeight || (point.Y > MirrorBottom && new Vector2(point.X, point.Z).Length() > MirrorRadius);
    }
}

/// <summary>훨리베이스가 훨리기그를 내보냈다가 거두는 시범 동작이다. 시각만으로 정해지며 게임 규칙은 아니다.</summary>
public static class WhirlibaseCycle
{
    /// <summary>한 바퀴의 길이(초)다.</summary>
    public const float Length = 18;
    /// <summary>열기 시작, 다 열림, 떠오름 끝, 내려오기 시작, 다 내려옴, 다 닫힘의 시각(초)이다.</summary>
    private const float Opening = 2, Opened = 3.5f, Aloft = 5.5f, Return = 13, Landed = 15, Closed = 16.5f;
    /// <summary>숨은 높이와 나는 높이(칸)다.</summary>
    private const float HiddenHeight = -0.4f, FlyHeight = 4.2f;
    /// <summary>기지 안에 있을 때의 크기 비율이다. 날개가 돔보다 넓어 줄여야 들어간다.</summary>
    private const float HiddenScale = 0.55f;
    /// <summary>도는 원의 반지름(칸)이다. 원은 기지 바로 위를 지난다.</summary>
    private const float Radius = 3.2f;

    /// <summary>지정한 시각의 모습이다.</summary>
    /// <param name="time">흐른 시간(초)이다.</param>
    /// <returns>돔이 열린 정도, 훨리기그가 보이는지, 기지 가운데에서의 위치, 크기 비율이다.</returns>
    public static (float Open, bool Visible, Vector3 Offset, float Scale) At(float time)
    {
        float t = time % Length, open = Ease(Opening, Opened) * (1 - Ease(Landed, Closed)), rise = Ease(Opened, Aloft) * (1 - Ease(Return, Landed)), angle = MathF.Tau * Ease(Aloft, Return);
        var offset = new Vector3(Radius * (MathF.Cos(angle) - 1), float.Lerp(HiddenHeight, FlyHeight, rise), Radius * MathF.Sin(angle));
        return (open, t is > Opened and < Landed, offset, float.Lerp(HiddenScale, 1, Math.Min(1, rise * 2)));

        // 두 시각 사이를 부드럽게 0에서 1로 잇는다
        float Ease(float from, float to)
        {
            float part = Math.Clamp((t - from) / (to - from), 0, 1);
            return part * part * (3 - 2 * part);
        }
    }
}
