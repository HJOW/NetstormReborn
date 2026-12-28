// 원본 CD의 인트로 영상을 게임 화면에서 재생하는 장치다(elecpj 전용). cpppj RawMovieControls·NativeIntroState와 같은 순서로 동작한다.
// 사용: const intro = createIntroExtensions(host); 확장 묶음에 `...intro.extensions`를 넣고, 준비된 앱에 intro.ready(app), 반납할 앱에 intro.dispose(app)을 부른다.
//   - 첫 실행(options.cfg의 intro가 0이거나 없음): '클릭하여 시작' 뒤, 메인 메뉴 앞에서 한 번 재생하고 intro=1을 저장한다.
//   - 메인 메뉴의 Intro 단추: 재생할 영상 파일이 있을 때만 보이며 언제든 다시 재생한다.
//   - 마우스 왼쪽·오른쪽 단추, ESC, Space를 누르면 바로 끝난다. 영상은 원래 크기로 가운데에 놓고 바깥은 검게 둔다.
// 원본 CD에는 영어·독일어 영상만 있다. 영상이 없는 다른 언어는 cpppj·dotnetpj와 같이 영어 영상을 쓴다(2026-12-26 E3036, 사용자 결정 D14).
// (2026-12-26 E3035: 사용자 요청으로 결정 D-EL-2의 "당분간 제외"를 풀고 추가)
import subtitles from '../../../assets/intro-subtitles.json' with { type: 'json' };
import { KOREAN_FONT_FAMILY, UI_FONT_FAMILY } from '../../../webpj/www/assets/korean-font-config.js';
import { JAPANESE_FONT_FAMILY } from '../../../webpj/www/assets/japanese-asset-config.js';
import { SmackerDecoder } from './smacker-decoder.js';
import { reportGameError } from '../../../webpj/www/platform/error-reporting.js';

// 영상 파일을 내주는 앱 전용 주소 접두어다. main/app-paths.js의 MOVIE_PREFIX와 같은 곳을 가리킨다.
const MOVIE_URL = 'movie/';
// 시작을 부른 두 번 누르기가 영상을 곧바로 끝내지 않도록 누름을 무시하는 시간(밀리초)이다.
const SKIP_GRACE_MS = 300;
// 소리 장치의 시계가 이 시간(밀리초) 동안 멈춰 있으면 벽시계로 영상을 이어 간다. 장치가 없거나 빠진 PC에서도 끝까지 재생된다.
const AUDIO_STALL_MS = 1000;
// 벽시계로 셀 때 한 프레임이 더할 수 있는 최대 시간(초)이다. 창을 숨긴 동안의 시간이 한꺼번에 더해지지 않는다.
const MAX_WALL_STEP = 0.25;
// 영상 중에 게임으로 넘기지 않는 입력 사건이다. 포인터 이동은 커서 위치를 맞추려고 넘긴다.
const BLOCKED_EVENTS = Object.freeze(['pointerdown', 'pointerup', 'pointercancel', 'mousedown', 'mouseup', 'click', 'dblclick', 'auxclick', 'contextmenu', 'wheel', 'keydown', 'keyup', 'paste']);

// 설정의 introMovie 경로에서 파일 이름만 꺼낸다. 사용: movieFileName('C:\\NS\\MOVIE\\englishintro2x.smk') → 'englishintro2x.smk'
export function movieFileName(path) { return String(path ?? '').split(/[\\/]/u).pop().toLowerCase(); }

// 재생할 영상 이름을 고른다. 현재 언어의 <언어>intro2x.smk가 없으면 영어 영상이며, 쓸 영상이 없으면 null이다.
// 영어·독일어와 다른 이름의 사용자 지정 영상은 바꾸지 않는다. 사용: resolveMovie(경로, ['englishintro2x.smk']) (2026-12-26 E3036: cpppj CP1584 ResolveIntroMovie와 같은 규칙)
export function resolveMovie(path, files) {
    const name = movieFileName(path), language = /^(.+)intro2x\.smk$/u.exec(name)?.[1];
    if (files.includes(name)) return name;
    return language && language !== 'german' && files.includes('englishintro2x.smk') ? 'englishintro2x.smk' : null;
}

// 요청한 현지 영상이 없어 영어판으로 바뀐 경우에만 공통 번역을 사용한다.
export function subtitleLanguage(path, name) {
    if (name !== 'englishintro2x.smk') return null;
    return /^(korean|japanese|french|spanish)intro2x\.smk$/u.exec(movieFileName(path))?.[1] ?? null;
}

