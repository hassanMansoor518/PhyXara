# PhyXara backend

Requires Node.js 24 or newer. From `Mobile`, run `npm install` and `npm run server`. The API listens on port `5001` by default. `GET /api/health` checks the recognition service, while `GET /api/v1/health` checks learning storage.

Learning data is stored in `server/data/learning.sqlite` when `DATABASE_URL` is not set. The SQLite file is persistent and ignored by Git. `PHYXARA_DB_PATH` can override its location; set `DATABASE_URL` to use PostgreSQL instead. PostgreSQL schema is initialized by `server/learning.sql` on first request.

Set `EXPO_PUBLIC_LEARNING_API_URL=http://<computer-LAN-IP>:5001` and `EXPO_PUBLIC_DIAGRAM_MATCH_URL=http://<computer-LAN-IP>:5001/api/recognize-diagram` in `.env`. Phone and computer must be on the same network. Restart Expo after changing `.env`. The LAN IP may change when you switch networks.

Clerk signs users in. Protected learning routes require the Clerk bearer token; the backend verifies its signature and scopes every saved event and preference to the authenticated user. `EXPO_PUBLIC_CLERK_PUBLISHABLE_KEY` must match the app's Clerk instance. `GEMINI_API_KEY` is needed for live AI diagram recognition; the learning and practical APIs do not require it.

Run `node --test server/learning.test.js server/localStore.test.js server/geminiService.test.js` to check the backend. Node 24 currently prints an experimental warning for its built-in SQLite module.
