'use strict';

/**
 * Full Authoritative Fog-of-War Server Sessions for ALL 5 MVP Games:
 * 1. WallGo2 (7x7, Square/Circle asymmetric, no-stay, wall-break in 3P, BFS territory scoring)
 * 2. EquationTrafficLight (9-char strict secret parser: power > mul/div > add/sub, free-grammar guess, exact R/Y/G)
 * 3. PointGomoku (15x15, consecutive-3, tie=non-selector, floor carryover, exact-5 win)
 * 4. Gradation (7 symmetric cups, non-decreasing sum<=30, shade-only Fog-of-War)
 * 5. SniperHoldem (40-card no-flush, 2..5P, 60->75 survival exit, betting cap, FullHouse triple sniper)
 */

const CUP_SHADES = ['Black', 'DarkGray', 'LightGray', 'White', 'LightGray', 'DarkGray', 'Black'];

// ============================================================
// 1. WallGo2 Authoritative Session
// ============================================================
class WallGo2Session {
  constructor(playerCount = 2) {
    this.boardSize = 7;
    this.playerCount = playerCount === 3 ? 3 : 2;
    this.currentPlayer = 0;
    this.phase = 'SelectAndMovePiece';
    this.movedPieceId = -1;
    this.turnNumber = 1;
    this.winner = -1;
    this.wallBreaks = Array(this.playerCount).fill(this.playerCount === 3 ? 1 : 0);
    this.hWalls = Array.from({ length: 6 }, () => Array(7).fill(false));
    this.vWalls = Array.from({ length: 7 }, () => Array(6).fill(false));
    this.pieces = [];
    this._setupDefault();
  }

  _setupDefault() {
    let id = 0;
    if (this.playerCount === 2) {
      this.pieces = [
        { id: id++, owner: 0, shape: 'Square', r: 1, c: 1 },
        { id: id++, owner: 0, shape: 'Circle', r: 1, c: 5 },
        { id: id++, owner: 0, shape: 'Square', r: 5, c: 5 },
        { id: id++, owner: 0, shape: 'Circle', r: 5, c: 1 },
        { id: id++, owner: 1, shape: 'Square', r: 2, c: 3 },
        { id: id++, owner: 1, shape: 'Circle', r: 3, c: 2 },
        { id: id++, owner: 1, shape: 'Square', r: 4, c: 3 },
        { id: id++, owner: 1, shape: 'Circle', r: 3, c: 4 },
      ];
    } else {
      this.pieces = [
        { id: id++, owner: 0, shape: 'Square', r: 1, c: 1 },
        { id: id++, owner: 0, shape: 'Circle', r: 5, c: 5 },
        { id: id++, owner: 1, shape: 'Square', r: 1, c: 5 },
        { id: id++, owner: 1, shape: 'Circle', r: 5, c: 1 },
        { id: id++, owner: 2, shape: 'Square', r: 3, c: 1 },
        { id: id++, owner: 2, shape: 'Circle', r: 3, c: 5 },
      ];
    }
  }

  _inBounds(r, c) { return r >= 0 && r < 7 && c >= 0 && c < 7; }
  _isOcc(r, c) { return this.pieces.some(p => p.r === r && p.c === c); }

  _hasWall(r1, c1, r2, c2) {
    const dr = r2 - r1, dc = c2 - c1;
    if (Math.abs(dr) + Math.abs(dc) !== 1) return true;
    if (dr === 1) return this.hWalls[r1][c1];
    if (dr === -1) return this.hWalls[r2][c2];
    if (dc === 1) return this.vWalls[r1][c1];
    return this.vWalls[r1][c2];
  }

  _setWallBetween(r1, c1, r2, c2, val) {
    const dr = r2 - r1, dc = c2 - c1;
    if (dr === 1) this.hWalls[r1][c1] = val;
    else if (dr === -1) this.hWalls[r2][c2] = val;
    else if (dc === 1) this.vWalls[r1][c1] = val;
    else if (dc === -1) this.vWalls[r1][c2] = val;
  }

  _legalMoves(piece, allowBreak) {
    const dr = [-1, 0, 1, 0], dc = [0, 1, 0, -1];
    const canBreak = allowBreak && this.wallBreaks[piece.owner] > 0;
    const map = new Map();
    const put = (r, c, reqBreak, bw) => {
      const k = `${r},${c}`;
      if (!map.has(k) || (map.get(k).reqBreak && !reqBreak))
        map.set(k, { r, c, reqBreak, bw });
    };

    if (piece.shape === 'Square') {
      for (let d = 0; d < 4; d++) {
        const r1 = piece.r + dr[d], c1 = piece.c + dc[d];
        if (!this._inBounds(r1, c1) || this._isOcc(r1, c1)) continue;
        const w1 = this._hasWall(piece.r, piece.c, r1, c1);
        if (w1 && !canBreak) continue;
        const bw1 = w1 ? [piece.r, piece.c, r1, c1] : null;
        put(r1, c1, w1, bw1);

        const r2 = r1 + dr[d], c2 = c1 + dc[d];
        if (!this._inBounds(r2, c2) || this._isOcc(r2, c2)) continue;
        const w2 = this._hasWall(r1, c1, r2, c2);
        if (w2 && (w1 || !canBreak)) continue;
        put(r2, c2, w1 || w2, w1 ? bw1 : (w2 ? [r1, c1, r2, c2] : null));
      }
    } else {
      for (let d1 = 0; d1 < 4; d1++) {
        const r1 = piece.r + dr[d1], c1 = piece.c + dc[d1];
        if (!this._inBounds(r1, c1) || this._isOcc(r1, c1)) continue;
        const w1 = this._hasWall(piece.r, piece.c, r1, c1);
        if (w1 && !canBreak) continue;
        const bw1 = w1 ? [piece.r, piece.c, r1, c1] : null;
        put(r1, c1, w1, bw1);

        for (const d2 of [(d1 + 1) % 4, (d1 + 3) % 4]) {
          const r2 = r1 + dr[d2], c2 = c1 + dc[d2];
          if (!this._inBounds(r2, c2) || this._isOcc(r2, c2)) continue;
          const w2 = this._hasWall(r1, c1, r2, c2);
          if (w2 && (w1 || !canBreak)) continue;
          put(r2, c2, w1 || w2, w1 ? bw1 : (w2 ? [r1, c1, r2, c2] : null));
        }
      }
    }
    return [...map.values()];
  }

