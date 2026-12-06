// Native 직렬화 CPP 관측과 같은 독립 공개 입력을 실제 JS 파생 객체로 구성한다. Frame/부착/생산은 실행하지 않는다.
import { FrameCodeTable } from '../../webpj/www/assets/terrain-tiles.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
import { SquidProcess, SquidProcessState } from '../../webpj/www/core/squid-process.js';
import { SidPool } from '../../webpj/www/core/sid-pool.js';
import { DaisProcess } from '../../webpj/www/core/raw-dais-process-data.js';
import { ConstructionProcess, ConstructionProcessState, RawConstructionProcess, createConstructionProcessFields } from '../../webpj/www/core/raw-construction-process.js';
import { RawGunProcess, GunProcess, GunProcessFields, GunProcessState } from '../../webpj/www/core/raw-gun-process.js';
import { RawFlyerProcess, FlyerProcess, FlyerProcessFields } from '../../webpj/www/core/raw-flyer-process.js';
import { RawSunAviaryProcess, SunAviaryProcess, SunAviaryProcessFields } from '../../webpj/www/core/raw-sun-aviary-process.js';
import { RawWindAviaryProcess, WindAviaryProcess } from '../../webpj/www/core/raw-wind-aviary-process.js';
import { WindAviaryProcessFields } from '../../webpj/www/core/raw-wind-aviary-state.js';
import { RawRainAviaryProcess, RainAviaryProcess, RainAviaryProcessFields } from '../../webpj/www/core/raw-rain-aviary-process.js';
import { BombEffectTimerProcess } from '../../webpj/www/core/raw-bomb-effect-timer.js';
import { RawGunAnimation, GunAnimationKind, GunAnimationProcess, GunAnimationFields } from '../../webpj/www/core/raw-gun-animation.js';
import { RawCannonFire, CannonFireState, CannonFireProcess } from '../../webpj/www/core/raw-cannon-fire.js';
import { RawArcherAnimation, ArcherAnimationState, ArcherAnimationProcess, ArcherAnimationFields } from '../../webpj/www/core/raw-archer-animation.js';
import { RawCrossbowAnimation, CrossbowAnimationState, CrossbowAnimationProcess } from '../../webpj/www/core/raw-crossbow-animation.js';
import { RawIceCannonFire, IceCannonFireProcess, IceCannonFireFields } from '../../webpj/www/core/raw-ice-cannon-fire.js';
import { RawPathProcess, RawPathProcessState } from '../../webpj/www/core/raw-path-process.js';
// 실제 serializer가 거부해야 하는 별도 파생이다. Frame을 선택하면 실패하며 성공 stub을 제공하지 않는다.
class Unknown extends SquidProcess { runFrame() { throw new Error('unselected unknown frame'); } }
// 관측용 hex이며 게임의 원문 필드/시각으로 사용하지 않는다.
const hex = bytes => Buffer.from(bytes).toString('hex') || '-';
// 실제 쓰면 실패하는 외부 장치다. 등록/순수 writer에서 성공값을 합성하지 않는다.
const forbidden = () => { throw new Error('unselected construction effect'); };
// 실제 애니메이션 다섯 종류가 소유한 같은 접두만 빌린다.
export function nativeAnimationImage(process) { if (process instanceof GunAnimationProcess || process instanceof CannonFireProcess || process instanceof ArcherAnimationProcess || process instanceof CrossbowAnimationProcess) return process.fields.bytes; if (process instanceof IceCannonFireProcess) return process.fields.common.bytes; return null; }
// C++ aggregate {}와 같은 명시0 이미지를 실제 필드 객체에 제공한다.
function zero(fields) { fields.bytes.fill(0); return fields; }
// CPP와 같은188TYPE/프레임 표·실제 Pool과 실제 파생 논리를 구성한다.
export function nativeProcessWriteScene() {
    const types = Array.from({ length: 188 }, () => ({ flags1: 0, flags2: 0, zOrder: 0 })), frames = types.map(() => new FrameCodeTable([])), shapes = types.map(() => ({ frameCount: 0 })), storage = new RawSurfaceStorage(types, frames, shapes), pool = storage.pool;
    const hooks = Object.fromEntries(['reserve', 'effect', 'attach', 'loadSound', 'reserveSound', 'attachSound', 'refresh', 'maxHitPoints', 'updateDisplay', 'removeContained', 'playAt', 'readySound', 'play', 'unpop', 'repop', 'push'].map(name => [name, forbidden]));
    const construction = new RawConstructionProcess(pool, storage.types, new ConstructionProcessState(), hooks), gun = new RawGunProcess(pool, storage.types, new GunProcessState()), flyer = new RawFlyerProcess(pool, storage.types, { server: () => true, now: () => 0, processType: () => 31, checking: () => 0 }, {});
    const sun = new RawSunAviaryProcess(pool, { server: () => true, editor: () => 0, checking: () => 0, now: () => 0, processType: () => 32, flyerType: () => 73 }, {}), wind = new RawWindAviaryProcess(pool, { fort: () => false, friendlyFire: () => false, server: () => true, boss: () => true, editor: () => 0, checking: () => 0, now: () => 0, processType: () => 59, flyerType: () => 138, aviaryType: () => 139 }, {}), rain = new RawRainAviaryProcess(pool, { fort: () => false, friendlyFire: () => false, server: () => true, editor: () => 0, checking: () => 0, now: () => 0, processType: () => 60, flyerType: () => 144 }, {});
    const plain = types.map(() => ({})), archerTypes = types.map(() => ({})), animation = new RawGunAnimation(pool, storage.types, { now: 0 }), cannonState = new CannonFireState(), cannon = new RawCannonFire(pool, storage.types, plain, cannonState), archer = new RawArcherAnimation(pool, storage.types, archerTypes, new ArcherAnimationState()), crossbow = new RawCrossbowAnimation(pool, storage.types, archerTypes, new CrossbowAnimationState()), ice = new RawIceCannonFire(pool, storage.types, plain, cannonState);
    const pathState = new RawPathProcessState(new SquidProcessState()), pathHooks = Object.fromEntries(['unpop', 'repop', 'pop', 'halt', 'arrival', 'soundId', 'stepSound', 'clearBlocked', 'cleanup'].map(name => [name, forbidden])), otherPool = new SidPool(32768, { server: true }); let trace = '';
    storage.bindGraphTrace((level, text) => { trace += level + ':' + text; }); // CPP와 같은 실제 로그 경계이며 모든 문자열을 보존한다.
    // 각 독립 사례는 새로운 실제 파생 필드를 사용하고 관련 논리의 생존 참조는 같은 장면이 소유한다.
    const make = name => {
        if (name === 'dais') return new DaisProcess();
        if (name === 'construction') return new ConstructionProcess(construction, createConstructionProcessFields());
        if (name === 'gun') return new GunProcess(gun, zero(new GunProcessFields()));
        if (name === 'flyer') return new FlyerProcess(flyer, zero(new FlyerProcessFields()));
        if (name === 'sun') return new SunAviaryProcess(sun, zero(new SunAviaryProcessFields()));
        if (name === 'wind') return new WindAviaryProcess(wind, zero(new WindAviaryProcessFields()));
        if (name === 'rain') return new RainAviaryProcess(rain, zero(new RainAviaryProcessFields()));
        if (name === 'timer') return new BombEffectTimerProcess(pool, storage.types, () => 0, {});
        if (name === 'path' || name === 'foreignPath') { const process = new RawPathProcess(name === 'path' ? pool : otherPool, storage.hash, storage.types, storage.frames, storage.shapes, storage.spots, pathState, pathHooks); process.runtime.setPath([{ x: 1, y: 2 }, { x: 3, y: 4 }], [1, 1]); return process; }
        if (name === 'gunRotate' || name === 'gunFire') { const fields = new GunAnimationFields(), kind = name === 'gunRotate' ? GunAnimationKind.SunRotate : GunAnimationKind.SunFire; animation.initialize(fields, kind, 1, 2); return new GunAnimationProcess(animation, fields, kind); }
        if (name === 'cannon') { const fields = new GunAnimationFields(); cannon.initialize(fields, 1, 2); return new CannonFireProcess(cannon, fields); }
        if (name === 'archerRotate' || name === 'archerFire') { const fields = new ArcherAnimationFields(), fire = name === 'archerFire'; archer.initialize(fields, fire, 1, 2); return new ArcherAnimationProcess(archer, fields, fire); }
        if (name === 'crossbow') { const fields = new GunAnimationFields(); crossbow.initialize(fields, 1, 2); return new CrossbowAnimationProcess(crossbow, fields); }
        if (name === 'ice') { const fields = new IceCannonFireFields(); ice.initialize(fields, 1, 2); return new IceCannonFireProcess(ice, fields); }
        if (name !== 'unknown') throw new Error('알 수 없는 독립 파생 입력'); return new Unknown();
    };
    return { storage, make, clearTrace: () => { trace = ''; }, trace: () => hex(Buffer.from(trace)), dispose: () => storage.dispose() };
}
// 전체 Path runtime은 CPP와 같은 modulo32 rolling으로 읽는다. 게임 상태에는 쓰지 않는다.
function hash(bytes) { let value = 0; for (const byte of bytes) value = (Math.imul(value, 131) + byte) >>> 0; return value; }
// 실제 현재 필드만 기록하며 포인터/구조체 padding을 기대값으로 삼지 않는다.
export function nativeProcessWriteState(process) {
    const fields = process.fields;
    if (process instanceof IceCannonFireProcess) return 'I:' + hex(fields.common.bytes) + ':' + hex(fields.extra);
    if (fields?.bytes && !(process instanceof RawPathProcess)) return 'B:' + hex(fields.bytes);
    if (process instanceof RawPathProcess) return 'P:' + hash(process.runtime.bytes);
    if (process instanceof ConstructionProcess) { const times = new DataView(new ArrayBuffer(16)); times.setFloat64(0, fields.start, true); times.setFloat64(8, fields.end, true); return 'C:' + [fields.dirty, fields.sound, fields.additional, hex(new Uint8Array(times.buffer, 0, 8)), hex(new Uint8Array(times.buffer, 8, 8))].join(','); }
    if (process instanceof BombEffectTimerProcess) { const time = new DataView(new ArrayBuffer(8)); time.setFloat64(0, fields.endTime, true); return 'T:' + [fields.capacity, fields.flags, fields.members.length, hex(new Uint8Array(time.buffer))].join(','); }
    return '-';
}
// 같은 실제 초기화 후 raw 메타데이터 입력을 바꿔 serializer의 OnAttached 동기화를 확인한다.
export function prepareNativeProcessWrite(process) { nativeAnimationImage(process)?.fill(0xa5, 4, 12); }
// 변경된 현재 Native 머리/선언DWORD를 CPP의 두 번째 입력 구간과 같게 만든다.
export function customizeNativeProcessHeaders(owner) {
    const names = ['gunProcessHeader', 'flyerProcessHeader', 'sunAviaryHeader', 'windAviaryHeader', 'rainAviaryHeader', 'bombTimerHeader', 'daisProcessHeader', 'constructionHeader', 'fireAnimationHeader', 'rotateAnimationHeader'];
    // 각 실제 두BYTE에 서로 다른 현재 입력을 직접 쓴다.
    for (let index = 0; index < names.length; index += 1) owner[names[index]].set([0x80 + index, 0xf0 + index]);
    owner.bombTimerInitialLength = 0x12340002; Object.assign(owner.pathPacketHeader, { packetId: 0xee, packetFlags: 0xff, packetLength: 0x12340002 });
}
