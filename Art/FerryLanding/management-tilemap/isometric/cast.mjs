// Three-quarter tavern studies. Pose around the shared (32,78) sole anchor.
// The ink ramps are taken from the Chibi wardrobe, with a cooler steel and pine.
import {make} from './ink.mjs'

const ramp=s=>s.split(' ')
const I='291820', D='432329'
const hair=ramp('361c22 542c2c 65372e 89523d ad5840 d4875b')
const chestnut=ramp('432329 692d30 914535 b96b49 d4875b f1b785')
const skin=ramp('74362d 9f5740 c3714e e49768 f1b785 f8ce9a')
const flax=ramp('68523b 9b7a51 b39267 d0b18a e6caa0 f8e2b2')
const steel=ramp('2f283a 414652 545b70 747f96 9caaac dbe1d6')
const moss=ramp('26322a 3c4833 526035 768242 9ba554 dec780')
const hide=ramp('432329 65372e 89523d b96b49 e5a06c f8ce9a')
const brass=ramp('74362d 9c6446 d4875b e5a06c dec780 f8e2b2')
const grey=ramp('36313b 5b535e 819096 9caaac bac6c4 dbe1d6')
const claret=ramp('432329 692d30 883839 a34a42 c5604c df8058')

// Local integer coordinates keep contours and the enclosed colour registered
// as the nearer foot passes the other. All four headings use the same stride.
function pen(c,mirror,x,y){
  const X=u=>mirror ? 64-x-u : x+u
  const points=a=>a.map((v,i)=>i%2?y+v:X(v))
  return {
    p:(a,f,s=null,w=1)=>c.poly(points(a),f,s,w),
    l:(a,s,w=1)=>c.path(points(a),s,w),
    d:(u,v,s)=>c.dot(X(u),y+v,s),
    e:(u,v,a,b,f,s=null)=>c.oval(X(u),y+v,a,b,f,s)
  }
}

