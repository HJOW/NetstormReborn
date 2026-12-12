// Electron 사용자 캠페인 안내 파일을 Tell 목록 객체와 본문 링크로 바꾼다.
// 사용: createUserCampaignTellHooks(gameData, 언어별 IPC 조회)의 두 훅을 해당 Tell에만 전달한다.
import { Config } from '../../../webpj/www/assets/config.js';
import { decodeOriginalText, windows1252ByteOf } from '../../../webpj/www/assets/text-encoding.js';
import { expandFileList } from '../../../webpj/www/ui/tell-lists.js';

// 원본 파일 목록은 ASCII만 대소문자 무시로 비교한다.
function fold(value) { return value.replace(/[A-Z]/gu, letter => letter.toLowerCase()); }
// 목록 prefix는 마지막 파일명의 첫 점 앞이다.
function objectName(file) { const name = file.replaceAll('\\', '/').split('/').at(-1); return name.split('.', 1)[0]; }
// CPP 표시 버퍼80바이트에는 NUL을 제외한79바이트만 넣으며 유니코드 문자를 중간에서 자르지 않는다.
function fitTitle(value) {
    let result = '', used = 0;
    // 원문 1252는 한 바이트, 한국어 등 확장 글자는 네 바이트로 센다.
    for (const character of value) {
        const width = windows1252ByteOf(character.codePointAt(0)) === null ? 4 : 1;
        if (used + width > 79) break;
        result += character; used += width;
    }
    return result;
}

// 한 게임 데이터의 실제 Config 객체를 재사용하면서 선택 언어의 파일을 반영한다.
export function createUserCampaignTellHooks(gameData, readCampaigns) {
    if (!gameData || typeof readCampaigns !== 'function') throw new TypeError('사용자 캠페인의 게임 데이터와 파일 장치가 필요합니다.');
    const owned = new Map(); // 이 훅이 만든 객체만 갱신하며 다른 등록 객체는 건드리지 않는다.
    return {
        // Electron 캠페인 메뉴에만 웹에서 제외한 사용자 제작 행을 포함한다.
        expandMenu: (label, command, argument) => expandFileList(gameData, label, command, argument, { excluded: [] }),
        // 같은 사용자 패턴에서 등록된 파일별 제목과 Tell 명령의 인라인 링크를 만든다.
        inlineList: (pattern, command, argument) => {
            const expected = gameData.get('userSpec');
            if (typeof expected !== 'string' || fold(pattern.replaceAll('\\', '/')) !== fold(expected.replaceAll('\\', '/'))) return null;
            const language = gameData.language; let records = readCampaigns(language);
            if (!Array.isArray(records)) throw new TypeError('사용자 캠페인 파일 목록이 올바르지 않습니다.');
            if (!records.length && language !== 'english') records = readCampaigns('english'); // 웹 GameData.findFiles와 같이 선택 언어가 전부 없을 때만 영어로 대체한다.
            if (!Array.isArray(records)) throw new TypeError('사용자 캠페인 영어 목록이 올바르지 않습니다.');
            const seen = new Set(), entries = [];
            // 실제 열거 순서로 객체 index를 정하고 이름 중복은 첫 객체만 사용한다.
            for (const record of records) {
                if (!record || typeof record.path !== 'string' || !(record.bytes instanceof Uint8Array)) throw new TypeError('사용자 캠페인 파일 응답이 올바르지 않습니다.');
                const name = objectName(record.path), key = fold(name); if (!name || seen.has(key)) continue;
                seen.add(key); let object = gameData.registry.findByName(name);
                if (!object) { object = new Config(gameData.registry, name); owned.set(key, object); }
                if (owned.get(key) === object) {
                    object.clear(); object.append(`path="${record.path}"`); object.append(`fileName="${name}"`); object.append(`index=${entries.length + 1}`); object.loadBytes(record.bytes, decodeOriginalText);
                }
                entries.push({ name, key });
            }
            entries.sort((left, right) => left.key < right.key ? -1 : left.key > right.key ? 1 : 0);
            let result = '';
            // 제목과 인자 치환은 같은 임시 cur.file 수명에서 수행한다.
            for (const { name } of entries) {
                const current = new Config(gameData.registry, 'cur');
                try {
                    current.append(`file="${name}"`); const title = fitTitle(gameData.get(`${name}.title`) || name);
                    if (!title.startsWith('--')) result += `\n<a herf="cmd:${command},${gameData.substitute(argument)}">${title}</a>`;
                } finally { current.dispose(); }
            }
            return result;
        },
    };
}
