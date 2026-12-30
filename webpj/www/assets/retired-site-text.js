// 접속할 수 없게 된 NetstormHQ 안내를 도움말·팁·기술 지원 글에서 걷어 내고 새 지원 주소를 넣는다.
// 사용: GameFiles.read가 읽은 도움말·안내 파일 바이트를 applyRetiredSiteText(경로, 바이트)에 넘긴다. 원본·공개 사본 파일은 바꾸지 않는다.
// 원문(Windows-1252)과 번역본(UTF-8)을 한 규칙으로 다루려고 바이트를 Latin-1 글자로 1:1 대응시켜 고친 뒤 되돌린다.
// 규칙은 dotnetpj 2.401 `RetiredSiteText.cs`(DN-HQ-1)와 같다. AGENTS의 NetstormHQ 삭제·기술 지원 주소 요구에 따라 추가했다. (2026-12-23 WB E2989, WB-HQ-1)

// 기술 지원과 업데이트를 안내하는 새 주소다.
export const SUPPORT_URL = 'https://github.com/HJOW/NetstormReborn';

// 좁은 안내 창에서 잘리지 않도록 두 줄로 나눈 새 주소다. 태그를 빼면 SUPPORT_URL과 같다.
const WRAPPED_URL = 'https://github.com/<br>HJOW/NetstormReborn';

