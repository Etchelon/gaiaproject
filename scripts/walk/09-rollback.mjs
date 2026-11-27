// The creator rolls the game back by one action, the way the website does: the API must answer 204.
import { api, gameId, accessToken } from './common.mjs';
const game = await api('api/GaiaProject/Game/' + gameId(), { token: accessToken('p1') });
if (game.status !== 200) throw new Error('Game: ' + game.status);
const ids = [...new Set(game.json.gameLogs.map((l) => l.actionId).filter((a) => a != null))].sort((a, b) => a - b);
if (ids.length < 2) throw new Error('not enough actions to roll back: ' + JSON.stringify(ids));
const target = ids[ids.length - 2];
const res = await api('api/GaiaProject/RollbackGameAtAction/' + gameId() + '?actionId=' + target, { token: accessToken('p1') });
if (res.status !== 204) throw new Error('rollback to action ' + target + ': expected 204, got ' + JSON.stringify(res));
console.log('rolled back to action ' + target + ' (204)');
