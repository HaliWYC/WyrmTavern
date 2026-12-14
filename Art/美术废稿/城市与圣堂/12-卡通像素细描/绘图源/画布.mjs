import {make,palette,I,G} from './pen.mjs'
import {deflateSync} from 'node:zlib'
const b=Buffer.from
function u32(x){const a=Buffer.alloc(4);a.writeUInt32BE(x>>>0);return a}
function chunk(type,data){
 const bytes=Buffer.concat([b(type),data])
 let c=-1
 for(let x of bytes){c^=x;for(let i=0;i<8;i++)c=(c>>>1)^((c&1)?0xedb88320:0)}
 return Buffer.concat([u32(data.length),bytes,u32(c^-1)])
}
export function encode(w,h,buf){
 const pixels=Buffer.alloc((w+1)*h)
 for(let y=0;y<h;y++)pixels.set(buf.subarray(y*w,(y+1)*w),y*(w+1)+1)
 return Buffer.concat([b('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([u32(w),u32(h),b([8,3,0,0,0])])),chunk('PLTE',b(palette.join(''),'hex')),chunk('tRNS',b([0])),chunk('IDAT',deflateSync(pixels,{level:9})),chunk('IEND',b([]))])
}
export function draw(key,render,size=512){
 const p=make(size);render(p)
 if(key.endsWith('sanctuary'))p.star(15,17,11,G)
 const a=p.pixels,m=a.slice()
 // 外轮廓在最终笔触之外描一次。只从边界点向外点墨，保留拱洞和镂空窗。
 const offsets=[], radius=size===256?1:3
 for(let y=-radius;y<=radius;y++)for(let x=-radius;x<=radius;x++)if(x*x+y*y<=radius*radius+2)offsets.push(y*size+x)
 for(let i=0;i<a.length;i++){
   if(!a[i])continue
   const x=i%size,y=Math.floor(i/size)
   if(Math.min(x,y,size-1-x,size-1-y)<radius+2)throw Error(key+' 超过图标留边范围 '+x+', '+y)
   if(a[i+size]&&a[i-size]&&a[i+1]&&a[i-1])continue
   for(const d of offsets)if(!a[i+d])m[i+d]=I
 }
 return m
}