  _legalWallSides(r, c) {
    const dr = [-1, 0, 1, 0], dc = [0, 1, 0, -1];
    const sides = [];
    for (let d = 0; d < 4; d++) {
      const nr = r + dr[d], nc = c + dc[d];
      if (this._inBounds(nr, nc) && !this._hasWall(r, c, nr, nc)) sides.push(d);
    }
    return sides;
  }

  _floodFill(sr, sc, vis) {
    const dr = [-1, 0, 1, 0], dc = [0, 1, 0, -1];
    const comp = [];
    const q = [[sr, sc]];
    vis[sr][sc] = true;
    while (q.length) {
      const [r, c] = q.shift();
      comp.push([r, c]);
      for (let d = 0; d < 4; d++) {
        const nr = r + dr[d], nc = c + dc[d];
        if (!this._inBounds(nr, nc) || vis[nr][nc] || this._hasWall(r, c, nr, nc)) continue;
        vis[nr][nc] = true;
        q.push([nr, nc]);
      }
    }
    return comp;
  }

  _computeScoresAndSeparation() {
    const vis = Array.from({ length: 7 }, () => Array(7).fill(false));
    const scores = Array.from({ length: this.playerCount }, (_, i) => ({ playerId: i, totalCells: 0, largestRoom: 0 }));
    let separated = true;
    for (let r = 0; r < 7; r++) {
      for (let c = 0; c < 7; c++) {
        if (vis[r][c]) continue;
        const comp = this._floodFill(r, c, vis);
        const owners = new Set();
        for (const [cr, cc] of comp) {
          const pc = this.pieces.find(p => p.r === cr && p.c === cc);
          if (pc) owners.add(pc.owner);
        }
        if (owners.size >= 2) separated = false;
        if (owners.size === 1) {
          const o = [...owners][0];
          scores[o].totalCells += comp.length;
          if (comp.length > scores[o].largestRoom) scores[o].largestRoom = comp.length;
        }
      }
    }
    return { separated, scores };
  }

  _advanceOrFinish() {
    this.movedPieceId = -1;
    const { separated, scores } = this._computeScoresAndSeparation();
    if (separated) {
      this._finish(scores);
      return;
    }
    for (let s = 1; s <= this.playerCount; s++) {
      const nxt = (this.currentPlayer + s) % this.playerCount;
      const hasMove = this.pieces.filter(p => p.owner === nxt)
        .some(p => this._legalMoves(p, this.wallBreaks[nxt] > 0).length > 0);
      if (hasMove) {
        this.currentPlayer = nxt;
        this.turnNumber++;
        this.phase = 'SelectAndMovePiece';
        return;
      }
    }
    this._finish(scores);
  }

  _finish(scores) {
    this.phase = 'Finished';
    const sorted = [...scores].sort((a, b) => (b.totalCells - a.totalCells) || (b.largestRoom - a.largestRoom));
    this.winner = sorted[0].playerId;
  }

  applyAction(seat, action) {
    if (seat !== this.currentPlayer) return { ok: false, error: 'Not your turn' };
    if (action.kind === 'move') {
      if (this.phase !== 'SelectAndMovePiece') return { ok: false, error: 'Not move phase' };
      const piece = this.pieces.find(p => p.id === action.pieceId && p.owner === seat);
      if (!piece) return { ok: false, error: 'Invalid piece' };
      const moves = this._legalMoves(piece, Boolean(action.useWallBreak));
      const chosen = moves.find(m => m.r === action.r && m.c === action.c);
      if (!chosen) return { ok: false, error: 'Illegal move (check Square/Circle & no-stay rules)' };
      if (chosen.reqBreak) {
        if (!action.useWallBreak || this.wallBreaks[seat] <= 0) return { ok: false, error: 'No wall-break charge' };
        this._setWallBetween(...chosen.bw, false);
        this.wallBreaks[seat]--;
      }
      piece.r = chosen.r;
      piece.c = chosen.c;
      this.movedPieceId = piece.id;
      if (this._legalWallSides(piece.r, piece.c).length === 0) this._advanceOrFinish();
      else this.phase = 'PlaceWall';
      return { ok: true };
    }
    if (action.kind === 'place_wall') {
      if (this.phase !== 'PlaceWall') return { ok: false, error: 'Not wall placement phase' };
      const piece = this.pieces.find(p => p.id === this.movedPieceId);
      const side = action.side; // 0:Top, 1:Right, 2:Bottom, 3:Left
      if (!piece || !this._legalWallSides(piece.r, piece.c).includes(side))
        return { ok: false, error: 'Invalid wall side' };
      const dr = [-1, 0, 1, 0], dc = [0, 1, 0, -1];
      this._setWallBetween(piece.r, piece.c, piece.r + dr[side], piece.c + dc[side], true);
      this._advanceOrFinish();
      return { ok: true };
    }
    return { ok: false, error: 'Unknown WallGo2 action' };
  }

  projectFor(seat) {
    const { scores } = this._computeScoresAndSeparation();
    return {
      gameId: 'WallGo2',
      mySeat: seat,
      playerCount: this.playerCount,
      currentPlayer: this.currentPlayer,
      phase: this.phase,
      movedPieceId: this.movedPieceId,
      turnNumber: this.turnNumber,
      winner: this.winner,
      wallBreaks: this.wallBreaks,
      pieces: this.pieces,
      hWalls: this.hWalls,
      vWalls: this.vWalls,
      scores,
    };
  }
}

