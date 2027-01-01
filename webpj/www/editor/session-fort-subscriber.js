// 기존/신규 Fort Subscriber의 실제 Session handle·ID·Template stream과 같은 Client CRT 등록을 연결한다.
import { finishFortSubscriberRegistration, loadFortSubscriber, saveFortSubscriber } from './raw-fort-subscriber.js';
import { generateSubscriberId, bindSubscriberIdCrtRandom } from './raw-subscriber-id-generate.js';

// 선택된 현재 장치만 요구하며 앞선 ID/handle/stream/CRT 변경을 보존한다.
function need(hooks, name, ...args) { if (typeof hooks?.[name] !== 'function') throw new Error('Session Subscriber 장치 미연결: ' + name); return hooks[name](...args); }
// 같은 Template9의 현재manager이며 고정slot을 다른owner로 바꾸지 않는다.
function manager(owner, slot) { if (!Number.isInteger(slot) || slot < 0 || slot >= 9) throw new RangeError('Session Subscriber의 실제Template9 범위'); const bytes = owner.templateStorage.headers(); return new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(slot * 20, true); }
// 현재 World의 mySubscriber는 같은 Client 전역의 getter/setter다.
function subscriber(owner) { return { get subscriber() { return owner.globals.mySubscriber; }, set subscriber(value) { owner.globals.mySubscriber = value >>> 0; } }; }

// CPP SubscriberRegistrationHooks의 함수값을 복사하되 generate는 같은 실제 Client CRT/초기화DWORD에 연결한다.
export function makeSessionSubscriberRegistration(owner) {
    const input = owner.services.subscriber ?? {};
    return { assertion: input.assertion, readRegistered: input.readRegistered, configure: input.configure,
        generate: () => {
            const random = owner.services.randomGlobals; if (!random) throw new Error('Session Subscriber 실제Client CRT 소유자 미연결');
            const globals = { get initialized() { return random.subscriberIdInitialized; }, set initialized(value) { random.subscriberIdInitialized = value >>> 0; } };
            return generateSubscriberId(globals, bindSubscriberIdCrtRandom(random.crt, { time32: owner.services.unixSeconds, clock: owner.services.subscriber?.clock, expired: (level, text) => need(owner.services.player, 'log', level, text) }));
        },
    };
}

// 파일의 정상꼬리에서 같은 handle/ID에 읽는다. 설정이름·제목·World/loaded는 바깥부모가 순서대로 처리한다.
export function loadSessionFortSubscriber(owner, slot) {
    const storage = owner.templateStorage, streams = [], hooks = makeSessionSubscriberRegistration(owner);
    if (owner.headers !== storage.headers()) throw new Error('Session Subscriber의 같은Template 헤더 계약');
    Object.assign(hooks, {
        manager: (selected) => manager(owner, selected),
        select: (current, name, writable) => { if (current !== manager(owner, slot)) throw new Error('Session Subscriber의 현재manager 불일치'); streams.push(storage.selectSection(slot, name, writable)); return streams.length; },
        access: (token, operation) => { if (!Number.isInteger(token) || token < 1 || token > streams.length) throw new RangeError('Session Subscriber의 반환stream 범위'); storage.accessSection(streams[token - 1], operation); },
    });
    loadFortSubscriber(slot | 0, owner.handle, subscriber(owner), hooks);
}

// 신규자료의 고정ID와 handle을 쓰며 등록뒤 현재manager/Create반환stream을 사용한다.
export function saveSessionFortSubscriber(owner, slot, capturedId, capturedHandle) {
    const storage = owner.templateStorage; let stream = null;
    if (owner.headers !== storage.headers()) throw new Error('Session Subscriber의 같은Template 헤더 계약');
    saveFortSubscriber(slot, capturedId, capturedHandle, {
        manager: (selected) => manager(owner, selected), assertion: (line) => { throw new Error('Session 신규 Subscriber 원문진단:' + line); },
        registerSubscriber: () => finishFortSubscriberRegistration(subscriber(owner), makeSessionSubscriberRegistration(owner)),
        create: (current, section) => { stream = storage.createManagerSection(current, section); return 1; },
        write: (token, bytes) => { if (token !== 1 || !stream) throw new Error('Session 신규 Subscriber 고정stream 누락'); storage.writeSection(stream, bytes); },
    });
}
