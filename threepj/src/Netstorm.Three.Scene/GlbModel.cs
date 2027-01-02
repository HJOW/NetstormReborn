using System.Numerics;
using SharpGLTF.Schema2;

// 3D 장면의 지도·지형·모델·카메라 계산을 담는 네임스페이스다.
namespace Netstorm.Three.Scene;

/// <summary>뼈에 묶인 정점의 추가 자료다.</summary>
/// <param name="Joints">영향을 주는 뼈 네 개의 번호다.</param>
/// <param name="Weights">각 뼈의 영향 비율이다. 합은 1이다.</param>
public readonly record struct SkinVertex(Vector4 Joints, Vector4 Weights);

/// <summary>GLB 파일 하나의 메시·그림·동작이다. Load로 읽는다.</summary>
public sealed class GlbModel
{
    /// <summary>모든 조각을 합친 메시다.</summary>
    public MeshData Mesh { get; } = new();
    /// <summary>정점마다의 뼈 정보다. 뼈대가 없으면 비어 있다.</summary>
    public List<SkinVertex> Skin { get; } = [];
    /// <summary>표면 그림 파일의 바이트(JPEG 또는 PNG)다.</summary>
    public byte[] Image { get; private set; } = [];
    /// <summary>메시를 감싸는 상자의 작은 모서리다.</summary>
    public Vector3 Min { get; private set; } = new(float.MaxValue);
    /// <summary>메시를 감싸는 상자의 큰 모서리다.</summary>
    public Vector3 Max { get; private set; } = new(float.MinValue);
    /// <summary>뼈 개수다. 0이면 움직이지 않는 모델이다.</summary>
    public int BoneCount { get; private set; }
    /// <summary>첫 동작의 길이(초)다. 동작이 없으면 0이다.</summary>
    public float Duration { get; private set; }

    /// <summary>동작을 미리 계산해 두는 간격(초당 장 수)이다.</summary>
    private const int BakeRate = 30;
    /// <summary>미리 계산한 자세다. 장마다 뼈 수만큼의 행렬이 있다.</summary>
    private Matrix4x4[][] _frames = [];

    /// <summary>GLB 파일을 읽는다.</summary>
    /// <param name="path">파일 경로다.</param>
    public static GlbModel Load(string path)
    {
        ModelRoot root = ModelRoot.Load(path);
        var model = new GlbModel();
        // 메시가 달린 노드를 모두 합친다
        foreach (Node node in root.LogicalNodes.Where(node => node.Mesh != null))
        {
            if (node.Skin != null) model.Bake(node.Skin, root.LogicalAnimations.FirstOrDefault());
            // 뼈대 모델의 정점은 뼈가 옮기므로 노드 위치를 더하지 않는다
            Matrix4x4 place = node.Skin != null ? Matrix4x4.Identity : node.WorldMatrix;
            // 재질별 조각을 차례로 더한다
            foreach (MeshPrimitive part in node.Mesh.Primitives) model.Append(part, place);
        }
        return model;
    }

    /// <summary>가로·세로의 가운데와 윗면을 0에 놓고, 세 변을 정한 크기로 맞추는 행렬이다. 칸에 꼭 맞춰야 하는 다리 조각에 쓴다.</summary>
    /// <param name="size">맞출 크기다.</param>
    public Matrix4x4 Fit(Vector3 size) =>
        Matrix4x4.CreateTranslation(-(Min.X + Max.X) / 2, -Max.Y, -(Min.Z + Max.Z) / 2) * Matrix4x4.CreateScale(size / (Max - Min));

    /// <summary>동작 전체의 뼈 행렬을 일정한 간격으로 미리 계산한다. 매 프레임 곡선을 읽으면 사제 하나에 5ms가 걸렸다.</summary>
    /// <param name="skin">뼈대다.</param>
    /// <param name="animation">파일의 첫 동작이다. 없으면 기본 자세 한 장만 만든다.</param>
    private void Bake(Skin skin, Animation? animation)
    {
        BoneCount = skin.JointsCount;
        Duration = animation?.Duration ?? 0;
        _frames = new Matrix4x4[Math.Max(1, (int)MathF.Ceiling(Duration * BakeRate))][];
        // 장마다 모든 뼈의 행렬을 구한다
        for (int frame = 0; frame < _frames.Length; frame++)
        {
            float time = frame * Duration / _frames.Length;
            _frames[frame] = [.. Enumerable.Range(0, BoneCount).Select(skin.GetJoint).Select(item => item.InverseBindMatrix * (animation != null ? item.Joint.GetWorldMatrix(animation, time) : item.Joint.WorldMatrix))];
        }
    }

