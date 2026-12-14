/*
 * 依赖 Node.js、playwright-core 和 Chrome。默认将 PNG 写到本脚本所在目录。
 * node Design/Maps/诸国王都/导出八国全图.cjs [输出路径.png]
 * node Design/Maps/诸国王都/导出八国全图.cjs --logres-towns [输出路径.png]
 * node Design/Maps/诸国王都/导出八国全图.cjs --realm-towns [输出路径.png]
 */
const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require('playwright-core');

const directory = __dirname;
const readJson = file => JSON.parse(fs.readFileSync(path.join(directory, file), 'utf8'));
const realms = readJson('../人类九国地理底稿.json').kingdoms;
const towns = process.argv[2] === '--logres-towns';
const provinces = process.argv[2] === '--realm-towns';
// 题名可更改，始终以城点登记的底稿路径和稳定 ID 查图。
const folder = provinces ? '八国诸城/' : towns ? '洛格瑞恩诸城/' : '诸国王都/';
const plans = realms.flatMap(realm => realm.cities
  .filter(city => city.detailSketch?.startsWith(folder))
  .map(city => {
    const plan = readJson('../' + city.detailSketch);
    if (plan.cityId !== city.id || plan.realm !== realm.name) throw Error(city.id + ' 城图与底稿不匹配');
    return {...plan, atlasLabel:city.name, nameEn:city.nameEn};
  }));
const defaultFile = provinces ? '../八国诸城/八国城镇全图.png' : towns ? '../洛格瑞恩诸城/洛格瑞恩三城全图.png' : '八国王都全图.png';
const output = path.resolve(process.argv[towns || provinces ? 3 : 2] || path.join(directory, defaultFile));

// 每幅标出全部街区，再指出四个能辨认此城的具体建筑。
const landmarks = {
  '波赫洛亚': ['高阶王厅', '冬路集议庭', '联户冬仓', '尼里克道门'],
  '阿拉塔': ['扇脊王厅', '断脉岩庭', '公秤院', '谷口面粮栈'],
  '玛舒拉': ['峡口王厅', '阴廊石龛', '侧沟短桥', '日照渡头'],
  '斯刻里亚': ['港约厅', '外港石码头', '内埠短栈', '通译院'],
  '克瑞提亚': ['岛王会厅', '主岛渡埠', '对岸渡埠', '搜救艇具所'],
  '霍沙兰': ['王廷议水厅', '崖脚泉眼', '分水庭量槽', '渠尾园池'],
  '阿瓦利恩': ['巡堤王厅', '上湖果埠', '下河长埠', '堤脊议水庭'],
  '阿卡缇亚': ['守林王厅', '雾谷木桥', '倒木分材院', '林界公议廊']
};

const pageMarkup = `<html lang="zh-CN"><meta charset="utf-8"><style>
*{box-sizing:border-box}
body{margin:0;color:#39382d;background:#f5f1e5;font:16px "PingFang SC","Microsoft YaHei",sans-serif}
#plate{width:1800px;padding:32px 37px 29px;background:#f5f1e5}
header{display:flex;justify-content:space-between;align-items:end;border-bottom:2px solid #8d8d77;margin-bottom:22px;padding:0 0 15px}
h1,h2,p{margin:0}
header small{font:500 15px "PingFang SC","Microsoft YaHei",sans-serif;color:#57634f;letter-spacing:.18em}
h1{font:500 42px "Songti SC",serif;letter-spacing:.11em;margin-top:4px}
header span{font-size:16px;color:#545b4d}
#maps{display:grid;grid-template-columns:1fr 1fr;gap:28px 27px}
article h2{font:600 23px "Songti SC",serif;letter-spacing:.035em}
article .title{display:flex;align-items:baseline;justify-content:space-between;margin:0 0 8px}
article .model{font-size:13px;color:#5a604e}
svg{display:block;width:100%;height:auto}
article footer{display:flex;align-items:center;justify-content:space-between;padding:8px 1px 0;color:#4d5447;font-size:12.5px}
article .measure{display:inline-flex;align-items:center;gap:6px;white-space:nowrap}
.measure i{display:inline-block;height:6px;border:solid #454d41;border-width:0 1px 1.5px}
.region{font:400 14px "PingFang SC","Microsoft YaHei",sans-serif;letter-spacing:0;color:#596351;margin-left:12px}
</style><main id="plate"><header><div><small>恶龙酒馆 · 人类诸国</small><h1>八国王都形制图</h1></div>
<span>王都布局草案　·　各幅北向朝上，比例见分图</span></header><div id="maps"></div></main></html>`;

