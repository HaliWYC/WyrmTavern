// Arthur · the first isometric fitting. Coordinates in the wardrobe's 3-texel squares.
// Pose silhouettes are inked at native resolution. Each limb and each costume uses
// the same posed joints. The foot registration is (56,132) in every 112 x 144 cel.
import {make} from './ink.mjs';
import {readFileSync} from 'node:fs';
import assert from 'node:assert/strict';
const source=new URL('../../humanoid-base/Source/Chibi/',import.meta.url);
const {Walk}=JSON.parse(readFileSync(new URL('TavernGait/locomotion.json',source)));
assert.equal(Walk.frameSeconds.length,8);
// Native pixel offsets from the resting shape. The ribcage starts moving
// before the shoulders. The head follows, while the feet and belt stay put.
const resting={chest:0,shoulders:0,head:0,hands:0};
const inhale={
 11:{chest:1,shoulders:0,head:0,hands:0},
 12:{chest:1,shoulders:1,head:0,hands:0},
 13:{chest:1,shoulders:1,head:1,hands:1},
 14:{chest:2,shoulders:2,head:1,hands:1},
 15:{chest:2,shoulders:2,head:2,hands:1}
};
// A relaxed exhale takes a little longer. Blink in the pause before inhaling.
const idleCycle=[
 [0,340],[11,220],[12,210],[13,230],[14,260],[15,510],
 [14,340],[13,310],[12,300],[11,300],[0,620],
 [9,40],[10,80],[9,40]
].map(([column,durationMs])=>({column,durationMs}));
assert.equal(idleCycle.reduce((ms,f)=>ms+f.durationMs,0),3800);
export const gait={stepSeconds:.54,straightCycles:1.5,diagonalCycles:2,idleCycle};
const [ink,edge,brown,umber,dark,clay,shade,half,skin,glow]=
 ['291820','361c22','542c2c','74362d','914535','b96b49','c3714e','d4875b','e5a06c','f1b785'];
const [deep,slate,blue,rim]=['36313b','414652','545b64','68757b'];
const [ox,red,wine,cord,gold]=['692d30','a34a42','883839','b17b56','f3dda0'];
const W=112,H=144,round=Math.round;
const outlineRGBA=parseInt(edge+'ff',16);