// ============================================================
// 2. EquationTrafficLight Authoritative Session
// ============================================================
const EQ_ALLOWED = new Set('0123456789+-*/=^'.split(''));
const EQ_OPS = new Set('+-*/=^'.split(''));

function gcd(a, b) {
  a = a < 0n ? -a : a;
  b = b < 0n ? -b : b;
  while (b !== 0n) { const t = a % b; a = b; b = t; }
  return a === 0n ? 1n : a;
}
function makeRat(n, d = 1n) {
  if (d === 0n) throw new Error('DivZero');
  if (d < 0n) { n = -n; d = -d; }
  const g = gcd(n, d);
  return { n: n / g, d: d / g };
}
function evalExpr(s) {
  let pos = 0;
  function parseAdd() {
    let left = parseMul();
    while (pos < s.length && (s[pos] === '+' || s[pos] === '-')) {
      const op = s[pos++];
      const right = parseMul();
      left = op === '+'
        ? makeRat(left.n * right.d + right.n * left.d, left.d * right.d)
        : makeRat(left.n * right.d - right.n * left.d, left.d * right.d);
    }
    return left;
  }
  function parseMul() {
    let left = parsePow();
    while (pos < s.length && (s[pos] === '*' || s[pos] === '/')) {
      const op = s[pos++];
      const right = parsePow();
      left = op === '*'
        ? makeRat(left.n * right.n, left.d * right.d)
        : makeRat(left.n * right.d, left.d * right.n);
    }
    return left;
  }
  function parsePow() {
    const base = parseNum();
    if (pos < s.length && s[pos] === '^') {
      pos++;
      const exp = parsePow();
      if (exp.d !== 1n || exp.n < 0n || exp.n > 15n) throw new Error('BadExp');
      return makeRat(base.n ** exp.n, base.d ** exp.n);
    }
    return base;
  }
  function parseNum() {
    const start = pos;
    while (pos < s.length && s[pos] >= '0' && s[pos] <= '9') pos++;
    if (pos === start) throw new Error('ExpectedNum');
    return makeRat(BigInt(s.slice(start, pos)), 1n);
  }
  const res = parseAdd();
  if (pos !== s.length) throw new Error('Trailing');
  return res;
}

function validateSecretEquation(raw) {
  const eq = String(raw || '').trim().replace(/×/g, '*').replace(/÷/g, '/').replace(/＋/g, '+').replace(/－/g, '-').replace(/＝/g, '=');
  if (eq.length !== 9) return { ok: false, error: 'Equation must be exactly 9 characters' };
  for (const ch of eq) if (!EQ_ALLOWED.has(ch)) return { ok: false, error: `Invalid char ${ch}` };
  if (!eq.includes('=')) return { ok: false, error: 'Must include =' };
  if (EQ_OPS.has(eq[0]) || EQ_OPS.has(eq[8])) return { ok: false, error: 'Cannot start/end with operator' };
  for (let i = 0; i < 8; i++) if (EQ_OPS.has(eq[i]) && EQ_OPS.has(eq[i + 1])) return { ok: false, error: 'Consecutive operators forbidden' };
  if (/(^|[^0-9])0[0-9]/.test(eq)) return { ok: false, error: 'Leading zero multi-digit number forbidden' };
  const sides = eq.split('=');
  try {
    const first = evalExpr(sides[0]);
    for (let i = 1; i < sides.length; i++) {
      const v = evalExpr(sides[i]);
      if (v.n !== first.n || v.d !== first.d) return { ok: false, error: 'Equality does not hold' };
    }
    return { ok: true, eq };
  } catch (e) {
    return { ok: false, error: `Invalid expression (${e.message})` };
  }
}

function evaluateTrafficLight(secret, guess) {
  const fb = new Array(9).fill('Red');
  const rem = {};
  for (let i = 0; i < 9; i++) {
    if (guess[i] === secret[i]) fb[i] = 'Green';
    else rem[secret[i]] = (rem[secret[i]] || 0) + 1;
  }
  for (let i = 0; i < 9; i++) {
    if (fb[i] === 'Green') continue;
    const ch = guess[i];
    if ((rem[ch] || 0) > 0) { fb[i] = 'Yellow'; rem[ch]--; }
  }
  return fb;
}

class EquationSession {
  constructor() {
    this.phase = 'SetupSecrets';
    this.turn = 1;
    this.secrets = [null, null];
    this.pending = [null, null];
    this.history = [[], []];
    this.winner = -1;
  }

  applyAction(seat, action) {
    if (action.kind === 'set_secret') {
      if (this.phase !== 'SetupSecrets') return { ok: false, error: 'Already started' };
      const check = validateSecretEquation(action.equation);
      if (!check.ok) return check;
      this.secrets[seat] = check.eq;
      if (this.secrets[0] && this.secrets[1]) this.phase = 'Guessing';
      return { ok: true };
    }
    if (action.kind === 'guess') {
      if (this.phase !== 'Guessing') return { ok: false, error: 'Not in guessing phase' };
      const g = String(action.guess || '').trim().replace(/×/g, '*').replace(/÷/g, '/');
      if (g.length !== 9 || [...g].some(ch => !EQ_ALLOWED.has(ch)))
        return { ok: false, error: 'Guess must be 9 allowed characters' };
      if (this.pending[seat]) return { ok: false, error: 'Already guessed this turn' };
      this.pending[seat] = g;
      const fb = evaluateTrafficLight(this.secrets[1 - seat], g);
      this.history[seat].push({ turn: this.turn, guess: g, feedback: fb, solved: fb.every(x => x === 'Green') });

      if (this.pending[0] && this.pending[1]) {
        const s0 = this.history[0][this.history[0].length - 1].solved;
        const s1 = this.history[1][this.history[1].length - 1].solved;
        this.pending = [null, null];
        if (s0 && s1) { this.phase = 'Finished'; this.winner = -2; }
        else if (s0) { this.phase = 'Finished'; this.winner = 0; }
        else if (s1) { this.phase = 'Finished'; this.winner = 1; }
        else this.turn++;
      }
      return { ok: true };
    }
    return { ok: false, error: 'Unknown action' };
  }

