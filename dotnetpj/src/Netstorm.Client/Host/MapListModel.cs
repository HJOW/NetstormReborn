// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 MapListText, MapListView, MapListModel 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>커스텀 맵 목록 창의 문구다. 값의 순서는 <see cref="MapListModel"/>의 문구 표와 같다.</summary>
/// <remarks>2027-01-01 2.522(DN-MAPLIST-1)에서 추가했다.</remarks>
public enum MapListText
{
    /// <summary>창의 제목이다.</summary>
    Title,
    /// <summary>검색 칸의 이름표다.</summary>
    Search,
    /// <summary>검색어에 맞는 맵이 없을 때의 글이다.</summary>
    Empty,
    /// <summary>새 맵 버튼이다.</summary>
    Create,
    /// <summary>취소 버튼이다.</summary>
    Cancel,
}

/// <summary>거른 목록에서 지금 보이는 한 페이지다.</summary>
/// <param name="Page">0부터 세는 페이지 번호다.</param>
/// <param name="Pages">전체 페이지 수다. 맞는 맵이 없어도 1이다.</param>
/// <param name="Found">검색어에 맞는 맵의 수다.</param>
/// <param name="Rows">이 페이지에 보일 맵의 원래 번호다.</param>
public sealed record MapListView(int Page, int Pages, int Found, IReadOnlyList<int> Rows);

/// <summary>커스텀 맵 목록 창의 검색과 페이지 계산이다. 화면과 파일을 다루지 않는다.</summary>
/// <remarks>cpppj client/MapListModel과 같은 규칙이며 shared/editor-map-list의 표본으로 맞춘다. 2027-01-01 2.522에서 추가했다.</remarks>
public static class MapListModel
{
    /// <summary>메뉴 한 줄의 픽셀 높이다.</summary>
    public const int RowHeight = 17;

    /// <summary>한 페이지의 최소·최대 줄 수와, 목록 말고 제목·검색 칸·버튼이 쓰도록 남기는 화면 높이다.</summary>
    private const int MinimumRows = 10, MaximumRows = 25, Reserved = 200;

    /// <summary>문구마다 여섯 언어의 글이다. 언어 순서는 <see cref="NsmapDocument.KnownLanguages"/>와 같다.</summary>
    private static readonly string[][] Phrases =
    [
        ["Load Battle Map", "전투 맵 불러오기", "戦闘マップを読み込む", "Schlachtkarte laden", "Charger la carte de bataille", "Cargar mapa de batalla"],
        ["Search", "검색", "検索", "Suche", "Recherche", "Buscar"],
        ["No matching maps", "맞는 맵이 없습니다", "一致するマップがありません", "Keine passenden Karten", "Aucune carte trouvée", "No hay mapas coincidentes"],
        ["Create New Map", "새 맵 만들기", "新しいマップを作成", "Neue Karte erstellen", "Créer une nouvelle carte", "Crear nuevo mapa"],
        ["Cancel", "취소", "キャンセル", "Abbrechen", "Annuler", "Cancelar"],
    ];

    /// <summary>그 언어의 문구를 준다. 모르는 언어는 영어다.</summary>
    /// <param name="text">문구다.</param>
    /// <param name="language">게임 언어의 영어 이름이다.</param>
    public static string Phrase(MapListText text, string language)
    {
        int at = NsmapDocument.KnownLanguages.ToList().IndexOf(language);
        return Phrases[(int)text][Math.Max(0, at)];
    }

    /// <summary>논리 화면 높이에 맞는 한 페이지의 줄 수다.</summary>
    /// <param name="screenHeight">논리 화면 높이다.</param>
    public static int PageRows(int screenHeight) => Math.Clamp((screenHeight - Reserved) / RowHeight, MinimumRows, MaximumRows);

    /// <summary>비교를 위해 영문 대문자를 소문자로, 밑줄을 공백으로 바꾼다. 그 밖의 글자는 그대로 둔다.</summary>
    /// <param name="text">맵 이름이나 검색어다.</param>
    private static string Fold(string text) => string.Concat(text.Select(letter => letter is >= 'A' and <= 'Z' ? (char)(letter + 32) : letter == '_' ? ' ' : letter));

    /// <summary>목록을 거르고 한 페이지를 만든다. 원래 순서를 지킨다.</summary>
    /// <param name="names">전체 맵 이름이다.</param>
    /// <param name="query">검색어다. 앞뒤의 공백은 무시한다.</param>
    /// <param name="page">원하는 페이지다. 범위를 벗어나면 가까운 끝으로 맞춘다.</param>
    /// <param name="rows">한 페이지의 줄 수다.</param>
    public static MapListView View(IReadOnlyList<string> names, string query, int page, int rows)
    {
        ArgumentNullException.ThrowIfNull(names); ArgumentNullException.ThrowIfNull(query);
        string key = Fold(query).Trim(' ');
        int[] found = [.. Enumerable.Range(0, names.Count).Where(index => Fold(names[index]).Contains(key, StringComparison.Ordinal))];
        int size = Math.Max(1, rows), pages = Math.Max(1, (found.Length + size - 1) / size), current = Math.Clamp(page, 0, pages - 1);
        return new MapListView(current, pages, found.Length, [.. found.Skip(current * size).Take(size)]);
    }
}
