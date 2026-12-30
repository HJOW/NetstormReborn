// 실행에 필요한 호스트/번들·자료·외장 글꼴만 선별해 휴대용 Electron 폴더를 만든다. 저장 파일/원본/개발 의존성은 동봉하지 않는다.
// 사용: node elecpj/tools/package.mjs --platform win32 --arch x64 [--out 새_출력_상위폴더]. ZIP과 사용자 입력은 배포 스크립트가 맡는다.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { packager } from '@electron/packager';
// 제품 버전 표기를11.01로 맞추는 공개 PE 편집기와 원본 아이콘/자료의 독립 검증 장치다.
import { resedit } from '@electron/packager/resedit';
import { NtExecutable, NtExecutableResource } from 'resedit';
import { createHash } from 'node:crypto';
// 개발 실행과 같이 assets/original-maps 의 원본 지도 사본을 읽는다.
import { legacySourceRoot } from '../main/app-paths.js';
import { verifyEnhancedPack } from '../main/enhanced-pack-verify.js'; // 배포본의 향상된 에셋 묶음을 게임과 같은 규칙으로 검증한다(E3016).

// 지원 대상은 AGENTS의 다섯 조합이다. macOS 배포는 서명 장치가 있는 macOS에서만 만든다.
export const TARGETS = Object.freeze(['win32-x64', 'win32-arm64', 'linux-x64', 'linux-arm64', 'darwin-arm64']);
const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'); // Electron 프로젝트의 확정 경로다.
const REPOSITORY = path.dirname(ROOT); // 자료·글꼴·원본 아이콘을 읽는 저장소 루트다.
// 배포에서 빼는 개인 프로필 fort 이름(소문자)이다. 원본 개발자의 멀티 이름/ID가 들어 있다. (2026-12-24 E2993, EL-CP1552-1)
export const PERSONAL_PROFILE_FORTS = new Set(['myonlinegame.fort']);

// 배포판에 넣는 단독 Node 서버 스크립트 이름이다. (2026-12-25 E3014, EL-15-06)
const SERVER_SCRIPT = 'netstorm-server.cjs';
// 18차 향상된 에셋의 저장소 원본 폴더다. 도구와 AI 모델은 여기에 없다. (2026-12-25 E3016)
const ENHANCED_SOURCE = path.join(REPOSITORY, 'assets', 'enhanced');
// 원본 CD의 인트로 영상 폴더다. cpppj와 같은 파일을 그대로 넣는다. (2026-12-26 E3035)
const MOVIE_SOURCE = path.join(REPOSITORY, 'cpppj', 'assets', 'MOVIE');
// 네 판본 공통 모드 개발 문서의 저장소 폴더와 배포판 안의 폴더 이름이다. (2026-12-26 E3031, EL-MODDEV-1)
const MOD_DOCS_SOURCE = path.join(REPOSITORY, 'moddev'), MOD_DOCS_NAME = 'moddev';
// 배포판에 반드시 있어야 하는 문서다. 색인과 세 언어의 튜토리얼·API를 md판과 html판으로 센다. (2026-12-26 E3031, EL-MODDEV-1)
export const REQUIRED_MOD_DOCS = Object.freeze(['index.html', 'style.css', ...['tutorial', 'api'].flatMap((kind) => ['ko', 'en', 'ja'].flatMap((language) => ['md', 'html'].map((format) => `${kind}.${language}.${format}`)))]);
// 대상 OS에서 단독 서버를 실행하는 도우미 파일 이름을 돌려준다. Windows는 bat, 그 밖은 sh다. (2026-12-25 E3014, EL-15-06)
export function serverRunner(platform) { return platform === 'win32' ? 'run-server.bat' : 'run-server.sh'; }

// AMD와 추가 기여자의 모든 고지가 남도록 원본 FSR 헤더 및 허가문을 배포한다.
export function copyFsrNotices(directory) {
    const source = path.join(REPOSITORY, 'cpppj', 'third_party', 'fsr1'), destination = path.join(directory, 'licenses', 'amd-fsr1');
    fs.mkdirSync(destination, { recursive: true });
    // 각 원본을 변경하거나 덮어쓰지 않고 배포 전용 폴더에 복사한다.
    for (const name of ['LICENSE.txt', 'ffx_a.h', 'ffx_fsr1.h']) fs.copyFileSync(path.join(source, name), path.join(destination, name), fs.constants.COPYFILE_EXCL);
}

