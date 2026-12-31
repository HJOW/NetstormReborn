// 시나리오 편집 화면의 문구 표다. 게임의 다른 번역표와 달리 설정 키 설명이 많아 화면 코드 가까이에 둔다. (2026-12-31 CP-NSMAP-5)
#include "client/EditorScenarioText.h"
#include "client/NsmapDocument.h"
#include <algorithm>
#include <array>
#include <iterator>
#include <utility>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 시나리오 화면의 문구 표가 있다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 자료다.
namespace {
using Row=std::array<std::string_view,6>; // 영어, 한국어, 일본어, 독일어, 프랑스어, 스페인어 순서다. kNsmapLanguages와 같다.
// ScenarioText와 같은 순서의 문구다.
constexpr std::array<Row,static_cast<std::size_t>(ScenarioText::Count)> kPhrases{{
    {{"Scenario","시나리오","シナリオ","Szenario","Scénario","Escenario"}}, // Scenario
    {{"Player start","플레이어 시작 설정","プレイヤーの開始設定","Spielerstart","Départ du joueur","Inicio del jugador"}}, // PlayerStart
    {{"General rules","제목과 규칙","タイトルとルール","Allgemeine Regeln","Règles générales","Reglas generales"}}, // General
    {{"Messages","메시지","メッセージ","Nachrichten","Messages","Mensajes"}}, // Messages
    {{"Languages","언어와 번역","言語と翻訳","Sprachen","Langues","Idiomas"}}, // Languages
    {{"All computer players","모든 AI 공통 설정","全AI共通設定","Alle Computergegner","Tous les joueurs IA","Todos los jugadores IA"}}, // AiCommon
    {{"Player {0}: use Player start","플레이어 {0}: 플레이어 시작 설정에서 편집","プレイヤー{0}: 開始設定で編集","Spieler {0}: siehe Spielerstart","Joueur {0} : voir Départ du joueur","Jugador {0}: ver Inicio del jugador"}}, // LocalPlayer
    {{"AI {0} (priest placed)","AI {0} (사제 있음)","AI {0} (司祭あり)","KI {0} (Priester vorhanden)","IA {0} (prêtre placé)","IA {0} (sacerdote colocado)"}}, // PriestPlaced
    {{"AI {0} (needs a priest)","AI {0} (사제 배치 필요)","AI {0} (司祭の配置が必要)","KI {0} (Priester fehlt)","IA {0} (prêtre requis)","IA {0} (falta sacerdote)"}}, // PriestNeeded
    {{"Save","저장","保存","Speichern","Enregistrer","Guardar"}}, // Save
    {{"Save changes","변경 저장","変更を保存","Änderungen speichern","Enregistrer les modifications","Guardar cambios"}}, // SaveChanges
    {{"Discard","취소","破棄","Verwerfen","Annuler","Descartar"}}, // Discard
    {{"Back","이전","戻る","Zurück","Retour","Volver"}}, // Back
    {{"File: {0}","파일: {0}","ファイル: {0}","Datei: {0}","Fichier : {0}","Archivo: {0}"}}, // File
    {{"File: {0} (not created yet)","파일: {0} (아직 만들지 않음)","ファイル: {0} (未作成)","Datei: {0} (noch nicht erstellt)","Fichier : {0} (pas encore créé)","Archivo: {0} (aún no creado)"}}, // NotSaved
    {{"Editing language: {0}","편집 언어: {0}","編集する言語: {0}","Bearbeitete Sprache: {0}","Langue modifiée : {0}","Idioma en edición: {0}"}}, // EditingLanguage
    {{"Default language: {0}","기본 언어: {0}","既定の言語: {0}","Standardsprache: {0}","Langue par défaut : {0}","Idioma predeterminado: {0}"}}, // DefaultLanguage
    {{"{0} not translated","번역 안 됨 {0}개","未翻訳 {0}件","{0} nicht übersetzt","{0} non traduits","{0} sin traducir"}}, // Untranslated
    {{"Make {0} the default","기본 언어로 지정: {0}","既定の言語にする: {0}","Als Standard festlegen: {0}","Définir par défaut : {0}","Usar por defecto: {0}"}}, // MakeDefault
    {{"Delete all text: {0}","번역 모두 지우기: {0}","翻訳をすべて削除: {0}","Alle Texte löschen: {0}","Supprimer les textes : {0}","Borrar los textos: {0}"}}, // RemoveLanguage
    {{"Edit: {0}","편집: {0}","編集: {0}","Bearbeiten: {0}","Modifier : {0}","Editar: {0}"}}, // EditLanguage
    {{"default","기본","既定","Standard","défaut","predeterminado"}}, // Default
    {{"Add a message","메시지 추가","メッセージを追加","Nachricht hinzufügen","Ajouter un message","Añadir mensaje"}}, // AddMessage
    {{"Add a button","버튼 추가","ボタンを追加","Schaltfläche hinzufügen","Ajouter un bouton","Añadir botón"}}, // AddButton
    {{"Add body text","본문 추가","本文を追加","Text hinzufügen","Ajouter un texte","Añadir texto"}}, // AddBody
    {{"Edit text","문구 편집","文章を編集","Text bearbeiten","Modifier le texte","Editar texto"}}, // EditText
    {{"Clear this translation","이 번역 지우기","この翻訳を消す","Übersetzung löschen","Effacer la traduction","Borrar la traducción"}}, // ClearTranslation
    {{"Delete","삭제","削除","Löschen","Supprimer","Eliminar"}}, // Remove
    {{"Delete in every language","모든 언어에서 삭제","すべての言語から削除","In allen Sprachen löschen","Supprimer dans toutes les langues","Eliminar en todos los idiomas"}}, // RemoveAll
    {{"Previous","이전 목록","前のページ","Vorherige","Précédents","Anteriores"}}, // Previous
    {{"Next","다음 목록","次のページ","Nächste","Suivants","Siguientes"}}, // Next
    {{"Text: {0}","본문: {0}","本文: {0}","Text: {0}","Texte : {0}","Texto: {0}"}}, // Body
    {{"Button: {0}","버튼: {0}","ボタン: {0}","Schaltfläche: {0}","Bouton : {0}","Botón: {0}"}}, // Button
    {{"(no text)","(본문 없음)","(本文なし)","(kein Text)","(aucun texte)","(sin texto)"}}, // Empty
    {{"Default text ({0}):","기본 문구 ({0}):","既定の文章 ({0}):","Standardtext ({0}):","Texte par défaut ({0}) :","Texto predeterminado ({0}):"}}, // BaseText
    {{"Mission briefing","미션 브리핑","ミッション説明","Einsatzbesprechung","Briefing de mission","Instrucciones de la misión"}}, // Briefing
    {{"Victory","승리","勝利","Sieg","Victoire","Victoria"}}, // Victory
    {{"Defeat","패배","敗北","Niederlage","Défaite","Derrota"}}, // Defeat
    {{"After {0} seconds","시작하고 {0}초 뒤","開始から{0}秒後","Nach {0} Sekunden","Après {0} secondes","Después de {0} segundos"}}, // After
    {{"AI {0}'s priest dies","AI {0}의 사제 사망","AI {0}の司祭が死亡","Priester von KI {0} stirbt","Mort du prêtre de l'IA {0}","Muere el sacerdote de IA {0}"}}, // PriestDead
    {{"AI {0}'s priest is captured","AI {0}의 사제 포획","AI {0}の司祭を捕獲","Priester von KI {0} gefangen","Capture du prêtre de l'IA {0}","Captura del sacerdote de IA {0}"}}, // PriestCaptured
    {{"AI {0}'s temple is half destroyed","AI {0}의 신전 반파","AI {0}の神殿が半壊","Tempel von KI {0} halb zerstört","Temple de l'IA {0} à moitié détruit","Templo de IA {0} medio destruido"}}, // TempleHalf
    {{"AI {0}'s temple is destroyed","AI {0}의 신전 파괴","AI {0}の神殿が崩壊","Tempel von KI {0} zerstört","Temple de l'IA {0} détruit","Templo de IA {0} destruido"}}, // TempleDead
    {{"Message opened by a button","버튼으로 여는 메시지","ボタンで開くメッセージ","Nachricht per Schaltfläche","Message ouvert par un bouton","Mensaje abierto por un botón"}}, // Named
    {{"Seconds after the start","시작하고 몇 초 뒤","開始から何秒後","Sekunden nach dem Start","Secondes après le début","Segundos después del inicio"}}, // Seconds
    {{"Message name (letters and digits)","메시지 이름 (영문과 숫자)","メッセージ名 (英数字)","Name der Nachricht (A-Z, 0-9)","Nom du message (lettres et chiffres)","Nombre del mensaje (letras y números)"}}, // MessageName
    {{"Continue","계속","続ける","Weiter","Continuer","Continuar"}}, // Continue
    {{"Open another message","다른 메시지 열기","別のメッセージを開く","Andere Nachricht öffnen","Ouvrir un autre message","Abrir otro mensaje"}}, // OpenMessage
    {{"Review Knowledge","지식 보기","知識を見る","Wissen ansehen","Voir le savoir","Ver conocimiento"}}, // Knowledge
    {{"Leave Mission","미션 나가기","ミッションを出る","Einsatz verlassen","Quitter la mission","Salir de la misión"}}, // Leave
    {{"Next Mission","다음 미션","次のミッション","Nächster Einsatz","Mission suivante","Siguiente misión"}}, // NextMission
    {{"Map name of the next mission","다음 미션의 맵 이름","次のミッションのマップ名","Kartenname des nächsten Einsatzes","Nom de la carte suivante","Nombre del mapa siguiente"}}, // MissionName
    {{"Write your message here.","여기에 내용을 쓰세요.","ここに内容を書いてください。","Hier Text eingeben.","Écrivez votre message ici.","Escribe aquí el mensaje."}}, // NewBody
    {{"formula","식","式","Formel","formule","fórmula"}}, // Expression
    {{"shared value","공통값","共通値","gemeinsamer Wert","valeur commune","valor común"}}, // Inherited
    {{"empty = shared value","비우면 공통값","空欄 = 共通値","leer = gemeinsamer Wert","vide = valeur commune","vacío = valor común"}}, // EmptyInherits
    {{"These values apply to every AI first","모든 AI에 먼저 적용되는 값입니다","全AIに先に適用される値です","Gilt zuerst für alle KI-Spieler","Appliqué d'abord à toutes les IA","Se aplica primero a todas las IA"}}, // CommonFirst
    {{"AllyList: allied player numbers; 1 is you","AllyList: 동맹 번호 목록. 1은 플레이어","AllyList: 同盟の番号。1はプレイヤー","AllyList: Verbündete; 1 sind Sie","AllyList : numéros alliés ; 1 = vous","AllyList: números aliados; 1 eres tú"}}, // AllyHelp
    {{"Tech and Ability use the English key names","Tech와 Ability는 영문 이름으로 씁니다","TechとAbilityは英語名で書きます","Tech und Ability: englische Namen","Tech et Ability : noms anglais","Tech y Ability usan nombres en inglés"}}, // KeyHelp
    {{"This text cannot be used. Button text cannot contain commas or line breaks.","쓸 수 없는 문구입니다. 버튼 문구에는 쉼표와 줄바꿈을 넣을 수 없습니다.","使えない文章です。ボタンにはカンマと改行を入れられません。","Dieser Text ist nicht möglich. Schaltflächen dürfen keine Kommas oder Zeilenumbrüche enthalten.","Texte impossible. Un bouton ne peut contenir ni virgule ni saut de ligne.","Texto no válido. Un botón no puede llevar comas ni saltos de línea."}}, // Rejected
    {{"The text is too long.","문구가 너무 깁니다.","文章が長すぎます。","Der Text ist zu lang.","Le texte est trop long.","El texto es demasiado largo."}}, // TooLong
    {{"This value cannot be used here.","쓸 수 없는 값입니다.","使えない値です。","Dieser Wert ist hier nicht möglich.","Cette valeur n'est pas valide.","Este valor no es válido."}}, // Invalid
    {{"Some {0} text was not carried over because that file's settings or messages differ. The old files are unchanged.","설정이나 메시지 구성이 달라 {0} 문구 일부를 옮기지 못했습니다. 원래 파일은 그대로 있습니다.","設定やメッセージの構成が違うため、{0}の文章の一部を移せませんでした。元のファイルはそのままです。","Einige Texte ({0}) wurden nicht übernommen, weil Einstellungen oder Nachrichten abweichen. Die alten Dateien bleiben unverändert.","Certains textes ({0}) n'ont pas été repris car les réglages ou messages diffèrent. Les anciens fichiers sont intacts.","Algunos textos ({0}) no se copiaron porque los ajustes o mensajes son distintos. Los archivos antiguos no cambian."}}, // Merged
    {{"The map {0} is damaged and cannot be opened.","{0} 맵이 손상되어 열 수 없습니다.","マップ{0}は壊れているため開けません。","Die Karte {0} ist beschädigt und kann nicht geöffnet werden.","La carte {0} est endommagée et ne peut pas être ouverte.","El mapa {0} está dañado y no se puede abrir."}}, // Damaged
    {{"The map {0} was made with a newer version of the game.","{0} 맵은 더 새로운 버전에서 만들었습니다.","マップ{0}は新しいバージョンで作られています。","Die Karte {0} wurde mit einer neueren Version erstellt.","La carte {0} a été créée avec une version plus récente.","El mapa {0} se creó con una versión más nueva."}}, // Newer
    {{"The map was not saved ({0}).","맵을 저장하지 못했습니다 ({0}).","マップを保存できませんでした ({0})。","Die Karte wurde nicht gespeichert ({0}).","La carte n'a pas été enregistrée ({0}).","No se guardó el mapa ({0})."}}, // SaveFailed
    {{"The map file was changed by another program. It was not overwritten.","다른 프로그램이 맵 파일을 바꿔 덮어쓰지 않았습니다.","別のプログラムがマップを変更したため、上書きしませんでした。","Ein anderes Programm hat die Karte geändert. Sie wurde nicht überschrieben.","Un autre programme a modifié la carte. Elle n'a pas été remplacée.","Otro programa cambió el mapa. No se ha sobrescrito."}}, // Changed
    {{"A map with this name already exists.","같은 이름의 맵이 이미 있습니다.","同じ名前のマップがあります。","Eine Karte mit diesem Namen existiert bereits.","Une carte porte déjà ce nom.","Ya existe un mapa con ese nombre."}}, // NameTaken
}};
constexpr Row kNames{"English","한국어","日本語","Deutsch","Français","Español"}; // 각 언어로 쓴 이름이다.
// 언어 이름의 자리다. 모르는 언어는 영어 자리다.
std::size_t Index(std::string_view language) { const auto found=std::find(std::begin(kNsmapLanguages),std::end(kNsmapLanguages),language);return found==std::end(kNsmapLanguages) ? 0U : static_cast<std::size_t>(found-std::begin(kNsmapLanguages)); }
}
std::string ScenarioPhrase(ScenarioText text,std::string_view language) { return std::string(kPhrases.at(static_cast<std::size_t>(text))[Index(language)]); }
std::string ScenarioPhrase(ScenarioText text,std::string_view language,std::string_view value) { auto result=ScenarioPhrase(text,language);if (const auto at=result.find("{0}");at!=result.npos) result.replace(at,3,value);return result; } // 문구마다 넣을 자리는 하나뿐이다.
std::string ScenarioLanguageName(std::string_view language) { const auto index=Index(language);return index || language=="english" ? std::string(kNames[index]) : std::string(language); }
}
