using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using Obj=System.Collections.Generic.Dictionary<string,object>;
partial class Probe {
 public static string[] Choices=new string[0];
 public static string Current="",Usage="",LastError="";
 static string access,refresh,client;
 static DateTime until;
 static string Cache=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CouncilDesktop","session.bin");
 static byte[] Seal(byte[] b){return ProtectedData.Protect(b,null,DataProtectionScope.CurrentUser);}
 static byte[] Unseal(byte[] b){return ProtectedData.Unprotect(b,null,DataProtectionScope.CurrentUser);}
 static void Save(){
 Directory.CreateDirectory(Path.GetDirectoryName(Cache));
 var bytes=Seal(Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(new {access,refresh,client,ticks=until.Ticks})));
 File.WriteAllBytes(Cache+".tmp",bytes);
 if(File.Exists(Cache))File.Replace(Cache+".tmp",Cache,null);else File.Move(Cache+".tmp",Cache);
 }
 static void Load(){
 if(access!=null||!File.Exists(Cache))return;
 var d=Parse(Encoding.UTF8.GetString(Unseal(File.ReadAllBytes(Cache))));
 client=Field(d,"client");refresh=d["refresh"] as string;until=new DateTime(Convert.ToInt64(d["ticks"]),DateTimeKind.Utc);access=Field(d,"access");
 }
 public static void Forget(){access=refresh=client=null;Choices=new string[0];Current=Usage="";if(File.Exists(Cache))File.Delete(Cache);}
 static void Accept(Obj d,string id){
 if(d.ContainsKey("scope"))Require(HasPermission(d));
 var token=Field(d,"access_token");
 if(d.ContainsKey("refresh_token"))refresh=Field(d,"refresh_token");
 until=DateTime.UtcNow.AddSeconds(d.ContainsKey("expires_in")?Convert.ToDouble(d["expires_in"]):900);
 client=id;access=token;Save();
 }
 static void Ready(bool interactive){
 ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
 Load();
 if(access!=null&&until<DateTime.UtcNow.AddMinutes(2)){
 if(String.IsNullOrEmpty(refresh))Forget();
 else{
 var body=new FormUrlEncodedContent(new Dictionary<string,string>{{"grant_type","refresh_token"},{"client_id",client},{"refresh_token",refresh},{"resource",Api}});
 var d=Parse(Send(Auth+"/api/accounts/oauth/token",body));Accept(d,client);
 }}
 if(access==null){if(!interactive)throw new InvalidOperationException("请先连接 ChatGPT");Login();}
 }
 public static string RunJob(string action,string model,string prompt){
 LastError="";
 if(action=="forget"){Forget();return "";}
 Ready(action=="send"||action=="connect");
 if(Choices.Length==0||action!="send"){
 Choices=Models(Parse(Send(Api+"/models",null,access)));Require(Choices.Length>0);}
 if(!String.IsNullOrEmpty(model)&&!Choices.Contains(model)&&action=="send")throw new InvalidOperationException("已选模型不可用，请刷新模型列表");
 Current=Choices.Contains(model)?model:Choices.FirstOrDefault(m=>m.Contains("mini"))??Choices[0];
 if(action!="send")return "";
 var payload=new JavaScriptSerializer().Serialize(new{model=Current,input=new[]{new{role="user",content=prompt}},store=false,stream=true});
 return Reply(Send(Api+"/responses",new StringContent(payload,Encoding.UTF8,"application/json"),access));
 }
 static void Status(HttpResponseMessage r,string url,string data){
 if(r.IsSuccessStatusCode)return;
 if((int)r.StatusCode==401){until=DateTime.MinValue;if(access!=null)Save();LastError="授权失效，下次将尝试续期。未自动重发";}
 else if(data.Contains("invalid_grant")&&url.StartsWith(Auth+"/")){Forget();LastError="授权已过期，请重新连接";}
 else if((int)r.StatusCode==429){LastError="请求受限，请检查套餐用量或稍后再试";}
 else LastError="请求未完成 HTTP "+(int)r.StatusCode+"，未自动重发";
 throw new InvalidDataException();
 }
 public static void Offline(){
 var tmp=Path.Combine(Path.GetTempPath(),"Council-"+Guid.NewGuid().ToString("N"),"session.bin");
 Cache=tmp;Accept(new Obj{{"access_token","test-access"},{"refresh_token","test-refresh"},{"expires_in",3600}},"test-client");
 Require(!Encoding.UTF8.GetString(File.ReadAllBytes(tmp)).Contains("test-access"));access=refresh=client=null;Load();Require(access=="test-access"&&client=="test-client"&&refresh=="test-refresh");
 Accept(new Obj{{"access_token","test-access2"},{"refresh_token","test-refresh2"},{"expires_in",3600}},client);
 access=refresh=null;Load();Require(refresh=="test-refresh2");
 try{Status(new HttpResponseMessage(HttpStatusCode.BadGateway),Api,"");}catch(InvalidDataException){}
 Require(access=="test-access2");Forget();Require(!File.Exists(tmp));Directory.Delete(Path.GetDirectoryName(tmp));
 }
}
