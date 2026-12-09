"use strict";
const $ = id => document.getElementById(id);
// Anchors are measured on the approved 1024 × 1536 sprites and the attack sheets.
const monsters = [
  {name:"고블린 대도", id:"GoblinMasterThief", slug:"goblin-master-thief", anchor:[229,1444], feet:[[118,680],[826,680],[1659,680]], cuts:[0,724,1510,2172], scale:2.03, lift:20,
   idle:["기본 자세","무릎 굽히기","무게중심 낮추기"], attack:["낮게 파고들기","단검 찌르기","단검 회수"]},
  {name:"고블린 주술사", id:"GoblinShaman", slug:"goblin-shaman", anchor:[255,1486], feet:[[230,705],[954,705],[1678,705]], cuts:[0,724,1448,2172], scale:2.05, lift:-22,
   idle:["기본 자세","들숨","주문 든 손 들기"], attack:["손바닥 열기","실명 주문 방출","잔향 거두기"]},
  {name:"고블린 족장", id:"GoblinChieftain", slug:"goblin-chieftain", anchor:[228,1455], feet:[[149,691],[818,691],[1615,693]], cuts:[0,724,1448,2172], scale:2.07, lift:9,
   idle:["기본 자세","들숨","어깨와 도끼 들기"], attack:["도끼 휘두르기","사선 내려찍기","도끼 회수"]}
];
const durations = {demo:2400,idle:2100,attack:300,burst:1400};
let mode="demo",elapsed=0,paused=false,reference=false,previous=0;
const idleAt = ms => ms<900?0:ms<1260?1:ms<1700?2:1;
const attackAt = ms => ms<45?0:ms<180?1:2;
function poseAt(mode,ms){
  if(mode==="demo" && ms>=2100) return ["attack",attackAt(ms-2100)];
  if(mode==="attack") return ["attack",attackAt(ms)];
  if(mode==="burst"){
    if(ms<500) return ["attack",attackAt(ms-Math.min(2,Math.floor(ms/100))*100)];
    return ["idle",idleAt(ms-500)];
  }
  return ["idle",idleAt(ms)];
}
async function bitmap(src){
  const image=new Image();
  image.src=src;
  await image.decode();
  return image;
}
async function mount(m){
  const figure=document.createElement("figure"), title=document.createElement("h2");
  const canvas=document.createElement("canvas"), caption=document.createElement("figcaption");
  canvas.width=764;canvas.height=632;
  canvas.setAttribute("aria-label",m.name+" 전신");
  title.textContent=m.name;figure.append(title,canvas,caption);$("stage").append(figure);
  const base="../../../Assets/_Project/Art/Monsters/"+m.id+"/"+m.slug+"-standing-approved.png";
  const [original,mid,peak,attack]=await Promise.all([base,m.slug+"-idle-1.png",m.slug+"-idle-2.png",m.slug+"-attack.png"].map(bitmap));
  const idle=[original,mid,peak],ctx=canvas.getContext("2d");
  let last="";
  return (kind,index,comparing)=>{
    const key=kind+index+comparing;
    if(key===last)return;
    last=key;
    ctx.resetTransform();ctx.clearRect(0,0,canvas.width,canvas.height);
    // Face the player on the left, retaining the original portrait's scale and planted foot/root.
    ctx.scale(.4,.4);ctx.translate(1024+495,70+m.lift);ctx.scale(-1,1);
    if(comparing || kind==="idle") ctx.drawImage(idle[comparing?0:index],0,0);
    else{
      const start=m.cuts[index], cellWidth=m.cuts[index+1]-start;
      ctx.translate(m.anchor[0],m.anchor[1]);ctx.scale(m.scale,m.scale);
      ctx.translate(-m.feet[index][0],-m.feet[index][1]);
      ctx.drawImage(attack,start,0,cellWidth,attack.height,start,0,cellWidth,attack.height);
    }
    caption.textContent=comparing?"확정 원본":(kind==="idle"?"대기":"공격")+" "+(index+1)+" / 3 · "+m[kind][index];
  };
}
let views=[];
function paint(){
  const [kind,index]=poseAt(mode,elapsed);
  for(const view of views)view(kind,index,reference);
  $("seek").max=durations[mode]-1;$("seek").value=Math.floor(elapsed);
  $("clock").value=(elapsed/1000).toFixed(2)+"초";$("pause").textContent=paused?"재생":"일시정지";
  $("reference").setAttribute("aria-pressed",String(reference));
  document.querySelectorAll("[data-mode]").forEach(b=>b.setAttribute("aria-pressed",String(b.dataset.mode===mode)));
}
function start(next){
  mode=next;elapsed=0;reference=false;paused=false;previous=performance.now();paint();
}
function tick(now){
  if(!paused&&!reference) elapsed=(elapsed+(now-previous)*Number($("speed").value))%durations[mode];
  previous=now;paint();requestAnimationFrame(tick);
}
document.querySelectorAll("[data-mode]").forEach(b=>b.onclick=()=>start(b.dataset.mode));
$("reference").onclick=()=>{reference=!reference;previous=performance.now();paint()};
$("pause").onclick=()=>{paused=!paused;previous=performance.now();paint()};
$("seek").oninput=()=>{paused=true;reference=false;elapsed=Number($("seek").value);paint()};
Promise.all(monsters.map(mount)).then(loaded=>{
  views=loaded;$("status").textContent="";previous=performance.now();requestAnimationFrame(tick);
}).catch(()=>{$("status").textContent="이미지를 열 수 없습니다. 프로젝트 안의 원래 위치에서 이 페이지를 열어 주세요."});
