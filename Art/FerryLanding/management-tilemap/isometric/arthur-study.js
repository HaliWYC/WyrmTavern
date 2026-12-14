'use strict';
// A face stays with its actor. Every other part is selected independently.
const arthurStudy={
  walkFrames:16,
  // Full left/right cycle on the unscaled ground plane, including flight.
  walk:{stridePx:48,cycleMs:704,contactFrames:8},
  run:{stridePx:72,cycleMs:512,contactFrames:5},
  gait(running){return running?this.run:this.walk},
  // Match the planted foot's displacement about mid-stance on each change.
  // A release during flight lands the next foot. Never move the root here.
  switchPhase(phase,running){
    const from=this.gait(!running),to=this.gait(running);
    // frameAt() rounds to the nearest pose. At the wrap the next heel
    // is already visible, even if phase is a fraction below .5 or 1.
    const half=Math.floor(phase*2+1/this.walkFrames)/2;
    const offset=(phase-half-from.contactFrames/(2*this.walkFrames))*from.stridePx;
    const contact=to.contactFrames/this.walkFrames;
    return (half+Math.max(0,Math.min(contact,contact/2+offset/to.stridePx)))%1;
  },
  frameAt(phase){return 1+Math.round(phase*this.walkFrames)%this.walkFrames},
  // The shared idle timeline uses the 2D layout, with eight fewer walk columns.
  idleColumn(column){return column ? column+this.walkFrames-8 : 0},
  // The 2D animation starts with the right heel down. Blender leads with the left.
  originalWalkColumn(frame){return 1+(4+Math.floor((frame-1)*8/this.walkFrames))%8},
  column(frame,idle,running){return frame ? frame-(running?1:0) : this.idleColumn(idle)},
  bindShift(onChange){
    const keys=new Set();
    const isShift=e=>e.code==='ShiftLeft'||e.code==='ShiftRight';
    const release=()=>{
      if(keys.size){keys.clear();onChange(false)}
    };
    window.addEventListener('keydown',e=>{
      if(!isShift(e)||e.repeat||e.metaKey||e.ctrlKey||e.altKey)return;
      if(!keys.size)onChange(true);
      keys.add(e.code);
    });
    window.addEventListener('keyup',e=>{
      if(keys.delete(e.code)&&!keys.size)onChange(false);
    });
    window.addEventListener('blur',release);
    document.addEventListener('visibilitychange',()=>{if(document.hidden)release()});
  },
  faces:['FaceArthur','FaceHunter','FaceGuard'],
  slots:{
    vest:{title:'衣装',key:'V',labels:['素体','马甲','猎装','甲衣'],sheets:['BodyBase','BodyArthur','BodyHunter','BodyGuard']},
    hair:{title:'发型',key:'H',labels:['无发','栗发','束发','银发'],sheets:[null,'HairArthur','HairHunter','HairGuard']},
    beard:{title:'胡须',key:'J',labels:['无须','短须','银须'],sheets:[null,'BeardHunter','BeardGuard']}
  },
  original(person){
    return {person,vest:person+1,hair:person+1,beard:person};
  },
  // All layers share the frame, row and anchor. Only the near side of
  // the hunter's pack can overlap the hair and must be painted last.
  layers(art,{person,vest,hair,beard},running){
    const slots=this.slots;
    return [slots.vest.sheets[vest],this.faces[person],slots.beard.sheets[beard],
      slots.hair.sheets[hair],vest===2&&'OverlayHunter'].filter(Boolean)
      .map(name=>art[running?name+'Run':name]);
  },
  // Both the walkable room and frame viewer edit the currently selected look.
  bindWardrobe(current,restore,onChange){
    const byId=id=>document.getElementById(id);
    const buttons={};
    const refresh=()=>{
      for(const [id,slot] of Object.entries(this.slots)){
        const button=byId(id),value=slot.labels[current()[id]];
        button.querySelector('span').textContent=value;
        button.title='切换'+slot.title+'（'+slot.key+'） · '+value;
        button.setAttribute('aria-label',button.title);
      }
    };
    for(const [id,slot] of Object.entries(this.slots)){
      const button=byId(id);
      button.hidden=button.disabled=false;
      button.removeAttribute('aria-pressed');
      const label=document.createElement('small'),value=document.createElement('span'),key=document.createElement('kbd');
      label.textContent=slot.title;
      key.textContent=slot.key;
      button.replaceChildren(label,value,key);
      buttons['Key'+slot.key]=button;
      button.onclick=()=>{
        const look=current();
        look[id]=(look[id]+1)%slot.labels.length;
        refresh();onChange();
      };
    }
    buttons.KeyK=byId('restore');
    buttons.KeyK.hidden=false;
    buttons.KeyK.onclick=()=>{restore();refresh();onChange()};
    document.addEventListener('keydown',e=>{
      if(!e.metaKey&&!e.ctrlKey&&!e.altKey&&!e.repeat)buttons[e.code]?.click();
    });
    refresh();
    return refresh;
  },
  async load(target,withParty=false){
    const parts=withParty?[...this.faces,...Object.values(this.slots).flatMap(slot=>slot.sheets.filter(Boolean)),'OverlayHunter']:
      ['BodyBase','BodyArthur','FaceArthur','HairArthur'];
    const names=parts.flatMap(key=>[key,key+'Run']);
    await Promise.all(names.map(async key=>{
      const img=new Image();
      img.src='../../../../Assets/Art/FerryTavern/IsometricStudy/'+key+'.png';
      try{await img.decode()}catch{throw Error('无法读取三渲二图集 '+key)}
      const columns=key.endsWith('Run')?this.walkFrames:1+this.walkFrames+2+5;
      if(img.naturalWidth!==112*columns||img.naturalHeight!==144*8)
        throw Error('三渲二图集规格有误 '+key);
      target[key]=img;
    }));
  }
};
