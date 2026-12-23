using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Web;
using System.Web.Script.Serialization;
using Obj=System.Collections.Generic.Dictionary<string,object>;
partial class Probe{
 const string Auth="https://auth.openai.com",Api="https://api.openai.com/v1",Scope="chatgpt.tokens.use.direct";
 static HttpClient http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(180)};
 static string stage="初始化";
 static void Require(bool x){if(!x)throw new InvalidDataException();}
 static Obj Parse(string s){return new JavaScriptSerializer().Deserialize<Obj>(s);}
 static Obj[] Rows(Obj document,string name){
 object raw;
 if(!document.TryGetValue(name,out raw)||!(raw is System.Collections.IList)) throw new InvalidDataException();
 return ((System.Collections.IList)raw).Cast<object>().Select(item=>{var row=item as Obj;Require(row!=null);return row;}).ToArray();
 }
 static string[] Models(Obj document){
 return Rows(document,"models").Where(m=>m.ContainsKey("visibility")&&m["visibility"] as string=="list"&&m.ContainsKey("slug")).Select(m=>m["slug"] as string).Where(m=>!String.IsNullOrWhiteSpace(m)).ToArray();
 }
 static void CheckCollections(){
 var sample=Parse("{\"keys\":[{\"kid\":\"test\"}],\"models\":[{\"visibility\":\"list\",\"slug\":\"sample\"},{\"visibility\":\"hidden\",\"slug\":\"other\"}]}");
 Require((string)Rows(sample,"keys").Single()["kid"]=="test");
 Require(Models(sample).Single()=="sample");
 Require(Rows(new Obj{{"keys",new object[]{new Obj()}}},"keys").Length==1);
 foreach(var bad in new[]{"{}","{\"keys\":null}","{\"keys\":\"bad\"}","{\"keys\":[1]}"}){bool failed=false;try{Rows(Parse(bad),"keys");}catch(InvalidDataException){failed=true;}Require(failed);}
 Console.WriteLine("KEYS / MODELS / INVALID INPUT PASS");
 }
 static string Enc(byte[] a){return Convert.ToBase64String(a).TrimEnd('=').Replace('+','-').Replace('/','_');}
 static byte[] Dec(string s){return Convert.FromBase64String(s.Replace('-','+').Replace('_','/').PadRight((s.Length+3)/4*4,'='));}
 static string Rand(){byte[] a=new byte[32];using(var r=RandomNumberGenerator.Create())r.GetBytes(a);return Enc(a);}
 static string Send(string url,HttpContent body=null,string token=null){
 using(var m=new HttpRequestMessage(body==null?HttpMethod.Get:HttpMethod.Post,url)){
 if(token!=null){Require(url.StartsWith(Api+"/"));m.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",token);}
 m.Content=body;
 using(var res=http.SendAsync(m).GetAwaiter().GetResult()){string data=res.Content.ReadAsStringAsync().GetAwaiter().GetResult();Status(res,url,data);return data;}
 }}
 static string Hash(string v){using(var sha=SHA256.Create())return Enc(sha.ComputeHash(Encoding.ASCII.GetBytes(v)));}
 static string Field(Obj o,string k){
 object x;
 if(!o.TryGetValue(k,out x)||String.IsNullOrWhiteSpace(x as string)){stage+=" / "+k+" 格式异常";throw new InvalidDataException();}
 return (string)x;
 }
 static string[] Values(Obj o,string k){
 object x;
 if(!o.TryGetValue(k,out x))throw new InvalidDataException();
 if(x is string)return new[]{Field(o,k)};
 Require(x is System.Collections.IList);
 var values=((System.Collections.IList)x).Cast<object>().Select(v=>v as string).ToArray();
 Require(values.Length>0&&values.All(v=>!String.IsNullOrWhiteSpace(v)));return values;
 }
 static void CheckClaims(Obj c,string id,string nonce){
 stage="验证签发方与账号";Require(Field(c,"iss")==Auth);Field(c,"sub");
 stage="验证客户端标识 aud";var a=Values(c,"aud");Require(a.Length==1&&a[0]==id);
 if(c.ContainsKey("azp"))Require(Field(c,"azp")==id);
 stage="验证授权随机值";Require(Field(c,"nonce")==nonce);
 stage="验证身份有效期";object exp=c["exp"];Require(exp is int||exp is long);Require(Convert.ToInt64(exp)>(DateTime.UtcNow-new DateTime(1970,1,1)).TotalSeconds);
 }
 static bool HasPermission(Obj data){
 var items=Values(data,"scope");
 if(data["scope"] is string)return Granted(items[0]);
 return items.Contains(Scope);
 }
 static void Verify(string jwt,string id,string nonce,Obj keys){
 var p=jwt.Split('.');Require(p.Length==3);
 stage="验证签名算法";var head=Parse(Encoding.UTF8.GetString(Dec(p[0])));Require(Field(head,"alg")=="RS256");
 stage="选择身份公钥";string kid=Field(head,"kid");var key=Rows(keys,"keys").Single(k=>k.ContainsKey("kid")&&k["kid"] as string==kid&&k["kty"] as string=="RSA");
 using(var rsa=new RSACryptoServiceProvider(new CspParameters(24))){rsa.PersistKeyInCsp=false;
 rsa.ImportParameters(new RSAParameters{Exponent=Dec(Field(key,"e")),Modulus=Dec(Field(key,"n"))});
 stage="验证身份签名";Require(rsa.VerifyData(Encoding.ASCII.GetBytes(p[0]+"."+p[1]),CryptoConfig.MapNameToOID("SHA256"),Dec(p[2])));}
 var c=Parse(Encoding.UTF8.GetString(Dec(p[1])));
 CheckClaims(c,id,nonce);
 }
 static string Reply(string data){
 var text=new StringBuilder();
 foreach(string l in data.Split('\n')){if(!l.StartsWith("data:"))continue;string s=l.Substring(5).Trim();if(s=="[DONE]")break;var e=Parse(s);string t=(string)e["type"];
 if(t=="response.output_text.delta")text.Append((string)e["delta"]);
 if(t=="response.completed"){Receipt(e);Require(text.Length>0);return text.ToString().Trim();}
 if((t=="response.failed"||t=="error")&&s.Contains("usage_limit")){LastError="套餐或应用限额已到，请查看 ChatGPT 用量";Usage="已达限制";}Require(t!="response.failed"&&t!="response.incomplete"&&t!="error");}
 throw new InvalidDataException();}
 static bool Granted(string scope){return scope.Split(' ').Contains(Scope);}
 static void SignedTest(){
 using(var rsa=new RSACryptoServiceProvider(2048,new CspParameters(24))){
 rsa.PersistKeyInCsp=false;
 var pub=rsa.ExportParameters(false);
 var keys=new Obj{{"keys",new object[]{new Obj{{"kid","sample"},{"kty","RSA"},{"e",Enc(pub.Exponent)},{"n",Enc(pub.Modulus)}}}}};
 foreach(string aud in new[]{"\"client\"","[\"client\"]","[\"wrong\"]","[\"client\",\"other\"]"}){
 string payload="{\"iss\":\"https://auth.openai.com\",\"sub\":\"sample\",\"nonce\":\"one\",\"exp\":4102444800,\"aud\":"+aud+"}";
 string body=Enc(Encoding.UTF8.GetBytes("{\"kid\":\"sample\",\"alg\":\"RS256\"}"))+"."+Enc(Encoding.UTF8.GetBytes(payload));
 string jwt=body+"."+Enc(rsa.SignData(Encoding.ASCII.GetBytes(body),CryptoConfig.MapNameToOID("SHA256")));
 bool pass=true;try{Verify(jwt,"client","one",keys);}catch(InvalidDataException){pass=false;}
 Require(pass==(aud=="\"client\""||aud=="[\"client\"]"));
 Console.WriteLine("aud "+aud+" / "+(pass?"accepted":"rejected"));
 if(pass){bool rejected=false;try{Verify(jwt,"client","wrong",keys);}catch(InvalidDataException){rejected=true;}Require(rejected);}
 }
 }}
 static void Login(){
 Console.WriteLine("Council v1.2");stage="OpenAI 身份服务";Console.WriteLine("1/4  检查官方端点（无推理）");
 var meta=Parse(Send(Auth+"/.well-known/openid-configuration"));
 Require((string)meta["issuer"]==Auth&&(string)meta["jwks_uri"]==Auth+"/.well-known/jwks.json");
 stage="读取身份签名公钥";var keys=Parse(Send((string)meta["jwks_uri"]));Require(Rows(keys,"keys").Length>0);
 stage="模型服务连通性";using(var resp=http.GetAsync(Api+"/models").Result)Require(resp.StatusCode==HttpStatusCode.Unauthorized||resp.IsSuccessStatusCode);
 Console.WriteLine("端点可达。");
 stage="账户授权";Console.WriteLine("2/4  使用系统浏览器授权 Council。仅在官方页面登录。");
 string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CouncilDesktop");
 Directory.CreateDirectory(dir);string path=Path.Combine(dir,"host.txt");
 if(!File.Exists(path))File.WriteAllText(path,Guid.NewGuid().ToString());
 string host="urn:uuid:"+Guid.Parse(File.ReadAllText(path));
 string idpath=Path.Combine(dir,"client.txt"),id=File.Exists(idpath)?File.ReadAllText(idpath):"dynamic_agent_client";
 string state=Rand(),nonce=Rand(),ver=Rand(),code=null;
 var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();
 string addr="127.0.0.1:"+((IPEndPoint)listener.LocalEndpoint).Port,redirect="http://"+addr+"/auth/callback";
 try{
 var q=HttpUtility.ParseQueryString("");q["client_id"]=id;if(id=="dynamic_agent_client")q["agent_name_hint"]="Council";
 q["response_type"]="code";q["ext_agent_host_id"]=host;q["redirect_uri"]=redirect;q["scope"]="openid profile email offline_access resource.invoke "+Scope;q["resource"]=Api;q["nonce"]=nonce;q["state"]=state;q["code_challenge"]=Hash(ver);q["code_challenge_method"]="S256";
 Process.Start(new ProcessStartInfo(Auth+"/api/accounts/authorize?"+q){UseShellExecute=true});
 var clock=Stopwatch.StartNew();while(code==null){
 Require(clock.Elapsed.TotalMinutes<4);if(!listener.Pending()){System.Threading.Thread.Sleep(100);continue;}
 using(var socket=listener.AcceptTcpClient()){socket.ReceiveTimeout=3500;var stream=socket.GetStream();var reader=new StreamReader(stream,Encoding.ASCII);
 string line=reader.ReadLine();if(line==null||!line.StartsWith("GET /auth/callback?"))continue;
 bool own=false;for(int j=0;j<80;j++){string h=reader.ReadLine();if(String.IsNullOrEmpty(h))break;if(h.Equals("Host: "+addr,StringComparison.OrdinalIgnoreCase))own=true;}
 var args=HttpUtility.ParseQueryString(line.Split(' ')[1].Split('?')[1]);if(!own||args["state"]!=state)continue;
 var msg=Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nCache-Control: no-store\r\nContent-Type: text/plain\r\nConnection: close\r\n\r\nReturn to Council to check the result.");stream.Write(msg,0,msg.Length);
 Require(args["error"]==null&&!String.IsNullOrEmpty(args["code"]));code=args["code"];
 if(id=="dynamic_agent_client"){id=args["client_id"];Require(!String.IsNullOrEmpty(id)&&id!="dynamic_agent_client");}else Require(args["client_id"]==null||args["client_id"]==id);
 }}
 }finally{listener.Stop();}
 stage="校验身份和订阅权限";
 var data=Parse(Send(Auth+"/api/accounts/oauth/token",new FormUrlEncodedContent(new Dictionary<string,string>{{"client_id",id},{"grant_type","authorization_code"},{"code",code},{"redirect_uri",redirect},{"code_verifier",ver},{"resource",Api}})));
 stage="读取身份令牌";Verify(Field(data,"id_token"),id,nonce,keys);stage="验证套餐授权 scope";Require(HasPermission(data));File.WriteAllText(idpath,id);
 Accept(data,id);}
 static int Main(string[] args){
 Console.OutputEncoding=Encoding.UTF8;ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
 bool interactive=args.Length==0;
 try{if(args.Contains("--selftest")){Offline();TestCatalog();CheckCollections();SignedTest();Require(HasPermission(Parse("{\"scope\":[\"chatgpt.tokens.use.direct\"]}"))&&!HasPermission(Parse("{\"scope\":[\"openid\"]}"))&&HasPermission(new Obj{{"scope","openid "+Scope}}));Console.WriteLine("SCOPE PASS");
 Require(Hash("dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk")=="E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM");
 Require(!Granted("openid profile")&&Granted("openid "+Scope));string s="data: {\"type\":\"response.output_text.delta\",\"delta\":\"OK\"}\n";
 bool blocked=false;try{Reply(s);}catch(InvalidDataException){blocked=true;}Require(blocked&&Reply(s+"data: {\"type\":\"response.completed\"}")=="OK");Console.WriteLine("OFFLINE PASS");return 0;}
 return 0;}catch(Exception e){Console.WriteLine("停止于 "+stage+" / "+e.GetBaseException().GetType().Name+(e.GetBaseException() is SocketException?" / "+((SocketException)e.GetBaseException()).SocketErrorCode:""));return 1;}
 finally{if(interactive){Console.WriteLine("按回车关闭。");Console.ReadLine();}}}
}



