// 실제 CPP 공개 owner 관측5행을 새 경로/원시 해시에 보존한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 입력/제품 라이브러리는 읽기만 하고 기존 관측을 덮지 않는다.
const repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),[executable,output]=process.argv.slice(2),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');if(!executable||!output||process.argv.length!==4)throw new Error('사용법: client-connection-owner-oracle.mjs EXE 새TSV');const destination=path.resolve(output);if(fs.existsSync(destination)||fs.existsSync(destination+'.json'))throw new Error('기존 관측 보존을 위한 새 경로 필요');const result=spawnSync(path.resolve(executable),[],{windowsHide:true,encoding:'utf8'});if(result.error)throw result.error;if(result.status!==0)throw new Error('CPP 연결 owner 관측 실패:'+result.stderr);const rows=result.stdout.split(/\r?\n/u).filter((line)=>/^(identity|lag|source-before|source-published|shutdown)\t/u.test(line));if(rows.length!==5)throw new Error('CPP 연결 owner5행 필요');const bytes=Buffer.from(rows.join('\n')+'\n'),sources={};for(const name of ['cpppj/src/client/ClientConnectionGlobals.cpp','cpppj/src/client/ClientPacketSources.cpp','elecpj/tools/client-connection-owner-probe.cpp','cpppj/build/lib/Release/netstorm.lib'])sources[name]=sha(fs.readFileSync(path.join(repository,name))); // 실제 같은 다섯 관측의 입력 출처다.
fs.writeFileSync(destination,bytes,{flag:'wx'});fs.writeFileSync(destination+'.json',JSON.stringify({kind:'CPP ClientConnectionGlobals and Composite Source',host:process.env.COMPUTERNAME,node:process.version,sha256:sha(bytes),sources},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({output:destination,sha256:sha(bytes)}));
