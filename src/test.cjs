const fs=require('fs'),ok=require('assert'),vm=require('vm'),data={},jobs=[];
const script=fs.readFileSync('ui/v2.js','utf8')+'\n'+fs.readFileSync('ui/index.html','utf8').split('<script>')[1].split('</script>')[0];
function start(){
 const els={},ctx={URL,crypto,confirm:()=>true,clearTimeout,setTimeout:()=>0,document:{addEventListener(){},body:{classList:{add(){},remove(){},toggle(){}}},getElementById:id=>els[id]??={value:'',classList:{remove(){}},querySelectorAll(){return []},replaceChildren(){},close(){},showModal(){},setAttribute(){},focus(){}}},localStorage:{getItem:k=>data[k],setItem:(k,v)=>data[k]=v},window:{chrome:{webview:{postMessage:v=>jobs.push(v),addEventListener:(e,f)=>ctx.receive=f}}}};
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

jobs.length=0;
run("go(0,0);Object.assign(space(0),{mode:1,lead:1,limit:1});$('promptBox').value='unaddressed';send()");
ok.equal(jobs.length,0);
const answer=(i,text)=>run("receive({data:{key:tasks.at(-1).answers["+i+"].key,text:"+JSON.stringify(text)+"}})");
run("$('promptBox').value='@Grok only';send()");answer(0,'@ChatGPT');
ok.equal(jobs.length,1);
jobs.length=0;
run("space(0).mode=2;$('promptBox').value='delegate';send()");answer(0,'@Grok @DeepSeek');
ok.deepEqual(jobs.map(j=>j.id),[1,2]);ok(run('tasks.at(-1).skipped.includes(4)'));
answer(1,'done');jobs.length=0;
run("space(0).mode=3;$('promptBox').value='merge';send()");
ok.deepEqual(jobs.map(j=>j.id),[2,3,4]);
answer(0,'worker1');answer(1,'worker2');ok.equal(jobs.length,3);answer(2,'worker3');
ok(jobs[3].id===1&&jobs[3].content.includes('worker1')&&jobs[3].content.includes('worker3'));answer(3,'@Grok again');ok.equal(jobs.length,4);
run("library.push({title:'doc',body:'scoped facts',active:true,r:5});persist()");
run=start();ok(run("matchesFor(5,'facts').length===1&&!matchesFor(6,'facts').length"));
jobs.length=0;
run("tasks.push({r:5,t:'facts',tracked:1,stage:0,owner:4,answers:[],schedule:{on:true,next:new Date(Date.now()-5000).toISOString(),repeat:1}});tick();tick()");
ok.equal(jobs.length,1);ok(jobs[0].content.includes('scoped facts'));
answer(0,'draft @ChatGPT');ok.equal(jobs.length,1);ok.equal(run("tasks.at(-1).stage"),3);
run("markItem(tasks.length-1,0,1);approve(tasks.length-1,0)");ok.equal(run("tasks.at(-1).stage"),4);
run("tasks.push({r:5,t:'repeat',tracked:1,stage:0,owner:4,answers:[],schedule:{on:true,next:new Date(Date.now()-900000).toISOString(),repeat:2}});tick()");
ok.equal(jobs.length,1);ok(run('Date.parse(tasks.at(-1).schedule.next)>Date.now()'));
data['council.live1']=data['council.live2'];delete data['council.live2'];
run=start();ok(run("tasks.at(-1).t==='repeat'&&persist()"));ok(data['council.live1']);
console.log('PASS modes, limits, synthesis, scope, scheduling, acceptance, migration');

jobs.length=0;
run=start();
run("go(0,3);$('promptBox').value='hello';send()");
ok(jobs[0].content.includes('一两句'));ok.equal(jobs[0].thread,'');
run("receive({data:{key:tasks.at(-1).answers[0].key,text:'hello',thread:'/chat/123456'}})");
run=start();run("go(0,3);$('promptBox').value='again';send()");
ok.equal(jobs.at(-1).thread,'/chat/123456');
run("go(0,8);$('promptBox').value='@豆包 group';send()");ok.equal(jobs.at(-1).thread,'');
run("receive({data:{key:tasks.at(-1).answers[0].key,text:'ok',thread:'/chat/987654'}});tasks.at(-1).schedule={on:true};archiveRoom(8)");
ok(run('archived.includes(8)&&!order.includes(8)&&!tasks.at(-1).schedule.on'));
run=start();run('unarchive(8)');ok(run("room===8&&space(8).threads[3]==='/chat/987654'&&!tasks.at(-1).schedule.on"));
run('archiveRoom(5)');ok(run('archived.includes(5)'));run('unarchive(5)');
ok(run("mentionsIn('> @Grok old\\n@豆包 new').join()==='3'"));
console.log('PASS room-specific threads, restart, disband and restore, tone, quote routing');

jobs.length=0;run("go(5);watchUsage(3,true);receive({data:{type:'tick'}});receive({data:{type:'usage',id:3,value:'剩余 8 次',background:true}})");
ok.equal(jobs.length,2);ok(run("$('view').innerHTML.includes('剩余 8 次')"));
run("go(0,1);receive({data:{type:'tick'}})");ok.equal(jobs.length,2);
console.log('PASS opt-in desktop poll and pause outside settings');

jobs.length=0;run=start();
run("channels[1]={channel:'plan'};profileEvent({type:'profile',action:'scan',id:1,info:{state:'已授权',choices:['m-a','m-b'],levels:{'m-a':['high','low'],'m-b':['low']}}});go(0,1);beginInspector(1);inspector.model='m-b';inspector.level='high'");
ok(run('validateInspector().length>0'));
run("inspector.model='m-a';saveInspector();inspector=null");
ok.equal(jobs[0].action,'apply');ok.equal(jobs[0].effort,'high');
run=start();run("channels[1]={channel:'plan'};go(0,1);$('promptBox').value='verify';send()");
ok.equal(jobs.at(-1).model,'m-a');ok.equal(jobs.at(-1).effort,'high');
run("receive({data:{key:tasks.at(-1).answers[0].key,text:'ok',model:'m-b',effort:'low'}})");
ok(run("receiptText(tasks.at(-1).answers[0]).includes('与请求不同')&&labelModel(1).includes('待核对')"));
run("$('promptBox').value='verify';send();receive({data:{key:tasks.at(-1).answers[0].key,text:'ok'}})");
ok(run("receiptText(tasks.at(-1).answers[0]).includes('未获模型回执')&&!profile(1).actual"));
run("$('promptBox').value='verify';send();receive({data:{key:tasks.at(-1).answers[0].key,text:'ok',model:'m-a',effort:'high'}})");
ok(run("labelModel(1).includes('上次回执')&&labelModel(1).includes('高')"));
run("go(0,0);$('promptBox').value='@ChatGPT group';send()");ok.equal(jobs.at(-1).effort,'high');
console.log('PASS saved preferences, apply, private/group dispatch, mismatch and missing evidence');

run=start();jobs.length=0;
ok(run("all.every(id=>route(id)==='web')"));
run("go(0,1);$('promptBox').value='web';send()");
ok.equal(jobs[0].channel,'web');ok(!jobs[0].effort&&!jobs[0].model);
run("receive({data:{key:tasks.at(-1).answers[0].key,text:'answer'}})");
const activate=id=>run("channelChanged({id:"+id+",channel:'api',token:'transient',model:'sample',provider:'test',effort:''})");
for(const id of [1,2,3,4]){
 activate(id);jobs.length=0;
 run("go(0,"+id+");$('promptBox').value='manual';send()");
 ok.equal(jobs.length,1);ok.equal(jobs[0].channel,'api');ok.equal(jobs[0].model,'sample');ok.equal(jobs[0].activation,'transient');ok(jobs[0].direct&&!jobs[0].thread);
 run("receive({data:{key:tasks.at(-1).answers[0].key,error:'denied'}})");
 ok.equal(jobs.length,1);
}
jobs.length=0;
run("space(0).mode=0;go(0,0);$('promptBox').value='all';send()");
ok.equal(jobs.length,0);
run("$('promptBox').value='@DeepSeek hi';send()");
ok.equal(jobs.length,1);ok.equal(jobs[0].id,4);
run("receive({data:{key:tasks.at(-1).answers[0].key,text:'@Grok continue',model:'sample'}})");
ok.equal(jobs.length,1);
run("tasks.push({r:4,t:'auto',answers:[],tracked:1,stage:0,owner:4,schedule:{on:true,next:new Date(Date.now()-100).toISOString(),repeat:1}});tick()");
ok.equal(jobs.length,1);
ok(!JSON.stringify(data).includes("transient"));
run=start();ok(run("all.every(id=>route(id)==='web')"));
console.log('PASS website defaults, explicit API dispatch, no fallback, billing guard, restart');

jobs.length=0;run("commit7('AI',null,'Custom',[],'https://example.org','');go(0,all.at(-1))");
const custom=run('all.at(-1)');activate(custom);
run("$('promptBox').value='request';send()");ok.equal(jobs[0].id,custom);ok.equal(jobs[0].channel,'api');
run("receive({data:{key:tasks.at(-1).answers[0].key,text:'ok'}});channelChanged({id:all.at(-1),channel:'web'});$('promptBox').value='web';send()");
ok.equal(jobs.length,1);ok(run("tasks.at(-1).answers[0].error.includes('手动')"));
console.log('PASS custom member API and manual site isolation');
