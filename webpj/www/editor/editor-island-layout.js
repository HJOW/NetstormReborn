// 섬 추가 창의 자식 배치와 드래그 미리보기를 같은 실제 Gump 저장소에서 처리한다.
// 사용: new EditorIslandLayout(hooks).attach(token,x,y,parent,mode) / .motion(token,x,y).

// 실제 도달한 가상 효과만 요구하며 없는 장치를 정상 결과로 바꾸지 않는다.
function need(effect) { if (typeof effect !== 'function') throw new Error('섬 추가 창의 실제 배치 장치 미연결'); return effect; }

// 원문 CRT의 signed64 절삭 뒤 하위 DWORD를 보존한다. 비유한/범위 밖은0이다.
function islandFtol(value) {
    if (!Number.isFinite(value) || value < -(2 ** 63) || value >= 2 ** 63) return 0;
    return Number(BigInt.asIntN(32, BigInt(Math.trunc(value))));
}

// SHL/ADD의32비트 감김을 먼저 수행한 뒤 원문의 float 저장으로 변환한다.
function gridPosition(chunk, origin) { return Math.fround(((chunk << 4) + origin) | 0); }

// 같은 창의 현재 Image·일곱 자식·드래그 상태를 빌리는 비소유 필드 묶음이다.
export class EditorIslandLayoutFields {
    image = null; // 부모가 소유하는 현재 지도 Image이며 이 묶음은 반납하지 않는다.
    background = 0; map = 0; done = 0; hidden = 0; title = 0; list = 0; tell = 0; // 원본+d8..f0의 실제 자식 토큰이다.
    interaction = null; // 같은 창의 drag 토큰과 record6BYTE를 빌린다.
}

