const fs=require('fs'),ok=require('assert'),vm=require('vm'),data={},jobs=[];
const script=fs.readFileSync('ui/index.html','utf8').split('<script>')[1].split('</script>')[0];
function start(){
 const els={},ctx={URL,crypto,confirm:()=>true,clearTimeout,setTimeout:()=>0,document:{addEventListener(){},body:{classList:{add(){},remove(){},toggle(){}}},getElementById:id=>els[id]??={value:'',classList:{remove(){}},querySelectorAll(){return []},showModal(){},setAttribute(){},focus(){}}},localStorage:{getItem:k=>data[k],setItem:(k,v)=>data[k]=v},window:{chrome:{webview:{postMessage:v=>jobs.push(v),addEventListener:(e,f)=>ctx.receive=f}}}};
 vm.createContext(ctx);vm.runInContext(script,ctx);return code=>vm.runInContext(code,ctx)
}
let run=start();run("go(3);$('entry').value='secret';addMem();go(0,0);$('promptBox').value='one';send()");ok.equal(jobs.length,4);ok(jobs.every(j=>j.content.endsWith('one')&&j.content.includes('全员工作群')&&!j.content.includes('secret')));
run("receive({data:{key:tasks[0].answers[0].key,text:'<tag>'}});receive({data:{key:tasks[0].answers[1].key,error:'err'}})");ok(run("$('view').innerHTML.includes('&lt;tag&gt;')"));
run=start();ok(run('tasks[0].answers[2].error'));ok(run("tasks[0].answers[1].error==='err'"));run("go(4)");ok(!run("$('view').innerHTML.includes('&lt;tag&gt;')"));run("markItem(0,0,1)");ok(run("$('view').innerHTML.includes('&lt;tag&gt;')"));run("toggleMem(0,true);go(0,0);$('promptBox').value='@Grok hi';send()");ok.equal(jobs.length,5);ok(jobs[4].content.includes('secret')&&jobs[4].content.includes('<tag>'));
run("commit7('项目',null,'demo',[1,4],'','');commit7('群聊',null,'team',[2,3],'','');commit7('独立会话',null,'single',[4],'','');go(5)");ok(run("$('view').innerHTML.includes('openSite(4)')"));run=start();ok(run('groups.includes(8)&&team(9)[0]===4&&team(7).length===2'));console.log('PASS routing, isolation, memory, restart, interruption, projects, export view')

run("tasks[0].answers[2].text='[待核对]\\n豆包在线。\\n免费\\n问题一？\\n问题二？\\n问题三？';tasks[0].answers[2].error='';go(0,0)");
ok.equal(run('contentOf(tasks[0].answers[2])'),'豆包在线。');ok(run("$('view').innerHTML.includes('查看原始回读')"));
run("$('promptBox').value='@豆包 hi';send()");ok(jobs.at(-1).content.includes('网页待核对）：豆包在线'));run('verify(0,2)');ok(!run('needsCheck(tasks[0].answers[2])'));console.log('PASS suggestions and history');
run=start();
run("go(0,4);confirm=()=>{throw Error('unexpected popup')};$('promptBox').value='test';send();go(0,1);receive({data:{key:tasks.at(-1).answers[0].key,text:'D43',model:'普通'}})");
ok(run("$('list').innerHTML.includes('D43')&&unread[4]===1&&!$('view').innerHTML.includes('D43')"));
run("go(0,4);$('promptBox').value='unsent';stash();go(5);receive({data:{type:'profile',id:2,info:{state:'官网可用',model:'Fast',choices:['Auto','Fast'],quota:'剩余 7 次'}}})");
ok(run("$('view').innerHTML.includes('剩余 7 次')&&$('view').innerHTML.includes('Fast')"));run("pickModel(2,'Auto');go(0,2);$('promptBox').value='check';send()");ok.equal(jobs.at(-1).model,'Auto');
run=start();run('go(0,4)');ok.equal(run("$('promptBox').value"),'unsent');ok(run("$('view').innerHTML.includes('D43')"));console.log('PASS no modal, unread, previews, profile, quota, selection, draft, resume')
jobs.length=0;
run("go(0,0);$('promptBox').value='@ChatGPT test';send()");
ok.equal(jobs.length,1);
run("receive({data:{key:tasks.at(-1).answers[0].key,text:'**@Grok** @Grok @DeepSeek'}})");
ok.deepEqual(jobs.map(j=>j.id),[1,2,4]);
run("receive({data:{key:tasks.at(-1).answers[1].key,text:'@ChatGPT'}});receive({data:{key:tasks.at(-1).answers[2].key,text:'@ChatGPT'}})");
ok.equal(jobs.length,3);
console.log('PASS group relay, deduplication and loop guard');
