// 웹 창의 공통 문구와 스커미시 설정 창의 여섯 언어 문구다. (2027-01-01 WB04-E3095, WB-PANEL-1·2)
// 사용: panelPhrase('Close', 'korean') → '닫기', skirmishPhrase('Banned', 'english', { n: 2 }) → 'Banned units: 2/5'.

// 언어 순서다. 아래 표의 칸 순서와 같다.
const LANGUAGES = Object.freeze(['english', 'korean', 'japanese', 'german', 'french', 'spanish']);
// 모든 창이 함께 쓰는 문구다.
const COMMON = Object.freeze({
    Close: ['Close', '닫기', '閉じる', 'Schließen', 'Fermer', 'Cerrar'],
    Cancel: ['Cancel', '취소', 'キャンセル', 'Abbrechen', 'Annuler', 'Cancelar'],
    Unsaved: ['Your changes have not been saved. Discard them?', '저장하지 않은 변경이 있습니다. 버리고 닫을까요?', '保存していない変更があります。破棄して閉じますか?', 'Deine Änderungen wurden nicht gespeichert. Verwerfen?', 'Vos modifications ne sont pas enregistrées. Les abandonner ?', 'Los cambios no se han guardado. ¿Descartarlos?'],
    KeepEditing: ['Keep Editing', '계속 편집', '編集を続ける', 'Weiter bearbeiten', 'Continuer', 'Seguir editando'],
    DiscardChanges: ['Discard', '버리기', '破棄', 'Verwerfen', 'Abandonner', 'Descartar'],
    Sun: ['Sun', '썬', 'サン', 'Sonne', 'Soleil', 'Sol'],
    Wind: ['Wind', '윈드', 'ウィンド', 'Wind', 'Vent', 'Viento'],
    Rain: ['Rain', '레인', 'レイン', 'Regen', 'Pluie', 'Lluvia'],
    Thunder: ['Thunder', '썬더', 'サンダー', 'Donner', 'Tonnerre', 'Trueno'],
});
// 스커미시 설정 창의 문구다. {n}과 {m}에는 수가 들어간다.
const SKIRMISH = Object.freeze({
    Title: ['Skirmish', '스커미시', 'スカーミッシュ', 'Gefecht', 'Escarmouche', 'Escaramuza'],
    Intro: ['Islands and geysers are placed at random.', '섬과 간헐천은 무작위로 놓입니다.', '島と間欠泉はランダムに配置されます。', 'Inseln und Geysire werden zufällig verteilt.', 'Les îles et les geysers sont placés au hasard.', 'Las islas y los géiseres se colocan al azar.'],
    YourSide: ['Your side', '우리 편', '味方', 'Deine Seite', 'Votre camp', 'Tu bando'],
    EnemySide: ['Enemy side', '적 편', '敵', 'Gegner', 'Camp adverse', 'Bando enemigo'],
    You: ['You', '나', 'あなた', 'Du', 'Vous', 'Tú'],
    Ai: ['AI {n}', 'AI {n}', 'AI {n}', 'KI {n}', 'IA {n}', 'IA {n}'],
    AddAlly: ['Add ally', '동맹 추가', '味方を追加', 'Verbündeten hinzufügen', 'Ajouter un allié', 'Añadir aliado'],
    AddEnemy: ['Add enemy', '적 추가', '敵を追加', 'Gegner hinzufügen', 'Ajouter un ennemi', 'Añadir enemigo'],
    MakeAlly: ['Move to your side', '우리 편으로', '味方にする', 'Auf deine Seite', 'Dans votre camp', 'Pasar a tu bando'],
    MakeEnemy: ['Move to enemy side', '적 편으로', '敵にする', 'Zu den Gegnern', 'Dans le camp adverse', 'Pasar al enemigo'],
    Remove: ['Remove AI {n}', 'AI {n} 빼기', 'AI {n}を外す', 'KI {n} entfernen', 'Retirer l\'IA {n}', 'Quitar IA {n}'],
    Difficulty: ['Difficulty of AI {n}', 'AI {n}의 난이도', 'AI {n}の難易度', 'Schwierigkeit von KI {n}', 'Difficulté de l\'IA {n}', 'Dificultad de IA {n}'],
    Versus: ['{n} vs {m}', '{n} 대 {m}', '{n} 対 {m}', '{n} gegen {m}', '{n} contre {m}', '{n} contra {m}'],
    NoEnemy: ['There is no enemy. Add one to have someone to fight.', '적이 없습니다. 싸울 상대를 추가하세요.', '敵がいません。対戦相手を追加してください。', 'Es gibt keinen Gegner. Füge einen hinzu.', 'Aucun ennemi. Ajoutez un adversaire.', 'No hay enemigos. Añade un rival.'],
    Banned: ['Banned units: {n}/5', '금지 유닛: {n}/5', '禁止ユニット: {n}/5', 'Gesperrte Einheiten: {n}/5', 'Unités interdites : {n}/5', 'Unidades prohibidas: {n}/5'],
    BanHelp: ['Pick up to five units nobody may build.', '아무도 지을 수 없는 유닛을 다섯 개까지 고릅니다.', '誰も作れないユニットを5つまで選びます。', 'Wähle bis zu fünf Einheiten, die niemand bauen darf.', 'Choisissez jusqu\'à cinq unités que personne ne pourra construire.', 'Elige hasta cinco unidades que nadie podrá construir.'],
    BanFull: ['Five units are banned. Clear one to pick another.', '다섯 개를 모두 골랐습니다. 다른 것을 고르려면 하나를 해제하세요.', '5つ選びました。別のものを選ぶには1つ解除してください。', 'Fünf Einheiten sind gesperrt. Gib eine frei, um eine andere zu wählen.', 'Cinq unités sont interdites. Libérez-en une pour en choisir une autre.', 'Ya hay cinco prohibidas. Quita una para elegir otra.'],
    ClearBans: ['Clear all', '모두 해제', 'すべて解除', 'Alle freigeben', 'Tout autoriser', 'Quitar todas'],
    Start: ['Start', '시작', '開始', 'Starten', 'Commencer', 'Empezar'],
});
// 표에서 언어에 맞는 글자를 골라 {이름} 자리에 값을 넣는다. 모르는 언어는 영어다.
export function pickPhrase(table, name, language, values = {}) {
    const row = table[name]; if (!row) throw new RangeError('창 문구 이름: ' + name);
    return row[Math.max(0, LANGUAGES.indexOf(language))].replace(/\{(\w+)\}/gu, (whole, key) => Object.hasOwn(values, key) ? String(values[key]) : whole);
}
// 공통 문구 하나다.
export function panelPhrase(name, language) { return pickPhrase(COMMON, name, language); }
// 스커미시 창의 문구 하나다.
export function skirmishPhrase(name, language, values) { return pickPhrase(SKIRMISH, name, language, values); }
// 시험이 빠진 번역을 찾을 때 쓰는 표다.
export const PANEL_TABLES = Object.freeze({ COMMON, SKIRMISH });
