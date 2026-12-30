// 창 없는 C++ State 관측과 원천 해시를 새 경로에 보존한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
import {parseCppLocalState} from './cpp-local-state.mjs';

// 전달된 새 출력은 덮어쓰지 않고 실제 실행 stdout만 보존한다.
const [executable,output]=process.argv.slice(2),root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..');
// 바이트의 SHA256을 16진 문자열로 돌려준다.
const sha=bytes=>createHash('sha256').update(bytes).digest('hex');
if(!executable||!output||fs.existsSync(output)||fs.existsSync(output+'.json')) throw new Error('사용법: local-state-oracle.mjs EXE 새TSV');
// 창 없이 청크 맵 관측 실행 파일을 돌린 결과이다.
const result=spawnSync(path.resolve(executable),[],{windowsHide:true,maxBuffer:1024*1024});
if(result.error) throw result.error;if(result.status!==0) throw new Error('State C++ 관측 실패: '+String(result.stderr));
// 관측 실행의 표준 출력 바이트를 잡고 머리글로 갈라 두 관측분을 확인한다.
const bytes=result.stdout,parts=bytes.toString('utf8').split('netstorm_local_state\t1\n'),sources={};
if(parts.shift()!==''||parts.length!==2) throw new Error('State C++ 두 관측 누락');
for(const part of parts) parseCppLocalState('netstorm_local_state\t1\n'+part); // 관측마다 원래 판번호와 폭을 검사한다.
for(const name of ['cpppj/src/client/ClientLocalStateGlobals.h','cpppj/src/client/ClientConnectionActivityGlobals.h','cpppj/src/client/ClientRandomGlobals.h','cpppj/build/lib/Release/netstorm.lib','elecpj/tools/lan-scene-oracle/observed-local-state.cpp','elecpj/tools/lan-scene-oracle/observed-local-state.h','elecpj/tools/observed-local-state-probe.cpp','elecpj/tools/observed-local-state-oracle/CMakeLists.txt']) sources[name]=sha(fs.readFileSync(path.join(root,name))); // 현재 실제 소스와 링크 라이브러리다.
// 출력 해시, 실행 파일 해시, 수집 환경을 담아 관측 자료와 함께 저장하는 메타데이터다.
const metadata={kind:'CPP LocalState observer initial and explicit input; no game window or LAN scene',host:process.env.COMPUTERNAME,node:process.version,observations:parts.length,sha256:sha(bytes),executableSha256:sha(fs.readFileSync(executable)),sources};
fs.writeFileSync(output,bytes,{flag:'wx'});fs.writeFileSync(output+'.json',JSON.stringify(metadata,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({observations:parts.length,sha256:metadata.sha256}));
