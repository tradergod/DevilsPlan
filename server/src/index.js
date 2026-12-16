'use strict';

const http = require('http');
const { WebSocketServer } = require('ws');
const { createSession } = require('./rooms');

function makeRoomCode(existing) {
  const chars = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';
  let code = '';
  do {
    code = '';
    for (let i = 0; i < 4; i++) code += chars[Math.floor(Math.random() * chars.length)];
  } while (existing.has(code));
  return code;
}

function startServer(port = process.env.PORT || 8080) {
  const rooms = new Map();

  const server = http.createServer((req, res) => {
    if (req.url === '/health') {
      res.writeHead(200, { 'Content-Type': 'application/json' });
      res.end(JSON.stringify({ status: 'ok', activeRooms: rooms.size }));
      return;
    }
    res.writeHead(404);
    res.end('Not Found');
  });

  const wss = new WebSocketServer({ server });

  function broadcastRoomState(room) {
    for (const member of room.players) {
      if (member.ws.readyState === 1) {
        member.ws.send(JSON.stringify({
          type: 'state_update',
          roomCode: room.code,
          seat: member.seat,
          players: room.players.map(p => ({ seat: p.seat, name: p.name })),
          state: room.session.projectFor(member.seat)
        }));
      }
    }
  }

  wss.on('connection', (ws) => {
    let joinedRoom = null;
    let mySeat = -1;

    ws.on('message', (raw) => {
      let msg;
      try { msg = JSON.parse(raw.toString('utf8')); }
      catch {
        ws.send(JSON.stringify({ type: 'error', message: 'Invalid JSON' }));
        return;
      }

      if (msg.type === 'create_room') {
        try {
          const code = makeRoomCode(rooms);
          const session = createSession(msg.gameId || 'Gradation');
          const room = {
            code,
            gameId: msg.gameId || 'Gradation',
            session,
            players: [{ seat: 0, name: msg.playerName || 'Host', ws }]
          };
          rooms.set(code, room);
          joinedRoom = room;
          mySeat = 0;
          ws.send(JSON.stringify({ type: 'room_created', roomCode: code, seat: 0, gameId: room.gameId }));
          broadcastRoomState(room);
        } catch (err) {
          ws.send(JSON.stringify({ type: 'error', message: err.message }));
        }
        return;
      }

      if (msg.type === 'join_room') {
        const room = rooms.get(String(msg.roomCode || '').toUpperCase());
        if (!room) {
          ws.send(JSON.stringify({ type: 'error', message: 'Room not found' }));
          return;
        }
        const seat = room.players.length;
        room.players.push({ seat, name: msg.playerName || `Player${seat + 1}`, ws });
        joinedRoom = room;
        mySeat = seat;
        ws.send(JSON.stringify({ type: 'room_joined', roomCode: room.code, seat, gameId: room.gameId }));
        broadcastRoomState(room);
        return;
      }

      if (msg.type === 'game_action') {
        if (!joinedRoom) {
          ws.send(JSON.stringify({ type: 'error', message: 'Not in a room' }));
          return;
        }
        const res = joinedRoom.session.applyAction(mySeat, msg.action || {});
        if (!res.ok) {
          ws.send(JSON.stringify({ type: 'action_rejected', error: res.error }));
          return;
        }
        broadcastRoomState(joinedRoom);
      }
    });

    ws.on('close', () => {
      if (joinedRoom) {
        joinedRoom.players = joinedRoom.players.filter(p => p.ws !== ws);
        if (joinedRoom.players.length === 0) rooms.delete(joinedRoom.code);
      }
    });
  });

  return new Promise((resolve) => {
    server.listen(port, () => {
      const addr = server.address();
      resolve({ server, wss, port: addr.port });
    });
  });
}

if (require.main === module) {
  startServer().then(({ port }) => {
    console.log(`[MindArena Server] Listening on ws://0.0.0.0:${port} (Health: http://localhost:${port}/health)`);
  });
}

module.exports = { startServer };
