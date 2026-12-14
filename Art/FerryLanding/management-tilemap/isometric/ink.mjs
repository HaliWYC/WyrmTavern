// Integer pixel art primitives for the ferry hall, including lossless RGBA export.
import {deflateSync,crc32} from 'node:zlib';
import {writeFileSync} from 'node:fs';
function u32(n){const b=Buffer.alloc(4);b.writeUInt32BE(n);return b}
function chunk(name,bytes){
 const payload=Buffer.concat([Buffer.from(name),bytes]);
 return Buffer.concat([u32(bytes.length),payload,u32(crc32(payload))]);
}
const colors=new Map();
const {round:r,abs,min,max,sqrt}=Math;
function ink(c){
 if(c==null)return 0;
 if(typeof c==='number')return c;
 if(!colors.has(c)){
  const s=c.replace(/^#/,'');
  if(!/^[0-9a-f]{6}([0-9a-f]{2})?$/i.test(s))throw Error('Unknown ink '+c);
  colors.set(c,parseInt(s.length===6?s+'ff':s,16));
 }
 return colors.get(c);
}
export function make(w,h){
 const pixels=new Uint32Array(w*h);
 function dot(x,y,c){
  x=r(x);y=r(y);
  if(x>=0&&y>=0&&x<w&&y<h)pixels[y*w+x]=ink(c);
 }
 function get(x,y){x=r(x);y=r(y);return x>=0&&y>=0&&x<w&&y<h?pixels[y*w+x]:0}
 function stamp(x,y,c,b){
  if(b<=1)return dot(x,y,c);
  const lo=-Math.floor((b-1)/2),hi=lo+b-1,m=(lo+hi)/2;
  for(let i=lo;i<=hi;i++)for(let j=lo;j<=hi;j++)
    if((i-m)**2+(j-m)**2<=b*b/4)dot(x+i,y+j,c);
 }
 function line(x,y,a,b,c,t=1){
  x=r(x);y=r(y);a=r(a);b=r(b);t=max(1,r(t));c=ink(c);
  const n=max(abs(a-x),abs(b-y));
  if(!Number.isFinite(n))throw Error('Bad line');
  if(!n)return stamp(x,y,c,t);
  for(let i=0;i<=n;i++)stamp(r(x+(a-x)*i/n),r(y+(b-y)*i/n),c,t);
 }
 function path(pts,c,t=1){for(let i=2;i<pts.length;i+=2)line(pts[i-2],pts[i-1],pts[i],pts[i+1],c,t)}
 function rect(x,y,a,b,c,o=null,t=1){
  x=r(x);y=r(y);a=r(a);b=r(b);
  if(c!=null)for(let j=max(0,min(y,b));j<=min(h-1,max(y,b));j++){
   const l=max(0,min(x,a)),u=min(w-1,max(x,a));
   if(l<=u)pixels.fill(ink(c),j*w+l,j*w+u+1);
  }
  if(o!=null)path([x,y,a,y,a,b,x,b,x,y],o,t);
 }
 function poly(pts,c,o=null,t=1){
  const p=pts.map(r),ys=p.filter((v,i)=>i%2);
  if(c!=null)for(let y=max(0,min(...ys));y<=min(h-1,max(...ys));y++){
   const xs=[];
   for(let i=0,j=p.length-2;i<p.length;j=i,i+=2){
    const a=p[i+1],b=p[j+1];
    if((a>y)!==(b>y))xs.push(p[i]+(p[j]-p[i])*(y-a)/(b-a));
   }
   xs.sort((a,b)=>a-b);
   for(let i=1;i<xs.length;i+=2)rect(xs[i-1],y,xs[i],y,c);
  }
  if(o!=null||c!=null)path([...p,p[0],p[1]],o??c,o==null?1:t);
 }
 function oval(x,y,a,b,c,o=null,t=1){
  x=r(x);y=r(y);a=abs(r(a));b=abs(r(b));
  if(!a||!b)return line(x-a,y-b,x+a,y+b,o??c,t);
  for(let j=-b;j<=b;j++){
   const i=r(a*sqrt(1-j*j/(b*b)));
   if(c!=null)rect(x-i,y+j,x+i,y+j,c);
   if(o!=null){stamp(x-i,y+j,o,t);stamp(x+i,y+j,o,t)}
  }
  if(o!=null)for(let i=-a;i<=a;i++){
   const j=r(b*sqrt(1-i*i/(a*a)));
   stamp(x+i,y-j,o,t);stamp(x+i,y+j,o,t);
  }
 }
 function blit(src,x,y,mirror=false){
  for(let j=0;j<src.h;j++)for(let i=0;i<src.w;i++){
   const p=src.pixels[j*src.w+i];if(p&255)dot(x+(mirror?src.w-1-i:i),y+j,p);
  }
 }
 function save(file){
  const raw=Buffer.alloc(h*(1+4*w));
  for(let i=0;i<pixels.length;i++)raw.writeUInt32BE(pixels[i],1+i*4+Math.floor(i/w));
  writeFileSync(file,Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
   chunk('IHDR',Buffer.concat([u32(w),u32(h),Buffer.from([8,6,0,0,0])])),
   chunk('IDAT',deflateSync(raw,{level:9})),chunk('IEND',Buffer.alloc(0))]));
 }
 return {dot,get,line,rect,poly,path,oval,blit,save,w,h,pixels};
}
