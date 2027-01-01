// 실제 CPP 관측과 JS 모델을 같은 TSV 값/바이트로 대조하는 개발 검사 장치다. 기대값을 계산하지 않는다.
import fs from 'node:fs';
import crypto from 'node:crypto';
import { Config, ConfigRegistry } from '../../webpj/www/assets/config.js';
import { GameFiles } from '../../webpj/www/assets/game-files.js';
import { xorDecode } from '../../webpj/www/assets/taff.js';
import { EditorScenarioModel, SCENARIO_ORDINARY_KEYS } from '../../webpj/www/editor/editor-scenario-model.js';
import { ScenarioDocument } from '../../webpj/www/editor/scenario-document.js';

// 바이트 identity/CPP 관측 출처를 고정하는 SHA-256이다.
export const scenarioDigest = (bytes) => crypto.createHash('sha256').update(bytes).digest('hex');
// 모델 constructor/get/set이 같은 실제 원문 바이트를 변경하지 않는지 독립 읽기에 사용한다.
export function makeScenarioOriginalReader() {
    const directory = new URL('../../assets/original-maps/d/', import.meta.url), entries = new Map(fs.readdirSync(directory).map((name) => [name.toLowerCase(), name])), loose = new Map();
    const archive = new GameFiles(); archive.addArchive(new Uint8Array(fs.readFileSync(new URL('../../assets/game-data/netstorm.tarc', import.meta.url))));
    return (name) => {
        const key = (name + '.english').toLowerCase(), actual = entries.get(key);
        if (actual && !loose.has(key)) loose.set(key, new Uint8Array(fs.readFileSync(new URL(actual, directory))));
        const bytes = loose.get(key) ?? archive.read('d/' + name + '.english'); if (!bytes) throw new Error('원본 시나리오 부재: ' + name); return bytes;
    };
}
// 원문은 읽기만 하고 synthetic 입력은 선언한 CP1252/BOM/XOR 방식으로만 작성한다.
export function scenarioSampleBytes(sample, original) {
    if (sample.original) return original(sample.original);
    const encoding = sample.encoding ?? 'cp1252', utf8 = encoding === 'utf8', bytes = utf8 ? Buffer.concat([Buffer.from([239, 187, 191]), Buffer.from(sample.text, 'utf8')]) : Buffer.from(sample.text, 'latin1');
    return encoding === 'xor' ? xorDecode(Buffer.concat([Buffer.from('mQdsT\n'), bytes])) : new Uint8Array(bytes);
}
// 실제 staged 문맥은 Native 도구와 같은 명시 external Config만 추가한다.
export function scenarioSampleContext(sample) {
    const context = { localOwner: 1, startingSp: 2500, stuffRefreshRate: 3, ...sample.context, knownTechnology: (name) => ['sunWalker', 'windBattery', 'Priest', 'Temple'].includes(name) };
    if (sample.staged) context.resolve = (document, key) => {
        const registry = new ConfigRegistry(), external = new Config(registry, 'external'), mission = new Config(registry, 'mission'); external.assign('money=7000\ntech=all\n'); mission.assign(document.text); return mission.get('mission.' + key) ?? '';
    };
    return context;
}
// 문자열은 UTF-8 hex, 부재 optional은 '-'로 구별한다.
const hex = (text) => Buffer.from(text, 'utf8').toString('hex'), optional = (text) => text === null ? '-' : hex(text);
// 원문 필드의 값과 출처를 같은 순서로 직렬화한다.
const fieldRow = (field) => [optional(field.raw), optional(field.commonRaw), hex(field.effective), field.origin, Number(field.dynamic)].join('\t');

// Native 관측과 동일한 공개 API 호출/정렬 순서로 현재 JS 결과만 기록한다.
export function scenarioModelRows(sample, bytes) {
    const model = new EditorScenarioModel(ScenarioDocument.fromBytes(bytes), scenarioSampleContext(sample)), rows = [];
    if (sample.operation) {
        const [key, value] = sample.operation; let changed = false, rejected = false;
        try {
            if (key === '@briefing') changed = model.setBriefing(value);
            else if (key.startsWith('@inherit:')) { const [, owner, suffix] = key.split(':'); changed = model.inheritAi(Number(owner), suffix); }
            else changed = model.set(key, value);
        } catch { rejected = true; }
        rows.push(['operation', Number(changed), rejected ? 'rejected' : '-'].join('\t'));
    }
    const player = model.player(), bits = new DataView(new ArrayBuffer(4)); bits.setFloat32(0, player.startingMoney, true); rows.push(['player', player.owner, bits.getUint32(0, true)].join('\t'));
    for (const key of SCENARIO_ORDINARY_KEYS) rows.push('field\t' + key + '\t' + fieldRow(model.field(key))); // 12개 일반 필드를 실제 모델에서 재조회한다.
    for (let owner = 1; owner <= 8; owner++) { // C++처럼 여덟 AI의 실제600BYTE와15개 필드를 관측한다.
        const ai = model.ai(owner); rows.push(['ai', owner, ai.allyMask, ai.abilityMask, Buffer.from(ai.settings).toString('hex')].join('\t'));
        for (const suffix of Array.from(ai.fields.keys()).sort()) rows.push(['aifield', owner, suffix, fieldRow(ai.fields.get(suffix))].join('\t')); // std::map의 ASCII 키 순서다.
        for (const diagnostic of ai.diagnostics) rows.push(['diagnostic', owner, hex(diagnostic)].join('\t')); // 기존 진단 발생 순서를 보존한다.
    }
    rows.push(['document', Number(model.document().changed), Buffer.from(model.document().serialize()).toString('hex')].join('\t')); return rows.join('\n') + '\n';
}
// C++/JS 예외 형식은 거부 여부로 대조하고 원래 C++ 오류 메시지는 별도 출처에 보관한다.
export function normalizeScenarioNativeRows(text) {
    return text.replace(/\r\n/gu, '\n').trimEnd().split('\n').map((line) => { const row = line.split('\t'); if (row[0] === 'operation' && row[2] !== '-') row[2] = 'rejected'; return row.join('\t'); }).join('\n') + '\n';
}