function head(g,who,back,left){
  const {p,l,d,e}=g, hunter=who===1, guard=who===2
  const h=guard?grey:hunter?chestnut:hair
  // Cheek, temple and chin. The near ear breaks the silhouette of the hair.
  p([18,25,20,17,26,13,39,13,45,17,47,21,47,28,48,30,46,34,40,38,33,39,26,36,21,32],skin[2],I,2)
  p([24,21,31,15,41,16,46,21,46,28,47,30,45,33,39,37,33,37,27,33,26,28],skin[3])
  if(!back){
    p([28,21,39,19,44,22,45,26,41,30,43,33,38,36,34,36,31,34,28,30],skin[4])
    p([27,21,33,24,39,21,46,23,45,19,38,17,29,17],skin[2])
    p([39,27,40,30,42,31,40,32,38,31],skin[3])
    l([39,32,41,32],skin[1]);d(40,30,skin[5])
    l([28,32,31,32],skin[3]);l([44,31,45,31],skin[3])
    // Foreshorten the far eye; matching glints help retain the small portrait.
    p([29,27,35,27,35,30,33,31,30,30],flax[5])
    p([32,27,35,27,35,30,33,31,32,30],I)
    l([29,28,30,27,35,27],D);d(33,28,grey[5]);d(34,30,hide[2])
    p([42,27,45,26,45,29,44,30,42,30],flax[5])
    l([42,27,44,26,45,26],D);l([44,27,44,29],I,2);d(44,27,grey[5]);d(45,30,hide[2])
    l([28,24,30,23,32,23,36,24],guard?grey[1]:h[1],2)
    l([41,24,44,23,46,23],guard?grey[1]:h[1],2)
    if(guard){
      p([25,30,29,33,32,34,36,32,42,32,45,34,43,38,39,41,34,40,29,38,26,35],grey[2],I)
      p([28,33,32,35,36,33,41,33,44,34,42,36,37,35,36,37,32,37],grey[4])
      l([35,35,39,35,41,36],D);l([36,38,39,39,41,37],grey[3])
    }else{
      l([35,35,38,35,39,34],skin[0]);d(37,36,skin[5])
      if(hunter)p([33,37,37,38,40,37,38,41,35,40],h[1],I)
    }
  }

  if(guard){
    // Bald crown with a silver fringe and clipped sideburns.
    p([16,26,16,19,18,15,23,11,29,9,37,9,43,12,47,17,47,22,44,21,40,19,31,19,25,24,24,31,19,31],grey[2],I)
    p([21,19,23,14,28,11,37,10,43,13,46,18,46,21,42,20,34,19,28,22,24,22],skin[3])
    p([23,17,27,13,33,11,39,12,43,15,44,18,38,17,32,18,26,20],skin[4])
    l(left?[38,13,41,15,42,16]:[26,15,29,13,32,13],skin[5],2)
    p([17,23,18,18,21,17,24,20,27,21,28,29,25,33,20,30],grey[3],grey[1])
    l([18,23,20,20,22,20,25,23],grey[5])
  }else{
    // Large, asymmetric forelock; the smaller swept-back group is visible
    // around the crown even when the face turns away.
    p([17,30,18,27,14,25,16,21,14,19,18,16,17,14,21,12,25,12,25,9,29,10,34,7,39,8,42,11,45,11,49,16,47,17,49,21,46,23,42,19,37,20,33,22,29,20,26,23,25,30,22,34],h[1],I,2)
    p([16,24,19,18,24,16,28,20,24,22,22,28,19,25],h[2])
    p([16,19,21,15,27,15,25,11,32,13,36,19,33,21,27,17,23,18],h[3])
    p([28,11,33,10,38,13,39,17,37,19,33,14],h[2])
    p([33,9,37,8,41,12,40,15,39,13],h[3])
    p([40,18,43,13,46,14,48,16,44,16,48,20,44,18],h[3])
    l([18,22,21,20,23,20],h[3]);l([27,17,30,17,33,20],h[1])
    l([21,15,24,14,27,15],h[left?3:4]);l([28,12,32,13,34,15],h[4])
    l([35,9,38,10,40,12],h[4]);l([43,14,45,14,46,15],h[left?4:3])
    d(29,12,h[5]);d(37,10,h[5]);d(22,15,h[left?4:5])
    if(hunter){
      p([18,17,20,13,26,10,31,7,37,7,43,12,38,12,35,10,36,13,32,12,26,14,24,17],h[2],I)
      p([21,15,26,11,32,8,37,8,39,10,34,9,28,12,25,15],h[3])
      l([22,15,26,12,29,11],h[4]);l([32,9,36,9],h[4])
      p([25,19,24,23,26,28,29,22,33,20,31,17],h[2],h[1])
      l([26,22,27,20,30,18],h[3])
    }
  }

  if(back){
    // Back view: raised hairline and exposed sliver of far cheek.
    p([16,23,24,19,29,18,38,17,45,19,46,27,42,34,36,38,26,38,20,35,17,30],h[1],I)
    p([17,23,24,19,31,17,39,16,45,18,45,24,40,29,35,31,32,34,26,33,21,30],h[2])
    p([18,23,22,18,29,16,34,17,30,21,27,24,25,29,20,27],h[3])
    p([31,27,35,20,41,16,40,20,36,23,32,31],h[3])
    l([18,26,22,29,28,33],h[1]);l([26,21,31,20,34,18],h[4])
    l([20,32,24,35,30,35],h[0]);l([33,35,37,31,39,28],h[1])
    if(guard)p([19,19,23,14,35,13,42,16,46,21,43,20,37,23,26,23],skin[3])
    if(hunter){
      p([27,32,24,35,18,34,15,38,17,39,13,44,19,43,24,40,30,36],h[2],I,2)
      l([17,39,20,36,24,36],h[4]);l([20,42,25,38],h[1]);l([25,33,29,37],brass[3],2)
    }
  }
  const ear=back?42:22
  e(ear,29,3,4,skin[2],D)
  l([ear-2,29,ear-1,27,ear+1,27,ear+2,28],skin[4])
  l([ear-1,30,ear,29,ear+1,30],skin[0])
  d(ear,32,skin[4])
  if(!guard)d(ear,33,brass[4])
}