// 번들에 쓰인 도구/전이 의존성의 배포 고지를 빠뜨리지 않도록 설치된 잠금 파일 패키지의 LICENSE/NOTICE만 동봉한다.
export function copyLicenseNotices(directory) {
    const notices = path.join(directory, 'licenses'), packages = []; fs.mkdirSync(notices, { recursive: true });
    for (const project of ['webpj', 'elecpj']) { // 두 프로젝트가 실제 설치한 패키지의 고지만 읽고 실행 코드는 복사하지 않는다.
        const projectRoot = path.join(REPOSITORY, project), lock = JSON.parse(fs.readFileSync(path.join(projectRoot, 'package-lock.json'), 'utf8'));
        // 설치 잠금 파일의 각 패키지를 돌며 라이선스 고지 파일을 모은다.
        for (const relative of Object.keys(lock.packages)) {
            if (!relative.startsWith('node_modules/')) continue;
            const packageRoot = path.join(projectRoot, relative), packageFile = path.join(packageRoot, 'package.json'); if (!fs.existsSync(packageFile)) continue;
            const info = JSON.parse(fs.readFileSync(packageFile, 'utf8')), files = [];
            const slug = String(info.name ?? 'package').replace(/[^A-Za-z0-9_.-]/gu, '_').slice(0, 48) + '-' + createHash('sha256').update(project + relative).digest('hex').slice(0, 12);
            for (const entry of fs.readdirSync(packageRoot, { withFileTypes: true })) { // 라이선스 본문과 저작권/고지 텍스트만 복사한다.
                if (!entry.isFile() || !/^(?:licen[cs]e|copying|notice|copyright)(?:[.-].*)?$/iu.test(entry.name)) continue;
                const destination = path.join(notices, slug); fs.mkdirSync(destination, { recursive: true }); fs.copyFileSync(path.join(packageRoot, entry.name), path.join(destination, entry.name), fs.constants.COPYFILE_EXCL); files.push(`${slug}/${entry.name}`);
            }
            packages.push({ project, name: info.name, version: info.version, license: info.license ?? null, files });
        }
    }
    copyFsrNotices(directory);
    fs.writeFileSync(path.join(notices, 'manifest.json'), JSON.stringify({ packages }, null, 2) + '\n', { flag: 'wx' });
    return packages.length;
}

// 이식 가능한 실제 파일만 복사한다. 외부 경로를 가리키는 링크/장치 파일은 배포하지 않는다.
function copyTree(source, destination, filter = () => true) {
    const status = fs.lstatSync(source);
    if (!filter(source)) return;
    if (status.isSymbolicLink() || (!status.isFile() && !status.isDirectory())) throw new Error('배포 자료에 링크 또는 특수 파일이 있습니다: ' + source);
    if (status.isDirectory()) {
        fs.mkdirSync(destination, { recursive: true });
        // 현재 폴더의 각 파일을 독립적으로 검사해 심볼릭 링크를 따라가지 않는다.
        for (const name of fs.readdirSync(source)) copyTree(path.join(source, name), path.join(destination, name), filter);
    } else fs.copyFileSync(source, destination, fs.constants.COPYFILE_EXCL);
}

// 매니페스트에 등록된 글꼴은 공개 자산의 확정 바이트를 사용하고 나머지 외장 글꼴도 함께 동봉한다.
// fontRoot/dataRoot는 독립 검사에서 체크아웃 줄바꿈 차이를 재현할 때만 별도 경로로 지정한다.
export function copyPackageFonts(destination, { fontRoot = path.join(REPOSITORY, 'fonts'), dataRoot = path.join(REPOSITORY, 'webpj', 'www', 'data') } = {}) {
    const manifest = JSON.parse(fs.readFileSync(path.join(dataRoot, 'manifest.json'), 'utf8'));
    const fonts = manifest.files.filter(entry => entry.path.startsWith('fonts/'));
    // 공개 복사본 자체가 손상됐으면 대체하거나 해시 검사를 생략하지 않고 배포를 거부한다.
    for (const entry of fonts) {
        const source = path.join(dataRoot, entry.path), status = fs.lstatSync(source);
        if (status.isSymbolicLink() || !status.isFile()) throw new Error('공개 글꼴 자산이 일반 파일이 아닙니다: ' + entry.path);
        const bytes = fs.readFileSync(source);
        if (bytes.length !== entry.size || createHash('sha256').update(bytes).digest('hex') !== entry.sha256) throw new Error('공개 글꼴 자산 바이트가 다릅니다: ' + entry.path);
    }
    copyTree(fontRoot, destination);
    // 최상위 fonts의 오래된 CRLF 체크아웃 대신 매니페스트와 같은 공개 복사본을 배포 폴더에 쓴다.
    for (const entry of fonts) fs.copyFileSync(path.join(dataRoot, entry.path), path.join(destination, entry.path.slice(6)));
}

