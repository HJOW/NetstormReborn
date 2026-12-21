// CPP 호스트 화면 그림자 노드(메뉴 묶음·인트로 영상·배경 GIF)의 등록 순서·수명·대역 거부를 실제 Gump 등록부로 검사한다.
// (2026-12-22 WB EL-9-74: CPP 생성 순서 추적 docs/elecpj-lan-serial-origin-2891-20261222.md 의 serial/개수를 고정한다)
import test from 'node:test';
import assert from 'node:assert/strict';
import { ClientGumpRoot } from '../../webpj/www/ui/client-gump-root.js';
import { HostDisplayShadow, hostDisplayShadow } from '../src/platform/host-display-shadow.js';

// 실제 등록부와 같은 위치의 앱 대역을 만든다.
function appWithRoot() {
    return { _clientGump: new ClientGumpRoot(1024, 768, () => 0, () => {}) };
}

test('메뉴 묶음은 부모1+돌 버튼8+배경8=17개를 CPP 순서의 serial 2~18로 만들고 두 번째 호출은 새로 만들지 않는다', () => {
    const app = appWithRoot(), shadow = new HostDisplayShadow(app), state = app._clientGump.createState();
    assert.equal(state.count, 1); assert.equal(state.serial, 1); // 기본 루트만 있다(CPP serial 1).
    const parent = shadow.composeMainMenu();
    assert.equal(state.count, 18); assert.equal(state.serial, 18);
    assert.equal(app._clientGump.node(parent).serial, 2); // CPP 추적: 부모 serial 2.
    const sizes = [...state.entries].filter(Boolean).map((token) => app._clientGump.node(token)).filter((node) => node.serial >= 3).map((node) => [node.serial, node.width, node.height]);
    assert.deepEqual(sizes.slice(0, 2), [[3, 0, 0], [4, 73, 18]]); // 돌 버튼(0x0) 다음 배경(73x18).
    assert.deepEqual(sizes.at(-1), [18, 73, 18]);
    assert.equal(shadow.composeMainMenu(), parent); assert.equal(state.serial, 18); // 살아 있으면 재사용한다.
});

test('인트로 영상 노드와 배경 GIF 노드는 각각 하나이며 배경 이름이 비면 만들지 않는다', () => {
    const app = appWithRoot(), shadow = new HostDisplayShadow(app), state = app._clientGump.createState();
    assert.ok(shadow.openIntroMovie()); assert.equal(state.count, 2); assert.equal(state.serial, 2);
    assert.equal(shadow.openBackgroundGif(new Uint8Array(4)), 0); assert.equal(state.serial, 2);
    assert.ok(shadow.openBackgroundGif(Uint8Array.from([116, 0]))); assert.equal(state.serial, 3);
});

test('루트가 교체되면 그림자 노드도 함께 반납되고 다음 메뉴 묶음은 새로 만든다', () => {
    const app = appWithRoot(), shadow = new HostDisplayShadow(app), root = app._clientGump, state = root.createState();
    const first = shadow.composeMainMenu(); assert.equal(state.count, 18);
    const next = root.createBase(0, 0, 0, 1, () => 0); root.replaceRoot(next);
    assert.equal(state.count, 1); // 옛 루트와 그 자식 17개가 모두 반납되고 새 루트만 남는다.
    const second = shadow.composeMainMenu(); assert.notEqual(second, first);
    assert.equal(state.count, 18); assert.equal(root.node(second).serial, 20); // 2(루트 교체용 노드)+17.
});

test('실제 Gump 등록부가 없거나 대역이면 아무것도 만들지 않는다', () => {
    for (const app of [{}, { _clientGump: {} }]) {
        const shadow = hostDisplayShadow(app);
        assert.equal(shadow.composeMainMenu(), 0); assert.equal(shadow.openIntroMovie(), 0); assert.equal(shadow.openBackgroundGif(Uint8Array.from([1])), 0);
    }
    const app = {}; assert.equal(hostDisplayShadow(app), hostDisplayShadow(app)); // 앱마다 소유자 하나다.
});