// Offset pen for a local, pixel-registered part.
function pen(img,x,y,sign=1){
 const pts=a=>a.map((p,i)=>i%2?y+p:x+sign*p);
 return {
  p:(a,c,o,t)=>img.poly(pts(a),c,o,t),l:(a,c,t)=>img.path(pts(a),c,t),
  b:(a,d,u,v,c)=>img.rect(x+sign*a,y+d,x+sign*u,y+v,c),
  e:(a,d,u,v,c,o,t)=>img.oval(x+sign*a,y+d,u,v,c,o,t)
 };
}
// The neck stays over the shoulder midpoint even as the face turns.
const neck=76,chin=neck-2;
const model={r:23,h:48,eye:-18,frontGap:16,turnedGap:16,turn:9};
// The gaps are multiples of four. At 75% display scale the pair retains the
// same sampling phase. A thin flat brow and dark vertical eyes stay legible
// at the room scale. Keep the lower highlight in both eyes on the same row.
const brow=['  ahhha  ','  auuua  '];
const eyelids=[
 ['   hbbh  ','   bddb  ','   dddd  ','   dddd  ','   dddd  ','   beeb  ','   heeh  '],
 ['','','  hbbbbh ','   dddd  ','   beeb  ','   heeh  '],
 ['','','','  hbbbbh ','   uuuu  ']
];
const eyeInk={u:clay,b:edge,d:ink,e:'563034',a:half,h:'974c37'};
function head(img,x,y,view,lid,model){
 const {p,l,b}=pen(img,x,y);
 const {r,h,eye,frontGap,turnedGap,turn}=model;
 const rear=view==='back'||view==='away',side=view==='side',slant=view==='near';
 const profile=view==='away'||slant;
 const ear=(u,v,sign)=>{
  const pts=a=>a.map((a,i)=>i%2?v+a:u+sign*a);
  p(pts([3,-4,0,-6,-3,-5,-5,-3,-5,1,-3,5,0,7,3,6,4,2]),clay,'432329',2);
  p(pts([1,-4,-2,-4,-3,-2,-3,1,0,4,2,3,2,0]),half);
  l(pts([-3,0,-3,-2,-1,-4,1,-4]),skin,2);
  l(pts([-1,0,0,-1,1,0,1,2]),'9f5740',2);
  l(pts([-1,2,-1,3,1,4]),skin);
 };
 if(!side&&!slant)ear(1-r,eye+2,1);
 if(!profile&&!side)ear(r-1,eye+2,-1);
 // Separate the crown, temples and jaw. The cheek turns under the far eye
 // on a three-quarter face, while the near ear sits inside the silhouette.
 const dome=[-r,eye+1,-r,-h+18,1-r,-h+14,2-r,-h+11,6-r,-h+6,11-r,-h+2,-5,-h,
             5,-h,r-11,-h+2,r-6,-h+6,r-2,-h+11,r-1,-h+14,r,-h+18];
 const jaw=side?[r,eye-3,r-1,eye+2,r+1,-13,r+1,-11,r,-9,r-1,-6,r-6,-2,10,0,0,0,-8,-2,5-r,-8,1-r,-15]
   :rear?[r,eye+3,r-2,-11,r-6,-6,10,-2,4,0,-4,0,-10,-2,6-r,-6,2-r,-11,-r,eye+3]
   :slant?[r,eye-1,r+1,eye+4,r,-11,r-3,-7,15,-3,8,-1,5,0,-3,0,-10,-2,5-r,-8,1-r,-15]
   :[r,eye+3,r-1,-11,r-4,-7,r-9,-3,5,0,-5,0,9-r,-3,4-r,-7,1-r,-11,-r,eye+3];
 // A single ink line under the chin. The heavier silhouette ends at the temples.
 p([...dome,...jaw],shade,'673132');
 l([...dome,...jaw.slice(0,2)],'432329',3);
 const finishJaw=()=>{
  // The turning cheek and nose meet the edge of the face. Ink them after
  // their colour fills so the silhouette stays closed against a pale floor.
  l([...jaw,...dome.slice(0,2)],'53282a');
  l(jaw.slice(0,side?12:6),'432329',2);
  if(!side)l([...jaw.slice(-4),...dome.slice(0,2)],'432329',2);
 };
 p([1-r,eye,2-r,-h+15,5-r,-h+9,11-r,-h+4,-5,2-h,6,2-h,r-10,5-h,r-5,9-h,r-1,16-h,
    r-1,eye+4,r-5,-9,11,-5,5,-3,-5,-3,10-r,-6,4-r,-11],shade);
 p([3-r,-h+17,6-r,11-h,11-r,6-h,-4,3-h,5,3-h,r-10,6-h,r-5,11-h,r-2,18-h,
    r-5,eye-1,8,eye+1,-8,eye,6-r,eye-3],skin);
 l([4-r,-h+13,10-r,6-h,-5,3-h,5,3-h],half);
 p([6-r,13-h,10-r,8-h,14-r,7-h,9-r,13-h],'eca374');
 if(rear){
  p([3-r,eye-6,10-r,eye-2,0,eye,12,eye-2,r-3,eye-6,r-5,eye,8,eye+2,0,eye+3,-10,eye+2,6-r,eye-1],half);
  l([5-r,-10,-9,-6,0,-4,9,-5,r-6,-9],clay,2);
  finishJaw();
  if(profile){
   p([r-2,eye-7,r-1,eye+2,r-5,-9,r-7,-13,r-4,eye-4],half);
   ear(r-6,eye+2,-1);
  }
  return;
 }
 if(side){
  p([-6,eye-10,r-6,eye-11,r-2,eye-5,r-2,eye+2,r,-12,r-2,-9,r-4,-6,r-8,-4,5,-4,-4,-9,-8,eye],skin);
  p([-6,eye-10,0,eye-7,-1,eye-1,-2,-13,1,-7,-8,-11],half);
  ear(-5,eye+2,1);
 }else if(slant){
  p([7-r,eye-9,r-5,eye-11,r-2,eye-6,r-1,eye+2,r-1,-11,r-4,-7,11,-3,5,-2,-3,-4,12-r,-7,7-r,-13],skin);
  p([5-r,eye-12,12-r,eye-6,13-r,eye+2,16-r,-9,-2,-4,12-r,-6,5-r,-12],half);
  p([3-r,eye-11,10-r,eye-3,10-r,-12,14-r,-8,6-r,-11],shade);
  ear(10-r,eye+2,1);
 }else{
  p([4-r,eye-10,r-4,eye-10,r-3,eye,r-4,-12,r-7,-8,7,-3,0,-2,-7,-3,7-r,-8,4-r,-12,3-r,eye],skin);
 }
 finishJaw();
 function stamp(rows,cx,cy){
  rows.forEach((row,j)=>{
   for(let i=0;i<row.length;i++){
    const c=eyeInk[row[i]];
    if(c)img.dot(x+cx+i-4,y+cy+j,c);
   }
  });
 }
 const features=cx=>{
  stamp(brow,cx,eye-4);
  stamp(eyelids[lid],cx,eye);
 };
 if(side){
  features(r-8);
  l([r-6,-6,r-4,-6],shade);
  return;
 }
 const mid=slant?turn:0,gap=slant?turnedGap:frontGap;
 features(mid-gap/2);
 features(mid+gap/2);
 // Keep the small mouth in the skin ramp so the eyes carry the expression.
 const mx=mid+(slant?1:0);
 b(mx-1,-6,mx+1,-6,shade);
 // Check the finished pixels, including blink frames.
 for(const [rows,top] of [[brow,eye-4],[eyelids[lid],eye]]){
  rows.forEach((line,j)=>{
   for(let i=0;i<line.length;i++){
    if(!eyeInk[line[i]])continue;
    const a=img.get(x+mid-gap/2+i-4,y+top+j);
    const b=img.get(x+mid+gap/2+i-4,y+top+j);
    assert.equal(a,b,'the paired eyebrows and eyelids must line up');
   }
  });
 }
}
// Looking along the stride, each ankle stays on its own track. The near
// edge is the toe on approach and the heel on departure. Roll the sole
// around the planted edge using the same heel/toe phases as the wardrobe.
function depthFoot(g,clothes,j,front){
 const {kx,ky,ax,ay,heel,toe}=j;
 const sign=Math.sign(ax-56);
 const roll=round(front?toe*3:heel*5);
 const end=ay+7;
 const pivot=ay-(front?round(heel*3):roll);
 const foot=pen(g,ax,end,sign),boot=pen(clothes,ax,end,sign);
 // The shin tapers before the ankle. The hem hides its top on the short
 // leg, but never covers the ball of the foot.
 g.line(kx,ky-2,ax,pivot,edge,11);
 g.line(kx,ky-2,ax,pivot,clay,8);
 g.line(kx-1,ky,ax-1,pivot,front?skin:half,5);
 clothes.line(kx,ky-2,ax,pivot,edge,13);
 clothes.line(kx,ky-2,ax,pivot,'824236',10);
 clothes.line(kx-2,ky,ax-2,pivot,'a85b40',3);
 if(front){
  // Rounded toes splay out from the ankle. Only the leading foot shows
  // the underside of the toes on heel strike.
  foot.p([-5,-9,4,-9,7,-6-roll,7,-4,5,-1,2,0,-3,0,-6,-2,-6,-6-roll],edge);
  foot.p([-4,-10,3,-10,6,-6-roll,6,-4,3,-2,-3,-2,-5,-3,-5,-6-roll],clay);
  foot.p([-4,-10,3,-10,5,-6-roll,5,-4-roll,2,-3-roll,-3,-3-roll,-5,-4-roll],half);
  foot.p([-3,-11,2,-11,2,-9,4,-7-roll,3,-5-roll,-3,-5-roll,-4,-6-roll],skin);
  foot.l([-3,-6-roll,0,-6-roll],glow);
  if(roll>0)foot.l([-4,-3,-1,-2,3,-3,4,-4],shade);
  foot.b(-1,-4-roll,-1,-3-roll,shade);
  foot.b(2,-4-roll,2,-3-roll,shade);
  boot.p([-6,-10,5,-10,8,-6-roll,8,-4,6,-1,3,0,-4,0,-7,-2,-7,-7-roll],ink);
  boot.p([-5,-11,4,-11,6,-8-roll,6,-4-roll,3,-3-roll,-4,-3-roll,-6,-5-roll,-6,-8-roll],brown);
  boot.p([-4,-11,3,-11,5,-8-roll,5,-6-roll,2,-5-roll,-4,-5-roll,-5,-7-roll],'8c4836');
  boot.l([-4,-7-roll,-2,-8-roll,2,-8-roll,4,-7-roll],'c77b50');
  boot.l([-5,-4-roll,-3,-3-roll,3,-3-roll,6,-4-roll],'a85b40');
  if(roll>0)boot.p([-5,-2-roll,5,-2-roll,4,-2,-4,-2],'562f2c');
 }else{
  // Lift the heel away from the sole as the trailing foot pushes off.
  foot.p([-5,-9-roll,4,-9-roll,6,-6-roll,6,-4,3,-1,-3,-1,-6,-4,-6,-7-roll],edge);
  foot.p([-4,-10-roll,3,-10-roll,5,-6-roll,5,-4,2,-2,-2,-2,-4,-4],clay);
  foot.p([-4,-10-roll,3,-10-roll,4,-6-roll,2,-4-roll,-2,-4-roll,-4,-6-roll],half);
  foot.l([-3,-7-roll,-3,-6-roll,-1,-5-roll,1,-5-roll],skin);
  if(roll>1){
   foot.p([-4,-3-roll,3,-3-roll,4,-4,2,-3,-2,-3,-4,-4],shade);
   foot.l([-4,-4-roll,-2,-3-roll,2,-3-roll,4,-4-roll],dark);
   foot.l([-3,-5,-1,-4,2,-4],half);
  }
  boot.p([-6,-10-roll,5,-10-roll,7,-7-roll,7,-3,4,0,-4,0,-7,-3,-7,-7-roll],ink);
  boot.p([-5,-10-roll,4,-10-roll,5,-7-roll,5,-5-roll,3,-3-roll,-3,-3-roll,-5,-5-roll],brown);
  boot.p([-5,-10-roll,3,-10-roll,4,-6-roll,1,-5-roll,-3,-5-roll,-5,-6-roll],'824236');
  boot.l([-4,-7-roll,-4,-6-roll,-2,-5-roll,2,-5-roll],'ae6240');
  boot.l([0,-10-roll,0,-6-roll],brown);
  if(roll>1){
   boot.p([-5,-2-roll,5,-2-roll,5,-3,3,-2,-3,-2,-5,-3],'562f2c');
   boot.l([-4,-1-roll,-2,-roll,2,-roll,4,-1-roll],ink);
  }
 }
 const band=pen(clothes,kx,Math.min(ky,end-13));
 band.p([-6,-2,6,-2,6,2,4,4,-4,4,-6,2],brown,edge,2);
 band.l([-5,1,0,2,5,1],'b76643',2);
 band.l([-4,0,0,1],cord);
}

