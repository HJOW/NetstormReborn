// 관측 기록에 적힌 원본 10.78 입력 이름(originals/...)을 저장소에 담긴 사본 주소로 바꾼다.
// 사용: fs.readFileSync(originalInputUrl('originals/d/TEST01.fort')). 'originals/'로 시작하지 않는 이름은 저장소 기준 경로 그대로다.
// 사본이 원본과 같은지는 호출하는 시험이 기록의 SHA-256으로 확인한다. 원본 폴더는 읽지 않는다.
// (2026-12-27 D15 사용자 결정: originals 가 없는 새 체크아웃에서도 시험을 돌리려고 추가)
import fs from 'node:fs';

// 사본을 찾는 폴더다. 원본 바이트 그대로인 편집 맵 사본을 먼저 보고, 없으면 공통 게임 자료를 본다.
const COPY_ROOTS = ['assets/original-maps/', 'assets/game-data/'];

// 원본 입력 이름의 사본 URL을 돌려준다. 사본이 없으면 이름을 담은 오류를 던진다.
export function originalInputUrl(name) {
    if (!name.startsWith('originals/')) return new URL('../../' + name, import.meta.url);
    // 두 사본 폴더를 차례로 확인한다.
    for (const root of COPY_ROOTS) { const url = new URL('../../' + root + name.slice('originals/'.length), import.meta.url); if (fs.existsSync(url)) return url; }
    throw new Error('저장소에 원본 입력의 사본이 없습니다: ' + name);
}