function torso(g,who,back,sway){
  const {p,l,e,d}=g, guard=who===2,hunter=who===1
  const cloth=[claret,hide,steel][who]
  // Tunic splits just above the boot cuffs.
  p([23,48,42,49,43,61,36,64,30,62,26,65,19,62],cloth[1],I,2)
  p([22,55,39,55,40,60,35,61,31,60,27,62,21,61],cloth[2])
  l([22,61,27,62,29,61],cloth[3]);l([33,58,34,61],cloth[0])
  if(!back&&!hunter){
    p([38,54,41,55,43,62,38,63],guard?claret[3]:flax[3],I)
    d(39,59,guard?claret[5]:flax[5])
  }
  p([20,43,22,38,28,35,37,35,43,40,44,46,42,54,33,57,23,54],cloth[1],I,2)
  p([23,41,29,37,38,37,42,40,43,46,40,50,33,52,26,48],cloth[2])
  p([28,41,34,40,38,42,41,42,42,46,39,46,32,48,27,46],cloth[3])
  if(!back){
    if(!who){
      // Bone-white collar above a doublet with a turned-back lapel.
      p([26,37,31,38,38,39,42,37,41,43,37,48,35,43,30,44],flax[4],D)
      p([28,38,35,40,33,42,30,42],flax[5])
      l([36,41,38,43,40,40],flax[1])
      l([36,45,37,52],claret[1])
      for(const y of [47,50]){d(35,y,brass[4]);d(39,y,brass[3])}
    }else if(hunter){
      p([23,51,38,38,43,41,28,56],hide[2],D,2)
      l([25,52,40,40],hide[3],2);l([29,54,36,48],hide[1])
    }else{
      l([29,43,34,45,37,44,41,42],steel[4])
      l([26,48,34,51,41,49],steel[0]);l([28,49,34,51,41,49],steel[4])
      l([37,43,35,46],brass[3]);l([34,43,37,46],brass[4])
      l([31,38,38,41,42,39],claret[2],3)
    }
  }else{
    l([22,40,33,43,41,38],cloth[1],2)
    l([24,40,33,42,39,39],cloth[4])
    if(!who){
      p([19,42,29,40,39,41,37,44,30,45],claret[2])
      l([23,49,28,50,33,49],claret[1])
      l([23,51,29,52,35,50],claret[4])
    }
    if(guard){
      l([37,38,24,54],hide[0],5);l([37,38,24,54],hide[2],3)
    }
  }
  // Belt wraps around the torso. Buckle and pouch sit on different planes.
  p([21,51,32,54,43,51,43,55,32,58,21,55],hide[1],I)
  l([22,52,32,55,42,52],hide[3])
  if(!back){
    p([34,54,39,53,39,57,34,58],hide[0],brass[3]);l([34,54,38,53],brass[5]);d(37,55,brass[4])
  }else{
    p([22,53,29,54,28,60,22,59],hide[2],I)
    l([22,56,25,57,28,56],hide[1]);d(25,57,brass[4])
  }
  if(hunter){
    if(back){
      p([19,41,25,37,38,37,43,43,43+sway,53,26+sway,58,13+sway,54,16+sway,49],moss[1],I,2)
      p([20,42,35,39,36,45,39+sway,52,27+sway,54,17+sway,52],moss[2])
      p([23,41,27,43,21+sway,50,16+sway,52],moss[3])
      l([15+sway,53,26+sway,56,41+sway,52],moss[4])
      l([21,39,26,46,34,47,40,40],moss[0],2)
      p([20,39,23,36,37,36,38,40,34,44,27,45],moss[3],moss[1])
      l([22,40,27,43,34,43],moss[4])
    }else{
      p([29,37,40,36,45,40,49,46,50,52,44,48,37,45,33,50,26,54,18+sway,56,13+sway,56,18,42,22,38],moss[1],I,2)
      p([20,42,26,39,35,43,29,49,19+sway,52,15+sway,54],moss[2])
      p([23,41,27,40,33,43,27,44,18,50],moss[3])
      p([41,39,44,40,48,48,40,44],moss[3])
      l([15+sway,54,24,51,30,48,35,44],moss[4])
      l([40,44,48,49],moss[4]);l([26,40,33,44],moss[0])
      e(37,43,3,3,brass[2],I);e(37,43,1,1,brass[4]);d(36,42,brass[5])
    }
  }
}

function arm(canvas,left,who,near,back,step,bob){
  const guard=who===2, sleeve=[flax,hair,steel][who]
  const side=(near?1:-1)*(back?1:-1), x=32+side*11, y=(near?42:40)+bob
  const swing=step*(near?-1:1)
  const ex=x+side*3+Math.round(swing*.45),ey=y+8
  const hx=x+side*4+swing,hy=y+15+Math.round((back?-1:1)*swing*.35)-Math.round(Math.abs(swing)/3)
  const {l,p,e}=pen(canvas,left,0,0)
  // Shirt sleeves reach the cuff instead of floating on top of the fist.
  l([x,y,ex,ey,hx,hy],I,11)
  l([x,y,ex,ey,hx,hy],sleeve[1],8)
  const light=left?1:-1
  l([x+light,y-1,ex+light,ey-1],sleeve[3],6)
  l([x+light,y-2,ex+2*light,ey-3],sleeve[4],3)
  const glove=guard?hide:skin
  e(hx,hy,4,4,glove[2],I)
  p([hx-3,hy-2,hx,hy-3,hx+3,hy-1,hx+2,hy+2,hx-2,hy+1],glove[3])
  l([hx-2,hy-2,hx,hy-2],glove[4])
  l([hx+1,hy,hx+2,hy+1,hx+2,hy+2],glove[1])
  const cuff=pen(canvas,left,ex,ey)
  const band=guard?steel:who?hide:flax
  cuff.p([-5,-1,-2,-2,3,-2,5,0,5,3,1,2,-4,3,-5,2],band[2],I)
  cuff.l([-4,0,-1,-1,3,-1],band[4]);cuff.l([-3,1,0,0],band[3])
  const cap=pen(canvas,left,x,y)
  if(guard){
    const metal=(left===back)===near?steel:chestnut
    cap.p([-6,2,-4,-3,0,-5,4,-4,7,1,7,5,2,3,-4,5,-7,5],metal[2],I,2)
    cap.p([-5,2,-3,-2,0,-3,4,-2,5,1,0,0],metal[3])
    cap.l([-5,3,0,1,5,2],metal===chestnut?brass[4]:steel[4])
    cap.l([-2,-2,0,-3,2,-2],metal[4]);cap.d(-2,-1,metal[5])
  }else if(who===1){
    cap.p([-7,6,-5,-2,0,-5,5,-2,8,4,1,2,-3,5],moss[2],I)
    cap.p([-5,2,-3,-2,1,-4,5,0,0,-1],moss[3])
    cap.l([-6,5,0,1,7,3],moss[4])
  }else{
    cap.l([-3,-1,0,-2,2,-1],flax[5]);cap.l([-3,2,0,1,2,2],flax[2])
  }
}

