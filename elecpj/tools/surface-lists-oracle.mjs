// 창 없는 독립 C++ 목록 관측과 출처 해시를 새 경로에 보존한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
import {parseCppSurfaceLists} from './cpp-surface-lists.mjs';

// 전달한 새 파일만 만들고 실제 실행 stdout과 원천을 보존한다.
const [executable,output]=process.argv.slice(2),root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..');
const sha=bytes=>createHash('sha256').update(bytes).digest('hex');
if(!executable||!output||fs.existsSync(output)||fs.existsSync(output+'.json')) throw new Error('사용법: surface-lists-oracle.mjs EXE 새TSV');
const result=spawnSync(path.resolve(executable),[],{windowsHide:true,maxBuffer:1024*1024});
if(result.error) throw result.error;if(result.status!==0) throw new Error('표면 목록 C++ 관측 실패: '+String(result.stderr));
const bytes=result.stdout,marker='netstorm_surface_lists\t1\n',parts=bytes.toString('utf8').split(marker),sources={};
if(parts.shift()!==''||parts.length!==2) throw new Error('표면 목록 C++ 두 관측 누락');
for(const part of parts) parseCppSurfaceLists(marker+part); // 최초와 명시 입력 모두 원문 폭을 검사한다.
for(const name of ['cpppj/src/o/RawStateSidLists.cpp','cpppj/src/o/RawStateSidLists.h','cpppj/src/o/SquidPostPop.h','cpppj/src/o/RawIslandRuntime.h','cpppj/build/lib/Release/netstorm.lib','elecpj/tools/lan-scene-oracle/observed-surface-lists.cpp','elecpj/tools/lan-scene-oracle/observed-surface-lists.h','elecpj/tools/observed-surface-lists-probe.cpp','elecpj/tools/observed-surface-lists-oracle/CMakeLists.txt']) sources[name]=sha(fs.readFileSync(path.join(root,name))); // 실제 소스와 링크 라이브러리의 출처다.
const metadata={kind:'CPP surface list observer initial and explicit input; no game window or LAN scene',host:process.env.COMPUTERNAME,node:process.version,observations:parts.length,sha256:sha(bytes),executableSha256:sha(fs.readFileSync(executable)),sources};
fs.writeFileSync(output,bytes,{flag:'wx'});fs.writeFileSync(output+'.json',JSON.stringify(metadata,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({observations:parts.length,sha256:metadata.sha256}));