// 폴더 아래 일반 파일의 상대 경로를 / 구분으로 정렬해 돌려준다. 문서 묶음의 누락과 목록 밖 파일을 비교할 때 쓴다. (2026-12-26 E3031)
function listFiles(root) {
    return fs.readdirSync(root, { recursive: true, withFileTypes: true }).filter((entry) => !entry.isDirectory()).map((entry) => path.relative(root, path.join(entry.parentPath, entry.name)).replaceAll('\\', '/')).sort();
}

// 모드 개발 문서를 배포 폴더의 실행 파일(맥은 Netstorm.app) 옆에 폴더째 복사한다. 상대 링크가 폴더 안에서 끝나므로 내용은 바꾸지 않는다.
// 사용: copyModDocs(배포폴더). 이미 있으면 덮어쓰지 않고 실패한다. (2026-12-26 E3031, EL-MODDEV-1)
export function copyModDocs(directory, source = MOD_DOCS_SOURCE) {
    const destination = path.join(directory, MOD_DOCS_NAME);
    fs.mkdirSync(destination);
    // 최상위 항목마다 링크·특수 파일을 거부하는 공통 복사를 쓴다.
    for (const name of fs.readdirSync(source)) copyTree(path.join(source, name), path.join(destination, name));
}

// 배포판의 모드 개발 문서가 필수 목록을 갖추고 저장소와 파일 목록·바이트가 같은지 확인한다.
// 사용: verifyModDocs(배포폴더). 다르면 예외를 던진다. (2026-12-26 E3031, EL-MODDEV-1)
export function verifyModDocs(directory, source = MOD_DOCS_SOURCE) {
    const packaged = path.join(directory, MOD_DOCS_NAME), files = listFiles(packaged);
    // 세 언어의 문서 가운데 하나라도 빠지면 배포를 막는다.
    for (const name of REQUIRED_MOD_DOCS) if (!files.includes(name)) throw new Error('모드 개발 문서가 없습니다: ' + name);
    if (JSON.stringify(files) !== JSON.stringify(listFiles(source))) throw new Error('모드 개발 문서의 파일 목록이 소스와 다릅니다.');
    // 각 파일의 바이트를 저장소와 비교한다.
    for (const name of files) if (!fs.readFileSync(path.join(packaged, name)).equals(fs.readFileSync(path.join(source, name)))) throw new Error('모드 개발 문서가 소스와 다릅니다: ' + name);
}

// 선택된 대상의 실행 파일·resources·외장 fonts 경로를 계산한다. 실행 시 app-paths.js의 같은 계약을 따른다.
export function packageLayout(directory, platform) {
    if (platform === 'darwin') {
        const application = directory.endsWith('.app') ? directory : path.join(directory, 'Netstorm.app');
        const resources = path.join(application, 'Contents', 'Resources');
        return { executable: path.join(application, 'Contents', 'MacOS', 'Netstorm'), resources, fonts: path.join(resources, 'fonts') };
    }
    return { executable: path.join(directory, platform === 'win32' ? 'Netstorm.exe' : 'Netstorm'), resources: path.join(directory, 'resources'), fonts: path.join(directory, 'fonts') };
}

