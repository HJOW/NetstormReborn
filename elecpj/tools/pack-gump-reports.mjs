// 원본 MCP 보고 응답 12개를 고정 압축·원문 해시로 별도 디렉터리에 보존한다. (E2396)
// 사용: node pack-gump-reports.mjs <수집 디렉터리> <새 출력 디렉터리>
import fs from 'node:fs';
import path from 'node:path';
import {gzipSync} from 'node:zlib';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';

// 수집기의 CRLF 저장본과 같은 MCP 응답을 확인하되 출력은 JSON 속 원래 LF 바이트다.
export function packGumpReports(source,output){
 if(typeof source!=='string'||typeof output!=='string')throw new TypeError('수집과 새 출력 경로 필요');
 const input=fs.realpathSync(path.resolve(source)),target=path.resolve(output),parent=fs.realpathSync(path.dirname(target));
 const canonical=path.join(parent,path.basename(target)),fold=value=>process.platform==='win32'?value.toLowerCase():value,base=fold(input),actual=fold(canonical);
 if(actual===base||actual.startsWith(base+path.sep))throw new Error('수집 디렉터리 안에는 출력할 수 없습니다');
 if(fs.existsSync(target))throw new Error('출력 디렉터리가 이미 있습니다');
 const files=[];
 for(const role of ['host','peer','remote']){ // 각 참가자의 실제 MCP 요청과 별도 저장본을 교차 검증한다.
  const directory=path.join(input,role),entries=JSON.parse(fs.readFileSync(path.join(directory,'mcp.json'),'utf8'));
  const reports=entries.filter(row=>row.request?.params?.name==='netstorm_report').map(row=>({id:row.request.id,text:row.result?.content?.[0]?.text}));
  for(const name of ['fort','roster','begin','settled']){ // 각 캡처에 대응하는 같은 응답은 반드시 하나여야 한다.
   const disk=fs.readFileSync(path.join(directory,name+'.tsv'),'utf8').replace(/\r\n/gu,'\n'),hits=reports.filter(row=>row.text===disk);
   if(hits.length!==1||!Number.isInteger(hits[0].id))throw new Error('실제 MCP 보고 대응 실패: '+role+'/'+name);
   const bytes=Buffer.from(hits[0].text,'utf8'),file=`${role}.${name}.report.tsv.gz`;
   files.push({file,bytes,requestId:hits[0].id,sha256:createHash('sha256').update(bytes).digest('hex')});
  }
 }
 fs.mkdirSync(target);const manifest={origin:'E2396 각 실제 MCP netstorm_report 응답 원문',files:{}};
 for(const record of files){ // 검증한 결과만 새 출력에 쓴다.
  fs.writeFileSync(path.join(target,record.file),gzipSync(record.bytes,{level:9}),{flag:'wx'});
  manifest.files[record.file]={requestId:record.requestId,bytes:record.bytes.length,sha256:record.sha256};
 }
 fs.writeFileSync(path.join(target,'manifest.json'),JSON.stringify(manifest,null,2)+'\n',{encoding:'utf8',flag:'wx'});return manifest;
}

// 직접 실행할 때만 명시된 두 경로의 새 출력을 만든다.
if(process.argv[1]&&path.resolve(process.argv[1])===fileURLToPath(import.meta.url)){
 if(process.argv.length!==4)throw new Error('사용법: node pack-gump-reports.mjs <수집 경로> <새 출력 경로>');
 // 인자의 수집 경로를 새 출력 경로에 압축 보존하고 파일 수를 알린다.
 const result=packGumpReports(process.argv[2],process.argv[3]);console.log('MCP 보고 보존:',Object.keys(result.files).length);
}
