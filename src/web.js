(id,host,question,phase,thread="")=>{
 if(location.origin!==host)return '';
 const visible=e=>e&&e.getClientRects().length&&getComputedStyle(e).visibility!=='hidden';
 const list=s=>[...document.querySelectorAll(s)].filter(visible);
 const box=list('textarea:not([readonly]),[contenteditable="true"][role="textbox"],.ProseMirror[contenteditable=true],[contenteditable=true]').at(-1);
 const value=()=> (box.value??box.innerText).trim();
 const selector={1:'[data-message-author-role="assistant"] .markdown,[data-message-author-role="assistant"]',2:'.response-content-markdown,.message-bubble .markdown,[data-testid="assistant-message"]',3:'[data-testid="receive_message"] [class*="markdown"],[data-testid="receive_message"],[class*="markdown-body"]',4:'.ds-markdown'}[id];
 const blocks=()=>list(selector).filter(e=>!e.closest('aside,nav,[class*="thinking"],[class*="reasoning"]'));
 const answers=()=>{
  let nodes=blocks().filter(e=>!e.closest('[data-testid="send_message"],[data-testid="user-message"],[class*="suggest"],[class*="follow-up"],[class*="recommend"]'));
  if(id===3){
   const body=nodes.filter(e=>e.matches('[data-testid="receive_message"] [class*="markdown"],[class*="markdown-body"]'));
   if(body.length)nodes=body;
  }
  return nodes.filter(e=>!nodes.some(p=>p!==e&&p.contains(e)));
 };
 if(phase===0){
 if(id===1&&list('button,a').some(e=>/^(登录|Log in|Sign in)$/i.test(e.innerText.trim())))return '';
 if(!box||document.readyState==='loading'||value())return '';
 if(thread){
  if(location.pathname!==thread)return '';
  const prior=answers().map(el=>el.innerText.trim()).filter(Boolean);
  if(!prior.length)return '';
  const signature=JSON.stringify(prior);
  if(window.__councilWarm?.signature!==signature){window.__councilWarm={signature,at:performance.now()};return ''}
  if(performance.now()-window.__councilWarm.at<650)return '';
  window.__councilBefore={prior,thread};
 }else{
  if(blocks().length||!['/','/chat','/chat/'].includes(location.pathname))return '';
  window.__councilBefore=null
 }
 box.focus();
 if(box.isContentEditable)document.execCommand('insertText',false,question);
 else{Object.getOwnPropertyDescriptor(HTMLTextAreaElement.prototype,'value').set.call(box,question);box.dispatchEvent(new Event('input',{bubbles:true}))}
 return 'filled'}
 if(thread&&location.pathname!==thread)return '';
 if(phase===1){
 if(!box||value().replace(/\s+/g,' ')!==question.trim().replace(/\s+/g,' '))return '';
 const button=list('button,[role=button],.ds-icon-button').reverse().find(e=>!e.disabled&&e.getAttribute('aria-disabled')!=='true'&&(/^(发送|发送消息|发送提示|Send prompt|Send|Send message|Submit)$/i.test((e.ariaLabel||e.title||e.innerText||'').trim())||/^(flow-end-msg-send|send-button|sendMessageButton)$/.test(e.dataset.testid||e.id)||id===4&&e.classList.contains('ds-icon-button')&&e.querySelector('svg path[d^="M8.3125"]')));
 if(id===4&&(!button||button.querySelector('svg'))){
 const candidates=list('.ds-icon-button,[role=button],button').filter(e=>!e.closest('aside,nav,[aria-disabled=true],[disabled]')&&e.querySelector('svg')&&!e.innerText.trim());
 const r=box.getBoundingClientRect();
 const send=button||candidates.filter(e=>{const p=e.getBoundingClientRect();return p.top>=r.top-10&&p.top<r.bottom+125&&p.right>=r.right-45&&p.right<=r.right+90}).sort((a,b)=>b.getBoundingClientRect().right-a.getBoundingClientRect().right)[0];
 if(send){const p=send.getBoundingClientRect();return 'xy:'+Math.round(p.x+p.width/2)+','+Math.round(p.y+p.height/2)}
 }
 if(!button)return document.activeElement===box?'enter':'';button.click();return 'sent'}
 if(phase===2&&box&&value()===question.trim())return '__COUNCIL_INPUT_STILL_PRESENT__';
 if(!box||value()||list('[aria-label*="停止"],[aria-label*="Stop"],[data-testid*="stop-generating"]').length)return '';

 let pieces=answers();
 if(thread){
  const saved=window.__councilBefore;
  if(!saved||saved.thread!==thread)return '';
  const prior=saved.prior;
  pieces=pieces.filter(el=>el.innerText.trim());
  if(pieces.length<=prior.length||prior.some((s,i)=>pieces[i].innerText.trim()!==s))return '';
  pieces=pieces.slice(prior.length);
 }
 if(!pieces.length)return '';
 const b=pieces.at(-1);
 let answer=pieces.map(e=>e.innerText.trim()).filter(x=>x&&x!==question.trim()).join('\n\n').trim();
 if(id===2)answer=answer.replace(/^Grok[ \t]*\n+/i,'');
 if(id===3)answer=answer.replace(/^搜索\s*\d+\s*个关键词[，,]\s*参考\s*\d+\s*篇资料\s*\n+/,'').replace(/\n+免费$/,'');
 if(!answer||answer===question.trim())return '';
 if(phase===3){
 if(id===4&&list('[aria-label="本轮消耗额度"],[title="本轮消耗额度"],[data-tooltip="本轮消耗额度"]').some(el=>(b.compareDocumentPosition(el)&4)&&!el.closest('aside,nav')))return 'done';
 if((id===3||id===4)&&/^(?:都|大家|你们|你們|全员|你)?(?:上线了|在线|在)吗[？?！!。]*$/.test(question.trim().split('\n').at(-1))&&/^(?:豆包|DeepSeek|我)?(?:在线|在|在的|已上线)[！!。.]?$/i.test(answer))return 'ack';
 const after=list('button,[role=button],[data-testid],.ds-icon-button').some(e=>
 (b.compareDocumentPosition(e)&4)&&!b.contains(e)&&!e.closest('aside,nav')&&
 /^(复制|复制回复|复制响应|复制内容|重新生成|Copy|Copy response|Regenerate|copy-button|copy-turn-action-button|message_action_copy|copy_message)$/i.test((e.ariaLabel||e.title||e.getAttribute('data-tooltip')||e.dataset.testid||e.innerText||'').trim()));
 return after?'done':'wait'
 }
 return answer
}