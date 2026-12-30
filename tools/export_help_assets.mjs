// 사용자 제공 게임 자료와 기존 판독기로 도움말 그림·TYPE 값을 추출한다. 원본은 읽기만 한다.
import { readFileSync, writeFileSync, mkdirSync, readdirSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { createHash } from 'node:crypto';
import { deflateSync } from 'node:zlib';
import { TaffArchive } from '../webpj/www/assets/taff.js';
import { TypeTable, typeNumber, typeString } from '../webpj/www/assets/type-table.js';
import { ShapeDatabase } from '../webpj/www/assets/shapes.js';
import { GamePalette } from '../webpj/www/assets/palette.js';

const root = resolve(fileURLToPath(new URL('..', import.meta.url))); // 실행 위치에 의존하지 않는 저장소 루트다.
const data = resolve(root, 'assets/game-data'); // 11.01 비용을 가진 느슨한 TYPE이 아카이브보다 우선한다.
const bytes = readFileSync(resolve(data, 'netstorm.tarc')); // 사용자 제공 원본에서 구성한 기존 자산 아카이브다.
const archive = new TaffArchive(bytes); // 복원된 형식 판독기를 그대로 재사용한다.
const loose = new Map(readdirSync(resolve(data, 'd')).map(name => [name.toLowerCase(), name])); // Windows 이외 환경에서도 대소문자 우선순위를 유지한다.
const overrides = []; // 사용한 느슨한 파일의 내용 해시로 원천을 기록한다.

// 게임과 같은 느슨한 파일 우선순위로 자료를 읽고 아카이브는 변경하지 않는다.
function read(name) {
    const leaf = name.replaceAll('\\', '/').split('/').pop().toLowerCase(); // 고정된 d 자산 이름만 받는다.
    if (loose.has(leaf)) {
        const value = readFileSync(resolve(data, 'd', loose.get(leaf))); // 원본 대신 클론 자산의 승인된 비용 변경을 반영한다.
        overrides.push({file: `assets/game-data/d/${loose.get(leaf)}`, sha256: createHash('sha256').update(value).digest('hex')});
        return value;
    }
    const value = archive.read(name); // 기존 판독기가 반환하는 새 바이트 사본이다.
    if (!value) throw new Error(`자산 없음: ${name}`);
    return value;
}

const decoder = new TextDecoder('windows-1252'); // 원본 영어 TYPE과 도움말의 부호화다.
const table = TypeTable.fromArchive({read}, value => decoder.decode(value), (name, error) => { throw new Error(`${name}: ${error.message}`); }); // 누락 TYPE을 빈 성공으로 바꾸지 않는다.
const shapes = new ShapeDatabase(read('\\d\\_shapes.shp')); // 기존 RLE 판독기로 프레임을 푼다.
const palette = GamePalette.parse(read('\\d\\GIFCLOUD.COL')); // 원본 게임의 공통 256색 팔레트다.
const groups = { // 도움말에 나오는 생산 유닛·건물·환경·주문을 빠짐없이 묶는다.
    core: ['priest', 'windVortex', 'rainVortex', 'thunderVortex', 'sunFactory', 'windFactory', 'rainFactory', 'thunderFactory', 'altar', 'outpost'],
    economy: ['windBattery', 'rainBattery', 'thunderBattery', 'sunWalker', 'windWalker', 'rainWalker', 'bulf', 'sunBalloon', 'windBalloon', 'rainBalloon'],
    attack: ['sunArcher', 'sunCannon', 'windArcher', 'rainCannon', 'thunderArcher', 'thunderCannon'],
    air: ['sunAviary', 'sunFlyer', 'windAviary', 'windFlyer', 'rainAviary', 'rainFlyer'],
    defense: ['sunBlocker', 'windBlocker', 'thunderBlocker', 'rainBlocker', 'growingRainBlocker', 'sunFence', 'rainFence', 'thunderFence'],
    world: ['bridge', 'geyser', 'emptyGeyser', 'nugget', 'residence', 'edgeFarm', 'buried'],
    spells: ['bombExplodeSmall', 'bombExplodeMedium', 'bombExplodeLarge', 'bombHeal', 'bombInvisible', 'bombParalyze', 'bombHardener', 'bombTreason', 'bombTwister', 'bombIITwister', 'bombIIITwister', 'bombGraviton', 'BOMBmeteor', 'bombIMano', 'bombIIMano', 'bombIIIMano', 'bombLightingZap', 'bombLightingwave'],
};

// PNG 컨테이너의 CRC32를 계산한다. 이미지 픽셀을 다시 그리거나 보정하지 않는다.
function crc32(value) {
    let result = 0xffffffff; // PNG가 정한 초기 비트다.
    for (const byte of value) { // 각 바이트를 표준 반사 다항식으로 누적한다.
        result ^= byte;
        // 바이트의 8비트를 다항식 0xedb88320으로 한 비트씩 처리한다.
        for (let bit = 0; bit < 8; bit += 1) result = (result >>> 1) ^ ((result & 1) ? 0xedb88320 : 0);
    }
    return (result ^ 0xffffffff) >>> 0;
}

// PNG 청크의 길이·종류·내용·CRC를 직렬화한다.
function chunk(kind, value) {
    const name = Buffer.from(kind), size = Buffer.alloc(4), check = Buffer.alloc(4); // 고정 폭의 PNG 필드다.
    size.writeUInt32BE(value.length);
    check.writeUInt32BE(crc32(Buffer.concat([name, value])));
    return Buffer.concat([size, name, value, check]);
}

// 해독된 색 번호와 투명도를 그대로 RGBA PNG로 변환한다. 확대나 색 보정은 하지 않는다.
function png(image) {
    const header = Buffer.alloc(13), pixels = Buffer.alloc((image.width * 4 + 1) * image.height); // PNG 행 필터0과 RGBA 바이트다.
    header.writeUInt32BE(image.width, 0);
    header.writeUInt32BE(image.height, 4);
    header[8] = 8;
    header[9] = 6;
    for (let y = 0; y < image.height; y += 1) { // 원본의 위에서 아래 순서로 변환한다.
        for (let x = 0; x < image.width; x += 1) { // 투명도는 검은 색 번호와 독립적으로 유지한다.
            const source = y * image.width + x, target = y * (image.width * 4 + 1) + 1 + x * 4, color = image.indices[source] * 3;
            pixels[target] = palette.rgb[color]; pixels[target + 1] = palette.rgb[color + 1]; pixels[target + 2] = palette.rgb[color + 2]; pixels[target + 3] = image.opacity[source];
        }
    }
    return Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]), chunk('IHDR', header), chunk('IDAT', deflateSync(pixels)), chunk('IEND', Buffer.alloc(0))]);
}

