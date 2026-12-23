using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
[assembly: System.Reflection.AssemblyVersion("2.0.3.0")]
[assembly: System.Reflection.AssemblyFileVersion("2.0.3.0")]
[assembly: System.Reflection.AssemblyProduct("Council")]
partial class Desktop:Form {
 static System.Diagnostics.Stopwatch startup=System.Diagnostics.Stopwatch.StartNew();
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 static bool test=Environment.GetCommandLineArgs().Contains("--check");
 static string folder=test?Path.Combine(Path.GetTempPath(),"CouncilTest"+Guid.NewGuid()):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CouncilDesktop");
 static string[] sites={"","https://chatgpt.com/","https://grok.com/","https://www.doubao.com/chat/","https://chat.deepseek.com/"};
 static string[] titles={"","ChatGPT","Grok","豆包","DeepSeek"};
 CoreWebView2Environment env;
 WebView2 ui=new WebView2{Dock=DockStyle.Fill};
 JavaScriptSerializer js=new JavaScriptSerializer{MaxJsonLength=16777216};
 System.Collections.Generic.Dictionary<string,string> originals=new System.Collections.Generic.Dictionary<string,string>();
 bool[] busy=new bool[5];
 public class Job{public string channel{get;set;} public string activation{get;set;} public bool direct{get;set;} public string model{get;set;} public string used;public string effort{get;set;} public string observedEffort;public string requested;public string thread{get;set;}public string scope{get;set;}public bool submitted;public bool firstSeen;public bool background{get;set;}public string action{get;set;} public string key{get;set;} public string content{get;set;} public int id{get;set;}}
 [STAThread] static void Main(){
 bool first;using(var mutex=new System.Threading.Mutex(true,test?"CouncilCheck"+Guid.NewGuid().ToString():"Local\\CouncilDesktop01",out first)){
 if(!first){MessageBox.Show("Council 已在运行，请先退出旧窗口再启动 2.0。");return;}
 Application.EnableVisualStyles();Application.Run(new Desktop());}}
 Desktop(){AutoScaleMode=AutoScaleMode.None;var bounds=Screen.PrimaryScreen.WorkingArea;double scale;using(var g=System.Drawing.Graphics.FromHwnd(IntPtr.Zero))scale=g.DpiX/96.0;Width=Math.Min(bounds.Width,(int)(1220*scale));Height=Math.Min(bounds.Height,(int)(840*scale));MinimumSize=new System.Drawing.Size(Math.Min(bounds.Width,(int)(820*scale)),Math.Min(bounds.Height,(int)(580*scale)));Text="Council 2.0.3";StartPosition=FormStartPosition.CenterScreen;Controls.Add(ui);Shown+=Start;}
 async void Start(object sender,EventArgs args){try{
 env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(folder,"Profile"));
 await ui.EnsureCoreWebView2Async(env);var core=ui.CoreWebView2;
 core.SetVirtualHostNameToFolderMapping("council.invalid",Path.Combine(root,"ui"),CoreWebView2HostResourceAccessKind.Deny);
 core.NavigationStarting+=(s,e)=>{if(e.Uri!="https://council.invalid/index.html")e.Cancel=true;};
 core.NewWindowRequested+=(s,e)=>{e.Handled=true;Uri u;if(Uri.TryCreate(e.Uri,UriKind.Absolute,out u)&&u.Scheme=="https")System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(u.AbsoluteUri){UseShellExecute=true});};
 core.DownloadStarting+=(s,e)=>{var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"Council");Directory.CreateDirectory(dir); e.ResultFilePath=Path.Combine(dir,"Council-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".txt");};
 if(!test)core.WebMessageReceived+=ReceiveJob;
 if(!test){
  bool minimized=false;
  Resize+=(o,e)=>{
   if(WindowState==FormWindowState.Minimized){minimized=true;return;}
   if(!minimized||!IsHandleCreated)return;
   minimized=false;
   BeginInvoke(new Action(()=>{if(ui.IsDisposed)return;ui.Visible=false;ui.Visible=true;ui.BringToFront();ui.Focus();ui.Refresh();}));
  };
  core.ProcessFailed+=(o,e)=>{if(e.ProcessFailedKind==CoreWebView2ProcessFailedKind.RenderProcessExited&&!IsDisposed)core.Reload();};
  var pulse=new System.Windows.Forms.Timer{Interval=30000};
  pulse.Tick+=(o,e)=>{if(!IsDisposed)Push(new{type="tick"});};
  FormClosed+=(o,e)=>pulse.Dispose();pulse.Start();
 }
 if(test)core.NavigationCompleted+=async (s,e)=>{try{long startupMs=startup.ElapsedMilliseconds;var v=await core.ExecuteScriptAsync("document.querySelectorAll('#list button').length");var adapter=File.ReadAllText(Path.Combine(root,"src","web.js"));var check=File.ReadAllText(Path.Combine(root,"src","check.js"));var verified=await core.ExecuteScriptAsync("const adapter=("+adapter+");"+check);
 var switchMs=await core.ExecuteScriptAsync("window.switchMs");
 var fake=Export(new Job{id=5,content="sample"});if(ReadText(fake)!="sample")throw new Exception("export");CheckOffice();Snapshot("sample");if(Snapshot(null)!="sample")throw new Exception("backup");
 var ratio=await core.ExecuteScriptAsync("window.devicePixelRatio");
 var scale=await core.ExecuteScriptAsync("innerWidth");
 var active=Application.OpenForms.Count;bool popped=false;Application.Idle+=(o,a)=>{if(Application.OpenForms.Count>active)popped=true;};
 CheckApi();var wanted=new[]{"Auto","Auto","专家","深度思考"};var jobs=new[]{1,2,3,4}.Select(id=>new Job{id=id,model=wanted[id-1],action="send",content="都上线了吗？",key=id.ToString()}).ToArray();var results=await Task.WhenAll(jobs.Select(j=>ShowProvider(j)));
 var second=await Task.WhenAll(new[]{1,2,3,4}.Select(id=>ShowProvider(new Job{id=id,action="send",content="都上线了吗？",key="resume"+id,thread=jobs[id-1].thread})));
 if(!IsThread(3,"/chat/123456")||IsThread(3,"/chat/new")||IsThread(4,"https://example.com")||MeterLabel("剩余 58%")==""||MeterLabel("本轮消耗 12")!="")throw new Exception("validation");
 var modes=jobs.Select(j=>j.used).ToArray();var pass=modes.SequenceEqual(wanted)&&jobs.All(j=>IsThread(j.id,j.thread))&&second.SequenceEqual(results)&&results.SequenceEqual(new[]{"在的。","在的。","豆包在线。","我在。"})&&!popped&&active==Application.OpenForms.Count&&Controls.Count==1;
 File.WriteAllText(Path.Combine(Path.GetTempPath(),"council-check-result.txt"),js.Serialize(new{startupMs,switchMs,ratio,scale,verified,modes,results,second,popped,pass}));
 Environment.ExitCode=v!="7"?3:verified!="true"?5:pass?0:6;
 }catch(Exception ex){File.WriteAllText(Path.Combine(Path.GetTempPath(),"council-check-result.txt"),ex.ToString());Environment.ExitCode=7;}finally{Close();}};
 core.Navigate("https://council.invalid/index.html");
 }catch(Exception e){if(test){Environment.ExitCode=4;}else MessageBox.Show(e.Message);Close();}}
 static bool IsThread(int id,string path){
  if(string.IsNullOrEmpty(path)||path.Length>200)return false;
  var pattern=id<=2?@"^/c/[A-Za-z0-9_-]{6,}/?$":id==3?@"^/chat/[0-9]{5,}/?$":@"^/a/chat/s/[A-Za-z0-9_-]{6,}/?$";
  return System.Text.RegularExpressions.Regex.IsMatch(path,pattern);
 }
 async Task<string> ShowProvider(Job j){

 string site=sites[j.id],origin=new Uri(site).GetLeftPart(UriPartial.Authority);
 if((j.action=="send"||j.action=="apply")&&!String.IsNullOrEmpty(j.thread)){
  if(!IsThread(j.id,j.thread))throw new InvalidOperationException("网页对话地址未确认，未发送。请从接入中心重置当前会话连接");
  site=origin+j.thread;
 }
 if(j.action=="open"||j.action=="review"){
 string saved;if(j.action=="review"&&originals.TryGetValue(j.key,out saved)&&saved.StartsWith(origin+"/",StringComparison.Ordinal))site=saved;
 var f=new Form{Width=Math.Min(1250,Screen.PrimaryScreen.WorkingArea.Width),Height=Math.Min(980,Screen.PrimaryScreen.WorkingArea.Height),Text="Council · "+titles[j.id],StartPosition=FormStartPosition.CenterParent};
 var browser=new WebView2{Dock=DockStyle.Fill};f.Controls.Add(browser);f.Show(this);
 try{await browser.EnsureCoreWebView2Async(env);browser.CoreWebView2.Settings.IsWebMessageEnabled=false;var timer=new System.Windows.Forms.Timer{Interval=1700};bool reading=false;timer.Tick+=async (o,e)=>{if(reading||browser.IsDisposed)return;reading=true;try{var info=await ReadSite(browser.CoreWebView2,j,origin,"read");if(info!=null&&info.state!="等待官网")UpdateInfo(j,info);}catch{}finally{reading=false;}};f.FormClosed+=(o,e)=>{timer.Stop();timer.Dispose();};timer.Start();browser.CoreWebView2.Navigate(site);return "";}catch{f.Dispose();throw;}
 }
 var w=new WebView2{Visible=false,TabStop=false,Width=Math.Max(1000,ClientSize.Width),Height=Math.Max(740,ClientSize.Height)};
 try{
 Controls.Add(w);w.SendToBack();ui.BringToFront();w.Visible=true;var handle=w.Handle;
 await w.EnsureCoreWebView2Async(env);
 var core=w.CoreWebView2;core.Settings.IsWebMessageEnabled=false;
 core.Settings.AreDefaultScriptDialogsEnabled=false;
 core.ScriptDialogOpening+=(s,e)=>{};
 core.NewWindowRequested+=(s,e)=>{e.Handled=true;};
 core.PermissionRequested+=(s,e)=>{e.State=CoreWebView2PermissionState.Deny;};
 core.DownloadStarting+=(s,e)=>{e.Cancel=true;};
 core.Settings.AreBrowserAcceleratorKeysEnabled=false;
 if(test){
 origin="https://council.invalid";
 core.SetVirtualHostNameToFolderMapping("council.invalid",Path.Combine(root,"ui"),CoreWebView2HostResourceAccessKind.Deny);
 core.Navigate(origin+"/fixture.html?id="+j.id+(String.IsNullOrEmpty(j.thread)?"":"&resume=1"));
 }else core.Navigate(site);
 string script=File.ReadAllText(Path.Combine(root,"src","web.js"));
 string last="";int phase=0;long sentAt=0,changed=0;bool ready=false,waiting=false,quotaChecked=false;var clock=System.Diagnostics.Stopwatch.StartNew();
 while(clock.ElapsedMilliseconds<212000&&!w.IsDisposed){
 await Task.Delay(phase==2?(clock.ElapsedMilliseconds-sentAt<10000?350:800):clock.ElapsedMilliseconds<3000?150:450);
 if(w.IsDisposed)break;
 long now=clock.ElapsedMilliseconds;
 if(now>28000&&phase<2&&!String.IsNullOrEmpty(j.thread))throw new InvalidOperationException("网页原对话未就绪，未新建。请核对登录或重置当前会话连接");
 if(now>28000&&phase<2)throw new InvalidOperationException("网页未能自动发送，请在接入中心登录或手动转交");
 if(!core.Source.StartsWith(origin+"/",StringComparison.Ordinal)){last="";changed=now;continue;}
 if(!ready){
 ready=await Setup(core,j,origin);
 if(!ready){
 if(now<11000)continue;
 if(j.action=="scan"){var snap=await ReadSite(core,j,origin,"read");if(snap==null)throw new InvalidOperationException("网页未加载");UpdateInfo(j,snap);return "";}
 if(!string.IsNullOrEmpty(j.model))throw new InvalidOperationException("网页模式不可确认，未发送");
 ready=true;
 }
 if(j.action=="scan"||j.action=="apply")return "";
 }
 if(phase==1){
  var actual=await ReadSite(core,j,origin,"read");
  if(!String.IsNullOrEmpty(j.model)&&(actual==null||actual.model!=j.model))throw new InvalidOperationException("网页模式在发送前无法确认，已取消发送");
  j.used=actual==null?"":actual.model;
 }
 string raw=await core.ExecuteScriptAsync("("+script+")("+j.id+","+js.Serialize(origin)+","+js.Serialize(j.content)+","+phase+","+js.Serialize(j.thread??"")+")");
 string v=js.Deserialize<string>(raw);
 if(phase==0&&v=="filled"){phase=1;continue;}
 if(phase==1&&v!=null&&v.StartsWith("xy:")){await ClickPoint(core,v);v="sent";}
 if(phase==1&&v=="enter"){await core.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent",js.Serialize(new{type="keyDown",key="Enter",code="Enter",windowsVirtualKeyCode=13}));await core.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent",js.Serialize(new{type="keyUp",key="Enter",code="Enter",windowsVirtualKeyCode=13}));v="sent";}
 if(phase==1&&v=="sent"){j.submitted=true;Push(new{type="milestone",key=j.key,step="sent"});phase=2;sentAt=now;State(j,"等待回复");continue;}
 if(phase<2)continue;
 if(v=="__COUNCIL_INPUT_STILL_PRESENT__"){
 if(now-sentAt>11000)throw new InvalidOperationException("网页未清空输入框，未确认发出。请检查官网，不自动重试");
 continue;}
 if(!waiting&&now-sentAt>15000){waiting=true;State(j,"等待官网返回正文");}
 if(!String.IsNullOrEmpty(v)&&!j.firstSeen){j.firstSeen=true;Push(new{type="milestone",key=j.key,step="first"});}
 if(String.IsNullOrEmpty(v)||last!=v){last=v;changed=now;continue;}

 long stable=now-changed;if(stable<1400)continue;
 string end=await core.ExecuteScriptAsync("("+script+")("+j.id+","+js.Serialize(origin)+","+js.Serialize(j.content)+",3,"+js.Serialize(j.thread??"")+")");
 if(!quotaChecked){quotaChecked=true;if(j.submitted&&!test){try{var finalInfo=await ReadSite(w.CoreWebView2,j,origin,"read");if(finalInfo!=null&&!String.IsNullOrWhiteSpace(finalInfo.quota))UpdateInfo(j,finalInfo);}catch{}}}
 bool finished=js.Deserialize<string>(end)=="done";
 bool dangling=v.EndsWith("：")||v.EndsWith(":")||v.EndsWith("，")||v.EndsWith(",");
 if(js.Deserialize<string>(end)=="ack"&&stable>=2200){Remember(j,core.Source,origin);return v;}
 if(finished&&!dangling){Remember(j,core.Source,origin);return v;}
 if(stable>=(dangling?45000:20000)){
 Remember(j,core.Source,origin);
 return "[待核对]\n"+v;
 }
 }
 if(!w.IsDisposed)Remember(j,core.Source,origin);
 throw new InvalidOperationException("网页未能确认回复，请核对官网，避免重复发送");
 }finally{
 if(!w.IsDisposed){

  if(j.submitted&&String.IsNullOrEmpty(j.thread)){
   Uri u;
   j.thread=Uri.TryCreate(w.CoreWebView2.Source,UriKind.Absolute,out u)&&u.GetLeftPart(UriPartial.Authority)==origin&&IsThread(j.id,u.AbsolutePath)?u.AbsolutePath:"unbound";
  }
  w.Dispose();
 }
 }
 }
 void Remember(Job j,string url,string origin){if(url.StartsWith(origin+"/",StringComparison.Ordinal)&&originals.Count<200)originals[j.key]=url;
 }
}




