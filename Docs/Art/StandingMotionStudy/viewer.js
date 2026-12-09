"use strict";
const byId=id=>document.getElementById(id);
const order=Object.keys(rigs);
for(const hero of [true,false]){
  const group=document.createElement("optgroup");group.label=hero?"아군 캐릭터":"적 몬스터";
  for(const item of roster.filter(i=>i.hero===hero).sort((a,b)=>order.indexOf(a.id)-order.indexOf(b.id))){
    group.append(new Option(item.name,item.id));
  }
  byId("actor").append(group);
}
const clamp=t=>Math.min(1,Math.max(0,t));
function smooth(t){t=clamp(t);return t*t*(3-2*t)}
function weight(x,y,a,b,r){
  const vx=b[0]-a[0],vy=b[1]-a[1];
  const t=clamp(((x-a[0])*vx+(y-a[1])*vy)/(vx*vx+vy*vy||1));
  const d=Math.hypot(x-a[0]-t*vx,y-a[1]-t*vy);
  return 1-smooth((d-r*.55)/(r+5));
}
const idleLevels=[0,.45,1,.7,.18,-.35];
const swing=[-.64, .55, 1,.66,.25,0];
const breathTimes=[0,.31,.60,.90,1.18,1.40], swingTimes=[0,.04,.078,.128,.19,.245];
let item,rig,maps=new Map(),mode="idle",time=0,paused=false,loop=false,chain=0,previous=performance.now(),lastKey="";
const mapCanvas=document.createElement("canvas");mapCanvas.width=196;mapCanvas.height=266;
const mapCtx=mapCanvas.getContext("2d");
// Backward sampling rotates each weapon/hand about its pivot. Coordinates outside the silhouette
// are included in the field so transparent edges travel with the weapon.
function makeMap(mode,index){
  const attack=mode==="attack",v=(attack?swing:idleLevels)[index],dir=rig.dir;
  const anchor=rig.anchor||181;
  // Integrate a smooth velocity field backwards. Adjacent texels stay adjacent at the elbow
  // and thin silhouettes (blades, bowstrings) move into the transparent margin intact.
  const w=mapCanvas.width,h=mapCanvas.height,field=new Float32Array(w*h*2);
  for(let iy=0;iy<h;iy++)for(let ix=0;ix<w;ix++){
    const x=ix-27.5,y=iy-27.5,upper=1-smooth((y-78)/(anchor-78));
    let vx=0,vy=0,sum=0;
    for(const b of rig.bones){
      const k=weight(x,y,b.from,b.to,b.radius);
      if(!k)continue;
      const angle=b.angle*Math.PI/180;
      vx+=k*(b.dx-angle*(y-b.pivot[1]));
      vy+=k*(b.dy+angle*(x-b.pivot[0]));
      sum+=k;
    }
    const head=rig.head,protect=head?smooth((Math.hypot(x-head[0],y-head[1])-head[2])/11):1;
    const strength=(attack?.62:.075)*v*protect/Math.max(1,sum);
    let sx=(attack?dir*2.2:.4)*v*upper+vx*strength;
    let sy=(attack?.7:-1.45)*v*upper+vy*strength;
    if(rig.bow && attack){
      const bowX=115-(y-8)*.12;
      const pull=(1-smooth(Math.abs(x-bowX)/9))*Math.max(0,1-Math.abs(y-88)/80);
      sx-=pull*([5,1,0,0,0,0][index]);
    }
    const j=(iy*w+ix)*2;field[j]=sx;field[j+1]=sy;
  }
  const pixels=mapCtx.createImageData(w,h),data=pixels.data;
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){
    let px=x,py=y;
    for(let step=0;step<6;step++){
      const cx=Math.max(0,Math.min(w-2,px)),cy=Math.max(0,Math.min(h-2,py));
      const ax=Math.floor(cx),ay=Math.floor(cy),fx=cx-ax,fy=cy-ay;
      const a=(ay*w+ax)*2,b=a+2,c=a+w*2,d=c+2;
      px-=((field[a]*(1-fx)+field[b]*fx)*(1-fy)+(field[c]*(1-fx)+field[d]*fx)*fy)/6;
      py-=((field[a+1]*(1-fx)+field[b+1]*fx)*(1-fy)+(field[c+1]*(1-fx)+field[d+1]*fx)*fy)/6;
    }
    const p=(y*w+x)*4;
    data[p]=255*(.5+(px-x)/56);data[p+1]=255*(.5+(py-y)/56);data[p+2]=128;data[p+3]=255;
  }
  mapCtx.putImageData(pixels,0,0);
  return mapCanvas.toDataURL();
}
function frame(){
  const t=mode==="idle"?breathTimes:swingTimes;
  let f=0;while(f+1<t.length&&time>=t[f+1]-1e-9)f++;return f;
}
function render(){
  const i=frame(),key=mode+i;
  if(key===lastKey)return;
  lastKey=key;
  archerFrame(rig.bow && mode==="attack" && i<5,i);
  if((mode==="idle"?idleLevels:swing)[i]===0){byId("pose").removeAttribute("filter")}
  else{
    if(!maps.has(key))maps.set(key,makeMap(mode,i));
    byId("field").setAttribute("href",maps.get(key));byId("pose").setAttribute("filter","url(#motion)");
  }
  byId("info").textContent=(mode==="idle"?"대기":"공격")+" "+(i+1)+" / 6";
  byId("scrub").value=i;
}
function setPause(b){paused=b;byId("pause").textContent=b?"재생":"일시정지";previous=performance.now()}
function setLoop(b){loop=b;byId("loop").setAttribute("aria-pressed",String(b))}
function start(m){mode=m;time=0;chain=0;setPause(false);render()}
function choose(){
  item=roster.find(i=>i.id===byId("actor").value);rig=rigs[item.id];maps.clear();lastKey="";
  for(const id of ["original","moving"])byId(id).setAttribute("href",item.src);
  for(const g of document.querySelectorAll(".facing"))g.setAttribute("transform",item.flip?"translate(140 0) scale(-1 1)":"translate(0)");
  byId("gesture").textContent=rig.move;setLoop(false);start("idle");
  // Warm all discrete poses before the user tests a fast restart.
  for(const m of ["idle","attack"])for(let i=0;i<6;i++)if((m==="idle"?idleLevels:swing)[i])maps.set(m+i,makeMap(m,i));
  previous=performance.now();
}
byId("actor").onchange=choose;
byId("idle").onclick=()=>{setLoop(false);start("idle")};
byId("attack").onclick=()=>{setLoop(false);start("attack")};
byId("combo").onclick=()=>{setLoop(false);start("attack");chain=2};
byId("loop").onclick=()=>{setLoop(!loop);start(loop?"attack":"idle")};
byId("pause").onclick=()=>setPause(!paused);
byId("scrub").oninput=e=>{setPause(true);chain=0;time=(mode==="idle"?breathTimes:swingTimes)[Number(e.target.value)];render()};
for(const [id,cls] of [["overlay","overlap"],["zoom","large"]])byId(id).onclick=()=>{
  const b=byId("stage").classList.toggle(cls);byId(id).setAttribute("aria-pressed",String(b));
  byId("caption").textContent=byId("stage").classList.contains("overlap")?"원본 겹쳐 보기":"동작";
};
function tick(now){
  const dt=(now-previous)/1000;previous=now;
  if(!paused){
    time+=dt*Number(byId("speed").value);
    while(mode==="attack"&&chain&&time>=.1){chain--;time-=.1}
    if(mode==="attack"&&time>=.30){
      if(loop)time%=.30;else{time-=.30;mode="idle"}
    }
    if(mode==="idle")time%=1.6;
    render();
  }
  requestAnimationFrame(tick);
}
const query=new URLSearchParams(location.search);
byId("actor").value=rigs[query.get("id")]?query.get("id"):"Allen";
choose();
if(query.has("frame")){
  mode=query.get("pose")==="attack"?"attack":"idle";setPause(true);
  time=(mode==="idle"?breathTimes:swingTimes)[Math.max(0,Math.min(5,Number(query.get("frame"))||0))];render();
}
requestAnimationFrame(tick);


