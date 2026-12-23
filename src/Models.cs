using System;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Obj=System.Collections.Generic.Dictionary<string,object>;
partial class Probe {
 public static Dictionary<string,string[]> Levels=new Dictionary<string,string[]>();
 public static Dictionary<string,string> Labels=new Dictionary<string,string>();
 public static string Confirmed="",ActualLevel="",RequestedLevel="";
 static string Read(Obj o,string k){object x;return o!=null&&o.TryGetValue(k,out x)?x as string:null;}
 static Obj Nested(Obj o,string k){object x;return o!=null&&o.TryGetValue(k,out x)?x as Obj:null;}
 static readonly string[] Known={"none","minimal","low","medium","high","xhigh","max"};
 static void Catalog(Obj data){
  var choices=Models(data).Distinct().ToArray();Require(choices.Length>0);
  var levels=new Dictionary<string,string[]>();var labels=new Dictionary<string,string>();
  foreach(var row in Rows(data,"models")){
   string slug=Read(row,"slug");
   if(!choices.Contains(slug)||Read(row,"visibility")!="list")continue;
   labels[slug]=Read(row,"display_name")??slug;
   object items;var found=new List<string>();
   if(row.TryGetValue("supported_reasoning_levels",out items)||row.TryGetValue("supported_reasoning_efforts",out items)){
    if(items is System.Collections.IList)foreach(var item in (System.Collections.IList)items){
     string name=item as string??Read(item as Obj,"effort")??Read(item as Obj,"reasoning_effort");
     if(Known.Contains(name))found.Add(name);
    }
   }else if(new[]{"gpt-6.3-astra","gpt-6.2-astra","gpt-6.2-sol","gpt-6.1-terra","gpt-6-luna"}.Contains(slug)){
    if(slug=="gpt-6.1-terra"||slug=="gpt-6-luna")found.Add("none");
    found.AddRange(new[]{"low","medium","high","xhigh","max"});
   }
   levels[slug]=found.Distinct().ToArray();
  }
  Levels=levels;Labels=labels;Choices=choices;
 }
 static void SelectRequest(string model,string effort){
  if(!String.IsNullOrEmpty(model)&&!Choices.Contains(model))throw new InvalidOperationException("所选模型不在当前账号列表中，请刷新。未发送");
  if(!String.IsNullOrEmpty(effort)&&(String.IsNullOrEmpty(model)||!Levels.ContainsKey(model)||!Levels[model].Contains(effort)))
   throw new InvalidOperationException("当前模型未提供该推理强度，请重新选择。未发送");
  Current=String.IsNullOrEmpty(model)?Choices.FirstOrDefault(m=>m.Contains("mini"))??Choices[0]:model;
  RequestedLevel=effort??"";
 }
 static string Payload(string prompt){
  var body=new Obj{{"model",Current},{"input",new[]{new{role="user",content=prompt}}},{"store",false},{"stream",true}};
  if(!String.IsNullOrEmpty(RequestedLevel))body["reasoning"]=new{effort=RequestedLevel};
  return new JavaScriptSerializer().Serialize(body);
 }
 static void Receipt(Obj evt){
  var response=Nested(evt,"response");
  Confirmed=Read(response,"model")??"";
  ActualLevel=Read(Nested(response,"reasoning"),"effort")??"";
 }
 static void TestCatalog(){
  Catalog(Parse(@"{""models"":[{""visibility"":""list"",""slug"":""sample"",""supported_reasoning_levels"":[{""effort"":""low""},""high""]},{""visibility"":""hidden"",""slug"":""private""}]}"));
  Require(Choices.Length==1&&Levels["sample"].Length==2);
  SelectRequest("sample","high");var body=Parse(Payload("text"));
  Require(Read(body,"model")=="sample"&&Read(Nested(body,"reasoning"),"effort")=="high");
  SelectRequest("sample","");Require(!Parse(Payload("text")).ContainsKey("reasoning"));
  foreach(var pair in new[]{new[]{"sample","max"},new[]{"private","high"},new[]{"","high"}}){
   bool rejected=false;try{SelectRequest(pair[0],pair[1]);}catch(InvalidOperationException){rejected=true;}Require(rejected);
  }
  Receipt(Parse(@"{""response"":{""model"":""other"",""reasoning"":{""effort"":""low""}}}"));
  Require(Confirmed=="other"&&ActualLevel=="low");
  Receipt(new Obj());Require(Confirmed==""&&ActualLevel=="");
  Catalog(Parse(@"{""models"":[{""visibility"":""list"",""slug"":""gpt-6.2-astra""},{""visibility"":""list"",""slug"":""gpt-6.3-astra"",""supported_reasoning_levels"":[""low""]}]}"));
  Require(Levels["gpt-6.2-astra"].Length==5&&Levels["gpt-6.3-astra"].Single()=="low");
  Reply(@"data: {""type"":""response.output_text.delta"",""delta"":""OK""}
data: {""type"":""response.completed"",""response"":{""model"":""gpt-6.2-astra"",""reasoning"":{""effort"":""low""}}}");
  Require(Confirmed=="gpt-6.2-astra"&&ActualLevel=="low");
  Console.WriteLine("CATALOG / EFFORT / RECEIPTS PASS");
 }
}