// 바꿀 대상 파일(도움말·안내·미션 도움말)의 정규화 경로다. 1번 묶음이 언어(확장자)다.
const TARGET_PATH = /^d\/(?:help|tell|guide[a-z0-9]*)\.([a-z]+)$/i;
// 줄바꿈을 뗀 팁 한 줄 전체다. 1번은 열쇠 글자, 2번은 번호, 3번은 본문이다. (2026-12-30 E3072)
const TIP_LINE = /^(tip)([0-9]{1,4})="(.*)"[ \t]*$/i;
// 패치 제작자 사이트 목록 한 줄과 바로 뒤의 줄바꿈 태그다.
const PATCH_SITE_ITEM = /^[ \t]*<a href="http:\/\/te\.netstormhq\.com[^"]*">[^\r\n]*<\/a>[ \t]*\r?\n(?:<br>[ \t]*\r?\n)?/gim;
// 도움말 목차의 옛 사이트 항목(글이 *로 시작)이다.
const SITE_ITEM = /<a href="http:\/\/(?:www\.)?netstormhq\.com[^"]*">\*[^\r\n]*?<\/a>/gi;
// 문장 안의 옛 사이트 링크다. 1번 묶음이 보이는 글이다.
const SITE_LINK = /<a href="http:\/\/(?:[a-z]+\.)?netstormhq\.com[^"]*">([\s\S]*?)<\/a>/gi;
// 안내 파일의 [TechSupport] 절이다. 1번은 머리와 제목 줄, 2번은 본문이다. 본문은 다음 '[' 줄 앞이나 파일 끝까지다.
// 마지막 절이면 줄바꿈 없는 끝도 포함한다(cpppj 1579 RetiredSiteText와 같은 경계, 2026-12-26 WB-CP1579-01).
const TECH_SUPPORT = /(^\[TechSupport\][ \t]*\r?\n<h2>[^\r\n]*\r?\n)((?:(?!\[)[^\n]*\n)*(?:(?!\[)[^\n]+)?)/gm;

// 언어별 기술 지원 안내 한 문장이다. 모르는 언어는 영어다. (DN SupportSentence와 같은 문구)
export function supportSentence(language) {
    switch (language) {
        case 'korean': return '업데이트와 기술 지원:<br>' + WRAPPED_URL;
        case 'japanese': return 'アップデートとサポート:<br>' + WRAPPED_URL;
        case 'german': return 'Updates und Unterstützung:<br>' + WRAPPED_URL;
        case 'french': return 'Mises à jour et assistance :<br>' + WRAPPED_URL;
        case 'spanish': return 'Actualizaciones y asistencia:<br>' + WRAPPED_URL;
        default: return 'For updates and technical support:<br>' + WRAPPED_URL;
    }
}

// 바이트를 1:1 Latin-1 글자열로 펼친다.
function latin1Text(bytes) {
    let text = '';
    // 큰 파일도 호출 인자 한도에 걸리지 않게 조각으로 이어 붙인다.
    for (let start = 0; start < bytes.length; start += 0x8000) text += String.fromCharCode(...bytes.subarray(start, start + 0x8000));
    return text;
}
// Latin-1 글자열을 다시 바이트로 접는다.
function latin1Bytes(text) {
    const bytes = new Uint8Array(text.length);
    // 각 글자는 0~255 한 바이트다.
    for (let index = 0; index < text.length; index += 1) bytes[index] = text.charCodeAt(index) & 0xff;
    return bytes;
}
// 삽입할 문장을 UTF-8 바이트의 Latin-1 표현으로 바꾼다. 영어 문장은 그대로다.
function latin1Of(value) { return latin1Text(new TextEncoder().encode(value)); }

// 링크의 보이는 글이 옛 주소면 지우고, 옛 사이트 이름이면 새 주소로, 그 밖의 말이면 말만 남긴다.
function linkText(shown) {
    if (shown.toLowerCase().includes('netstormhq.com')) return '';
    return shown.toLowerCase().includes('netstorm') ? SUPPORT_URL : shown;
}

// 마지막 팁(번호를 0으로 되돌리는 팁)에서 옛 사이트 안내를 지운다. 첫 느낌표까지와 명령만 남긴다.
function lastTipText(body) {
    const command = body.indexOf('<$');
    // 일본어는 전각 느낌표(UTF-8 3바이트)를 쓴다.
    const wide = latin1Of('！'), half = body.indexOf('!'), full = body.indexOf(wide);
    const end = half >= 0 && (full < 0 || half < full) ? half + 1 : full >= 0 ? full + wide.length : 0;
    return body.slice(0, end) + body.slice(command);
}

// 옛 사이트 방문을 권하던 팁을 줄째 지우고 뒤 번호를 하나씩 당긴다. 번호 0이 비면 첫 실행부터 "팁이 없습니다"가 나오기 때문이다.
// 번호를 처음으로 되돌리는 마지막 팁은 원래 번호에도 남긴다. 이전 판본이 저장한 그 번호로 시작해도 처음으로 돌아가게 하기 위해서다.
// (2026-12-30 E3072: 업데이트·기술 지원 팁을 지워 달라는 사용자 요청 WB-TIP-1. cpppj 1593 RemoveSiteTips 와 같은 규칙이며, 그 전에는 새 지원 주소 문장으로 바꿨다)
function removeSiteTips(text) {
    let removed = 0;
    // 줄바꿈을 포함한 한 줄씩 옮긴다.
    return (text.match(/[^\n]*\n|[^\n]+$/g) ?? []).map((whole) => {
        const line = whole.replace(/[\r\n]+$/, ''), ending = whole.slice(line.length), match = TIP_LINE.exec(line);
        if (!match) return whole;
        const site = match[3].toLowerCase().includes('netstormhq'), command = match[3].includes('<$');
        if (site && !command) { removed += 1; return ''; }
        if (!removed && !site) return whole; // 바뀌지 않은 줄은 원래 바이트를 지킨다.
        const body = site ? lastTipText(match[3]) : match[3], write = (number) => `${match[1]}${number}="${body}"${ending}`;
        return write(Number(match[2]) - removed) + (removed && command ? (ending ? '' : '\n') + write(Number(match[2])) : '');
    }).join('');
}

// Latin-1로 펼친 본문에 팁·목차·링크·기술 지원 순서의 바꾸기를 적용한다.
function rewrite(text, language) {
    if (text.toLowerCase().includes('netstormhq')) {
        text = removeSiteTips(text);
        text = text.replace(PATCH_SITE_ITEM, '');
        text = text.replace(SITE_ITEM, `<a href="${SUPPORT_URL}">* NetstormReborn (${SUPPORT_URL})</a>`);
        text = text.replace(SITE_LINK, (match, shown) => linkText(shown));
    }
    if (text.includes('[TechSupport]')) {
        const newline = text.includes('\r\n') ? '\r\n' : '\n';
        text = text.replace(TECH_SUPPORT, (match, head) => head + '<p>{Text}' + newline + latin1Of(supportSentence(language)) + newline + '<p>' + newline + newline + newline);
    }
    return text;
}

// 도움말·안내 파일이면 옛 사이트 안내를 바꾼 바이트를, 아니면 받은 바이트를 그대로 돌려준다.
// path는 normalizeFilePath로 정규화한 논리 경로(예: d/help.english)다. 바뀐 것이 없으면 같은 배열을 돌려준다.
export function applyRetiredSiteText(path, bytes) {
    const target = TARGET_PATH.exec(String(path));
    if (!target || !(bytes instanceof Uint8Array)) return bytes;
    const text = latin1Text(bytes), changed = rewrite(text, target[1].toLowerCase());
    return changed === text ? bytes : latin1Bytes(changed);
}
