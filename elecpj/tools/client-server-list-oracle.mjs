// 실제 CPP16관측과 입력/링크 출처를 새 TSV에만 수집한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 당시 같은 소스/도구/라이브러리와 관측 바이트를 각각 고정한다.
const repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),[executable,output]=process.argv.slice(2),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');if(!executable||!output||process.argv.length!==4)throw new Error('사용법: client-server-list-oracle.mjs EXE 새TSV');
// 기존 결과를 덮어쓰지 않고 CPP 서버 목록 관측을 실행해 관측 행을 고른다.
const destination=path.resolve(output);if(fs.existsSync(destination)||fs.existsSync(destination+'.json'))throw new Error('기존 관측을 보존할 새 출력 경로가 필요합니다.');const result=spawnSync(path.resolve(executable),[],{windowsHide:true,encoding:'utf8',maxBuffer:4*1024*1024});if(result.error)throw result.error;if(result.status!==0)throw new Error('CPP Client 서버 목록 관측 실패: '+result.stderr);const rows=result.stdout.split(/\r?\n/u).filter((line)=>line.startsWith('client-list\t'));if(rows.length!==16)throw new Error('CPP Client 목록16행 필요');
const bytes=Buffer.from(rows.join('\n')+'\n'),files=['cpppj/src/client/ClientNsInfoGlobals.cpp','cpppj/src/client/RootServerEndpoint.cpp','elecpj/tools/client-server-list-probe.cpp','cpppj/build/lib/Release/netstorm.lib'],sources={};for(const name of files)sources[name]=sha(fs.readFileSync(path.join(repository,name))); // 실제 관측 입력의 해시다.
fs.writeFileSync(destination,bytes,{flag:'wx'});fs.writeFileSync(destination+'.json',JSON.stringify({kind:'CPP ClientNsInfoGlobals actual server-list calls',cppBase:'d97301dc5ffef7abd58a701a06efa1dc9151fd77',host:process.env.COMPUTERNAME,node:process.version,rows:rows.length,sha256:sha(bytes),sources},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({output:destination,rows:rows.length,sha256:sha(bytes)}));
