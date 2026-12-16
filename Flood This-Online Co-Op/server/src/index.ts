import { defineRoom, defineServer } from 'colyseus';
import { DEFAULT_SERVER_PORT, ROOM_NAME } from '@flood/shared';
import { FloodRoom } from './rooms/FloodRoom';

const port = Number(process.env.PORT ?? DEFAULT_SERVER_PORT);

const server = defineServer({
  rooms: {
    [ROOM_NAME]: defineRoom(FloodRoom),
  },
  express: (app) => {
    // Hosting platforms ping this to check the server is alive, and the game
    // page pings it on load to wake a sleeping free-tier server early. The
    // page is on another origin (GitHub Pages), so allow cross-origin reads.
    app.get('/health', (_req, res) => {
      res.set('Access-Control-Allow-Origin', '*');
      res.json({ ok: true });
    });
  },
});

await server.listen(port);
console.log(`Flood This!! server listening on port ${port}`);
