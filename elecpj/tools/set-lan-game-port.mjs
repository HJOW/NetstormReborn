// 한 PC에서 elecpj 두 실행본의 LAN 전투를 확인할 때, 시험용 사용자 폴더의 게임 포트를 바꾼다.
// 사용: node elecpj/tools/set-lan-game-port.mjs <NETSTORM_USER_DATA 폴더> <포트>
// 게임을 모두 종료한 뒤 실행한다. 두 실행본이 기본 게임 포트 6799를 함께 열 수 없어 2026-12-22(EL-9-40)에 추가했다.
import fs from 'node:fs';
import path from 'node:path';
import { Config, ConfigRegistry, CONFIG_SIGNATURE } from '../../webpj/www/assets/config.js';
import { decodeOriginalText } from '../../webpj/www/assets/text-encoding.js';
import { encodeOptionsText } from '../src/host/options-codec.js';

// 명령줄의 사용자 폴더와 새 게임 포트다. 잘못된 값이면 아무것도 쓰지 않는다. (2026-12-22)
const [folder, portText] = process.argv.slice(2), port = Number(portText);
if (!folder || !Number.isInteger(port) || port < 1024 || port > 65535) {
    console.error('사용법: node elecpj/tools/set-lan-game-port.mjs <사용자 자료 폴더> <포트 1024~65535>');
    process.exit(1);
}

// 기존 options.cfg의 다른 설정은 그대로 두고 gameServerPort만 바꾼다. 파일이 없으면 새로 만든다. (2026-12-22)
const file = path.join(path.resolve(folder), 'Saves', 'options.cfg'), config = new Config(new ConfigRegistry());
if (fs.existsSync(file)) config.loadBytes(new Uint8Array(fs.readFileSync(file)), decodeOriginalText);
else config.assign(CONFIG_SIGNATURE + '\r\n');
config.set('gameServerPort', String(port));
fs.mkdirSync(path.dirname(file), { recursive: true });
fs.writeFileSync(file, encodeOptionsText(config.text));
config.dispose();
console.log(`${file}: gameServerPort=${port}`);
