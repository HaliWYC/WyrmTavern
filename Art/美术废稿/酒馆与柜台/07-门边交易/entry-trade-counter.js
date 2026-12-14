function drawEntryTradeCounter(scene, {includeTray=false}={}) {
  const ns='http://www.w3.org/2000/svg';
  const make=(parent,type,attrs)=>{
    const node=document.createElementNS(ns,type);
    for(const [k,v] of Object.entries(attrs))node.setAttribute(k,v);
    parent.appendChild(node);return node;
  };
  // One 16.5-pixel cell on the 768-wide art plate spans 41.25 viewBox units.
  const cell=41.25;
  const table={x:590,y:458.75,cols:18,rows:6};
  const cabinet={x:590,y:728.75,cols:18,rows:8};
  const tray={x:1346,y:599,cols:4,rows:2};
  const rect=(g,x,y,w,h,attrs={})=>make(g,'rect',{x,y,width:w,height:h,...attrs});
  function grid(g,b,color,opacity=1){
    const w=b.cols*cell,h=b.rows*cell;
    let d='';
    for(let c=1;c<b.cols;c++)d+='M'+(b.x+c*cell)+' '+b.y+'v'+h;
    for(let r=1;r<b.rows;r++)d+='M'+b.x+' '+(b.y+r*cell)+'h'+w;
    return make(g,'path',{class:'grid-line',d,stroke:color,'stroke-opacity':opacity});
  }
  function woodGrid(g,b,tint,line,opacity){
    const {x,y,cols,rows}=b,w=cols*cell,h=rows*cell;
    // Local coordinates anchor the alternating tint to the playable squares.
    const field=make(g,'g',{transform:'translate('+x+' '+y+')'});
    rect(field,0,0,w,h,{fill:tint,'fill-opacity':.18,stroke:line,'stroke-opacity':opacity*.7});
    rect(field,0,0,w,h,{fill:'url(#wood-cells)'});
    grid(g,b,line,opacity);
  }
  function smallTray(g,b){
    const {x,y,cols,rows}=b,w=cols*cell,h=rows*cell;
    rect(g,x-10,y-4,w+23,h+24,{fill:'#402f24',opacity:.5,rx:1});
    rect(g,x-11,y-11,w+22,h+22,{fill:'url(#rim)',stroke:'#412b1c','stroke-width':2,rx:2});
    rect(g,x-8,y-8,w+16,h+16,{fill:'none',stroke:'#bf9763','stroke-width':2});
    for(const [cx,cy,sx,sy] of [[x-11,y-11,1,1],[x+w+11,y-11,-1,1],[x-11,y+h+11,1,-1],[x+w+11,y+h+11,-1,-1]])
      make(g,'path',{d:'M'+cx+' '+cy+'l'+(10*sx)+' '+(10*sy),stroke:'#483626','stroke-width':1.5});
    rect(g,x,y,w,h,{fill:'url(#tray-felt)',stroke:'#554831','stroke-width':2});grid(g,b,'#989070');
  }
  const sprite={
    armor:['trade-shared-items/armor.png','盔甲',4,5],chest:['../../../../Assets/Art/FerryTavern/Trade/Keeper/wooden-chest.png','木箱',3,2],
    sword:['entry-trade-items/sword.png','长剑',2,6],stone:['../../../../Assets/Art/FerryTavern/Trade/Keeper/whetstone.png','磨刀石',2,1],
    buckles:['../../../../Assets/Art/FerryTavern/Trade/Keeper/buckle-pouch.png','带扣包',1,1],helmet:['entry-trade-items/helmet.png','铁盔',2,2],
    hammer:['entry-trade-items/hammer.png','修理锤',2,2]
  };
  function item(g,b,kind,col,row){
    const [href,name,cols,rows]=sprite[kind],w=cols*cell,h=rows*cell;
    const inset=kind==='armor'?4:3;
    const i=make(g,'image',{class:'item','data-kind':kind,href,x:b.x+col*cell+inset,y:b.y+row*cell+inset,width:w-inset*2,height:h-inset*2,preserveAspectRatio:'xMidYMid meet'});
    make(i,'title',{}).textContent=name+' · '+cols+' × '+rows;
  }
  scene.insertAdjacentHTML('afterbegin', `<defs>
  <pattern id="wood-cells" width="${2*cell}" height="${2*cell}" patternUnits="userSpaceOnUse" fill="#f1cfa0" fill-opacity=".06"><rect width="${cell}" height="${cell}"/><rect x="${cell}" y="${cell}" width="${cell}" height="${cell}"/></pattern>
  <pattern id="rim" width="44" height="14" patternUnits="userSpaceOnUse"><rect width="44" height="14" fill="#8c5c35"/><path d="M0 3l18 1 7-1h19m-34 8 10-1h6m8 1h10" stroke="#67412a" fill="none"/></pattern>
  <pattern id="tray-felt" width="6" height="6" patternUnits="userSpaceOnUse"><rect width="6" height="6" fill="#656047"/><path d="M0 1h2m2 3h2" stroke="#969070" opacity=".25"/></pattern>
</defs>`);
  const surfaces=make(scene,'g',{id:'surfaces'});
  const items=make(scene,'g',{id:'items'});
  const delivery=make(items,'g',{id:'delivery'});
  woodGrid(surfaces,table,'#c5a078','#693e27',.72);
  woodGrid(surfaces,cabinet,'#9e7756','#cfab81',.43);
  for(let idx=0;idx<4;idx++)item(delivery,table,'armor',idx*4,0);
  item(delivery,table,'sword',16,0);item(delivery,table,'stone',2,5);
  item(delivery,table,'buckles',6,5);item(delivery,table,'buckles',10,5);
  make(items,'ellipse',{cx:cabinet.x+2.5*cell,cy:cabinet.y+8*cell-5,rx:52,ry:4,fill:'#25180f',opacity:.64});
  item(items,cabinet,'chest',1,6);
  if(includeTray){
    const optionalTray=make(scene,'g',{id:'tray'});
    smallTray(optionalTray,tray);
    item(optionalTray,tray,'helmet',0,0);
    item(optionalTray,tray,'hammer',2,0);
  }
  return delivery;
}

// The door states share one counter, cabinet, and camera.
function drawEntryDoor(group,initiallyOpen){
  const ns='http://www.w3.org/2000/svg';
  const study='./';
  function layer(parent,file){
    const sprite=document.createElementNS(ns,'image');
    sprite.setAttribute('href',file);
    sprite.setAttribute('width','1920');
    sprite.setAttribute('height','1080');
    parent.append(sprite);return sprite;
  }
  group.style.imageRendering='pixelated';
  const openLeaf=layer(group,study+'architecture-open-768x432.png');
  const closedLeaf=layer(group,study+'architecture-768x432.png');
  function setOpen(open){
    const state=open?'open':'closed';
    if(group.dataset.door===state)return;
    group.dataset.door=state;
    openLeaf.setAttribute('visibility',open?'visible':'hidden');
    closedLeaf.setAttribute('visibility',open?'hidden':'visible');
  }
  setOpen(initiallyOpen);return setOpen;
}