// 현재 빌드의 제한된 파일만 새로운 고유 스테이지로 준비한다. 기존 출력이나 사용자 저장을 지우지 않는다.
export function stageApplication(parent = path.join(ROOT, 'out')) {
    fs.mkdirSync(parent, { recursive: true });
    const stage = fs.mkdtempSync(path.join(path.resolve(parent), 'package-')), application = path.join(stage, 'application'), data = path.join(stage, 'data'), editorMaps = path.join(stage, 'editor-maps'), server = path.join(stage, 'server'), movie = path.join(stage, 'movie');
    fs.mkdirSync(application);
    // CommonJS 호스트와 preload는 모두 자체 파일/Node 내장 API만 사용한다.
    for (const directory of ['main', 'preload']) copyTree(path.join(ROOT, directory), path.join(application, directory));
    for (const name of ['index.html', 'favicon.ico', 'icon.png', 'icon.icns']) { // 게임 진입 문서와 원본에서 추출한 아이콘만 넣는다.
        fs.mkdirSync(path.join(application, 'app'), { recursive: true });
        fs.copyFileSync(path.join(ROOT, 'app', name), path.join(application, 'app', name), fs.constants.COPYFILE_EXCL);
    }
    copyTree(path.join(ROOT, 'app', 'dist'), path.join(application, 'app', 'dist'));
    // AGENTS 19차 단독 Node 서버의 본체다. 실행 도우미(run-server.*)는 buildPackage가 실행 파일 옆에 따로 둔다. (2026-12-25 E3014, EL-15-06)
    fs.mkdirSync(path.join(application, 'server'));
    fs.copyFileSync(path.join(ROOT, 'server', SERVER_SCRIPT), path.join(application, 'server', SERVER_SCRIPT), fs.constants.COPYFILE_EXCL);
    // 18차 「향상된 에셋 사용」의 두 배 그림 묶음과 출처 고지다. webpj 자산(data)과 섞지 않고 앱 폴더에 둔다. (2026-12-25 E3016, EL-14-04)
    copyTree(path.join(ENHANCED_SOURCE, 'pack-2x'), path.join(application, 'enhanced', 'pack-2x'));
    fs.copyFileSync(path.join(ENHANCED_SOURCE, 'NOTICE.txt'), path.join(application, 'enhanced', 'NOTICE.txt'), fs.constants.COPYFILE_EXCL);
    const manifest = JSON.parse(fs.readFileSync(path.join(ROOT, 'package.json'), 'utf8')); // 빌드 도구/개발 의존성은 실행 매니페스트에서 제거한다.
    fs.writeFileSync(path.join(application, 'package.json'), JSON.stringify({ name: 'netstorm-elecpj', productName: 'Netstorm', version: manifest.version, description: manifest.description, main: 'main/main.js', type: 'commonjs', author: 'HJOW' }, null, 2) + '\n');
    const dataRoot = path.join(REPOSITORY, 'webpj', 'www', 'data'); // fonts는 실행 파일 옆 별도 폴더로 한 번만 복사한다.
    copyTree(dataRoot, data, (source) => path.relative(dataRoot, source).split(path.sep)[0] !== 'fonts');
    // Client 시작 서버 목록의 원본 BYTE도 외장 data/d에 포함한다. 사용자 저장본이나 웹 배포물은 수정하지 않는다.
    fs.copyFileSync(path.join(legacySourceRoot(REPOSITORY), 'd', '!rootservers.dat'), path.join(data, 'd', '!rootservers.dat'), fs.constants.COPYFILE_EXCL);
    // 편집용 loose 자료는 게임 data와 분리한다. 기존 캠페인/튜토리얼이 다른 fort로 덮이지 않아야 한다.
    const legacyMaps = path.join(legacySourceRoot(REPOSITORY), 'd'), languages = new Set(['.fort', '.english', '.korean', '.japanese', '.german', '.french', '.spanish']);
    fs.mkdirSync(path.join(editorMaps, 'd'), { recursive: true });
    for (const entry of fs.readdirSync(legacyMaps, { withFileTypes: true })) { // 원본 폴더에서 일반 맵/언어 파일만 읽고 기존 공개 자산은 덮지 않는다.
        if (!entry.isFile() || !languages.has(path.extname(entry.name).toLowerCase())) continue;
        // 원본 개발자 개인 멀티 이름/ID가 든 프로필은 배포하지 않는다. 없으면 첫 Multiplayer에서 이름 입력과 새 ID를 만든다. (2026-12-24 E2993, EL-CP1552-1: cpppj CP1552와 같은 제외)
        if (PERSONAL_PROFILE_FORTS.has(entry.name.toLowerCase())) continue;
        fs.copyFileSync(path.join(legacyMaps, entry.name), path.join(editorMaps, 'd', entry.name), fs.constants.COPYFILE_EXCL);
    }
    // 원문 서버 페이지는 불변 외장 자산이며 사용자 설정/로그는 여기에 쓰지 않는다.
    copyTree(path.join(REPOSITORY, 'cpppj', 'assets', 'server'), server);
    copyTree(MOVIE_SOURCE, movie); // resources/movie로 들어가며 앱 전용 주소 movie/가 읽는다. (2026-12-26 E3035)
    return { stage, application, data, editorMaps, server, movie, electronVersion: manifest.devDependencies.electron };
}