function turnedFoot(g,clothes,j,pose){
 const {hx,hy,kx,ky,ax,ay,near}=j;
 const {tx,ty}=pose;
 const line=[hx,hy,kx,ky,ax,ay];
 g.path(line,edge,11);g.path(line,clay,8);
 g.path([kx-1,ky,ax-1,ay],near?skin:half,6);
 g.line(kx-2,ky,kx+2,ky,half,2);
 const x=ax+round(tx*3),y=ay+round(ty*2);
 const len=tx===1?9:8;
 g.oval(x,y,len,4,dark,edge,2);
 g.oval(x,y-1,len-1,3,near?half:clay);
 g.line(ax-1,ay-4,ax,ay-1,near?skin:half,6);
 g.line(x-3,y-2,x+2,y-2,near?skin:half,3);
 g.line(x-2,y-3,x+1,y-3,near?glow:skin);

 const boot=pen(clothes,x,y);
 const toe=len;
 boot.e(0,0,len+1,5,'42212a',edge,2);
 boot.b(1-len,3,len-1,4,ink);
 boot.e(0,-1,len,3,near?'8c4836':'6b3330');
 boot.l([toe-6,-3,toe-2,-3,toe,-1],near?'c77b50':'955239',2);
 boot.l([2-len,2,len-2,2],brown);
 // Bridge the top of the foot into the rolled boot cuff.
 clothes.line(kx,ky,ax,ay-2,edge,12);
 clothes.line(kx,ky,ax,ay-2,near?'824236':brown,9);
 clothes.line(kx-2,ky,ax-2,ay-3,near?'a85b40':umber,3);
 clothes.line(ax-4,ay-4,ax+3,ay-4,brown,2);
 clothes.line(ax-2,ay-6,ax+2,ay-6,near?cord:clay);
 const cuff=pen(clothes,kx,ky);
 cuff.p([-6,-2,6,-2,6,3,1,5,-6,3],brown,edge,2);
 cuff.l([-5,0,0,1,5,0],near?'b76643':'934938',2);
 cuff.l([-4,0,-1,1],near?'e0a361':cord);
}

