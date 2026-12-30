// 실제 CPP console 관측을 재생성한다. 제품/원본/기존 fixture를 자동 덮어쓰지 않고 명시 출력 한 쌍만 작성한다.
// 사용: node elecpj/tools/packet-execution-oracle.mjs [빌드한 EXE] [새 TSV 경로]
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 검사 입력/본문·라이브러리·관측물의 바이트를 각각 고정한다.
const repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),[executable,output]=process.argv.slice(2),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');
if(!executable||!output||process.argv.length!==4)throw new Error('사용법: packet-execution-oracle.mjs EXE 새TSV');
// 관측을 새로 저장할 출력 경로이며 기존 파일이 있으면 거부한다.
const destination=path.resolve(output);if(fs.existsSync(destination)||fs.existsSync(destination+'.json'))throw new Error('새 관측 출력 경로가 필요합니다.');
// CPP 이름 조회 관측 실행 파일을 창 없이 돌린 결과이다.
const result=spawnSync(path.resolve(executable),[],{windowsHide:true,encoding:'utf8',maxBuffer:4*1024*1024});if(result.error)throw result.error;if(result.status!==0)throw new Error('실제 CPP 관측 실패: '+result.stderr);
// 패킷 실행 관측 출력에서 JSON이 붙은 9개 관측행을 추려 낸다.
const rows=result.stdout.split(/\r?\n/u).filter((line)=>line.includes('\t{'));if(rows.length!==9)throw new Error('실제 CPP 관측9행 필요: '+rows.length);
// 실행 장부 관측 바이트와, 함께 해시를 남길 원천 파일 목록이다.
const bytes=Buffer.from(rows.join('\n')+'\n'),files=['cpppj/src/o/PacketExecutionLedger.cpp','cpppj/src/o/PacketExecutionLedger.h','cpppj/src/o/RawPacketDispatch.cpp','cpppj/src/client/PacketExecutionDiagnostics.cpp','elecpj/tools/packet-execution-probe.cpp','cpppj/build/lib/Release/netstorm.lib'],inputs={};
for(const name of files)inputs[name]=sha(fs.readFileSync(path.join(repository,name))); // 같은 실제 체크아웃/링커 입력을 기록한다.
fs.writeFileSync(destination,bytes,{flag:'wx'});fs.writeFileSync(destination+'.json',JSON.stringify({kind:'CPP PacketExecutionLedger actual dispatch',cppBase:'9580902335535eccdfbb32b25b04b32f8f108d2a',host:process.env.COMPUTERNAME,node:process.version,rows:rows.length,sha256:sha(bytes),inputs},null,2)+'\n',{flag:'wx'});
console.log(JSON.stringify({output:destination,rows:rows.length,sha256:sha(bytes)}));