// 맥 번들의 실행 파일 아키텍처(thin arm64 Mach-O), Info.plist가 가리키는 원본 아이콘, 11.01 버전 표기를 확인한다.
// 사용: verifyMacBundle(packageLayout(폴더, 'darwin'), 'arm64'). 서명은 macOS의 codesign이 따로 확인한다(2026-12-14 EL-11d1).
export function verifyMacBundle(layout, arch) {
    const plist = fs.readFileSync(path.join(path.dirname(layout.resources), 'Info.plist'), 'utf8'); // packager가 쓰는 XML 속성 목록이다.
    const value = (key) => new RegExp(`<key>${key}</key>\\s*<string>([^<]*)</string>`, 'u').exec(plist)?.[1]; // 문자열 키 하나의 값만 읽는다.
    if (value('CFBundleShortVersionString') !== '11.01') throw new Error('맥 번들의 버전 표기가 11.01이 아닙니다.');
    const icon = value('CFBundleIconFile');
    if (!icon || !fs.readFileSync(path.join(layout.resources, icon)).equals(fs.readFileSync(path.join(ROOT, 'app', 'icon.icns')))) throw new Error('맥 번들 아이콘이 원본과 다릅니다.');
    const executable = fs.readFileSync(layout.executable); // 64비트 little-endian Mach-O의 magic과 cputype이다.
    if (arch === 'arm64' && (executable.readUInt32LE(0) !== 0xfeedfacf || executable.readUInt32LE(4) !== 0x0100000c)) throw new Error('배포 실행 파일의 macOS 아키텍처가 다릅니다.');
}

