// Pictures, icons and sounds.
import { slice } from './prototype.mjs';

const fromDataUrl = url => Buffer.from(url.slice(url.indexOf(',') + 1), 'base64');

/** WebP data URL -> PNG at its own size, colours untouched: recolouring into the level palette happens in Unity. */
export const toPng = async (page, dataUrl) => fromDataUrl(await page.run(async src => {
  const img = new Image(); img.src = src; await img.decode();
  const c = document.createElement('canvas'); c.width = img.naturalWidth; c.height = img.naturalHeight;
  c.getContext('2d').drawImage(img, 0, 0);
  return c.toDataURL('image/png');
}, dataUrl));

/**
 * Icons as PNG. Interface icons come out white, one file per layer: the prototype paints them with the level's
 * accent colour, so the tint has to stay free. The stroke widths are the ones from its CSS (.ico-line, .ico-ray).
 */
export async function icons(page, proto) {
  const find = p => { const l = proto.lines.find(x => p.test(x)); if (!l) throw new Error(`Icon ${p} not found`); return l; };
  const button = id => find(new RegExp(`id="${id}"`)).match(new RegExp(`id="${id}"[^>]*>(<svg.*?</svg>)`))[1];
  const line = 'fill="none" stroke="#fff" stroke-width="1.95" stroke-linecap="round" stroke-linejoin="round"';
  const ray = 'fill="none" stroke="#fff" stroke-width="2.1" stroke-linecap="round"';
  const layer = (svg, cls, attrs) => {
    const shape = svg.match(new RegExp(`<(path|circle) class="${cls}"[^>]*/>`))[0];
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24">${shape.replace(`class="${cls}"`, attrs)}</svg>`;
  };
  const standalone = svg => svg.replace('<svg ', '<svg xmlns="http://www.w3.org/2000/svg" ');
  const literal = name => find(new RegExp(`^\\s*const ${name}=`)).match(/'(<svg.*<\/svg>)'/)[1];

  const zoom = button('btnOverview'), hint = button('btnHint');
  const sources = {
    hud_icon_heart: [standalone(literal('HEART_SVG')).replace('<path ', '<path fill="#fff" '), 192, 174],
    hud_icon_zoom_fill: [layer(zoom, 'ico-fill', 'fill="#fff"'), 192, 192],
    hud_icon_zoom_line: [layer(zoom, 'ico-line', line), 192, 192],
    hud_icon_hint_fill: [layer(hint, 'ico-fill', 'fill="#fff"'), 192, 192],
    hud_icon_hint_line: [layer(hint, 'ico-line', line), 192, 192],
    hud_icon_hint_ray: [layer(hint, 'ico-ray', ray), 192, 192],
    // The finger is drawn past its own 48x48 box, the prototype lets it overflow.
    tutorial_hand: [standalone(literal('FINGER')).replace('0 0 48 48', '-2 0 54 54'), 256, 256],
  };
  const out = {};
  for (const [name, [svg, width, height]] of Object.entries(sources))
    out[name] = fromDataUrl(await page.run(async ({ svg, width, height }) => {
      const img = new Image(width, height);
      img.src = 'data:image/svg+xml;utf8,' + encodeURIComponent(svg.replace('<svg ', `<svg width="${width}" height="${height}" `));
      await img.decode();
      const c = document.createElement('canvas'); c.width = width; c.height = height;
      c.getContext('2d').drawImage(img, 0, 0, width, height);
      return c.toDataURL('image/png');
    }, { svg, width, height }));
  return out;
}

export const winSound = proto => fromDataUrl(proto.winWav);

/** The prototype synthesises the lose sound live. Rendered here through its own Sfx graph, offline, to a mono WAV. */
export async function loseSound(page, proto) {
  const source = slice(proto.lines, 'const Sfx=(()=>{', '})();').replace('return {play};', 'return {init,SOUNDS,startAt:t=>{T0=t;}};');
  const samples = await page.run(async source => {
    const rate = 48000, offline = new OfflineAudioContext(2, rate * 2, rate);
    // The reverb tail is white noise; a fixed sequence keeps a re-export byte-identical.
    let seed = 1; Math.random = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
    window.AudioContext = function () { return offline; };
    const sfx = new Function(source + '\nreturn Sfx;')();
    sfx.init(); sfx.startAt(0); sfx.SOUNDS.lose();
    const b = await offline.startRendering(), l = b.getChannelData(0), r = b.getChannelData(1);
    return Array.from(l, (v, i) => Math.round((v + r[i]) / 2 * 32767));
  }, source);

  let end = samples.length;
  while (end > 0 && Math.abs(samples[end - 1]) < 4) end--;
  return wav(samples.slice(0, end), 48000);
}

function wav(samples, rate) {
  const b = Buffer.alloc(44 + samples.length * 2);
  b.write('RIFF', 0); b.writeUInt32LE(36 + samples.length * 2, 4); b.write('WAVEfmt ', 8);
  b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(1, 22);
  b.writeUInt32LE(rate, 24); b.writeUInt32LE(rate * 2, 28); b.writeUInt16LE(2, 32); b.writeUInt16LE(16, 34);
  b.write('data', 36); b.writeUInt32LE(samples.length * 2, 40);
  samples.forEach((s, i) => b.writeInt16LE(Math.max(-32768, Math.min(32767, s)), 44 + i * 2));
  return b;
}
