using System.Windows.Controls.Primitives;using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows.Media;
using System.Text.RegularExpressions;
partial class Studio {
 public class Cue {
 public int N{get;set;}
 public string Start{get;set;}
 public string End{get;set;}
 public string Text{get;set;}
 }
 class Draft{
 public string Title,Lang,Dir,Snapshot="",Info="";
 public List<Cue> Lines=new List<Cue>();
 public string State(){return String.Join("\n",Lines.Select(c=>c.Start+"|"+c.End+"|"+c.Text));}
 public override string ToString(){return Title;}
 }
 public class Preferences{public string Language="auto";public bool Updates=true,Auto=false,Clean=true;public string[] Formats={"srt"};}
 Preferences prefs=new Preferences();
 string cfg=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ShishengAI","options.json");
 JavaScriptSerializer json=new JavaScriptSerializer();
 List<Draft> drafts=new List<Draft>();
 ComboBox picker;
 Draft Current{get{return picker.SelectedItem as Draft;}}
 string[] ids={"navHome","navReview","ai","navPrefs"},pages={"homePage","reviewPage","editPage","prefsPage"};
 string[] languages={"auto","cn","tw","en"},labels={"自动识别","简体中文","繁體中文","英语"},tags={"auto","zh-Hans","zh-Hant","en"};
 string[] formats={"srt","vtt","txt"};
 string page="";
 void Nav(string id){
 if(busy||cancelAI!=null)return;
 page=id;
 for(int i=0;i<ids.Length;i++){
 bool active=id==ids[i];
 Get<Grid>(pages[i]).Visibility=active?Visibility.Visible:Visibility.Collapsed;
 B(ids[i]).Background=active?new SolidColorBrush(Color.FromRgb(226,223,255)):Brushes.Transparent;
 B(ids[i]).Foreground=new SolidColorBrush(active?Color.FromRgb(83,63,203):Color.FromRgb(87,91,117));
 B(ids[i]).FontWeight=active?FontWeights.Bold:FontWeights.Normal;
 }
 if(id=="navPrefs")ShowPrefs();
 if(id=="navReview")Review();
 if(id=="ai")UpdateDocs();
 }
 void ShowPrefs(){
 langBox.SelectedIndex=Array.IndexOf(languages,prefs.Language);Get<CheckBox>("updates").IsChecked=prefs.Updates;ModelInfo();
 Get<RadioButton>(prefs.Auto?"autosave":"manual").IsChecked=true;
 Get<CheckBox>("clean").IsChecked=prefs.Clean;
 foreach(string f in formats)Get<CheckBox>(f).IsChecked=prefs.Formats.Contains(f);
 PrefHint();
 }
 void PrefHint(){
 bool clean=On("clean");
 Get<CheckBox>("clean").Content=clean?"✓   自动清理已开启":"自动清理已关闭";
 Get<TextBlock>("keepHint").Text=clean?"识别后删除本次下载的临时媒体，保留导出的音频和字幕。本地源文件不受影响。":"下载并保留视频到输出目录，可能占用更多空间。仅提供音频的链接将保留音频。";
 Get<UniformGrid>("autoFormats").IsEnabled=On("autosave");Get<UniformGrid>("autoFormats").Opacity=On("autosave")?1:.45;
 }
 void Apply(){
 try{
 var p=new Preferences{Updates=On("updates"),Language=languages[langBox.SelectedIndex],Auto=On("autosave"),Clean=On("clean"),Formats=formats.Where(On).ToArray()};
 if(!ReadyModel())throw new Exception("请先下载所选语言模型。");if(p.Auto&&p.Formats.Length==0)throw new Exception("请至少选择一种自动导出格式。");
 Directory.CreateDirectory(Path.GetDirectoryName(cfg));File.WriteAllText(cfg,json.Serialize(p));prefs=p;
 Summary();Nav("navHome");status.Text="设置已保存";
 }catch(Exception ex){Get<TextBlock>("prefNote").Text=ex.Message;}
 }
 void Summary(){
 bool audio=On("audioOnly");
 Get<TextBlock>("audioLabel").Text=audio?"音频格式":"同时保存音频";
 Get<RadioButton>("none").IsEnabled=!audio;
 if(audio&&On("none"))Get<RadioButton>("mp3").IsChecked=true;
 B("start").Content=audio?"提取音频   →":"开始识别   →";
 Get<TextBlock>("summary").Text=audio?"仅提取音频":labels[Array.IndexOf(languages,prefs.Language)]+"   ·   "+(prefs.Auto?"自动导出 "+String.Join(" / ",prefs.Formats).ToUpper():"先校对，再导出");
 Get<TextBlock>("saveHint").Text=On("online")?(prefs.Clean?"处理后清理在线媒体":"保留在线媒体至输出目录"):"本地源文件保持不变";
 }
 void Setup(){
 InitLanguage();
 try{var p=json.Deserialize<Preferences>(File.ReadAllText(cfg));if(languages.Contains(p.Language)&&p.Formats.All(formats.Contains)&&(!p.Auto||p.Formats.Length>0))prefs=p;}catch{}
 picker=Get<ComboBox>("selectDoc");picker.SelectionChanged+=delegate{Review();};
 foreach(string id in ids)B(id).Click+=delegate{Nav(id);};
 B("toSettings").Click+=delegate{Nav("navPrefs");};
 B("apply").Click+=delegate{Apply();};
 B("backHome").Click+=delegate{Nav("navHome");};
 B("reviewOpen").Click+=delegate{if(Current!=null){last=Current.Dir;B("open").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}};
 B("export").Click+=delegate{if(Current!=null){Export(Current,formats.Where(f=>On("x"+f)).ToArray());Review();}};
 B("sendAI").Click+=delegate{if(Current!=null&&Send(Current))Nav("ai");};
 foreach(string k in new[]{"manual","autosave","clean"})Get<System.Windows.Controls.Primitives.ToggleButton>(k).Click+=delegate{PrefHint();};
 foreach(string k in new[]{"asr","audioOnly"})Get<RadioButton>(k).Checked+=delegate{Summary();};
 CreateEditor();StartChecks();Summary();Nav("navHome");
 }
 void Review(){
 var d=Current;
 foreach(string n in new[]{"export","sendAI","reviewOpen"})B(n).IsEnabled=d!=null;
 Get<StackPanel>("empty").Visibility=d==null?Visibility.Visible:Visibility.Collapsed;
 Get<ListBox>("rows").ItemsSource=d==null?null:d.Lines;
 Get<TextBlock>("stats").Text=d==null?"":labels[Math.Max(0,Array.IndexOf(tags,d.Lang))]+"    ·    "+d.Lines.Count+" 条字幕";
 Get<TextBlock>("msg").ToolTip=d==null?"":d.Dir;Get<TextBlock>("msg").Text=d==null?"":d.Info!=""?d.Info:"可修改起止时间与文字，再选择导出格式。";
 }
 static string Stamp(int ms){return String.Format("{0:00}:{1:00}:{2:00}.{3:000}",ms/3600000,ms/60000%60,ms/1000%60,ms%1000);}
 static int ParseTime(string s,int n){
 var m=Regex.Match(s.Trim(),@"^(\d{1,3}):([0-5]\d):([0-5]\d)[.,](\d{3})$");
 if(!m.Success)throw new Exception("第 "+n+" 条时间格式错误，应为 00:00:00.000");
 return checked(((int.Parse(m.Groups[1].Value)*60+int.Parse(m.Groups[2].Value))*60+int.Parse(m.Groups[3].Value))*1000+int.Parse(m.Groups[4].Value));
 }
 static List<string> Stamps(Draft d,bool vtt){
 int end=0;var list=new List<string>();
 foreach(var c in d.Lines){
 int a=ParseTime(c.Start,c.N),b=ParseTime(c.End,c.N);
 if(b<=a||a<end||String.IsNullOrWhiteSpace(c.Text))throw new Exception("请检查第 "+c.N+" 条，字幕不能为空，时间须递增且不重叠。");
 end=b;var t=Stamp(a)+" --> "+Stamp(b);list.Add(vtt?t:t.Replace('.',','));
 }return list;
 }
 static string Render(Draft d,string f){
 if(f=="txt")return String.Join("\r\n",d.Lines.Select(c=>c.Text.Trim()));
 var times=Stamps(d,f=="vtt");
 return (f=="vtt"?"WEBVTT\r\n\r\n":"")+String.Join("\r\n\r\n",d.Lines.Select((c,i)=>(f=="srt"?c.N+"\r\n":"")+times[i]+"\r\n"+c.Text.Trim()))+"\r\n";
 }
 void Export(Draft d,string[] exts){
 try{
 if(exts.Length==0)throw new Exception("请选择导出格式。");
 Stamps(d,false);
 string path=Path.Combine(d.Dir,d.Title),dest=path;
 for(int i=2;exts.Any(f=>File.Exists(dest+"."+f));i++)dest=path+" ("+i+")";
 foreach(string f in exts)using(var stream=new FileStream(dest+"."+f,FileMode.CreateNew))using(var writer=new StreamWriter(stream,new UTF8Encoding(f=="srt")))writer.Write(Render(d,f));
 d.Info="已导出 "+Path.GetFileName(dest)+"   ·   "+String.Join(" / ",exts).ToUpper();d.Snapshot=d.State();
 }catch(Exception ex){d.Info=ex.Message;}
 history.Add(d.Info);
 }
 void Complete(Draft d){
 drafts.Add(d);picker.Items.Add(d);
 if(prefs.Auto)Export(d,prefs.Formats);
 }
 void UpdateDocs(){
 filling=true;docs.Items.Clear();foreach(var d in drafts)docs.Items.Add(d.Title);
 docs.Items.Add(drafts.Count==0?"粘贴文本或导入字幕":"选择识别结果");
 docs.SelectedIndex=sent==null?drafts.Count:drafts.IndexOf(sent);docs.IsEnabled=drafts.Count>0;filling=false;
 }
 Draft sent;
 bool Send(Draft d){
 try{
 var stamps=Stamps(d,false);if(!Confirm())return false;
 times=stamps;sent=d;loaded=Path.Combine(d.Dir,d.Title+".srt");sourceExt="srt";timing.IsEnabled=true;timing.IsChecked=true;
 original.Text=String.Join("\r\n",d.Lines.Select(c=>c.Text));result.Clear();note.Text=d.Title+"   ·   已载入校对稿";return true;
 }catch(Exception ex){Get<TextBlock>("msg").Text=note.Text=ex.Message;return false;}
 }
}


