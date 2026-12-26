// 배포판에 넣는 모드 개발 문서의 복사·검증과 문서 안 링크를 확인한다. 게임 창과 Electron은 실행하지 않는다.
// 2026-12-26 E3031(EL-MODDEV-1): AGENTS.md가 elecpj 배포판에 moddev를 넣으라고 정해 추가했다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { copyModDocs, verifyModDocs, REQUIRED_MOD_DOCS } from '../tools/package.mjs';

// 시험이 끝나면 지워지는 빈 배포 폴더를 만든다.
function outputFolder(t) {
    const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-package-moddev-'));
    t.after(() => fs.rmSync(directory, { recursive: true, force: true }));
    return directory;
}

// md판과 html판의 상대 링크를 뽑는다. 코드 블록 안의 글자는 링크로 세지 않는다.
function localLinks(file) {
    const text = fs.readFileSync(file, 'utf8');
    const found = file.endsWith('.html') ? [...text.matchAll(/(?:href|src)="([^"]+)"/gu)] : [...text.replace(/```[\s\S]*?```/gu, '').matchAll(/\]\(([^)]+)\)/gu)];
    return found.map((match) => match[1]).filter((target) => !/^[a-z]+:/iu.test(target));
}

test('모드 개발 문서는 세 언어의 md판과 html판을 모두 담고 링크가 배포 폴더 안에서 열린다', t => {
    const directory = outputFolder(t); copyModDocs(directory); verifyModDocs(directory);
    assert.equal(REQUIRED_MOD_DOCS.length, 14); // 색인·스타일과 문서 2종 × 언어 3개 × 형식 2개다.
    const root = path.join(directory, 'moddev'); let count = 0;
    // 최상위 문서마다 상대 링크의 파일과 HTML 앵커가 실제로 있는지 본다.
    for (const name of fs.readdirSync(root).filter((entry) => /\.(?:md|html)$/u.test(entry))) for (const link of localLinks(path.join(root, name))) {
        const [target, anchor] = link.split('#'), file = target ? path.resolve(root, decodeURIComponent(target)) : path.join(root, name);
        assert.ok(file.startsWith(root + path.sep) && fs.statSync(file).isFile(), `${name}: ${link}`);
        if (anchor) assert.ok(fs.readFileSync(file, 'utf8').includes(`id="${anchor}"`), `${name}: ${link}`);
        count++;
    }
    assert.ok(count > 100, String(count));
    assert.throws(() => copyModDocs(directory), { code: 'EEXIST' });
});

test('문서가 빠지거나 바뀌거나 목록 밖 파일이 섞이면 배포를 거부한다', t => {
    const directory = outputFolder(t), root = path.join(directory, 'moddev'); copyModDocs(directory);
    const page = path.join(root, 'api.ja.html'), bytes = fs.readFileSync(page);
    fs.writeFileSync(page, Buffer.concat([bytes, Buffer.from(' ')])); assert.throws(() => verifyModDocs(directory), /소스와 다릅니다: api\.ja\.html/u);
    fs.rmSync(page); assert.throws(() => verifyModDocs(directory), /문서가 없습니다: api\.ja\.html/u);
    fs.writeFileSync(page, bytes); fs.writeFileSync(path.join(root, 'extra.txt'), 'x'); assert.throws(() => verifyModDocs(directory), /파일 목록/u);
    fs.rmSync(path.join(root, 'extra.txt')); fs.rmSync(path.join(root, 'examples', '01-observer.nsmod.json')); assert.throws(() => verifyModDocs(directory), /파일 목록/u);
});
