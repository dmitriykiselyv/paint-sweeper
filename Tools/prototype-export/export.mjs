// Takes everything the game needs out of the HTML prototype and writes it into the Unity project.
//   node Tools/prototype-export/export.mjs <path to paintsweeper.html>
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { openPage } from './browser.mjs';
import { buildGoldens } from './goldens.mjs';
import { icons, loseSound, toPng, winSound } from './media.mjs';
import { loadPrototype } from './prototype.mjs';

const htmlPath = process.argv[2];
if (!htmlPath) throw new Error('Usage: node export.mjs <path to paintsweeper.html>');

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const write = (file, data) => {
  const full = path.join(root, file);
  fs.mkdirSync(path.dirname(full), { recursive: true });
  fs.writeFileSync(full, data);
};

const proto = loadPrototype(htmlPath);
const tutorialIds = ['TUT_first_steps', 'TUT_red_zero', 'TUT_cat'];
if (proto.tutorials.length !== tutorialIds.length) throw new Error('The prototype has a different number of tutorials');
const levels = [
  ...proto.tutorials.map((level, i) => ({ id: tutorialIds[i], level })),
  ...proto.levels.map(level => ({ id: level.id, level })),
];

for (const { id, level } of levels) write(`Assets/App/Content/Levels/${id}.json`, levelJson(id, level));
for (const { id, level } of levels) if (level.steps)
  write(`Assets/App/Content/Tutorial/${id}.json`, json({ steps: level.steps.map(tutorialStep) }));
write('Assets/App/Content/Tutorial/free_tips.json', json({ tips: proto.freeTips.map(tutorialStep).map(breakLines) }));

// Palettes go round in a circle in the prototype; here each level names its own, so moving a level does not repaint the rest.
const catalog = {
  palettes: [proto.tutorialPalette, ...proto.palettes].map(([name, colors]) => ({ name, colors })),
  levels: levels.map(({ id, level }, i) => ({
    id,
    palette: level.tutorial ? proto.tutorialPalette[0] : proto.palettes[(i - tutorialIds.length) % proto.palettes.length][0],
    ...(level.noArt ? {} : { artPalette: level.uiPalette }),
  })),
};
write('ArtSource/Victory/catalog.json', json(catalog));

const { stats, ...goldens } = buildGoldens(proto, levels);
for (const [name, data] of Object.entries(goldens)) write(`Assets/Tests/Golden/${name}.json`, json(data));

const page = await openPage();
try {
  for (const [i, { id, level }] of levels.entries())
    if (!level.noArt) write(`ArtSource/Victory/${id}.png`, await toPng(page, proto.victoryArt[i]));
  for (const [name, png] of Object.entries(await icons(page, proto)))
    write(`Assets/App/UI/Sprites/${name.startsWith('hud_') ? 'Hud' : 'Tutorial'}/${name}.png`, png);
  write('Assets/App/Content/Audio/lose.wav', await loseSound(page, proto));
} finally {
  await page.close();
}
write('Assets/App/Content/Audio/win.wav', winSound(proto));
console.log(`${levels.length} levels exported`, stats);

/** The prototype's level format without the fields only its own pages used. One row or clue per line, to be edited by hand. */
function levelJson(id, level) {
  if (level.ruleMode !== 'ownColor' || level.bonus) throw new Error(`${id}: a rule the port does not know`);
  const list = items => `[\n${items.map(x => '    ' + JSON.stringify(x)).join(',\n')}\n  ]`;
  const fields = [
    ['id', JSON.stringify(id)],
    ['name', JSON.stringify(level.name)],
    ...['hideName', 'noCross', 'fieldDrop'].filter(k => level[k]).map(k => [k, JSON.stringify(level[k])]),
    ['width', level.width], ['height', level.height], ['colors', level.colors],
    ['mask', list(level.mask)],
    ['solution', list(level.solution)],
    ['clues', list(level.clues)],
  ];
  return `{\n${fields.map(([k, v]) => `  "${k}": ${v}`).join(',\n')}\n}\n`;
}

/** The same step with its HTML turned into TextMeshPro tags. */
function tutorialStep(step) {
  const { expect, hideOnMove, ...out } = step; // read only by the checks of the prototype
  for (const k of ['text', 'reminder']) if (step[k]) out[k] = richText(step[k]);
  return out;
}

/** A browser wraps these lines anywhere, here they break where the thought does. */
function breakLines(tip) {
  return {
    ...tip,
    text: tip.text.replace(/\.\s(?=<b>)/, '.\n'),
    reminder: tip.reminder.replace(/\s*·\s*(?=a\swrong)/, '\n'),
  };
}

function richText(html) {
  const text = html
    .replace(/<br>/g, '\n')
    .replace(/<b class="key">(.*?)<\/b>/g, '<style="Key">$1</style>')
    .replace(/<span class="tutSw" style="--c:(#[0-9A-F]{6})">(.*?)<\/span>/g, '<color=$1>$2</color>')
    .replace(/&nbsp;/g, '\u00a0')
    .replace(/✕/g, '<sprite name="cross">').replace(/✊/g, '<sprite name="hold">').replace(/👆/g, '<sprite name="tap">')
    .replace(/🔍/g, '<sprite name="zoom">').replace(/💡/g, '<sprite name="hint">').replace(/❤️/g, '<sprite name="heart">');
  if (/<(?!\/?(b|style|color|sprite)\b)|&\w+;/.test(text)) throw new Error(`Markup not converted: ${text}`);
  return text;
}

function json(data) { return JSON.stringify(data, null, 1) + '\n'; }
