// 공통 번역에 필요한 현행 영어 UI를 코드의 실제 공개 결과와 정적 상수에서 수집한다.
import fs from 'node:fs';
import vm from 'node:vm';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { parse } from 'acorn';
import * as product from '../www/assets/product.js';
import { modPanelTexts } from '../www/ui/mod-panel.js';
import { settingsTransferTexts } from '../www/ui/settings-transfer-panel.js';

// 작업 경로는 실행 폴더에 의존하지 않는다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
// 선택한 정적 상수 표현만 평가하며 제품 모듈/게임은 실행하지 않는다.
function constant(relative, name) {
    const source = fs.readFileSync(path.join(root, relative), 'utf8');
    const tree = parse(source, { ecmaVersion: 'latest', sourceType: 'module' });
    const declaration = tree.body.flatMap((item) => item.type === 'VariableDeclaration' ? item.declarations : []).find((item) => item.id.name === name);
    if (!declaration) throw new Error(`영어 UI 상수 없음: ${relative}:${name}`);
    return vm.runInNewContext('(' + source.slice(declaration.init.start, declaration.init.end) + ')', { Object, EUROPEAN_UI: {} });
}
// 원래 CP 추가 Config의 영어 본문은 게임 명령과 함께 보존한다.
const native = fs.readFileSync(path.join(root, 'cpppj/src/client/ProductPresentation.cpp'), 'utf8').match(/kPatchCredits=R"\(([\s\S]*?)\)";/u)[1].replaceAll('\r', '');
// 번역기는 보호 토큰을 구분해 아래 표시 문구에만 적용한다.
const data = {
    productNative: native,
    productWeb: product.productCreditsText('english'),
    creditsLabel: product.productCreditsLabel('english'),
    aboutPatch: 'NetStorm 11.01 Patch by HJOW.<br>',
    skirmish: constant('webpj/www/core/skirmish-setup.js', 'ENGLISH'),
    boot: constant('webpj/www/netstorm.js', 'TEXTS').english,
    mods: modPanelTexts('english'),
    transfer: settingsTransferTexts('english'),
};
fs.writeFileSync(path.join(root, 'assets/lang/european-ui-source.json'), JSON.stringify(data, null, 2) + '\n');
