package top.axing.shisheng

import android.app.*
import android.content.*
import android.net.Uri
import android.os.*
import androidx.compose.runtime.*
import com.yausername.ffmpeg.FFmpeg
import com.yausername.youtubedl_android.*
import java.io.*
import java.net.*
import java.security.MessageDigest
import java.util.Locale
import java.util.zip.GZIPInputStream
import org.json.*
import kotlin.concurrent.thread

const val repo="https://github.com/axing1234/Shisheng-AI"
val languages=linkedMapOf("auto" to "自动 · 中英","zh-Hans" to "简体中文","zh-Hant" to "繁體中文","en" to "英语")
data class Cue(val start:String,val end:String,val text:String)
object State {
 var tab by mutableIntStateOf(0)
 var message by mutableStateOf("准备就绪")
 var running by mutableStateOf(false)
 var url by mutableStateOf("")
 var rows by mutableStateOf(listOf<Cue>())
 var audio by mutableStateOf<File?>(null)
 var recent by mutableStateOf(listOf<File>())
 var original by mutableStateOf("")
 var answer by mutableStateOf("")
 var timed by mutableStateOf(false)
 var source=emptyList<Cue>()
 var result=emptyList<Cue>()
 var loading by mutableStateOf(false)
}
fun stamp(ms:Int)=String.format(Locale.ROOT,"%02d:%02d:%02d,%03d",ms/3600000,ms/60000%60,ms/1000%60,ms%1000)
fun render(rows:List<Cue>,format:String):String{
 require(rows.isNotEmpty()){"没有字幕"}
 val rx=Regex("""\d\d:[0-5]\d:[0-5]\d,\d{3}""")
 var prev=""
 val body=rows.mapIndexed{i,r->
  val a=r.start.trim().replace('.',',');val b=r.end.trim().replace('.',',')
  require(rx.matches(a)&&rx.matches(b)&&a>=prev&&b>a&&r.text.isNotBlank()){ "请检查第 "+(i+1)+" 条的时间或文字" }
  prev=b
  when(format){
   "txt"->r.text
   "vtt"->a.replace(',','.')+" --> "+b.replace(',','.')+"\n"+r.text+"\n"
   else->(i+1).toString()+"\n"+a+" --> "+b+"\n"+r.text+"\n"
  }
 }.joinToString("\n")
 return if(format=="vtt")"WEBVTT\n\n"+body else body
}
fun parse(data:String):List<Cue>{
 val re=Regex("""(?m)^((?:\d\d:)?\d\d:\d\d[.,]\d{3})\s+-->\s+((?:\d\d:)?\d\d:\d\d[.,]\d{3}).*""")
 fun full(t:String)=(if(t.length==9)"00:" else "")+t.replace('.',',')
 return data.replace("\r","").trim().split(Regex("\n[ \t]*\n+")).mapNotNull{block->
 val m=re.find(block)?:return@mapNotNull null
 Cue(full(m.groupValues[1]),full(m.groupValues[2]),block.substring(m.range.last+1).trim().replace('\n',' '))
 }
}
fun Context.prefs()=getSharedPreferences("app",0)
fun Context.history()=File(filesDir,"history").apply{mkdirs()}.listFiles()?.sortedByDescending{it.name}.orEmpty()
fun Context.catalog()=JSONObject(assets.open("catalog.json").bufferedReader().use{it.readText()})
fun Context.pack(lang:String)=when(lang){
 "zh-Hans","zh-Hant"->"zh.tzf.gz"
 "en"->"en-ru-uk.tzf.gz"
 "auto"->"tinylid.bin.gz"
 else->catalog().getJSONObject("choices").getJSONArray(lang).getString(1)
}
fun Context.has(lang:String):Boolean{
 val file=pack(lang)
 val bundled=assets.list("").orEmpty()
 return file.removeSuffix(".gz") in bundled || file in bundled || File(filesDir,file).isFile
}
fun request(address:String,token:String="",body:String?=null):String{
 val u=URL(address)
 require((u.protocol=="https"||u.protocol=="http"&&u.host in listOf("127.0.0.1","localhost"))&&u.userInfo==null){"请使用 HTTPS 地址或本机接口"}
 val c=u.openConnection() as HttpURLConnection
 try{
 c.connectTimeout=18000;c.readTimeout=180000;c.instanceFollowRedirects=false
 c.setRequestProperty("User-Agent","Shisheng-Android")
 if(token.isNotBlank())c.setRequestProperty("Authorization","Bearer "+token.trim())
 if(body!=null){c.doOutput=true;c.setRequestProperty("Content-Type","application/json");c.outputStream.use{it.write(body.toByteArray())}}
 check(c.responseCode in 200..299){"接口返回 "+c.responseCode+"，请检查网络、模型和密钥"}
 return c.inputStream.bufferedReader().use{it.readText()}
 }finally{c.disconnect()}
}
fun Context.install(lang:String){
 if(has(lang))return
 val info=catalog();val name=pack(lang);val meta=info.getJSONObject("files").getJSONArray(name)
 val tmp=File(filesDir,name+".part")
 val conn=URL("https://raw.githubusercontent.com/dkaraush/tinyasr/"+info.getString("commit")+"/models/"+name).openConnection()
 conn.connectTimeout=20000;conn.readTimeout=60000
 val md=MessageDigest.getInstance("SHA-1")
 md.update(("blob "+meta.getLong(0)+"\u0000").toByteArray())
 try{
 conn.getInputStream().use{input->tmp.outputStream().use{out->
 val buf=ByteArray(65536)
 while(true){val n=input.read(buf);if(n<0)break;md.update(buf,0,n);out.write(buf,0,n)}
 }}
 check(tmp.length()==meta.getLong(0)&&md.digest().joinToString(""){"%02x".format(it)}==meta.getString(1)){"下载校验失败"}
 check(tmp.renameTo(File(filesDir,name)))
 }finally{tmp.delete()}
}
class Engine(val progress:(Int)->Boolean){
 companion object{init{System.loadLibrary("shisheng")}}
 external fun english(model:String,pcm:String):Boolean
 external fun decode(model:String,vad:String,pcm:String,lang:String)
 val lines=mutableListOf<Cue>()
 var text="";var start=0;var end=0
 fun flush(){if(text.isNotBlank())lines.add(Cue(stamp(start),stamp(maxOf(end,start+1)),text.trim()));text=""}
 fun receive(bytes:ByteArray,percent:Int):Boolean{
 if(bytes.isNotEmpty()){
 val a=JSONArray(String(bytes,Charsets.UTF_8))
 for(i in 0 until a.length()){
 val w=a.getJSONObject(i);val t=w.getString("text")
 if(t.isBlank()){if(t.contains('\n'))flush();continue}
 val s=(w.getDouble("start")*1000).toInt().coerceAtLeast(0)
 if(text.isNotEmpty()&&(s-end>600||s-start>5250||text.length>=34)){end=minOf(end,s);flush()}
 if(text.isEmpty())start=s else if(!w.optBoolean("join"))text+=" "
 text+=t;end=(w.getDouble("end")*1000).toInt()
 if(t.last() in "。！？.!?")flush()
 }}
 return progress(percent)
 }
}
class SpeechService:Service(){
 @Volatile var stopped=false
 @Volatile var proc:java.lang.Process?=null
 lateinit var nm:NotificationManager
 var last=""
 override fun onBind(intent:Intent?)=null
 fun notice(msg:String):Notification=Notification.Builder(this,"asr").setContentTitle("拾声 AI").setContentText(msg).setSmallIcon(R.drawable.voice).setOnlyAlertOnce(true).setOngoing(true).setContentIntent(PendingIntent.getActivity(this,1,Intent(this,MainActivity::class.java),PendingIntent.FLAG_IMMUTABLE)).build()
 fun report(m:String){if(last!=m){last=m;State.message=m;nm.notify(42,notice(m))}}
 fun checkStop(){if(stopped)error("已取消")}
 override fun onStartCommand(intent:Intent?,flags:Int,id:Int):Int{
 if(intent?.action=="cancel"){stopped=true;proc?.destroy();thread{runCatching{YoutubeDL.destroyProcessById("shisheng")}};if(!State.running)stopSelf();return START_NOT_STICKY}
 if(intent==null||State.running)return START_NOT_STICKY
 nm=getSystemService(NotificationManager::class.java)
 nm.createNotificationChannel(NotificationChannel("asr","字幕识别",NotificationManager.IMPORTANCE_LOW))
 startForeground(42,notice("正在准备音轨"))
 State.running=true;stopped=false
 val lock=getSystemService(PowerManager::class.java).newWakeLock(PowerManager.PARTIAL_WAKE_LOCK,"Shisheng:decode")
 lock.acquire(3*3600_000L)
 thread{
 val work=File(cacheDir,"task-"+System.nanoTime())
 try{work.mkdirs();process(intent,work)}catch(e:Throwable){State.message=if(stopped)"已取消" else (e.message?:e.javaClass.simpleName).take(140)}
 finally{if(intent.getBooleanExtra("mic",false))File(cacheDir,"mic.m4a").delete();proc=null;work.deleteRecursively();if(lock.isHeld)lock.release();stopForeground(STOP_FOREGROUND_REMOVE);State.running=false;stopSelf()}
 }
 return START_NOT_STICKY
 }
 fun unpack(file:String):String{
 val dest=File(filesDir,file.removeSuffix(".gz"))
 if(!dest.exists()){
 val tmp=File(filesDir,file+".temp")
 // Android packaging may unpack .gz assets and strip the suffix.
 if(dest.name in assets.list("").orEmpty()){
 assets.open(dest.name).use{src->tmp.outputStream().use{src.copyTo(it)}}
 }else{
 val input=if(File(filesDir,file).exists())File(filesDir,file).inputStream() else assets.open(file)
 GZIPInputStream(input).use{z->tmp.outputStream().use{z.copyTo(it)}}
 }
 check(tmp.renameTo(dest))
 }
 return dest.path
 }
 fun process(i:Intent,work:File){
 val lang=i.getStringExtra("lang")?:"auto"
 val src=File(work,"media")
 report("准备音视频组件")
 YoutubeDL.init(this);FFmpeg.init(this)
 val url=i.getStringExtra("url").orEmpty()
 if(url.isNotBlank()){
 require(url.startsWith("https://")||url.startsWith("http://"))
 report("正在解析链接");YoutubeDL.init(this)
 val req=YoutubeDLRequest(url).addOption("--no-playlist").addOption("--no-cache-dir").addOption("--match-filters","!is_live").addOption("-f","bestaudio/best").addOption("-o",src.path)
 YoutubeDL.execute(req,"shisheng",false){p,_,_->report("下载媒体 "+p.toInt()+"%")}
 }else{
 report("读取本地文件")
 val input=if(i.getBooleanExtra("mic",false))File(cacheDir,"mic.m4a").inputStream() else contentResolver.openInputStream(Uri.parse(i.getStringExtra("uri")!!))!!
 input.use{f->src.outputStream().use{o->val b=ByteArray(65536);while(true){checkStop();val n=f.read(b);if(n<0)break;o.write(b,0,n)}}}
 }
 checkStop()
 report("提取音频")
 val wav=File(work,"voice.wav");val pcm=File(work,"voice.raw")
 val exe=File(applicationInfo.nativeLibraryDir,"libffmpeg.so")
 val builder=ProcessBuilder(exe.path,"-nostdin","-v","error","-protocol_whitelist","file,pipe","-i",src.path,"-map","0:a:0","-ac","1","-ar","16000","-f","f32le",pcm.path,"-map","0:a:0","-ac","1","-ar","16000","-c:a","pcm_s16le",wav.path)
 val root=noBackupFilesDir.path+"/youtubedl-android/packages/"
 builder.environment()["LD_LIBRARY_PATH"]=root+"ffmpeg/usr/lib:"+root+"python/usr/lib"
 val p=builder.redirectErrorStream(true).start();proc=p
 p.inputStream.use{it.copyTo(object:OutputStream(){override fun write(b:Int){};override fun write(b:ByteArray,off:Int,len:Int){}})}
 checkStop();check(p.waitFor()==0&&pcm.length()>0){"无法读取音轨，请检查格式和剩余空间"}
 val audio=File(cacheDir,"latest.wav");check(wav.renameTo(audio));State.audio=audio
 report("加载本地模型")
 val engine=Engine{report("正在识别 "+it+"%");!stopped}
 val actual=if(lang=="auto"){if(engine.english(unpack("tinylid.bin.gz"),pcm.path))"en" else "zh-Hans"}else lang
 checkStop();engine.decode(unpack(pack(actual)),unpack("silero_vad.onnx.gz"),pcm.path,actual);checkStop();engine.flush()
 check(engine.lines.isNotEmpty()){"没有识别到语音，仍可导出音频"}
 val lines=engine.lines.mapIndexed{idx,c-> val next=engine.lines.getOrNull(idx+1); if(next!=null&&next.start<c.end)c.copy(end=next.start) else c }.filter{it.end>it.start};State.rows=lines
 val f=File(filesDir,"history/"+System.currentTimeMillis()+".srt");f.parentFile!!.mkdirs()
 f.writeText(render(lines,"srt"));State.recent=history()
 State.message="已识别 "+lines.size+" 条 · "+languages[actual];State.tab=1
 }
}

