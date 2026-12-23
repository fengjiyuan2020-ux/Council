using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
partial class Desktop{
 public class SiteInfo{public System.Collections.Generic.Dictionary<string,string[]> levels{get;set;} public System.Collections.Generic.Dictionary<string,string> labels{get;set;} public string state{get;set;} public string model{get;set;} public string[] choices{get;set;} public string quota{get;set;}}
 void Push(object d){if(!IsDisposed&&ui.CoreWebView2!=null)ui.CoreWebView2.PostWebMessageAsJson(js.Serialize(d));}
 void State(Job j,string state){Push(new{type="status",channel=j.channel,id=j.id,key=j.key,state});}
 void UpdateInfo(Job j,SiteInfo x){if(x!=null)Push(new{type="profile",channel=j.channel,action=j.action,id=j.id,key=j.key,info=x});}
 async Task<SiteInfo> ReadSite(CoreWebView2 core,Job j,string origin,string mode){
 var script=File.ReadAllText(Path.Combine(root,"src","site.js"));
 var value=await core.ExecuteScriptAsync("("+script+")("+j.id+","+js.Serialize(origin)+","+js.Serialize(j.model??"")+","+js.Serialize(mode)+")");
 return js.Deserialize<SiteInfo>(value);
 }
 async Task<bool> Setup(CoreWebView2 core,Job j,string origin){
 var info=await ReadSite(core,j,origin,"read");
 if(info==null||string.IsNullOrEmpty(info.model)){
 if(info!=null&&info.state=="待登录"&&j.action=="apply")throw new InvalidOperationException("网页未登录，不能切换模式");
 if(info!=null&&info.state=="待登录"&&j.action=="scan"){UpdateInfo(j,info);return true;}
 return false;
 }
 bool change=!string.IsNullOrEmpty(j.model)&&j.model!=info.model;
 if((j.action=="scan"||change)&&j.id!=4){
 await ReadSite(core,j,origin,"menu");await Task.Delay(650);
 var options=await ReadSite(core,j,origin,"read");if(options!=null)info.choices=options.choices;
 }
 if(change){
 if(info.choices==null||!info.choices.Contains(j.model))throw new InvalidOperationException("网页无此可用模式，未发送。请重新检测或选跟随官网");
 await ReadSite(core,j,origin,"change");await Task.Delay(850);
 var selected=await ReadSite(core,j,origin,"read");
 if(selected==null||selected.model!=j.model)throw new InvalidOperationException("网页切换未确认，未发送。请在官网选择模式");
 info.model=selected.model;
 }
 if(j.action=="scan"&&j.id!=4)await ReadSite(core,j,origin,"close");
 if(j.action=="apply")info.state="官网模式已核对";
 j.used=info.model;UpdateInfo(j,info);return true;
 }
 readonly System.Collections.Generic.Dictionary<string,string> runningThreads=new System.Collections.Generic.Dictionary<string,string>();
 async void ReceiveJob(object sender,CoreWebView2WebMessageReceivedEventArgs args){
 if(args.Source!="https://council.invalid/index.html")return;
 Job j;try{j=js.Deserialize<Job>(args.WebMessageAsJson);}catch{return;}if(j==null)return;int id=j.id;
 if(new[]{"workspace","export","backup","restore","import"}.Contains(j.action)){await Local(j);return;}
 if(id<1||id>100000)return;
 if(new[]{"configureApi","deleteApi","web","plan"}.Contains(j.action)){BeginInvoke(new Action(()=>ConfigurePaid(j)));return;}
 if(j.channel=="api"){if(j.action=="send")await SendPaid(j);return;}
 if(j.channel!="web"&&!(j.channel=="plan"&&id==1)&&j.action=="send"){Report(j,"","未知通道，未发送");return;}
 if(j.action=="usage"&&id>=1&&id<=4){await DesktopUsage(id,j.background);return;}

 if(id<1||id>4)return;
 if(j.action=="open"||j.action=="review"){try{await ShowProvider(j);}catch{State(j,"无法打开官网");}return;}
 if(!new[]{"send","scan","connect","forget","apply"}.Contains(j.action)||id>1&&(j.action=="connect"||j.action=="forget"))return;
 if(busy[id]&&j.action=="send"){State(j,"排队中");for(int i=0;i<900&&busy[id]&&!IsDisposed;i++)await Task.Delay(250);if(IsDisposed)return;} if(busy[id]){if(j.action=="send")Report(j,"","排队超时，未发送");else State(j,"正在处理，请稍候");return;}
 string route=id+":"+j.scope;
 if(j.action=="send"&&j.channel=="web"&&!String.IsNullOrEmpty(j.scope)&&String.IsNullOrEmpty(j.thread)&&runningThreads.ContainsKey(route))j.thread=runningThreads[route];
 busy[id]=true;var elapsed=System.Diagnostics.Stopwatch.StartNew();
 try{
 State(j,j.action=="send"?"正在发送":"正在检查");
 string answer="";
 if(id==1&&(j.channel=="plan"||j.action=="connect"||j.action=="forget")){
 answer=await Task.Run(()=>Probe.RunJob(j.action,j.model,j.content,j.background,j.effort));
 j.used=Probe.Confirmed;j.observedEffort=Probe.ActualLevel;j.requested=Probe.Current;
 UpdateInfo(j,new SiteInfo{state=j.action=="forget"?"本机已退出":j.action=="apply"?"账号支持 · 待回复验证":"已授权",model=Probe.Confirmed,levels=Probe.Levels,labels=Probe.Labels,choices=Probe.Choices,quota=Probe.Usage});
 }else answer=await ShowProvider(j);
 if(j.action=="send"){
 if(String.IsNullOrWhiteSpace(answer))throw new Exception();
 Report(j,answer,"");}
 }catch(Exception e){
 string err=id==1&&j.channel=="plan"?(Probe.LastError!=""?Probe.LastError:e is InvalidOperationException&&(e.Message=="请先连接 ChatGPT"||e.Message.EndsWith("未发送"))?e.Message:"ChatGPT 请求中断，请检查授权或网络。未自动重发"):
 e is InvalidOperationException&&e.Message.StartsWith("网页")?e.Message:"网页连接异常，请检查官网。未自动重发";
 if(j.action=="send")Report(j,"",err);else State(j,err);
 }finally{
 if(j.submitted&&j.channel=="web"&&!String.IsNullOrEmpty(j.scope)&&!String.IsNullOrEmpty(j.thread))runningThreads[route]=j.thread;
 busy[id]=false;Push(new{type="timing",channel=j.channel,id,key=j.key,action=j.action,ms=elapsed.ElapsedMilliseconds});}
 }
 void Report(Job j,string text,string error){Push(new{key=j.key,id=j.id,text,error,channel=j.channel,model=String.IsNullOrEmpty(error)?j.used:null,effort=j.observedEffort,requested=j.requested??j.model,requestedEffort=j.effort,thread=j.thread});}
 async Task ClickPoint(CoreWebView2 core,string value){
 var pair=value.Substring(3).Split(',');
 int x=int.Parse(pair[0]),y=int.Parse(pair[1]);
 foreach(string t in new[]{"mousePressed","mouseReleased"})await core.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent",js.Serialize(new{type=t,x,y,button="left",clickCount=1}));
 }
}
