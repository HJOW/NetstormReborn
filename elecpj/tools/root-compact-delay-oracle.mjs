// 실제 CPP 오류 관측1행을 새 출력/출처에 고정한다. 정상 수신 성공으로 세지 않는다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 같은 CPP·도구·링크 라이브러리와 관측 바이트의 원시 해시다.
const repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),[executable,output]=process.argv.slice(2),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');if(!executable||!output||process.argv.length!==4)throw new Error('사용법: root-compact-delay-oracle.mjs EXE 새TSV');const destination=path.resolve(output);if(fs.existsSync(destination)||fs.existsSync(destination+'.json'))throw new Error('기존 관측을 보존할 새 출력 경로 필요');const result=spawnSync(path.resolve(executable),[],{windowsHide:true,encoding:'utf8'});if(result.error)throw result.error;if(result.status!==0)throw new Error('CPP compact 오류 관측 실패: '+result.stderr);const rows=result.stdout.split(/\r?\n/u).filter((line)=>line.startsWith('compact-delay\t'));if(rows.length!==1)throw new Error('CPP compact 오류1행 필요');const bytes=Buffer.from(rows[0]+'\n'),sources={};for(const name of ['cpppj/src/o/RawRootLoginReply.cpp','cpppj/src/o/RawPacketDelay.cpp','elecpj/tools/root-compact-delay-probe.cpp','cpppj/build/lib/Release/netstorm.lib'])sources[name]=sha(fs.readFileSync(path.join(repository,name))); // 실제 관측 입력을 고정한다.
fs.writeFileSync(destination,bytes,{flag:'wx'});fs.writeFileSync(destination+'.json',JSON.stringify({kind:'CPP compact1071 Root reply delay copy failure',host:process.env.COMPUTERNAME,node:process.version,sha256:sha(bytes),sources},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({output:destination,sha256:sha(bytes)}));