  projectFor(seat) {
    return {
      gameId: 'EquationTrafficLight',
      mySeat: seat,
      phase: this.phase,
      turn: this.turn,
      mySecret: this.secrets[seat],
      opponentSecret: this.phase === 'Finished' ? this.secrets[1 - seat] : '?????????',
      myHistory: this.history[seat],
      opponentGuessCount: this.history[1 - seat].length,
      waitingOpponent: Boolean(this.pending[seat]),
      winner: this.winner,
    };
  }
}

// ============================================================
// 3. PointGomoku Authoritative Session
// ============================================================
class PointGomokuSession {
  constructor() {
    this.phase = 'SelectThreePoints';
    this.round = 1;
    this.selector = 0;
    this.points = [10, 10];
    this.board = Array.from({ length: 15 }, () => Array(15).fill(-1));
    this.selection = null;
    this.pendingBids = [null, null];
    this.history = [];
    this.winner = -1;
  }

  _hasExactFive(pid) {
    const dr = [0, 1, 1, 1], dc = [1, 0, 1, -1];
    for (let r = 0; r < 15; r++) {
      for (let c = 0; c < 15; c++) {
        if (this.board[r][c] !== pid) continue;
        for (let d = 0; d < 4; d++) {
          const pr = r - dr[d], pc = c - dc[d];
          if (pr >= 0 && pr < 15 && pc >= 0 && pc < 15 && this.board[pr][pc] === pid) continue;
          let len = 0, nr = r, nc = c;
          while (nr >= 0 && nr < 15 && nc >= 0 && nc < 15 && this.board[nr][nc] === pid) {
            len++; nr += dr[d]; nc += dc[d];
          }
          if (len === 5) return true;
        }
      }
    }
    return false;
  }

  applyAction(seat, action) {
    if (action.kind === 'select_three') {
      if (this.phase !== 'SelectThreePoints' || seat !== this.selector)
        return { ok: false, error: 'Not selector turn' };
      const pts = action.points;
      if (!Array.isArray(pts) || pts.length !== 3) return { ok: false, error: 'Need 3 points' };
      const sorted = [...pts].sort((a, b) => (a.r - b.r) || (a.c - b.c));
      const dr1 = sorted[1].r - sorted[0].r, dc1 = sorted[1].c - sorted[0].c;
      const dr2 = sorted[2].r - sorted[1].r, dc2 = sorted[2].c - sorted[1].c;
      if ((dr1 === 0 && dc1 === 0) || Math.abs(dr1) > 1 || Math.abs(dc1) > 1 || dr1 !== dr2 || dc1 !== dc2)
        return { ok: false, error: 'Points must be 3 consecutive collinear points' };
      for (const p of sorted) {
        if (p.r < 0 || p.r >= 15 || p.c < 0 || p.c >= 15 || this.board[p.r][p.c] !== -1)
          return { ok: false, error: 'Point occupied or out of bounds' };
      }
      this.selection = sorted;
      this.pendingBids = [null, null];
      this.phase = 'SecretBidding';
      return { ok: true };
    }

    if (action.kind === 'bid') {
      if (this.phase !== 'SecretBidding') return { ok: false, error: 'Not bidding phase' };
      const b = action.bids;
      if (!Array.isArray(b) || b.length !== 3 || b.some(x => !Number.isInteger(x) || x < 1))
        return { ok: false, error: 'Each bid must be integer >= 1' };
      if (b[0] + b[1] + b[2] > this.points[seat]) return { ok: false, error: 'Exceeds available points' };
      this.pendingBids[seat] = [...b];

      if (this.pendingBids[0] && this.pendingBids[1]) {
        const nonSel = 1 - this.selector;
        const winners = [];
        for (let i = 0; i < 3; i++) {
          const w = this.pendingBids[0][i] > this.pendingBids[1][i] ? 0
            : (this.pendingBids[1][i] > this.pendingBids[0][i] ? 1 : nonSel);
          winners.push(w);
          this.board[this.selection[i].r][this.selection[i].c] = w;
        }
        for (let p = 0; p < 2; p++) {
          const rem = this.points[p] - (this.pendingBids[p][0] + this.pendingBids[p][1] + this.pendingBids[p][2]);
          this.points[p] = 10 + Math.floor(rem / 2);
        }
        this.history.push({ round: this.round, selector: this.selector, bids: this.pendingBids, winners });

        const w0 = this._hasExactFive(0), w1 = this._hasExactFive(1);
        if (w0 && w1) { this.phase = 'Finished'; this.winner = -2; }
        else if (w0) { this.phase = 'Finished'; this.winner = 0; }
        else if (w1) { this.phase = 'Finished'; this.winner = 1; }
        else {
          this.round++;
          this.selector = 1 - this.selector;
          this.selection = null;
          this.pendingBids = [null, null];
          this.phase = 'SelectThreePoints';
        }
      }
      return { ok: true };
    }
    return { ok: false, error: 'Unknown action' };
  }

  projectFor(seat) {
    return {
      gameId: 'PointGomoku',
      mySeat: seat,
      phase: this.phase,
      round: this.round,
      selector: this.selector,
      points: this.points,
      selection: this.selection,
      myBidSubmitted: Boolean(this.pendingBids[seat]),
      opponentBidSubmitted: Boolean(this.pendingBids[1 - seat]),
      board: this.board,
      history: this.history,
      winner: this.winner,
    };
  }
}

