// 창 없는 C++ 연결 Registry 관측과 원천 해시를 새 경로에 보존한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
import {parseCppConnectionRegistry} from './cpp-connection-registry.mjs';

// 전달된 새 출력은 덮어쓰지 않고 실제 실행 stdout만 보존한다.
const [executable,output]=process.argv.slice(2),root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..');
// 바이트의 SHA256을 16진 문자열로 돌려준다.
const sha=bytes=>createHash('sha256').update(bytes).digest('hex');
if(!executable||!output||fs.existsSync(output)||fs.existsSync(output+'.json')) throw new Error('사용법: connection-registry-oracle.mjs EXE 새TSV');
// 창 없이 청크 맵 관측 실행 파일을 돌린 결과이다.
const result=spawnSync(path.resolve(executable),[],{windowsHide:true,maxBuffer:1024*1024});
if(result.error) throw result.error;if(result.status!==0) throw new Error('연결 C++ 관측 실패: '+String(result.stderr));
// 관측 출력을 판번호 표식으로 나눈 조각과 소스 해시를 담을 객체이다.
const bytes=result.stdout,parts=bytes.toString('utf8').split('netstorm_connection_registry\t1\n'),sources={};
if(parts.shift()!==''||parts.length!==2) throw new Error('연결 C++ 두 관측 누락');
for(const part of parts) parseCppConnectionRegistry('netstorm_connection_registry\t1\n'+part); // 관측마다 원래 판번호와 폭을 검사한다.
for(const name of ['cpppj/src/o/RawConnectionRegistry.h','cpppj/src/o/RawConnectionRegistry.cpp','cpppj/src/o/RawPacketDispatch.h','cpppj/build/lib/Release/netstorm.lib','elecpj/tools/lan-scene-oracle/observed-connection-registry.cpp','elecpj/tools/lan-scene-oracle/observed-connection-registry.h','elecpj/tools/observed-connection-registry-probe.cpp','elecpj/tools/observed-connection-registry-oracle/CMakeLists.txt']) sources[name]=sha(fs.readFileSync(path.join(root,name))); // 현재 실제 소스와 링크 라이브러리다.
// 관측 종류, 실행 환경, 관측 수, 해시를 담은 검증 정보이다.
const metadata={kind:'CPP ConnectionRegistry observer initial and explicit input; no game window or LAN scene',host:process.env.COMPUTERNAME,node:process.version,observations:parts.length,sha256:sha(bytes),executableSha256:sha(fs.readFileSync(executable)),sources};
fs.writeFileSync(output,bytes,{flag:'wx'});fs.writeFileSync(output+'.json',JSON.stringify(metadata,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({observations:parts.length,sha256:metadata.sha256}));