function leg(canvas,left,who,near,back,step,lift,bob){
  const side=(near?1:-1)*(back?1:-1)
  const x0=32+side*5, y0=57+bob
  const x=x0+step, y=(near?80:75)+Math.round((back?-1:1)*step*.5)-lift
  const kx=x0+Math.round(step*.5)+Math.round(lift*.67),ky=Math.round((y0+y)*.5)-3
  const pants=[steel,hide,steel][who],trim=[hide,moss,steel][who]
  const a=pen(canvas,left,0,0)
  a.l([x0,y0,kx,ky,x,y-6],I,12)
  a.l([x0,y0,kx,ky,x,y-6],pants[1],9)
  a.l([x0,y0,kx,ky,x,y-8],pants[2],6)
  a.l([kx-2,ky-1,kx+1,ky],pants[3],2)
  const {p,l,d}=pen(canvas,left,x,y)
  // A raised toe on the rear view, and a broader lit toe box on the front.
  if(back){
    p([-5,-12,4,-13,5,-8,8,-6,8,-3,3,-1,-2,0,-6,-2],hide[1],I,2)
    p([-4,-8,2,-8,2,-4,-3,-3],hide[2]);l([4,-8,6,-6,7,-6],hide[3])
    l([-5,-3,0,-2,5,-4],hide[0])
  }else{
    p([-5,-12,4,-12,4,-7,8,-5,8,-2,5,0,0,0,-6,-3],hide[1],I,2)
    p([-4,-8,1,-8,2,-5,6,-5,7,-3,2,-2,-3,-4],hide[2])
    l([0,-5,3,-5,5,-4],hide[3]);d(1,-5,hide[4])
    l([-5,-3,0,-1,5,-1,7,-2],hide[0])
  }
  p([-6,-12,-2,-14,4,-14,5,-12,5,-9,0,-9,-5,-8],trim[2],I)
  l([-5,-11,-2,-12,3,-12],trim[3]);d(-3,-12,trim[4])
  if(who===2)l([-1,-10,1,-10],brass[3])
}

function pack(g,back){
  const {p,l,d}=g
  if(back){
    p([15,39,21,34,37,53,28,60],hide[2],I,2)
    l([18,40,29,55],hide[3],3);l([21,40,31,52],hide[4])
    l([22,50,31,45],hide[0],3);l([22,49,30,45],brass[3])
    l([28,57,35,52],brass[2],3);l([28,56,34,52],brass[4])
  }
  for(const [x,y] of [[8,30],[11,26],[16,26]]){
    l([x,y,x+7,y+11],I,4)
    l([x,y,x+7,y+11],hide[3])
    p([x-1,y,x+1,y,x+4,y+4,x+4,y+7,x+1,y+5],brass[4],I)
    l([x,y+1,x+3,y+5],flax[5])
    d(x+4,y+5,hide[3])
  }
  l([13,40,22,34],I,6);l([13,40,22,34],hide[2],3)
  l([13,39,20,34],brass[4])
}

export function actor(who,dir,frame=0){
  const c=make(64,88), left=dir<=1, back=dir===1||dir===2
  const stride=[0,6,0,-6,0][frame], bob=[0,1,-1,1,-1][frame]
  const sway=[0,1,-1,-2,0][frame], hunter=who===1
  const upper=pen(c,left,0,bob)
  leg(c,left,who,false,back,-stride,frame===2?4:0,bob)
  leg(c,left,who,true,back,stride,frame===4?4:0,bob)
  arm(c,left,who,false,back,stride,bob)
  if(hunter&&!back)pack(pen(c,left,sway,bob),back)
  torso(upper,who,back,sway)
  arm(c,left,who,true,back,stride,bob)
  if(hunter&&back)pack(pen(c,left,sway,bob),back)
  head(pen(c,left,frame?1:0,bob),who,back,left)
  return c
}
