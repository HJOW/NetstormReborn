// PlayerInfo 버튼의 원문 출력을 같은 Client 픽셀 표면·배경·TYPE 자산에 연결한다.
import {GumpBackgroundAssets, GumpBackgroundPixelTarget} from '../../../webpj/www/render/gump-background-draw.js';
import {drawNativePlayerButton} from './native-player-button-draw.js';

// 실제 Gump/표면과 현재 장기 저장소를 빌린다. 독립 출력 버퍼를 만들지 않는다.
export class ClientPlayerButtonOutput {
    // 같은 소유자·배경·화면과 현재 실제 TYPE/프레임 및 전역 조회다.
    #root; #background; #assets; #storage; #screen; #read;
    // 생성은 자산 어댑터만 준비하며 Gump나 표면을 변경하지 않는다.
    constructor(root, background, game, storage, screen, read) {
        if (!root || !background || !game || !storage || !screen || typeof read !== 'function') throw new TypeError('PlayerInfo 버튼의 실제 출력 장치 필요');
        this.#root = root; this.#background = background; this.#assets = new GumpBackgroundAssets(game);
        this.#storage = storage; this.#screen = screen; this.#read = read;
    }
    // 현재 노드·클립·표면에 배경과 단색을 출력하고 실제 SHP가 적재된 경우에만 표식을 그린다.
    draw(token, target, clip) {
        const root = this.#root, storage = this.#storage, assets = this.#assets;
        const pixels = new GumpBackgroundPixelTarget(target, assets, this.#screen.shadeMaps(), new Uint8Array(256));
        const picture = pixels.hooks(clip);
        drawNativePlayerButton(token, {
            bounds: current => root.collection().bounds(current), node: current => root.node(current), read: this.#read,
            background: (rect, flags, type, frame) => this.#background.paint(target, clip, rect, flags, type, frame),
            fill: (rect, color) => target.fill(rect, color, false),
            type: type => { if (!storage.types[type]) throw new RangeError('PlayerInfo 버튼의 실제 TYPE 범위'); return type; },
            firstL: type => storage.frames[type].run('L').first,
            shape: (type, frame, point) => { if (storage.shapes[type].loaded) picture.shape({type, frame, position: point, mapped: false}); },
        });
    }
}
