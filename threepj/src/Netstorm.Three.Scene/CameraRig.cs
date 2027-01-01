using System.Numerics;

// 3D 장면의 지도·지형·모델·카메라 계산을 담는 네임스페이스다.
namespace Netstorm.Three.Scene;

/// <summary>
/// 지면의 한 점을 바라보는 카메라다. 휠 단추를 누른 채 끌면 <see cref="Turn"/>으로 방향을, 휠을 돌리면 <see cref="Lift"/>로 높이를 바꾼다.
/// </summary>
public sealed class CameraRig
{
    /// <summary>원본 한 칸은 16×11픽셀이다. 바닥이 그 비율로 보이는 내려다보는 각도를 처음 값으로 쓴다.</summary>
    public static readonly float ClassicPitch = MathF.Asin(11f / 16f);
    /// <summary>가장 낮게 눕힐 수 있는 각도다.</summary>
    public const float MinPitch = 0.30f;
    /// <summary>가장 높이 세울 수 있는 각도다. 바로 위(π/2)는 방향이 정해지지 않아 막는다.</summary>
    public const float MaxPitch = 1.50f;
    /// <summary>가장 낮은 카메라 높이다.</summary>
    public const float MinHeight = 5;
    /// <summary>가장 높은 카메라 높이다.</summary>
    public const float MaxHeight = 90;
    /// <summary>세로 시야각이다. 원본의 평행 투영과 비슷하도록 좁게 잡았다.</summary>
    public const float FieldOfView = 0.52f;

    /// <summary>지면에서 가장 높이 솟은 물체보다 조금 큰 값이다.</summary>
    private const float TallestObject = 7;
    /// <summary>바라보는 점 너머로 보이는 거리다. 안개가 다 덮는 거리와 같다.</summary>
    public const float ViewDepth = 260;

    /// <summary>바라보는 지면 위의 점이다.</summary>
    public Vector3 Focus { get; private set; }
    /// <summary>수평 방향이다. 0이면 화면 위쪽이 원본처럼 북쪽(-Z)이다.</summary>
    public float Yaw { get; private set; }
    /// <summary>내려다보는 각도다.</summary>
    public float Pitch { get; private set; } = ClassicPitch;
    /// <summary>지면에서 카메라까지의 높이다.</summary>
    public float Height { get; private set; } = 30;
    /// <summary>바라보는 점이 벗어날 수 없는 범위의 왼쪽 위다.</summary>
    private readonly Vector2 _min;
    /// <summary>바라보는 점이 벗어날 수 없는 범위의 오른쪽 아래다.</summary>
    private readonly Vector2 _max;

    /// <summary>처음 바라볼 점과 이동 범위를 정한다.</summary>
    /// <param name="focus">처음 바라볼 지면의 점이다.</param>
    /// <param name="min">이동 범위의 작은 쪽 X·Z다.</param>
    /// <param name="max">이동 범위의 큰 쪽 X·Z다.</param>
    public CameraRig(Vector3 focus, Vector2 min, Vector2 max)
    {
        _min = min;
        _max = max;
        LookAt(focus);
    }

    /// <summary>바라보는 방향의 수평 성분이다.</summary>
    public Vector3 Forward => new(MathF.Sin(Yaw), 0, -MathF.Cos(Yaw));
    /// <summary>화면 오른쪽의 수평 방향이다.</summary>
    public Vector3 Right => new(MathF.Cos(Yaw), 0, MathF.Sin(Yaw));
    /// <summary>카메라의 위치다.</summary>
    public Vector3 Position => Focus - Forward * (Height / MathF.Tan(Pitch)) + Vector3.UnitY * Height;
    /// <summary>월드를 카메라 기준으로 옮기는 행렬이다.</summary>
    public Matrix4x4 View => Matrix4x4.CreateLookAt(Position, Focus, Vector3.UnitY);

