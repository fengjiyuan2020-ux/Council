using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Linq;
using System.IO.Compression;
using System.Xml;
using System.Text.RegularExpressions;
partial class Desktop {
 static string Workspace(int id){
  if(id<0||id>100000)throw new InvalidDataException();
  string dir=test?folder:Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
  foreach(string part in new[]{"Council","Projects","P"+id.ToString("D4")}){
   dir=Path.Combine(dir,part);
   if((Directory.CreateDirectory(dir).Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException();
  }
  return dir;
 }
 static string Export(Job j){
  if(string.IsNullOrEmpty(j.content)||j.content.Length>500000)throw new InvalidDataException();
  var path=Path.Combine(Workspace(j.id),"Council-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,6)+".md");
  using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
  using(var writer=new StreamWriter(f,new UTF8Encoding(true)))writer.Write(j.content);
  return path;
 }
 static void CheckOffice(){
  foreach(string ext in new[]{"xlsx","pptx","docx"}){
   string f=Path.Combine(folder,"sample."+ext);
   using(var zip=ZipFile.Open(f,ZipArchiveMode.Create)){
    if(ext=="xlsx"){
     using(var w=new StreamWriter(zip.CreateEntry("xl/sharedStrings.xml").Open()))w.Write("<sst><si><t>sample</t></si></sst>");
     using(var w=new StreamWriter(zip.CreateEntry("xl/worksheets/sheet1.xml").Open()))w.Write("<row><c t='s'><v>0</v></c></row>");
    }else using(var w=new StreamWriter(zip.CreateEntry(ext=="docx"?"word/document.xml":"ppt/slides/slide1.xml").Open()))w.Write("<p><t>sample</t></p>");
   }
   if(!ReadText(f).Contains("sample"))throw new InvalidDataException(ext);
  }
 }
 static string ReadText(string path){
  var ext=Path.GetExtension(path).ToLowerInvariant();
  if(new FileInfo(path).Length>16777216)throw new InvalidDataException();
  if(new[]{".txt",".md",".csv"}.Contains(ext))return File.ReadAllText(path,Encoding.UTF8);
  if(!new[]{".docx",".pptx",".xlsx"}.Contains(ext))throw new InvalidDataException();
  var sb=new StringBuilder();long total=0;var strings=new System.Collections.Generic.List<string>();
  using(var zip=ZipFile.OpenRead(path)){
   foreach(var file in zip.Entries.Where(e=>Regex.IsMatch(e.FullName,@"^(word/document|ppt/slides/slide\d+|xl/sharedStrings|xl/worksheets/sheet\d+)\.xml$")).OrderBy(e=>e.FullName.Length).ThenBy(e=>e.FullName)){
    if((total+=file.Length)>33554432)throw new InvalidDataException();
    var settings=new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=33554432};
    using(var stream=file.Open())using(var xml=XmlReader.Create(stream,settings)){
     bool capture=false,shared=file.FullName=="xl/sharedStrings.xml",index=false;
     var piece=new StringBuilder();
     if(file.FullName.StartsWith("xl/worksheets/"))sb.AppendLine().AppendLine(Path.GetFileNameWithoutExtension(file.FullName));
     while(xml.Read()){
      if(xml.NodeType==XmlNodeType.Element)capture=xml.LocalName=="t"||xml.LocalName=="v";
      if(xml.NodeType==XmlNodeType.Element&&xml.LocalName=="c")index=xml.GetAttribute("t")=="s";
      if(xml.NodeType==XmlNodeType.Text&&capture){
       if(shared)piece.Append(xml.Value);
       else if(index){int n;if(int.TryParse(xml.Value,out n)&&n>=0&&n<strings.Count)sb.Append(strings[n]);}
       else sb.Append(xml.Value);
      }
      if(xml.NodeType==XmlNodeType.EndElement&&xml.LocalName=="si"){strings.Add(piece.ToString());piece.Clear();}
      if(xml.NodeType==XmlNodeType.EndElement&&xml.LocalName=="c")sb.Append('\t');
      if(xml.NodeType==XmlNodeType.EndElement&&new[]{"p","row"}.Contains(xml.LocalName))sb.AppendLine();
      if(sb.Length>64000)throw new InvalidDataException();
     }
    }
   }
  }
  return sb.ToString().Trim();
 }
 static string Snapshot(string data){
  Directory.CreateDirectory(folder);
  var target=Path.Combine(folder,"backup-v2.bin");
  if(data==null)return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(target),null,DataProtectionScope.CurrentUser));
  if(data.Length>8000000)throw new InvalidDataException();
  var bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(data),null,DataProtectionScope.CurrentUser);
  File.WriteAllBytes(target+".tmp",bytes);
  if(File.Exists(target))File.Replace(target+".tmp",target,target+".prev",true);else File.Move(target+".tmp",target);
  return "备份已保存到当前 Windows 用户目录";
 }
 async System.Threading.Tasks.Task Local(Job j){
  try{
   string msg="",data="";
   switch(j.action){
    case "workspace":var dir=Workspace(j.id);if(!test)System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dir){UseShellExecute=true});msg=dir;break;
    case "export":msg="已交付至 "+Export(j);break;
    case "backup":msg=Snapshot(j.content);break;
    case "restore":data=Snapshot(null);break;
    case "import":
     using(var pick=new OpenFileDialog{Filter="文档|*.txt;*.md;*.csv;*.docx;*.pptx;*.xlsx",InitialDirectory=Workspace(j.id)}){
      if(pick.ShowDialog(this)!=DialogResult.OK)return;
      string f=pick.FileName;
      data=await System.Threading.Tasks.Task.Run(()=>ReadText(f));
      if(String.IsNullOrWhiteSpace(data)||data.Length>64000)throw new InvalidDataException();
      msg=Path.GetFileName(f);
     }break;
    default:return;
   }
   Push(new{type="local",action=j.action,id=j.id,key=j.key,msg,data});
  }catch(Exception){Push(new{type="local",error=j.action=="import"?"读取失败，请选择 16 MB 内、正文不超过 64000 字的非加密文件":"操作未完成，请检查目录权限或本机备份"});}
 }
}