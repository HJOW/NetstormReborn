using System.Numerics;

// 3D 장면의 지도·지형·모델·카메라 계산을 담는 네임스페이스다.
namespace Netstorm.Three.Scene;

/// <summary>정점 하나다.</summary>
/// <param name="Position">위치다.</param>
/// <param name="Normal">면의 바깥 방향이다.</param>
/// <param name="Texture">그림 좌표다.</param>
/// <param name="Color">그림에 곱할 색이다(0~1).</param>
public readonly record struct MeshVertex(Vector3 Position, Vector3 Normal, Vector2 Texture, Vector3 Color);

/// <summary>삼각형 목록으로 된 메시를 쌓는다. 바깥에서 볼 때 시계 방향이 앞면이다(MonoGame 기본 규칙).</summary>
public sealed class MeshData
{
    /// <summary>쌓인 정점이다.</summary>
    public List<MeshVertex> Vertices { get; } = [];

    /// <summary>정점 번호 셋씩이 삼각형 하나다.</summary>
    public List<int> Indices { get; } = [];

    /// <summary>바깥 방향을 기준으로 감는 순서를 맞춰 삼각형을 더한다.</summary>
    /// <param name="a">첫 정점 번호다.</param>
    /// <param name="b">둘째 정점 번호다.</param>
    /// <param name="c">셋째 정점 번호다.</param>
    /// <param name="outward">면이 바라봐야 하는 대략의 방향이다.</param>
    public void Triangle(int a, int b, int c, Vector3 outward)
    {
        Vector3 origin = Vertices[a].Position;
        // 오른손 좌표계에서 외적이 바깥을 향하면 반시계 방향이므로 뒤집는다
        bool counter = Vector3.Dot(Vector3.Cross(Vertices[b].Position - origin, Vertices[c].Position - origin), outward) > 0;
        Indices.AddRange(counter ? [a, c, b] : [a, b, c]);
    }

    /// <summary>다른 메시를 옮겨서 뒤에 붙인다. 같은 그림을 쓰는 조각을 한 번에 그릴 때 쓴다.</summary>
    /// <param name="other">붙일 메시다.</param>
    /// <param name="place">옮길 행렬이다. 뒤집는 행렬은 쓸 수 없다.</param>
    public void Append(MeshData other, Matrix4x4 place)
    {
        int start = Vertices.Count;
        // 위치와 면 방향을 함께 옮긴다
        foreach (MeshVertex vertex in other.Vertices)
        {
            Vertices.Add(vertex with { Position = Vector3.Transform(vertex.Position, place), Normal = Vector3.Normalize(Vector3.TransformNormal(vertex.Normal, place)) });
        }
        // 정점 번호를 뒤로 밀어 붙인다
        foreach (int index in other.Indices) Indices.Add(start + index);
    }

    /// <summary>가운데 점이 조건에 맞는 삼각형만 모은 새 메시다. 부품을 나눌 때 쓴다.</summary>
    /// <param name="keep">남길 삼각형의 가운데 점인지 알려 주는 함수다.</param>
    public MeshData Pick(Func<Vector3, bool> keep)
    {
        var result = new MeshData();
        var numbers = new Dictionary<int, int>();
        // 삼각형마다 가운데를 보고, 남길 것의 정점만 옮긴다
        for (int i = 0; i < Indices.Count; i += 3)
        {
            if (!keep((Vertices[Indices[i]].Position + Vertices[Indices[i + 1]].Position + Vertices[Indices[i + 2]].Position) / 3)) continue;
            // 이미 옮긴 정점은 그 번호를 다시 쓴다
            for (int corner = 0; corner < 3; corner++)
            {
                int old = Indices[i + corner];
                if (!numbers.TryGetValue(old, out int number))
                {
                    numbers[old] = number = result.Vertices.Count;
                    result.Vertices.Add(Vertices[old]);
                }
                result.Indices.Add(number);
            }
        }
        return result;
    }

