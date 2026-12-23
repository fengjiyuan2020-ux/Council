using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Automation;
partial class Desktop{
 readonly bool[] checking=new bool[5];
 static string MeterLabel(string value){
  if(String.IsNullOrWhiteSpace(value)||value.Length>90)return "";
  string s=Regex.Replace(value,@"\s+"," ").Trim();
  if(!Regex.IsMatch(s,@"^(?:(?:\d+ ?小时|每周|今日|本周|本月|每日|每月|5h|weekly|daily|monthly)(?:限额|额度|用量| limit)?\s*[:：·-]?\s*)?(?:(?:剩余(?:用量|次数|额度|积分)?|可用额度|额度(?:剩余)?|积分余额|已使用|已用|余额|usage|remaining|credits|limit)\s*[:：]?\s*\d+(?:[.,]\d+)?(?:\s*/\s*\d+)?\s*(?:%|％|次|条|积分|点|credits?)?|\d+(?:\.\d+)?%\s*(?:remaining|left|used))$",RegexOptions.IgnoreCase))return "";
  return s;
 }
 static string ReadDesktop(int id){
  string[] apps={"","ChatGPT","Grok","Doubao","DeepSeek"};
  var labels=new List<string>();
  foreach(var name in id==3?new[]{"Doubao","豆包"}:new[]{apps[id]})
  foreach(var p in Process.GetProcessesByName(name))using(p){
   try{
    if(p.MainWindowHandle==IntPtr.Zero)continue;
    var root=AutomationElement.FromHandle(p.MainWindowHandle);
    if(root==null||root.Current.IsOffscreen)continue;
    var filter=new AndCondition(new PropertyCondition(AutomationElement.IsOffscreenProperty,false),
      new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ProgressBar),
      new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text)));
    var cache=new CacheRequest();cache.Add(AutomationElement.NameProperty);cache.Add(AutomationElement.ControlTypeProperty);
    using(cache.Activate()){
     var controls=root.FindAll(TreeScope.Descendants,filter);
     bool usage=false;
     for(int i=0;i<controls.Count;i++){
      string h=controls[i].Cached.Name??"";
      if(Regex.IsMatch(h,@"^(使用情况和计费|用量|套餐限额|用量详情|额度管理|剩余额度|会员权益|Usage(?: and billing)?|Plan limits)$",RegexOptions.IgnoreCase)){usage=true;break;}
     }
     string period="";
     for(int i=0;i<controls.Count&&labels.Count<4;i++){
      var el=controls[i];string h=(el.Cached.Name??"").Trim();
      if(!usage&&el.Cached.ControlType!=ControlType.ProgressBar)continue;
      if(Regex.IsMatch(h,@"^(?:\d+ ?小时|每周|月度|今日)(?:额度|限额)$")){period=h;continue;}
      string value=MeterLabel(h);if(value=="")continue;
      if(period!="")value=period+" "+value;
      period="";if(!labels.Contains(value))labels.Add(value);
     }
    }
   }catch(Exception){}
  }
  return String.Join(" · ",labels);
 }
 async Task DesktopUsage(int id,bool background){
  if(checking[id])return;
  checking[id]=true;
  try{
   var job=Task.Run(()=>ReadDesktop(id));
   if(await Task.WhenAny(job,Task.Delay(5000))!=job){Push(new{type="usage",id,background,value=""});await job;return;}
   Push(new{type="usage",id,background,value=await job});
  }catch{Push(new{type="usage",id,background,value=""});}finally{checking[id]=false;}
 }
}