import {grid,palette} from '../地点图记/绘制图记/pen.mjs'
import {encode} from '../地点图记/绘制图记/绘制像素母稿.mjs'
import mountains from './mountains.mjs'
import woods from './woods.mjs'
import details from './水陆.mjs'
import {writeFileSync} from 'node:fs'

// 格号写进 TerrainDetail.json。新增图案只向末尾追加，不对既有素材重排。
const cells = ('snowSpire snowMassif snowShelf snowRocks granite crag mesa foothill dunes '+
 'fir pines snowFir frostWood oak grove willow reeds cypress palm '+
 'breakers floes shoal stacks spring riffle field pasture heather post cairn lantern steps').split(' ')
const art={...mountains,...woods,...details}
if(cells.length!==32 || palette.length>256)throw Error('地形图集尺寸或调色板越界')
const sheet=new Uint8Array(1024*512)
cells.forEach((key,i)=>{
 const {pixels,...brush}=grid(128)
 art[key]({...brush,pixels})
 if(!pixels.some(Boolean))throw Error(key)
 for(let j=0;j<128;j++){
   if(pixels[j]||pixels[127*128+j]||pixels[j*128]||pixels[j*128+127]) throw Error(key+' 越界')
   sheet.set(pixels.subarray(j*128,j*128+128),((i>>3)*128+j)*1024+(i%8)*128)
 }
})
writeFileSync(new URL('../../../../Assets/Art/UI/Map/HumanRealmsTerrainSymbols.png',import.meta.url),encode(1024,512,sheet))
console.log(JSON.stringify(cells))