// 표시기가 화면 전체를 덮은 뒤 영상 아래 여백에만 그린다. 다음 장의 전체 출력이 자막도 지운다.
function drawSubtitles(context, layout, videoHeight, text, language) {
    const { logicalWidth: width, logicalHeight: height } = layout;
    const bottom = Math.trunc((height - videoHeight) / 2) + videoHeight;
    const margin = height - bottom, lines = text.split('\n');
    if (margin < 1) return;
    const family = language === 'korean' ? KOREAN_FONT_FAMILY : language === 'japanese' ? JAPANESE_FONT_FAMILY : UI_FONT_FAMILY;
    const spacing = Math.min(30, margin / (lines.length + 1));
    context.save();
    try {
        context.setTransform(layout.canvasWidth / width, 0, 0, layout.canvasHeight / height, 0, 0);
        context.font = Math.min(22, Math.floor(spacing * 0.85)) + 'px ' + family;
        context.textAlign = 'center';
        context.textBaseline = 'middle';
        context.fillStyle = '#fff';
        // 두 줄의 중심을 검은 여백의 가운데에 맞추고 작은 화면에서도 좌우에 여유를 둔다.
        for (const [index, line] of lines.entries()) {
            const y = bottom + margin / 2 + (index - (lines.length - 1) / 2) * spacing;
            context.fillText(line, width / 2, y, width - 32);
        }
    } finally { context.restore(); }
}

// 팔레트에서 가장 어두운 색 번호를 고른다. 영상 바깥을 검게 칠할 때 쓴다.
export function darkestColor(palette) {
    let best = 0, lowest = Infinity;
    // 256색의 밝기 합을 견준다. 완전한 검정이 나오면 바로 멈춘다.
    for (let index = 0; index < 256 && lowest > 0; index += 1) { const sum = palette[index * 3] + palette[index * 3 + 1] + palette[index * 3 + 2]; if (sum < lowest) { lowest = sum; best = index; } }
    return best;
}

// 16비트 PCM 바이트를 Web Audio 버퍼로 옮긴다. 표본과 속도는 그대로다. 소리 트랙이 없거나 8비트면 null이다(원본 두 영상은 16비트 스테레오다).
export function createMovieAudio(context, decoder) {
    const track = decoder.info.audio.findIndex(item => item.exists), format = decoder.info.audio[track];
    if (!format || format.bits !== 16) return null;
    const pcm = decoder.decodeAudio(track), frames = Math.floor(pcm.length / 2 / format.channels);
    if (!frames) return null;
    const samples = new Int16Array(pcm.buffer, pcm.byteOffset, frames * format.channels), buffer = context.createBuffer(format.channels, frames, format.rate);
    // 채널마다 번갈아 놓인 표본을 떼어 -1~1 범위로 옮긴다.
    for (let channel = 0; channel < format.channels; channel += 1) {
        const data = buffer.getChannelData(channel);
        // 한 채널의 표본을 차례로 옮긴다.
        for (let index = 0; index < frames; index += 1) data[index] = samples[index * format.channels + channel] / 32768;
    }
    return buffer;
}