// The far leg, boot and hem are all behind the nearer shin, including on turns.
function leg(g,clothes,j,pose){
 const {hx,hy,kx,ky,near}=j;
 if(pose.tx)turnedFoot(g,clothes,j,pose);
 else depthFoot(g,clothes,j,pose.ty>0);
 for(const tile of [g,clothes]){
  const x=round(hx*.25+kx*.75),y=round(hy*.25+ky*.75);
  tile.line(hx,hy-3,x,y,edge,17);
  tile.line(hx,hy-3,x,y,deep,14);
  tile.line(hx-1,hy-3,x-1,y-1,near?blue:slate,12);
  tile.path([x-6,y+1,x-3,y+3,x+3,y+3,x+6,y+1],deep,2);
  tile.path([x-5,y,x-2,y+1,x+2,y+1],near?rim:blue);
 }
}

function fist(g,j,view){
 const {sx,px,py,near}=j;
 // Draw from the little finger towards the thumb. A turned hand shows the
 // thumb in profile, a retreating hand shows the back of the knuckles.
 const front=view==='front',back=view==='back'||view==='away';
 const inward=front||view==='back'?(sx<56?1:-1):near?1:-1;
 const {p,l,b}=pen(g,px,py,inward);
 const lit=near?skin:half,mid=near?half:shade,low=near?shade:clay;
 const reach=back?5:6;
 p([-4,-4,2,-5,reach-1,-2,reach,1,reach-2,3,4,3,3,6,-2,6,-5,4,-6,1,-6,-1],low,edge,2);
 p([-3,-4,2,-5,4,-2,4,2,2,4,-3,4,-5,1,-5,-1],mid);
 p([-2,-5,1,-5,2,-2,0,2,-3,2,-4,0],lit);
 l([-4,1,-3,3,0,3],mid);
 l([-3,-2,-1,-3,0,-3],near?glow:skin);
 if(!back){
  p([1,-3,4,-2,5,0,5,1,3,1,2,0],lit);
  l([1,-1,2,1,4,2,5,2],near?dark:umber);
  l([2,1,1,3,1,4],low);
  b(3,-1,4,0,near?glow:skin);
 }else{
  l([3,-1,4,1,3,3],near?clay:dark);
  l([-3,0,-2,1,0,1],lit);
  b(1,3,1,4,near?clay:dark);
 }
 // Two short divisions read as curled fingers at room scale.
 b(-3,3,-3,4,dark);
 b(-1,3,-1,5,dark);
}
function arm(g,clothing,j,view){
 const {sx,sy,ex,ey,px,py,near}=j;
 const light=near?skin:half,mid=near?half:clay;
 g.line(sx,sy,ex,ey,edge,13);
 g.line(ex,ey,px,py-4,edge,11);
 g.line(sx,sy,ex,ey,clay,10);
 g.line(ex,ey,px,py-4,clay,8);
 g.line(sx,sy,ex-1,ey,mid,8);
 g.line(sx-1,sy-1,ex-1,ey-3,light,8);
 g.line(sx-2,sy-2,sx+1,sy-3,near?glow:skin,2);
 fist(g,j,view);
 g.line(ex,ey,px,py-5,mid,6);
 g.line(ex-1,ey,px-1,py-5,light,4);
 // Keep the wrist silhouette unbroken when the arm swings inward.
 const wrist=pen(g,px,py,sx<56?1:-1);
 if(view==='front'||view==='back')wrist.l([-5,-5,-5,-3,-6,-1],edge);
 // Linen shirt, rolled sleeves. Both masks follow the same elbow and wrist.
 const sleeve=pen(clothing,ex,ey);
 clothing.line(sx,sy,ex,ey,edge,17);
 clothing.line(sx,sy-1,ex,ey,near?'c68e58':'936048',13);
 clothing.line(sx-1,sy-1,ex-1,ey-1,near?'efd498':'ca9361',10);
 clothing.line(sx-2,sy-3,sx+1,sy-4,near?'fff3bb':'e2b87e',2);
 sleeve.p([-6,-2,-2,-1,6,-3,6,1,3,4,-3,4,-6,2],'906049',edge,2);
 sleeve.l([-5,0,-1,2,5,0],near?'fae2aa':'deac6e',3);
 sleeve.l([-5,-1,-1,0,4,-2],near?'fff0ca':'e7c088');
 sleeve.l([-4,3,0,4,4,3],near?'b67952':'854432');
}