// ============================================================
// 4. Gradation Authoritative Session
// ============================================================
class GradationSession {
  constructor() {
    this.phase = 'SetupCups';
    this.round = 1;
    this.leader = 0;
    this.scores = [0, 0];
    this.cups = [null, null];
    this.used = [Array(7).fill(false), Array(7).fill(false)];
    this.pendingLeaderCup = -1;
    this.history = [];
    this.winner = -1;
  }

  applyAction(seat, action) {
    if (action.kind === 'setup') {
      if (this.phase !== 'SetupCups') return { ok: false, error: 'Already started' };
      const vals = action.values;
      if (!Array.isArray(vals) || vals.length !== 7) return { ok: false, error: 'Need 7 values' };
      const cnt = Array(10).fill(0);
      let sum = 0;
      for (let i = 0; i < 7; i++) {
        const v = vals[i];
        if (!Number.isInteger(v) || v < 0 || v > 9) return { ok: false, error: 'Values must be 0..9' };
        if (++cnt[v] > 2) return { ok: false, error: 'Max 2 copies per digit' };
        if (i > 0 && vals[i] < vals[i - 1]) return { ok: false, error: 'Must be non-decreasing' };
        sum += v;
      }
      if (sum > 30) return { ok: false, error: 'Total sum must be <= 30' };
      this.cups[seat] = [...vals];
      if (this.cups[0] && this.cups[1]) this.phase = 'LeaderPick';
      return { ok: true };
    }

    if (action.kind === 'pick_cup') {
      const idx = action.cupIndex;
      if (!Number.isInteger(idx) || idx < 0 || idx > 6 || this.used[seat][idx])
        return { ok: false, error: 'Invalid or already used cup' };
      if (this.phase === 'LeaderPick') {
        if (seat !== this.leader) return { ok: false, error: 'Not leader turn' };
        this.pendingLeaderCup = idx;
        this.phase = 'DefenderPick';
        return { ok: true };
      }
      if (this.phase === 'DefenderPick') {
        const defender = 1 - this.leader;
        if (seat !== defender) return { ok: false, error: 'Not defender turn' };
        const lIdx = this.pendingLeaderCup;
        const lVal = this.cups[this.leader][lIdx];
        const dVal = this.cups[defender][idx];
        this.used[this.leader][lIdx] = true;
        this.used[defender][idx] = true;
        let rw = -1;
        if (lVal > dVal) { rw = this.leader; this.scores[this.leader]++; }
        else if (dVal > lVal) { rw = defender; this.scores[defender]++; }
        this.history.push({ round: this.round, leader: this.leader, lShade: CUP_SHADES[lIdx], lVal, dVal, winner: rw });
        this.pendingLeaderCup = -1;
        if (this.round >= 7) {
          this.phase = 'Finished';
          this.winner = this.scores[0] > this.scores[1] ? 0 : (this.scores[1] > this.scores[0] ? 1 : -2);
        } else {
          this.round++;
          if (rw !== -1) this.leader = rw;
          this.phase = 'LeaderPick';
        }
        return { ok: true };
      }
    }
    return { ok: false, error: 'Unknown action' };
  }

  projectFor(seat) {
    return {
      gameId: 'Gradation',
      mySeat: seat,
      phase: this.phase,
      round: this.round,
      leader: this.leader,
      scores: this.scores,
      myCups: this.cups[seat],
      myUsed: this.used[seat],
      opponentSetupDone: Boolean(this.cups[1 - seat]),
      pendingLeaderShade: this.pendingLeaderCup >= 0 ? CUP_SHADES[this.pendingLeaderCup] : null,
      history: this.history,
      winner: this.winner,
    };
  }
}

// ============================================================
// 5. SniperHoldem Authoritative Session (Full Fog of War!)
// ============================================================
function evalFiveSuitless(five) {
  const s = [...five].sort((a, b) => b - a);
  const cnt = new Map();
  for (const x of s) cnt.set(x, (cnt.get(x) || 0) + 1);
  const groups = [...cnt.entries()].sort((a, b) => (b[1] - a[1]) || (b[0] - a[0]));
  if (groups[0][1] === 4) return { cat: 6, primary: groups[0][0], tb: [groups[0][0], groups[1][0]] };
  if (groups[0][1] === 3 && groups[1][1] === 2) return { cat: 5, primary: groups[0][0], tb: [groups[0][0], groups[1][0]] }; // FullHouse = TRIPLE rank!
  if (groups.length === 5 && s[0] - s[4] === 4) return { cat: 4, primary: s[0], tb: [s[0]] };
  if (groups[0][1] === 3) return { cat: 3, primary: groups[0][0], tb: [groups[0][0], groups[1][0], groups[2][0]] };
  if (groups[0][1] === 2 && groups[1][1] === 2) return { cat: 2, primary: groups[0][0], tb: [groups[0][0], groups[1][0], groups[2][0]] };
  if (groups[0][1] === 2) return { cat: 1, primary: groups[0][0], tb: [groups[0][0], groups[1][0], groups[2][0], groups[3][0]] };
  return { cat: 0, primary: s[0], tb: s };
}

function cmpHand(a, b) {
  if (a.cat !== b.cat) return a.cat - b.cat;
  for (let i = 0; i < Math.min(a.tb.length, b.tb.length); i++)
    if (a.tb[i] !== b.tb[i]) return a.tb[i] - b.tb[i];
  return 0;
}

function evalBestSix(six) {
  let best = null;
  for (let skip = 0; skip < six.length; skip++) {
    const five = six.filter((_, i) => i !== skip);
    const e = evalFiveSuitless(five);
    if (!best || cmpHand(e, best) > 0) best = e;
  }
  return best;
}

