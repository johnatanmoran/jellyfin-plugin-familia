const {JSDOM}=require('jsdom'), assert=require('node:assert/strict');
const calls=[];
const dom=new JSDOM(require('fs').readFileSync('panel.html','utf8'),{
 runScripts:'dangerously',beforeParse(w){
 w.confirm=()=>true;
 w.ApiClient={getUrl:path=>path,getImageUrl:()=>'',ajax:async({type,url})=>{
 if(type==='POST'){calls.push(url);return}
 if(url.endsWith('Profiles'))return [{Id:'p',Name:'Ana',Level:2},{Name:'Admin',Admin:true}];
 return [1,2,3].map(Id=>({Id,Name:'Film '+Id,Level:-1}));
 }};
 }});
const q=s=>dom.window.document.querySelector(s),tick=()=>new Promise(r=>setImmediate(r));
(async()=>{
 await tick();
 const card=q('article');card.setPointerCapture=()=>{};
 for(const [x,y,n] of [[-90,0,0],[0,-90,1],[90,0,2]]){
 const event={isPrimary:true,button:0,clientX:0,clientY:0,pointerId:1};
 card.onpointerdown(event);card.onpointerup({...event,clientX:x,clientY:y});await tick();
 assert.equal(calls.at(-1),'Familia/Items/'+(n+1)+'/'+n+'/-1');
 }
 assert(card.hidden);q('#undoFam').click();await tick();
 assert.equal(calls.at(-1),'Familia/Items/3/-1/2');assert.equal(q('h2').textContent,'Film 3');
 const s=q('#profilesFam select');s.value=0;s.onchange();await tick();
 assert.equal(calls.at(-1),'Familia/Profiles/p/0');assert.equal(s.value,'0');
 console.log('OK');
})();
