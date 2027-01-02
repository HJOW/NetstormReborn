using System.Numerics;
using System.Runtime.InteropServices;

// 3D 장면의 지도·지형·모델·카메라 계산을 담는 네임스페이스다.
namespace Netstorm.Three.Scene;

/// <summary>물체 하나를 그리는 방식이다. 셰이더의 FLAG 상수와 값이 같다.</summary>
[Flags]
public enum SceneDrawFlags
{
    /// <summary>해와 그림자를 받는 보통 물체다.</summary>
    None = 0,
    /// <summary>조명 없이 그림과 색을 그대로 보인다. 구름, 선택 고리, 빛줄기에 쓴다.</summary>
    Unlit = 1,
    /// <summary>뼈대로 움직인다. 정점의 뼈 번호에 <see cref="SceneDraw.Bones"/>를 더해 행렬을 찾는다.</summary>
    Skinned = 2,
    /// <summary>바둑판처럼 반만 그려 비쳐 보인다. 놓기 전의 미리보기에 쓴다.</summary>
    Ghost = 4,
    /// <summary>건설 중이다. <see cref="SceneDraw.Effect"/>의 X 높이까지만 그리고 그 경계를 밝힌다.</summary>
    Reveal = 8,
    /// <summary>그림자를 만들지 않는다.</summary>
    NoShadow = 16,
    /// <summary>그림을 시간에 따라 흘린다. 1초 이동량은 <see cref="SceneDraw.Effect"/>의 Z·W다.</summary>
    Scroll = 32,
}

/// <summary>한 프레임에 그릴 물체 하나다. 셰이더 저장소와 같은 176바이트 배치다.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
public struct SceneDraw
{
    /// <summary>물체를 놓는 행렬이다.</summary>
    public Matrix4x4 World;
    /// <summary>바로 앞 프레임의 행렬이다. 움직임 출력에 쓴다.</summary>
    public Matrix4x4 PreviousWorld;
    /// <summary>RGB는 곱할 색, A는 소유자 색 테두리의 세기다.</summary>
    public Vector4 Tint;
    /// <summary>X는 건설 높이, Y는 번쩍임, Z·W는 그림 이동 속도다.</summary>
    public Vector4 Effect;
    /// <summary>소유자 색이다. W는 쓰지 않는다.</summary>
    public Vector4 Owner;
    /// <summary>뼈대 행렬이 시작되는 번호다.</summary>
    public int Bones;
    /// <summary>그리는 방식이다.</summary>
    public SceneDrawFlags Flags;
    /// <summary>그릴 메시 번호다. 셰이더는 쓰지 않는다.</summary>
    public int Mesh;
    /// <summary>16바이트 경계를 맞추는 자리다.</summary>
    public int Padding;
}

/// <summary>카메라를 마주 보는 그림 조각의 꼭짓점이다.</summary>
/// <param name="Position">월드 위치다.</param>
/// <param name="U">그림판의 가로 픽셀이다. 한 가지 색이면 쓰지 않는다.</param>
/// <param name="V">그림판의 세로 픽셀이다.</param>
/// <param name="Color">0이면 그림판을 읽고, 아니면 1을 뺀 값이 팔레트 번호다.</param>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
public readonly record struct BillboardVertex(Vector3 Position, float U, float V, uint Color);

/// <summary>
/// 렌더러에 넘기는 한 프레임이다. 게임이 내용을 채우고 VulkanScreenPresenter.PresentScene이 그린다.
/// 배열은 프레임마다 다시 쓴다. 2027-01-02 TP-1에서 추가했다.
/// </summary>
public sealed class SceneFrame
{
    /// <summary>8비트 그림판의 한 변이다.</summary>
    public const int AtlasSize = 2048;
    /// <summary>그림판에서 비어 있는 점의 팔레트 번호다. 76번과 색이 같아 그림에 쓰이지 않는 번호다.</summary>
    public const byte AtlasKey = 252;

    /// <summary>보기 행렬이다.</summary>
    public Matrix4x4 View { get; set; }
    /// <summary>투영 행렬이다.</summary>
    public Matrix4x4 Projection { get; set; }
    /// <summary>카메라 위치다.</summary>
    public Vector3 CameraPosition { get; set; }
    /// <summary>카메라가 바라보는 지면의 점이다. 그림자 지도의 가운데다.</summary>
    public Vector3 Focus { get; set; }
    /// <summary>그림자 지도가 덮을 반지름(칸)이다.</summary>
    public float ShadowRadius { get; set; } = 40;
    /// <summary>햇빛이 나아가는 방향이다.</summary>
    public Vector3 SunDirection { get; set; } = Vector3.Normalize(new Vector3(0.45f, -1, 0.35f));
    /// <summary>안개가 시작되고 끝나는 거리다.</summary>
    public (float Start, float End) Fog { get; set; } = (80, 260);
    /// <summary>번개처럼 화면 전체가 밝아지는 정도다. 0이면 평소와 같다.</summary>
    public float Flash { get; set; }
    /// <summary>움직이는 그림에 쓰는 시각(초)이다.</summary>
    public float Time { get; set; }
    /// <summary>그릴 물체들이다. 같은 메시끼리 이어 두면 한 번에 그린다.</summary>
    public List<SceneDraw> Draws { get; } = [];
    /// <summary>모든 캐릭터의 뼈대 행렬이다.</summary>
    public List<Matrix4x4> Bones { get; } = [];
    /// <summary>그림 조각의 꼭짓점이다. 여섯 개가 사각형 하나다.</summary>
    public List<BillboardVertex> Billboards { get; } = [];
    /// <summary>그림 조각이 읽는 팔레트 번호 그림판이다.</summary>
    public byte[] Atlas { get; } = new byte[AtlasSize * AtlasSize];
    /// <summary>그림판에서 이번 프레임에 쓴 줄 수다. 그만큼만 올린다.</summary>
    public int AtlasRows { get; set; }

    /// <summary>다음 프레임을 채우려고 목록을 비운다.</summary>
    public void Clear()
    {
        Draws.Clear();
        Bones.Clear();
        Billboards.Clear();
        AtlasRows = 0;
    }
}

/// <summary>3D 장면 위에 덮을 8비트 화면이다. 메뉴·창·생산 덱이 들어 있다.</summary>
/// <param name="Pixels">팔레트 번호다.</param>
/// <param name="Pitch">한 줄의 바이트 수다.</param>
/// <param name="Width">너비다.</param>
/// <param name="Height">높이다.</param>
/// <param name="Palette">RGBA 색 256개다.</param>
/// <param name="Key">3D 장면이 비쳐 보일 팔레트 번호다.</param>
public readonly record struct SceneOverlay(byte[] Pixels, int Pitch, int Width, int Height, uint[] Palette, byte Key);
