using Microsoft.Xna.Framework;
using Netstorm.Three.Scene;

// 3D 샘플의 창·입력·그리기를 담는 네임스페이스다.
namespace Netstorm.Three.Game;

/// <summary>화면에 놓인 객체 하나의 현재 모습이다.</summary>
public sealed class Actor
{
    /// <summary>사제가 1초에 걷는 칸 수다. 샘플용 값이며 원본 속도는 아니다.</summary>
    private const float WalkSpeed = 3.2f;

    /// <summary>지도에서 읽은 객체다.</summary>
    public SceneObject Source { get; }
    /// <summary>현재 위치다.</summary>
    public Vector3 Position { get; private set; }
    /// <summary>현재 수평 방향이다. 0이면 화면 아래쪽(남쪽)을 본다.</summary>
    public float Facing { get; private set; }
    /// <summary>앞으로 지날 점이다.</summary>
    private readonly Queue<Vector3> _path = new();
    /// <summary>걷는 중인지다.</summary>
    public bool Walking => _path.Count > 0;
    /// <summary>지금 동작이 시작된 뒤 흐른 시간이다.</summary>
    public float ActionTime { get; private set; }

    /// <summary>지도 객체의 자리에 세운다.</summary>
    /// <param name="source">지도에서 읽은 객체다.</param>
    public Actor(SceneObject source)
    {
        Source = source;
        Position = source.Center;
    }

    /// <summary>새 길을 따라 걷기 시작한다.</summary>
    /// <param name="path">지날 점들이다.</param>
    public void Follow(IEnumerable<System.Numerics.Vector3> path)
    {
        _path.Clear();
        // 점을 순서대로 넣는다
        foreach (var point in path) _path.Enqueue(point);
        ActionTime = 0;
    }

    /// <summary>시간만큼 움직인다.</summary>
    /// <param name="seconds">흐른 시간이다.</param>
    public void Update(float seconds)
    {
        ActionTime += seconds;
        float left = WalkSpeed * seconds;
        // 이번에 걸을 거리가 남아 있는 동안 점을 지난다
        while (left > 0 && _path.TryPeek(out Vector3 next))
        {
            Vector3 way = next - Position;
            float distance = way.Length();
            if (distance <= left)
            {
                Position = next;
                left -= distance;
                _path.Dequeue();
                if (_path.Count == 0) ActionTime = 0;
                continue;
            }
            Position += way * (left / distance);
            // 방향은 한 번에 꺾지 않고 짧은 쪽으로 돌린다
            Facing = MathHelper.WrapAngle(Facing + MathHelper.WrapAngle(MathF.Atan2(way.X, way.Z) - Facing) * MathF.Min(1, seconds * 10));
            left = 0;
        }
    }
}
