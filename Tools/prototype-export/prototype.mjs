// Loads the parts of the HTML prototype we need and runs them unchanged.
// The goldens are only worth something if they come from the prototype's own code, so nothing here is rewritten.
import fs from 'node:fs';
import vm from 'node:vm';

const DATA_SCRIPTS = ['colorsweeper_solver', 'reveal_solver', 'bigshape_levels_reveal', 'bigshape_tutorial_reveal',
  'bigshape_sfx', 'bigshape_victory_art'];

export function loadPrototype(htmlPath) {
  const html = fs.readFileSync(htmlPath, 'utf8');
  const sandbox = {};
  sandbox.window = sandbox;
  vm.createContext(sandbox);

  for (const name of DATA_SCRIPTS) {
    const start = html.indexOf(`<script>/* ${name}.js */`);
    if (start < 0) throw new Error(`Script ${name}.js not found in ${htmlPath}`);
    vm.runInContext(html.slice(start + '<script>'.length, html.indexOf('</script>', start)), sandbox);
  }

  const lines = html.split(/\r?\n/);
  const palettes = vm.runInContext(
    `(()=>{${slice(lines, 'const PALETTES=[', '];')}\nreturn PALETTES;})()`, sandbox);
  const tutorialPalette = vm.runInContext(
    `(()=>{${slice(lines, 'const TUT_PALETTE=', '];')}\nreturn TUT_PALETTE;})()`, sandbox);

  return {
    html, lines, sandbox, palettes, tutorialPalette,
    tutorials: sandbox.BIG_TUTORIAL,
    levels: sandbox.BIG_LEVELS,
    freeTips: sandbox.BIG_FREE_TIPS,
    victoryArt: sandbox.BIG_VICTORY_ART,
    winWav: sandbox.SFX_WIN_WAV,
  };
}

/** Lines from the first one starting with `from` to the next one that ends with `to` (or satisfies it). */
export function slice(lines, from, to) {
  const a = lines.findIndex(l => l.startsWith(from));
  if (a < 0) throw new Error(`"${from}" not found in the prototype`);
  const isEnd = typeof to === 'function' ? to : l => (to === '}' ? l === to : l.endsWith(to));
  let b = a;
  while (b < lines.length && !isEnd(lines[b])) b++;
  if (b === lines.length) throw new Error(`End "${to}" of "${from}" not found in the prototype`);
  return lines.slice(a, b + 1).join('\n');
}

/** The prototype's board functions bound to a board of our own instead of its DOM. */
export function createBoard(proto, level) {
  const { lines } = proto;
  const source = [
    'const idx=', 'function nb8(', 'const isHiddenNow=', 'function clueDisplay(',
  ].map(p => lines.find(l => l.startsWith(p))).join('\n')
    + '\n' + slice(lines, 'function clueState(', l => l.includes("return 'active';}"))
    + '\n' + slice(lines, 'function startSpot(', '}')
    + '\n' + slice(lines, 'function blameClues(', '}')
    // The prototype caps the solver by wall-clock time. A golden must not depend on how fast this machine is.
    + '\n' + slice(lines, 'function findMove(', '}').replace('maxMs:quick?400:3000', 'maxMs:1e9')
    + '\n' + slice(lines, 'function hintStep(', '}');
  return new Function('CSReveal', 'level', `
    const W=level.width,H=level.height,K=level.colors;
    const inside=new Array(W*H).fill(false);
    for(let y=0;y<H;y++)for(let x=0;x<W;x++)if(level.mask[y][x]==='1')inside[y*W+x]=true;
    const clueAt={};for(const cl of level.clues)clueAt[cl.y*W+cl.x]=cl;
    const player=new Array(W*H).fill(-1);for(const cl of level.clues)if(!cl.latent)player[cl.y*W+cl.x]=cl.color;
    const crosses=Array.from({length:W*H},()=>new Set()), revealed=new Set();
    ${source}
    const paint=(i,c)=>{if(c!==level.solution[(i/W)|0][i%W])throw new Error('wrong colour');
      player[i]=c;crosses[i].clear();if(isHiddenNow(i))revealed.add(i);};
    return {W,H,K,inside,clueAt,player,crosses,revealed,paint,nb8,isHiddenNow,clueState,startSpot,blameClues,findMove,hintStep};
  `)(proto.sandbox.CSReveal, level);
}
