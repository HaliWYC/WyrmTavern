// Bundle Unity's layout data for browsers that restrict fetch on file://.
import {readFile, writeFile} from 'node:fs/promises';

const assets = new URL('../../../Assets/', import.meta.url);
const output = new URL('entrance-view-layout.js', import.meta.url);
const files = {
  entranceViewLayout: 'GameData/Map/FerryTavern/entrance-view-layout.json',
  keeperTradeScene: 'GameData/Trade/FerryTavern/scene.json'
};
const parts = await Promise.all(Object.entries(files).map(async ([variable, path]) => {
  const plan = JSON.parse(await readFile(new URL(path, assets), 'utf8'));
  return '// Generated from Assets/' + path + '\nglobalThis.' + variable + ' = ' + JSON.stringify(plan) + ';\n';
}));
const tagManager = await readFile(new URL('../ProjectSettings/TagManager.asset', assets), 'utf8');
const sortingBlock = tagManager.split('  m_SortingLayers:')[1]?.split(/^  \w+:/m)[0] ?? '';
const sortingLayers = Array.from(sortingBlock.matchAll(/^  - name: (.+)$/gm), match => match[1].trim());
if (!sortingLayers.length) throw new Error('Missing Unity Sorting Layers in TagManager.asset');
parts.push('// Generated from ProjectSettings/TagManager.asset\nglobalThis.mapSortingLayers = ' + JSON.stringify(sortingLayers) + ';\n');
await writeFile(output, parts.join('\n'));