    /// <summary>평면으로 잘라 한쪽만 남긴 새 메시다. 평면에 걸친 삼각형은 경계에서 반듯하게 자른다. 잘린 자리를 막지는 않는다.</summary>
    /// <param name="normal">남길 쪽을 가리키는 방향이다.</param>
    /// <param name="offset">원점에서 평면까지 normal 방향으로 잰 거리다.</param>
    public MeshData Slice(Vector3 normal, float offset)
    {
        var result = new MeshData();
        var corners = new List<MeshVertex>(4);
        // 삼각형마다 변을 따라가며 남는 쪽의 꼭짓점과 경계의 점을 모은다
        for (int i = 0; i < Indices.Count; i += 3)
        {
            corners.Clear();
            // 변 하나마다 시작점과 경계를 지나는 점을 본다
            for (int side = 0; side < 3; side++)
            {
                MeshVertex a = Vertices[Indices[i + side]], b = Vertices[Indices[i + (side + 1) % 3]];
                float from = Vector3.Dot(a.Position, normal) - offset, to = Vector3.Dot(b.Position, normal) - offset;
                if (from >= 0) corners.Add(a);
                if (from >= 0 == to >= 0) continue;
                float part = from / (from - to);
                corners.Add(new MeshVertex(Vector3.Lerp(a.Position, b.Position, part), Vector3.Normalize(Vector3.Lerp(a.Normal, b.Normal, part)), Vector2.Lerp(a.Texture, b.Texture, part), Vector3.Lerp(a.Color, b.Color, part)));
            }
            int start = result.Vertices.Count;
            result.Vertices.AddRange(corners);
            // 남은 꼭짓점은 셋이나 넷이므로 부채꼴로 잇는다
            for (int corner = 2; corner < corners.Count; corner++) result.Indices.AddRange([start, start + corner - 1, start + corner]);
        }
        return result;
    }

    /// <summary>같은 자리에 뒤집힌 면을 더해 안쪽에서도 보이게 한다.</summary>
    /// <param name="shade">안쪽 면의 밝기 비율이다.</param>
    public void AddInside(float shade)
    {
        int start = Vertices.Count, end = Indices.Count;
        // 정점을 방향만 뒤집어 한 벌 더 만든다
        for (int i = 0; i < start; i++) Vertices.Add(Vertices[i] with { Normal = -Vertices[i].Normal, Color = Vertices[i].Color * shade });
        // 삼각형은 도는 순서를 반대로 한다
        for (int i = 0; i < end; i += 3) Indices.AddRange([start + Indices[i], start + Indices[i + 2], start + Indices[i + 1]]);
    }

    /// <summary>모든 면의 방향을 모아 정점의 방향을 부드럽게 다시 계산한다.</summary>
    public void SmoothNormals()
    {
        var sums = new Vector3[Vertices.Count];
        // 삼각형마다 넓이에 비례한 방향을 세 정점에 더한다
        for (int i = 0; i < Indices.Count; i += 3)
        {
            Vector3 a = Vertices[Indices[i]].Position, b = Vertices[Indices[i + 1]].Position, c = Vertices[Indices[i + 2]].Position;
            Vector3 normal = Vector3.Cross(c - a, b - a);
            // 세 꼭짓점에 같은 값을 더한다
            for (int corner = 0; corner < 3; corner++) sums[Indices[i + corner]] += normal;
        }
        // 합을 길이 1로 맞춘다
        for (int i = 0; i < sums.Length; i++)
        {
            if (sums[i].LengthSquared() > 1e-12f) Vertices[i] = Vertices[i] with { Normal = Vector3.Normalize(sums[i]) };
        }
    }

