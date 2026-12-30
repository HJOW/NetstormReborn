using Netstorm.Assets;

// 화면 확대 필터의 네임스페이스다. 이 파일에는 ShapeMethods 형식이 있다.
namespace Netstorm.Upscale;

/// <summary>
/// 채택안(adopted)에서 셰이프마다 쓸 확대 방식을 정한다. 유닛·건물·효과는 AI, 지형·정보창 초상·UI 그림은 MMPX다.
/// 사용법: <c>ShapeMethods.UsesAi(그림)</c>. 근거는 2026-12-24 사용자 결정 D-ENH-1이다(지형 타일은 AI에서 규칙 무늬, 초상은 색 띠가 보였다).
/// </summary>
/// <remarks>2026-12-25 DN-ENH-1에서 추가했다.</remarks>
public static class ShapeMethods
{
    /// <summary>채택안 방식 식별자다.</summary>
    public const string Adopted = "adopted";

    /// <summary>이어 붙여 그리는 지형·섬 가장자리·구름 타일이다.</summary>
    public static readonly IReadOnlySet<string> Terrain = new HashSet<string>(StringComparer.Ordinal)
        { "isle", "isleBig", "island", "islandStalag", "fringe", "edgeFarm", "platform", "RUIN", "mcloud", "playerIsland", "battleIsland", "challengeIsland" };

    /// <summary>글자와 기호가 들어간 창·아이콘 그림이다.</summary>
    public static readonly IReadOnlySet<string> Interface = new HashSet<string>(StringComparer.Ordinal) { "fortGump", "icon", "puzzlePiece" };

    /// <summary>정보창 초상의 크기다. 초상은 유닛 블록 안에 이 크기로 한 장씩 있고 rainCannon만 폭이 1 작다.</summary>
    private const int PortraitWidth = 153, PortraitHeight = 122;

    /// <summary>블록의 타입 이름이다. 목록 밖이면 빈 문자열이다.</summary>
    /// <param name="block">셰이프 블록 번호다.</param>
    public static string TypeName(int block) => block < TypeLoadOrder.Names.Count ? TypeLoadOrder.Names[block] : "";

    /// <summary>정보창 초상 그림인지 크기로 판단한다.</summary>
    /// <param name="image">원본 그림이다.</param>
    public static bool IsPortrait(IndexedImage image) => image.Height == PortraitHeight && image.Width is PortraitWidth or PortraitWidth - 1;

    /// <summary>채택안에서 AI 색을 쓰는 그림인지 정한다.</summary>
    /// <param name="picture">원본 그림이다.</param>
    /// <returns>AI를 쓰면 참이다. 색이 하나뿐인 그림(그림자 등)은 결과가 MMPX와 같으므로 거짓이다.</returns>
    public static bool UsesAi(SourcePicture picture)
    {
        string type = TypeName(picture.Block);
        if (Terrain.Contains(type) || Interface.Contains(type) || IsPortrait(picture.Image)) return false;
        int first = -1;
        // 서로 다른 불투명 색 번호가 둘 이상인지 본다.
        for (int i = 0; i < picture.Image.Indices.Length; i++)
        {
            if (!picture.Image.Opaque[i]) continue;
            if (first < 0) first = picture.Image.Indices[i];
            else if (picture.Image.Indices[i] != first) return true;
        }
        return false;
    }
}
