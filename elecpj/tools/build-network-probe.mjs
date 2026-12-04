// 실제 창 검사 전용 브라우저 번들을 만든다. 제품 모듈/임의 코드를 수정하거나 renderer에 Node API를 노출하지 않는다.
import fs from 'node:fs';
import path from 'node:path';
import {createRequire} from 'node:module';
import {fileURLToPath} from 'node:url';
// 같은 저장소에 고정된 webpack을 사용하며 실행 중 의존성을 내려받지 않는다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),webpack=createRequire(path.join(root,'../webpj/package.json'))('webpack');
// 새 결과 디렉터리에 같은 소스의 단일 브라우저 ES 모듈을 생성하고 import 가능한 data URL만 반환한다.
export async function buildNetworkProbeModule(directory) {
    const output=path.resolve(directory);if(fs.existsSync(output))throw new Error('네트워크 검사 번들은 새 경로가 필요합니다.');fs.mkdirSync(output,{recursive:true});
    const compiler=webpack({mode:'none',target:'web',devtool:false,entry:path.join(root,'tools/renderer-network-probe.mjs'),experiments:{outputModule:true},output:{path:output,filename:'network-probe.mjs',library:{type:'module'}},optimization:{minimize:false}});
    await new Promise((resolve,reject)=>{compiler.run((error,stats)=>{const failure=error??(stats?.hasErrors()?new Error(stats.toString({all:false,errors:true})):null);compiler.close((closeError)=>{if(failure||closeError)reject(failure??closeError);else resolve();});});});
    return'data:text/javascript;base64,'+fs.readFileSync(path.join(output,'network-probe.mjs')).toString('base64');
}
