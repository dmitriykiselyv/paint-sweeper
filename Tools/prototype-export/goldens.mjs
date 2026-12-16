// Reference answers computed by the prototype's own JS. The C# port is tested against them.
//
// hints.json      for each level: every hint from the first to the last when the player does exactly what it says,
//                 on a clean board and on one littered with wrong crosses
// solver.json     for each level: the full order in which the solver proves the cells, reveals included
// positions.json  for each level: boards in the middle of a game, with right and wrong crosses, and what the
//                 prototype answers on each of them
import { createBoard } from './prototype.mjs';

const POSITIONS_PER_LEVEL = 4;
const RIGHT_CROSS_CHANCE = 0.3;
const WRONG_CROSS_CHANCE = 0.12;

function mulberry32(seed) {
  return () => {
    seed = (seed + 0x6D2B79F5) | 0;
    let t = Math.imul(seed ^ (seed >>> 15), 1 | seed);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

// One string per hint: kind;clue;other;color;cells;because;shared;crossed. Compact, and a diff shows the step.
const packHint = h => h && [h.kind, h.clue, h.other ?? '', h.color, h.cells.join(','), (h.because ?? []).join(','),
  (h.shared ?? []).join(','), (h.crossed ?? []).join(',')].join(';');
const packMove = m => m && `${m.idx}:${m.color}`;
const packSpot = s => s && [s.x, s.y];

export function buildGoldens(proto, levels) {
  const stats = { steps: 0, stepsWithWrongCrosses: 0, ofThemBySolver: 0, positions: 0, noStartSpot: 0, unsolved: [] };
  const hints = {}, solver = {}, positions = {};

  for (const [n, { id, level }] of levels.entries()) {
    const random = mulberry32(1000 + n);
    solver[id] = solveFromStart(proto, level, id, stats);
    hints[id] = hintRuns(proto, level, id, random, stats);
    positions[id] = Array.from({ length: POSITIONS_PER_LEVEL }, (_, k) => randomPosition(proto, level, random, k, stats));
  }
  return { hints, solver, positions, stats };
}

function solveFromStart(proto, level, id, stats) {
  const s = new proto.sandbox.CSReveal.Solver(level);
  const r = s.solve({ allowT2: true, allowT3: false });
  if (!r.solved) stats.unsolved.push(`${id} (solver)`);
  return s.resolveOrder.map(o => `${o.idx}:${o.color}:${o.tech}`);
}

function hintRuns(proto, level, id, random, stats) {
  const board = createBoard(proto, level);
  const spot = board.startSpot();
  if (!spot) stats.noStartSpot++;
  const run = { startSpot: packSpot(spot), firstMove: packMove(board.findMove()) };
  run.steps = playByHints(board, id, stats);
  stats.steps += run.steps.length;
  if (level.noCross) return run;

  // Wrong crosses are what makes hintStep give up, so this is the run that covers the fallback to the solver.
  const messy = createBoard(proto, level), crosses = [];
  for (const i of emptyCells(messy)) {
    if (random() >= WRONG_CROSS_CHANCE) continue;
    const c = solutionAt(messy, level, i);
    messy.crosses[i].add(c);
    crosses.push(`${i}:${c}`);
  }
  run.wrongCrosses = crosses.join(',');
  run.stepsWithWrongCrosses = playByHints(messy, id, stats);
  stats.stepsWithWrongCrosses += run.stepsWithWrongCrosses.length;
  stats.ofThemBySolver += run.stepsWithWrongCrosses.filter(s => s.startsWith('solver')).length;
  return run;
}

function playByHints(board, id, stats) {
  const steps = [];
  for (let h = board.hintStep(); h; h = board.hintStep()) {
    steps.push(packHint(h));
    for (const i of h.cells) board.paint(i, h.color);
  }
  if (emptyCells(board).length) stats.unsolved.push(`${id} (hints)`);
  return steps;
}

function randomPosition(proto, level, random, k, stats) {
  const b = createBoard(proto, level);
  const cells = shuffle(emptyCells(b), random);
  const painted = cells.slice(0, Math.floor(cells.length * k / POSITIONS_PER_LEVEL));
  for (const i of painted) b.paint(i, solutionAt(b, level, i));

  // Even positions hold only right crosses, odd ones also wrong ones.
  const crosses = [];
  if (!level.noCross) for (const i of emptyCells(b)) {
    for (let c = 0; c < b.K; c++) {
      const isWrong = c === solutionAt(b, level, i);
      if (random() >= (isWrong ? (k % 2 ? WRONG_CROSS_CHANCE : 0) : RIGHT_CROSS_CHANCE)) continue;
      b.crosses[i].add(c);
      crosses.push(`${i}:${c}`);
    }
  }

  const blamed = shuffle(emptyCells(b), random).slice(0, 5).map(i => {
    const wrong = (solutionAt(b, level, i) + 1) % b.K;
    return `${i}:${wrong}:${b.blameClues(i, wrong).join(',')}`;
  });
  const visible = b.player.map((_, i) => i).filter(i => b.clueAt[i] && !b.isHiddenNow(i));
  stats.positions++;
  return {
    painted: painted.sort((x, y) => x - y).join(','),
    crosses: crosses.join(','),
    clueStates: visible.map(i => b.clueState(i)[0]).join(''),   // a = active, u = used, g = gone; in cell order
    blamed,
    startSpot: packSpot(b.startSpot()),
    hint: packHint(b.hintStep()),
    move: packMove(b.findMove()),
  };
}

const emptyCells = b => b.player.map((_, i) => i).filter(i => b.inside[i] && b.player[i] < 0);
const solutionAt = (b, level, i) => level.solution[(i / b.W) | 0][i % b.W];

function shuffle(list, random) {
  for (let i = list.length - 1; i > 0; i--) {
    const j = (random() * (i + 1)) | 0;
    [list[i], list[j]] = [list[j], list[i]];
  }
  return list;
}
