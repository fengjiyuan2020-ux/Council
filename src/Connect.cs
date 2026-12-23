using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
partial class Desktop{
 public class SiteInfo{public string state{get;set;} public string model{get;set;} public string[] choices{get;set;} public string quota{get;set;}}
 void Push(object d){if(!IsDisposed&&ui.CoreWebView2!=null)ui.CoreWebView2.PostWebMessageAsJson(js.Serialize(d));}
 void State(Job j,string state){Push(new{type="status",id=j.id,key=j.key,state});}
 void UpdateInfo(Job j,SiteInfo x){if(x!=null)Push(new{type="profile",id=j.id,key=j.key,info=x});}
 async Task<SiteInfo> ReadSite(CoreWebView2 core,Job j,string origin,string mode){
 var script=File.ReadAllText(Path.Combine(root,"src","site.js"));
 var value=await core.ExecuteScriptAsync("("+script+")("+j.id+","+js.Serialize(origin)+","+js.Serialize(j.model??"")+","+js.Serialize(mode)+")");
 return js.Deserialize<SiteInfo>(value);
 }
 async Task<bool> Setup(CoreWebView2 core,Job j,string origin){
 var info=await ReadSite(core,j,origin,"read");
 if(info==null||string.IsNullOrEmpty(info.model)){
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
 j.used=info.model;UpdateInfo(j,info);return true;
 }
 async void ReceiveJob(object sender,CoreWebView2WebMessageReceivedEventArgs args){
 if(args.Source!="https://council.invalid/index.html")return;
 Job j=js.Deserialize<Job>(args.WebMessageAsJson);int id=j.id;
 if(id<1||id>4)return;
 if((j.action=="open"||j.action=="review")&&id>1){try{await ShowProvider(j);}catch{State(j,"无法打开官网");}return;}
 if(!new[]{"send","scan","connect","forget"}.Contains(j.action)||id>1&&(j.action=="connect"||j.action=="forget"))return;
 if(busy[id]){if(j.action=="send")Report(j,"","成员忙碌，本条未发送");else State(j,"正在处理，请稍候");return;}
 busy[id]=true;
 try{
 State(j,j.action=="send"?"正在发送":"正在检查");
 string answer="";
 if(id==1){
 answer=await Task.Run(()=>Probe.RunJob(j.action,j.model,j.content));
 j.used=Probe.Current;
 UpdateInfo(j,new SiteInfo{state=j.action=="forget"?"本机已退出":"已授权",model=Probe.Current,choices=Probe.Choices,quota=Probe.Usage});
 }else answer=await ShowProvider(j);
 if(j.action=="send"){
 if(String.IsNullOrWhiteSpace(answer))throw new Exception();
 Report(j,answer,"");}
 }catch(Exception e){
 string err=id==1?(Probe.LastError!=""?Probe.LastError:e.Message=="请先连接 ChatGPT"?e.Message:"ChatGPT 请求中断，请检查授权或网络。未自动重发"):
 e is InvalidOperationException&&e.Message.StartsWith("网页")?e.Message:"网页连接异常，请检查官网。未自动重发";
 if(j.action=="send")Report(j,"",err);else State(j,err);
 }finally{busy[id]=false;}
 }
 void Report(Job j,string text,string error){Push(new{key=j.key,id=j.id,text,error,model=j.used});}
 async Task ClickPoint(CoreWebView2 core,string value){
 var pair=value.Substring(3).Split(',');
 int x=int.Parse(pair[0]),y=int.Parse(pair[1]);
 foreach(string t in new[]{"mousePressed","mouseReleased"})await core.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent",js.Serialize(new{type=t,x,y,button="left",clickCount=1}));
 }
}
