(id,host,desired,probe)=>{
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
 if(id===1&&!document.querySelector('button[data-testid="model-switcher-dropdown-button"],button[data-testid="model-switcher"]')){out.model='官网默认';return out}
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
 trigger=id===1?document.querySelector('button[data-testid="model-switcher-dropdown-button"],button[data-testid="model-switcher"]'):id===2?document.getElementById('model-select-trigger'):clickable.find(e=>/^(快速|自动|思考|深度思考|深度思考模式|专家|超能|标准|极速|深度|豆包[\s\d.]+.{0,10})$/.test(label(e)));
 if(!trigger)return out;
 mode=label(trigger).replace(/^(型号|模型|Model)\s*[:：]\s*/i,'').split('\n')[0].slice(0,45);
 }
 out.model=mode;
 if(id===4){
 if(desired&&out.choices.includes(desired)&&mode!==desired&&probe==='change')trigger.click();
 return out
 }
 const allowed=id===1?/^(?:(?:ChatGPT|GPT)[ -]?)?(?:[0-9]+(?:[.][0-9]+)?(?: [a-z]+)?|Auto|Instant|Thinking|自动|快速|思考)$/i:id===2?/^(Auto|Fast|Expert|Build|Heavy|Thinking|Grok [\d.]+(?: \w+)?)$/i:/^(快速|自动|思考|深度思考|深度思考模式|专家|超能|标准|极速|深度|豆包[\s\d.]+.{0,10})$/;
 const opts=get('[role=menuitemcheckbox],[role=menuitemradio],[role=menuitem],[role=option],[role=menu] button,[role=listbox] div,[class*="popover"] [class*="item"],[class*="dropdown"] [class*="item"],[class*="popup"] [class*="item"]')
 .filter(e=>!e.closest('aside,nav,[disabled],[aria-disabled=true]')&&!/需要|升级套餐|升级会员|付费|购买|订阅|解锁|免费试|积分|upgrade|requires|subscribe|credits/i.test(e.innerText+' '+label(e)));
 const name=e=>label(e).replace(/即将升级到工作模式/g,'').split('\n')[0].trim();
 const choices=opts.filter(e=>allowed.test(name(e)));out.choices=[...new Set(choices.map(name))];
 if(probe==='menu'&&!choices.length)trigger.click();
 if(probe==='change'&&desired&&desired!==mode)choices.find(e=>name(e)===desired)?.click();
 if(probe==='close'&&choices.length)trigger.click();
 return out
}