// Shoulder heights, collar and belt share the same projected cross-section.
function trunk(body,clothes,pose){
 const {x,y,tx,ty,near,far,breath}=pose;
 const rear=ty<0,side=!ty,slant=tx>0&&!side;
 const r=side?11:slant?12:14;
 const d=slant?Math.sign(ty)*2:0;
 const c=side?8:slant?5:0;
 const base=pen(body,x,y);
 const rise=breath.chest,up=breath.shoulders;
 const chest=pen(body,x,y-rise),collar=pen(clothes,x,y-rise);
 const wide=rise===2?1:0;
 // Check both edges against their projected joints, not just the centre.
 if(slant){
  const [left,right]=near.sx<far.sx?[near,far]:[far,near];
  assert((left.sy-right.sy)*d>0 && (left.hy-right.hy)*d>0,'shoulders and belt must slope together');
 }
 // The belly arcs out just above the waistband. Only the ribcage expands.
 const shape=[-r+2,26,-r-1,20,-r-wide,11+d-rise,-r,6+d-up,-9,1+d-up,0,-2-up,
              9,1-d-up,r,6-d-up,r+1+wide,12-d-rise,r+2,17,r+1,22,r-2,26,0,29];
 base.p(shape,half,edge,3);
 base.p([-r+2,6+d-up,0,-up,r-2,5-d-up,r-1+wide,13-rise,r,17,
         r-3,21,4,23,-5,22,2-r,19,2-r-wide,13-rise],rear?half:skin);
 chest.p([-9,2+d,0,0,9,2-d,c,5,-6,4+d],shade);
 if(rear){
  base.p([-r,14+d-rise,-6,17-rise,0,16-rise,6,17-rise,r,14-d-rise,r-1,25,1-r,24],shade);
  chest.l([-c,8,-c,12],clay);
 }else if(!side){
  chest.l([3-r,10+d,-4,12,c,12,r-3,10-d],half);
  chest.l([c-6,15,c-3,14,c,14],'edae77',2);
  base.l([c-1,20,c,20],shade);
 }else chest.l([5,11,9,10],half);
 const l=Math.sign(d);
 const belt=[-r,23+l,0,24,r,23-l,r,29-l,0,31,-r,29+l];
 base.p(belt,slate,deep,2);
 base.l([-r+1,24+l,0,25,r-1,24-l],rim);
 base.l([-r+1,27+l,0,28,r-1,27-l],blue,2);
 if(!rear){
  base.l([r-1,26-l,c-1,33,0,35],deep,3);
  for(const [i,j] of [[r-2,27-l],[r-5,30-l]]){
   base.l([i-1,j-1,i+1,j+1],brown,3);base.l([i-1,j-1,i+1,j+1],clay,2);base.b(i-1,j-1,i,j-1,half);
  }
 }
 const vest=pen(clothes,x,y);
 vest.p([-r-2,31+l,-r,25,-r-2,18,-r-1-wide,10+d-up,-r-1,5+d-up,-7,d-up,0,-3-up,
         7,-d-up,r+1,5-d-up,r+2+wide,11-d-rise,r+3,17,r,25,r+2,31-l,c,34,0,34],ox,edge,3);
 vest.p([-r,5+d-up,-5,-up,6,-up,r,5-d-up,r+wide,15-d-rise,r-2,20,c,22,-8,19+d],wine);
 collar.p([-r,5+d,-5,1,5,2,r,4-d,r-3,9-d,c,13,-8,9+d],red);
 vest.l([-r-1,31+l,0,33,r+1,31-l],cord);
 if(!rear){
  // Cream, split collar, placket and small brass buttons.
  // The opening hugs the neck. Only the point of the placket turns with the chest.
  const left=side?-3:-8,right=Math.min(9+c,r);
  collar.p([left-1,0,c,15,right,5,7,-1],brown);
  collar.p([left,0,c,12,right-1,4,6,0],'efd193');
  collar.l([left,2,c-6,6,c-3,9,c-2,6,c,10],gold,2);
  collar.l([left-1,3,c-5,10,c,15,right,6],cord);
  vest.l([c,14-rise,c,23],brown,2);
  for(const button of [15-rise,20-wide]){
   vest.b(c-2,button,c+1,button+1,cord);vest.b(c-2,button,c-1,button,gold);
  }
 }else{
  collar.l([-r+1,5+d,-c,11,r-1,5-d],ox,3);
  collar.l([-r+1,4+d,-c,10,r-1,4-d],cord,2);
  vest.l([-c,11-rise,-c,23],ox,2);
 }
 vest.p(belt,brown,edge,2);vest.l([-r+1,24+l,0,25,r-1,24-l],cord);
 if(!rear&&!side){
  vest.b(c-3,24,c+3,30,umber);vest.b(c-2,25,c+2,29,'d3974c');
  vest.b(c-1,26,c+1,28,brown);vest.b(c-2,25,c,25,gold);vest.b(c,27,c+2,27,gold);
 }
}
// Chestnut hair is a third atlas. Edges of the fringe sit above the pupils
// in the brow row, leaving the same openings for every blink.
function hair(g,x,y,view){
 const {p,l}=pen(g,x,y);
 const back=view==='back',away=view==='away',side=view==='side',turn=view==='near';
 const deep='43242a',base='663330',mid='844136',red='9b523c',tip='b86944',light='d4814e';
 const tufts=[-26,-29,-30,-35,-26,-35,-25,-43,-19,-51,-14,-53,-15,-55,-8,-56,-3,-55,
              2,-58,9,-59,10,-57,17,-54,23,-50,26,-45,26,-42,30,-43,27,-36,29,-31,25,-24];
 const nape=[25,-14,27,-10,21,-12,18,-6,13,-2,12,-6,6,-2,-1,-1,0,-5,-8,-1,-15,-4,-19,-9,-24,-8,-23,-14,-27,-11,-26,-21,-29,-20];
 const front=[24,-20,19,-15,17,-23,14,-26,4,-27,-3,-24,-2,-27,-9,-26,-14,-22,-17,-14,-20,-17,-22,-21,-26,-20,-25,-24,-29,-23];
 const near=[26,-22,23,-26,16,-27,10,-25,5,-24,7,-28,-1,-26,-6,-24,-9,-15,-12,-20,-16,-20,-20,-16,-19,-11,-17,-6,-22,-8,-26,-13,-29,-18,-26,-24,-29,-23];
 const profile=[28,-26,25,-23,23,-27,17,-27,10,-24,6,-21,2,-14,-2,-23,-6,-24,-10,-21,-11,-15,-7,-11,-10,-6,-17,-5,-15,-9,-22,-10,-27,-15,-25,-16,-29,-22,-25,-22];
 p([...tufts,...(back||away?nape:side?profile:turn?near:front)],deep,ink,2);
 // Large directional locks. Darker recesses underneath, warm bands on the top plane.
 p([-24,-34,-24,-42,-18,-49,-9,-52,0,-51,6,-56,12,-55,19,-51,24,-44,24,-40,27,-41,24,-32,18,-36,8,-37,0,-36,-10,-37,-18,-32,-22,-26],base);
 if(back||away){
  p([-24,-31,-15,-44,3,-43,21,-39,24,-24,18,-28,23,-19,17,-11,17,-16,10,-9,0,-6,3,-12,-9,-5,-17,-11,-18,-18,-22,-13,-24,-23,-19,-27],base);
  p([-22,-28,-16,-39,8,-42,19,-32,20,-23,16,-28,16,-19,8,-13,10,-21,3,-18,-7,-15,-4,-21,-14,-16,-17,-26],mid);
  l([-20,-29,-17,-33,-10,-35,-5,-32,5,-34,12,-32],red,3);
  l([-15,-12,-11,-15,-10,-21],deep,2);
  if(away){
   p([23,-23,19,-24,15,-21,15,-15,18,-12,22,-14,23,-18],clay,deep,2);
   l([16,-19,18,-22,21,-21,21,-18],skin,2);
   l([18,-17,19,-19,20,-17],umber);
  }
 }else{
  const part=side?16:turn?10:1;
  p([-26,-34,-17,-47,part-3,-49,part+2,-40,part-5,-37,part-7,-32,part-10,-35,-13,-33,-20,-27,-20,-31,-27,-26,-24,-33],base);
  p([-26,-35,-17,-43,part-6,-47,part,-41,part-9,-36,part-9,-39,-14,-35,-22,-29,-19,-35],mid);
  p([-24,-38,-13,-46,part-8,-45,part-4,-41,-10,-40,-18,-37],red);
  p([part,-37,part+3,-48,19,-48,24,-42,22,-41,26,-34,18,-38,part+6,-38],mid);
  const shag=pen(g,x+part,y);
  shag.p([-13,-33,-1,-39,7,-34,1,-28,-3,-26,-2,-30,-10,-28],base);
  shag.p([-9,-33,1,-38,7,-34,-2,-32,-6,-30],mid);
  shag.l([-7,-33,0,-35,4,-35],red,2);
  if(turn||side){
   p([-25,-28,-20,-34,-13,-37,-9,-34,-14,-30,-21,-25,-23,-18],mid);
   l([-21,-29,-17,-33,-13,-34],red,2);
   if(side)p([-19,-26,-14,-29,-5,-30,-10,-24,-14,-20,-13,-13,-18,-16,-22,-14],base);
  }
 }
 // Swept crown and two broken glints follow the turn, including the back of the head.
 const offset=side?4:turn?2:away?-2:0;
 const lock=pen(g,x+offset,y);
 lock.p([-17,-46,-10,-52,-14,-55,-4,-53,1,-50,2,-55,9,-59,8,-55,15,-51,17,-45,8,-49,11,-43,9,-39,2,-44,-6,-46],mid);
 lock.p([-14,-48,-6,-51,0,-49,5,-44,-3,-47,-9,-46],red);
 lock.p([3,-54,7,-56,6,-54,10,-50,6,-50],red);
 lock.l([-10,-49,-5,-49,-2,-47],tip,2);
 lock.l([-8,-49,-6,-49],light);
 l([-19,-40,-15,-42,-10,-42,-7,-41],tip,2);
 l([-17,-41,-14,-42],light);
 l([15,-46,19,-44,21,-41],red,2);
 l([16,-45,18,-44],tip);
}

