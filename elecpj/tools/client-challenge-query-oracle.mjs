// 실제 CPP CS 조회의 전체 출력과 독립 입력/컴파일 출처를 새 파일로만 보존한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 기대값은 CPP 출력이며 JS 입력 도구는 출처에만 넣는다.
const [executable,output]=process.argv.slice(2),repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');
if(!executable||!output||fs.existsSync(output)||fs.existsSync(output+'.json'))throw new Error('사용법: client-challenge-query-oracle.mjs EXE 새TSV');
const result=spawnSync(path.resolve(executable),[],{encoding:'utf8',windowsHide:true,maxBuffer:8*1024*1024});if(result.error)throw result.error;if(result.status!==0)throw new Error('CPP CS 조회 관측 실패:'+result.stderr);
const bytes=Buffer.from(result.stdout.replace(/\r\n/gu,'\n')),rows=bytes.toString('utf8').trimEnd().split('\n'),sources={};
for(const name of ['cpppj/src/client/ClientChallengeGlobals.cpp','cpppj/src/client/ClientChallengeGlobals.h','cpppj/src/client/NativeMetaProjection.cpp','cpppj/src/client/NativeMetaProjection.h','cpppj/src/o/RawChallengeState.cpp','cpppj/build/lib/Release/netstorm.lib','elecpj/tools/client-challenge-query-probe.cpp','elecpj/tools/client-challenge-query-oracle.mjs','elecpj/tests/client-challenge-query-support.mjs'])sources[name]=sha(fs.readFileSync(path.join(repository,name))); // 직접 컴파일/링크와 독립 입력을 함께 추적한다.
const metadata={kind:'CPP ClientChallengeGlobals queries and NativeMetaProjection initial state actual public calls',host:process.env.COMPUTERNAME,node:process.version,cases:rows.filter((row)=>row.startsWith('case\t')).length,rows:rows.length,sha256:sha(bytes),executableSha256:sha(fs.readFileSync(executable)),sources};
fs.writeFileSync(output,bytes,{flag:'wx'});fs.writeFileSync(output+'.json',JSON.stringify(metadata,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({cases:metadata.cases,rows:metadata.rows,sha256:metadata.sha256}));
