// 简图使用少数色阶，大片明暗交代材质，零星的石板与草簇标出尺度。
// 所有笔触回卷到 128 格周期内，跨过街坊边界时仍接在同一位置。
import {readFileSync} from 'node:fs'
import {createHash} from 'node:crypto'
import {palette,grid,W,L,N,S} from '../地点图记/绘制图记/pen.mjs'
import {encode} from '../地点图记/绘制图记/绘制像素母稿.mjs'

const swatches=[
 'b4b37a bfbc87 c6bf90 cec397 d4c79e e4d5b2 9a9b62 e5d5ac',
 'b7c4c5 c1cccb cdd5d1 d8dcd4 e1e4db f1efe3 c6c1af d5cfbe',
 'c59568 d5aa77 dcb485 e3be8c e9c794 f4d5a4 b89066 f7dca9',
 'c3a280 cbb291 d5ba98 dbc19f dfc6a7 e8d1b0 c1aa8e e9cdab',
 'a2998a b3a58f bfb297 c5b99f cabfa8 d6caaf a3957d dac8a9',
 'b19878 ceb694 dcc6a5 e9d4af f0dbb5 f8ebc8 ae9577 e5caa4',
 'b59a74 c6aa82 d1b48b dabe93 e1c599 f0d6a8 b19872 e8cc9d',
 '74513f 926549 a9734b b78255 c59261 dbac78 6a503f ebc18d'
]
function streetTile(id){
 const c=swatches[id-1].split(' ').map(hex=>palette.push(hex)-1)
 let z=id*1903
 const rnd=n=>{z=(Math.imul(z,1664525)+1013904223)>>>0;return Math.floor(z*n/4294967296)}
 const out=new Uint8Array(128*128).fill(c[3])
 const point=(x,y,t)=>out[(y&127)*128+(x&127)]=c[t]
 function bar(x,y,n,t){for(let i=0;i<n;i++)point(x+i,y,t)}
 function patch(x,y,w,h,t){
   let bend=0
   for(let j=-h;j<=h;j++){
     if(!(j%2))bend+=rnd(5)-2
     const n=Math.round(w*Math.sqrt(1-j*j/(h*h)))
     bar(x-n+bend,y+j,n*2+rnd(4),t)
   }
 }
 function block(x,y,w,h,t){
   for(let j=1;j<h;j++)bar(x+1,y+j,w-1,t)
   bar(x+1,y,w-1,1); bar(x+2,y+1,w-3,5)
   for(let j=1;j<h;j++)point(x,y+j,1)
   bar(x+2,y+h-1,w-3,2);point(x+1,y+1,1);point(x+w-1,y+h-1,1)
 }
 if(id===4||id===5||id===6){
   // 庭院使用大石板，主街使用短而错缝的浅色铺石。
   const w=id===6?8:16,h=id===4?16:8
   for(let y=0;y<128;y+=h){
     const start=(y/h%2)*w/2
     for(let x=start;x<128+start;x+=w){
       const t=rnd(8)
       block(x,y,w,h,t<2?2:t>5?4:3)
       if(t===3)bar(x+3,y+3,w/2,4)
       if(t===1)bar(x+2,y+h-1,3,1)
     }
   }
 }else if(id===8){
   for(let x=0;x<128;x+=8){
     const t=2+rnd(3)
     for(let y=0;y<128;y++){
       bar(x,y,8,t);point(x,y,0);point(x+1,y,5)
       if(y%16===1)point(x+4,y,1)
     }
     for(let i=0;i<9;i++){
       const y=rnd(128),a=x+3+rnd(4)
       for(let j=0;j<8;j++)point(a,y+j,t-1)
     }
   }
 }else{
   for(let i=0;i<34;i++)patch(rnd(128),rnd(128),6+rnd(20),3+rnd(9),i%3===0?2:4)
   if(id===1||id===2)for(let i=0;i<4;i++){
     const x=rnd(128),y=rnd(128)
     patch(x,y,17,9,id===1?1:7)
     patch(x-4,y-2,10,6,id===1?0:6)
     patch(x-5,y-3,9,4,id===1?1:7)
   }
   for(let i=0;i<31;i++){
     const x=rnd(128),y=rnd(128),n=2+rnd(6)
     if(id===1&&i%2){
       bar(x,y,6,1)
       for(const j of [0,2,5]){point(x+j,y-1,6);point(x+j+(j>1?1:-1),y-2,6)}
     }else{
       bar(x,y,n,1);bar(x+1,y-1,n-1,5)
       if(!(i%4))bar(x+n,y+1,2,1)
     }
   }
   if(id===7)for(let i=0;i<12;i++)block(rnd(128),rnd(128),6+rnd(4),5,4)
 }
 return out
}

