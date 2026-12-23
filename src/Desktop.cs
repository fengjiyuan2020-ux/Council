using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
partial class Desktop:Form {
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 static bool test=Environment.GetCommandLineArgs().Contains("--check");
 static string folder=test?Path.Combine(Path.GetTempPath(),"CouncilTest"+Guid.NewGuid()):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CouncilDesktop");
 static string[] sites={"","","https://grok.com/","https://www.doubao.com/chat/","https://chat.deepseek.com/"};
 static string[] titles={"","ChatGPT","Grok","豆包","DeepSeek"};
 CoreWebView2Environment env;
 WebView2 ui=new WebView2{Dock=DockStyle.Fill};
 JavaScriptSerializer js=new JavaScriptSerializer();
 System.Collections.Generic.Dictionary<string,string> originals=new System.Collections.Generic.Dictionary<string,string>();
 bool[] busy=new bool[5];
 public class Job{public string model{get;set;} public string used;public string action{get;set;} public string key{get;set;} public string content{get;set;} public int id{get;set;}}
 [STAThread] static void Main(){
 bool first;using(var mutex=new System.Threading.Mutex(true,"Local\\CouncilDesktop01",out first)){
 if(!first){MessageBox.Show("Council 已在运行");return;}
 Application.EnableVisualStyles();Application.Run(new Desktop());}}
 Desktop(){AutoScaleMode=AutoScaleMode.None;var bounds=Screen.PrimaryScreen.WorkingArea;double scale;using(var g=System.Drawing.Graphics.FromHwnd(IntPtr.Zero))scale=g.DpiX/96.0;Width=Math.Min(bounds.Width,(int)(1220*scale));Height=Math.Min(bounds.Height,(int)(840*scale));MinimumSize=new System.Drawing.Size(Math.Min(bounds.Width,(int)(820*scale)),Math.Min(bounds.Height,(int)(580*scale)));Text="Council 1.0";StartPosition=FormStartPosition.CenterScreen;Controls.Add(ui);Shown+=Start;}
 async void Start(object sender,EventArgs args){try{
 env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(folder,"Profile"));
 await ui.EnsureCoreWebView2Async(env);var core=ui.CoreWebView2;
 core.SetVirtualHostNameToFolderMapping("council.invalid",Path.Combine(root,"ui"),CoreWebView2HostResourceAccessKind.Deny);
 core.NavigationStarting+=(s,e)=>{if(e.Uri!="https://council.invalid/index.html")e.Cancel=true;};
 core.NewWindowRequested+=(s,e)=>{e.Handled=true;Uri u;if(Uri.TryCreate(e.Uri,UriKind.Absolute,out u)&&u.Scheme=="https")System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(u.AbsoluteUri){UseShellExecute=true});};
 core.DownloadStarting+=(s,e)=>{var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"Council");Directory.CreateDirectory(dir); e.ResultFilePath=Path.Combine(dir,"Council-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".txt");};
 core.WebMessageReceived+=ReceiveJob;
 if(test)core.NavigationCompleted+=async (s,e)=>{try{var v=await core.ExecuteScriptAsync("document.querySelectorAll('#list button').length");var adapter=File.ReadAllText(Path.Combine(root,"src","web.js"));var check=File.ReadAllText(Path.Combine(root,"src","check.js"));var verified=await core.ExecuteScriptAsync("const adapter=("+adapter+");"+check);
 var ratio=await core.ExecuteScriptAsync("window.devicePixelRatio");
 var scale=await core.ExecuteScriptAsync("innerWidth");
 var active=Application.OpenForms.Count;bool popped=false;Application.Idle+=(o,a)=>{if(Application.OpenForms.Count>active)popped=true;};
 var results=await Task.WhenAll(new[]{2,3,4}.Select(id=>ShowProvider(new Job{id=id,action="send",content="都上线了吗？",key=id.ToString()})));
 var pass=results.SequenceEqual(new[]{"在的。","豆包在线。","我在。"})&&!popped&&active==Application.OpenForms.Count&&Controls.Count==1;
 File.WriteAllText(Path.Combine(Path.GetTempPath(),"council-check-result.txt"),js.Serialize(new{ratio,scale,verified,results,popped,pass}));
 Environment.ExitCode=v!="7"?3:verified!="true"?5:pass?0:6;
 }catch(Exception ex){File.WriteAllText(Path.Combine(Path.GetTempPath(),"council-check-result.txt"),ex.ToString());Environment.ExitCode=7;}finally{Close();}};
 core.Navigate("https://council.invalid/index.html");
 }catch(Exception e){if(test){Environment.ExitCode=4;}else MessageBox.Show(e.Message);Close();}}
 async Task<string> ShowProvider(Job j){

 string site=sites[j.id],origin=new Uri(site).GetLeftPart(UriPartial.Authority);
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
 core.Navigate(origin+"/fixture.html?id="+j.id);
 }else core.Navigate(site);
 string script=File.ReadAllText(Path.Combine(root,"src","web.js"));
 string last="";int count=0,phase=0,sentAt=0;bool ready=false;
 await Task.Delay(2200);
 for(int i=0;i<210&&!w.IsDisposed;i++){
 await Task.Delay(1000);
 if(w.IsDisposed)break;
 if(i>25&&phase<2)throw new InvalidOperationException("网页未能自动发送，请在接入中心登录或手动转交");
 if(!core.Source.StartsWith(origin+"/",StringComparison.Ordinal)){last="";count=0;continue;}
 if(!ready&&!test){
 ready=await Setup(core,j,origin);
 if(!ready){
 if(i<9)continue;
 if(j.action=="scan"){var snap=await ReadSite(core,j,origin,"read");if(snap==null)throw new InvalidOperationException("网页未加载");UpdateInfo(j,snap);return "";}
 if(!string.IsNullOrEmpty(j.model))throw new InvalidOperationException("网页模式不可确认，未发送");
 ready=true;
 }
 if(j.action=="scan")return "";
 }
 string raw=await core.ExecuteScriptAsync("("+script+")("+j.id+","+js.Serialize(origin)+","+js.Serialize(j.content)+","+phase+")");
 string v=js.Deserialize<string>(raw);
 if(phase==0&&v=="filled"){phase=1;continue;}
 if(phase==1&&v!=null&&v.StartsWith("xy:")){await ClickPoint(core,v);v="sent";}
 if(phase==1&&v=="enter"){await core.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent",js.Serialize(new{type="keyDown",key="Enter",code="Enter",windowsVirtualKeyCode=13}));await core.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent",js.Serialize(new{type="keyUp",key="Enter",code="Enter",windowsVirtualKeyCode=13}));v="sent";}
 if(phase==1&&v=="sent"){phase=2;sentAt=i;State(j,"等待回复");continue;}
 if(phase<2)continue;
 if(v=="__COUNCIL_INPUT_STILL_PRESENT__"){
 if(i-sentAt>10)throw new InvalidOperationException("网页未清空输入框，未确认发出。请检查官网，不自动重试");
 continue;}
 if(i-sentAt==15)State(j,"等待官网返回正文");
 if(String.IsNullOrEmpty(v)||last!=v){last=v;count=0;continue;}
 
 count++;
 if(count<3)continue;
 string end=await core.ExecuteScriptAsync("("+script+")("+j.id+","+js.Serialize(origin)+","+js.Serialize(j.content)+",3)");
 bool finished=js.Deserialize<string>(end)=="done";
 bool dangling=v.EndsWith("：")||v.EndsWith(":")||v.EndsWith("，")||v.EndsWith(",");
 if(js.Deserialize<string>(end)=="ack"&&count>=7){return v;}
 if(finished&&!dangling){return v;}
 if(count>=(dangling?45:20)){
 Remember(j,core.Source,origin);
 return "[待核对]\n"+v;
 }
 }
 if(!w.IsDisposed)Remember(j,core.Source,origin);
 throw new InvalidOperationException("网页未能确认回复，请核对官网，避免重复发送");
 }finally{if(!w.IsDisposed)w.Dispose();}
 }
 void Remember(Job j,string url,string origin){if(url.StartsWith(origin+"/",StringComparison.Ordinal)&&originals.Count<200)originals[j.key]=url;
 }
}