class SniperHoldemSession {
  constructor(playerCount = 2) {
    this.playerCount = Math.max(2, Math.min(5, playerCount));
    this.players = Array.from({ length: this.playerCount }, (_, i) => ({
      seat: i, chips: 60, status: 'Active', hole: [0, 0], folded: false, roundBet: 0, acted: false, sniper: null
    }));
    this.community = [];
    this.snipers = [];
    this.lastShowdown = [];
    this.handNumber = 0;
    this.dealer = 0;
    this.pot = 0;
    this.highBet = 0;
    this.actor = 0;
    this.phase = 'BettingRound1';
    this.loser = -1;
    this._deck = [];
    this._sniperOrder = [];
    this._sniperCursor = 0;
    this.startNewHand();
  }

  _active() { return this.players.filter(p => p.status === 'Active'); }
  _inHand() { return this.players.filter(p => p.status === 'Active' && !p.folded); }
  _nextInHand(from) {
    for (let s = 1; s <= this.players.length; s++) {
      const idx = (from + s) % this.players.length;
      if (this.players[idx].status === 'Active' && !this.players[idx].folded) return idx;
    }
    return from;
  }

  startNewHand() {
    this._checkExit();
    if (this.phase === 'GameFinished') return;
    this.handNumber++;
    this.community = [];
    this.snipers = [];
    this.lastShowdown = [];
    this.pot = 0;
    this.highBet = 0;
    this._deck = [];
    for (let r = 1; r <= 10; r++) for (let k = 0; k < 4; k++) this._deck.push(r);
    for (let i = this._deck.length - 1; i > 0; i--) {
      const j = Math.floor(Math.random() * (i + 1));
      [this._deck[i], this._deck[j]] = [this._deck[j], this._deck[i]];
    }
    for (const p of this.players) {
      p.folded = p.status !== 'Active';
      p.roundBet = 0; p.acted = false; p.sniper = null;
      if (p.status === 'Active') {
        const ante = Math.min(1, p.chips);
        p.chips -= ante; this.pot += ante;
        p.hole = [this._deck.pop(), this._deck.pop()];
      }
    }
    this.community.push(this._deck.pop(), this._deck.pop());
    this.phase = 'BettingRound1';
    this.actor = this._nextInHand(this.dealer);
  }

  _checkExit() {
    for (const p of this._active()) {
      if (p.chips >= 75) { p.chips -= 75; p.status = 'Survived'; }
      else if (p.chips <= 0) { p.status = 'Eliminated'; this.loser = p.seat; }
    }
    const rem = this._active();
    if (this.loser !== -1 || rem.length <= 1) {
      if (this.loser === -1 && rem.length === 1) { rem[0].status = 'Eliminated'; this.loser = rem[0].seat; }
      this.phase = 'GameFinished';
    }
  }

  applyAction(seat, action) {
    if (action.kind === 'next_hand') {
      if (this.phase !== 'ShowdownSummary') return { ok: false, error: 'Not at showdown summary' };
      this.startNewHand();
      return { ok: true };
    }

    if (seat !== this.actor) return { ok: false, error: 'Not your turn' };

    if (action.kind === 'bet') {
      if (this.phase !== 'BettingRound1' && this.phase !== 'BettingRound2') return { ok: false, error: 'Not betting phase' };
      const p = this.players[seat];
      const act = String(action.betAction || '').toLowerCase();
      if (act === 'fold') { p.folded = true; p.acted = true; }
      else if (act === 'check') {
        if (p.roundBet < this.highBet) return { ok: false, error: 'Cannot check facing a bet' };
        p.acted = true;
      } else if (act === 'call') {
        const add = Math.min(Math.max(0, this.highBet - p.roundBet), p.chips);
        p.chips -= add; p.roundBet += add; this.pot += add; p.acted = true;
      } else if (act === 'raise') {
        const cap = Math.min(...this._inHand().map(x => x.roundBet + x.chips));
        const tgt = action.raiseTo;
        if (!Number.isInteger(tgt) || tgt <= this.highBet || tgt > cap) return { ok: false, error: `Invalid raise (cap=${cap})` };
        const add = tgt - p.roundBet;
        p.chips -= add; p.roundBet += add; this.pot += add; this.highBet = p.roundBet;
        for (const o of this._inHand()) o.acted = false;
        p.acted = true;
      } else return { ok: false, error: 'Unknown bet action' };

      const inH = this._inHand();
      if (inH.length === 1) {
        inH[0].chips += this.pot;
        this.lastShowdown = [{ seat: inH[0].seat, hand: null, sniped: false, won: this.pot }];
        this.pot = 0; this.dealer = (this.dealer + 1) % this.players.length;
        this.phase = 'ShowdownSummary'; this._checkExit();
        return { ok: true };
      }
      if (!inH.every(x => x.acted && (x.roundBet === this.highBet || x.chips === 0))) {
        this.actor = this._nextInHand(this.actor);
        return { ok: true };
      }
      for (const x of inH) { x.roundBet = 0; x.acted = false; }
      this.highBet = 0;
      if (this.phase === 'BettingRound1') {
        this.community.push(this._deck.pop(), this._deck.pop());
        this.phase = 'BettingRound2';
        this.actor = this._nextInHand(this.dealer);
      } else {
        this.phase = 'SniperDeclare';
        this._sniperOrder = [];
        for (let s = 1; s <= this.players.length; s++) {
          const idx = (this.dealer + s) % this.players.length;
          if (this.players[idx].status === 'Active' && !this.players[idx].folded) this._sniperOrder.push(idx);
        }
        this._sniperCursor = 0;
        this.actor = this._sniperOrder[0];
      }
      return { ok: true };
    }

    if (action.kind === 'snipe') {
      if (this.phase !== 'SniperDeclare') return { ok: false, error: 'Not sniper phase' };
      const { category, primaryRank } = action;
      if (!Number.isInteger(category) || category < 0 || category > 6 || !Number.isInteger(primaryRank) || primaryRank < 1 || primaryRank > 10)
        return { ok: false, error: 'Invalid sniper declaration' };
      this.players[seat].sniper = { category, primaryRank };
      this.snipers.push({ category, primaryRank });
      this._sniperCursor++;
      if (this._sniperCursor < this._sniperOrder.length) {
        this.actor = this._sniperOrder[this._sniperCursor];
      } else {
        // Resolve Showdown
        const inH = this._inHand();
        this.lastShowdown = inH.map(p => {
          const hand = evalBestSix([...p.hole, ...this.community]);
          const sniped = this.snipers.some(s => s.category === hand.cat && s.primaryRank === hand.primary);
          return { seat: p.seat, hole: p.hole, hand, sniped, won: 0 };
        });
        const alive = this.lastShowdown.filter(e => !e.sniped);
        const pool = alive.length > 0 ? alive : this.lastShowdown;
        let best = pool[0].hand;
        for (const e of pool) if (cmpHand(e.hand, best) > 0) best = e.hand;
        const winners = pool.filter(e => cmpHand(e.hand, best) === 0);
        const share = Math.floor(this.pot / winners.length);
        let rem = this.pot % winners.length;
        for (const w of winners) {
          const g = share + (rem-- > 0 ? 1 : 0);
          w.won = g;
          this.players[w.seat].chips += g;
        }
        this.pot = 0;
        this.dealer = (this.dealer + 1) % this.players.length;
        this.phase = 'ShowdownSummary';
        this._checkExit();
      }
      return { ok: true };
    }

    return { ok: false, error: 'Unknown SniperHoldem action' };
  }