// 실제 실행 폴더의 필수 자료·아이콘·외장 글꼴과 개발 파일 비포함을 검증한다.
export function verifyPackage(directory, platform, arch) {
    const layout = packageLayout(directory, platform), application = path.join(layout.resources, 'app');
    // 번들에 포함되는 FSR과 모든 원본 고지가 누락·변경되지 않았는지 확인한다.
    for (const name of ['LICENSE.txt', 'ffx_a.h', 'ffx_fsr1.h']) {
        if (!fs.readFileSync(path.join(directory, 'licenses', 'amd-fsr1', name)).equals(fs.readFileSync(path.join(REPOSITORY, 'cpppj', 'third_party', 'fsr1', name)))) throw new Error('FSR 배포 고지가 원본과 다릅니다: ' + name);
    }
    verifyModDocs(directory);
    // 시작 목록은 설치 파일에 쓰지 않으며 배포 자료가 원본과 같은지 확인한다.
    if (!fs.readFileSync(path.join(layout.resources, 'data', 'd', '!rootservers.dat')).equals(fs.readFileSync(path.join(legacySourceRoot(REPOSITORY), 'd', '!rootservers.dat')))) throw new Error('배포 Client 시작 서버 목록 바이트가 다릅니다.');
    // 필수 실행 파일/코어/원본 자료/두 언어 글꼴이 빠지면 성공으로 보고하지 않는다.
    for (const file of [layout.executable, path.join(application, 'main', 'main.js'), path.join(application, 'preload', 'preload.js'), path.join(application, 'app', 'dist', 'netstorm-electron.bundle.js'), path.join(application, 'app', 'dist', 'options-host.cjs'), path.join(application, 'app', 'dist', 'editor-host.cjs'), path.join(application, 'app', 'dist', 'root-host.cjs'), path.join(application, 'app', 'dist', 'recovery-host.cjs'), path.join(layout.resources, 'data', 'manifest.json'), path.join(layout.resources, 'data', 'netstorm.tarc'), path.join(layout.resources, 'editor-maps', 'd', 'TEST01.fort'), path.join(layout.resources, 'editor-maps', 'd', 'TEST01.english'), path.join(layout.fonts, 'Galmuri11.woff2'), path.join(layout.fonts, 'NotoSansJP-VariableFont_wght.ttf'), path.join(directory, 'licenses', 'manifest.json')]) {
        if (!fs.statSync(file).isFile()) throw new Error('배포판 필수 파일이 없습니다: ' + file);
    }
    // 메인 메뉴를 바꾸는 별도 스크립트다. 원본이 있으면 배포판에도 같은 바이트로 있어야 한다. (2026-12-30 WB04-E3071, EL-HOME-1)
    const homepage = path.join(ROOT, 'app', 'homepage.js'), packagedHomepage = path.join(application, 'app', 'dist', 'homepage.js');
    if (fs.existsSync(homepage) && (!fs.existsSync(packagedHomepage) || !fs.readFileSync(packagedHomepage).equals(fs.readFileSync(homepage)))) throw new Error('배포판의 homepage.js가 없거나 원본과 다릅니다.');
    // 개인 프로필 fort는 배포 금지다(CPP1552). 편집 지도 폴더에 들어가면 실패로 알린다. (2026-12-24 E2993, EL-CP1552-1)
    for (const name of fs.existsSync(path.join(layout.resources, 'editor-maps', 'd')) ? fs.readdirSync(path.join(layout.resources, 'editor-maps', 'd')) : []) if (PERSONAL_PROFILE_FORTS.has(name.toLowerCase())) throw new Error('배포판에 개인 프로필 fort가 있습니다: ' + name);
    // 인트로 영상이 빠지거나 잘리면 메뉴의 Intro 단추가 사라지므로 바이트까지 확인한다. (2026-12-26 E3035)
    for (const name of fs.readdirSync(MOVIE_SOURCE)) if (!fs.readFileSync(path.join(layout.resources, 'movie', name)).equals(fs.readFileSync(path.join(MOVIE_SOURCE, name)))) throw new Error('배포 인트로 영상이 원본과 다릅니다: ' + name);
    // 실제 세 서버 템플릿이 빠지거나 소스와 다르면 배포 성공으로 세지 않는다.
    for (const name of ['Admin.server', 'Update.server', 'Guild.server']) if (!fs.readFileSync(path.join(layout.resources, 'server', name)).equals(fs.readFileSync(path.join(REPOSITORY, 'cpppj', 'assets', 'server', name)))) throw new Error('배포 서버 템플릿 바이트가 다릅니다: ' + name);
    if (!fs.readFileSync(path.join(application, 'app', 'favicon.ico')).equals(fs.readFileSync(path.join(REPOSITORY, 'webpj', 'www', 'favicon.ico')))) throw new Error('원본 favicon 바이트가 다릅니다.');
    const manifest = JSON.parse(fs.readFileSync(path.join(layout.resources, 'data', 'manifest.json'), 'utf8')); // 공개 자산509개를 외장 fonts 경로까지 실제 바이트로 검증한다.
    // manifest의 모든 자산 크기와 해시가 배포판 파일과 같은지 확인한다.
    for (const entry of manifest.files) {
        const file = entry.path.startsWith('fonts/') ? path.join(layout.fonts, entry.path.slice(6)) : path.join(layout.resources, 'data', entry.path);
        const bytes = fs.readFileSync(file);
        if (bytes.length !== entry.size || createHash('sha256').update(bytes).digest('hex') !== entry.sha256) throw new Error('배포 자산 바이트가 다릅니다: ' + entry.path);
    }
    if (platform === 'win32') {
        const executable = fs.readFileSync(layout.executable); // x64와ARM64를 이름만 바꾼 같은 실행 파일로 배포하지 않도록 PE Machine도 검증한다.
        if (arch && executable.readUInt16LE(executable.readUInt32LE(0x3c) + 4) !== ({ x64: 0x8664, arm64: 0xaa64 })[arch]) throw new Error('배포 실행 파일의 Windows 아키텍처가 다릅니다.');
        const icons = NtExecutableResource.from(NtExecutable.from(executable)).entries.filter((entry) => entry.type === 3).map((entry) => Buffer.from(entry.bin));
        const source = fs.readFileSync(path.join(REPOSITORY, 'assets', 'Netstorm.ico')), count = source.readUInt16LE(4); // 원본 ICO의 실제 RT_ICON payload를 직접 비교한다.
        if (icons.length !== count) throw new Error('실행 파일의 원본 아이콘 프레임 수가 다릅니다.');
        for (let index = 0; index < count; index++) { // 32/16픽셀4비트 원본 DIB·색표·투명 마스크까지 모두 일치해야 한다.
            const size = source.readUInt32LE(14 + index * 16), offset = source.readUInt32LE(18 + index * 16);
            if (!icons.some((icon) => icon.equals(source.subarray(offset, offset + size)))) throw new Error('실행 파일 아이콘이 원본과 다릅니다.');
        }
    }
    if (platform === 'darwin') verifyMacBundle(layout, arch);
    // 실행 도우미가 빠지거나 Windows 줄바꿈으로 바뀌면 Linux에서 실행되지 않는다.
    if (platform === 'linux') {
        const launcher = fs.readFileSync(path.join(directory, 'run-netstorm.sh'));
        if (launcher.includes(13) || !launcher.equals(fs.readFileSync(path.join(ROOT, 'tools', 'linux', 'run-netstorm.sh')))) throw new Error('Linux 실행 도우미가 소스와 다르거나 줄바꿈이 바뀌었습니다.');
    }
    // 단독 서버 본체와 실행 도우미가 소스와 같은 바이트인지 확인한다. 줄바꿈이 바뀌면 셸/배치가 실행되지 않는다. (2026-12-25 E3014, EL-15-06)
    for (const [file, source] of [[path.join(application, 'server', SERVER_SCRIPT), SERVER_SCRIPT], [path.join(directory, serverRunner(platform)), serverRunner(platform)]]) if (!fs.readFileSync(file).equals(fs.readFileSync(path.join(ROOT, 'server', source)))) throw new Error('단독 서버 파일이 소스와 다릅니다: ' + source);
    // 배포본의 게임 자료로 두 배 그림 묶음의 모든 파일을 검증한다. 목록에 없는 파일(업스케일 도구·AI 모델 등)이 섞이면 실패한다. (2026-12-25 E3016, EL-14-04)
    const enhanced = path.join(application, 'enhanced'), pack = verifyEnhancedPack(path.join(enhanced, 'pack-2x'), path.join(layout.resources, 'data'));
    if (!pack.usable) throw new Error('향상된 에셋 묶음을 쓸 수 없습니다: ' + pack.reason);
    if (!fs.readFileSync(path.join(enhanced, 'NOTICE.txt')).equals(fs.readFileSync(path.join(ENHANCED_SOURCE, 'NOTICE.txt')))) throw new Error('향상된 에셋 고지가 소스와 다릅니다.');
    const listed = new Set(['NOTICE.txt', 'pack-2x/manifest.json', ...pack.outputs.map((file) => 'pack-2x/' + file.path)]);
    // 향상된 에셋 폴더에 목록에 없는 파일이 섞였는지 확인한다.
    for (const entry of fs.readdirSync(enhanced, { recursive: true, withFileTypes: true })) if (entry.isFile() && !listed.has(path.relative(enhanced, path.join(entry.parentPath, entry.name)).replaceAll('\\', '/'))) throw new Error('향상된 에셋에 목록 밖 파일이 있습니다: ' + entry.name);
    for (const name of ['node_modules', 'out', 'tests', 'tools', 'src']) if (fs.existsSync(path.join(application, name))) throw new Error('개발 파일이 배포판에 포함됐습니다: ' + name); // 실행에 필요 없는 디렉터리를 차단한다.
    return { directory, platform, ...(arch ? { arch } : {}), ...layout };
}

