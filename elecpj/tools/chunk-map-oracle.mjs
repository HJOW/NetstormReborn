// 창 없는 독립 C++ 청크 관측 원문과 소스·실행 파일 해시를 새 경로에 보존한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
import {parseCppChunkMap} from './cpp-chunk-map.mjs';

// 지정한 새 파일만 만들며 실제 관측 두 개를 보존한다.
const [executable,output]=process.argv.slice(2),root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..');
// 바이트의 SHA256을 16진 문자열로 돌려준다.
const sha=bytes=>createHash('sha256').update(bytes).digest('hex');
if(!executable||!output||fs.existsSync(output)||fs.existsSync(output+'.json'))throw new Error('사용법: chunk-map-oracle.mjs EXE 새TSV');
// 창 없이 청크 맵 관측 실행 파일을 돌린 결과이다.
const result=spawnSync(path.resolve(executable),[],{windowsHide:true,maxBuffer:1024*1024});
if(result.error)throw result.error;if(result.status!==0)throw new Error('청크 C++ 관측 실패: '+String(result.stderr));
// 관측 출력과 구간 표식, 표식으로 나눈 조각, 소스 해시를 담을 객체이다.
const bytes=result.stdout,marker='netstorm_chunk_map\t1\n',parts=bytes.toString('utf8').split(marker),sources={};
if(parts.shift()!==''||parts.length!==2)throw new Error('청크 C++ 두 관측 누락');
for(const part of parts)parseCppChunkMap(marker+part); // 실제 최초와 명시 입력 각각을 검증한다.
for(const name of ['cpppj/src/o/ChunkMap.cpp','cpppj/src/o/ChunkMap.h','cpppj/build/lib/Release/netstorm.lib','elecpj/tools/lan-scene-oracle/observed-chunk-map.cpp','elecpj/tools/lan-scene-oracle/observed-chunk-map.h','elecpj/tools/observed-chunk-map-probe.cpp','elecpj/tools/observed-chunk-map-oracle/CMakeLists.txt'])sources[name]=sha(fs.readFileSync(path.join(root,name))); // 원천과 연결 라이브러리를 식별한다.
// 관측 종류, 실행 환경, 관측 수, 해시를 담은 검증 정보이다.
const metadata={kind:'CPP chunk map observer initial and explicit input; no game window or LAN scene',host:process.env.COMPUTERNAME,node:process.version,observations:parts.length,sha256:sha(bytes),executableSha256:sha(fs.readFileSync(executable)),sources};
fs.writeFileSync(output,bytes,{flag:'wx'});fs.writeFileSync(output+'.json',JSON.stringify(metadata,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({observations:parts.length,sha256:metadata.sha256}));
