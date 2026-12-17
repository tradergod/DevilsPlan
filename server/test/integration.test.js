'use strict';

const assert = require('assert');
const WebSocket = require('ws');
const { startServer } = require('../src/index');

function createClient(url) {
  return new Promise((resolve, reject) => {
    const ws = new WebSocket(url);
    const inbox = [];
    const waiters = [];
    ws.on('message', (data) => {
      const parsed = JSON.parse(data.toString('utf8'));
      if (waiters.length > 0) waiters.shift()(parsed);
      else inbox.push(parsed);
    });
    ws.on('open', () => resolve({
      ws,
      send: (obj) => ws.send(JSON.stringify(obj)),
      nextOfType: async (type) => {
        for (let i = 0; i < 12; i++) {
          const m = await (inbox.length > 0 ? Promise.resolve(inbox.shift()) : new Promise(r => waiters.push(r)));
          if (m.type === type) return m;
        }
        throw new Error(`Did not receive ${type}`);
      }
    }));
    ws.on('error', reject);
  });
}

async function setupTwoPlayerRoom(url, gameId) {
  const p0 = await createClient(url);
  const p1 = await createClient(url);
  p0.send({ type: 'create_room', gameId, playerName: 'Host' });
  const created = await p0.nextOfType('room_created');
  await p0.nextOfType('state_update');
  p1.send({ type: 'join_room', roomCode: created.roomCode, playerName: 'Guest' });
  await p1.nextOfType('room_joined');
  const s0 = await p0.nextOfType('state_update');
  const s1 = await p1.nextOfType('state_update');
  return { p0, p1, code: created.roomCode, s0, s1 };
}

