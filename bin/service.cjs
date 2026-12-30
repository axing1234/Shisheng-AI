const fs=require('node:fs'),path=require('node:path'),os=require('node:os'),crypto=require('node:crypto'),{execFile}=require('node:child_process');
const {choices,files,commit}=require('./catalog.json');
const version='1.0.0',repo='https://github.com/axing1234/Shisheng-AI';
const dir=path.join(process.platform==='win32'?process.env.LOCALAPPDATA:path.join(os.homedir(),'Library','Application Support'),'ShishengAI','models');
function model(code){
 const name=choices[code]?.[1]||({en:'en-ru-uk.tzf.gz','zh-Hans':'zh.tzf.gz','zh-Hant':'zh.tzf.gz'})[code];
 if(!files[name])throw Error('无效的语言');
 return path.join(fs.existsSync(path.join(__dirname,name))?__dirname:dir,name)
}
function valid(file){
 try{
 const [size,id]=files[path.basename(file)],b=fs.readFileSync(file);
 return size===b.length&&crypto.createHash('sha1').update('blob '+size+'\0').update(b).digest('hex')===id
 }catch{return false}
}
function curl(url,seconds=20){
 return new Promise((ok,no)=>execFile(process.platform==='win32'?path.join(process.env.SystemRoot,'System32','curl.exe'):'/usr/bin/curl',['-q','-fsSL','--proto','=https','--retry','1','--connect-timeout','12','--max-time',String(seconds),url],{encoding:'buffer',windowsHide:true,maxBuffer:60000000},(e,b)=>e?no(Error('网络请求失败，请检查网络后重试')):ok(b)))
}
async function install(code){
 const file=model(code),name=path.basename(file);
 if(valid(file))return '模型已就绪';
 fs.mkdirSync(dir,{recursive:true});
 if(path.dirname(file)!==dir)throw Error('内置模型损坏，请重新解压');
 const tmp=fs.mkdtempSync(path.join(dir,'.tmp-')),p=path.join(tmp,name);
 try{
 for(const base of ['https://raw.githubusercontent.com/dkaraush/tinyasr/'+commit+'/models/','https://dkaraush.github.io/tinyasr/models/']){
 try{fs.writeFileSync(p,await curl(base+name,600));if(valid(p)){fs.renameSync(p,file);return '已下载并校验'}}catch{}
 }
 throw Error('下载或校验失败，请重试')
 }finally{fs.rmSync(tmp,{recursive:true,force:true})}
}
function newer(tag){
 if(!/^v?\d+\.\d+\.\d+$/.test(tag))return false;
 let parts=tag.replace(/^v/,'').split('.').map(Number),v=version.split('.').map(Number);
 for(let i=0;i<3;i++)if(parts[i]!==v[i])return parts[i]>v[i];
 return false
}
async function check(){
 const platform=process.platform==='win32'?'Windows':'macOS';
 const match=name=>name.toLowerCase().includes(platform.toLowerCase())&&/\.(zip|exe|dmg|pkg)$/i.test(name)&&(!/arm64|x64/i.test(name)||name.includes(process.arch));
 try{
 const r=JSON.parse(await curl('https://api.github.com/repos/axing1234/Shisheng-AI/releases/latest'));
 return !r.draft&&!r.prerelease&&newer(r.tag_name)&&r.assets.some(a=>a.state==='uploaded'&&match(a.name))?r.tag_name:'';
 }catch{
 const feed=String(await curl(repo+'/releases.atom'));
 for(const tag of feed.matchAll(/releases\/tag\/(v?\d+\.\d+\.\d+)["<]/g)){
 if(!newer(tag[1]))continue;
 const html=String(await curl(repo+'/releases/expanded_assets/'+tag[1]));
 if([...html.matchAll(/href="([^"]+)"/g)].some(x=>match(x[1])))return tag[1]
 }
 if(!feed.includes('<feed'))throw Error('无法读取更新信息');
 return ''
 }
}
module.exports={version,repo,choices,files,model,install,valid,check,newer};
if(require.main===module){
 const [cmd,code]=process.argv.slice(2);
 Promise.resolve().then(()=>cmd==='check'?check():cmd==='install'?install(code):valid(model(code))?'ready':'missing').then(s=>console.log(s)).catch(e=>{console.error(e.message);process.exitCode=1})
}
