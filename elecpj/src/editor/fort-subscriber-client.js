// Session 없는 등록 메시지도 같은 실제 Client/Template/CRT/Config/보호 파일 저장소로 전달한다.
import { configParseLong } from '../../../webpj/www/assets/config.js';
import { applyScriptConfig } from '../../../webpj/www/ui/script-command.js';
import { RawPlayerTemplateState, PLAYER_TEMPLATE_STATE_ASSERTION } from '../../../webpj/www/core/raw-player-template-state.js';
import { changeFortSubscriber, finishFortSubscriberRegistration, saveFortSubscriber } from './raw-fort-subscriber.js';
import { generateSubscriberId, bindSubscriberIdCrtRandom } from './raw-subscriber-id-generate.js';
import { saveTemplateFile } from './template-file-save.js';

// 선택한 실제 장치만 필요할 때 요구한다. 저장 억제 분기는 파일/시각 장치가 없어도 진행한다.
function need(owner, name, ...args) { if (typeof owner?.[name] !== 'function') throw new Error('등록 Fort 저장 실제 장치 미연결: ' + name); return owner[name](...args); }
// 실제 같은20BYTE 헤더를 매 원문 조회 위치에서 읽는다.
function header(storage, slot) { const bytes = storage.headers(); if (!Number.isInteger(slot) || slot < 0 || slot >= 9 || bytes.length !== 180) throw new RangeError('등록 Fort Template 헤더 범위'); return new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(slot * 20, true); }
// Notify가 선택한 원본 표현식/파일/줄만 실제 Client 진단 장치로 보낸다.
function changedAssertion(client, kind) {
    const diagnostic = { [PLAYER_TEMPLATE_STATE_ASSERTION.dotFileName]: ['tm->fileName[0] != \'.\'', 0x1c1], [PLAYER_TEMPLATE_STATE_ASSERTION.mineTransientFlag]: ['0', 0x1c3], [PLAYER_TEMPLATE_STATE_ASSERTION.inMissionSave]: ['!inMission', 0x1c6], [PLAYER_TEMPLATE_STATE_ASSERTION.missingNotifyTemplate]: ['tm', 0x1c7] }[kind];
    if (!diagnostic) throw new Error('등록 Fort Notify 밖의 State getter 진단'); need(client.surface, 'assertDisplay', diagnostic[0], '\\Ns\\O\\Template.cpp', diagnostic[1]);
}

// 같은 Config.Get 복귀 뒤 현재 subscriber를 비교하는 ReadInt와 기존 스크립트 Config 대입을 재사용한다.
export function makeSubscriberClientServices(client) {
    return {
        readRegistered: (key, target) => { const text = client.configuration.get(key); if (text === null || text === undefined) return false; const parsed = configParseLong(text); if (parsed === (target.subscriber | 0)) return false; target.subscriber = parsed >>> 0; return true; },
        configure: (expression) => applyScriptConfig(expression, (key, value) => client.configuration.set(key, value)),
        generate: () => {
            const random = client.random, globals = { get initialized() { return random.subscriberIdInitialized; }, set initialized(value) { random.subscriberIdInitialized = value >>> 0; } };
            return generateSubscriberId(globals, bindSubscriberIdCrtRandom(random.crt, { time32: () => need(client, 'unixSeconds') | 0, clock: () => need(client, 'clock') >>> 0, expired: (level, text) => need(client, 'diagnosticLog', level, text) }));
        },
    };
}

// client의 gameplay/subscribers/random/surface/configuration은 실제 장기 owner다. files()는 권한/쓰기 직전에만 선택한다.
export function synchronizeClientRegisteredSubscriber(client, storage, id, hiddenPlayers, files) {
    const gameplay = client.gameplay, subscribers = client.subscribers;
    changeFortSubscriber(id, null, subscribers.mySubscriber(), {
        owner: () => gameplay.player.templateOwner, manager: (slot) => header(storage, slot), fortMode: () => client.surface.ownerMode.fort ? 1 : 0, handle: () => subscribers.handle(),
        subscriber: (slot, capturedId, handle) => {
            let stream = null; // Create가 선택한 같은 노드의 수명을 ID/이름 쓰기 끝까지 유지한다.
            saveFortSubscriber(slot, capturedId, handle, {
                manager: (selected) => header(storage, selected), assertion: (line) => need(client.surface, 'assertDisplay', 'tm', '\\Ns\\O\\Template.cpp', line),
                registerSubscriber: () => { const box = subscribers.mySubscriber(), globals = { get subscriber() { return box.value; }, set subscriber(value) { box.value = value; } }; finishFortSubscriberRegistration(globals, makeSubscriberClientServices(client)); },
                create: (manager, section) => { stream = storage.createManagerSection(manager, section); return 1; },
                write: (token, bytes) => { if (token !== 1 || !stream) throw new Error('등록 Fort 고정 Subscriber stream 누락'); storage.writeSection(stream, bytes); },
            });
        },
        notify: (slot) => {
            const state = new RawPlayerTemplateState(storage.headers(), (selected) => storage.state(selected), (selected) => storage.name(selected), { get value() { return Boolean(client.surface.links.mission); } }, (kind) => changedAssertion(client, kind));
            state.bindFileSave((selected) => {
                const current = { get readOnlyForts() { return need(client, 'readOnlyForts') >>> 0; }, get localOwner() { return gameplay.player.battleOwner; }, hiddenPlayers };
                const image = { typeCount: () => client.surface.types.length >>> 0, assertion: () => { throw new Error('등록 Fort 실제 이미지 진단'); } };
                saveTemplateFile(storage, selected, current, image, { permissions: (name, mode) => need(need({ files }, 'files'), 'permissions', name, mode), write: (name, bytes) => need(need({ files }, 'files'), 'write', name, bytes) });
            });
            state.changed(slot);
        },
    });
}