function rig(view,frame,breath){
 const tx={near:.71,away:.71,front:0,back:0,side:1}[view];
 const ty={near:.71,away:-.71,front:1,back:-1,side:0}[view];
 const idle=!frame,phase=Math.max(0,frame-1);
 const {profile,depth}=Walk;
 const bob=idle?0:round(depth.hip[phase%4]/3);
 const rock=idle?0:round(-Math.sin(phase*Math.PI/4)*ty);
 const x=56+rock,y=neck+bob;
 // Each foot moves along its own projected travel axis; no scaling the entire sprite.
 function joints(sign){
  const near=sign<0||!tx;
  const k=(phase+(sign>0?4:0))%8;
  // The support foot travels half the stride backwards over frames 0–4.
  // Projected displacement over a cell is 50x25, 100x0 or 0x50.
  const stride=tx&&ty ? 50/gait.straightCycles : 100/gait.diagonalCycles;
  const reach=idle?0:depth.reach[k]/depth.reach[0]*stride/(4*.75);
  const lift=idle?0:depth.lift[k]/3;
  const across=ty===0 ? .10 : ty;
  const hx=x+round(sign*across*8),hy=y+30-round(sign*tx*3);
  const ax=56+round(sign*across*(idle||tx?10:9)+Math.sign(tx)*reach);
  const ay=125+round(-sign*tx*4+Math.sign(ty)*reach*.5-lift);
  const kx=round((hx+ax)/2+tx*lift*.87),ky=round((hy+ay)/2-lift*.53);
  const swing=idle?0:(profile.arm[k][0]-0.16)*17;
  // The shoulder counter-swings during a step. At rest, projected lateral
  // offsets cancel on the same plumb line as the skull and pelvis.
  const sx=x+round(sign*across*(tx&&ty?17:14)+tx*swing*.14);
  const shoulder=y+5-round(sign*tx*4)+round(ty*swing*.10);
  const sy=shoulder-breath.shoulders;
  const ex=sx+round(sign*across*5+tx*(swing*.47-1)),ey=shoulder+9+round(ty*swing*.27)-Math.min(breath.shoulders,1);
  const px=sx+round(sign*across*(7-Math.abs(swing)*.28)+tx*(swing*.93+1));
  const py=shoulder+18+round(ty*swing*.28-Math.abs(swing)*.29)-breath.hands;
  return {near,hx,hy,kx,ky,ax,ay,sx,sy,ex,ey,px,py,
          heel:idle?0:depth.heel[k],toe:idle?0:depth.toe[k]};
 }
 return {x,y,tx,ty,view,breath,near:joints(-1),far:joints(1)};
}
const views=['near','away','away','near','front','side','back','side'];
function draw(row,frame,lid,breath){
 const pose=rig(views[row],frame,breath),{near,far,x,y,tx,ty,view}=pose;
 const body=make(W,H),shirt=make(W,H),front=make(W,H),locks=make(W,H);
 const [first,last]=tx&&ty ? [far,near] : far.ay>near.ay ? [near,far] : [far,near];
 leg(body,shirt,first,pose);
 leg(body,shirt,last,pose);
 if(tx)arm(body,shirt,far,view);
 trunk(body,shirt,pose);
 const sleeves=make(W,H);
 if(!tx)arm(front,sleeves,far,view);
 arm(front,sleeves,near,view);
 for(const j of tx?[near]:[near,far]){
  const sign=Math.sign(x-j.sx);
  for(let dy=-5;dy<=4;dy++)for(let u=ty?2:-5;u<=6;u++){
   const a=j.sx+sign*u,b=j.sy+dy;
   if(front.get(a,b)===outlineRGBA && body.get(a,b))
    front.dot(a,b,dy>2?clay:dy<0?half:skin);
  }
 }
 const face=make(W,H);
 const headY=y+(chin-neck)-breath.head;
 // Draw the short neck across the seam after both shoulders. This shape also
 // cuts out the neckline of the shirt. There is no second stroke below the jaw.
 const join=pen(face,x,headY);
 const bottom=y+2-breath.shoulders-headY;
 join.p([-6,-4,6,-4,6,bottom-2,3,bottom,-3,bottom,-6,bottom-2],clay);
 join.l([-7,bottom-3,-7,bottom-1,-5,bottom],dark);
 join.l([7,bottom-3,7,bottom-1,5,bottom],dark);
 join.p([-5,0,5,0,5,bottom-2,3,bottom,-3,bottom,-5,bottom-2],shade);
 if(ty>=0)join.p([-2,bottom-2,4,bottom-2,3,bottom,-2,bottom],half);
 join.l([-5,1,5,1],clay);
 head(face,x,headY,view,lid,model);
 hair(locks,x,headY,view);
 // Loose locks stop before the brow and never hide the eyes as they blink.
 if(ty>=0){
  const centres=!ty?[model.r-8]:tx?[model.turn-model.turnedGap/2,model.turn+model.turnedGap/2]:[-model.frontGap/2,model.frontGap/2];
  for(const centre of centres)for(let u=-2;u<=2;u++)for(let j=-4;j<7;j++)
   assert.equal(locks.get(x+centre+u,headY+model.eye+j),0,'fringe over brow or pupil');
 }
 body.blit(front,0,0);
 body.blit(face,0,0);
 // A hand can pass over the belt. The sleeve can then cover the upper arm,
 // but the jaw must stay in front of both.
 for(let i=0;i<front.pixels.length;i++){
  if(front.pixels[i])shirt.pixels[i]=0;
  if(sleeves.pixels[i])shirt.pixels[i]=sleeves.pixels[i];
  if(face.pixels[i])shirt.pixels[i]=0;
 }
 if(!frame){
  for(const [a,b] of [['sx','sy'],['hx','hy'],['ax','ay']]){
   assert.equal(near[a]+far[a],2*x,'standing centre at '+a);
   assert.equal(Math.sign(near[b]-far[b]),Math.sign(tx),'depth at '+b);
  }
 }
 // Check the actual seam in the cel, including the breathing poses in
 // which the shoulders have already risen but the head has not.
 for(let dx=-2;dx<=2;dx++){
  assert.equal(face.get(x+dx,headY),0x53282aff,'broken jawline');
  assert.equal(face.get(x+dx,headY+1),0xb96b49ff,'missing neck below chin');
  assert(!shirt.get(x+dx,headY+1),'collar covered the neck');
 }
 if(!tx){
  // Both foot silhouettes must survive foreshortening and stay inside their
  // own boot, even under the long hem on the far side of the stride.
  for(const {ax,ay} of [near,far]){
   assert(body.get(ax,ay+(ty>0?7:6))&&shirt.get(ax,ay+7),'foot contact');
   for(let v=ay-3;v<=ay+7;v++)for(let u=ax-7;u<=ax+7;u++){
    if(body.get(u,v))assert(shirt.get(u,v),'foot outside boot');
   }
  }
 }
 return [body,shirt,locks];
}

