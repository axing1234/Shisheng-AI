const fs=require('node:fs'),path=require('node:path'),os=require('node:os'),http=require('node:http'),{spawn,execFile}=require('node:child_process'),{promisify}=require('node:util'),svc=require('./service.cjs')
const run=promisify(execFile),token=require('node:crypto').randomBytes(32).toString('hex')
let origin,last=Date.now(),child,progress='',out=path.join(os.homedir(),'Movies','拾声'),jobs=[],running=false
const settings=path.join(os.homedir(),'Library','Application Support','ShishengAI','mac.json')
let prefs={lang:'auto',clean:true,updates:true,auto:[]}
try{Object.assign(prefs,JSON.parse(fs.readFileSync(settings)))}catch{}
const langs={auto:'自动识别','zh-Hans':'简体中文','zh-Hant':'繁體中文',en:'英语',...Object.fromEntries(Object.entries(svc.choices).map(([k,v])=>[k,v[0]]))}
function save(name,ext,data){
 const base=path.join(out,path.basename(name).replace(/[\/:\0]/g,'_').slice(0,90)||'拾声')
 let f=base+'.'+ext
 for(let i=2;fs.existsSync(f);i++)f=base+' ('+i+').'+ext
 fs.writeFileSync(f,data,{flag:'wx'});return path.basename(f)
}
function recognize(src,b){
 return new Promise((ok,no)=>{
 let job={title:'拾声',lines:[]},err=''
 child=spawn(process.execPath,[path.join(__dirname,'run.cjs'),src,out,prefs.lang,b.audio,b.only?'none':'review',prefs.clean?'clean':'keep'],{env:{...process.env,TINY_DESKTOP:'1'}})
 child.stderr.setEncoding('utf8').on('data',v=>err+=v)
 require('node:readline').createInterface({input:child.stdout}).on('line',s=>{
 if(s.startsWith('META '))Object.assign(job,JSON.parse(s.slice(5)))
 else if(s.startsWith('CUE '))job.lines.push(JSON.parse(s.slice(4)))
 else progress=s
 })
 child.on('error',no);child.on('close',n=>{child=null;n?no(Error(err||'处理失败')):ok(job)})
 })
}
function stamp(ms,comma=false){
 const two=n=>String(Math.floor(n)).padStart(2,'0')
 return two(ms/3600000)+':'+two(ms/60000%60)+':'+two(ms/1000%60)+(comma?',':'.')+String(ms%1000).padStart(3,'0')
}
function render(lines,ext){
 if(ext==='txt')return lines.map(v=>v.s).join('\n')
 return (ext==='vtt'?'WEBVTT\n\n':'')+lines.map(({a,b,s},i)=>(ext==='srt'?i+1+'\n':'')+stamp(a,ext==='srt')+' --> '+stamp(b,ext==='srt')+'\n'+s+'\n').join('\n')
}
async function api(b){
 switch(b.cmd){
 case 'init':return {prefs,langs,out,installed:Object.keys(langs).filter(k=>k==='auto'||fs.existsSync(svc.model(k)))}
 case 'progress':return progress
 case 'check':return svc.check()
 case 'install':return svc.install(b.lang)
 case 'prefs':
 if(!Object.hasOwn(langs,b.lang)||b.lang!=='auto'&&!svc.valid(svc.model(b.lang)))throw Error('请先下载模型')
 prefs={lang:b.lang,clean:b.clean,updates:b.updates,auto:b.auto.filter(x=>['srt','txt','vtt'].includes(x))}
 fs.mkdirSync(path.dirname(settings),{recursive:true});fs.writeFileSync(settings,JSON.stringify(prefs));return '设置已保存'
 case 'open':await run('/usr/bin/open',[out]);return out
 case 'folder':if(running)throw Error('处理中');out=(await run('/usr/bin/osascript',['-e','POSIX path of (choose folder)'])).stdout.trim();return out
 case 'cancel':child?.stdin.write('cancel\n');return '已请求取消'
 case 'save':if(['srt','txt','vtt'].includes(b.ext))return save(b.name,b.ext,b.text);throw Error('不支持此格式')
 case 'run':{
 if(running)throw Error('已有任务正在运行')
 running=true;progress='准备中…'
 try{
 let list=[]
 if(b.local){
 const script='set r to ""\nrepeat with f in (choose file with multiple selections allowed)\nset r to r & (POSIX path of f) & linefeed\nend repeat\nreturn r'
 list=(await run('/usr/bin/osascript',['-e',script])).stdout.trim().split('\n')
 }else{if(!/^https?:\/\/\S+$/i.test(b.url))throw Error('请输入视频链接');list=[b.url]}
 if(!['mp3','wav','none'].includes(b.audio)||b.audio==='none'&&b.only)throw Error('请选择音频格式')
 const done=[]
 for(const file of list){
 const job=await recognize(file,b)
 if(job.lines.length){for(const f of prefs.auto)save(job.title,f,render(job.lines,f));done.push(job)}
 }
 return done
 }finally{running=false}
 }
 case 'ai':{
 const u=new URL(b.base.replace(/\/+$/,'').replace(/\/chat\/completions$/,'')+'/chat/completions')
 if(!(u.protocol==='https:'||u.protocol==='http:'&&['localhost','127.0.0.1','[::1]'].includes(u.hostname))||u.username||u.password||u.search||u.hash)throw Error('请输入 HTTPS 或本机接口')
 const headers={'Content-Type':'application/json'}
 if(b.key)headers.Authorization='Bearer '+b.key
 const r=await fetch(u,{method:'POST',headers,redirect:'error',signal:AbortSignal.timeout(240000),body:JSON.stringify({model:b.model,stream:false,messages:[{role:'system',content:'按以下要求改写原稿，保留事实，只输出正文。'+b.prompt},{role:'user',content:b.text}]})})
 if(!r.ok)throw Error('接口响应 '+r.status)
 const choice=(await r.json()).choices[0]
 if(choice.finish_reason==='length'||!choice.message.content)throw Error('回复不完整，请缩短文稿')
 return choice.message.content.trim()
 }
 case 'quit':if(!running)setTimeout(()=>process.exit(),200);return '请关闭页面'
 }
 throw Error('未知请求')
}
const server=http.createServer(async(req,res)=>{
 res.setHeader('Cache-Control','no-store');res.setHeader('Referrer-Policy','no-referrer');res.setHeader('X-Frame-Options','DENY')
 if('http://'+req.headers.host!==origin||req.url!=='/'+token){res.writeHead(404);return res.end()}
 last=Date.now()
 if(req.method==='GET'){res.setHeader('Content-Type','text/html; charset=utf-8');return res.end(fs.readFileSync(path.join(__dirname,'index.html')))}
 if(req.method!=='POST'||req.headers.origin!==origin||req.headers['content-type']!=='application/json'){res.writeHead(403);return res.end()}
 res.setHeader('Content-Type','application/json')
 try{let raw='';req.setEncoding('utf8');for await(const s of req){raw+=s;if(raw.length>20000000)throw Error('内容过长')}
 res.end(JSON.stringify({value:await api(JSON.parse(raw))}))}catch(e){res.end(JSON.stringify({error:e.message.slice(0,300)}))}
})
fs.mkdirSync(out,{recursive:true})
server.listen(0,'127.0.0.1',()=>{
 origin='http://127.0.0.1:'+server.address().port
 if(process.env.SHISHENG_TEST)console.log(origin+'/'+token)
 else execFile('/usr/bin/open',[origin+'/'+token])
 setInterval(()=>{if(!running&&Date.now()-last>600000)process.exit()},60000)
})