    /// <summary>메시 조각 하나를 더한다.</summary>
    /// <param name="part">더할 조각이다.</param>
    /// <param name="place">조각을 옮길 행렬이다.</param>
    private void Append(MeshPrimitive part, Matrix4x4 place)
    {
        var positions = part.GetVertexAccessor("POSITION").AsVector3Array();
        var normals = part.GetVertexAccessor("NORMAL").AsVector3Array();
        var textures = part.GetVertexAccessor("TEXCOORD_0").AsVector2Array();
        var joints = part.GetVertexAccessor("JOINTS_0")?.AsVector4Array();
        var weights = part.GetVertexAccessor("WEIGHTS_0")?.AsVector4Array();
        int start = Mesh.Vertices.Count;
        // 정점을 옮기며 전체 크기도 잰다
        for (int i = 0; i < positions.Count; i++)
        {
            Vector3 point = Vector3.Transform(positions[i], place);
            Mesh.Vertices.Add(new MeshVertex(point, Vector3.Normalize(Vector3.TransformNormal(normals[i], place)), textures[i], Vector3.One));
            if (joints != null && weights != null) Skin.Add(new SkinVertex(joints[i], weights[i]));
            Min = Vector3.Min(Min, point);
            Max = Vector3.Max(Max, point);
        }
        // glTF는 반시계 방향이 앞면이므로 두 번호를 바꿔 넣는다
        foreach (var (a, b, c) in part.GetTriangleIndices()) Mesh.Indices.AddRange([start + a, start + c, start + b]);
        if (Image.Length == 0 && part.Material?.FindChannel("BaseColor")?.Texture?.PrimaryImage is { } image) Image = image.Content.Content.ToArray();
    }

    /// <summary>지정한 시각의 뼈대 행렬을 목록 끝에 더한다. GPU가 정점을 옮길 때 쓴다.</summary>
    /// <param name="seconds">동작을 시작한 뒤 흐른 시간이다.</param>
    /// <param name="output">더할 목록이다. <see cref="BoneCount"/>개가 늘어난다.</param>
    /// <param name="loop">참이면 처음부터 되풀이하고, 거짓이면 마지막 자세에서 멈춘다.</param>
    public void Bones(float seconds, List<Matrix4x4> output, bool loop = true)
    {
        float place = Duration <= 0 ? 0 : loop ? MathF.Max(0, seconds) % Duration / Duration * _frames.Length : MathF.Min(seconds / Duration * _frames.Length, _frames.Length - 1);
        int frame = (int)place % _frames.Length;
        Matrix4x4[] before = _frames[frame], after = _frames[(frame + 1) % _frames.Length];
        // 이웃한 두 장 사이를 시간 비율로 잇는다
        for (int i = 0; i < before.Length; i++) output.Add(Matrix4x4.Lerp(before[i], after[i], place - MathF.Floor(place)));
    }

    /// <summary>
    /// 지정한 시각의 자세로 모든 정점을 옮긴다.
    /// MonoGame 3.8.6.1의 Vulkan 백엔드에서 SkinnedEffect가 기본값으로도 실패해 CPU에서 계산한다(2027-01-02).
    /// </summary>
    /// <param name="seconds">동작을 시작한 뒤 흐른 시간이다.</param>
    /// <param name="output">결과를 받을 배열이다. 길이는 정점 수와 같아야 한다.</param>
    /// <param name="loop">참이면 처음부터 되풀이하고, 거짓이면 마지막 자세에서 멈춘다.</param>
    public void Pose(float seconds, MeshVertex[] output, bool loop = true)
    {
        float place = Duration <= 0 ? 0 : loop ? seconds % Duration / Duration * _frames.Length : MathF.Min(seconds / Duration * _frames.Length, _frames.Length - 1);
        int frame = (int)place % _frames.Length;
        Matrix4x4[] before = _frames[frame], after = _frames[(frame + 1) % _frames.Length];
        // 이웃한 두 장 사이를 시간 비율로 잇는다
        Matrix4x4[] bones = [.. before.Zip(after, (a, b) => Matrix4x4.Lerp(a, b, place - MathF.Floor(place)))];
        // 정점끼리 독립이라 함께 계산한다
        Parallel.For(0, output.Length, i =>
        {
            MeshVertex vertex = Mesh.Vertices[i];
            SkinVertex skin = Skin[i];
            Vector3 position = Vector3.Zero, normal = Vector3.Zero;
            // 영향을 주는 뼈 네 개의 결과를 비율대로 섞는다
            for (int k = 0; k < 4; k++)
            {
                if (skin.Weights[k] <= 0) continue;
                Matrix4x4 bone = bones[(int)skin.Joints[k]];
                position += Vector3.Transform(vertex.Position, bone) * skin.Weights[k];
                normal += Vector3.TransformNormal(vertex.Normal, bone) * skin.Weights[k];
            }
            output[i] = vertex with { Position = position, Normal = Vector3.Normalize(normal) };
        });
    }
}
