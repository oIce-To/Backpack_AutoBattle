"use strict";
const $=id=>document.getElementById(id);
const NS="http://www.w3.org/2000/svg";
function svg(tag,attrs,parent){const e=document.createElementNS(NS,tag);for(const [k,v] of Object.entries(attrs))e.setAttribute(k,v);parent.append(e);return e}
const transitions={
 allen:{scale:1502/909,split:730,anchor:[[575,990],[1340,991]]},
 serena:{scale:1458/978,split:750,anchor:[[239,994],[927,994]]}
};
const actionText={
 allen:["검 들어 올리기","머리 위로 감기","앞발을 디디며 베기","검 끝 따라가기","무게중심 회수","기본 자세"],
 serena:["화살 걸기","활 들어 올리기","뺨까지 당겨 조준","시위 놓기","활 내리기","기본 자세"]
};
const idleCount=16, idleDuration=2.2,attackDuration=.30,attackTimes=[0,.034,.078,.133,.198,.268];
const scene={};
function makeHero(id,r){
 const panel=document.createElement("figure");panel.className="panel";panel.innerHTML="<h2>"+r.name+"</h2>";$("stage").append(panel);
 const root=svg("svg",{class:"actor",viewBox:"-352 -150 1728 1790",role:"img","aria-label":r.name+" 전신 자세"},panel);
 const defs=svg("defs",{},root),face=svg("g",{transform:r.flip?"translate(1024 0) scale(-1 1)":"translate(0)"},root);
 const src="../../../Assets/_Project/Art/Characters/"+(id==="allen"?"Allen":"Serena")+"/"+id+"-standing-approved.png";
 svg("image",{class:"original",href:src,width:1024,height:1536},face);
 const moving=svg("g",{class:"moving"},face);
 const rest=svg("image",{href:src,width:1024,height:1536},moving);
 const filter=svg("filter",{id:id+"-bend",x:-192,y:-128,width:1408,height:1792,filterUnits:"userSpaceOnUse",primitiveUnits:"userSpaceOnUse","color-interpolation-filters":"sRGB"},defs);
 const field=svg("feImage",{x:-192,y:-128,width:1408,height:1792,preserveAspectRatio:"none",result:"rig"},filter);
 svg("feDisplacementMap",{in:"SourceGraphic",in2:"rig",xChannelSelector:"R",yChannelSelector:"G",scale:240},filter);
 function cel(file,cell,scale,textureSize){
   const [left,top,w,h,ax,ay]=cell;
   const g=svg("g",{display:"none",transform:"translate("+r.anchor.join(" ")+") scale("+scale+") translate("+(-ax)+" "+(-ay)+")"},moving);
   const viewport=svg("svg",{x:left,y:top,width:w,height:h,viewBox:[left,top,w,h].join(" "),overflow:"hidden"},g);
   svg("image",{href:id+"-"+file+".png",width:textureSize[0],height:textureSize[1]},viewport);
   return g;
 }
 const tr=transitions[id],t=tr.split;
 const entry=cel("transitions",[0,0,t,1024,...tr.anchor[0]],tr.scale,[1536,1024]);
 const actions=r.cels.map(c=>cel("poses",c,r.ratio,[1254,1254]));
 const exit=cel("transitions",[t,0,1536-t,1024,...tr.anchor[1]],tr.scale,[1536,1024]);
 const caption=document.createElement("figcaption");panel.append(caption);
 return {rest,images:[entry,...actions,exit],panel,caption,field,maps:[]};
}
// Inverse piecewise affine skinning. Rigid point sets preserve the head and equipment,
// and both soles register to exactly the same points through the weight shift.
function idleField(id,index){
 const r=heroData[id],source=[],dest=[],phase=index/idleCount*2*Math.PI;
 for(const [part,points] of Object.entries(r.groups)){
   const [cx,cy,dx,dy,deg]=r.moves[part];
   const lag=/hair|cape|shield|wrist|blade|bow$/.test(part)?.27:/knee/i.test(part)?-.14:0;
   const wave=p=>.48*(1-Math.cos(p))+.20*Math.sin(p);
   const t=wave(phase-lag)-wave(-lag);
   const angle=deg*t*Math.PI/180,c=Math.cos(angle),s=Math.sin(angle);
   for(const [x,y] of points){
     source.push([x,y]);dest.push([cx+(x-cx)*c-(y-cy)*s+dx*t,cy+(x-cx)*s+(y-cy)*c+dy*t]);
   }
 }
 const corners=[[-384,-256],[1408,-256],[1408,1760],[-384,1760]];
 source.push(...corners);dest.push(...corners);
 const cv=document.createElement("canvas");cv.width=352;cv.height=448;const ctx=cv.getContext("2d"),map=ctx.createImageData(cv.width,cv.height);
 for(const [a,b,c] of triangles[id]){
   const [x,y]=dest[a],ux=dest[b][0]-x,uy=dest[b][1]-y,vx=dest[c][0]-x,vy=dest[c][1]-y,det=ux*vy-uy*vx;
   if(det<.001)continue;
   const displacement=[a,b,c].map(i=>[source[i][0]-dest[i][0],source[i][1]-dest[i][1]]);
   const xx=[x,x+ux,x+vx].map(v=>(v+192)/4),yy=[y,y+uy,y+vy].map(v=>(v+128)/4);
   const lastX=Math.min(351,Math.ceil(Math.max(...xx))),lastY=Math.min(447,Math.ceil(Math.max(...yy)));
   for(let j=Math.max(0,Math.floor(Math.min(...yy)));j<=lastY;j++)for(let i=Math.max(0,Math.floor(Math.min(...xx)));i<=lastX;i++){
     const rx=i*4-190-x,ry=j*4-126-y,wb=(rx*vy-ry*vx)/det,wc=(ux*ry-uy*rx)/det,wa=1-wb-wc;
     if(Math.min(wa,wb,wc)<-1e-7)continue;
     const p=(j*352+i)*4;
     for(let k=0;k<2;k++)map.data[p+k]=255*(.5+(wa*displacement[0][k]+wb*displacement[1][k]+wc*displacement[2][k])/240);
     map.data[p+3]=255;
   }
 }
 ctx.putImageData(map,0,0);return cv.toDataURL();
}
for(const [id,r] of Object.entries(heroData))scene[id]=makeHero(id,r);
let mode="idle",elapsed=0,frozen=false,repeating=false,chain=0,reference=false,stamp=performance.now(),last="";
function frame(){if(mode==="idle")return Math.min(15,Math.floor(elapsed/idleDuration*idleCount));let i=0;while(i<5&&elapsed>=attackTimes[i+1])i++;return i}
function draw(force=false){
 const f=frame(),key=mode+f+reference;if(!force&&last===key)return;last=key;
 for(const [id,actor] of Object.entries(scene)){
   actor.panel.classList.toggle("current",reference);
   actor.images.forEach((image,i)=>image.setAttribute("display",mode==="attack"&&f===i?"inline":"none"));
   actor.rest.setAttribute("display",mode==="idle"||f===5?"inline":"none");
   if(mode==="idle"&&f>0){actor.maps[f]??=idleField(id,f);actor.field.setAttribute("href",actor.maps[f]);actor.rest.setAttribute("filter","url(#"+id+"-bend)")}
   else actor.rest.removeAttribute("filter");
   actor.caption.textContent=reference?"게임 원본":mode==="attack"?actionText[id][f]:id==="allen"?"체중 이동 · 방패와 검의 준비 자세":"체중 이동 · 활과 케이프의 뒤따름";
 }
 $("slider").max=mode==="idle"?15:5;$("slider").value=f;$("count").textContent=(f+1)+" / "+(mode==="idle"?16:6);
 $("pause").textContent=frozen?"재생":"일시정지";
}
function start(m,n=0,repeat=false){mode=m;elapsed=0;chain=n;repeating=repeat;frozen=false;reference=false;stamp=performance.now();$("ref").setAttribute("aria-pressed","false");$("loop").setAttribute("aria-pressed",String(repeating));draw(true)}
$("idle").onclick=()=>start("idle");$("attack").onclick=()=>start("attack");$("triple").onclick=()=>start("attack",2);
$("loop").onclick=()=>repeating?start("idle"):start("attack",0,true);
$("pause").onclick=()=>{frozen=!frozen;stamp=performance.now();draw(true)};
$("ref").onclick=()=>{reference=!reference;$("ref").setAttribute("aria-pressed",String(reference));stamp=performance.now();draw(true)};
$("slider").oninput=()=>{frozen=true;chain=0;const n=Number($("slider").value);elapsed=mode==="idle"?(n+.01)*idleDuration/16:attackTimes[n];draw(true)};
function advance(dt){
 elapsed+=dt;
 if(mode==="attack"){
   while(chain&&elapsed>=.1){elapsed-=.1;chain--}
   if(elapsed>=attackDuration){if(repeating)elapsed%=attackDuration;else{elapsed-=attackDuration;mode="idle"}}
 }if(mode==="idle")elapsed%=idleDuration;
}
function tick(now){if(!frozen&&!reference)advance(Math.max(0,now-stamp)*.001*Number($("rate").value));stamp=now;draw();requestAnimationFrame(tick)}
start("idle");
// Cache the small deformation maps before timed playback so preparing them cannot skip a pose.
for(const [id,a] of Object.entries(scene))for(let i=1;i<16;i++)a.maps[i]=idleField(id,i);
stamp=performance.now();requestAnimationFrame(tick);
