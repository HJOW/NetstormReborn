// 실제 CPP UDP console 관측을 새 TSV/메타데이터에만 저장한다. 기존 fixture/원본/제품을 덮어쓰지 않는다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 같은 실제 입력/링커 라이브러리·관측 바이트를 각각 고정한다.
const repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),[executable,output]=process.argv.slice(2),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');
if(!executable||!output||process.argv.length!==4)throw new Error('사용법: udp-owner-oracle.mjs EXE 새TSV');
// 관측을 새로 저장할 출력 경로이며 기존 파일이 있으면 거부한다.
const destination=path.resolve(output);if(fs.existsSync(destination)||fs.existsSync(destination+'.json'))throw new Error('새 관측 출력 경로가 필요합니다.');
// UDP 관측 실행 파일을 돌려 표준 출력을 받고 실패하면 중단한다.
const result=spawnSync(path.resolve(executable),[],{windowsHide:true,encoding:'utf8',maxBuffer:4*1024*1024});if(result.error)throw result.error;if(result.status!==0)throw new Error('실제 CPP UDP 관측 실패: '+result.stderr);
// 관측 실행 결과에서 udp 행만 골라 정확히 13행인지 확인한다.
const rows=result.stdout.split(/\r?\n/u).filter((line)=>line.startsWith('udp\t'));if(rows.length!==13)throw new Error('실제 CPP UDP 관측13행 필요: '+rows.length);
// 고른 행을 저장할 바이트로 만들고, 해시를 남길 입력 파일 목록을 정한다.
const bytes=Buffer.from(rows.join('\n')+'\n'),files=['cpppj/src/client/LocalUdpTransport.cpp','cpppj/src/client/LocalUdpTransport.h','elecpj/tools/udp-owner-probe.cpp','cpppj/build/lib/Release/netstorm.lib'],inputs={};
for(const name of files)inputs[name]=sha(fs.readFileSync(path.join(repository,name))); // 실제 같은 체크아웃/빌드 입력을 기록한다.
fs.writeFileSync(destination,bytes,{flag:'wx'});fs.writeFileSync(destination+'.json',JSON.stringify({kind:'CPP LocalUdpTransport actual loopback owner',cppBase:'5756ffd5f',host:process.env.COMPUTERNAME,node:process.version,rows:rows.length,sha256:sha(bytes),inputs},null,2)+'\n',{flag:'wx'});
console.log(JSON.stringify({output:destination,rows:rows.length,sha256:sha(bytes)}));