// 원문0047d280 배치와0047d5f0 이동을 현재 노드/Session의 가상 효과에 연결한다.
export class EditorIslandLayout {
    #hooks; // 창보다 짧은 처리기 수명 동안 빌리는 현재 효과다.
    // 필수 장치를 미리 고정하거나 호출하지 않고 도달 지점에서 조회한다.
    constructor(hooks) { this.#hooks = hooks; }
    // 가상 효과 뒤 창의 현재 필드를 다시 조회한다.
    #fields(token) { return need(this.#hooks.fields)(token); }
    // 기본 크기·배율·깊이는 실제 공통 노드에 쓴다.
    #node(token) { const node = token ? need(this.#hooks.node)(token) : null; if (!node) throw new RangeError('섬 추가 창의 실제 Gump 없음'); return node; }
    // Image 주소·색상은 같은 MetaImage 파생 노드에 쓴다.
    #image(token) { const node = token ? need(this.#hooks.image)(token) : null; if (!node) throw new RangeError('섬 추가 창의 실제 MetaImage 없음'); return node; }
    // 기본 float 저장 전의 배정도 값을 배율 곱셈까지 유지한다.
    #width(token, value) { const node = this.#node(token); node.baseWidth = Math.fround(value); node.width = Math.fround(value * node.scale); }
    // 높이도 기본값과 배율값을 각각 원문의 float 저장 시점에 좁힌다.
    #height(token, value) { const node = this.#node(token); node.baseHeight = Math.fround(value); node.height = Math.fround(value * node.scale); }

    // 현재 지도 측정→기본 부착→일곱 자식 Push→현재 기하/가상 부착 순서를 유지한다.
    attach(token, x, y, parent, mode) {
        const fields = this.#fields(token); // 최초 Image 주소만 원문 지역값으로 빌린다.
        if (!fields.image) throw new Error('섬 추가 창의 현재 지도 Image 없음');
        this.#image(fields.map).image = fields.image;
        need(this.#hooks.resizeImage)(this.#fields(token).map);
        this.#width(this.#fields(token).background, this.#node(this.#fields(token).map).baseWidth + 32);
        this.#height(this.#fields(token).background, this.#node(this.#fields(token).map).baseHeight + 32);
        need(this.#hooks.baseAttach)(token, Math.fround(x), Math.fround(y), parent, mode);
        need(this.#hooks.push)(this.#fields(token).title); need(this.#hooks.push)(this.#fields(token).background); need(this.#hooks.push)(this.#fields(token).map);
        need(this.#hooks.push)(this.#fields(token).hidden); need(this.#hooks.push)(this.#fields(token).list); need(this.#hooks.push)(this.#fields(token).done); need(this.#hooks.push)(this.#fields(token).tell);
        this.#width(this.#fields(token).hidden, this.#node(token).baseWidth - (this.#node(this.#fields(token).background).baseWidth + 40));
        this.#height(this.#fields(token).hidden, this.#node(token).baseHeight - (this.#node(this.#fields(token).done).baseHeight + this.#node(this.#fields(token).title).baseHeight + 48));
        this.#width(this.#fields(token).tell, this.#node(token).baseWidth - (this.#node(this.#fields(token).background).baseWidth + 40));
        this.#height(this.#fields(token).tell, this.#node(token).baseHeight - (this.#node(this.#fields(token).done).baseHeight + this.#node(this.#fields(token).title).baseHeight + 48));
        this.#width(this.#fields(token).list, this.#node(this.#fields(token).background).baseWidth);
        this.#height(this.#fields(token).list, this.#node(token).baseHeight - (this.#node(this.#fields(token).done).baseHeight + this.#node(this.#fields(token).background).baseHeight + this.#node(this.#fields(token).title).baseHeight + 48));
        need(this.#hooks.attach)(this.#fields(token).background, 16, Math.fround(this.#node(this.#fields(token).title).baseHeight + 24), token, 0);
        need(this.#hooks.attach)(this.#fields(token).map, 0, 0, this.#fields(token).background, 2);
        need(this.#hooks.attach)(this.#fields(token).title, 0, 16, token, 2);
        need(this.#hooks.attach)(this.#fields(token).hidden, Math.fround(this.#node(this.#fields(token).background).baseWidth + 24), Math.fround(this.#node(this.#fields(token).title).baseHeight + 24), token, 0);
        need(this.#hooks.attach)(this.#fields(token).tell, Math.fround(this.#node(this.#fields(token).background).baseWidth + 24), Math.fround(this.#node(this.#fields(token).title).baseHeight + 24), token, 0);
        need(this.#hooks.attach)(this.#fields(token).list, 16, Math.fround(this.#node(this.#fields(token).background).baseHeight + this.#node(this.#fields(token).title).baseHeight + 32), token, 0);
        need(this.#hooks.attach)(this.#fields(token).done, 0, Math.fround((this.#node(token).baseHeight - 16) - this.#node(this.#fields(token).done).baseHeight), token, 2);
    }

    // 미리보기는 bounds 원점을 ftol 전에 빼며 클릭 배치의 두 단계 절삭과 구별한다.
    motion(token, x, y) {
        const state = this.#fields(token).interaction; // 같은 창이 소유하는 실제 드래그 상태다.
        if (!state) throw new Error('섬 추가 창의 실제 드래그 상태 없음');
        if (!state.drag) need(this.#hooks.assertion)('dragIsland != NULL');
        need(this.#hooks.push)(state.drag);
        const bounds = need(this.#hooks.bounds)(this.#fields(token).map), drag = this.#image(state.drag); // Push 뒤 현재 크기/지도 경계를 읽는다.
        const gridX = Math.trunc(islandFtol((x | 0) - drag.baseWidth * 0.5 - bounds.left) / 16), gridY = Math.trunc(islandFtol((y | 0) - drag.baseHeight * 0.5 - bounds.top) / 16); // signed 나눗셈도0 방향 절삭이다.
        drag.colorMode = 1;
        if (gridX >= 0 && gridX < 14 && gridY >= 0 && gridY < 14) {
            state.record[2] = (gridY << 4) | (gridX & 15);
            if (need(this.#hooks.canPlace)(state.record)) this.#image(state.drag).colorMode = 0;
        }
        const position = need(this.#hooks.position)(this.#fields(token).map); // 충돌 효과 뒤 현재 지도 위치를 다시 읽는다.
        need(this.#hooks.attach)(state.drag, gridPosition(gridX, position.x), gridPosition(gridY, position.y), need(this.#hooks.root)(), 0);
        this.#node(state.drag).depth = 0xffffff9c;
    }
}
