import {readFileSync,writeFileSync,existsSync} from 'node:fs'
import {createHash} from 'node:crypto'
import {palette} from '../地点图记/绘制图记/pen.mjs'
import {encode} from '../地点图记/绘制图记/绘制像素母稿.mjs'
import {roofArt,nations} from './屋面.mjs'
import {bakeStreets,grove} from './街面.mjs'
import {facility} from './水工与院场.mjs'

const checking=process.argv.includes('--check')
function write(url,data){
 if(existsSync(url)&&readFileSync(url).equals(Buffer.from(data)))return
 if(checking)throw Error('图集或配置需要重绘 '+url)
 writeFileSync(url,data)
}
const assets=new URL('../../../../Assets/',import.meta.url)
const sheet=new URL('Art/UI/Map/HumanRealmsBuildingRoofs.png',assets)
const config=new URL('Resources/UI/HumanRealmsMap.asset',assets)
const meta=new URL(sheet+'.meta')
const near=new URL('Art/UI/Map/HumanRealmsForestRanges.png.meta',assets)
const size=96,cols=8,rows=15,width=cols*size,height=rows*size
const rgb=hex=>hex.match(/../g).map(channel=>parseInt(channel,16))
// 图记用的深葡萄墨在街区尺寸下过重。把同一色板往纸色调一阶，檐下仍保留深褐。
for(let k=1;k<palette.length;k++){
 const [r,g,b]=rgb(palette[k]),l=.27*r+.61*g+.12*b
 palette[k]=[r,g,b].map((c,j)=>Math.round(c*.68+l*.15+[209,185,145][j]*.17).toString(16).padStart(2,'0')).join('')
}
const white=palette.push('ffffff')-1
const pixels=new Uint8Array(width*height)
const keys=['pier','slip','bridge','sluice','well','pool','salt','garden','yard','beacon','gauge','arena']
const roles=['home','loft','annex','barn','court','palace','market','gate']
const special=['ell','ell-shop','return','return-shop','audience','basilica','stalls','tenements',
 'frost','metal','shadow','light','death','fire','corrosion','life',...keys,'bath','cupola','forge','gallery','lime','stone-quay','upright-bridge','hall-gallery','home-gallery','woodshed-yard','snow-yard','jetty',
 null,'lime-group','snow-fir','snow-group','orchard','juniper','cargo','bales']
const cells=[]
for(let id=1;id<=72+special.length;id++){
 if(id===113)continue // 留给街道与院地的白色采样点
 const slot=id-1
 const name=id<=72?nations[slot>>3]+'-'+roles[slot%8]:special[id-73]
 const pic=id===105||id>113?grove(id):(id>=89&&id<=100)||id>105?facility(name):roofArt(id)
 const sum=[0,0,0]
 let ink=0
 for(let y=0;y<size;y++)for(let x=0;x<size;x++){
   const p=pic[x+y*size]
   if(!p)continue
   if(!x||x===95||!y||y===95||!palette[p])throw Error('格缘出界 '+name+' '+[x,y])
   pixels[(slot%cols)*size+x+(Math.floor(slot/cols)*size+y)*width]=p
   rgb(palette[p]).forEach((v,j)=>sum[j]+=v)
   ink++
 }
 if(ink<200)throw Error('空格 '+name)
 cells.push({id,name,rgb:sum.reduce((a,n)=>a*256+Math.round(n/ink),0)})
}
// uGUI 的原有街道与建筑同一网格。预留最后一行的左下白点给未贴图顶点。
for(let y=height-4;y<height;y++)pixels.fill(white,y*width,y*width+4)
write(sheet,encode(width,height,pixels))
write(new URL('图格索引.json',import.meta.url),JSON.stringify({size,cols,rows,cells},null,2)+'\n')
const guid=existsSync(meta)?readFileSync(meta,'utf8').match(/^guid: (\w+)/m)[1]:
 createHash('sha256').update('WyrmTavern/Map/BuildingRoofs').digest('hex').slice(0,32)
const settings=readFileSync(existsSync(meta)?meta:near,'utf8').replace(/^guid: .+$/m,'guid: '+guid)
write(meta,settings)
const atlas=readFileSync(config,'utf8'),binding='  buildingRoofs: {fileID: 2800000, guid: '+guid+', type: 3}'
write(config,atlas.includes('  buildingRoofs:')?atlas.replace(/^  buildingRoofs:.*$/m,binding):atlas.trimEnd()+'\n'+binding+'\n')
bakeStreets(assets,write)
console.log(cells.length+' 格俯视建筑与设施，图集 '+width+' × '+height)
