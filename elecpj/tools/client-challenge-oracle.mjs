// 실제 CPP CS 관측과 빌드 입력의 해시를 새 fixture에만 기록한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 독립 CPP 출력은 줄바꿈 외 내용을 바꾸지 않는다.
const [executable,output]=process.argv.slice(2),repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');
if(!executable||!output||fs.existsSync(output)||fs.existsSync(output+'.json'))throw new Error('사용법: client-challenge-oracle.mjs EXE 새TSV');
const result=spawnSync(path.resolve(executable),[],{encoding:'utf8',windowsHide:true,maxBuffer:2*1024*1024});if(result.error)throw result.error;if(result.status!==0)throw new Error('CPP CS 관측 실패:'+result.stderr);
const bytes=Buffer.from(result.stdout.replace(/\r\n/gu,'\n')),sources={};
for(const name of ['cpppj/src/o/RawChallengeState.cpp','cpppj/src/o/RawChallengeState.h','cpppj/src/client/ClientChallengeGlobals.cpp','cpppj/src/client/ClientChallengeGlobals.h','cpppj/src/client/NativeMetaProjection.cpp','cpppj/build/lib/Release/netstorm.lib','elecpj/tools/client-challenge-probe.cpp','elecpj/tools/client-challenge-oracle.mjs'])sources[name]=sha(fs.readFileSync(path.join(repository,name))); // 본문 직접 컴파일과 나머지 링크 입력을 구별해 기록한다.
fs.writeFileSync(output,bytes,{flag:'wx'});fs.writeFileSync(output+'.json',JSON.stringify({kind:'CPP ClientChallengeGlobals public preparation and RawChallengeState actual bytes',host:process.env.COMPUTERNAME,node:process.version,cases:6,rows:bytes.toString('utf8').trimEnd().split('\n').length,sha256:sha(bytes),executableSha256:sha(fs.readFileSync(executable)),sources},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({sha256:sha(bytes)}));
