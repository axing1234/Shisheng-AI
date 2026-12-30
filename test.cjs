const assert=require('node:assert/strict')
const cp=require('node:child_process'),original=cp.execFile
let mock
cp.execFile=(_p,args,opts,cb)=>cb(null,Buffer.from(JSON.stringify(mock)))
const svc=require('./bin/service.cjs')
cp.execFile=original
async function test(){
 const name=process.platform==='win32'?'Windows-x64.zip':'macOS-Universal.zip'
 for(const [tag,asset,expected] of [['v1.0.0',name,''],['v1.1.0','sources.zip',''],['v1.1.0',name,'v1.1.0'],['v1.1.0-rc1',name,''],['v0.9.9',name,'']]){
 mock={tag_name:tag,assets:[{name:asset,state:'uploaded'}]}
 assert.equal(await svc.check(),expected)
 }
 for(const [lang,[,file]] of Object.entries(svc.choices)){
 assert(svc.files[file]);assert(svc.model(lang).endsWith(file))
 }
 console.log('Release and catalog checks passed')
}
test().catch(e=>{console.error(e);process.exitCode=1})
