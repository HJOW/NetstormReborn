// 공통 ui.json의 CP 제품 본문·스커미시 문구다. 글꼴은 외부 파일을 사용한다.
constexpr std::string_view kGermanProduct=R"NS([Credits]
<background="nsstart">
<h2>{H2}NetStorm 11.01 Patch-Credits</h2>
<p>{Text}
Version: {version}<br>
Entwicklung und NetStorm 11.01-Patch: HJOW.<br>
Copyright 2026 HJOW<br>
<p>
Entwickelt mit KI-Unterstützung OpenAI Codex und ChatGPT.<br>
KI wurde zur Unterstützung der Analyse, Programmierung, Dokumentation und Verifizierung eingesetzt.<br>
<p>
Die ursprünglichen Spieleentwickler werden in den ursprünglichen Credits-Einträgen erwähnt.
$Button=Zurück,Tell,Credits
$Button=Abbrechen,Tell,Blank

[SetDifficulty]
<$Config,difficulty={param.1}>
<$MenuJustClosed,0>

[ResetAll]
<h2>Alles zurücksetzen</h2>
<p>Alle Einstellungen und Kampagnenfortschritt zurücksetzen?<br>
Das Spiel wird nach dem Zurücksetzen geschlossen.
$Button=Alles zurücksetzen,Tell,Patch1101.ResetAllConfirmed
$Button=Abbrechen,Tell,Blank

[Skirmish]
<h2>Scharmützel</h2>
[SkirmishCount]
<h2>Scharmützel</h2>
[SkirmishAi]
<h2>Scharmützel</h2>
[SkirmishBans]
<h2>Scharmützel</h2>
)NS"; // german 추가 제품 본문이다.
constexpr std::string_view kGermanCreditsLabel="Netstorm 11.01 Patch-Credits"; // 세 번째 Credits 행이다.
constexpr std::string_view kGermanAboutPatch="NetStorm 11.01 Patch von HJOW.<br>"; // 버전 창 패치 줄이다.
constexpr std::string_view kGermanSkirmishLabel="Scharmützel"; // 스커미시 메뉴 이름이다.
constexpr std::string_view kFrenchProduct=R"NS([Credits]
<background="nsstart">
<h2>{H2}NetStorm Crédits du patch 11.01</h2>
<p>{Text}
Version : {version}<br>
Développement et NetStorm Patch 11.01 : HJOW.<br>
Copyright 2026 HJOW<br>
<p>
Développé avec l'aide de l'IA en utilisant OpenAI Codex et ChatGPT.<br>
L’IA a été utilisée pour faciliter l’analyse, la programmation, la documentation et la vérification.<br>
<p>
Les créateurs du jeu original sont reconnus dans les entrées de crédits originaux.
$Button=Retour,Tell,Credits
$Button=Annuler,Tell,Blank

[SetDifficulty]
<$Config,difficulty={param.1}>
<$MenuJustClosed,0>

[ResetAll]
<h2>Tout réinitialiser</h2>
<p>Réinitialiser tous les paramètres et la progression de la campagne ?<br>
Le jeu se fermera après la réinitialisation.
$Button=Tout réinitialiser,Tell,Patch1101.ResetAllConfirmed
$Button=Annuler,Tell,Blank

[Skirmish]
<h2>Escarmouche</h2>
[SkirmishCount]
<h2>Escarmouche</h2>
[SkirmishAi]
<h2>Escarmouche</h2>
[SkirmishBans]
<h2>Escarmouche</h2>
)NS"; // french 추가 제품 본문이다.
constexpr std::string_view kFrenchCreditsLabel="Netstorm Crédits du patch 11.01"; // 세 번째 Credits 행이다.
constexpr std::string_view kFrenchAboutPatch="NetStorm Patch 11.01 par HJOW.<br>"; // 버전 창 패치 줄이다.
constexpr std::string_view kFrenchSkirmishLabel="Escarmouche"; // 스커미시 메뉴 이름이다.
constexpr std::string_view kSpanishProduct=R"NS([Credits]
<background="nsstart">
<h2>{H2}NetStorm Créditos del parche 11.01</h2>
<p>{Text}
Versión: {version}<br>
Desarrollo y NetStorm Parche 11.01: HJOW.<br>
Copyright 2026 HJOW<br>
<p>
Desarrollado con asistencia de IA utilizando OpenAI Codex y ChatGPT.<br>
Se utilizó IA para ayudar en el análisis, la programación, la documentación y la verificación.<br>
<p>
Los creadores originales del juego son reconocidos en las entradas de créditos originales.
$Button=Volver,Tell,Credits
$Button=Cancelar,Tell,Blank

[SetDifficulty]
<$Config,difficulty={param.1}>
<$MenuJustClosed,0>

[ResetAll]
<h2>Restablecer todo</h2>
<p>¿Restablecer todas las configuraciones y el progreso de la campaña?<br>
El juego se cerrará después de reiniciarse.
$Button=Restablecer todo,Tell,Patch1101.ResetAllConfirmed
$Button=Cancelar,Tell,Blank

[Skirmish]
<h2>Escaramuza</h2>
[SkirmishCount]
<h2>Escaramuza</h2>
[SkirmishAi]
<h2>Escaramuza</h2>
[SkirmishBans]
<h2>Escaramuza</h2>
)NS"; // spanish 추가 제품 본문이다.
constexpr std::string_view kSpanishCreditsLabel="Netstorm Créditos del parche 11.01"; // 세 번째 Credits 행이다.
constexpr std::string_view kSpanishAboutPatch="NetStorm Parche 11.01 de HJOW.<br>"; // 버전 창 패치 줄이다.
constexpr std::string_view kSpanishSkirmishLabel="Escaramuza"; // 스커미시 메뉴 이름이다.