function placeMaps({plans, landmarks, towns, provinces}) {
  const root = document.querySelector('#maps');
  const measure = document.createElement('canvas').getContext('2d');
  const fullFrame = [0, 0, 1000, 660];
  const townKeys = {
    bridge: ['高市门', '四境河长桥', '下游靠船埠', '北道驿门', '坡台戏棚'],
    grain: ['西田车门', '公秤棚', '东仓长廒', '东驿门', '收割戏棚'],
    dike: ['堤议厅', '泄水闸顶桥', '高水系缆台', '汛期敞棚', '东堤道门']
  };
  if (provinces) {
    document.querySelector('#plate').style.width = '2100px';
    root.style.gridTemplateColumns = 'repeat(3,minmax(0,1fr))';
    document.querySelector('header h1').textContent = '八国城镇 · 街区与地貌';
    document.querySelector('header span').textContent = '北向朝上　　青绿虚线为预留院地，圆点为接街入口';
  } else if (towns) {
    document.querySelector('header small').textContent = '恶龙酒馆 · 洛格瑞恩';
    document.querySelector('header h1').textContent = '三城街区与河岸';
    document.querySelector('header span').textContent = '北向朝上　　青绿虚线为临街预留地，圆点为入口';
  }
  function html(tag, parent, cls, text) {
    const node = document.createElement(tag);
    if (cls) node.className = cls;
    if (text) node.textContent = text;
    parent.append(node);
    return node;
  }
  function graphic(tag, parent, attrs = {}) {
    const node = document.createElementNS('http://www.w3.org/2000/svg', tag);
    for (const [key, value] of Object.entries(attrs)) node.setAttribute(key, value);
    parent.append(node);
    return node;
  }
  function addLabels(svg, plan, frame, overview) {
    const selected = provinces ? plan.sites.filter(s=>s.seat).map(s=>s.name) : towns ? townKeys[plan.styleKey] : landmarks[plan.realm];
    const sites = plan.sites.filter(s => selected.includes(s.name) || s.featured);
    const missing = selected.filter(name => !sites.some(s => s.name === name));
    if (missing.length) throw Error((plan.atlasLabel || plan.realm) + '：印图地标 ' + missing.join('、') + ' 缺失');
    const wards = overview ? plan.wards.filter(w => ['北道换马院','桥上市街','南口宿站街'].includes(w.name)) : plan.wards;
    const plots = (towns || provinces) && !overview ? vacantCityPlots(plan) : [];
    const entries = [
      ...plots.map(p => ({x:p.label[0], y:p.label[1], name:p.name, plot:true})),
      ...sites.map(s => ({x: s.x, y: s.y, name: s.name, site: true})),
      ...(plan.mapLabels || []).map(l => ({x:l.label[0], y:l.label[1], name:l.name, site:true, water:l.kind==='water'})),
      ...wards.map(w => ({x: w.label[0], y: w.label[1], name: w.name, site: false}))
    ];
    const labels = graphic('g', svg);
    const occupied = [];
    for (const entry of entries) {
      entry.x = (entry.x - frame[0]) * 1000 / frame[2];
      entry.y = (entry.y - frame[1]) * 660 / frame[3];
      if (entry.x < 0 || entry.x > 1000 || entry.y < 0 || entry.y > 660) continue;
      const size = entry.site ? 13.1 : 15;
      measure.font = (entry.site ? '500 ' : '600 ') + size + 'px ' + (entry.site ? 'sans-serif' : 'serif');
      const width = measure.measureText(entry.name).width + 5;
      const height = size + 1.8;
      const half = width / 2;
      const candidates = entry.site
        ? [[0,-16], [0,17], [half+9,-8], [-half-9,6], [-half-7,-16], [half+7,18], [0,-29], [0,30]]
        : [[0,0], [0,-15], [0,15], [half+7,0], [-half-7,0], [0,-28], [0,29], [half+9,-16], [-half-9,16], [0,42]];
      let placement;
      for (const [dx, dy] of candidates) {
        const x = entry.x + dx, y = entry.y + dy;
        const left = x - half, right = x + half, top = y - height / 2, bottom = y + height / 2;
        if (left < 2 || top < 3 || right > 998 || bottom > 657) continue;
        const overlaps = occupied.some(q => q.right + 1 > left && q.left - 1 < right && q.bottom + 1 > top && q.top - 1 < bottom);
        if (!overlaps) {
          placement = {x, y, left, right, top, bottom};
          occupied.push(placement);
          break;
        }
      }
      if (!placement) throw Error(plan.realm + '：请调整「' + entry.name + '」的印图标注');
      const {x, y, left, right, top, bottom} = placement;
      if (Math.abs(x - entry.x) > half || Math.abs(y - entry.y) > 13) {
        graphic('line', labels, {
          x1: entry.x, y1: entry.y,
          x2: Math.max(left, Math.min(right, entry.x)), y2: Math.max(top, Math.min(bottom, entry.y)),
          stroke: entry.site ? '#8a6652' : '#8e8b75', 'stroke-width': .65
        });
      }
      const label = graphic('text', labels, {
        x, y, 'dominant-baseline': 'central', 'text-anchor': 'middle',
        'font-family': entry.site ? 'PingFang SC,sans-serif' : 'Songti SC,serif',
        'font-size': size, 'font-weight': entry.site ? 450 : 600, fill: entry.water ? '#345e6a' : entry.site ? '#724f3e' : '#38392e',
        stroke: '#f6f0dc', 'stroke-width': 3.4, 'stroke-linejoin': 'round', 'paint-order': 'stroke'
      });
      if (entry.plot) label.setAttribute('fill', '#1b685a');
      label.textContent = entry.name;
    }
  }

  const sheets = plans.flatMap(plan => {
    if (!towns || !plan.focusBox) return [{plan, frame:fullFrame}];
    const [left, top, w, h] = plan.focusBox;
    const width = Math.max(w, h * 1000 / 660), height = width * 660 / 1000;
    const frame = [left + (w - width) / 2, top + (h - height) / 2, width, height];
    return [{plan, frame:fullFrame, inset:frame}, {plan, frame}];
  });
  for (const [i, {plan, frame, inset}] of sheets.entries()) {
    const section = html('article', root);
    const title = html('div', section, 'title');
    const close = frame !== fullFrame;
    const heading = html('h2', title, '', plan.atlasLabel + (close ? ' · 桥头街区' : inset ? ' · 河谷全幅' : ''));
    html('span', heading, 'region', provinces ? plan.realm : towns ? plan.nameEn : plan.realm + '王都');
    html('span', title, 'model', '取形 · ' + plan.model);
    const svg = graphic('svg', section, {viewBox: '0 0 1000 660', preserveAspectRatio: 'xMidYMid meet'});
    const art = close ? graphic('g', svg, {transform:'scale(' + 1000 / frame[2] + ') translate(' + -frame[0] + ' ' + -frame[1] + ')'}) : svg;
    drawRoyalSeat(art, plan, 'print-' + i);
    if (inset) graphic('rect', svg, {x:inset[0], y:inset[1], width:inset[2], height:inset[3],
      fill:'none', stroke:'#8e5536', 'stroke-width':2, 'stroke-dasharray':'13 5'});
    addLabels(svg, plan, frame, !!inset);
    const footer = html('footer', section);
    const scale = html('span', footer, 'measure');
    const shownKm = plan.kmWidth * frame[2] / 1000;
    const kilometers = shownKm >= 8 ? 1 : .5;
    html('i', scale).style.width = (kilometers / shownKm * svg.getBoundingClientRect().width) + 'px';
    html('span', scale, '', kilometers === 1 ? '1 公里' : '500 米');
    const seat = plan.seats.split(/[。；]/).find(s => s.includes('总部')) || plan.seats.split('。')[0];
    const captions = {bridge: inset ? '棕色虚线框对应右侧放大范围。' : '北岸有桥务公院与石匠巷，南岸设驮车院。',
      grain:'仓廒顺干岸排列，车道从旧河塘外绕行。', dike:'汛期仍可沿堤通行，退水后可下草甸走低石道。'};
    const caption=provinces ? plan.sites.filter(s=>s.seat).map(s=>'教会总部 · '+s.name).join('') :
      towns ? captions[plan.styleKey] : seat.replace(/（[^）]+）/g, '') + '。';
    html('span', footer, '', '图幅宽 ' + Number(shownKm.toFixed(2)) + ' 公里' + (caption ? ' · '+caption : ''));
  }
}

async function render() {
  const browser = await chromium.launch({channel: 'chrome', headless: true});
  try {
    const page = await browser.newPage({viewport: {width: 1800, height: 1400}, deviceScaleFactor: 2});
    const errors = [];
    page.on('pageerror', e => errors.push(e.message));
    await page.setContent(pageMarkup);
    await page.addScriptTag({path: path.join(directory, '绘制王都.js')});
    await page.evaluate(placeMaps, {plans, landmarks, towns, provinces});
    await page.evaluate(() => document.fonts.ready);
    if (errors.length) throw Error(errors.join('\n'));
    await page.locator('#plate').screenshot({path: output, timeout: 90000});
    const png = fs.readFileSync(output);
    console.log(output + '  ' + png.readUInt32BE(16) + ' × ' + png.readUInt32BE(20) + '  ' + png.length + ' bytes');
  } finally {
    await browser.close();
  }
}

render().catch(error => { console.error(error); process.exitCode = 1; });
