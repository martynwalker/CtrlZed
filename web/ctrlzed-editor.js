(()=>{

'use strict';
const el=(tag,text)=>{const e=document.createElement(tag);if(text!==undefined)e.textContent=text;return e};
const sizeMap=[0,9,10,12,14,16,18,24];
const valid=s=>{try{const u=new URL(s);return ['http:','https:'].includes(u.protocol)&&!u.username&&!u.password?u.href:null}catch{return null}};
function download(blob,name){
 const a=el('a');a.href=URL.createObjectURL(blob);a.download=name;a.click();setTimeout(()=>URL.revokeObjectURL(a.href),30000)
}
function render(box,value){
 box.replaceChildren();
 for(const para of value.paragraphs){
  const p=el('p');
  for(const run of para.runs){
   const a=el(run.href&&valid(run.href)?'a':'span',run.text);
   if(a.tagName==='A')a.href=valid(run.href);
   if(run.bold)a.style.fontWeight='bold';if(run.italic)a.style.fontStyle='italic';
   if(run.sizePt)a.style.fontSize=run.sizePt+'pt';
   p.append(a)
  }
  if(!p.textContent)p.append(el('br'));box.append(p)
 }
}
function read(box,attachments){
 const paragraphs=[];let current=null;
 function line(){current={runs:[]};paragraphs.push(current)}
 function visit(node,style){
  if(node.nodeType===3){if(!current)line();if(node.data)current.runs.push({text:node.data,...style});return}
  if(node.nodeType!==1)return;
  if(node.tagName==='BR'){if(!current)line();if(node.nextSibling)line();return}
  const block=['P','DIV','LI'].includes(node.tagName);
  if(block)line();
  const css=getComputedStyle(node),a=node.closest('a');
  const fmt={sizePt:Math.round(parseFloat(css.fontSize)*.75)};
  if(Number(css.fontWeight)>=600)fmt.bold=true;
  if(css.fontStyle==='italic')fmt.italic=true;
  if(a&&valid(a.href))fmt.href=valid(a.href);
  for(const child of node.childNodes)visit(child,fmt);
  if(block)current=null
 }
 for(const child of box.childNodes)visit(child,{sizePt:12});
 if(!paragraphs.length)line();
 return {schema:'ctrlzed.richtext',version:1,paragraphs,attachments:attachments.slice()}
}
class CtrlZedEditor extends HTMLElement{
 connectedCallback(){
 if(this.mounted)return;this.mounted=true;
 const adapter=this.adapter,locked=!!adapter.readOnly,name=this.dataset.name||'Editor';
 this.innerHTML='<div class="row"><h2></h2><output aria-live="polite"></output></div><div class="tools" role="group" aria-label="Formatting"></div><article contenteditable="true" role="textbox" aria-multiline="true"></article><div class="files"></div><div class="notice" role="status"></div><footer><small></small><label><input type="checkbox"> Auto</label></footer>';
 const q=s=>this.querySelector(s),box=q('article'),tools=q('.tools'),status=q('output'),note=q('.notice'),foot=q('footer'),auto=q('input');
 q('h2').textContent=name;box.setAttribute('aria-label',name);
 let rev,dirty=false,files,attachments,range,timer,blocked=false;
 function button(parent,label,action){const b=el('button',label);b.type='button';b.onclick=action;parent.append(b);return b}
 const counts=()=>{q('small').textContent=(box.innerText.trim().match(/\S+/g)||[]).length+' words'};
 function schedule(){clearTimeout(timer);if(auto.checked&&dirty&&!blocked)timer=setTimeout(save,950)}
 let history=[],cursor=0;
 function record(){
  const doc=read(box,[]);
  const snapshot=JSON.stringify(doc);
  if(history[cursor]===snapshot)return;
  history.splice(cursor+1);history.push(snapshot);
  if(history.length>120)history.shift();
  cursor=history.length-1
 }
 function step(delta){
  const next=cursor+delta;if(next<0||next>=history.length)return;
  cursor=next;render(box,JSON.parse(history[cursor]));range=null;box.focus();
  const r=document.createRange();r.selectNodeContents(box);r.collapse(false);
  getSelection().removeAllRanges();getSelection().addRange(r);change()
 }
 let serial=0,busy=false,queued=false,ready=false;
 function change(){serial++;dirty=true;status.textContent='Unsaved · r'+rev;counts();schedule()}
 function drawFiles(){
  const area=q('.files');area.replaceChildren();
  for(const f of attachments){
   const row=el('div');area.append(row);
   button(row,f.name+' · '+Math.ceil(f.sizeBytes/1024)+' KB',()=>download(files.get(f.id),f.name));
   if(!locked)button(row,'Remove',()=>{attachments=attachments.filter(a=>a.id!==f.id);files.delete(f.id);drawFiles();change()})
  }
 }
 async function load(){
  if(busy)return;
  busy=true;clearTimeout(timer);thisPanel.inert=true;status.textContent='Loading…';
  try{
   const snapshot=await adapter.load();
   if(snapshot.value.schema!=='ctrlzed.richtext'||snapshot.value.version!==1)throw Error('Unsupported document format');
   rev=snapshot.revision;attachments=snapshot.value.attachments.slice();files=new Map(snapshot.files);
   render(box,snapshot.value);history=[];cursor=0;record();range=null;dirty=blocked=false;note.replaceChildren();drawFiles();counts();
   ready=true;status.textContent=(locked?'Read-only':'Saved')+' · r'+rev;
  }catch(error){status.textContent='Load failed';note.textContent=error.message+' · Check browser storage and retry.'}
  finally{thisPanel.inert=false;busy=false;box.contentEditable=String(ready&&!locked);thisPanel.dataset.ready=String(ready)}
 }
 function reload(){if(!dirty||confirm('Discard this draft and load the latest saved revision?'))load()}
 async function save(){
  if(locked||!ready||!dirty)return;
  if(busy){queued=true;return}
  clearTimeout(timer);busy=true;const stamp=serial;status.textContent='Saving…';note.replaceChildren();
  try{
   const latest=await adapter.save(rev,read(box,attachments),new Map(files));
   if(!latest.conflict){
    rev=latest.revision;dirty=stamp!==serial;blocked=false;
    status.textContent=(dirty?'Unsaved':'Saved')+' · r'+rev;return
   }
   blocked=true;status.textContent='Conflict · draft retained';
   note.append(el('strong','Saved revision '+latest.revision),el('p',latest.value.paragraphs.map(p=>p.runs.map(r=>r.text).join('')).join('\n')+'\nFiles: '+(latest.value.attachments.map(a=>a.name).join(', ')||'none')));
   button(note,'Reload saved',reload);
   button(note,'Use reconciled draft',()=>{if(confirm('Replace revision '+latest.revision+' with this draft, including its file list?')){rev=latest.revision;save()}})
  }catch(error){blocked=true;status.textContent='Unsaved';note.append(el('p',error.message+'. Your draft is intact. Check storage or disable failure simulation.'));button(note,'Retry',save)}
  finally{busy=false;const retry=queued;queued=false;if(!blocked&&retry&&dirty)save();else schedule()}
 }
 const thisPanel=this;
 auto.onchange=schedule;
 box.oninput=()=>{record();change()};
 box.onbeforeinput=e=>{if(e.inputType==='historyUndo'||e.inputType==='historyRedo'){e.preventDefault();step(e.inputType==='historyUndo'?-1:1)}};
 box.onpaste=e=>{
  e.preventDefault();
  const data=e.clipboardData;
  const source=data.getData('text/html');
  if(!source){document.execCommand('insertText',false,data.getData('text/plain'));return}
  const parsed=new DOMParser().parseFromString(source,'text/html');
  const clean=el('div');
  function copy(node,to){
   if(node.nodeType===3){to.append(elText(node.data));return}
   if(node.nodeType!==1||['SCRIPT','STYLE','OBJECT','IFRAME','SVG','IMG'].includes(node.tagName))return;
   const tag=['B','I','STRONG','EM','P','DIV','BR','A'].includes(node.tagName)?node.tagName:'SPAN';
   const out=el(tag);
   if(tag==='A'&&valid(node.getAttribute('href')))out.href=valid(node.getAttribute('href'));
   if(['bold','700','800','900'].includes(node.style.fontWeight))out.style.fontWeight='bold';
   if(node.style.fontStyle==='italic')out.style.fontStyle='italic';
   const pt=parseFloat(node.style.fontSize)*(node.style.fontSize.endsWith('px')?.75:1);
   if(pt>=8&&pt<=32)out.style.fontSize=pt+'pt';
   for(const child of node.childNodes)copy(child,out);
   to.append(out)
  }
  function elText(text){return document.createTextNode(text)}
  for(const node of parsed.body.childNodes)copy(node,clean);
  document.execCommand('insertHTML',false,clean.innerHTML)
 };box.ondrop=e=>e.preventDefault();
 box.onclick=e=>{if(e.target.closest('a'))e.preventDefault()};
 function remember(){const s=getSelection();if(s.rangeCount&&box.contains(s.anchorNode)&&box.contains(s.focusNode))range=s.getRangeAt(0).cloneRange()}
 box.onkeyup=box.onmouseup=box.onblur=remember;
 function restore(){box.focus();if(range&&box.contains(range.startContainer)){const s=getSelection();s.removeAllRanges();s.addRange(range)}}
 function cmd(action,value){restore();document.execCommand(action,false,value);remember();counts()}
 tools.onmousedown=e=>{remember();if(e.target.tagName==='BUTTON')e.preventDefault()};
 const bold=button(tools,'B',()=>cmd('bold'));bold.title='Bold';bold.setAttribute('aria-label','Bold');bold.style.fontWeight='bold';
 const italic=button(tools,'I',()=>cmd('italic'));italic.title='Italic';italic.setAttribute('aria-label','Italic');italic.style.fontStyle='italic';
 const size=el('select');size.setAttribute('aria-label','Point size');sizeMap.slice(1).forEach((n,i)=>size.add(new Option(n+' pt',i+1)));tools.append(size);
 size.value='3';size.onchange=()=>cmd('fontSize',size.value);
 document.addEventListener('selectionchange',()=>{
  if(!box.contains(getSelection().anchorNode))return;remember();
  for(const b of [bold,italic])b.setAttribute('aria-pressed',document.queryCommandState(b.title.toLowerCase()));
  const n=getSelection().anchorNode;const px=parseFloat(getComputedStyle(n.nodeType===1?n:n.parentElement).fontSize);
  if(document.activeElement!==size)size.value=String(sizeMap.indexOf(Math.round(px*.75)))
 });
 function link(){restore();if(!getSelection().toString()){alert('Select the words to link first.');return}
  const url=prompt('Web address. Leave empty to remove a link.','https://');if(url===null)return;
  if(!url)return cmd('unlink');if(!valid(url))return alert('Enter an HTTP or HTTPS address without login details.');cmd('createLink',valid(url))
 }
 button(tools,'Link',link);button(tools,'Undo',()=>step(-1));button(tools,'Redo',()=>step(1));
 box.onkeydown=e=>{if(locked)return;if((e.ctrlKey||e.metaKey)&&['z','y'].includes(e.key.toLowerCase())){e.preventDefault();step(e.shiftKey||e.key.toLowerCase()==='y'?1:-1);return}if((e.ctrlKey||e.metaKey)&&['k','s'].includes(e.key.toLowerCase())){e.preventDefault();e.key.toLowerCase()==='k'?link():save()}};
 const picker=el('input');picker.type='file';picker.multiple=true;picker.accept='.pdf,.docx,.jpg,.jpeg,.png';picker.hidden=true;tools.append(picker);
 button(tools,'Attach',()=>picker.click());
 picker.onchange=()=>{for(const f of picker.files){
  if(!/\.(pdf|docx|jpe?g|png)$/i.test(f.name)||f.size>10*1024*1024){alert('Use PDF, DOCX, JPEG or PNG up to 10 MB.');continue}
  const id=crypto.randomUUID();files.set(id,f);attachments.push({id,name:f.name,sizeBytes:f.size,mediaType:f.type});drawFiles();change()
 }picker.value=''};
 button(foot,'Reload',reload);button(foot,'Export',()=>download(new Blob([JSON.stringify(read(box,attachments),null,2)],{type:'application/json'}),name+'.json'));
 if(!locked)button(foot,'Save',save).className='primary';else{tools.hidden=true;auto.parentElement.hidden=true}
 window.addEventListener('beforeunload',e=>{if(dirty){e.preventDefault();e.returnValue=true}});
 this.reload=reload;load();
 }
}
customElements.define('ctrlzed-editor',CtrlZedEditor);

})();
