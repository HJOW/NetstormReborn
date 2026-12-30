// 모드 관리 화면의 여섯 언어 문구와 본문 조각이다. 모드가 준 글자는 게임 명령으로 읽히지 않게 바꿔 넣는다.
using System.Text;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ModManagementWords, ModManagementPage 형식이 있다.
namespace Netstorm.Client.Host.Modding;

/// <summary>관리 화면의 고정 문구다.</summary>
/// <param name="Title">화면과 옵션 행의 이름이다.</param><param name="Import">파일 가져오기다.</param><param name="Refresh">새로 고침이다.</param><param name="Close">닫기다.</param><param name="Back">뒤로다.</param>
/// <param name="On">켜진 상태다.</param><param name="Off">꺼진 상태다.</param><param name="Enable">켜기다.</param><param name="Disable">끄기다.</param><param name="Remove">삭제다.</param>
/// <param name="RemoveQuestion">삭제 확인이다.</param><param name="Replace">교체다.</param><param name="ReplaceQuestion">교체 확인이다.</param><param name="Cancel">취소다.</param><param name="Empty">빈 목록이다.</param>
/// <param name="Next">적용 시점 안내다.</param><param name="Error">오류다.</param><param name="Version">버전이다.</param><param name="Author">제작자다.</param><param name="Description">설명이다.</param>
/// <param name="Missing">실행 자료가 없을 때의 안내다.</param>
internal sealed record ModManagementWords(string Title, string Import, string Refresh, string Close, string Back, string On, string Off, string Enable, string Disable, string Remove,
    string RemoveQuestion, string Replace, string ReplaceQuestion, string Cancel, string Empty, string Next, string Error, string Version, string Author, string Description, string Missing);

/// <summary>본문을 만드는 도구다. 원본 HTML에는 글자 이스케이프가 없어 명령 기호를 코드 표기로 바꾼다.</summary>
/// <remarks>2026-12-25 MOD-5a2(2.456)에서 cpppj <c>client/ClientModManager.cpp</c>의 문구와 <c>Literal</c>·<c>Button</c>을 옮겼다.</remarks>
public static class ModManagementPage
{
    /// <summary>관리 화면을 여는 Tell 대상이다. 동작은 뒤에 <c>(동작,id)</c>로 붙인다.</summary>
    public const string Target = "Patch1101.Mods";
    /// <summary>한 줄의 글자 수다. 좁은 창에서 긴 글이 넘치지 않게 한다.</summary>
    private const int LineWidth = 36;

    /// <summary>언어 번호의 문구다. 지원하지 않는 번호는 영어다.</summary>
    /// <param name="language">원본 언어 번호다.</param>
    internal static ModManagementWords Words(uint language) => language switch
    {
        7 => new("모드 관리", "파일 가져오기", "새로 고침", "닫기", "뒤로", "켜짐", "꺼짐", "켜기", "끄기", "삭제", "이 모드를 삭제하시겠습니까?", "교체", "설치된 같은 ID의 모드를 교체하시겠습니까?", "취소", "설치한 모드가 없습니다.", "변경 사항은 다음 미션부터 적용됩니다.", "오류", "버전", "제작자", "설명", "모드 실행 자료가 없습니다. 배포 파일을 다시 압축 해제해 주세요."),
        5 => new("Mod管理", "ファイルを読み込む", "更新", "閉じる", "戻る", "オン", "オフ", "有効にする", "無効にする", "削除", "このModを削除しますか？", "置き換える", "同じIDのModを置き換えますか？", "キャンセル", "Modはありません。", "変更は次のミッションから適用されます。", "エラー", "バージョン", "作者", "説明", "Modの実行ファイルがありません。配布ファイルを展開し直してください。"),
        3 => new("Mods verwalten", "Datei importieren", "Aktualisieren", "Schließen", "Zurück", "An", "Aus", "Aktivieren", "Deaktivieren", "Löschen", "Diesen Mod löschen?", "Ersetzen", "Installierten Mod mit derselben ID ersetzen?", "Abbrechen", "Keine Mods installiert.", "Änderungen gelten ab der nächsten Mission.", "Fehler", "Version", "Autor", "Beschreibung", "Mod-Dateien fehlen. Bitte das Spielarchiv erneut entpacken."),
        2 => new("Gestion des mods", "Importer un fichier", "Actualiser", "Fermer", "Retour", "Activé", "Désactivé", "Activer", "Désactiver", "Supprimer", "Supprimer ce mod ?", "Remplacer", "Remplacer le mod installé du même ID ?", "Annuler", "Aucun mod installé.", "Les changements prennent effet à la prochaine mission.", "Erreur", "Version", "Auteur", "Description", "Fichiers de mods manquants. Extrayez à nouveau l’archive du jeu."),
        4 => new("Gestionar mods", "Importar archivo", "Actualizar", "Cerrar", "Volver", "Activado", "Desactivado", "Activar", "Desactivar", "Eliminar", "¿Eliminar este mod?", "Reemplazar", "¿Reemplazar el mod instalado con el mismo ID?", "Cancelar", "No hay mods instalados.", "Los cambios se aplican en la siguiente misión.", "Error", "Versión", "Autor", "Descripción", "Faltan archivos de mods. Extraiga de nuevo el archivo del juego."),
        _ => new("Manage Mods", "Import File", "Refresh", "Close", "Back", "On", "Off", "Enable", "Disable", "Remove", "Remove this mod?", "Replace", "Replace the installed mod with the same ID?", "Cancel", "No mods installed.", "Changes apply to the next mission.", "Error", "Version", "Author", "Description", "Mod runtime assets are missing. Extract the game archive again."),
    };