    /// <summary>축을 따라 반지름이 변하는 회전체(원기둥·원뿔·돔)를 더한다.</summary>
    /// <param name="center">바닥 가운데다.</param>
    /// <param name="profile">아래에서 위로 (반지름, 높이)를 늘어놓은 옆모습이다.</param>
    /// <param name="sides">둘레를 나누는 수다.</param>
    /// <param name="color">정점 색이다.</param>
    /// <param name="lean">높이 1마다 옆으로 기우는 양이다.</param>
    public void Lathe(Vector3 center, IReadOnlyList<(float Radius, float Height)> profile, int sides, Vector3 color, Vector2 lean = default)
    {
        // 옆모습의 이웃한 두 점마다 띠 하나를 만든다
        for (int ring = 0; ring + 1 < profile.Count; ring++)
        {
            int start = Vertices.Count;
            var (r0, h0) = profile[ring];
            var (r1, h1) = profile[ring + 1];
            // 둘레를 돌며 아래·위 정점을 한 쌍씩 놓는다
            for (int side = 0; side <= sides; side++)
            {
                float angle = MathF.Tau * side / sides;
                var direction = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
                Vector3 normal = Vector3.Normalize(direction * MathF.Max(h1 - h0, 1e-4f) + Vector3.UnitY * (r0 - r1));
                Vertices.Add(new MeshVertex(center + direction * r0 + new Vector3(lean.X * h0, h0, lean.Y * h0), normal, new Vector2(side / (float)sides * 2, h0), color));
                Vertices.Add(new MeshVertex(center + direction * r1 + new Vector3(lean.X * h1, h1, lean.Y * h1), normal, new Vector2(side / (float)sides * 2, h1), color));
            }
            // 이웃한 두 쌍으로 사각형을 채운다
            for (int side = 0; side < sides; side++)
            {
                int at = start + side * 2;
                Triangle(at, at + 1, at + 2, Vertices[at].Normal);
                Triangle(at + 1, at + 3, at + 2, Vertices[at].Normal);
            }
        }
    }

    /// <summary>높이 0에 놓인 반지름 1의 원판을 더한다. 그림은 위에서 그대로 입힌다. 수면과 뜰 바닥에 쓴다.</summary>
    /// <param name="sides">둘레를 나누는 수다.</param>
    /// <param name="repeat">반지름 1에 그림이 반복되는 횟수다.</param>
    /// <param name="color">그림에 곱할 색이다.</param>
    public void Disc(int sides, float repeat, Vector3 color)
    {
        int center = Vertices.Count;
        Vertices.Add(new MeshVertex(Vector3.Zero, Vector3.UnitY, Vector2.Zero, color));
        // 둘레의 점을 놓고 가운데와 잇는다
        for (int i = 0; i <= sides; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / sides);
            Vertices.Add(new MeshVertex(new Vector3(cos, 0, sin), Vector3.UnitY, new Vector2(cos, sin) * repeat, color));
            if (i > 0) Triangle(center, center + i, center + i + 1, Vector3.UnitY);
        }
    }

    /// <summary>축에 나란한 상자를 더한다.</summary>
    /// <param name="min">가장 작은 모서리다.</param>
    /// <param name="max">가장 큰 모서리다.</param>
    /// <param name="color">정점 색이다.</param>
    public void Box(Vector3 min, Vector3 max, Vector3 color)
    {
        Vector3 center = (min + max) / 2, half = (max - min) / 2;
        // 여섯 면을 축과 방향으로 나눠 만든다
        for (int face = 0; face < 6; face++)
        {
            Vector3 normal = (face / 2 == 0 ? Vector3.UnitX : face / 2 == 1 ? Vector3.UnitY : Vector3.UnitZ) * (face % 2 == 0 ? 1 : -1);
            Vector3 u = face / 2 == 1 ? Vector3.UnitX : Vector3.UnitY, v = Vector3.Cross(normal, u);
            int start = Vertices.Count;
            // 면의 네 꼭짓점을 놓는다
            for (int corner = 0; corner < 4; corner++)
            {
                float s = corner is 0 or 3 ? -1 : 1, t = corner < 2 ? -1 : 1;
                Vector3 point = center + (normal + u * s + v * t) * half;
                Vector2 texture = face / 2 == 1 ? new Vector2(point.X, point.Z) : new Vector2(point.X + point.Z, point.Y);
                Vertices.Add(new MeshVertex(point, normal, texture, color));
            }
            Triangle(start, start + 1, start + 2, normal);
            Triangle(start, start + 2, start + 3, normal);
        }
    }
}
