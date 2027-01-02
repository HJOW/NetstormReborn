using System.Numerics;

// 3D 장면의 지도·지형·모델·카메라 계산을 담는 네임스페이스다.
namespace Netstorm.Three.Scene;

/// <summary>다리 칸의 상태다.</summary>
public enum BridgeState
{
    /// <summary>보통 나무 다리다.</summary>
    Normal,
    /// <summary>금이 간 다리다.</summary>
    Cracked,
    /// <summary>강화되어 부서지지 않는 하얀 다리다.</summary>
    Hard,
}

/// <summary>다리 칸 하나다.</summary>
/// <param name="State">상태다.</param>
/// <param name="Broken">끝이 부러진 칸이면 부러진 쪽이다. 0 북(화면 위), 1 동, 2 남, 3 서이고 온전한 칸은 -1이다.</param>
public readonly record struct BridgeCell(BridgeState State, int Broken = -1);

/// <summary>
/// 다리 칸마다 어떤 모델을 어디에 놓을지 정한다. Build의 결과를 모델별로 합쳐 그린다.
/// 상자로 만든 임시 다리를 Meshy 모델로 바꾸면서 추가했다(2027-01-02).
/// </summary>
public static class BridgeLayout
{
    /// <summary>온전한 바닥의 모델 이름이다. 순서는 <see cref="BridgeState"/>와 같다.</summary>
    private static readonly string[] Decks = ["bridge-deck", "bridge-cracked", "bridge-hard"];
    /// <summary>난간의 모델 이름이다. 길이 방향은 X다.</summary>
    public const string Rail = "bridge-rail";
    /// <summary>끝이 부러진 바닥의 모델 이름이다. 부러진 쪽은 +Z다.</summary>
    public const string End = "bridge-end";
    /// <summary>강화된 다리의 부러진 끝이다.</summary>
    public const string HardEnd = "bridge-end-hard";

    /// <summary>바닥 윗면의 높이다. 그림자가 놓이는 높이 0.03보다 낮아야 한다.</summary>
    private const float DeckTop = 0.02f;
    /// <summary>난간 윗면의 높이다.</summary>
    private const float RailTop = 0.10f;
    /// <summary>난간의 두께와 높이다.</summary>
    private const float RailWidth = 0.13f, RailHeight = 0.30f;
    /// <summary>바닥의 두께다.</summary>
    private const float DeckHeight = 0.16f;
    /// <summary>세로 난간을 조금 낮추는 양이다. 모서리에서 두 난간의 윗면이 겹쳐 깜빡이는 것을 막는다.</summary>
    private const float RailStep = 0.008f;

    /// <summary>놓을 모델 이름과 자리를 모두 돌려준다. 행렬은 <see cref="Size"/>로 맞춘 모델(가로·세로 가운데가 0, 윗면이 0)에 곱한다.</summary>
    /// <param name="bridges">다리 칸과 상태다. 칸 (x, y)는 월드의 x~x+1, y~y+1을 차지한다.</param>
    /// <param name="walkable">걸어서 지날 수 있는 칸인지 알려 주는 함수다. 섬과 다리가 해당한다.</param>
    public static List<(string Model, Matrix4x4 Place)> Build(IEnumerable<KeyValuePair<(int X, int Y), BridgeCell>> bridges, Func<int, int, bool> walkable)
    {
        var places = new List<(string, Matrix4x4)>();
        // 칸마다 바닥 하나와, 열린 쪽의 난간을 놓는다
        foreach (var ((x, y), cell) in bridges)
        {
            var center = new Vector3(x + 0.5f, DeckTop, y + 0.5f);
            if (cell.Broken >= 0)
            {
                places.Add((cell.State == BridgeState.Hard ? HardEnd : End, Turn(2 - cell.Broken) * Matrix4x4.CreateTranslation(center)));
                continue;
            }
            bool left = walkable(x - 1, y), right = walkable(x + 1, y), up = walkable(x, y - 1), down = walkable(x, y + 1);
            // 널은 걷는 방향과 엇갈리게 놓는다. 강화된 모델만 널이 X 방향이다
            bool alongX = (left ? 1 : 0) + (right ? 1 : 0) >= (up ? 1 : 0) + (down ? 1 : 0);
            places.Add((Decks[(int)cell.State], Turn(alongX != (cell.State == BridgeState.Hard) ? 0 : 1) * Matrix4x4.CreateTranslation(center)));
            const float Side = 0.5f - RailWidth / 2;
            if (!up) AddRail(0, -Side, 0);
            if (!down) AddRail(0, Side, 0);
            if (!left) AddRail(-Side, 0, 1);
            if (!right) AddRail(Side, 0, 1);

            // 칸 가운데에서 옆으로 옮긴 자리에 난간을 놓는다
            void AddRail(float dx, float dz, int turn) => places.Add((Rail, Turn(turn) * Matrix4x4.CreateTranslation(center.X + dx, RailTop - turn * RailStep, center.Z + dz)));
        }
        return places;

        // 위에서 볼 때 시계 반대 방향으로 90도씩 돌린다
        static Matrix4x4 Turn(int quarters) => Matrix4x4.CreateRotationY(quarters * MathF.PI / 2);
    }

    /// <summary>모델을 맞출 크기다. 칸 하나가 1이다.</summary>
    /// <param name="model">모델 이름이다.</param>
    public static Vector3 Size(string model) => model == Rail ? new Vector3(1, RailHeight, RailWidth) : new Vector3(1, DeckHeight, 1);
}