export function arthur(save){
 // Shared columns: rest, eight walking frames, two blinks, five breathing poses.
 const columns=11+Object.keys(inhale).length;
 const sheets=Array.from({length:3},()=>make(columns*W,views.length*H));
 for(let row=0;row<views.length;row++)for(let f=0;f<columns;f++){
  const mirrored=row===0||row===1||row===5;
  // Mirror the silhouette but keep anatomical left and right in phase across turns.
  const lid=f===9||f===10?f-8:0;
  const phase=f>8?0:mirrored&&f ? 1+(f+3)%8 : f;
  draw(row,phase,lid,inhale[f]||resting).forEach((cel,i)=>{
   assert(cel.pixels.every(p=>!(p&255)||(p&255)===255));
   assert(!cel.pixels.slice(0,W).some(Boolean)&&!cel.pixels.slice(-W).some(Boolean),'clipped hair or foot');
   if(lid){
    const idle=sheets[i];
    let changed=0;
    for(let y=0;y<H;y++)for(let x=0;x<W;x++){
     if(cel.get(x,y)===idle.get(mirrored?W-1-x:x,row*H+y))continue;
     assert(i===0 && y>=chin+model.eye && y<chin+model.eye+7 && x>=40 && x<=80,'blink moved the body or clothes');
     changed++;
    }
    assert.equal(changed>0,i===0&&!['away','back'].includes(views[row]));
   }
   if(inhale[f]){
    // A hanging hand can cover the belt. Below the fingertips, every pixel stays put.
    for(let y=neck+35;y<H;y++)for(let x=0;x<W;x++)
     assert.equal(cel.get(x,y),sheets[i].get(mirrored?W-1-x:x,row*H+y),'breathing shifted legs or feet');
   }
   sheets[i].blit(cel,f*W,row*H,mirrored);
   if(!row&&!f&&!i){
    const still=make(W,H);still.blit(cel,0,0,true);save(still,'stand0');
   }
  });
 }
 sheets.forEach((g,i)=>save(g,['arthur-body','arthur-outfit','arthur-hair'][i]));
}
