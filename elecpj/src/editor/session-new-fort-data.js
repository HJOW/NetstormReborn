// 원본 신규 Fort 자료 부모를 같은 실제 Client/Template/SP/Core/난수에 연결한다.
import { createNewFortData } from './raw-new-fort.js';
import { finishFortSubscriberRegistration } from './raw-fort-subscriber.js';
import { makeSessionSubscriberRegistration, saveSessionFortSubscriber } from './session-fort-subscriber.js';
import { snapshotFortMoney } from '../../../webpj/www/core/raw-fort-money-save.js';

// 선택된 장치만 요구하며 부분 ID/handle/Core/난수 효과는 되돌리지 않는다.
function need(devices, name, ...args) { if (typeof devices?.[name] !== 'function') throw new Error('신규 Fort 실제 Session 장치 미연결:' + name); return devices[name](...args); }
// 같은 분산 SP의 DWORD를 float32로 해석한다. PlayerKnown 분기는 원문 부모가 판정한다.
function float(bits) { const view = new DataView(new ArrayBuffer(4)); view.setUint32(0, bits, true); return view.getFloat32(0, true); }
// 현재 슬롯의 실제 manager만 읽으며 범위 밖은 수정 전에 거부한다.
function manager(owner, slot) { if (!Number.isInteger(slot) || slot < 0 || slot >= 9) throw new RangeError('신규 Fort Money의 실제 Template9 범위'); const bytes = owner.templateStorage.headers(); return new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(slot * 20, true); }

// 외곽 manager/State bit0/alternate/Subscriber 재읽기는 호출자가 원문 순서로 수행한다.
export function createSessionNewFortData(owner) {
    const random = owner.services.randomGlobals; if (!random) throw new Error('신규 Fort의 실제 Client 난수 소유자 누락');
    const current = {
        get subscriber() { return owner.globals.mySubscriber; }, set subscriber(value) { owner.globals.mySubscriber = value >>> 0; },
        handle: () => owner.handle, editor: () => owner.globals.editor, playerKnown: () => owner.playerState.playerKnown, localOwner: () => owner.playerState.battleOwner, templateOwner: () => owner.playerState.templateOwner,
        get coreActive() { return owner.coreDataGlobals.active; }, set coreActive(value) { owner.coreDataGlobals.active = value; },
        get coreSeed() { return random.fortCoreSeed; }, set coreSeed(value) { random.fortCoreSeed = value >>> 0; },
    }; // 모든 getter는 각 효과 위치에서 같은 현재 소유자의 칸을 다시 읽는다.
    createNewFortData(current, {
        translate: (key) => need(owner.services.editorPlayerUi, 'translate', key),
        configure: (key, bytes) => need(owner.services.install, 'setConfig', key, new Uint8Array(bytes.buffer, bytes.byteOffset, bytes.byteLength + 1)),
        title: () => need(owner.services.install, 'refreshWindowTitle'), registerSubscriber: () => finishFortSubscriberRegistration(current, makeSessionSubscriberRegistration(owner)),
        sp: (slot) => float(owner.sp.get(slot)), addSp: (amount) => owner.hp.addSp(owner.playerState.battleOwner, amount),
        coreData: () => owner.coreDataGlobals.read(owner.playerState, owner.core.ownerMode.challenge ? 1 : 0, { assertion: (line) => { throw new Error('신규 Fort 현재 Core 원문 진단:' + line); } }),
        coreWrite: (slot) => owner.writeFortCoreDataBody(slot), prepareRandom: () => owner.seed.reseed(), nextRandom: (bound) => owner.random.next(bound),
        subscriber: (slot, id, bytes) => saveSessionFortSubscriber(owner, slot, id, bytes), territory: (slot, records) => owner.writeTerritory(slot, records),
        money: (slot) => {
            let stream = null; // Create 반환 당시 같은 Money 노드를 일반 writer가 빌린다.
            snapshotFortMoney(slot, owner.random, {
                manager: (selected) => manager(owner, selected), create: (selected, name) => { stream = owner.templateStorage.createManagerSection(selected, name); return 1; },
                write: (token, bytes) => { if (token !== 1 || !stream) throw new Error('신규 Fort Money의 실제 고정 stream 누락'); owner.templateStorage.writeSection(stream, bytes); },
            });
        },
        state: (slot) => owner.templateState.get(slot), notify: (slot) => owner.templateState.changed(slot),
    });
}
