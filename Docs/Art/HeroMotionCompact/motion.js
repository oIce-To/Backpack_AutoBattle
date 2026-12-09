"use strict";
const $ = id => document.getElementById(id);
const idleStarts = [0, 900, 1260, 1700];
const idlePoses = [0, 1, 2, 1];
const idleNames = ["기본 자세", "들숨", "최대 들숨", "날숨"];
const idleLength = 2100, attackLength = 300;
const heroes = {
  Allen: { name:"알렌", flip:true, sheet:[2280,840], scale:1502/775, foot:[841,1511],
    starts:[0,45,158], names:["베기 시작","칼날이 뻗는 순간","검 회수"],
    cells:[
      {mask:"0,0 760,0 760,840 0,840", foot:[680,800]},
      {mask:"760,0 1520,0 1520,840 760,840",foot:[1440,800]},
      {mask:"1520,0 2280,0 2280,840 1520,840",foot:[2200,800]}
    ]},
  Serena: { name:"세레나", flip:false, sheet:[1254,1254], scale:1458/510,foot:[326,1505],
    starts:[0,45,135,215],names:["시위를 당겨 조준","화살 발사","발사 자세 유지","활 내리기"],
    cells:[
      {mask:"0,0 627,0 627,620 0,620",foot:[192,596]},
      {mask:"627,0 1254,0 1254,620 627,620",foot:[772,596]},
      {mask:"0,620 627,620 627,1254 0,1254",foot:[187,1211]},
      {mask:"627,620 1254,620 1254,1254 627,1254",foot:[777,1211]}
    ]}
};
function svg(parent,tag,attrs){
  const node=document.createElementNS("http://www.w3.org/2000/svg",tag);
  for(const [key,value] of Object.entries(attrs)) node.setAttribute(key,value);
  parent.append(node);return node;
}
function build(id,hero){
  const box=document.createElement("figure"),title=document.createElement("h2");
  title.textContent=hero.name;box.append(title);$("stage").append(box);
  const root=svg(box,"svg",{class:"actor",viewBox:"-578 -320 2180 1940",role:"img","aria-label":hero.name+" 전신"});
  const defs=svg(root,"defs",{}),facing=svg(root,"g",{transform:hero.flip?"translate(1024 0) scale(-1 1)":"translate(0)"});
  const slug=id.toLowerCase(),src="../../../Assets/_Project/Art/Characters/"+id+"/"+slug+"-standing-approved.png";
  const portrait={href:src,width:1024,height:1536};
  svg(facing,"image",{class:"original",...portrait});
  const motion=svg(facing,"g",{class:"motion"});
  const idle=[svg(motion,"image",portrait)];
  for(let i=1;i<=2;i++) idle.push(svg(motion,"image",{x:0,y:-16,width:1024,height:1552,href:"../../../Assets/_Project/Art/Characters/"+id+"/Motion/"+slug+"-idle-"+i+".png",display:"none"}));
  const attack=hero.cells.map((cell,i)=>{
    const key=slug+"-cel-"+i,cp=svg(defs,"clipPath",{id:key,clipPathUnits:"userSpaceOnUse"});
    svg(cp,"polygon",{points:cell.mask});
    const g=svg(motion,"g",{display:"none",transform:"translate("+hero.foot.join(" ")+") scale("+hero.scale+") translate("+(-cell.foot[0])+" "+(-cell.foot[1])+")"});
    svg(g,"image",{href:slug+"-attack.png",width:hero.sheet[0],height:hero.sheet[1],"clip-path":"url(#"+key+")"});
    return g;
  });
  const caption=document.createElement("figcaption");box.append(caption);
  return {idle,attack,caption};
}
const views=Object.fromEntries(Object.entries(heroes).map(([id,hero])=>[id,build(id,hero)]));
let mode="idle",elapsed=0,remaining=0,repeat=false,paused=false,reference=false,previous=performance.now();
const indexAt=(starts,time)=>starts.findLastIndex(at=>at<=time);
function paint(){
  $("stage").classList.toggle("ref",reference);
  for(const [id,view] of Object.entries(views)){
    const h=heroes[id],idle=mode==="idle",step=indexAt(idle?idleStarts:h.starts,elapsed);
    const frame=idle?idlePoses[step]:step;
    for(const kind of ["idle","attack"])view[kind].forEach((node,i)=>{
      const display=kind===mode&&i===frame?"inline":"none";
      if(node.getAttribute("display")!==display)node.setAttribute("display",display);
    });
    view.caption.textContent=reference?"확정 원본":(idle?"대기 ":"공격 ")+(frame+1)+" / "+view[mode].length+" · "+(idle?idleNames:h.names)[step];
  }
  $("seek").max=(mode==="idle"?idleLength:attackLength)-1;$("seek").value=Math.floor(elapsed);
  $("clock").textContent=(elapsed/1000).toFixed(2)+"초";$("pause").textContent=paused?"재생":"일시정지";
  $("reference").setAttribute("aria-pressed",String(reference));$("loop").setAttribute("aria-pressed",String(repeat));
}
function start(kind,queued=0,loop=false){
  mode=kind;elapsed=0;remaining=queued;repeat=loop;paused=false;reference=false;previous=performance.now();paint();
}
function advance(ms){
  elapsed+=ms;
  if(mode==="attack"){
    while(remaining>0&&elapsed>=100){elapsed-=100;remaining--}
    if(elapsed>=attackLength){if(repeat)elapsed%=attackLength;else{elapsed-=attackLength;mode="idle"}}
  }
  if(mode==="idle")elapsed%=idleLength;
}
$("idle").onclick=()=>start("idle");$("single").onclick=()=>start("attack");$("triple").onclick=()=>start("attack",2);
$("loop").onclick=()=>repeat?start("idle"):start("attack",0,true);
$("pause").onclick=()=>{paused=!paused;previous=performance.now();paint()};
$("reference").onclick=()=>{reference=!reference;previous=performance.now();paint()};
$("seek").oninput=()=>{elapsed=Number($("seek").value);paused=true;remaining=0;paint()};
function tick(now){
  if(!paused&&!reference)advance(Math.max(0,now-previous)*Number($("speed").value));
  previous=now;paint();requestAnimationFrame(tick);
}
paint();requestAnimationFrame(tick);
