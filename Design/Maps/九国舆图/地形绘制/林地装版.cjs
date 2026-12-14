// 林地原稿每块单独占一格。以天际线装入方形上限 4096 的图页，保留两个透明像素的间隔。
// 尺寸、坐标和图层来自同一次绘制，装版不会改变地理坐标和绘制先后。
const {writeFileSync,readFileSync,existsSync}=require('node:fs')
const {join}=require('node:path')
const {deflateSync}=require('node:zlib')
const {createHash}=require('node:crypto')
const art=join(__dirname,'../../../../Assets/Art/UI/Map')
const u32=n=>{const b=Buffer.alloc(4);b.writeUInt32BE(n>>>0);return b}
const crcTable=Uint32Array.from({length:256},(_,n)=>{
  for(let i=0;i<8;i++)n=n&1?0xedb88320^(n>>>1):n>>>1
  return n>>>0
})
function chunk(name,data){
  const bytes=Buffer.concat([Buffer.from(name),data])
  let crc=-1
  for(const b of bytes)crc=crcTable[(crc^b)&255]^(crc>>>8)
  return Buffer.concat([u32(data.length),bytes,u32(~crc)])
}
function png(width,height,pixels){
  const bytes=Buffer.from(pixels.buffer)
  const rows=Buffer.alloc((4*width+1)*height)
  for(let y=0;y<height;y++)bytes.copy(rows,y*(4*width+1)+1,y*width*4,(y+1)*width*4)
  return Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),
    chunk('IHDR',Buffer.concat([u32(width),u32(height),Buffer.from([8,6,0,0,0])])),
    chunk('IDAT',deflateSync(rows,{level:6})),chunk('IEND',Buffer.alloc(0))])
}
function write(file,data){
  if(!existsSync(file)||!readFileSync(file).equals(Buffer.from(data)))writeFileSync(file,data)
}
function layout(tiles,width){
  // 以每两列为一步，优先填平较低的区间。
  const skyline=new Uint16Array(width/2)
  let height=0
  for(const t of tiles){
    const n=Math.ceil((t.w+2)/2)
    let level=Infinity,left=0
    for(let a=0;a+n<=skyline.length;a++){
      let y=0
      for(let i=a;i<a+n;i++){
        y=Math.max(y,skyline[i])
        if(y>=level){a=i;break}
      }
      if(y<level){level=y;left=a}
    }
    if(!Number.isFinite(level))throw Error('林块过大')
    t.x=left*2+1;t.y=level+1
    height=Math.max(height,t.y+t.h+1)
    skyline.fill(t.y+t.h+1,left,left+n)
  }
  return Math.ceil(height/4)*4
}
function page(stem,tiles){
  tiles.sort((a,b)=>b.h-a.h||b.w-a.w)
  let best
  for(let w=4096;w>=1024;w-=128){
    if(tiles.some(t=>t.w+2>w))break
    const h=layout(tiles,w)
    if(h<=4096&&(!best||w*h<best.w*best.h))best={w,h}
  }
  if(!best)throw Error('地形图页超出 4096 上限，请拆分 '+stem)
  const {w,h}=best
  layout(tiles,w)
  const data=new Uint32Array(w*h)
  for(const t of tiles)for(let j=0;j<t.h;j++)
    data.set(t.pixels.subarray(j*t.w,(j+1)*t.w),t.x+w*(t.y+j))
  const file=join(art,'HumanRealmsForest'+stem+'.png')
  const key=file+'.meta'
  const guid=existsSync(key)?readFileSync(key,'utf8').match(/^guid: (\w+)/m)[1]:
    createHash('sha256').update('WyrmTavern/Map/Forest/'+stem).digest('hex').slice(0,32)
  const template=readFileSync(join(art,'HumanRealmsPlaceDetails.png.meta'),'utf8')
  write(file,png(w,h,data))
  const meta=existsSync(key)?readFileSync(key,'utf8'):template.replace(/^guid: .+$/m,'guid: '+guid)
  write(key,meta.replace(/enableMipMap: \d+/g,'enableMipMap: 0').replace(/filterMode: \d+/g,'filterMode: 0')
      .replace(/textureCompression: \d+/g,'textureCompression: 0').replace(/[ \t]+$/gm,''))
  console.error(stem,tiles.length+' 片',w+' × '+h)
  return guid
}
module.exports=({bands,groveSources},woodcut)=>{
  const pages=[[],[]]
  const plots=groveSources.map(s=>{
    const levels=woodcut(s)
    // 独立复查近景母稿上的全部实色像素，防止疏密场的粗采样在水岸和城墙处漏掉狭缝。
    if(!s.region){
      for(let k=0;k<levels[1].length;k++){
        if(!levels[1][k])continue
        const u=k%s.width,v=Math.floor(k/s.width)
        if(s.habitat(u,v)<0)throw Error('城郊林地越过水岸、道路或街区 '+[s.x+s.w*u/s.width,s.y+s.h*v/s.height])
      }
    }
    const tiles=levels.map((pixels,i)=>{
      const t={w:s.width/(i?1:4),h:s.height/(i?1:4),pixels}
      if(pixels.length!==t.w*t.h||!pixels.some(x=>x!==0))throw Error('林地网格错误 '+s.x+','+s.y)
      pages[+!s.region].push(t)
      return t
    })
    return {s,tiles}
  })
  const guids=pages.map((p,i)=>page(['Ranges','Outskirts'][i],p))
  for(const band of bands){
    if(!band.plots)continue
    band.page=band.underWater?0:1
    band.groves=band.plots.flatMap(id=>{
      const {s,tiles}=plots[id],t=tiles[band.level]
      if(s.region!==band.underWater)throw Error('林地区域与图页不匹配')
      return [s.x,s.y,s.w,s.h,t.x,t.y,t.w,t.h]
    })
    delete band.plots
    delete band.level
  }
  const file=join(art,'../../../Resources/UI/HumanRealmsMap.asset')
  const current=readFileSync(file,'utf8')
  const list='  forestPages:\n'+guids.map(g=>'  - {fileID: 2800000, guid: '+g+', type: 3}').join('\n')+'\n'
  write(file,/^  forestPages:/m.test(current)?current.replace(/^  forestPages:.*\n(?:  - .*\n)*/m,list):current.trimEnd()+'\n'+list)
  return {bands}
}
