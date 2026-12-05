// 실제 CPP 공개 일반 시작의 전체 입력/결과와 출처 해시를 새 파일에만 동결한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 실제 실행 파일/신규 출력과 원시 BYTE의 SHA-256 제공자다.
const [executable,output]=process.argv.slice(2),repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),sha=(value)=>createHash('sha256').update(value).digest('hex');
if(!executable||!output||fs.existsSync(output)||fs.existsSync(output+'.json'))throw new Error('사용법: ordinary-battle-start-oracle.mjs EXE 새JSONL');
const result=spawnSync(path.resolve(executable),[],{encoding:'utf8',windowsHide:true,maxBuffer:2*1024*1024});if(result.error)throw result.error;if(result.status!==0)throw new Error('CPP 일반 시작 관측 실패:'+result.stderr);
const data=Buffer.from(result.stdout.replace(/\r\n/gu,'\n')),rows=data.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line)),sources={};if(rows.length!==25||rows.some((row,index)=>row.id!==index))throw new Error('CPP 일반 시작 관측 사례/순서 오류');
for(const name of ['cpppj/src/o/RawOrdinaryBattleStart.cpp','cpppj/src/o/RawOrdinaryBattleStart.h','elecpj/tools/ordinary-battle-start-probe.cpp','elecpj/tools/ordinary-battle-start-oracle.mjs','elecpj/tools/ordinary-battle-start-oracle/CMakeLists.txt','elecpj/tests/ordinary-battle-start-support.mjs'])sources[name]=sha(fs.readFileSync(path.join(repository,name))); // 수정 없는 CPP/관측 장치와 외부 재생 입력의 출처를 보존한다.
const metadata={kind:'CPP actual RawOrdinaryBattleStart constructor/Run; no Session game GUI sockets',host:process.env.COMPUTERNAME,node:process.version,cases:rows.length,sha256:sha(data),executableSha256:sha(fs.readFileSync(executable)),sources};
fs.writeFileSync(output,data,{flag:'wx'});fs.writeFileSync(output+'.json',JSON.stringify(metadata,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({cases:metadata.cases,sha256:metadata.sha256}));
