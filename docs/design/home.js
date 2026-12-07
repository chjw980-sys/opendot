const paths={Home:'M3 11 12 3l9 8v10h-6v-7H9v7H3z',Tasks:'m3 8 9-5 9 5-9 5z M3 12l9 5 9-5 M3 16l9 5 9-5',Memory:'M12 5C8 0 4 5 5 8c-4 2-3 7 0 8-1 4 4 7 7 3 3 4 8 1 7-3 3-1 4-6 0-8 1-3-3-8-7-3v14',Skills:'M3 3h7v7H3z M14 3h7v7h-7z M3 14h7v7H3z M14 14h7v7h-7z',Activity:'M2 12h5l3-8 4 16 3-8h5'};
'use strict';
const q = selector => document.querySelector(selector);
const area = q('#focus'), input = q('#request'), notice = q('#notice');
const example = '어제와 오늘의 점검표를 비교해서 다음 근무조에 넘길 메모를 만들어줘.';
const yesterday = {'냉각수 점검':'확인 필요','필터 교체':'예정','온도 기록':'정상'};
const today = {'냉각수 점검':'확인 완료','필터 교체':'부품 대기','온도 기록':'정상'};
const differences = Object.keys(today).filter(k => yesterday[k] !== today[k]);
const key = 'opendot.demo.handover.preference.v1';
const labels = {changes:'변경점부터',overview:'요약부터'};
let preference = null;
try {
  const saved = JSON.parse(localStorage.getItem(key));
  if (saved && Object.hasOwn(labels,saved.order) && typeof saved.source === 'string') preference = saved;
} catch {}
const history = [];
let run = null, tab = 'Home', phase = 'idle', timer, events = [];
const expressions = {Idle:['READY FOR YOU','좋은 저녁이에요.'],Thinking:['THINKING','점검표 두 장을 펼치고 있어요.'],Working:['WORKING','두 파일의 변경점을 찾고 있어요.'],Completed:['COMPLETED','인수인계 메모를 저장했어요.']};
function element(tag,text,cls){
  const e=document.createElement(tag);
  if(text!==undefined)e.textContent=text;
  if(cls)e.className=cls;
  return e;
}
function button(text,fn,cls){
  const b=element('button',text,cls); b.type='button'; b.onclick=fn; return b;
}
function controls(parent,...buttons){const row=element('div',undefined,'controls');row.append(...buttons);parent.append(row)}
function disclosure(parent,title,text){
  const d=element('details');d.append(element('summary',title),element('div',text,'paper'));parent.append(d);
}
function face(name,title,subtitle){
  q('#orb').src=name.toLowerCase()+'.svg';q('#status').textContent='● '+expressions[name][0];
  q('#greet').textContent=title||expressions[name][1];q('#subtitle').textContent=subtitle||'오늘은 어떤 일을 함께할까요?';
  q('.states').querySelectorAll('button').forEach(b=>b.setAttribute('aria-pressed',String(b.textContent===name)));
}
function remember(order,source){
  preference=order?{order,source}:null;
  try {
    if(preference)localStorage.setItem(key,JSON.stringify(preference));else localStorage.removeItem(key);
    notice.textContent=order?'보고서 순서를 기억했습니다. 다음 요청부터 적용합니다.':'기억을 삭제했습니다.';
  } catch {notice.textContent='이 브라우저에서는 현재 창에서만 기억을 관리할 수 있습니다.'}
}
function nav(name){
  tab=name;q('#home').hidden=name!=='Home';q('#page').hidden=name==='Home';
  q('nav').querySelectorAll('button').forEach(b=>b.setAttribute('aria-pressed',String(b.textContent===name)));
  render();
}
function renderPage(){
  const p=q('#page');p.replaceChildren(element('h2',tab));
  if(tab==='Memory'){
    p.append(element('p',preference?'인수인계 메모는 '+labels[preference.order]+' 표시합니다.':'승인한 보고서 선호가 없습니다.'));
    if(preference){
      p.append(element('p',preference.source,'source'));
      const next=preference.order==='changes'?'overview':'changes';
      controls(p,button(labels[next]+'로 수정',()=>{remember(next,'출처 · Memory에서 직접 수정');renderPage()}),button('기억 삭제',()=>{remember(null);renderPage()}));
    }
  }else if(tab==='Tasks'){
    if(!history.length)p.append(element('p','저장된 인수인계 메모가 없습니다.'));
    history.slice().reverse().forEach(item=>disclosure(p,'인수인계 메모 #'+item.id,item.text));
  }else if(tab==='Activity'){
    p.append(element('p',events.length?events.join(' · '):'아직 실행한 업무가 없습니다.'));
  }else p.append(element('p','점검표 비교 · 같은 점검 항목의 어제와 오늘 값을 대조합니다.'));
  controls(p,button('홈으로',()=>{nav('Home');q('nav button').focus()}));
}
function sourceDetails(){
  disclosure(area,'비교 근거 · 합성 점검표 2장',Object.keys(today).map(k=>k+'   '+yesterday[k]+' → '+today[k]).join('\n'));
}
function draft(){
  const changes='변경점\n'+differences.map(k=>'• '+k+'   '+yesterday[k]+' → '+today[k]).join('\n');
  const overview='업무 요약\n점검 '+Object.keys(today).length+'건 중 '+differences.length+'건이 변경됐습니다. 온도 기록은 정상입니다.';
  return (run.memory?.order==='changes'?[changes,overview]:[overview,changes]).concat('다음 근무조 확인\n필터 부품 입고 여부를 확인해 주세요.').join('\n\n');
}
function syncInput(){
  const busy=!['idle','done','stopped','error'].includes(phase);
  q('.send').disabled=busy||!input.value.trim();q('#example').disabled=busy;input.readOnly=busy;
}
function transition(to,message){
  phase=to;if(message){events.push(message);notice.textContent=message}render();
}
function start(){
  if(q('.send').disabled)return;
  clearTimeout(timer);run={id:history.length+1,request:input.value.trim(),memory:preference?{...preference}:null,text:''};
  transition('thinking','요청을 받았습니다.');
  timer=setTimeout(()=>{transition('working','두 점검표를 비교하고 있습니다.');
    timer=setTimeout(()=>{run.text=draft();transition('review','초안이 준비되었습니다. 저장할 내용을 확인하세요.')},950);
  },750);
}
function stop(failed){
  clearTimeout(timer);input.value=run.request;
  transition(failed?'error':'stopped',failed?'점검표 읽기 실패를 재현했습니다. 다시 시도할 수 있습니다.':'중단했습니다. 요청을 수정해 다시 보낼 수 있습니다.');
}
function editor(){
  run.editText=run.text;phase='edit';render();q('.edit').focus();
}
function save(){
  if(phase!=='review')return;
  history.push({id:run.id,text:run.text});input.value='';
  transition('done','검토한 초안을 이 창의 Tasks에 저장했습니다.');area.querySelector('summary')?.focus();
}
function render(){
  syncInput();if(tab!=='Home'){renderPage();return}
  q('#home').classList.toggle('compact',phase!=='idle');area.replaceChildren();
  if(phase==='idle'){
    face('Idle');area.append(element('span','TODAY’S FOCUS','eyebrow'),element('h2','다음 근무조에 남길 메모'),element('p','어제와 오늘의 점검표에서 바뀐 항목을 찾아 인수인계 초안으로 정리합니다.'));
    sourceDetails();return;
  }
  const text={thinking:'요청 접수',working:'점검표 비교 중',review:'저장 전 검토',edit:'초안 수정',done:'저장 완료',error:'읽기 실패',stopped:'작업 중단'};
  const emotion={thinking:'Thinking',working:'Working',review:'Idle',edit:'Idle',done:'Completed',error:'Idle',stopped:'Idle'};
  face(emotion[phase],({review:'초안을 확인해 주세요.',edit:'어떤 내용을 바꿀까요?',error:'점검표를 읽지 못했어요.',stopped:'작업을 멈췄어요.'})[phase],text[phase]);
  const statusLabel={review:'AWAITING APPROVAL',edit:'EDITING',error:'ERROR',stopped:'STOPPED'};
  q('#status').textContent='● '+(statusLabel[phase]||expressions[emotion[phase]][0]);
  area.append(element('span','내 요청','eyebrow'),element('p',run.request));
  if(['thinking','working'].includes(phase)){
    sourceDetails();controls(area,button('중단',()=>stop(false)),button('실패 재현',()=>stop(true),'link'));return;
  }
  if(['error','stopped'].includes(phase)){controls(area,button('다시 시도',start,'primary'));return}
  area.append(element('h2','교대 인수인계 메모 #'+run.id),element('p','저장 위치 · 이 창의 Tasks','source'));
  if(run.memory){
    disclosure(area,'적용한 기억 1개',labels[run.memory.order]+' 표시\n'+run.memory.source);
  }
  if(phase==='edit'){
    const edit=element('textarea',undefined,'edit');edit.setAttribute('aria-label','초안 본문');edit.rows=10;edit.value=run.editText??run.text;
    const apply=button('수정 반영',()=>{run.text=edit.value.trim();transition('review','수정한 초안을 다시 확인하세요.');area.querySelector('.primary').focus()},'primary');
    apply.disabled=!edit.value.trim();edit.oninput=()=>{run.editText=edit.value;apply.disabled=!edit.value.trim()};area.append(edit);controls(area,apply,button('수정 취소',()=>{transition('review');area.querySelector('.primary').focus()}));return;
  }
  area.append(element('pre',run.text,'paper'));sourceDetails();
  if(phase==='review'){
    controls(area,button('승인하고 저장',save,'primary'),button('수정 요청',editor),button('저장 거절',()=>{stop(false);area.querySelector('button').focus()}));return;
  }
  controls(area,button('다음에도 변경점부터 보여줘',()=>{remember('changes','출처 · 인수인계 메모 #'+run.id+'에서 사용자 승인');render()}),button('기억 관리',()=>nav('Memory')),button('다음 요청',()=>{input.value=example;syncInput();input.focus()}));
}
Object.keys(paths).forEach(name=>{
  const b=button(name,()=>nav(name));
  b.insertAdjacentHTML('afterbegin','<svg aria-hidden="true" width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6"><path d="'+paths[name]+'"/></svg>');
  q('nav').append(b);
});
Object.keys(expressions).forEach(name=>q('.states').append(button(name,()=>face(name))));
q('#example').onclick=()=>{input.value=example;syncInput();input.focus()};
input.oninput=syncInput;let composing=false;
input.oncompositionstart=()=>composing=true;input.oncompositionend=()=>composing=false;
input.onkeydown=e=>{if(e.key==='Enter'&&!e.shiftKey&&!composing&&!e.isComposing&&e.keyCode!==229){e.preventDefault();start()}};
q('form').onsubmit=e=>{e.preventDefault();start()};
nav('Home');