  // ★ Fog-of-War: opponent hole cards are masked as [0, 0] until ShowdownSummary!
  projectFor(seat) {
    const revealAll = this.phase === 'ShowdownSummary' || this.phase === 'GameFinished';
    return {
      gameId: 'SniperHoldem',
      mySeat: seat,
      phase: this.phase,
      handNumber: this.handNumber,
      pot: this.pot,
      highBet: this.highBet,
      actor: this.actor,
      community: this.community,
      snipers: this.snipers,
      lastShowdown: this.lastShowdown,
      loser: this.loser,
      players: this.players.map(p => ({
        seat: p.seat,
        chips: p.chips,
        status: p.status,
        folded: p.folded,
        roundBet: p.roundBet,
        sniper: p.sniper,
        hole: (p.seat === seat || revealAll) ? p.hole : [0, 0],
      })),
    };
  }
}

// ============================================================
// 6. BigOrSmall Authoritative Fog-of-War Session (1:1)
// ============================================================
class BigOrSmallSession {
  constructor() {
    this.chips = [10, 10];
    this.round = 1;
    this.contester = 0;
    this.phase = 'ContesterPickCard';
    this.winner = -1;
    this.remaining = [
      [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10],
      [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10],
    ];
    this.dealerDecks = [this._shuffledNine(), this._shuffledNine()];
    this.dealerIdx = [0, 0];
    this.dealerCard = this._drawDealer(0);
    this.hiddenCard = -1;
    this.history = [];
  }

  _shuffledNine() {
    const a = [1, 2, 3, 4, 5, 6, 7, 8, 9];
    for (let i = a.length - 1; i > 0; i--) {
      const j = Math.floor(Math.random() * (i + 1));
      [a[i], a[j]] = [a[j], a[i]];
    }
    return a;
  }

  _drawDealer(contesterId) {
    const idx = this.dealerIdx[contesterId];
    if (idx < this.dealerDecks[contesterId].length) {
      this.dealerIdx[contesterId]++;
      return this.dealerDecks[contesterId][idx];
    }
    return 5;
  }

  applyAction(seat, action) {
    if (action.kind === 'pick_card') {
      if (this.phase !== 'ContesterPickCard') return { ok: false, error: 'Not contester card phase' };
      if (seat !== this.contester) return { ok: false, error: 'Not contester turn' };
      const c = Number(action.card);
      const pos = this.remaining[seat].indexOf(c);
      if (pos < 0) return { ok: false, error: 'Card not available' };
      this.remaining[seat].splice(pos, 1);
      this.hiddenCard = c;
      this.phase = 'BettorPredictAndBet';
      return { ok: true };
    }
    if (action.kind === 'bet') {
      if (this.phase !== 'BettorPredictAndBet') return { ok: false, error: 'Not betting phase' };
      const bettor = 1 - this.contester;
      if (seat !== bettor) return { ok: false, error: 'Not bettor turn' };
      const amount = Number(action.betAmount);
      if (!Number.isInteger(amount) || amount < 0 || amount > this.chips[bettor])
        return { ok: false, error: 'Invalid bet amount' };
      const predictBig = Boolean(action.predictBig);
      const dealer = this.dealerCard;
      const contCard = this.hiddenCard;
      const isTie = contCard === dealer;
      const isBig = contCard > dealer;
      const correct = !isTie && ((predictBig && isBig) || (!predictBig && !isBig));

      this.chips[this.contester] = Math.max(0, this.chips[this.contester] + (contCard - dealer));
      if (!isTie) {
        this.chips[bettor] = Math.max(0, this.chips[bettor] + (correct ? amount : -amount));
      }
      this.history.push({
        round: this.round, contester: this.contester, bettor, dealer, contCard, predictBig, amount, isTie, correct,
      });
      this.hiddenCard = -1;

      if (this.chips[0] <= 0 || this.chips[1] <= 0 || this.round >= 18) {
        this.phase = 'Finished';
        this.winner = this.chips[0] > this.chips[1] ? 0 : (this.chips[1] > this.chips[0] ? 1 : -2);
      } else {
        this.round++;
        this.contester = 1 - this.contester;
        this.dealerCard = this._drawDealer(this.contester);
        this.phase = 'ContesterPickCard';
      }
      return { ok: true };
    }
    return { ok: false, error: 'Unknown BigOrSmall action' };
  }

