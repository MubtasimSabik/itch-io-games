import { defineRoom, defineServer } from 'colyseus';
import { DEFAULT_SERVER_PORT, ROOM_NAME } from '@flood/shared';
import { FloodRoom } from './rooms/FloodRoom';

const port = Number(process.env.PORT ?? DEFAULT_SERVER_PORT);

const server = defineServer({
  rooms: {
    [ROOM_NAME]: defineRoom(FloodRoom),
  },
  express: (app) => {
    // Hosting platforms ping this to check the server is alive.
    app.get('/health', (_req, res) => {
      res.json({ ok: true });
    });
  },
});

await server.listen(port);
console.log(`Flood This!! server listening on port ${port}`);