async function run() {
  const { server, wss, port } = await startServer(0);
  const url = `ws://127.0.0.1:${port}`;
  console.log(`Live Authoritative Server started on ${url}`);

  // 1. WallGo2 live 2P authoritative test
  {
    const { p0, p1 } = await setupTwoPlayerRoom(url, 'WallGo2');
    // Illegal 0-step stay rejected!
    p0.send({ type: 'game_action', action: { kind: 'move', pieceId: 0, r: 1, c: 1 } });
    const rej = await p0.nextOfType('action_rejected');
    assert.ok(rej.error.includes('Illegal'), 'WallGo2 rejects 0-step stay');

    // Legal Square 2-step straight move (1,1) -> (1,3)
    p0.send({ type: 'game_action', action: { kind: 'move', pieceId: 0, r: 1, c: 3 } });
    const m0 = await p0.nextOfType('state_update');
    await p1.nextOfType('state_update');
    assert.strictEqual(m0.state.phase, 'PlaceWall');

    // Place wall Bottom (side=2)
    p0.send({ type: 'game_action', action: { kind: 'place_wall', side: 2 } });
    const w0 = await p0.nextOfType('state_update');
    await p1.nextOfType('state_update');
    assert.strictEqual(w0.state.currentPlayer, 1, 'Turn advances to P1 after wall placement');
    assert.strictEqual(w0.state.hWalls[1][3], true, 'Wall recorded authoritatively');
    p0.ws.close(); p1.ws.close();
    console.log('  [PASS 1/5] WallGo2 authoritative move + no-stay rejection + wall sync');
  }

  // 2. EquationTrafficLight live 2P Fog-of-War test
  {
    const { p0, p1 } = await setupTwoPlayerRoom(url, 'EquationTrafficLight');
    // Reject invalid secret equation (false equality)
    p0.send({ type: 'game_action', action: { kind: 'set_secret', equation: '2^5-16=15' } });
    await p0.nextOfType('action_rejected');

    p0.send({ type: 'game_action', action: { kind: 'set_secret', equation: '2^5-16=16' } });
    await p0.nextOfType('state_update');
    const p1Mask = await p1.nextOfType('state_update');
    assert.strictEqual(p1Mask.state.opponentSecret, '?????????', 'Opponent secret strictly masked');

    p1.send({ type: 'game_action', action: { kind: 'set_secret', equation: '3^3-12=15' } });
    await p0.nextOfType('state_update'); await p1.nextOfType('state_update');

    p0.send({ type: 'game_action', action: { kind: 'guess', guess: '3^3-12=15' } });
    await p0.nextOfType('state_update'); await p1.nextOfType('state_update');
    p1.send({ type: 'game_action', action: { kind: 'guess', guess: '123456789' } });
    const fin = await p0.nextOfType('state_update'); await p1.nextOfType('state_update');
    assert.strictEqual(fin.state.phase, 'Finished');
    assert.strictEqual(fin.state.winner, 0);
    p0.ws.close(); p1.ws.close();
    console.log('  [PASS 2/5] EquationTrafficLight authoritative secret validation + Fog-of-War + win');
  }

  // 3. PointGomoku live 2P Tie=NonSelector + Carryover test
  {
    const { p0, p1 } = await setupTwoPlayerRoom(url, 'PointGomoku');
    p0.send({ type: 'game_action', action: { kind: 'select_three', points: [{ r: 7, c: 6 }, { r: 7, c: 7 }, { r: 7, c: 8 }] } });
    await p0.nextOfType('state_update'); await p1.nextOfType('state_update');
    p0.send({ type: 'game_action', action: { kind: 'bid', bids: [5, 2, 1] } });
    await p0.nextOfType('state_update'); await p1.nextOfType('state_update');
    p1.send({ type: 'game_action', action: { kind: 'bid', bids: [5, 1, 1] } });
    const res = await p0.nextOfType('state_update'); await p1.nextOfType('state_update');
    assert.deepStrictEqual(res.state.history[0].winners, [1, 0, 1], 'Tie goes to Non-Selector P1');
    assert.deepStrictEqual(res.state.points, [11, 11], 'Carryover floor(rem/2)+10 applied');
    p0.ws.close(); p1.ws.close();
    console.log('  [PASS 3/5] PointGomoku authoritative 3-point + tie-non-selector + carryover');
  }

  // 4. Gradation live 2P Fog-of-War test
  {
    const { p0, p1 } = await setupTwoPlayerRoom(url, 'Gradation');
    p0.send({ type: 'game_action', action: { kind: 'setup', values: [0, 1, 5, 5, 6, 6, 7] } });
    await p0.nextOfType('state_update');
    const hidden = await p1.nextOfType('state_update');
    assert.strictEqual(hidden.state.opponentSetupDone, true);
    assert.strictEqual(hidden.state.myCups, null, 'Opponent cups not leaked');

    p1.send({ type: 'game_action', action: { kind: 'setup', values: [0, 2, 4, 4, 5, 7, 8] } });
    await p0.nextOfType('state_update'); await p1.nextOfType('state_update');

    p0.send({ type: 'game_action', action: { kind: 'pick_cup', cupIndex: 0 } });
    await p0.nextOfType('state_update');
    const def = await p1.nextOfType('state_update');
    assert.strictEqual(def.state.pendingLeaderShade, 'Black');

    p1.send({ type: 'game_action', action: { kind: 'pick_cup', cupIndex: 6 } });
    await p0.nextOfType('state_update');
    const r1 = await p1.nextOfType('state_update');
    assert.deepStrictEqual(r1.state.scores, [0, 1]);
    p0.ws.close(); p1.ws.close();
    console.log('  [PASS 4/5] Gradation authoritative shade-only Fog-of-War + scoring');
  }

  // 5. SniperHoldem live 2P Fog-of-War + Betting + Sniper Showdown test
  {
    const { p0, p1, s0, s1 } = await setupTwoPlayerRoom(url, 'SniperHoldem');
    // Verify Fog-of-War: P0 sees own hole cards (>0) and P1's hole cards are masked [0,0]
    assert.ok(s0.state.players[0].hole[0] >= 1 && s0.state.players[0].hole[1] >= 1, 'P0 sees own hole cards');
    assert.deepStrictEqual(s0.state.players[1].hole, [0, 0], 'P0 CANNOT see P1 hole cards');
    assert.deepStrictEqual(s1.state.players[0].hole, [0, 0], 'P1 CANNOT see P0 hole cards');

    // Play BettingRound1 (Check -> Check) -> BettingRound2 (Check -> Check) -> SniperDeclare -> Showdown
    const clients = [p0, p1];
    let curState = s0.state;
    for (let step = 0; step < 6; step++) {
      const actor = curState.actor;
      if (curState.phase === 'BettingRound1' || curState.phase === 'BettingRound2') {
        clients[actor].send({ type: 'game_action', action: { kind: 'bet', betAction: 'check' } });
      } else if (curState.phase === 'SniperDeclare') {
        clients[actor].send({ type: 'game_action', action: { kind: 'snipe', category: 3, primaryRank: 7 } });
      } else break;
      const u0 = await p0.nextOfType('state_update');
      await p1.nextOfType('state_update');
      curState = u0.state;
    }
    assert.strictEqual(curState.phase, 'ShowdownSummary', 'SniperHoldem reaches ShowdownSummary cleanly');
    assert.strictEqual(curState.community.length, 4, '4 community cards dealt');
    assert.strictEqual(curState.snipers.length, 2, 'Both players declared snipers');
    assert.ok(curState.players[1].hole[0] >= 1, 'Hole cards revealed at showdown');
    p0.ws.close(); p1.ws.close();
    console.log('  [PASS 5/7] SniperHoldem authoritative Fog-of-War + betting + sniper showdown');
  }

  // 6. BigOrSmall live 2P Fog-of-War + BIG/SMALL Bet resolution test
  {
    const { p0, p1, s0 } = await setupTwoPlayerRoom(url, 'BigOrSmall');
    assert.strictEqual(s0.state.phase, 'ContesterPickCard');
    const dealer = s0.state.dealerCard;
    const playCard = dealer < 10 ? 10 : 0;
    p0.send({ type: 'game_action', action: { kind: 'pick_card', card: playCard } });
    await p0.nextOfType('state_update');
    const bView = await p1.nextOfType('state_update');
    assert.strictEqual(bView.state.phase, 'BettorPredictAndBet');
    assert.strictEqual(bView.state.hiddenCardSubmitted, true);
    assert.strictEqual(bView.state.hiddenCard, undefined, 'Hidden contester card NEVER leaked to bettor');

    p1.send({ type: 'game_action', action: { kind: 'bet', predictBig: playCard > dealer, betAmount: 3 } });
    const r0 = await p0.nextOfType('state_update');
    await p1.nextOfType('state_update');
    assert.strictEqual(r0.state.history.length, 1);
    assert.strictEqual(r0.state.history[0].correct, true);
    assert.strictEqual(r0.state.chips[1], 13, 'Bettor wins +3 chips on correct prediction');
    p0.ws.close(); p1.ws.close();
    console.log('  [PASS 6/7] BigOrSmall authoritative Fog-of-War + BIG/SMALL bet payout');
  }

  // 7. RemoveOne live 2P Commit-Reveal + Unique Smallest + Cooldown test
  {
    const { p0, p1 } = await setupTwoPlayerRoom(url, 'RemoveOne');
    p0.send({ type: 'game_action', action: { kind: 'submit_pair', cardA: 2, cardB: 5 } });
    await p0.nextOfType('state_update');
    const maskP1 = await p1.nextOfType('state_update');
    assert.strictEqual(maskP1.state.players[0].revealedPair, null, 'P0 pair masked until all submit');

    p1.send({ type: 'game_action', action: { kind: 'submit_pair', cardA: 2, cardB: 4 } });
    const rev0 = await p0.nextOfType('state_update');
    await p1.nextOfType('state_update');
    assert.strictEqual(rev0.state.phase, 'ChooseFinalOne');
    assert.deepStrictEqual(rev0.state.players[1].revealedPair, [2, 4], 'Both pairs revealed simultaneously');

    p0.send({ type: 'game_action', action: { kind: 'choose_final', card: 5 } });
    await p0.nextOfType('state_update'); await p1.nextOfType('state_update');
    p1.send({ type: 'game_action', action: { kind: 'choose_final', card: 4 } });
    const done = await p0.nextOfType('state_update'); await p1.nextOfType('state_update');
    assert.strictEqual(done.state.players[1].points, 4, 'Smallest unique card (4) wins +4 points');
    assert.strictEqual(done.state.players[0].cooldown, 2, 'Unchosen card (2) enters 1-round cooldown');
    p0.ws.close(); p1.ws.close();
    console.log('  [PASS 7/7] RemoveOne authoritative Commit-Reveal + smallest unique + cooldown');
  }

  wss.close();
  server.close();
  console.log('\n=== ALL 7/7 AUTHORITATIVE LIVE WEBSOCKET TESTS PASSED ===');
}

run().catch((err) => {
  console.error(err);
  process.exit(1);
});