  // ★ Fog-of-War: hiddenCard is NEVER leaked to bettor!
  projectFor(seat) {
    return {
      gameId: 'BigOrSmall',
      mySeat: seat,
      round: this.round,
      contester: this.contester,
      phase: this.phase,
      dealerCard: this.dealerCard,
      chips: this.chips,
      myRemaining: this.remaining[seat] || [],
      opponentCardCount: (this.remaining[1 - seat] || []).length,
      hiddenCardSubmitted: this.hiddenCard >= 0,
      winner: this.winner,
      history: this.history,
    };
  }
}

// ============================================================
// 7. RemoveOne Authoritative Fog-of-War Session (2..7P)
// ============================================================
class RemoveOneSession {
  constructor(playerCount = 2) {
    const n = Math.max(2, Math.min(7, playerCount));
    this.round = 1;
    this.phase = 'SubmitTwoCards';
    this.winner = -1;
    this.players = Array.from({ length: n }, (_, i) => ({
      seat: i,
      points: 0,
      survived: false,
      hand: [1, 2, 3, 4, 5, 6, 7, 8],
      cooldown: -1,
      pendingPair: null,
      pendingFinal: -1,
    }));
    this.history = [];
  }

  _active() { return this.players.filter(p => !p.survived); }

  applyAction(seat, action) {
    const p = this.players[seat];
    if (!p || p.survived) return { ok: false, error: 'Invalid or survived player' };

    if (action.kind === 'submit_pair') {
      if (this.phase !== 'SubmitTwoCards') return { ok: false, error: 'Not submit_pair phase' };
      const a = Number(action.cardA), b = Number(action.cardB);
      if (a === b) return { ok: false, error: 'Must submit two distinct cards' };
      const playable = p.hand.filter(c => c !== p.cooldown);
      if (!playable.includes(a) || !playable.includes(b)) return { ok: false, error: 'Card consumed or on cooldown' };
      p.pendingPair = [Math.min(a, b), Math.max(a, b)];
      p.pendingFinal = -1;
      if (this._active().every(ap => ap.pendingPair !== null)) {
        this.phase = 'ChooseFinalOne';
      }
      return { ok: true };
    }

    if (action.kind === 'choose_final') {
      if (this.phase !== 'ChooseFinalOne') return { ok: false, error: 'Not choose_final phase' };
      const c = Number(action.card);
      if (!p.pendingPair || !p.pendingPair.includes(c)) return { ok: false, error: 'Card not in submitted pair' };
      p.pendingFinal = c;

      if (this._active().every(ap => ap.pendingFinal >= 1)) {
        const active = this._active();
        const freq = new Map();
        const finals = {};
        for (const ap of active) {
          finals[ap.seat] = ap.pendingFinal;
          freq.set(ap.pendingFinal, (freq.get(ap.pendingFinal) || 0) + 1);
        }
        let bestCard = 99, winSeat = -1;
        for (const ap of active) {
          if (freq.get(ap.pendingFinal) === 1 && ap.pendingFinal < bestCard) {
            bestCard = ap.pendingFinal;
            winSeat = ap.seat;
          }
        }
        if (winSeat >= 0) this.players[winSeat].points += bestCard;
        for (const ap of active) {
          const unchosen = ap.pendingPair[0] === ap.pendingFinal ? ap.pendingPair[1] : ap.pendingPair[0];
          ap.hand = ap.hand.filter(x => x !== ap.pendingFinal);
          ap.cooldown = unchosen;
          ap.pendingPair = null;
          ap.pendingFinal = -1;
        }
        if (this.round === 6 || this.round === 12) {
          for (const ap of active) { ap.hand = [1, 2, 3, 4, 5, 6, 7, 8]; ap.cooldown = -1; }
        }
        this.history.push({ round: this.round, finals, winner: winSeat, winningCard: winSeat >= 0 ? bestCard : -1 });
        if (this.round >= 18) {
          this.phase = 'Finished';
          const sorted = [...this.players].sort((x, y) => y.points - x.points);
          this.winner = sorted[0].seat;
        } else {
          this.round++;
          this.phase = 'SubmitTwoCards';
        }
      }
      return { ok: true };
    }
    return { ok: false, error: 'Unknown RemoveOne action' };
  }

  projectFor(seat) {
    const revealPairs = this.phase === 'ChooseFinalOne';
    return {
      gameId: 'RemoveOne',
      mySeat: seat,
      round: this.round,
      phase: this.phase,
      winner: this.winner,
      players: this.players.map(p => ({
        seat: p.seat,
        points: p.points,
        survived: p.survived,
        cooldown: p.cooldown,
        handCount: p.hand.length,
        hand: p.seat === seat ? p.hand : null,
        submittedPair: p.pendingPair !== null,
        revealedPair: revealPairs ? p.pendingPair : (p.seat === seat ? p.pendingPair : null),
        chosenFinal: p.pendingFinal >= 1,
      })),
      history: this.history,
    };
  }
}

function createSession(gameId, options = {}) {
  switch (gameId) {
    case 'WallGo2': return new WallGo2Session(options.playerCount || 2);
    case 'EquationTrafficLight': return new EquationSession();
    case 'PointGomoku': return new PointGomokuSession();
    case 'Gradation': return new GradationSession();
    case 'SniperHoldem': return new SniperHoldemSession(options.playerCount || 2);
    case 'BigOrSmall': return new BigOrSmallSession();
    case 'RemoveOne': return new RemoveOneSession(options.playerCount || 2);
    default: throw new Error(`Unsupported gameId: ${gameId}`);
  }
}

module.exports = { createSession, validateSecretEquation, evaluateTrafficLight, evalBestSix };