    /// <summary>
    /// 화면 비율에 맞는 원근 행렬이다. 깊이가 16비트라 높이에 맞춰 앞뒤 범위를 좁혀야 가까운 면끼리 번쩍이지 않는다.
    /// </summary>
    /// <param name="aspect">화면 너비를 높이로 나눈 값이다.</param>
    public Matrix4x4 Projection(float aspect) =>
        Matrix4x4.CreatePerspectiveFieldOfView(FieldOfView, aspect, MathF.Max(0.5f, (Height - TallestObject) * 0.6f), Vector3.Distance(Position, Focus) + ViewDepth);

    /// <summary>범위 안에서 지정한 점을 바라본다.</summary>
    /// <param name="focus">바라볼 점이다.</param>
    public void LookAt(Vector3 focus) => Focus = new Vector3(Math.Clamp(focus.X, _min.X, _max.X), 0, Math.Clamp(focus.Z, _min.Y, _max.Y));

    /// <summary>보는 방향을 기준으로 지면을 따라 움직인다.</summary>
    /// <param name="right">오른쪽으로 갈 거리다.</param>
    /// <param name="forward">앞으로 갈 거리다.</param>
    public void Move(float right, float forward) => LookAt(Focus + Right * right + Forward * forward);

    /// <summary>바라보는 점을 그대로 두고 방향을 돌린다.</summary>
    /// <param name="yaw">수평으로 더할 각도다.</param>
    /// <param name="pitch">내려다보는 각도에 더할 값이다.</param>
    public void Turn(float yaw, float pitch)
    {
        Yaw = MathF.IEEERemainder(Yaw + yaw, MathF.Tau);
        Pitch = Math.Clamp(Pitch + pitch, MinPitch, MaxPitch);
    }

    /// <summary>휠 눈금만큼 높이를 바꾼다. 위로 돌리면 낮아져 가까이 보인다.</summary>
    /// <param name="notches">휠 눈금 수다. 위쪽이 양수다.</param>
    public void Lift(float notches) => Height = Math.Clamp(Height * MathF.Pow(0.88f, notches), MinHeight, MaxHeight);

    /// <summary>화면 한 점에서 나가는 시선을 구한다.</summary>
    /// <param name="x">왼쪽이 -1, 오른쪽이 1인 가로 위치다.</param>
    /// <param name="y">아래가 -1, 위가 1인 세로 위치다.</param>
    /// <param name="aspect">화면 너비를 높이로 나눈 값이다.</param>
    public (Vector3 Origin, Vector3 Direction) Ray(float x, float y, float aspect)
    {
        Vector3 look = Vector3.Normalize(Focus - Position), up = Vector3.Cross(Right, look);
        float half = MathF.Tan(FieldOfView / 2);
        return (Position, Vector3.Normalize(look + Right * (x * half * aspect) + up * (y * half)));
    }

    /// <summary>시선이 지면(높이 0)과 만나는 점이다. 하늘을 향하면 null이다.</summary>
    /// <param name="ray">시작점과 방향이다.</param>
    public static Vector3? HitGround((Vector3 Origin, Vector3 Direction) ray) =>
        ray.Direction.Y >= -1e-5f ? null : ray.Origin - ray.Direction * (ray.Origin.Y / ray.Direction.Y);

    /// <summary>시선이 상자에 닿는 거리다. 닿지 않으면 null이다.</summary>
    /// <param name="ray">시작점과 방향이다.</param>
    /// <param name="min">상자의 작은 모서리다.</param>
    /// <param name="max">상자의 큰 모서리다.</param>
    public static float? HitBox((Vector3 Origin, Vector3 Direction) ray, Vector3 min, Vector3 max)
    {
        float near = 0, far = float.MaxValue;
        // 세 축의 통과 구간을 차례로 겹친다
        for (int axis = 0; axis < 3; axis++)
        {
            float a = (min[axis] - ray.Origin[axis]) / ray.Direction[axis], b = (max[axis] - ray.Origin[axis]) / ray.Direction[axis];
            near = MathF.Max(near, MathF.Min(a, b));
            far = MathF.Min(far, MathF.Max(a, b));
        }
        return near <= far ? near : null;
    }
}
