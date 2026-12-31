using System.Net;
using Netstorm.Client.Display;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

// 캠페인 미션을 준비하고 진행하는 네임스페이스다. 이 파일에는 MissingFortNotice 형식이 있다.
namespace Netstorm.Client.Mission;

/// <summary>맵 파일(fort)이 없는 미션을 골랐을 때 게임을 끝내지 않고 알리는 11.01 안내다.</summary>
/// <remarks>
/// 사용법: MissionBegin·StartDemo를 처리하기 전에 <see cref="Find"/>로 확인하고, 값이 있으면 <see cref="Body"/>를 안내 창에 넘긴다.
/// 원본 자료의 사용자 캠페인 Temple·Strike·Sun·george1은 대본만 있고 fort가 없어 고르면 종료됐다.
/// 2026-12-25 DN 2.451에서 사용자 결정(R7-03)으로 추가했다.
/// </remarks>
public static class MissingFortNotice
{
    /// <summary>미션 대본은 있으나 맵 파일이 없으면 그 맵 이름을 돌려준다.</summary>
    /// <param name="configuration">현재 언어·경로 설정과 파일 읽기 경계다.</param>
    /// <param name="mission">시작하려는 미션 이름이다.</param>
    /// <returns>없는 맵 이름이다. 맵이 있거나 대본 자체가 없으면 null이며 뒤의 원래 시작 경로가 처리한다.</returns>
    /// <param name="reader">미션이 쓸 파일 읽기다. 없으면 설정의 읽기를 쓴다.</param>
    public static string? Find(ConfigInterface configuration, string mission, Func<string, byte[]?>? reader = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrEmpty(mission);
        if ((reader ?? configuration.Reader) is not { } read || read(configuration.PathSpec("missionSpec", mission)) is not { } bytes) return null;
        // 익명 객체로 읽어 진행 중인 미션의 등록 이름과 조회 우선권을 바꾸지 않는다.
        using var script = new Config(configuration.Registry);
        script.LoadBytes(bytes);
        if (!script.IsValid()) return null;
        string fort = script.Get("loadFort") is { Length: > 0 } named ? named : mission;
        return read(configuration.PathSpec("fortSpec", fort)) is null ? fort : null;
    }

    /// <summary>안내 창 본문을 현재 표시 언어로 만든다.</summary>
    /// <param name="language">원문 언어 번호다.</param>
    /// <param name="fort">없는 맵 이름이며 확장자는 붙이지 않는다.</param>
    /// <returns>HTML 창 공장에 바로 넘길 수 있는 본문이다.</returns>
    public static string Body(uint language, string fort)
    {
        string file = WebUtility.HtmlEncode(fort) + ".fort";
        (string title, string message, string ok) = language switch
        {
            ProductPresentation.FrenchLanguage => ("Carte introuvable", $"Le fichier de carte {file} est introuvable.<br>Cette mission ne peut pas commencer.", "OK"),
            ProductPresentation.GermanLanguage => ("Karte nicht gefunden", $"Die Kartendatei {file} fehlt.<br>Diese Mission kann nicht gestartet werden.", "OK"),
            ProductPresentation.SpanishLanguage => ("Mapa no encontrado", $"Falta el archivo de mapa {file}.<br>No se puede iniciar esta misión.", "OK"),
            ProductPresentation.JapaneseLanguage => ("マップがありません", $"マップファイル {file} がありません。<br>このミッションは開始できません。", "OK"),
            ProductPresentation.KoreanLanguage => ("맵 파일 없음", $"맵 파일 {file}이 없습니다.<br>이 미션은 시작할 수 없습니다.", "확인"),
            _ => ("Map not found", $"The map file {file} is missing.<br>This mission cannot be started.", "OK"),
        };
        return $"<h2>{title}</h2>\n<p>{message}\n$Button={ok},Tell,Blank\n";
    }
}
