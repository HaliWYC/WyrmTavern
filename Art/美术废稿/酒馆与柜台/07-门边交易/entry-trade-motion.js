(() => {
  const el=id=>document.getElementById(id);
  const scene=el('scene'),guest=el('guest'),insideThreshold=el('inside-threshold');
  const setDoorOpen=drawEntryDoor(el('architecture'),false);
  const delivery=drawEntryTradeCounter(scene);
  const counter=856,street=2125,hall=-220;
  const startRamp=200,stopRamp=300;
  const exitSpeed=740;
  const routes={
    incoming:{from:street,to:counter,speed:675,lead:240,tail:160,end:'counter'},
    toHall:{from:counter,to:hall,speed:exitSpeed,lead:140,tail:100,end:'hall'},
    toStreet:{from:counter,to:street,speed:exitSpeed,lead:140,tail:250,end:'street'}
  };
  const statuses={
    outside:'工匠在右侧街门外。',incoming:'工匠从右门走向柜前。',
    counter:'工匠停在柜前，摆出八件货。',toHall:'工匠往左侧门框走去。',
    toStreet:'工匠原路走向街门。',hall:'工匠已去大厅。',street:'工匠已离店。'
  };
  let state='loading',frame=0;
  function setState(next){
    state=next;scene.dataset.state=next;
    const atCounter=next==='counter',finished=next==='hall'||next==='street';
    el('enter').hidden=next!=='outside';el('enter').disabled=next!=='outside';
    el('hall').hidden=!atCounter;el('street').hidden=!atCounter;
    el('compare').hidden=!finished;el('reset').hidden=next==='outside'||next==='loading';
    el('status').textContent=statuses[next];
  }
  // The short ramps ease the portrait into and out of its cruising speed.
  function travelTime(route){
    return Math.abs(route.to-route.from)/route.speed*1000+(startRamp+stopRamp)/2;
  }
  function position(route,elapsed){
    const distance=Math.abs(route.to-route.from),total=travelTime(route);
    const t=elapsed-route.lead,speed=route.speed/1000;
    if(t<=0)return route.from;
    if(t>=total)return route.to;
    let d;
    if(t<startRamp)d=speed*t*t/(2*startRamp);
    else if(t>total-stopRamp)d=distance-speed*(total-t)**2/(2*stopRamp);
    else d=speed*(t-startRamp/2);
    return route.from+Math.sign(route.to-route.from)*d;
  }
  function place(x){
    // In plate pixels, the walk crosses the sill at x=701. The outside
    // portion is visible through the arch. The inside portion can pass in
    // front of the open leaf and its left jamb.
    const plateX=x/2.5;
    const crossed=Math.max(0,Math.min(1,(720-plateX)/37));
    insideThreshold.setAttribute('width',668+69.5*crossed);
    const approach=Math.max(0,Math.min(1,(701-plateX)/65));
    const scale=.76+.24*approach*approach*(3-2*approach);
    // Follow the side wall's diagonal sill, then return to the service lane.
    const sillY=Math.min(177.6,152+.136*(plateX-555));
    const y=(sillY+(177.6-sillY)*approach)*2.5;
    guest.setAttribute('transform','translate('+x+' '+y+') scale('+scale+') translate('+(-counter)+' -444)');
    guest.setAttribute('visibility','visible');
  }
  function settle(next){
    frame=0;setDoorOpen(false);
    if(next==='counter')place(counter);else guest.setAttribute('visibility','hidden');
    delivery.setAttribute('visibility',next==='counter'?'visible':'hidden');
    setState(next);
  }
  function play(key){
    if(state!==(key==='incoming'?'outside':'counter'))return;
    const route=routes[key],travel=travelTime(route);
    const duration=route.lead+travel+route.tail;
    setState(key);
    if(matchMedia('(prefers-reduced-motion: reduce)').matches){settle(route.end);return;}
    function paint(ms){
      const x=position(route,ms);place(x);
      // Keep the door open until the full width of the portrait has cleared the threshold.
      const atDoor=key==='incoming'?x>1400:key==='toStreet'&&x>1380;
      setDoorOpen(atDoor && (key!=='toStreet'||ms<duration-160));
      const goods=key==='incoming'?ms>=route.lead+travel+90:ms<100;
      delivery.setAttribute('visibility',goods?'visible':'hidden');
    }
    paint(0);const start=performance.now();
    function tick(now){
      const ms=now-start;
      if(ms>=duration){settle(route.end);return;}
      paint(ms);frame=requestAnimationFrame(tick);
    }
    frame=requestAnimationFrame(tick);
  }
  el('enter').onclick=()=>play('incoming');
  el('hall').onclick=()=>play('toHall');
  el('street').onclick=()=>play('toStreet');
  el('reset').onclick=()=>{cancelAnimationFrame(frame);settle('outside');el('enter').focus({preventScroll:true});};
  el('compare').onclick=()=>{settle('counter');el('hall').focus({preventScroll:true});};
  delivery.setAttribute('visibility','hidden');
  Promise.all([...scene.querySelectorAll('image')].map(node=>{
    const im=new Image();im.src=node.getAttribute('href');return im.decode();
  })).then(()=>settle('outside')).catch(()=>{el('status').textContent='柜台美术未能读取，请从项目目录重新打开本页。';});
})();
