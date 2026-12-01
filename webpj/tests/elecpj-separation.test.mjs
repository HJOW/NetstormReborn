// webpj 배포물(webpj/www)에 elecpj 전용 코드가 들어가지 않는지 검사한다(AGENTS elecpj 규칙).
// webpj 는 www 폴더를 통째로 배포하므로, www 안의 어떤 소스도 elecpj 를 import·require 하거나 elecpj 경로를 참조해서는 안 된다.
// 사용: webpj 전체 회귀(`npm --prefix webpj test`)에 포함되며 단독으로는 `node --test tests/elecpj-separation.test.mjs`.
// (2026-12-01 WB04-E1506: elecpj 신설 때 공유 소스 경계를 지키려고 추가)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

// webpj/www 의 절대 경로와, 검사하지 않는 생성·복사 폴더(번들·게임 자료)다. (2026-12-01 WB04-E1506)
const WWW_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', 'www');
const SKIPPED_DIRECTORIES = new Set([path.join(WWW_ROOT, 'dist'), path.join(WWW_ROOT, 'data')]);

// www 아래의 스크립트·문서 파일을 모두 모은다. 생성·복사 폴더는 건너뛴다. (2026-12-01 WB04-E1506)
function sourceFiles(directory) {
    const found = [];
    // 폴더 항목을 하나씩 보며 하위 폴더는 재귀로, 스크립트·HTML 은 목록에 넣는다. (2026-12-01 WB04-E1506)
    for (const entry of fs.readdirSync(directory, { withFileTypes: true })) {
        const full = path.join(directory, entry.name);
        if (entry.isDirectory()) { if (!SKIPPED_DIRECTORIES.has(full)) found.push(...sourceFiles(full)); }
        else if (/\.(m?js|cjs|html)$/i.test(entry.name)) found.push(full);
    }
    return found;
}

test('webpj/www 소스는 elecpj 모듈을 import·require 하지 않는다', () => {
    const files = sourceFiles(WWW_ROOT);
    assert.ok(files.length > 100, `검사 대상이 너무 적다: ${files.length}`);
    const pattern = /(?:\bimport\b[^'"`;]*|\bimport\s*\(\s*|\brequire\s*\(\s*|\bfrom\s*)['"`][^'"`]*elecpj[^'"`]*['"`]/;
    const offenders = files.filter((file) => pattern.test(fs.readFileSync(file, 'utf8'))).map((file) => path.relative(WWW_ROOT, file));
    assert.deepEqual(offenders, []);
});

test('webpj 번들 진입은 webpj/www/bootstrap.js 이다', async () => {
    const { createRequire } = await import('node:module');
    const config = createRequire(import.meta.url)('../webpack.config.js')({}, { mode: 'production' });
    assert.equal(config.entry.netstorm, path.join(WWW_ROOT, 'bootstrap.js'));
    assert.equal(config.output.path, path.join(WWW_ROOT, 'dist'));
});
