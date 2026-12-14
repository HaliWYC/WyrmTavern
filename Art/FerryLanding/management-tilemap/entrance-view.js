(() => {
  const $ = id => document.getElementById(id);
  const map = $('map'), room = $('room'), stage = $('stage'), trade = $('trade');
  const bar = $('bar-layer'), seats = $('seat-layer');
  const ns = 'http://www.w3.org/2000/svg';
  const tiles = '../../../Assets/Art/FerryTavern/Tiles/';
  const planPath = '../../../Assets/GameData/Map/FerryTavern/entrance-view-layout.json';
  const tradeAssets = '../../../Assets/Art/FerryTavern/Trade/Keeper/';
  const tradePlanPath = '../../../Assets/GameData/Trade/FerryTavern/scene.json';
  const art = new Map(), groups = new Map();
  const fixtures = ['cask','hutch','bottle','jug'];
  let plan, furnitureGroup, counterHit, ready = false, tradeReady = false, drag;
  let tradeVisibility = () => {};
  const hallDoors = {
    kitchen: {input:$('kitchen-open'), label:'厨房门',
      off:'hall-kitchen-closed', on:'hall-kitchen-passage', states:['已关','已开']},
    warehouse: {input:$('warehouse-open'), label:'仓库门',
      off:'entry-storeroom-wide', on:'hall-warehouse-open', states:['已关','已开']},
    backdoor: {input:$('unlocked'), label:'后门',
      off:'hall-backdoor-locked', on:'hall-backdoor-unlocked', states:['已上锁','已解锁']}
  };

  const frames = {
    counter: {
      src:'trade-view/keeper-trade.png',
      alt:'工匠站在柜前，身后是街门。老板左手边的员工门通向大厅，右手边的柜台贴墙。', width:1536, height:864
    },
    previous: {
      src:'../../美术废稿/酒馆与柜台/08-右侧入口/management.png', alt:'早期大厅布局，柜台在右下方。', width:1152, height:768
    }
  };
  const presets = [
    ['hall-round-table',540,399], ['hall-round-table',747,356],
    ['hall-long-table',915,436], ['hall-square-table',612,558],
    ['hall-round-table',820,646]
  ];

  function svg(parent, tag, attrs) {
    const node = document.createElementNS(ns, tag);
    for (const [key,value] of Object.entries(attrs)) node.setAttribute(key,value);
    parent.appendChild(node);
    return node;
  }

  function show(view) {
    const hall = view === 'inward';
    const atCounter = view === 'counter';
    const frame = frames[view] || {
      src:'entrance-view.png', alt:$('map-desc').textContent, width:plan?.width || 1152, height:plan?.height || 1152
    };
    if (room.getAttribute('src') !== frame.src) room.src = frame.src;
    room.width = frame.width; room.height = frame.height; room.alt = frame.alt;
    stage.style.setProperty('--aspect', frame.width / frame.height);
    room.hidden = (hall && ready) || (atCounter && tradeReady);
    map.toggleAttribute('hidden', !hall || !ready);
    trade.toggleAttribute('hidden', !atCounter || !tradeReady);
    $('controls').hidden = !hall || !ready;
    $('trade-controls').hidden = !atCounter || !tradeReady;
    $('trade-error').hidden = !atCounter || !trade.dataset.error;
    $('error').hidden = !hall || !map.dataset.error;
    for (const tab of ['inward','counter','previous']) $(tab).setAttribute('aria-pressed',String(tab === view));
    if (tradeReady) tradeVisibility(atCounter);
  }
  const activeView = () => Object.hasOwn(frames,location.hash.slice(1)) ? location.hash.slice(1) : 'inward';
  function select(view) {
    if (location.hash !== '#' + view) location.hash = view;
    show(view);
  }
  function returnToHall() {
    select('inward');
    $('inward').focus();
  }
  for (const tab of ['inward','counter','previous']) $(tab).onclick = () => select(tab);
  window.addEventListener('hashchange', () => show(activeView()));
  window.addEventListener('keydown',event => {
    if (event.key === 'Escape' && activeView() === 'counter') {
      returnToHall();
    }
  });

  function adjustSprite(node,model) {
    const image = art.get(model.tile);
    // Unity bottom-centres each full sprite on this layout coordinate.
    const width=model.width || image.naturalWidth, height=model.height || image.naturalHeight;
    node.setAttribute('x',Math.floor(model.x - width / 2 + .5));
    node.setAttribute('y',model.y - height);
    node.setAttribute('width',width);
    node.setAttribute('height',height);
    node.setAttribute('preserveAspectRatio','none');
  }
  function sprite(group,model) {
    const image = art.get(model.tile);
    const node = svg(group,'image',{href:image.getAttribute('src'),width:image.naturalWidth,height:image.naturalHeight});
    adjustSprite(node,model);
    return node;
  }

  function drawFurniture() {
    drag = null;
    furnitureGroup.replaceChildren();
    $('hint').hidden = !seats.checked;
    if (!seats.checked) return;
    const objects = [];
    function add(tile,x,y,label) { objects.push({tile,x,y,label}); }
    for (const [tile,x,centerY] of presets) {
      const w = art.get(tile).naturalWidth, h = art.get(tile).naturalHeight;
      const kind = tile === 'hall-round-table' ? '圆桌' : tile === 'hall-square-table' ? '方桌' : '长桌';
      add(tile,x,centerY + h/2,kind);
      for (const offset of (tile === 'hall-long-table' ? [-25,27] : [0])) {
        add('hall-chair-east',x - w/2 - 10,centerY + offset + 21,'向右的椅子');
        add('hall-chair-west',x + w/2 + 10,centerY + offset + 21,'向左的椅子');
      }
    }
    objects.sort((a,b) => a.y-b.y);
    for (const model of objects) {
      const node = sprite(furnitureGroup,model);
      node.setAttribute('class','prop'); node.setAttribute('tabindex','0');
      node.setAttribute('aria-label',model.label); node.dataset.footY = model.y;
      const title = svg(node,'title',{}); title.textContent = model.label;
      function move(x,y) {
        const image = art.get(model.tile);
        model.y = Math.round(Math.max(280+image.naturalHeight,Math.min(plan.height-84,y)));
        // Keep a two-cell turning space at the counter end; farther into the hall, only the entry aisle is reserved.
        const counter = plan.counterHitRect;
        const overlapsTurn = model.y > counter.y - 2*plan.cellHeight &&
          model.y - image.naturalHeight < counter.y + counter.height + 2*plan.cellHeight;
        const leftLimit = overlapsTurn ? counter.x + counter.width + 2*plan.cellWidth : 328;
        model.x = Math.round(Math.max(leftLimit+image.naturalWidth/2,Math.min(1072-image.naturalWidth/2,x)));
        adjustSprite(node,model); node.dataset.footY = model.y;
        const before = [...furnitureGroup.children].find(n => n !== node && +n.dataset.footY > model.y);
        if (node.nextElementSibling !== (before || null)) furnitureGroup.insertBefore(node,before || null);
      }
      node.onpointerdown = event => {
        if (!event.isPrimary || event.button !== 0) return;
        const point = nativePoint(event);
        drag = {id:event.pointerId,dx:model.x-point.x,dy:model.y-point.y,move};
        map.setPointerCapture(event.pointerId);
        event.preventDefault();
      };
      node.onkeydown = event => {
        const step = event.shiftKey ? 16 : 4;
        const delta = {ArrowLeft:[-step,0],ArrowRight:[step,0],ArrowUp:[0,-step],ArrowDown:[0,step]}[event.key];
        if (!delta) return;
        event.preventDefault(); move(model.x+delta[0],model.y+delta[1]); node.focus();
      };
    }
  }
  function nativePoint(event) {
    return new DOMPoint(event.clientX,event.clientY).matrixTransform(map.getScreenCTM().inverse());
  }
  map.onpointermove = event => {
    if (!drag || drag.id !== event.pointerId) return;
    const point = nativePoint(event); drag.move(point.x+drag.dx,point.y+drag.dy);
  };
  map.onlostpointercapture = () => { drag = null; };

  function toggleBar() {
    for (const [layer,group] of groups) {
      if (layer.role === 'counter' || layer.parentRole === 'counter') group.setAttribute('display',bar.checked?'inline':'none');
    }
    counterHit.setAttribute('display',bar.checked?'inline':'none');
  }
  function toggleFixtures() {
    for (const [layer,group] of groups) {
      if (!fixtures.includes(layer.role)) continue;
      const input = $(layer.role+'-visible');
      input.disabled = Boolean(layer.parentRole && !$(layer.parentRole+'-visible').checked);
      group.setAttribute('display',input.checked && !input.disabled?'inline':'none');
    }
  }
  function bindHallDoor(role,node,item) {
    const {input,label,states,off,on} = hallDoors[role];
    const title = svg(node,'title',{});
    node.setAttribute('role','button');
    node.setAttribute('tabindex','0');
    node.setAttribute('class','door-toggle hit-focus');
    function update() {
      const tile = input.checked ? on : off, image = art.get(tile);
      const state = states[Number(input.checked)];
      node.setAttribute('href',image.getAttribute('src'));
      node.setAttribute('width',image.naturalWidth);
      node.setAttribute('height',image.naturalHeight);
      adjustSprite(node,{tile,x:item.x,y:item.y});
      node.setAttribute('aria-label',label+'，'+state);
      node.setAttribute('aria-pressed',String(input.checked));
      title.textContent = label+'，'+state+'。点击切换。';
      $(role+'-state').textContent = state;
      hallDoors[role].sign?.toggleAttribute('hidden',input.checked);
    }
    const toggle = () => { input.checked = !input.checked; update(); };
    node.onclick = toggle;
    node.onkeydown = event => {
      if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); toggle(); }
    };
    input.checked = item.tile === on;
    input.onchange = update;
    update();
  }

  async function loadPlan(url,fallback) {
    if (location.protocol !== 'file:') {
      try {
        const response = await fetch(url);
        if (response.ok) return await response.json();
      } catch { /* The bundled plan is also usable offline. */ }
    }
    return fallback;
  }

  function activate(node,handler) {
    node.setAttribute('role','button');
    node.setAttribute('tabindex','0');
    node.onclick = handler;
    node.onkeydown = event => {
      if (event.key !== 'Enter' && event.key !== ' ') return;
      event.preventDefault();
      handler();
    };
  }

  async function initializeTrade() {
    const model = await loadPlan(tradePlanPath,globalThis.keeperTradeScene);
    const sources = new Set([...model.layers, model.door, ...model.items].map(asset => asset.src));
    await Promise.all([...sources].map(async src => {
      const image = new Image();
      image.src = tradeAssets+src;
      await image.decode();
    }));
    trade.setAttribute('viewBox','0 0 '+model.width+' '+model.height);
    const guest = $('trade-guest'), doorOpen = $('trade-door-open'), replay = $('trade-replay');
    const counter = model.layers.find(layer => layer.id === 'counter');
    const portrait = model.layers.find(layer => layer.id === 'guest');
    const arrival = model.arrival;
    let guestLayer, streetHit, refreshDoor, arriving = false, hasVisited = false, animationFrame = 0;
    for (const layer of model.layers) {
      const isGuest = layer.id === 'guest';
      const image = svg(trade,'image',{href:tradeAssets+layer.src,x:layer.x,y:layer.y,
        width:layer.w,height:layer.h,preserveAspectRatio:'none','data-layer':layer.id,
        'pointer-events':isGuest ? 'visiblePainted' : 'none'});
      if (isGuest) guestLayer = image;
      if (layer.id === 'hatch' && layer.hit) {
        const {x,y,w,h} = layer.hit;
        const label = '通过员工门返回管理视角';
        const outline = layer.hotspotPolygon;
        const attrs = {id:'staff-gate-hit',fill:'transparent','aria-label':label};
        const hit = outline?.length >= 3
          ? svg(trade,'polygon',{...attrs,points:outline.map(p => p.x+','+p.y).join(' ')})
          : svg(trade,'rect',{...attrs,x,y,width:w,height:h});
        svg(hit,'title',{}).textContent = label;
        activate(hit,returnToHall);
      }
      if (layer.id === 'hall') {
        const {src,x,y,w,h} = model.door;
        const entrance = svg(trade,'image',{href:tradeAssets+src,x,y,width:w,height:h,preserveAspectRatio:'none','pointer-events':'none'});
        const hitHeight = Math.max(0,Math.min(h,counter.y-y));
        const hit = svg(trade,'rect',{id:'trade-door-hit',x,y,width:w,height:hitHeight,fill:'transparent'});
        streetHit = hit;
        const title = svg(hit,'title',{});
        function updateDoor() {
          entrance.toggleAttribute('hidden',!doorOpen.checked);
          const action = doorOpen.checked ? '关门' : '开门';
          title.textContent = action;
          hit.setAttribute('aria-label',action);
          hit.setAttribute('aria-pressed',String(doorOpen.checked));
        }
        activate(hit,() => {
          if (arriving) return;
          doorOpen.checked = !doorOpen.checked;
          updateDoor();
        });
        refreshDoor = updateDoor;
        doorOpen.onchange = updateDoor;
        updateDoor();
      }
    }
    const stock = model.items.map(item => {
      const node = svg(trade,'g',{'data-item':item.id});
      const w = model.cell*item.cols, h = model.cell*item.rows;
      if (item.guestItem) svg(node,'rect',{x:0,y:0,width:w,height:h,fill:'transparent'});
      svg(node,'image',{href:tradeAssets+item.src,x:1.5,y:1.5,width:w-3,height:h-3,preserveAspectRatio:'xMidYMid meet'});
      const title = svg(node,'title',{});
      let zoneName = item.inGuestStock ? 'guestStock' : item.inCabinet ? 'cabinet' : 'table';
      function redraw() {
        const zone = model[zoneName];
        const prefix = zoneName === 'guestStock' ? 'guest' : zoneName;
        const col = item[prefix+'Col'];
        const row = item[prefix+'Row'];
        node.setAttribute('transform','translate('+(zone.x+col*model.cell)+' '+(zone.y+row*model.cell)+')');
        node.dataset.zone = zoneName;
        node.toggleAttribute('hidden',item.guestItem && (!guest.checked || arriving));
        title.textContent = item.guestItem && model.guestStock
          ? item.label+(zoneName === 'guestStock'?'，放上交易台面':'，退回客人待交易区') : item.label;
        node.setAttribute('aria-label',title.textContent);
      }
      if (item.guestItem && model.guestStock)
        activate(node,() => { zoneName = zoneName === 'guestStock' ? 'table' : 'guestStock'; redraw(); });
      return redraw;
    });
    function updateGuest() {
      guestLayer.toggleAttribute('hidden',!guest.checked);
      for (const redraw of stock) redraw();
    }
    function setDoor(open) {
      doorOpen.checked = open;
      refreshDoor();
    }
    function placeGuest(footX,footY,height) {
      const width = height * portrait.w / portrait.h;
      guestLayer.setAttribute('x',footX-width/2);
      guestLayer.setAttribute('y',footY-height);
      guestLayer.setAttribute('width',width);
      guestLayer.setAttribute('height',height);
    }
    function finishArrival() {
      if (!arriving) return;
      cancelAnimationFrame(animationFrame);
      arriving = false;
      trade.dataset.arrival = 'ready';
      doorOpen.disabled = false;
      streetHit.removeAttribute('aria-disabled');
      setDoor(false);
      placeGuest(arrival.endFootX,arrival.endFootY,arrival.endHeight);
      updateGuest();
    }
    function playArrival() {
      if (!arrival) return;
      cancelAnimationFrame(animationFrame);
      guest.checked = true;
      arriving = true;
      doorOpen.disabled = true;
      streetHit.setAttribute('aria-disabled','true');
      setDoor(true);
      updateGuest();
      const start = performance.now();
      function frame(now) {
        const elapsed = (now-start)/1000;
        const t = Math.min(1,Math.max(0,(elapsed-arrival.hold)/arrival.duration));
        const u = t*t*(3-2*t);
        const mix = (a,b) => a+(b-a)*u;
        const stepLift = 1.1 * Math.sin(Math.PI*t) * Math.sin(4*Math.PI*t)**2;
        placeGuest(mix(arrival.startFootX,arrival.endFootX),mix(arrival.startFootY,arrival.endFootY),
          mix(arrival.startHeight,arrival.endHeight)+stepLift);
        trade.dataset.arrival = t>0 ? 'walking' : 'threshold';
        if (t >= .45 && doorOpen.checked) setDoor(false);
        if (t < 1) animationFrame = requestAnimationFrame(frame);
        else finishArrival();
      }
      frame(start);
    }
    replay.hidden = !arrival;
    replay.onclick = playArrival;
    tradeVisibility = visible => {
      if (!visible) { finishArrival(); return; }
      if (hasVisited) return;
      hasVisited = true;
      if (guest.checked) playArrival();
    };
    guest.onchange = () => {
      if (!guest.checked) finishArrival();
      updateGuest();
    };
    updateGuest();
    tradeReady = true;
    show(activeView());
  }

  async function initialize() {
    show(activeView());
    // Furniture presets use native sprite pixels. Convert the shared layout once at the boundary.
    plan = structuredClone(await loadPlan(planPath,globalThis.entranceViewLayout));
    const ratio=plan.artworkScale || 1;
    for(const box of [plan,plan.counterHitRect,...plan.layers.flatMap(l=>l.tiles)]) {
      for(const key of ['x','y','width','height','cellWidth','cellHeight'])
        if(key in box)box[key]/=ratio;
    }
    const names = new Set(plan.layers.flatMap(layer => layer.tiles.map(item => item.tile)));
    for (const [tile] of presets) names.add(tile);
    for (const {on,off} of Object.values(hallDoors)) { names.add(on); names.add(off); }
    names.add('hall-chair-east'); names.add('hall-chair-west');
    await Promise.all([...names].map(async name => {
      const image = new Image(); image.src = tiles + name + '.png'; await image.decode();
      art.set(name,image);
    }));
    map.setAttribute('viewBox','0 0 '+plan.width+' '+plan.height);
    map.style.backgroundColor = plan.background;
    const sortingRank = new Map(globalThis.mapSortingLayers.map((name,index) => [name,index]));
    for (const layer of plan.layers) {
      if (!sortingRank.has(layer.sortingLayer)) throw new Error('Unknown Sorting Layer for ' + layer.name);
    }
    const orderedLayers = [...plan.layers].sort((a,b) =>
      sortingRank.get(a.sortingLayer) - sortingRank.get(b.sortingLayer) || a.order - b.order);
    for (const layer of orderedLayers) {
      const group = svg(map,'g',{'data-layer':layer.name});
      if (layer.role) group.dataset.role = layer.role;
      groups.set(layer,group);
      if (layer.onDoorLeaf) {
        const parentDoor = hallDoors[layer.parentRole];
        parentDoor.sign = group;
        group.setAttribute('pointer-events','none');
        group.toggleAttribute('hidden',parentDoor.input.checked);
      }
      for (const item of layer.tiles) {
        const node = sprite(group,item);
        const variant = hallDoors[layer.role];
        if (variant && (item.tile === variant.off || item.tile === variant.on)) bindHallDoor(layer.role,node,item);
      }
      if (layer.role === 'furniture') furnitureGroup = svg(group,'g',{'data-preview':'furniture'});
    }
    const rect = plan.counterHitRect;
    counterHit = svg(map,'rect',{id:'counter-hit',class:'hit-focus',...rect,role:'button',tabindex:0,'aria-label':'到柜后交易'});
    counterHit.onclick = () => select('counter');
    counterHit.onkeydown = event => {
      if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); select('counter'); }
    };
    bar.onchange = toggleBar; seats.onchange = drawFurniture;
    for (const role of fixtures) {
      const input = $(role+'-visible');
      input.checked = true; input.onchange = toggleFixtures;
    }
    bar.checked = true; seats.checked = false;
    toggleBar(); toggleFixtures(); drawFurniture();
    ready = true; show(activeView());
  }
  initialize().catch(error => {
    map.dataset.error = 'true'; show(activeView()); console.error('大厅图块载入失败',error);
  });
  initializeTrade().catch(error => {
    trade.dataset.error = 'true'; show(activeView()); console.error('交易素材载入失败',error);
  });
})();