// 고유 스테이지와 출력 폴더를 사용한다. 배포 중 패키지 다운로드는 고정 Electron 버전이며 실행 중 자동 다운로드는 없다.
export async function buildPackage({ platform = process.platform, arch = process.arch, out = path.join(ROOT, 'out', 'packages') } = {}) {
    if (!TARGETS.includes(`${platform}-${arch}`)) throw new Error('지원하지 않는 배포 대상입니다: ' + platform + '-' + arch);
    if (platform === 'darwin' && process.platform !== 'darwin') throw new Error('macOS 배포판은 macOS에서 만들어야 합니다.');
    const input = stageApplication();
    fs.mkdirSync(out, { recursive: true });
    const destination = fs.mkdtempSync(path.join(path.resolve(out), 'build-')); // 기존 배포판을 덮지 않는 출력 소유권이다.
    // 맥은 appVersion이 그대로 Info.plist의 표시 버전이 되므로 11.01을 직접 쓴다. Windows는 아래 resedit이 표시 문자열을 고친다.
    const appVersion = platform === 'darwin' ? '11.01' : '11.1.0', buildVersion = platform === 'darwin' ? '11.01' : '11.1.0.0';
    const paths = await packager({
        dir: input.application, out: destination, name: 'Netstorm', executableName: 'Netstorm', platform, arch, electronVersion: input.electronVersion,
        asar: false, prune: false, overwrite: false, appVersion, buildVersion, appCopyright: 'Copyright 2026 HJOW',
        icon: path.join(ROOT, 'app', platform === 'win32' ? 'favicon.ico' : platform === 'darwin' ? 'icon.icns' : 'icon.png'),
        win32metadata: { CompanyName: 'HJOW', FileDescription: 'NetStorm 11.01', ProductName: 'NetStorm 11.01', OriginalFilename: 'Netstorm.exe' },
        extraResource: [input.data, input.editorMaps, input.server, input.movie],
    });
    if (paths.length !== 1) throw new Error('배포판 출력 수가 올바르지 않습니다.');
    const directory = paths[0], layout = packageLayout(directory, platform);
    copyPackageFonts(layout.fonts);
    fs.copyFileSync(path.join(REPOSITORY, 'LICENSE'), path.join(directory, 'LICENSE-Netstorm.txt'), fs.constants.COPYFILE_EXCL); // Electron의 LICENSE를 보존하고 게임 복원 코드의 허가문도 별도로 둔다.
    copyLicenseNotices(directory);
    copyModDocs(directory);
    // 게임 없이 서버만 켜는 도우미를 실행 파일(맥은 Netstorm.app) 옆에 둔다. (2026-12-25 E3014, EL-15-06)
    const runner = path.join(directory, serverRunner(platform));
    fs.copyFileSync(path.join(ROOT, 'server', serverRunner(platform)), runner, fs.constants.COPYFILE_EXCL); if (platform !== 'win32') fs.chmodSync(runner, 0o755);
    // ZIP이 담지 못하는 chrome-sandbox 권한 안내용 실행 도우미를 게임 실행 파일 옆에 둔다(EL-11c3a).
    if (platform === 'linux') {
        const launcher = path.join(directory, 'run-netstorm.sh');
        fs.copyFileSync(path.join(ROOT, 'tools', 'linux', 'run-netstorm.sh'), launcher, fs.constants.COPYFILE_EXCL); fs.chmodSync(launcher, 0o755);
    }
    if (platform === 'win32') await resedit(layout.executable, { fileVersion: '11.01', productVersion: '11.01' }); // 고정 정수 버전과 사용자에게 보이는 버전 문자열을 함께 설정한다.
    return verifyPackage(directory, platform, arch);
}

// 정해진 옵션 이름과 값 한 쌍만 처리한다. 빈 입력/알 수 없는 인수는 잘못된 출력 경로를 만들기 전에 거부한다.
function argumentsFor(values) {
    const result = {};
    for (let index = 0; index < values.length; index += 2) { // 인수의 옵션/값 쌍을 검증한 뒤 사용한다.
        const name = values[index]?.slice(2), value = values[index + 1];
        if (!['platform', 'arch', 'out'].includes(name) || !values[index].startsWith('--') || !value?.trim() || Object.hasOwn(result, name)) throw new Error('사용법: package.mjs [--platform 대상] [--arch 아키텍처] [--out 새 출력 상위 폴더]');
        result[name] = value;
    }
    return result;
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
    buildPackage(argumentsFor(process.argv.slice(2))).then((result) => console.log(JSON.stringify(result)), (error) => { console.error(error); process.exitCode = 1; });
}
