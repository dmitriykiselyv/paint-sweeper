// A headless Edge page driven over the DevTools protocol. WebP decoding, SVG and Web Audio then come from the same
// kind of engine the prototype runs in, and the exporter needs no npm packages.
import { spawn } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';

const EDGE = [process.env['ProgramFiles(x86)'], process.env.ProgramFiles]
  .filter(Boolean).map(p => path.join(p, 'Microsoft/Edge/Application/msedge.exe')).find(p => fs.existsSync(p));

export async function openPage() {
  if (!EDGE) throw new Error('Microsoft Edge not found');
  const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'prototype-export-'));
  const edge = spawn(EDGE, ['--headless=new', '--disable-gpu', '--no-first-run', '--remote-debugging-port=0',
    `--user-data-dir=${profile}`, 'about:blank'], { stdio: 'ignore' });

  const portFile = path.join(profile, 'DevToolsActivePort');
  for (let i = 0; i < 100 && !fs.existsSync(portFile); i++) await new Promise(r => setTimeout(r, 100));
  const port = fs.readFileSync(portFile, 'utf8').split('\n')[0];
  const page = (await (await fetch(`http://127.0.0.1:${port}/json`)).json()).find(p => p.type === 'page');
  const socket = new WebSocket(page.webSocketDebuggerUrl);
  await new Promise((ok, fail) => { socket.onopen = ok; socket.onerror = fail; });

  let lastId = 0;
  const pending = new Map();
  socket.onmessage = m => { const d = JSON.parse(m.data); pending.get(d.id)?.(d); pending.delete(d.id); };
  const send = (method, params) => new Promise(ok => { pending.set(++lastId, ok); socket.send(JSON.stringify({ id: lastId, method, params })); });

  return {
    /** Runs `fn(arg)` in the page and returns its result. */
    async run(fn, arg) {
      const { result, error } = await send('Runtime.evaluate',
        { expression: `(${fn})(${JSON.stringify(arg)})`, awaitPromise: true, returnByValue: true });
      if (error || result.exceptionDetails) throw new Error(JSON.stringify(error ?? result.exceptionDetails.exception?.description));
      return result.result.value;
    },
    async close() {
      const exited = new Promise(r => edge.once('exit', r));
      await send('Browser.close', {});
      await exited;
      fs.rmSync(profile, { recursive: true, force: true, maxRetries: 10, retryDelay: 200 });
    },
  };
}
