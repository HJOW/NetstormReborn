// 저장소의 FSR 헤더를 Electron 전용 브라우저 모듈로 재현 가능하게 변환한다.
// 사용: node elecpj/tools/generate-fsr-sources.mjs [--check]. 원본과 라이선스 고지는 보존한다.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

// 빌드 시 원본에서 읽는 경로와 저장할 생성 모듈 경로다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const directory = path.join(root, '..', 'cpppj', 'third_party', 'fsr1');
const target = path.join(root, 'src', 'platform', 'fsr-headers.generated.js');
const check = process.argv[2] === '--check';
if (process.argv.length > 3 || (process.argv[2] && !check)) throw new Error('지원하지 않는 인수입니다.');

// 정확히 한 곳의 호환 대상만 바꾸어 원본 변경을 조용히 넘기지 않는다.
function replaceOnce(source, before, after) {
    const position = source.indexOf(before);
    if (position < 0 || source.indexOf(before, position + before.length) >= 0) throw new Error('FSR 호환 대상이 정확히 하나가 아닙니다: ' + before);
    return source.slice(0, position) + after + source.slice(position + before.length);
}

// Git 줄바꿈 설정과 관계없이 고지와 코드를 같은 LF 문자열로 만든다.
function readHeader(name) { return fs.readFileSync(path.join(directory, name), 'utf8').replace(/\r\n/gu, '\n'); }
// 줄바꿈을 LF로 맞춘 FidelityFX 공통 헤더와 FSR1 헤더 원문이다.
let common = readHeader('ffx_a.h'), fsr = readHeader('ffx_fsr1.h');
common = replaceOnce(common, 'return bitfieldExtract(src,ASU1(off),ASU1(bits));', 'AU1 mask=bits>=32u?0xffffffffu:((1u<<bits)-1u);return (src>>off)&mask;');
common = replaceOnce(common, 'return bitfieldInsert(src,ins,0,ASU1(bits));', 'AU1 mask=bits>=32u?0xffffffffu:((1u<<bits)-1u);return (ins&mask)|(src&(~mask));');
fsr = replaceOnce(fsr, 'con3[2]=con3[3]=0;', 'con3[2]=con3[3]=0u;');
fsr = replaceOnce(fsr, 'con[2]=0;', 'con[2]=0u;');
fsr = replaceOnce(fsr, 'con[3]=0;', 'con[3]=0u;');
// 변환한 두 셰이더 헤더를 내보내는 자동 생성 모듈의 내용이다.
const generated = '// 자동 생성: node elecpj/tools/generate-fsr-sources.mjs. 원본 헤더 안의 저작권과 라이선스를 그대로 포함한다.\n' +
    '// WebGL2에서 사용하는 AMD 셰이더 공통 헤더다.\nexport const FSR_COMMON = ' + JSON.stringify(common) + ';\n' +
    '// WebGL2에서 사용하는 AMD FSR 1.0 헤더다.\nexport const FSR_CORE = ' + JSON.stringify(fsr) + ';\n';
if (check) {
    if (!fs.existsSync(target) || fs.readFileSync(target, 'utf8').replace(/\r\n/gu, '\n') !== generated) throw new Error('생성된 FSR 헤더가 원본과 다릅니다.');
    console.log('FSR 헤더 생성 결과 일치');
} else { fs.writeFileSync(target, generated, 'utf8'); console.log('FSR 헤더 생성 완료'); }
