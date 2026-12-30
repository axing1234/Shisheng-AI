using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Reflection;
using System.Collections.Generic;
using Forms=System.Windows.Forms;
partial class Studio{
 Window w;
 T Get<T>(string n) where T:class{return w.FindName(n) as T;}
 Button B(string n){return Get<Button>(n);}
 bool On(string n){return Get<ToggleButton>(n).IsChecked==true;}
 string[] files={};
 string folder="",last="",localAudio="none",webAudio="none";
 string home=AppDomain.CurrentDomain.BaseDirectory;
 bool busy,stop;
 Process proc;
 List<string> history=new List<string>();
 TextBlock status;
 TextBox link;
 ProgressBar bar;
 string DefaultDir(){return On("online")?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"拾声"):files.Length>0?Path.GetDirectoryName(files[0]):"";}
 void Refresh(){
 var d=Get<TextBlock>("folder");d.Text=folder!=""?folder:On("online")?"文档  /  拾声":"与源文件相同的文件夹";d.ToolTip=folder!=""?folder:DefaultDir();
 last="";
 }
 void Ready(){
 if(busy)return;
 status.Text=On("online")?(link.Text.Trim()==""?"等待输入链接":"链接已输入"):(files.Length==0?"等待选择文件":"已选择 "+files.Length+" 个文件");bar.Value=0;
 }
 void Switch(){
 bool web=On("online");
 if(web)localAudio=Audio();else webAudio=Audio();
 Get<RadioButton>(web?webAudio:localAudio).IsChecked=true;
 Get<Grid>("filePanel").Visibility=web?Visibility.Collapsed:Visibility.Visible;
 Get<StackPanel>("urlPanel").Visibility=web?Visibility.Visible:Visibility.Collapsed;
 Refresh();Ready();Summary();
 }
 string Audio(){return On("mp3")?"mp3":On("wav")?"wav":"none";}
 void Choose(string[] paths){
 files=paths.Where(File.Exists).Distinct().ToArray();
 Get<RadioButton>("local").IsChecked=true;
 var f=Get<TextBlock>("fileName");f.Text=files.Length==0?"拖入视频或音频文件":Path.GetFileName(files[0])+(files.Length>1?"  等 "+files.Length+" 个文件":"");
 f.ToolTip=String.Join("\n",files.Take(15));Refresh();Ready();Summary();
 }
 void Init(){
 using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))w=(Window)XamlReader.Load(stream);
 w.Height=Math.Min(w.Height,SystemParameters.WorkArea.Height);w.Width=Math.Min(w.Width,SystemParameters.WorkArea.Width); status=Get<TextBlock>("status");link=Get<TextBox>("link");bar=Get<ProgressBar>("progress");
 var wave=Get<StackPanel>("wave");
 for(int i=0;i<89;i++){
 double x=(i-44)/44.0,amp=Math.Pow(1-x*x,2)*Math.Abs(Math.Cos(x*6.3));
 wave.Children.Add(new Border{Width=3,Height=4+amp*(23+31*Math.Pow(Math.Cos(i*1.77),2)),CornerRadius=new CornerRadius(3),Margin=new Thickness(1.1,0,1.1,0),Background=new SolidColorBrush(Color.FromRgb((byte)(136+53*x),108,(byte)(235-10*x))),Opacity=.2+.65*amp});
 }
 Get<RadioButton>("online").Checked+=delegate{Switch();};
 Get<RadioButton>("local").Checked+=delegate{Switch();};
 link.TextChanged+=delegate{Get<TextBlock>("hint").Visibility=link.Text.Length==0?Visibility.Visible:Visibility.Hidden;Ready();};

 B("paste").Click+=delegate{try{link.Text=Clipboard.GetText().Trim();link.Focus();}catch{status.Text="无法读取剪贴板，请手动粘贴。";}};
 B("choose").Click+=delegate{var dlg=new Microsoft.Win32.OpenFileDialog{Multiselect=true,Filter="视频和音频|*.mp4;*.mkv;*.mov;*.webm;*.avi;*.m4v;*.ts;*.flv;*.wmv;*.mpg;*.mpeg;*.m4s;*.wav;*.mp3;*.flac;*.aac;*.m4a;*.ogg|所有文件|*.*"};if(dlg.ShowDialog()==true)Choose(dlg.FileNames);};
 w.PreviewDragOver+=(o,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop)){e.Effects=busy?DragDropEffects.None:DragDropEffects.Copy;e.Handled=true;}};
 w.PreviewDrop+=(o,e)=>{if(!busy&&page=="navHome"&&e.Data.GetDataPresent(DataFormats.FileDrop)){Choose((string[])e.Data.GetData(DataFormats.FileDrop));e.Handled=true;}};
 B("browse").Click+=delegate{using(var d=new Forms.FolderBrowserDialog()){if(d.ShowDialog()==Forms.DialogResult.OK){folder=d.SelectedPath;Refresh();}}};
 B("reset").Click+=delegate{folder="";Refresh();};
 B("open").Click+=delegate{try{string dir=last!=""?last:folder!=""?folder:DefaultDir();if(dir==""){status.Text="请先选择文件";return;}Directory.CreateDirectory(dir);Process.Start("explorer.exe",Q(dir));}catch(Exception ex){status.Text=ex.Message;}};
 B("details").Click+=delegate{new Window{Owner=w,Title="拾声  ·  处理记录",Width=620,Height=370,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=new TextBox{Text=String.Join("\r\n",history),IsReadOnly=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(18),FontSize=14}}.ShowDialog();};
 B("start").Click+=async delegate{if(busy)Cancel();else await Run();};
 w.Closing+=(o,e)=>{if(busy){e.Cancel=true;Cancel();}else if(cancelAI!=null){e.Cancel=true;cancelAI.Cancel();}else if((drafts.Any(d=>d.State()!=d.Snapshot)||result.Text!=""||original.Text!="")&&MessageBox.Show(w,"退出后将清空本次校对及二改工作区。确定退出？","拾声",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)e.Cancel=true;};
 Refresh();Setup();
 }
 void Cancel(){stop=true;status.Text="正在取消…";try{proc.StandardInput.WriteLine("stop");}catch{}}
 static string Q(string s){return "\""+s.Replace("\"","")+(s.EndsWith("\\")?"\\":"")+"\"";}
 async Task Run(){
 bool web=On("online");Uri u;
 string url=link.Text.Trim();
 if(web&&(!Uri.TryCreate(url,UriKind.Absolute,out u)||(u.Scheme!="http"&&u.Scheme!="https")||u.UserInfo!=""||url.Any(Char.IsWhiteSpace)||url.Contains("\""))){status.Text="请输入完整的 HTTP 或 HTTPS 视频链接";link.Focus();return;}
 if(!web&&files.Length==0){B("choose").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));if(files.Length==0)return;}
 int before=drafts.Count;
 string args=tags[Array.IndexOf(languages,prefs.Language)]+" "+Audio()+" "+(On("audioOnly")?"none":"review")+" "+(prefs.Clean?"clean":"keep");
 var items=web?new[]{url}:files;
 B("ai").IsEnabled=false;busy=true;stop=false;history.Clear();bar.Value=0;B("start").Content="取消处理";Get<Grid>("options").IsEnabled=false;
 B("details").Visibility=Visibility.Visible;
 int done=0;string error="",saved="";
 for(int i=0;i<items.Length&&!stop;i++){
 Draft draft=null;string item=items[i];last=folder!=""?folder:web?DefaultDir():Path.GetDirectoryName(item);
 string prefix=items.Length==1?"":(i+1)+" / "+items.Length+"    ";
 history.Add(prefix+(web?new Uri(item).Host:Path.GetFileName(item)));status.Text=prefix+"正在准备…";
 try{
 Directory.CreateDirectory(last);
 string bin=Path.Combine(home,"bin");
 var si=new ProcessStartInfo(Path.Combine(bin,"node.exe"),Q(Path.Combine(bin,"run.cjs"))+" "+Q(item)+" "+Q(last)+" "+args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
 si.EnvironmentVariables["TINY_DESKTOP"]="1";
 using(proc=Process.Start(si)){
 var err=proc.StandardError.ReadToEndAsync();string line;
 while((line=await proc.StandardOutput.ReadLineAsync())!=null){
 if(stop)continue;
 if(line.StartsWith("META ")){var obj=json.Deserialize<Dictionary<string,string>>(line.Substring(5));draft=new Draft{Dir=last,Title=obj["title"],Lang=obj["lang"]};continue;}
 if(line.StartsWith("CUE ")&&draft!=null){var c=json.Deserialize<Dictionary<string,object>>(line.Substring(4));draft.Lines.Add(new Cue{N=draft.Lines.Count+1,Text=(string)c["s"],Start=Stamp(Convert.ToInt32(c["a"])),End=Stamp(Convert.ToInt32(c["b"]))});continue;}
 status.Text=prefix+line;
 if(line.StartsWith("已保存")){saved=line;history.Add(line);}
 if(line.StartsWith("没有"))history.Add(line);
 int percent;if(Int32.TryParse(line.Split(' ').Last().TrimEnd('%'),out percent))bar.Value=(i*100+(web?(line.Contains("下载")?percent*.4:40+percent*.6):percent))/items.Length;
 }
 error=(await err).Trim();proc.WaitForExit();if(proc.ExitCode==0&&!stop){done++;if(draft!=null&&draft.Lines.Count>0)Complete(draft);}else history.Add(error);
 }
 }catch(Exception ex){error=ex.Message;history.Add(error);}
 if(!stop)bar.Value=(i+1)*100/items.Length;
 }
 B("ai").IsEnabled=true;busy=false;Get<Grid>("options").IsEnabled=true;Summary();
 status.Text=stop?"已取消":items.Length>1?"处理完成    成功 "+done+" / "+items.Length+" 个文件":done==1?(saved==""?"识别完成":saved):error;
 if(drafts.Count>before){picker.SelectedIndex=before;Nav("navReview");if(done<items.Length)Get<TextBlock>("msg").Text="已完成 "+done+" / "+items.Length+"，可返回视频识别查看记录。";}
 }
 [STAThread]static void Main(){
 var app=new Application();var s=new Studio();s.Init();app.Run(s.w);
 }
}


