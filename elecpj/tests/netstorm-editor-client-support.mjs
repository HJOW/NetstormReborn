// 실제 Netstorm Client/Renderer/Gump/HUD의 공통 시험 장면이다. 시작 루프나 창은 열지 않는다.
import fs from 'node:fs';
import path from 'node:path';
import { Netstorm } from '../../webpj/www/netstorm.js';
import { GameAssets } from '../../webpj/www/assets/game-assets.js';
import { GamePalette } from '../../webpj/www/assets/palette.js';
import { GameData } from '../../webpj/www/assets/game-data.js';
import { buildMenuResources } from '../../webpj/www/assets/menu-assets.js';
import { SoundPlayer, createSoundState } from '../../webpj/www/audio/sound-player.js';
import { IndexedSurface } from '../../webpj/www/render/indexed-surface.js';
import { IndexedPresenter } from '../../webpj/www/render/presenter.js';
import { MainMenuScreen } from '../../webpj/www/ui/main-menu.js';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { readData, readDataMap, DATA_ROOT } from '../../webpj/tests/helpers.mjs';
import { makeNetstormEditorClient } from '../src/editor/netstorm-editor-client.js';

// 보호 원본 자료를 한 번 읽고 앱마다 별도의 실제 Client/화면 저장소를 소유한다.
const capture = realCaptureAssets(), game = new GameAssets(capture.table, capture.database, GamePalette.parse(readData('d/GIFCLOUD.COL'))), manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
const files = readDataMap(manifest.files.filter((item) => item.bundle === 'menu').map((item) => item.path));

// 시작 루프 없이 실제 앱이 제공하는 장기 Client·색표·Root/HUD를 설치한다.
export function netstormEditorClientScene(t, options = {}) {
    const app = new Netstorm(options); app._initializeClientRuntime(false);
    const hooks = Object.fromEntries(['status', 'play', 'setPosition', 'setVolume', 'setPan', 'stop', 'duplicate', 'load'].map((name) => [name, () => { throw new Error('선택되지 않은 음향 장치:' + name); }]));
    app._clientSoundPlayer = new SoundPlayer(app._clientSoundNames, createSoundState(), hooks);
    app._gameData = GameData.build({ files, language: 'english' }); app._root = { ownerDocument: { title: 'before' } }; app._resources = buildMenuResources(files);
    app._initializeClientWorldStorage(game, app._gameData.files); app._initializeClientGuide();
    app._layout = { logicalWidth: 1280, logicalHeight: 720, visible: false }; app._surface = new IndexedSurface(1280, 720); app._presenter = new IndexedPresenter(null);
    app._mainMenu = new MainMenuScreen({ resources: app._resources }); app._mainMenu.resize(1280, 720);
    app._initializeClientPalette(game); app._initializeClientPaletteCache(game); app._initializeClientGump(); app._initializeClientRendererView();
    const editor = { transport: null }, bindings = makeNetstormEditorClient(app, editor);
    t.after(() => { app._campaignWorld?.dispose(); app._campaignWorld = null; editor.transport?.closeOwnedConnections(); editor.transport?.closeListener(); editor.transport?.dispose(); app._clientGuide.dispose(); app._clientGump.dispose(); app._surfaceStorage.dispose(); });
    return { app, editor, ...bindings };
}