    /// <summary>옵션 메뉴에 넣는 행 이름이다.</summary>
    /// <param name="language">원본 언어 번호다.</param>
    public static string Label(uint language) => Words(language).Title;
    /// <summary>모드 관리 화면의 Tell 대상인지다.</summary>
    /// <param name="target">Tell 대상이다.</param>
    public static bool IsTarget(string target) => target == Target || target.StartsWith(Target + "(", StringComparison.Ordinal);
    /// <summary>배포 자료가 없어 관리 화면을 만들 수 없을 때의 본문이다. 자세한 오류는 로그에 있다.</summary>
    /// <param name="language">원본 언어 번호다.</param>
    public static string UnavailableBody(uint language)
    {
        ModManagementWords words = Words(language);
        return $"<h2>{words.Title}</h2>\n<p>{Literal(words.Missing)}\n{CloseButton(words)}";
    }
    /// <summary>창을 닫는 단추다.</summary>
    internal static string CloseButton(ModManagementWords words) => $"$Button={words.Close},Tell,Blank\n";
    /// <summary>관리 동작 단추다. 모드가 정한 이름은 넣지 않고 검증한 id만 넣는다.</summary>
    /// <param name="label">고정 문구다.</param><param name="action">동작 이름이다.</param><param name="id">검증한 모드 id다. 없으면 빈 문자열이다.</param>
    internal static string Button(string label, string action, string id = "") => $"$Button={label},Tell,{Target}({action}{(id.Length == 0 ? "" : "," + id)})\n";

    /// <summary>
    /// 모드가 준 글자를 화면용으로 바꾼다. 태그·명령·치환에 쓰는 <c>&lt; &gt; $ ~ { }</c>는 <c>[U+0024]</c>처럼 코드로 보이고, 긴 줄은 단어 사이에서 나눈다.
    /// </summary>
    /// <param name="value">원문이다.</param><param name="limit">보일 글자 수다. 넘으면 말줄임표를 붙인다.</param>
    public static string Literal(string value, int limit = 180)
    {
        var result = new StringBuilder();
        int count = 0, column = 0, at = 0;
        // 보조 문자도 한 글자로 센다.
        for (; at < value.Length && count < limit; count++)
        {
            bool valid = Rune.TryGetRuneAt(value, at, out Rune rune);
            int width = valid ? rune.Utf16SequenceLength : 1;
            char c = value[at];
            if (column >= LineWidth && c != ' ') { result.Append("<br>"); column = 0; }
            if (c is '<' or '>' or '$' or '~' or '{' or '}' or '\0') { result.Append($"[U+{(int)c:X4}]"); column += 8; }
            else if (c == '\n') { result.Append("<br>"); column = 0; }
            else if (c == ' ')
            {
                int end = value.AsSpan(at + 1).IndexOfAny(" \r\n\t"), length = 0;
                foreach (Rune _ in (end < 0 ? value.AsSpan(at + 1) : value.AsSpan(at + 1, end)).EnumerateRunes()) length++; // 다음 단어의 글자 수다.
                if (column != 0 && column + 1 + length > LineWidth) { result.Append("<br>"); column = 0; }
                else if (column != 0) { result.Append(' '); column++; }
            }
            else if (c < 0x20 || c == 0x7f) { result.Append(' '); column++; }
            else { if (valid) result.Append(value.AsSpan(at, width)); else result.Append('?'); column++; }
            at += width;
        }
        if (at < value.Length) result.Append("...");
        return result.ToString();
    }
}
