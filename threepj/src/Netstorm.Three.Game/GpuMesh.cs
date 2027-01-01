using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Netstorm.Three.Scene;

// 3D 샘플의 창·입력·그리기를 담는 네임스페이스다.
namespace Netstorm.Three.Game;

/// <summary>그래픽 장치에 올린 메시다. 움직이는 메시는 프레임마다 Update로 정점을 바꾼다.</summary>
public sealed class GpuMesh : IDisposable
{
    /// <summary>장치에 올리는 정점 하나다.</summary>
    /// <param name="Position">위치다.</param>
    /// <param name="Normal">면의 방향이다.</param>
    /// <param name="Color">곱할 색이다.</param>
    /// <param name="Texture">그림 좌표다.</param>
    private readonly record struct GpuVertex(Vector3 Position, Vector3 Normal, Color Color, Vector2 Texture) : IVertexType
    {
        /// <summary>장치에 알려 줄 자료 배치다.</summary>
        public static readonly VertexDeclaration Layout = new(
            new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
            new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
            new VertexElement(24, VertexElementFormat.Color, VertexElementUsage.Color, 0),
            new VertexElement(28, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0));

        /// <summary>같은 자료 배치를 돌려준다.</summary>
        VertexDeclaration IVertexType.VertexDeclaration => Layout;
    }

    /// <summary>장치로 보내기 전에 정점을 담아 두는 자리다.</summary>
    private readonly GpuVertex[] _staging;
    /// <summary>정점 저장소다.</summary>
    private readonly VertexBuffer _vertices;
    /// <summary>삼각형 번호 저장소다.</summary>
    private readonly IndexBuffer _indices;
    /// <summary>표면 그림이다. 없으면 흰색 한 점이다.</summary>
    public Texture2D Texture { get; }
    /// <summary>삼각형 수다.</summary>
    public int Triangles => _indices.IndexCount / 3;

    /// <summary>메시를 장치에 올린다.</summary>
    /// <param name="device">그래픽 장치다.</param>
    /// <param name="mesh">올릴 메시다.</param>
    /// <param name="texture">표면 그림이다.</param>
    /// <param name="dynamic">정점을 프레임마다 바꿀 메시인지다.</param>
    public GpuMesh(GraphicsDevice device, MeshData mesh, Texture2D texture, bool dynamic = false)
    {
        Texture = texture;
        _staging = new GpuVertex[mesh.Vertices.Count];
        _vertices = dynamic ? new DynamicVertexBuffer(device, GpuVertex.Layout, _staging.Length, BufferUsage.WriteOnly) : new VertexBuffer(device, GpuVertex.Layout, _staging.Length, BufferUsage.WriteOnly);
        Update(mesh.Vertices);
        _indices = new IndexBuffer(device, IndexElementSize.ThirtyTwoBits, mesh.Indices.Count, BufferUsage.WriteOnly);
        _indices.SetData(mesh.Indices.ToArray());
    }

    /// <summary>정점을 새 값으로 바꾼다. 개수는 처음과 같아야 한다.</summary>
    /// <param name="vertices">새 정점이다.</param>
    public void Update(IReadOnlyList<MeshVertex> vertices)
    {
        // 장치 형식으로 바꿔 담는다
        for (int i = 0; i < _staging.Length; i++)
        {
            MeshVertex v = vertices[i];
            _staging[i] = new GpuVertex(v.Position, v.Normal, new Color((Vector3)v.Color), v.Texture);
        }
        if (_vertices is DynamicVertexBuffer moving) moving.SetData(_staging, 0, _staging.Length, SetDataOptions.Discard);
        else _vertices.SetData(_staging);
    }

    /// <summary>준비한 효과로 메시를 그린다.</summary>
    /// <param name="device">그래픽 장치다.</param>
    /// <param name="effect">행렬·그림·조명을 채운 효과다.</param>
    public void Draw(GraphicsDevice device, Effect effect)
    {
        device.SetVertexBuffer(_vertices);
        device.Indices = _indices;
        // 내장 효과는 패스가 하나지만 규칙대로 모두 돈다
        foreach (EffectPass pass in effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, Triangles);
        }
    }

    /// <summary>장치 자원을 돌려준다. 그림은 여러 메시가 함께 쓸 수 있어 여기서 지우지 않는다.</summary>
    public void Dispose()
    {
        _vertices.Dispose();
        _indices.Dispose();
    }

    /// <summary>그림 파일 바이트에서 밉맵까지 만든 텍스처를 얻는다.</summary>
    /// <param name="device">그래픽 장치다.</param>
    /// <param name="image">JPEG 또는 PNG 바이트다.</param>
    public static Texture2D LoadTexture(GraphicsDevice device, byte[] image)
    {
        using var stream = new MemoryStream(image);
        using Texture2D flat = Texture2D.FromStream(device, stream);
        var pixels = new Color[flat.Width * flat.Height];
        flat.GetData(pixels);
        return WithMipmaps(device, pixels, flat.Width, flat.Height);
    }

    /// <summary>픽셀에서 절반씩 줄인 단계를 모두 만들어 올린다. 멀리서 볼 때 반짝이는 것을 막는다.</summary>
    /// <param name="device">그래픽 장치다.</param>
    /// <param name="pixels">가장 큰 단계의 픽셀이다.</param>
    /// <param name="width">너비다.</param>
    /// <param name="height">높이다.</param>
    public static Texture2D WithMipmaps(GraphicsDevice device, Color[] pixels, int width, int height)
    {
        var texture = new Texture2D(device, width, height, true, SurfaceFormat.Color);
        // 한 점이 될 때까지 네 픽셀씩 평균한다
        for (int level = 0; level < texture.LevelCount; level++)
        {
            texture.SetData(level, null, pixels, 0, pixels.Length);
            int nextWidth = Math.Max(1, width / 2), nextHeight = Math.Max(1, height / 2);
            var next = new Color[nextWidth * nextHeight];
            // 줄어든 그림의 픽셀을 차례로 채운다
            for (int i = 0; i < next.Length; i++)
            {
                int x = i % nextWidth * 2, y = i / nextWidth * 2, x1 = Math.Min(x + 1, width - 1), y1 = Math.Min(y + 1, height - 1);
                Color a = pixels[y * width + x], b = pixels[y * width + x1], c = pixels[y1 * width + x], d = pixels[y1 * width + x1];
                next[i] = new Color((a.R + b.R + c.R + d.R) / 4, (a.G + b.G + c.G + d.G) / 4, (a.B + b.B + c.B + d.B) / 4, 255);
            }
            (pixels, width, height) = (next, nextWidth, nextHeight);
        }
        return texture;
    }
}
