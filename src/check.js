try{
(()=>{
 const expect=(x,msg)=>{if(!x)throw Error(msg)};
 go(0,0);members();expect(!$('disband').hidden,'group disband');$('editor').close();
 go(0,1);members();expect($('disband').hidden,'private disband');$('editor').close();
 expect(route(1)==='web'&&$('routing').innerText.includes('切换 API'),'default web');
 channels[1]={channel:'plan'};
 const originalProbe=probe;let checkAction;probe=(id,action)=>{checkAction=[id,action]};
 try{
  profileEvent({id:1,type:'profile',action:'scan',info:{choices:['sample-a','sample-b'],levels:{'sample-a':['low','high'],'sample-b':['low']},state:'已授权'}});
  members();expect($('routeModel').options.length===3,'model list');
  $('routeModel').value='sample-a';$('routeModel').onchange();expect($('routeLevel').options.length===3,'level list');
  $('routeLevel').value='high';$('routeLevel').onchange();$('routeModel').value='sample-b';$('routeModel').onchange();
  expect($('routeLevel').options.length===2&&!inspector.level,'level reset');
  $('routeLevel').value='low';$('routeLevel').onchange();$('form').requestSubmit();
  expect(!$('editor').open&&profile(1).want==='sample-b'&&profile(1).effort==='low'&&checkAction.join()==='1,apply','save and apply');
  const job=makeJob({r:1,t:'sample',answers:[]},{id:1},[]);
  expect(job.model==='sample-b'&&job.effort==='low'&&labelModel(1).includes('待核对'),'request');
  for(const id of [2,3,4]){
   profileEvent({id,type:'profile',action:'scan',info:{choices:['fast','slow'],model:'fast',state:'官网可用'}});
   go(0,id);members();expect($('routing').innerText.includes('切换 API'),'switch');expect($('routeModel').value===''&&$('routeModel').options.length===3,'web options');
   $('routeModel').value='slow';$('routeModel').onchange();$('form').requestSubmit();
   expect(profile(id).want==='slow'&&checkAction.join()===id+',apply'&&labelModel(id).includes('待核对'),'web selection')
  }
 }finally{probe=originalProbe}
 go(0,5);members();expect(!$('disband').hidden,'project disband');$('editor').close();
 go(0,0);$('collab').click();expect($('panel').open,'settings');$('mode').value='3';$('lead').value='1';$('panelForm').requestSubmit();
 expect(space(0).mode===3,'mode');
 go(1);editTask();$('instruction').value='离线验收';$('panelForm').requestSubmit();
 expect(tasks[0].tracked&&$('view').innerText.includes('离线验收'),'task');
 go(2);expect($('view').innerText.includes('项目目录'),'workspace');
 go(3);knowledgeEdit(-1,5,'离线','示例文本');$('usekb').checked=true;$('panelForm').requestSubmit();
 expect(matchesFor(5,'示例').length===1&&!matchesFor(6,'示例').length,'scope');
 go(4);expect($('view').innerText.includes('暂无成果'),'outputs');
 for(let i=0;i<500;i++)tasks.push({r:0,t:'test '+i,answers:[{id:2,text:'answer'}]});
 go(0,0);expect(document.querySelectorAll('article.me').length===30,'history');
 const clickMenu=el=>el.dispatchEvent(new MouseEvent('contextmenu',{bubbles:true,cancelable:true,clientX:innerWidth-2,clientY:innerHeight-2}));
 clickMenu(document.querySelector('.bubble'));
 const menu=$('msgMenu'),item=label=>[...menu.children].find(b=>b.textContent===label);
 expect(!menu.hidden&&menu.getBoundingClientRect().right<=innerWidth&&menu.getBoundingClientRect().bottom<=innerHeight,'position');
 expect(item('复制')&&item('保存文本')&&item('保存为成果')&&item('存入知识库'),'actions');
 item('保存为成果').click();expect(tasks.some(t=>t.answers.some(a=>a.saved)),'saved');
 clickMenu(document.querySelector('.bubble'));item('存入知识库').click();expect($('kbtext').value==='answer','knowledge');$('panel').close();
 clickMenu(document.querySelector('article.me p'));expect(item('设为任务'),'task action');dismissMenu();
 earlier();expect(document.querySelectorAll('article.me').length===60,'earlier');
 const samples=[];for(let i=0;i<9;i++){go(0,1);let n=performance.now();go(0,0);void document.body.offsetHeight;samples.push(performance.now()-n)}window.switchMs=samples.sort((a,b)=>a-b)[4];
 go(5);
})();
history.replaceState(null,'','/');(()=>{
document.body.innerHTML='<textarea></textarea><button aria-label="发送">发送</button><div></div>';
const box=document.querySelector('textarea'),answer=document.querySelector('div');
document.querySelector('button').onclick=()=>{box.value='';answer.hidden=false;answer.innerText='OK77'};
for(let id of [2,3,4]){
 answer.hidden=true;answer.className=['','','response-content-markdown','markdown-body','ds-markdown'][id];answer.innerText='';
 const step=phase=>adapter(id,location.origin,'请只回复 OK77',phase);
 let a=[step(0),step(1),step(2)];if(a.join()!=='filled,sent,OK77')return [id,a,location.pathname,box.outerHTML,answer.outerHTML]
}
answer.className='ds-markdown';answer.innerText='第一段：';
answer.insertAdjacentHTML('afterend','<div class="ds-markdown">第二段</div><button aria-label="复制">复制</button>');
if(adapter(4,location.origin,'Q',2)!=='第一段：\n\n第二段'||adapter(4,location.origin,'Q',3)!=='done')return false;
answer.className='markdown-body';answer.innerText='正文\n免费';
if(adapter(3,location.origin,'Q',2)!=='正文')return false;
answer.className='ds-markdown';answer.innerText='我在。';answer.nextElementSibling.remove();
if(adapter(4,location.origin,'都上线了吗？',3)!=='ack')return false;
if(adapter(4,location.origin,'写文章',3)==='ack')return false;
document.body.innerHTML='<textarea></textarea><div class="ds-markdown"></div><div class="ds-markdown">末尾标记</div><button aria-label="停止生成">停止</button>';
document.querySelector('.ds-markdown').innerText='长文'.repeat(5000);
if(adapter(4,location.origin,'Q',2)!=='')return false;
document.querySelector('button').setAttribute('aria-label','复制');
if(adapter(4,location.origin,'Q',2)!=='长文'.repeat(5000)+'\n\n末尾标记')return false;
return (()=>{const inspect=((id,host,desired,probe)=>{
 if(location.origin!==host)return {state:'等待官网'};
 const shown=e=>e.getClientRects().length&&getComputedStyle(e).visibility!=='hidden';
 const get=q=>[...document.querySelectorAll(q)].filter(shown);
 const label=e=>(e?.getAttribute('aria-label')||e?.innerText||'').trim();
 const clickable=get('button,[role=button],[role=combobox],[aria-haspopup]').filter(e=>!e.closest('aside,nav'));
 const msg=get('textarea,[contenteditable=true]').at(-1);
 const login=clickable.some(e=>/^(登录|注册登录|Log in|Sign in)$/i.test(label(e)));
 const out={state:login?'待登录':msg?'官网可用':'检查登录',model:'',choices:[],quota:''};
 const candidates=get('[role=progressbar],meter,[data-testid*="quota"],[aria-label*="剩余"],[aria-label*="remaining"],[class*="quota"],[class*="usage-limit"],[class*="remaining"],[data-testid*="remaining"],[class*="credit-balance"],[aria-label*="限额"]').filter(e=>!e.closest('article,[class*="markdown"],[data-testid="receive_message"],[class*="conversation-list"],[data-testid="send_message"],[class*="message-bubble"],[contenteditable=true]'));
 out.quota=candidates.map(e=>[label(e),e.getAttribute('aria-valuetext')||''].join(' ').trim()).filter(t=>t.length<95&&/(额度|积分|限额|用量|余额|剩余|credits|remaining|usage limit)/i.test(t)&&/\d/.test(t)&&!/(长度|context|窗口|本轮|本次|消耗|上传)/i.test(t)).slice(0,3).join(' · ');
 if(!msg||login)return out;
 let trigger,mode='';
 const ds=()=>get('button,[role=button],span,div').filter(e=>!e.closest('aside,nav')&&e.innerText.trim()==='深度思考').at(-1);
 if(id===4){
 const e=ds();if(!e)return out;
 trigger=e.closest('button,[role=button],.ds-toggle-button,[aria-pressed]')||e.parentElement;
 const cls=trigger.className+' '+(trigger.parentElement?.className||'');
 const flag=trigger.getAttribute('aria-pressed')||trigger.getAttribute('aria-checked')||trigger.getAttribute('data-state');
 const on=flag?/^(true|on|checked)$/.test(flag):/(--active|--selected|--checked|\bis-active\b|\bis-selected\b)/.test(cls)?true:/ds-toggle-button/.test(cls)?false:null;
 if(on===null){out.state='官网可用 · 模式未识别';return out}
 mode=on?'深度思考':'普通';out.choices=['普通','深度思考'];
 }else{
 trigger=id===2?document.getElementById('model-select-trigger'):clickable.find(e=>/^(快速|自动|思考|深度思考|深度思考模式|专家|超能|标准|极速|深度|豆包[\s\d.]+.{0,10})$/.test(label(e)));
 if(!trigger)return out;
 mode=label(trigger).replace(/^(型号|模型|Model)\s*[:：]\s*/i,'').split('\n')[0].slice(0,45);
 }
 out.model=mode;
 if(id===4){
 if(desired&&out.choices.includes(desired)&&mode!==desired&&probe==='change')trigger.click();
 return out
 }
 const allowed=id===2?/^(Auto|Fast|Expert|Build|Heavy|Thinking|Grok [\d.]+(?: \w+)?)$/i:/^(快速|自动|思考|深度思考|深度思考模式|专家|超能|标准|极速|深度|豆包[\s\d.]+.{0,10})$/;
 const opts=get('[role=menuitemcheckbox],[role=menuitemradio],[role=menuitem],[role=option],[role=menu] button,[role=listbox] div,[class*="popover"] [class*="item"],[class*="dropdown"] [class*="item"],[class*="popup"] [class*="item"]')
 .filter(e=>!e.closest('aside,nav,[disabled],[aria-disabled=true]')&&!/需要|升级套餐|升级会员|付费|购买|订阅|解锁|免费试|积分|upgrade|requires|subscribe|credits/i.test(e.innerText+' '+label(e)));
 const name=e=>label(e).replace(/即将升级到工作模式/g,'').split('\n')[0].trim();
 const choices=opts.filter(e=>allowed.test(name(e)));out.choices=[...new Set(choices.map(name))];
 if(probe==='menu'&&!choices.length)trigger.click();
 if(probe==='change'&&desired&&desired!==mode)choices.find(e=>name(e)===desired)?.click();
 if(probe==='close'&&choices.length)trigger.click();
 return out
}
);
const scan=(id,desired='',mode='read')=>inspect(id,location.origin,desired,mode);
document.body.innerHTML='<textarea></textarea><button id="model-select-trigger" aria-label="型号: Fast">Fast</button><div role="menu"><button role="menuitemcheckbox">Auto</button><button role="menuitemcheckbox">Heavy 需要 SuperGrok</button></div><span class="quota">剩余 12 次</span>';
const trigger=document.getElementById('model-select-trigger');
document.querySelector('[role=menuitemcheckbox]').onclick=()=>trigger.setAttribute('aria-label','型号: Auto');
if(scan(2).model!=='Fast'||scan(2).quota!=='剩余 12 次'||scan(2).choices.join()!=='Auto')return false;
scan(2,'Auto','change');if(scan(2).model!=='Auto')return false;
document.body.innerHTML='<textarea></textarea><button>快速</button><div role="menuitem">专家 即将升级到工作模式</div>';
document.querySelector('[role=menuitem]').onclick=()=>document.querySelector('button').innerText='专家';
if(scan(3).model!=='快速')return false;
scan(3,'专家','change');if(scan(3).model!=='专家')return false;
document.body.innerHTML='<textarea></textarea><button class="ds-toggle-button" aria-pressed="false">深度思考</button>';
const toggle=document.querySelector('button');toggle.onclick=()=>toggle.setAttribute('aria-pressed','true');
scan(4,'深度思考','change');if(scan(4).model!=='深度思考')return false;
return true})()
})()




}catch(e){String(e)+e.stack}
