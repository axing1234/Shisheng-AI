using System;
using System.Windows;
using System.Windows.Controls;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Text;
using System.Collections.Generic;
using System.Windows.Threading;
partial class Studio{
 const string github="https://github.com/axing1234/Shisheng-AI";
 class Catalog{public Dictionary<string,string[]> choices{get;set;} public Dictionary<string,object[]> files{get;set;}}
 Catalog cat;
 ComboBox langBox;
 bool downloading,checking;
 string notified="";
 void InitLanguage(){
 cat=json.Deserialize<Catalog>(File.ReadAllText(Path.Combine(home,"bin","catalog.json")));
 languages=languages.Concat(cat.choices.Keys).ToArray();tags=tags.Concat(cat.choices.Keys).ToArray();labels=labels.Concat(cat.choices.Values.Select(c=>c[0])).ToArray();
 langBox=Get<ComboBox>("languageBox");langBox.ItemsSource=labels;
 langBox.SelectionChanged+=delegate{ModelInfo();};
 B("install").Click+=async delegate{
 downloading=true;ModelInfo();
 try{await Service("install "+tags[langBox.SelectedIndex]);Get<TextBlock>("prefNote").Text="模型已校验，请保存设置。";}
 catch(Exception ex){Get<TextBlock>("prefNote").Text=ex.Message;}
 finally{downloading=false;ModelInfo();}
 };
 B("github").Click+=delegate{Visit(github);};B("site").Click+=delegate{Visit("https://a-xing.top");};
 B("check").Click+=async delegate{await CheckUpdate(true);};
 }
 void Visit(string url){try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}catch{MessageBox.Show("请在浏览器打开 "+url);}}
 bool ReadyModel(){
 if(langBox.SelectedIndex<4)return true;
 var f=cat.choices[tags[langBox.SelectedIndex]][1];
 return new[]{Path.Combine(home,"bin",f),Path.Combine(Path.GetDirectoryName(cfg),"models",f)}.Any(p=>File.Exists(p)&&new FileInfo(p).Length==Convert.ToInt64(cat.files[f][0]));
 }
 void ModelInfo(){
 if(langBox.SelectedIndex<0)return;
 bool ready=ReadyModel();
 B("install").IsEnabled=!downloading&&!ready;langBox.IsEnabled=!downloading;
 B("install").Content=ready?"已安装":downloading?"下载中…":"下载模型";
 Get<TextBlock>("modelState").Text=ready?"本地可用":downloading?"正在下载并校验模型…":"约 "+(Convert.ToInt64(cat.files[cat.choices[tags[langBox.SelectedIndex]][1]][0])/1048576+1)+" MB   ·   官方模型";
 }
 async Task<string> Service(string command){
 var si=new ProcessStartInfo(Path.Combine(home,"bin","node.exe"),Q(Path.Combine(home,"bin","service.cjs"))+" "+command){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
 using(var p=Process.Start(si)){var err=p.StandardError.ReadToEndAsync();var s=await p.StandardOutput.ReadToEndAsync();var e=await err;p.WaitForExit();if(p.ExitCode!=0)throw new Exception(e.Trim());return s.Trim();}
 }
 void StartChecks(){
 var timer=new DispatcherTimer{Interval=TimeSpan.FromHours(6)};
 timer.Tick+=async delegate{if(prefs.Updates)await CheckUpdate(false);};timer.Start();
 w.Loaded+=async delegate{if(prefs.Updates)await CheckUpdate(false);};
 System.Net.NetworkInformation.NetworkChange.NetworkAvailabilityChanged+=(s,e)=>{if(e.IsAvailable)w.Dispatcher.BeginInvoke(new Action(async delegate{if(prefs.Updates)await CheckUpdate(false);}));};
 }
 async Task CheckUpdate(bool manual){
 if(checking)return;checking=true;B("check").IsEnabled=false;
 try{string tag=await Service("check");
 if(tag==""){if(manual)MessageBox.Show(w,"当前没有更高版本的 Windows 安装包。","拾声 AI");return;}
 if(!manual&&(tag==notified||!prefs.Updates))return;notified=tag;
 if(MessageBox.Show(w,"发现新版本 "+tag+"，是否前往 GitHub 下载？","拾声 AI 更新",MessageBoxButton.YesNo)==MessageBoxResult.Yes)Visit(github+"/releases/tag/"+tag);
 }catch{if(manual)MessageBox.Show(w,"暂时无法检查更新，请检查网络或稍后再试。");}finally{checking=false;B("check").IsEnabled=true;}
 }
}