mkdirSync(resolve(root, 'helps/images'), {recursive: true});
mkdirSync(resolve(root, 'extracted'), {recursive: true});
const units = []; // 각 그림의 TYPE·물리 프레임과 제품 비용의 값 사본이다.
for (const [group, names] of Object.entries(groups)) { // 카테고리와 원래 자료 번호를 함께 보존한다.
    for (const name of names) { // 특수 프레임을 그림으로 오인하지 않도록 후보를 검증한다.
        const typeId = table.find(name), view = table.view(typeId), definition = table.definitions[view.block]; // 같은 로딩 순서의 TYPE·그림 정의다.
        const candidates = [definition.helpFrame, view.gumpFrame, view.defaultFrame]; // 원본 도움말 그림을 먼저 사용한다.
        const frame = candidates.find(value => value >= 0 && !shapes.frame(view.block, value).special); // 기본 프레임도 없으면 명시 실패다.
        if (frame === undefined) throw new Error(`도움말 그림 없음: ${name}`);
        const image = shapes.decode(view.block, frame), encoded = png(image); // 실제 원본 인덱스 픽셀의 무손실 변환이다.
        writeFileSync(resolve(root, 'helps/images', name + '.png'), encoded);
        units.push({key:name, group, typeId, name:typeString(definition, 'description'), cost:typeNumber(definition, 'cost'), hp:typeNumber(definition, 'maxHitPoints'), range:typeNumber(definition, 'range'), image:{file:'images/' + name + '.png', block:view.block, frame, width:image.width, height:image.height, sha256:createHash('sha256').update(encoded).digest('hex')}});
    }
}
const result = {archive:'assets/game-data/netstorm.tarc', archiveSha256:createHash('sha256').update(bytes).digest('hex'), overrides:[...new Map(overrides.map(row=>[row.file,row])).values()], units, english:decoder.decode(archive.read('\\d\\help.english'))}; // 원문 도움말은 로컬 중간 파일에만 둔다.
writeFileSync(resolve(root, 'extracted/help-1583-assets.json'), JSON.stringify(result));
console.log(JSON.stringify({images:units.length, output:'helps/images', metadata:'extracted/help-1583-assets.json'}));