// 앱 하나의 영상 재생 수명이다. 파일 읽기부터 끝난 뒤 화면·소리·커서 복구까지 맡는다.
export class IntroMoviePlayer {
    // 소유 앱, 바꿔 끼울 수 있는 장치, 현재 재생, 끝낸 입력의 뗌을 막는 표시, 창에 건 입력 듣기의 반납 장치다.
    #app; #load; #now; #session = null; #swallow = false; #listening = null;
    // load(이름)은 영상 바이트를, now()는 벽시계 밀리초를 돌려준다. 시험이 바꿔 끼운다.
    constructor(app, { load, now = () => performance.now() } = {}) { this.#app = app; this.#load = load ?? (name => this.#fetch(name)); this.#now = now; }
    // 영상이 화면을 맡고 있는지다. State 40이 이 값을 본다.
    active() { return this.#session !== null; }
    // 진단용으로 현재 단계와 화면에 나온 프레임을 돌려준다. 재생 중이 아니면 null이다.
    status() { const s = this.#session; return s && { name: s.name, phase: s.decoder ? 'playing' : 'loading', frame: s.shown, frameCount: s.decoder?.info.frameCount ?? 0, position: s.position, clock: s.source && !s.audioDead ? 'audio' : 'wall' }; }

    // 재생을 시작한다. completed는 끝난 뒤(건너뛰기·자연 종료·읽기 실패 모두) 한 번 불린다. 이미 재생 중이면 false다.
    // language에는 영어 대체 영상의 번역 언어만 넘긴다. 매번 새 세션에 저장해 재생 사이에 섞이지 않게 한다.
    open(name, completed = () => {}, language = null) {
        if (this.#session) return false;
        const app = this.#app, session = { name, completed, language, decoder: null, source: null, context: null, startAt: 0, position: 0, lastWall: 0, stalledAt: 0, audioDead: false, shown: -1, surface: null, lookup: null, openedAt: this.#now() };
        this.#session = session; this.#swallow = false; this.#listen();
        app._audio?.pushMute?.(); app._gameClock?.pushGamePause?.(); this.#cursor(false); app._displayDirty = true;
        console.info('인트로 영상 시작', name);
        // 읽기가 끝나기 전에 건너뛰었으면 결과를 버린다. 실패하면 기록하고 메뉴로 넘어간다.
        Promise.resolve().then(() => this.#load(name)).then(bytes => { if (this.#session === session) this.#begin(session, bytes); })
            .catch(error => { if (this.#session !== session) return; reportGameError('intro-movie', error, { name }, '인트로 영상을 재생하지 못했습니다.'); this.finish(); });
        return true;
    }

    // 앱 전용 주소에서 영상 파일을 읽는다.
    async #fetch(name) {
        const response = await fetch(new URL(MOVIE_URL + encodeURIComponent(name), document.baseURI));
        if (!response.ok) throw new Error('인트로 영상 응답 오류: ' + response.status);
        return new Uint8Array(await response.arrayBuffer());
    }

    // 해독기와 소리를 준비하고 시계를 시작한다.
    #begin(session, bytes) {
        const decoder = new SmackerDecoder(bytes), context = this.#app.options?.audio === false ? null : this.#app._audioContext;
        let source = null;
        // 소리를 준비하지 못해도 영상은 벽시계로 재생한다.
        try {
            const buffer = context && context.state !== 'closed' ? createMovieAudio(context, decoder) : null;
            if (buffer) { source = context.createBufferSource(); source.buffer = buffer; source.connect(context.destination); session.startAt = context.currentTime + 0.05; source.start(session.startAt); void context.resume?.()?.catch?.(() => {}); }
        } catch (error) { reportGameError('intro-movie-audio', error, { name: session.name }, '인트로 영상의 소리를 재생하지 못했습니다.'); source = null; }
        session.decoder = decoder; session.source = source; session.context = context; session.lastWall = session.stalledAt = this.#now();
    }

    // 지금까지 재생한 시간(초)을 갱신한다. 소리가 나는 동안은 소리 위치를, 아니면 벽시계를 따른다.
    #advance(session) {
        const wall = this.#now(), step = Math.min(MAX_WALL_STEP, Math.max(0, (wall - session.lastWall) / 1000)); session.lastWall = wall;
        if (session.source && !session.audioDead) {
            const heard = session.context.currentTime - session.startAt - (session.context.outputLatency || 0);
            if (heard > session.position) { session.position = heard; session.stalledAt = wall; return; }
            if (wall - session.stalledAt < AUDIO_STALL_MS) return;
            session.audioDead = true; // 소리 시계가 멈췄다. 지금 위치부터 벽시계로 잇는다.
        }
        session.position += step;
    }

    // 주 루프의 한 프레임이다. 재생 중이면 true이며 게임의 상태·입력·난수는 진행하지 않는다.
    frame() {
        const session = this.#session;
        if (!session) return false;
        if (!session.decoder) return true;
        this.#advance(session);
        const { decoder } = session, { frameCount, frameSeconds } = decoder.info, target = Math.floor(session.position / frameSeconds);
        // 원본은 마지막 프레임 번호에 닿으면 그 장을 보이지 않고 끝낸다.
        if (target >= frameCount - 1) { this.finish(); return true; }
        try {
            // 보일 프레임까지 차례로 푼다. 앞 그림에 덧그리는 형식이라 건너뛸 수 없다.
            while (decoder.frame < target && decoder.next());
        } catch (error) { reportGameError('intro-movie', error, { name: session.name, frame: decoder.frame }, '인트로 영상을 끝까지 재생하지 못했습니다.'); this.finish(); }
        return true;
    }

    // 현재 영상 한 장을 게임 표시기로 그린다. 재생 중이면 true다. 새 장이 없고 화면도 그대로면 다시 그리지 않는다.
    render(context, layout) {
        const session = this.#session, app = this.#app, presenter = app._presenter;
        if (!session) return false;
        if (!presenter) return true;
        const { logicalWidth: width, logicalHeight: height } = layout, decoder = session.decoder, frame = decoder?.frame ?? -1;
        const resized = !session.surface || session.surface.width !== width || session.surface.height !== height;
        if (!resized && !app._displayDirty && frame === session.shown) return true;
        if (!session.lookup) session.lookup = { value: presenter.lookup }; // 끝난 뒤 되돌릴 게임 색표다.
        // 게임 화면 버퍼와 섞이지 않는 전용 표면이다. 크기가 바뀌면 새로 만든다.
        if (resized) session.surface = { width, height, pixels: new Uint8Array(width * height) };
        const { pixels } = session.surface, palette = frame >= 0 ? decoder.palette : new Uint8Array(768);
        pixels.fill(darkestColor(palette));
        if (frame >= 0) {
            const info = decoder.info, left = Math.trunc((width - info.width) / 2), top = Math.trunc((height - info.height) / 2), copy = Math.min(info.width, width - Math.max(0, left));
            // 원래 크기의 줄을 화면 가운데에 옮긴다. 화면보다 큰 부분은 잘라 낸다.
            for (let row = 0; row < info.height; row += 1) {
                const y = top + row;
                if (y < 0 || y >= height) continue;
                const skip = Math.max(0, -left), from = row * info.width + skip; pixels.set(decoder.pixels.subarray(from, from + Math.min(copy, info.width - skip, width)), y * width + Math.max(0, left));
            }
        }
        presenter.setPalette(palette); presenter.present(context, session.surface, layout, true);
        // 소리 시계로 디코더가 건너뛴 장이 있어도 실제 화면 번호로 구간을 찾는다.
        if (session.language && frame >= 0) {
            const cue = subtitles.find(item => item.startFrame <= frame && frame < item.endFrame);
            if (cue) drawSubtitles(context, layout, decoder.info.height, cue[session.language], session.language);
        }
        session.shown = frame; app._displayDirty = false; return true;
    }

    // 재생을 끝내고 화면·소리·시계·커서를 되돌린 뒤 completed를 부른다. 재생 중이 아니면 아무 일도 없다.
    finish() {
        const session = this.#session, app = this.#app;
        if (!session) return false;
        this.#session = null; this.#release(session);
        if (session.lookup && app._presenter) { app._presenter.lookup = session.lookup.value; app._presenter.stale = true; }
        app._displayDirty = true; if (app._mainMenu) app._mainMenu.dirty = true;
        app._clientRenderer?.invalidateAll?.(); app._clock?.reset?.(); if (app._mainMenuActivity) app._mainMenuActivity.armed = false; // 영상 시간은 45초 무입력 데모 기한에 넣지 않는다.
        this.#cursor(true); console.info('인트로 영상 종료', session.name, session.shown);
        session.completed(); return true;
    }
    // 소리와 게임 시계의 대여만 푼다. 마지막 화면 정리와 앱 반납이 함께 쓴다.
    #release(session) {
        try { session.source?.stop(); } catch { /* 이미 끝난 소리는 멈출 것이 없다. */ }
        session.source?.disconnect(); this.#app._gameClock?.popGamePause?.(); this.#app._audio?.popMute?.();
    }
    // 앱 반납 때 완료 알림 없이 재생을 버리고 입력 듣기를 뗀다.
    dispose() { const session = this.#session; this.#session = null; if (session) { this.#release(session); this.#cursor(true); } this.#listening?.abort(); this.#listening = null; }

    // 게임 커서를 숨기거나 되돌린다.
    #cursor(visible) { const app = this.#app; app.platform.extensions.invoke('presentation.cursorVisible', () => {}, visible); app._cursorKey = null; app._applyCursor?.(); }

    // 창의 가장 앞에서 입력을 듣는다. 한 번 걸면 앱 반납까지 둔다.
    #listen() {
        const view = this.#app._view?.();
        if (this.#listening || typeof view?.addEventListener !== 'function') return;
        this.#listening = new view.AbortController();
        // 사건마다 같은 관문을 건다.
        for (const type of BLOCKED_EVENTS) view.addEventListener(type, event => this.#input(event), { capture: true, passive: false, signal: this.#listening.signal });
    }
    // 재생 중 입력을 모두 막고 끝내는 입력이면 끝낸다. 끝낸 입력의 뗌과 딸린 click도 게임에 넘기지 않는다.
    #input(event) {
        const press = event.type === 'pointerdown' || (event.type === 'keydown' && !event.repeat);
        if (!this.#session) {
            if (!this.#swallow) return;
            if (press) { this.#swallow = false; return; } // 새 누름부터는 게임의 입력이다.
            if (event.type === 'click' || event.type === 'keyup') this.#swallow = false;
            event.preventDefault(); event.stopImmediatePropagation(); return;
        }
        if (event.type === 'keydown' && event.altKey && ['Enter', 'NumpadEnter'].includes(event.code)) return; // 전체화면 전환은 게임이 처리한다.
        event.preventDefault(); event.stopImmediatePropagation();
        const ends = event.type === 'pointerdown' ? event.button === 0 || event.button === 2 : press && !event.altKey && !event.ctrlKey && !event.metaKey && ['Escape', 'Space'].includes(event.code);
        if (ends && this.#now() - this.#session.openedAt >= SKIP_GRACE_MS) { this.#swallow = true; this.finish(); }
    }
}

// 확장 묶음을 만든다. 호스트에 영상 장치(host.intro)가 없으면 확장도 없어 기존처럼 인트로 없이 동작한다.
export function createIntroExtensions(host, playerOptions = {}) {
    if (typeof host?.intro?.read !== 'function') return { extensions: {}, ready() {}, dispose() {}, available: () => false };
    const players = new WeakMap(); // 앱마다 하나인 재생 장치다.
    let state = null; // 처음 읽은 { seen, autoPlay, files }이다. seen은 재생을 시작하면 갱신한다.
    // 저장값과 파일 목록을 한 번 읽는다. 읽지 못하면 기록하고 인트로 없이 시작한다.
    const read = () => {
        if (!state) { try { state = { ...host.intro.read() }; } catch (error) { reportGameError('intro-movie', error, {}, '인트로 영상 정보를 읽지 못했습니다.'); state = { seen: true, autoPlay: false, files: [] }; } }
        return state;
    };
    // 앱의 재생 장치를 처음 쓸 때 만든다.
    const player = app => { let current = players.get(app); if (!current) { current = new IntroMoviePlayer(app, playerOptions); players.set(app, current); } return current; };
    // 실제 영상 파일 이름과 자막 언어를 함께 고르고 재생할 파일이 없으면 null을 돌려준다. 경로를 주지 않으면 현재 언어의 설정을 쓴다. 영상이 없는 언어는 영어 영상이다.
    const movie = (app, path = app._gameData?.pathSpec('introMovie')) => {
        const name = resolveMovie(path, read().files);
        return name ? { name, language: subtitleLanguage(path, name) } : null;
    };
    // 원본처럼 영상을 열기 전에 봤음을 표시하고 options.cfg의 intro에 저장한다. 저장 실패는 재생을 막지 않는다.
    const mark = app => { app._gameData?.set('intro', 1); if (read().seen) return; state.seen = true; try { host.intro.markSeen(); } catch (error) { reportGameError('intro-movie', error, {}, '인트로 표시를 저장하지 못했습니다.'); } };
    const extensions = {
        // '클릭하여 시작' 직후다. 재생을 맡았으면 true이며 끝난 뒤 메인 메뉴를 연다. 재생 중에 다시 불리면 끝내기로 본다.
        'intro.start': app => {
            if (players.get(app)?.active()) { players.get(app).finish(); return true; }
            if (read().seen || !read().autoPlay || app.options?.fixedFrameMs > 0) return false;
            const clip = movie(app); mark(app);
            return clip ? player(app).open(clip.name, () => app._enterMainMenu(), clip.language) : false;
        },
        // 메인 메뉴 Intro 단추의 표시 여부와 실행이다.
        'intro.available': app => movie(app) !== null,
        'intro.play': app => {
            const clip = movie(app);
            if (!clip) return false;
            mark(app);
            return player(app).open(clip.name, undefined, clip.language);
        },
        // Native State 39·40(편집에서 메뉴로 돌아오는 길)이 쓰는 같은 재생 장치다. 파일이 없으면 열지 않고 false다.
        'intro.open': (app, path) => {
            const clip = movie(app, path);
            return clip ? player(app).open(clip.name, undefined, clip.language) : false;
        },
        'intro.active': app => players.get(app)?.active() ?? false,
        'intro.mark': app => { mark(app); return true; },
        // 재생 중에는 주 루프와 그리기를 영상이 맡는다.
        'intro.frame': app => players.get(app)?.frame() ?? false,
        'intro.render': (app, context, layout) => players.get(app)?.render(context, layout) ?? false,
        'intro.status': app => players.get(app)?.status() ?? null,
    };
    // 게임 자료가 준비되면 저장된 intro 값을 넣는다. 자동 재생을 끈 실행은 본 것으로 두어 편집 복귀에서도 재생하지 않는다.
    const ready = app => { const { seen, autoPlay } = read(); app._gameData?.set('intro', seen || !autoPlay ? 1 : 0); };
    return { extensions, ready, dispose: app => { players.get(app)?.dispose(); players.delete(app); }, available: app => movie(app) !== null };
}
