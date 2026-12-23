using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Obj=System.Collections.Generic.Dictionary<string,object>;
partial class Desktop{
 static readonly string[] endpoints={"","https://api.openai.com/v1/responses","https://api.x.ai/v1/responses","https://ark.cn-beijing.volces.com/api/v3/chat/completions","https://api.deepseek.com/chat/completions"};
 static readonly string[] providers={"","OpenAI","xAI","火山方舟","DeepSeek"};
 static readonly HttpClient paid=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(180)};
 public class Billing{public int vendor;public string model,secret,effort;}
 readonly Dictionary<int,string> enabled=new Dictionary<int,string>();
 readonly HashSet<int> sendingPaid=new HashSet<int>();
 static string KeyFile(int id){return Path.Combine(folder,"api-"+id+".bin");}
 static byte[] Salt(int id){return Encoding.UTF8.GetBytes("Council-API:"+id);}
 static Billing Credentials(int id){
  var bytes=ProtectedData.Unprotect(File.ReadAllBytes(KeyFile(id)),Salt(id),DataProtectionScope.CurrentUser);
  return new JavaScriptSerializer().Deserialize<Billing>(Encoding.UTF8.GetString(bytes));
 }
 static void StoreCredentials(int id,Billing b){
  Directory.CreateDirectory(folder);
  var path=KeyFile(id);var bytes=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(b));
  File.WriteAllBytes(path+".tmp",ProtectedData.Protect(bytes,Salt(id),DataProtectionScope.CurrentUser));
  if(File.Exists(path))File.Replace(path+".tmp",path,null);else File.Move(path+".tmp",path);
 }
 void ConfigurePaid(Job j){
  int id=j.id;
  try{
   if(sendingPaid.Contains(id)){Push(new{type="channelError",msg="请等本次 API 调用结束后再切换"});return;}
   if(j.action!="configureApi"){
    enabled.Remove(id);
    if(j.action=="deleteApi")File.Delete(KeyFile(id));
    Push(new{type="channel",id,channel=j.action=="plan"&&id==1?"plan":"web"});return;
   }
   Billing old=null;
   if(File.Exists(KeyFile(id)))try{old=Credentials(id);}catch{}
   using(var f=new Form{Text="Council · 独立计费 API",ClientSize=new System.Drawing.Size(496,402),AutoScroll=true,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,AutoScaleMode=AutoScaleMode.None}){
    var vendor=new ComboBox{Left=22,Top=17,Width=448,DropDownStyle=ComboBoxStyle.DropDownList,Enabled=id>4};
    vendor.Items.AddRange(providers.Skip(1).ToArray());vendor.SelectedIndex=id<=4?id-1:old==null?0:old.vendor-1;
    var host=new Label{Left=22,Top=51,Width=450,Height=30};
    var keyLabel=new Label{Left=22,Top=83,Width=448,Height=22};
    var key=new TextBox{Left=22,Top=107,Width=448,UseSystemPasswordChar=true,MaxLength=2048};
    var model=new TextBox{Left=22,Top=167,Width=448,MaxLength=150};
    var effort=new ComboBox{Left=150,Top=205,Width=320,DropDownStyle=ComboBoxStyle.DropDownList};
    effort.Items.AddRange(new string[]{"模型默认","low","medium","high","xhigh","max"});
    var hint=new Label{Left=22,Top=244,Width=450,Height=65,Text="消息及允许的上下文将发送给以上服务，可能按量收费。密钥用当前 Windows 用户加密保存。只在本次运行中启用，仅私聊、明确 @ 或手动派发可调用。"};
    var error=new Label{Left=22,Top=312,Width=450,Height=24,ForeColor=System.Drawing.Color.Firebrick};
    var cancel=new Button{Left=195,Top=347,Width=85,Height=32,Text="取消",DialogResult=DialogResult.Cancel};
    var ok=new Button{Left=290,Top=347,Width=180,Height=32,Text="保存并启用付费 API"};
    Action refresh=()=>{
     int v=vendor.SelectedIndex+1;bool same=old!=null&&old.vendor==v;
     host.Text=endpoints[v];keyLabel.Text=same?"API Key（已保存，留空沿用）":"API Key（仅在此窗口输入新密钥）";
     key.Clear();model.Text=same?old.model:"";effort.Enabled=v==1;
     effort.SelectedIndex=same&&v==1&&!String.IsNullOrEmpty(old.effort)?Math.Max(0,effort.Items.IndexOf(old.effort)):0;
    };
    vendor.SelectedIndexChanged+=(s,e)=>refresh();refresh();
    f.Controls.AddRange(new Control[]{vendor,host,keyLabel,key,new Label{Left=22,Top=143,Width=448,Text="API 模型 ID（火山方舟可填推理接入点 ID）"},model,new Label{Left=22,Top=209,Width=125,Text="OpenAI 推理强度"},effort,hint,error,cancel,ok});
    f.CancelButton=cancel;
    ok.Click+=(s,e)=>{
     int v=vendor.SelectedIndex+1;string secret=key.Text.Trim(),slug=model.Text.Trim();
     if(secret==""&&old!=null&&v==old.vendor)secret=old.secret;
     if(!Regex.IsMatch(secret,@"^[!-~]{8,2048}$")){error.Text="请填写有效密钥";return;}
     if(!Regex.IsMatch(slug,@"^[\w.:-]{1,150}$")||slug.StartsWith("sk-",StringComparison.OrdinalIgnoreCase)||slug==secret){error.Text="请填写模型或接入点 ID，请勿在此处填写密钥";return;}
     var bill=new Billing{vendor=v,secret=secret,model=slug,effort=v==1&&effort.SelectedIndex>0?effort.Text:""};
     try{StoreCredentials(id,bill);}catch{error.Text="保存失败，未切换";return;}
     key.Clear();enabled[id]=Guid.NewGuid().ToString("N");
     Push(new{type="channel",id,channel="api",token=enabled[id],model=slug,effort=bill.effort,provider=providers[v]});
     f.Close();
    };
    using(var g=CreateGraphics()){float factor=g.DpiX/96f;f.Scale(new System.Drawing.SizeF(factor,factor));}
    var available=Screen.FromControl(this).WorkingArea;
    f.Width=Math.Min(f.Width,available.Width);f.Height=Math.Min(f.Height,available.Height);
    f.ShowDialog(this);
   }
  }catch{Push(new{type="channelError",msg="API 设置操作未完成，请检查本机权限"});}
 }
 static string PaidBody(Billing b,string content){
  var data=new Obj{{"model",b.model},{"stream",false}};
  if(b.vendor<3){
   data["input"]=content;data["store"]=false;
   if(b.vendor==1&&!String.IsNullOrEmpty(b.effort))data["reasoning"]=new{effort=b.effort};
  }else data["messages"]=new[]{new{role="user",content}};
  return new JavaScriptSerializer().Serialize(data);
 }
 static string Val(Obj o,string k){object x;return o!=null&&o.TryGetValue(k,out x)?x as string:null;}
 static IEnumerable<Obj> Items(Obj o,string k){
  object x;if(o!=null&&o.TryGetValue(k,out x)&&x is System.Collections.IList)return ((System.Collections.IList)x).OfType<Obj>();
  return new Obj[0];
 }
 static string PaidText(Job j,string json,int vendor){
  var o=new JavaScriptSerializer{MaxJsonLength=8388608}.Deserialize<Obj>(json);string text="";
  j.used=Val(o,"model");
  if(vendor<3){
   if(Val(o,"status")!="completed")throw new InvalidDataException();
   object reason;if(o.TryGetValue("reasoning",out reason))j.observedEffort=Val(reason as Obj,"effort");
   text=String.Join("\n",Items(o,"output").Where(m=>Val(m,"type")=="message").SelectMany(m=>Items(m,"content")).Where(p=>Val(p,"type")=="output_text").Select(p=>Val(p,"text")));
  }else{
   var first=Items(o,"choices").First();
   if(Val(first,"finish_reason")!="stop")throw new InvalidDataException();
   text=Val(first["message"] as Obj,"content");
  }
  if(String.IsNullOrWhiteSpace(text))throw new InvalidDataException();
  return text;
 }
 bool MayBill(Job j){
  string token;return j.action=="send"&&j.channel=="api"&&j.direct&&!j.background&&enabled.TryGetValue(j.id,out token)&&token==j.activation;
 }
 async Task SendPaid(Job j){
  if(!MayBill(j)){Report(j,"","API 未手动启用或非直接派发，未发送");return;}
  if(!sendingPaid.Add(j.id)){Report(j,"","上一次 API 仍在执行，未重复发送");return;}
  try{
   var b=Credentials(j.id);
   if(b.vendor<1||b.vendor>4||j.id<=4&&j.id!=b.vendor||b.model!=j.model||b.effort!=(j.effort??""))throw new InvalidDataException();
   using(var req=new HttpRequestMessage(HttpMethod.Post,endpoints[b.vendor])){
    req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",b.secret);
    req.Content=new StringContent(PaidBody(b,j.content),Encoding.UTF8,"application/json");
    State(j,"API 请求中 · 可能计费");
    using(var res=await paid.SendAsync(req)){
     if(!res.IsSuccessStatusCode){Report(j,"","API 返回 HTTP "+(int)res.StatusCode+"，请检查密钥、模型与额度。未重试");return;}
     Report(j,PaidText(j,await res.Content.ReadAsStringAsync(),b.vendor),"");
    }
   }
  }catch{Report(j,"","API 请求或回复未确认，未重试。请先查看服务商用量");}
  finally{sendingPaid.Remove(j.id);}
 }

 void CheckApi(){
  if(!test)throw new Exception();
  var j=new Job{id=4,action="send",channel="api",activation="dummy",direct=true};
  if(MayBill(j))throw new Exception("auto billing");
  enabled[4]="dummy";
  if(!MayBill(j))throw new Exception("explicit");
  j.background=true;if(MayBill(j))throw new Exception("timer");
  j.background=false;j.direct=false;if(MayBill(j))throw new Exception("relay");
  enabled.Clear();
  var serializer=new JavaScriptSerializer();
  for(int i=1;i<=4;i++){
   var b=new Billing{vendor=i,secret="test-secret-value",model="test-model",effort=i==1?"low":""};
   StoreCredentials(i,b);
   if(Credentials(i).secret!=b.secret||Encoding.UTF8.GetString(File.ReadAllBytes(KeyFile(i))).Contains(b.secret))throw new Exception("storage");
   var json=PaidBody(b,"hello");
   if(json.Contains(b.secret)||!json.Contains(i<3?"input":"messages")||!json.Contains(b.model))throw new Exception("body");
   var sample=i<3?serializer.Serialize(new{model=b.model,status="completed",output=new[]{new{type="message",content=new[]{new{type="output_text",text="OK"}}}}}):serializer.Serialize(new{model=b.model,choices=new[]{new{finish_reason="stop",message=new{content="OK"}}}});
   if(PaidText(j,sample,i)!="OK"||j.used!=b.model)throw new Exception("reply");
   File.Delete(KeyFile(i));
  }
 }
}