export function bakeStreets(assets,write){
 const path=new URL('Art/UI/Map/HumanRealmsStreetPaper.png',assets)
 const pixels=new Uint8Array(512*256)
 for(let i=0;i<8;i++){
   const tile=streetTile(i+1)
   for(let y=0;y<128;y++)pixels.set(tile.subarray(y*128,y*128+128),((i>>2)*128+y)*512+(i%4)*128)
 }
 write(path,encode(512,256,pixels))
 const meta=new URL(path+'.meta')
 const guid=createHash('sha256').update('WyrmTavern/Map/StreetPaper').digest('hex').slice(0,32)
 const settings=readFileSync(new URL('Art/UI/Map/HumanRealmsBuildingRoofs.png.meta',assets),'utf8')
 write(meta,settings.replace(/^guid: .+$/m,'guid: '+guid).replace('isReadable: 0','isReadable: 1'))
 const cfg=new URL('Resources/UI/HumanRealmsMap.asset',assets)
 const src=readFileSync(cfg,'utf8'),binding='  streetPaper: {fileID: 2800000, guid: '+guid+', type: 3}'
 write(cfg,src.includes('  streetPaper:')?src.replace(/^  streetPaper:.*$/m,binding):src.trimEnd()+'\n'+binding+'\n')
}

// 俯视的院树以两三株合冠，地面投影和枝冠同属一格，不额外铺底。
export function grove(slot){
 const {pixels,oval,rect,line,poly}=grid(96)
 const snow=slot===115||slot===116
 function tree(x,y,r){
   const dry=slot===117||slot===118
   const leaf=dry?[L[0],L[1],L[2],slot===117?L[3]:S[2],S[3]]:L
   oval(x+4,y+7,r,r-5,snow?N[2]:dry?W[2]:L[1])
   if(snow){
     // 俯视冷杉。积雪分三层压在上侧枝面，露出枝间的暗缝。
     for(const [a,b,c,turn] of [[1,0,L[0],0],[.9,-.07,L[1],.24],[.81,-.13,N[3],.24],[.62,-.12,N[2],0],[.55,-.2,N[4],0],[.28,-.29,N[5],.13]]){
       const ring=[]
       for(let j=0;j<18;j++){
         const theta=j*Math.PI/9+turn,rad=r*a*(j%2?.64:1-j%3*.045)
         ring.push(Math.round(x+Math.cos(theta)*rad),Math.round(y+r*b+Math.sin(theta)*rad*.92))
       }
       poly(ring,c)
     }
     return
   }
   for(const [dx,dy,k,scale] of [[.28,.31,1,.61],[-.37,.22,1,.53],[.54,-.08,2,.39],[-.08,.22,2,.58],[-.5,-.22,2,.44],[.17,-.36,2,.55],[-.25,-.45,3,.43],[.29,-.38,3,.32],[-.21,.08,3,.31]]){
     const u=x+Math.round(dx*r),v=y+Math.round(dy*r),h=Math.round(scale*r)
     oval(u,v,h,h-1,leaf[k],k===1?leaf[0]:leaf[k-1],2)
     if(k>=2)line(u-h/2,v-h+3,u,v-h+2,leaf[k+1],2)
   }
 }
 const pair=slot%2===0
 if(slot===119||slot===120){
   for(let j=0;j<3;j++)for(let i=0;i<3;i++){
     const x=10+i*26,y=10+j*25
     rect(x,y,x+21,y+21,W[2],W[1],2)
     rect(x+2,y+1,x+19,y+18,slot===119?W[3]:S[2])
     line(x+2,y+3,x+18,y+3,S[3],2)
     line(x+3,y+3,x+18,y+17,W[1],2)
     if(i!==1)line(x+18,y+3,x+3,y+17,W[1],2)
   }
 }else if(slot===117||slot===118){
   tree(32,32,22)
   tree(64,54,21)
   if(slot===117)tree(32,64,17)
 }else if(pair){
   tree(30,33,23)
   tree(65,34,18)
   tree(54,63,19)
 }else tree(44,44,35)
 return pixels
}
