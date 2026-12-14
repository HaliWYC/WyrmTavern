// 保留旧制图入口；旗纹现在依赖真实领土、陆界和水体，随地图一同重绘。
const path = require('node:path');
const { spawnSync } = require('node:child_process');
const result = spawnSync('python3', [path.join(__dirname, '导出Unity地图.py')], {stdio: 'inherit'});
if (result.error) console.error(result.error.message);
process.exitCode = result.status ?? 1;
