// 실제 CPP console 관측을 재생성한다. 제품/원본/기존 fixture를 자동 덮어쓰지 않고 명시 출력 한 쌍만 작성한다.
// 사용: node elecpj/tools/mod-lan-config-oracle.mjs [빌드한 EXE] [새 TSV 경로]
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 검사 입력/본문·라이브러리·관측물의 바이트를 각각 고정한다.
const repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),[executable,output]=process.argv.slice(2),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');
if(!executable||!output||process.argv.length!==4)throw new Error('사용법: mod-lan-config-oracle.mjs EXE 새TSV');
const destination=path.resolve(output);if(fs.existsSync(destination)||fs.existsSync(destination+'.json'))throw new Error('새 관측 출력 경로가 필요합니다.');
const result=spawnSync(path.resolve(executable),[repository],{windowsHide:true,encoding:'utf8',maxBuffer:4*1024*1024});if(result.error)throw result.error;if(result.status!==0)throw new Error('실제 CPP 관측 실패: '+result.stderr);
const rows=result.stdout.split(/\r?\n/u).filter((line)=>line.includes('\t'));const vectors=JSON.parse(fs.readFileSync(path.join(repository,'shared/modding/lan-v1/conformance/config-vectors.json'),'utf8'));if(rows.length!==vectors.hashVectors.length+vectors.cases.length*2+vectors.invalid.length)throw new Error('실제 CPP 관측행 수 필요: '+rows.length);
const bytes=Buffer.from(rows.join('\n')+'\n'),files=['cpppj/src/platform/ModLanConfig.cpp','cpppj/src/platform/ModLanConfig.h','shared/modding/lan-v1/conformance/config-vectors.json','cpppj/assets/modding/v0/mod-api.js','cpppj/assets/modding/v0/mod-math.js','elecpj/tools/mod-lan-config-probe.cpp','cpppj/build/lib/Release/netstorm.lib'],inputs={};
for(const name of files)inputs[name]=sha(fs.readFileSync(path.join(repository,name))); // 같은 실제 체크아웃/링커 입력을 기록한다.
fs.writeFileSync(destination,bytes,{flag:'wx'});fs.writeFileSync(destination+'.json',JSON.stringify({kind:'CPP ModLanConfig actual CNG',cppBase:'9580902335535eccdfbb32b25b04b32f8f108d2a',host:process.env.COMPUTERNAME,node:process.version,rows:rows.length,sha256:sha(bytes),inputs},null,2)+'\n',{flag:'wx'});
console.log(JSON.stringify({output:destination,rows:rows.length,sha256:sha(bytes)}));
