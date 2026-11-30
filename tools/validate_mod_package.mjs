// 실제 WB/Acorn 정적 검증기로 MOD 패키지를 검사하고 선택적으로 정규화 사본을 새 파일에 쓴다. guest는 평가하지 않는다.
import { readFileSync, writeFileSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { readModPackage } from '../webpj/www/modding/mod-package.js';
import { parse, version } from '../cpppj/third_party/acorn/acorn.mjs';

// 사용법: node tools/validate_mod_package.mjs 입력.nsmod.json [새 정규화 출력.nsmod.json].
function main() {
    const args = process.argv.slice(2); // 첫 파일만 읽고 별도 출력 경로가 없으면 어떤 파일도 쓰지 않는다.
    if (args.length < 1 || args.length > 2) throw new Error('입력 패키지와 선택적인 새 정규화 출력 경로를 지정하세요.');
    if (version !== '8.19.0') throw new Error('고정 Acorn8.19.0이 필요합니다.');
    const pkg = readModPackage(readFileSync(args[0]), { parse }); // 원문/모든 모듈 AST를 검사하며 import/default export를 실행하지 않는다.
    const normalized = JSON.stringify(pkg); // WB가 정한 필드·모듈 순서의 정확한 UTF8 해시 재료다.
    if (args[1]) writeFileSync(args[1], normalized + '\n', { encoding: 'utf8', flag: 'wx' }); // 기존 정상 자료를 덮지 않는다.
    process.stdout.write(JSON.stringify({ id: pkg.manifest.id, version: pkg.manifest.version,
        apiVersion: pkg.manifest.apiVersion, modules: Object.keys(pkg.modules).length,
        normalizedBytes: Buffer.byteLength(normalized, 'utf8'),
        normalizedSha256: createHash('sha256').update(normalized, 'utf8').digest('hex') }) + '\n');
}

try { main(); }
catch (error) { process.stderr.write(`${String(error?.code ?? 'invalidPackage')}: ${String(error?.message ?? error).slice(0, 1024)}\n`); process.exitCode = 1; }
