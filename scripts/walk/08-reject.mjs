// The player who is not the active one posts a move: the API must answer 200 with handled: false.
import { api, gameId, accessToken, userId } from './common.mjs';
const game = await api('api/GaiaProject/Game/' + gameId(), { token: accessToken('p1') });
if (game.status !== 200) throw new Error('Game: ' + game.status);
const idle = userId('p1') === game.json.activePlayer.id ? 'p2' : 'p1';
const res = await api('api/GaiaProject/Action/' + gameId(), { token: accessToken(idle), method: 'POST', body: { Type: 3, HexId: 'x' } }); // 3 = ActionType.PlaceInitialStructure
if (res.status !== 200 || res.json?.handled !== false) throw new Error('rejected move: expected 200 handled false, got ' + JSON.stringify(res));
console.log('rejected move by ' + idle + ': ' + JSON.stringify(res.json));
