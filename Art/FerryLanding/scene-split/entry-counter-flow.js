(() => {
  function mountFlow() {
    const root = document.getElementById('flow-study');
    if (!root || root.dataset.mounted) return;
    root.dataset.mounted = 'true';
    const sheet = document.createElement('style');
    sheet.textContent = `
      #flow-study .flow-map {display:block;width:100%;height:auto;aspect-ratio:800 / 320;border-radius:10px;background:#eee7d6}
      #flow-study .flow-status {display:flex;align-items:center;gap:.55rem;margin:.85rem 0;color:#40372c;font-size:.95rem}
      #flow-study .flow-status::before {content:'';flex:none;width:.64rem;height:.64rem;border-radius:50%;background:#166553;box-shadow:0 0 0 2px #b9d4c0}
      #flow-study .flow-actions {display:flex;flex-wrap:wrap;gap:.45rem;align-items:center}
      #flow-study .flow-actions button {appearance:none;cursor:pointer;font:inherit;line-height:1.35;min-height:2.55rem;padding:.4rem .85rem;border:1px solid #9b8a70;border-radius:6px;background:#f9f4e7;color:#352d23}
      #flow-study .flow-actions button:first-child {background:#285b50;color:white;border-color:#285b50}
      #flow-study .flow-actions button:last-child {color:#625748;border-color:transparent;background:transparent}
      #flow-study .flow-actions button:focus-visible {outline:3px solid #bf6530;outline-offset:2px}
      #flow-study .flow-actions button:disabled {opacity:.5;cursor:default}
      #flow-study .flow-actions button[hidden] {display:none}
    `;
    root.append(sheet);
    const canvas = document.createElement('canvas');
    canvas.className = 'flow-map';
    canvas.setAttribute('role','img');
    canvas.setAttribute('aria-label','柜后朝向的平面示意。街门在右，四张客桌在左。客人可经中间的通道直达客席，也可在靠门的柜台前停下。');
    const statusLine = document.createElement('p');
    statusLine.className = 'flow-status';
    statusLine.setAttribute('role','status');
    const controls = document.createElement('div');
    controls.className = 'flow-actions';
    const buttons = ['','','重置'].map(label => {
      const b = document.createElement('button');
      b.type = 'button';
      b.textContent = label;
      controls.append(b);
      return b;
    });
    root.append(canvas,statusLine,controls);
    const ctx = canvas.getContext('2d');
    const points = {outside:[766,153], counter:[555,194], seat:[248,205]};
    const junction = [555,153], aisle = [248,153];
    const routes = {
      enter:{to:'counter', via:[junction], label:'从右侧进店', moving:'客人从街门进来，在柜前停下。'},
      sit:{to:'seat', via:[junction,aisle], label:'去大厅落座', moving:'客人从柜前向左走，去大厅落座。'},
      browse:{to:'counter', via:[aisle,junction], label:'回柜台验货', moving:'同一位客人从左侧客席回到柜前。'},
      leave:{to:'outside', via:[junction], label:'向右离店', moving:'客人向右穿过街门。'},
      pass:{to:'seat', via:[aisle], label:'直接去客席', moving:'客人穿过通道，直接走向客席。'},
      goHome:{to:'outside', via:[aisle], label:'从客席离店', moving:'客人从大厅沿通道离店。'}
    };
    const choices = {outside:['enter','pass'],counter:['sit','leave'],seat:['browse','goHome']};
    const messages = {outside:'客人在右侧街门外。',counter:'客人在柜前，可以留下喝一杯，也可以离店。',seat:'客人已在左侧靠过道的桌边落座。'};
    let location = 'outside', guest = points.outside, frame = 0, moving = false;

    function rectangle(x,y,w,h,color) {
      ctx.fillStyle=color; ctx.fillRect(x,y,w,h);
    }
    function path(vertices,color,width=1,dash=[]) {
      ctx.beginPath();ctx.setLineDash(dash);ctx.strokeStyle=color;ctx.lineWidth=width;
      vertices.forEach(([x,y],i)=>i ? ctx.lineTo(x,y) : ctx.moveTo(x,y));
      ctx.stroke();ctx.setLineDash([]);
    }
    function label(value,x,y,size=17,color='#534534',align='center') {
      ctx.font=`600 ${size}px system-ui, sans-serif`;ctx.textAlign=align;
      ctx.textBaseline='middle';ctx.fillStyle=color;ctx.fillText(value,x,y);
    }
    function marker(x,y,coat,hair,front) {
      ctx.beginPath();ctx.ellipse(x,y+4,13,10,0,0,Math.PI*2);
      ctx.fillStyle=coat;ctx.fill();ctx.strokeStyle='#433b30';ctx.lineWidth=1.5;ctx.stroke();
      ctx.beginPath();ctx.arc(x,y,7.4,0,Math.PI*2);ctx.fillStyle=hair;ctx.fill();
      path([[x-3,y+5*front],[x+3,y+5*front]],'#e7c496',2);
    }
    function table(cx,cy) {
      for (const edge of [-1,1]) {
        rectangle(cx-30,cy+edge*27-3,60,7,'#796243');
        rectangle(cx-27,cy+edge*27-3,54,3,'#b99b6a');
      }
      rectangle(cx-44,cy-18,88,38,'#73583a');
      rectangle(cx-42,cy-17,84,32,'#bb9564');
      for (let row=0;row<3;row++) path([[cx-41,cy-14+row*10],[cx+40,cy-14+row*10]],'#9d7d56');
    }
    function draw() {
      const w=canvas.clientWidth;
      if (!w) return;
      const ratio=Math.min(3,window.devicePixelRatio || 1);
      const width=Math.round(w*ratio), height=Math.round(width*.4);
      if (canvas.width!==width || canvas.height!==height) {
        canvas.width=width;canvas.height=height;
      }
      ctx.setTransform(width/800,0,0,height/320,0,0);
      rectangle(0,0,800,320,'#ece3cf');
      rectangle(24,21,687,278,'#efe4cc');
      ctx.save();ctx.beginPath();ctx.rect(24,21,687,278);ctx.clip();
      for (let y=25;y<309;y+=23) {
        path([[24,y],[711,y]],'#dbcfb7',.8);
        for (let x=(y%2?42:73);x<711;x+=70) path([[x,y],[x,y+23]],'#dbcfb7',.8);
      }
      ctx.restore();
      rectangle(714,20,86,280,'#e0d3b8');
      path([[713,135],[713,20],[24,20],[24,299],[713,299],[713,176]],'#79664f',7);
      path([[713,137],[741,123]],'#805f40',4);
      path([[713,173],[737,173]],'#b39877',2);
      for(const y of [142,149,156,163]) path([[707,y],[717,y]],'#9b805b',1.2);
      for(const cx of [112,248]) for(const cy of [82,233]) table(cx,cy);
      label('客席',55,153,18,'#65543d','left');
      path([[703,153],[283,153]],'#927a54',2,[7,6]);
      path([[292,148],[283,153],[292,158]],'#927a54',2);
      label('直通客席',413,132,17,'#756044');
      label('街门',754,111,18);
      rectangle(400,213,310,39,'#755236');
      rectangle(398,210,312,33,'#c29a69');
      rectangle(401,212,307,2,'#ddbf8f');
      path([[400,236],[708,236]],'#aa8457',1.5);
      label('长吧台',539,226,17,'#4f3625');
      marker(555,270,'#995c44','#665042',-1);
      label('老板',586,273,15,'#634832','left');
      ctx.save();
      ctx.beginPath();ctx.arc(guest[0],guest[1]+2,16,0,2*Math.PI);
      ctx.fillStyle='#e2ead1';ctx.fill();ctx.strokeStyle='#3c7461';ctx.lineWidth=1.8;ctx.stroke();
      marker(guest[0],guest[1],'#34715d','#523f30',1);ctx.restore();
    }
    function refresh(message) {
      root.dataset.guestLocation=moving?'moving':location;
      statusLine.textContent=message || messages[location];
      choices[location].forEach((key,i)=>{
        buttons[i].textContent=routes[key].label;
        buttons[i].disabled=moving;
        buttons[i].onclick=()=>travel(key);
      });
    }
    function travel(key) {
      if (moving || !choices[location].includes(key)) return;
      const route=routes[key];
      const vertices=[points[location],...route.via,points[route.to]];
      const lengths=vertices.slice(1).map(([x,y],i)=>Math.hypot(x-vertices[i][0],y-vertices[i][1]));
      const total=lengths.reduce((sum,n)=>sum+n,0);
      moving=true;refresh(route.moving);
      function finish() {
        frame=0;location=route.to;guest=points[location];moving=false;
        refresh(location==='outside'?'客人已从右侧街门离开。':messages[location]);
        draw();
      }
      if(window.matchMedia('(prefers-reduced-motion: reduce)').matches) {finish();return;}
      const start=performance.now(), duration=Math.min(1100,350+total);
      function animate(now) {
        const progress=Math.min(1,(now-start)/duration);
        if(progress>=1) {finish();return;}
        let dist=progress*progress*(3-2*progress)*total,index=0;
        while(index<lengths.length-1 && dist>lengths[index]) dist-=lengths[index++];
        const t=dist/lengths[index];
        guest=vertices[index].map((v,i)=>v+t*(vertices[index+1][i]-v));
        draw();frame=requestAnimationFrame(animate);
      }
      frame=requestAnimationFrame(animate);
    }
    buttons[2].onclick=()=>{
      cancelAnimationFrame(frame);moving=false;location='outside';guest=points.outside;
      refresh();draw();
    };
    if(window.ResizeObserver) new ResizeObserver(draw).observe(canvas);
    else window.addEventListener('resize',draw);
    refresh();draw();
  }
  if(document.readyState==='loading') document.addEventListener('DOMContentLoaded',mountFlow,{once:true});
  else mountFlow();
})();
