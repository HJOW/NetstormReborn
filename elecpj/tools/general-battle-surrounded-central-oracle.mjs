// 실제 CPP 중앙섬의 전체 전후 물리를 gzip으로 보존하며 신규 출력만 만든다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {gzipSync} from 'node:zlib';
import {fileURLToPath} from 'node:url';
// 실행/신규 출력과 읽기 전용 저장소 루트다. 압축 전후 해시를 각각 보존한다.
const [executable,output]=process.argv.slice(2),repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),sha=(value)=>createHash('sha256').update(value).digest('hex');
if(!executable||!output||fs.existsSync(output)||fs.existsSync(output+'.json'))throw new Error('사용법: general-battle-surrounded-central-oracle.mjs EXE 새JSONL.gz');
const run=spawnSync(path.resolve(executable),[path.join(repository,'originals')],{encoding:'utf8',windowsHide:true,maxBuffer:256*1024*1024,timeout:120000});
if(run.error)throw run.error;if(run.status!==0)throw new Error('CPP 중앙섬 관측 실패:'+run.stderr);
const data=Buffer.from(run.stdout.replace(/\r\n/gu,'\n')),archive=gzipSync(data),rows=data.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line)),sources={},exposureHeaders={};
if(rows.length!==16||rows.some((row,index)=>row.id!==index))throw new Error('CPP 중앙섬 사례/순서 오류');
// 두 임시 헤더는 접근 지정자만 공개하며 inline을 포함한 실제 몸체는 바꾸지 않는다.
for(const name of ['client/RawCampaignSession.h','o/RawIslandRuntime.h']){
    const exposure=fs.readFileSync(path.resolve(path.dirname(executable),'../exposure',name)),original=fs.readFileSync(path.join(repository,'cpppj/src',name),'utf8');
    if(exposure.toString('utf8').replace(/\r\n/gu,'\n')!==original.replace(/\r\n/gu,'\n').replaceAll('private:','public:'))throw new Error('접근 지정자 외 CPP 관측 헤더 변경:'+name);
    exposureHeaders[name]=sha(exposure);
}
const family=fs.readdirSync(path.join(repository,'cpppj/src/client')).filter((name)=>/^RawCampaignSession.*\.inc$/u.test(name)).sort().map((name)=>'cpppj/src/client/'+name); // 실제 생성자/하위 부모의 빌드 출처다.
for(const name of ['cpppj/src/client/RawCampaignSession.cpp','cpppj/src/client/RawCampaignSession.h','cpppj/src/client/RawSurfaceWorld.cpp','cpppj/src/client/CampaignTemplateStorage.cpp',...family,'cpppj/src/o/RawFortWorldLoad.cpp','cpppj/src/o/RawFortWorldLoad.h','cpppj/src/o/RawIslandPopulation.cpp','cpppj/src/o/RawIslandPartition.cpp','cpppj/src/o/RawIslandRuntime.h','cpppj/src/o/RawIslandRuntime.cpp','cpppj/src/o/RawAssetPostPop.cpp','cpppj/build/lib/Release/netstorm.lib','elecpj/tools/general-battle-surrounded-central-probe.cpp','elecpj/tools/general-battle-surrounded-central-oracle.mjs','elecpj/tools/general-battle-surrounded-central-oracle/CMakeLists.txt','elecpj/tests/general-battle-surrounded-central-support.mjs','elecpj/tests/general-battle-island-scene.mjs'])sources[name]=sha(fs.readFileSync(path.join(repository,name))); // 모든 관측/재생 원문을 고정한다.
const inputs={};for(const name of ['originals/d/TEST01.fort','originals/netstorm.tarc'])inputs[name]=sha(fs.readFileSync(path.join(repository,name))); // 보호 원본은 읽기만 한다.
const metadata={kind:'CPP actual Session Login::SurroundedCentral/BuildSurroundedCentral with actual LocalFort and actual gameplay placement; entire pool/spots/hash/islands/chunks/Graph and whole Session before/after; explicit Native-equivalent display and audio request devices; visibility-only two headers; no Run GUI sockets or original writes',host:process.env.COMPUTERNAME,node:process.version,cases:rows.length,bytes:data.length,archiveBytes:archive.length,sha256:sha(data),archiveSha256:sha(archive),executableSha256:sha(fs.readFileSync(executable)),decoderSha256:sha(fs.readFileSync(path.join(path.dirname(executable),'NetstormSmacker.dll'))),diagnostics:run.stderr,exposureHeaders,inputs,sources};
fs.writeFileSync(output,archive,{flag:'wx'});fs.writeFileSync(output+'.json',JSON.stringify(metadata,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({cases:metadata.cases,bytes:metadata.bytes,archiveBytes:metadata.archiveBytes,sha256:metadata.sha256,archiveSha256:metadata.archiveSha256}));
