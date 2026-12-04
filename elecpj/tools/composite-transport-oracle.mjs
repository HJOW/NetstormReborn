// 실제 CPP 관측15행을 새 출력 경로에만 수집하고 제품·도구·관측 바이트의 출처를 고정한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 같은 실제 소스/링커 라이브러리의 해시를 관측과 함께 보관한다.
const repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),[executable,output]=process.argv.slice(2),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');
if(!executable||!output||process.argv.length!==4)throw new Error('사용법: composite-transport-oracle.mjs EXE 새TSV');
const destination=path.resolve(output);if(fs.existsSync(destination)||fs.existsSync(destination+'.json'))throw new Error('기존 관측을 보존할 새 출력 경로가 필요합니다.');
const result=spawnSync(path.resolve(executable),[],{windowsHide:true,encoding:'utf8',maxBuffer:4*1024*1024});if(result.error)throw result.error;if(result.status!==0)throw new Error('CPP 복합 전송 관측 실패: '+result.stderr);
const rows=result.stdout.split(/\r?\n/u).filter((line)=>line.startsWith('composite\t'));if(rows.length!==15)throw new Error('CPP 복합 전송 실제15행 필요: '+rows.length);
const bytes=Buffer.from(rows.join('\n')+'\n'),files=['cpppj/src/client/CompositeMissionTransport.cpp','cpppj/src/client/CompositeMissionTransport.h','elecpj/tools/composite-transport-probe.cpp','cpppj/build/lib/Release/netstorm.lib'],inputs={};
for(const name of files)inputs[name]=sha(fs.readFileSync(path.join(repository,name))); // 당시 실제 빌드/관측 입력을 고정한다.
fs.writeFileSync(destination,bytes,{flag:'wx'});fs.writeFileSync(destination+'.json',JSON.stringify({kind:'CPP CompositeMissionTransport actual public state',cppBase:'eabbe0df2bb47241c91d092d7d35583eb417aba6',host:process.env.COMPUTERNAME,node:process.version,rows:rows.length,sha256:sha(bytes),inputs},null,2)+'\n',{flag:'wx'});
console.log(JSON.stringify({output:destination,rows:rows.length,sha256:sha(bytes)}));
