/* Serena's free arm and bowstring must meet at the nock. Cut the hanging sleeve along
   the cape hem and pose the actual source pixels around the shoulder under that hem. */
const svgNS="http://www.w3.org/2000/svg";
function svgEl(tag,attrs,parent){
  const el=document.createElementNS(svgNS,tag);
  for(const [k,v] of Object.entries(attrs))el.setAttribute(k,v);
  parent.append(el);return el;
}
const poseGroup=document.getElementById("pose"),serenaGroup=svgEl("g",{display:"none",transform:"scale(.13671875)"},poseGroup.parentNode);
const defs=document.getElementById("motion").parentNode;
const armOutline="M 350 482 Q 391 470 420 442 L 429 456 419 525 414 579 407 619 400 666 382 698 365 753 360 773 368 810 363 854 346 870 313 853 293 816 298 783 308 747 299 746 305 710 312 692 299 666 308 630 327 595 338 546 348 521 Z";
const armClip=svgEl("clipPath",{id:"sleeve"},defs);
svgEl("path",{d:armOutline},armClip);
const bodyMask=svgEl("mask",{id:"archerBody",maskUnits:"userSpaceOnUse",x:0,y:0,width:1024,height:1536},defs);
svgEl("rect",{width:1024,height:1536,fill:"white"},bodyMask);
svgEl("path",{d:armOutline,fill:"black"},bodyMask);
svgEl("path",{d:"M846 91 L789 596 M783 662 L729 1187",stroke:"black","stroke-width":10,fill:"none"},bodyMask);
const art=roster.find(a=>a.id==="Serena").src;
const copy=(parent,attrs={})=>svgEl("image",{href:art,width:1024,height:1536,...attrs},parent);
const patch=svgEl("g",{"clip-path":"url(#sleeve)"},serenaGroup);
// Extend the adjacent hair behind the lifted sleeve and the skirt under the cuff, only inside the cut.
const hairClip=svgEl("clipPath",{id:"hairBehind"},defs);svgEl("path",{d:"M300 443 H425 L413 570 366 615 323 626 Z"},hairClip);
const skirtClip=svgEl("clipPath",{id:"skirtBehind"},defs);svgEl("path",{d:"M440 566 L412 590 374 687 356 765 416 782 452 671 Z"},skirtClip);
copy(svgEl("g",{"clip-path":"url(#hairBehind)"},patch),{x:80,y:-10});
copy(svgEl("g",{"clip-path":"url(#skirtBehind)"},patch),{x:-62,y:-4});
copy(serenaGroup,{mask:"url(#archerBody)"});
const string=svgEl("path",{fill:"none",stroke:"#ac853d","stroke-width":4},serenaGroup);
const arrow=svgEl("g",{},serenaGroup);
svgEl("path",{d:"M0 0 H237",fill:"none",stroke:"#483728","stroke-width":6},arrow);
svgEl("path",{d:"M0 -1 H233",fill:"none",stroke:"#d1bc84","stroke-width":2},arrow);
svgEl("path",{d:"M230 -6 L249 0 230 5 234 0 Z",fill:"#c1c7c6",stroke:"#48464a","stroke-width":2},arrow);
svgEl("path",{d:"M2 0 L-9 -7 4 -6 13 0 5 5 -6 5 Z",fill:"#d6d4c4"},arrow);
const arm=svgEl("g",{},serenaGroup);copy(svgEl("g",{"clip-path":"url(#sleeve)"},arm));
function archerFrame(active,index){
  serenaGroup.setAttribute("display",active?"inline":"none");
  poseGroup.setAttribute("display",active?"none":"inline");
  if(!active)return;
  const angle=[-76,-57,-51,-45,-22][index],r=angle*Math.PI/180;
  const px=386,py=478;
  const x=px+(338-px)*Math.cos(r)-(815-py)*Math.sin(r);
  const y=py+(338-px)*Math.sin(r)+(815-py)*Math.cos(r);
  arm.setAttribute("transform","rotate("+angle+" "+px+" "+py+")");
  string.setAttribute("d","M846 89 L"+(index<2?x:786)+" "+(index<2?y:642)+" L729 1190");
  arrow.setAttribute("display",index<=2?"inline":"none");
  arrow.setAttribute("transform","translate("+(index<2?x:866)+" "+(index<2?y:635)+")");
}

