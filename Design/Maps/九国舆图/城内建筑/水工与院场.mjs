// 九国城图里的水工与院场。与街坊屋面同向受光，在自己的俯视地块内绘制。
// 横向图格沿通道放置，船台和栈桥的入水端在右侧。
import {grid,W,S,T,A,G,B,L,N,K} from '../地点图记/绘制图记/pen.mjs'

export function facility(key){
  const g=grid(96)
  const {line,path,poly,rect,oval}=g
  const dark=W[0], stone=K[1]
  function slab(x,y,u,v,c=S){
    rect(x,y,u,v,c[2],dark,2)
    rect(x+1,y+1,u-2,v-3,c[3])
    path([x+1,v-3,x+1,y+1,u-2,y+1],c[4],2)
  }
  function post(x,y){
    oval(x+1,y+2,5,5,W[1],dark)
    oval(x,y,5,5,W[3],dark,2)
    oval(x-1,y-1,3,3,W[4])
    oval(x,y,2,2,W[2])
  }
  function current(x,y,u,v){
    rect(x,y,u,v,A[2],A[1],2)
    rect(x+3,y+2,u-2,v-3,A[3])
    for(let i=0;i<5;i++){
      const a=x+6+(i*23)%(u-x-15),b=y+6+(i*17)%(v-y-12)
      path([a,b,a+4,b,a+6,b-2,a+10,b-2],A[4],2)
    }
  }
  function roof(x,y,u,v,c){
    rect(x+1,y+2,u+1,v+3,W[1],dark)
    const h=Math.floor((y+v)/2),q=Math.floor((v-y)*.42)
    rect(x,y,u,v,c[2],dark,2)
    rect(x+2,y+2,u-2,h,c[3])
    poly([x+1,y+2,x+q,h,x+1,v-2],c[4])
    poly([u-1,y+2,u-q,h,u-1,v-2],c[1])
    for(let i=x+q+3;i<u-q;i+=6){
      line(i,y+2,i,h-2,c[4])
      line(i+1,h+2,i+1,v-1,c[1])
    }
    path([x+1,v-1,x+q,h,u-q,h,u-1,v-1],c[0],2)
    path([x+1,y+1,x+q,h-1,u-q,h-1,u-1,y+1],c[5])
    line(x+q-2,h,u-q+2,h,c[4],2)
  }
  function crate(x,y){
    slab(x,y,x+12,y+12,W)
    rect(x+2,y+2,x+10,y+10,W[2])
    line(x+2,y+2,x+10,y+10,W[4],2)
  }
  function rail(y){
    slab(6,y,89,y+8,K)
    rect(9,y+2,87,y+5,S[4])
    for(let x=15;x<88;x+=11)line(x,y+1,x,y+5,S[1])
    for(const x of [10,31,63,85])slab(x-4,y-2,x+4,y+9,S)
  }
  function ring(cx,cy,r,c){
    const points=Array.from({length:8},(_,i)=>{
      const a=(i+.5)*Math.PI/4
      return [cx+Math.cos(a)*r,cy+Math.sin(a)*r]
    })
    for(let j=0;j<8;j++){
      const p=points[j],q=points[(j+1)%8]
      poly([cx,cy,...p,...q],c[[1,2,3,4,4,3,2,1][j]],c[0])
      line(cx,cy,...p,c[4])
    }
    poly(points.flat(),null,dark,2)
  }
  switch(key){
    case 'woodshed-yard':
    case 'snow-yard': {
      // 留出整块空地。三面矮篱，一侧开口，积雪压在背阴墙脚。
      const timber=key==='woodshed-yard'
      poly([8,9,85,9,87,82,48,85,10,80],S[3])
      poly([9,8,85,9,84,74,78,56,79,24,65,19,29,23,12,45],N[3])
      poly([9,8,85,9,83,35,76,18,53,14,30,18,11,24],N[5])
      for(const x of [9,84]){
        rect(x-3,8,x+3,83,W[2],W[0])
        for(let y=9;y<=84;y+=24)rect(x-4,y-2,x+4,y+3,W[3],W[0])
      }
      for(let x=13;x<82;x+=7)rect(x,7,x+5,13,W[3],W[1])
      line(11,7,85,7,N[5],3)
      if(timber){
        for(const y of [23,29,35]){
          rect(19,y-2,50,y+3,W[2],W[0])
          line(20,y-1,48,y-1,W[4])
          rect(47,y-1,50,y+1,S[3])
        }
        for(const x of [22,42])line(x,21,x,37,W[0],2)
        crate(62,23)
      }else{
        for(const y of [24,37]){
          rect(21,y,69,y+10,W[2],W[1])
          for(let x=24;x<67;x+=8)line(x,y+1,x+4,y+5,N[3],2)
          line(23,y,67,y,N[5],2)
        }
      }
      for(let y=57;y<87;y+=10)line(39+y%4,y,49+y%4,y-1,S[2],4)
      break
    }
    case 'jetty': {
      // 狭长木栈桥按实际宽度压缩短轴。
      rect(2,9,93,86,W[2],dark,2)
      for(let x=3;x<=90;x+=3){
        line(x,11,x,84,W[1])
        line(x+1,11,x+1,84,W[x%2?4:3])
      }
      for(const y of [16,74]){
        rect(2,y,93,y+6,W[1],dark)
        for(let x=6;x<93;x+=14){
          rect(x-1,y-6,x+1,y+11,W[0])
          line(x,y-4,x,y+3,N[5])
        }
      }
      break
    }
    case 'stone-quay': {
      // 长岸的砌石泊台。短边是水陆方向，压低系缆桩的宽度以适应长地块。
      slab(3,12,92,82,K)
      for(let y=15;y<81;y+=13){
        line(5,y,90,y,S[2],2)
        for(let x=7+(y%2)*4;x<90;x+=9)line(x,y,x,y+12,K[1])
      }
      slab(4,13,91,23,S)
      for(let x=10;x<=87;x+=19){
        rect(x-2,18,x+2,33,W[1],dark)
        oval(x,18,3,7,W[3],dark)
        line(x-1,16,x+1,16,S[4],2)
      }
      for(const x of [9,20,73]){
        rect(x,42,x+8,70,W[3],dark)
        for(let j=0;j<3;j++)line(x+1,46+9*j,x+7,46+9*j,W[1],2)
        line(x+1,43,x+7,69,W[5],2)
      }
      break
    }
    case 'upright-bridge': {
      const base=facility('bridge')
      for(let y=0;y<96;y++)for(let x=0;x<96;x++)g.pixels[y*96+x]=base[(95-x)*96+y]
      break
    }
    case 'hall-gallery':
    case 'home-gallery': {
      // 两座狭长曲廊依照六个勘测转角画内外檐，屋脊在折点相交。
      const hall=key==='hall-gallery'
      const outer=hall?[4,2,53,26,93,84]:[2,73,44,2,93,77]
      const inner=hall?[2,12,45,37,85,93]:[6,85,44,21,89,92]
      const ridge=outer.map((n,i)=>Math.round((n+inner[i])/2))
      for(const i of [0,2]){
        const side=(a,b)=>[...a.slice(i,i+4),...b.slice(i+2,i+4),...b.slice(i,i+2)]
        poly(side(outer,ridge),B[4],dark)
        poly(side(ridge,inner),B[2],dark)
        for(let t=1;t<8;t++){
          const xy=a=>[0,1].map(j=>Math.round(a[i+j]+(a[i+j+2]-a[i+j])*t/8))
          line(...xy(ridge),...xy(inner),B[1])
        }
      }
      path(ridge,G[3],2)
      break
    }
    case 'pier': {
      // T 形木栈，登船面双列系缆柱，木板留出装卸通道。
      poly([31,34,39,31,42,18,84,18,91,32,89,72,76,80,40,76,34,59],A[3],A[2])
      path([44,68,49,68,52,66,58,66],A[4],2)
      path([36,28,39,28,41,26,46,26],A[4],2)
      rect(6,32,77,65,W[1],dark,2)
      for(let x=7;x<64;x+=7)slab(x,33,x+6,62,W)
      for(const y of [34,59])line(6,y,66,y,W[1],3)
      rect(59,12,85,84,W[1],dark,2)
      for(let y=13;y<80;y+=7)slab(60,y,84,y+6,W)
      for(const y of [16,47,79])for(const x of [61,83])post(x,y)
      for(const y of [34,60])for(const x of [10,36])post(x,y)
      crate(18,47)
      break
    }
    case 'slip': {
      current(53,10,90,85)
      slab(6,16,58,80,S)
      for(let x=10;x<85;x+=8)slab(x,23,x+4,73,W)
      for(const y of [28,61])slab(6,y,88,y+6,W)
      // 开口船壳，龙骨与成对肋材贴合外舷。
      const hull=[14,36,30,31,53,33,69,39,80,48,69,57,53,63,30,65,14,60]
      poly(hull,W[4],dark,3)
      poly([18,40,30,36,52,37,68,43,74,48,68,53,52,59,30,60,18,56],W[1],W[2])
      for(const [x,h] of [[23,10],[33,12],[43,12],[53,10],[63,6]])line(x,48-h,x,48+h,W[3],3)
      line(16,48,76,48,W[5],3)
      break
    }
    case 'bridge': {
      current(21,6,74,89)
      // 桥墩的分水尖，台阶两端退回桥台。
      for(const y of [23,73]){
        const d=y<48?-1:1
        poly([36,y,36,y+d*7,47,y+d*16,59,y+d*7,59,y],K[4],stone,2)
        poly([38,y,38,y+d*6,47,y+d*13,47,y],S[4])
      }
      slab(5,22,90,73,S)
      for(let y=32;y<62;y+=8){
        line(7,y,88,y,S[2])
        for(let x=11+y%16;x<87;x+=16)line(x,y,x,y+7,S[2])
      }
      for(const x of [8,14,20,75,81,87]){
        line(x,32,x,63,S[1],2)
        line(x+2,32,x+2,63,S[4])
      }
      rail(21);rail(66)
      break
    }
    case 'sluice': {
      current(24,5,71,90)
      for(const x of [14,69])slab(x,7,x+12,88,K)
      for(const x of [29,45,61]){
        rect(x,28,x+5,62,A[1],stone)
        path([x,57,x,71,x-2,75],A[5],2)
      }
      slab(5,26,90,53,W)
      for(let x=9;x<90;x+=7)line(x,29,x,51,W[2])
      slab(10,48,85,55,K)
      for(const x of [21,74]){
        slab(x-8,19,x+8,61,S)
        oval(x,40,12,12,W[2],dark,2)
        oval(x,40,8,8,K[1],G[3],2)
        for(const d of [1,-1])line(x-5,40-d*5,x+5,40+d*5,G[3],2)
        oval(x,40,3,3,G[4],dark)
      }
      break
    }
    case 'well': {
      poly([26,7,68,7,87,28,87,66,67,87,27,87,7,66,7,28],S[3],W[1],2)
      for(const x of [16,69])slab(x,23,x+9,69,W)
      oval(49,53,25,24,S[1],dark,2)
      oval(47,50,24,23,S[4],W[1],2)
      for(let i=0;i<12;i++){
        const a=i*Math.PI/6
        line(47+23*Math.cos(a),50+22*Math.sin(a),47,50,S[1],2)
      }
      oval(47,50,16,15,A[2],stone,3)
      oval(49,53,12,10,A[3])
      path([41,55,46,55,49,53,54,53],A[4],2)
      roof(10,12,84,34,A)
      post(21,67);post(74,67)
      break
    }
    case 'pool': {
      slab(8,14,87,83,K)
      slab(10,14,85,79,S)
      current(18,23,77,71)
      for(let x=22;x<81;x+=13){
        line(x,15,x,22,S[2]); line(x,73,x,78,S[2])
      }
      for(const y of [34,48,61]){
        line(11,y,16,y,S[1]);line(79,y,84,y,S[1])
      }
      for(const [y,v] of [[5,30],[66,90]]){
        slab(36,y,59,v,K)
        rect(41,y,54,v,A[3])
        line(44,y+3,44,v-2,A[4],2)
      }
      oval(47,38,11,5,null,A[4],2)
      oval(47,38,5,2,A[5])
      break
    }
    case 'salt':
    case 'garden': {
      const salt=key==='salt'
      slab(6,7,89,87,salt?S:W)
      for(const x of [10,51])for(const y of [11,50]){
        if(salt){
          rect(x,y,x+33,y+32,y===11?B[4]:N[4],K[2],2)
          poly([x+2,y+2,x+31,y+2,x+29,y+6,x+23,y+10,x+8,y+12,x+6,y+21,x+2,y+24],N[5])
          if(y===50)poly([x+6,y+28,x+15,y+15,x+26,y+28],S[5],S[3])
        }else{
          rect(x,y,x+33,y+32,W[2],W[1],2)
          for(let i=x+6;i<x+31;i+=11){
            line(i,y+4,i,y+30,W[1],6)
            for(let j=y+6;j<y+30;j+=9){
              oval(i,j,5,4,L[2],L[0])
              oval(i-1,j-2,3,2,x===10?L[4]:L[3])
            }
          }
        }
      }
      line(47,8,47,86,salt?A[3]:S[3],3)
      line(9,47,86,47,salt?A[3]:S[3],3)
      break
    }
    case 'yard': {
      slab(7,8,88,86,S)
      roof(6,9,89,32,T)
      for(const x of [9,67]){
        slab(x,35,x+19,80,W)
        for(const y of [37,51,65]){
          rect(x+2,y,x+17,y+10,W[1])
          rect(x+4,y+1,x+14,y+6,G[3])
          line(x+5,y+1,x+12,y+1,G[4])
        }
      }
      crate(34,39);crate(46,44)
      rect(30,82,65,87,S[3])
      for(const x of [27,68])post(x,84)
      break
    }
    case 'beacon': {
      oval(49,50,40,40,K[2],stone,2)
      oval(47,47,39,39,S[3],stone,2)
      for(let i=0;i<12;i++){
        const a=i*Math.PI/6
        line(47,47,47+38*Math.cos(a),47+38*Math.sin(a),S[1],2)
      }
      ring(47,47,33,A)
      oval(47,47,17,17,K[0],G[3],2)
      oval(47,47,12,12,G[2])
      oval(45,45,9,9,G[4])
      oval(44,43,5,5,G[5])
      break
    }
    case 'gauge': {
      current(26,8,88,87)
      slab(6,11,32,84,K)
      for(const y of [13,68])slab(16,y,70,y+14,W)
      rect(46,9,62,86,S[4],dark,2)
      for(let y=14;y<=83;y+=6)line(47,y,y%12===2?58:53,y,W[1],2)
      rect(42,49,66,57,T[2],dark)
      line(44,50,64,50,T[4],2)
      post(23,19);post(23,74)
      break
    }
    case 'arena': {
      oval(48,50,42,39,S[1],W[0],2)
      oval(47,46,42,39,S[3],W[1],2)
      for(let i=0;i<24;i++){
        const a=i*Math.PI/12
        line(47,46,47+40*Math.cos(a),46+37*Math.sin(a),i%3?S[2]:W[1],i%3?1:2)
      }
      for(const r of [36,31,26])oval(47,46,r,r-3,null,S[4],2)
      oval(47,46,23,20,S[2],W[1],2)
      oval(48,48,20,17,S[3])
      for(const x of [6,73])roof(x,37,x+15,54,T)
      break
    }
    default: throw Error('未知院场图格 '+key)
  }
  return g.pixels
}
