// The page after a move the C# server refuses (the website's half of the known faults "colonize offers planets the player
// cannot afford" and "a terraform action the player cannot pay for"; which planets are offered is the server's view):
// in a game made for this check, the player to move has no ore left, so every planet the server offers to colonize is
// refused. The page must show the server's reason and keep the move, Cancel must go back to the choice of a planet and
// Abort to the player's actions. The game is deleted at the end.
import {chromium, open, W, APP, finish, api, accessToken, userId, until} from './common.mjs';
import {localKeys, rest} from '../local-supabase.mjs';
const logs=[]; const browser = await chromium.launch();
const token = {[userId('p1')]: accessToken('p1'), [userId('p2')]: accessToken('p2')};
const command = {playerIds: [userId('p2')], options: {factionSelectionMode: 1, turnOrderSelectionMode: 0, auction: false,
  rotateSectorsInSetup: false, mapShape: 1, startingVPs: 10, gameName: 'Refused move '+Date.now().toString(36)}};
const created = await api('api/GaiaProject/CreateGame', {token: accessToken('p1'), method: 'POST', body: command});
const id = created.json?.id, slug = created.json?.slug;
if (typeof id !== 'string' || !/^[0-9a-f]{24}$/.test(id) || typeof slug !== 'string') throw new Error('refused move: CreateGame answered '+JSON.stringify(created));
const game = async (as) => (await api('api/GaiaProject/Game/'+id, {token: token[as] ?? accessToken('p1')})).json;
const status = async p => (await p.locator('#statusBar').innerText().catch(()=> '?')).replace(/\s+/g,' ').trim();
const button = (p, text) => p.locator('#statusBar button', {hasText: new RegExp('^\\s*'+text+'\\s*$')}).filter({visible:true});
try {
  // the setup through the API, with the moves the server offers: Terrans and Ambas, their first mines, their boosters
  const races = [1, 4];
  for (let i = 0; i < 12 && (await game()).currentPhase === 0; i++) { // 0 = GamePhase.Setup
    const mover = (await game()).activePlayer.id, offered = (await game(mover)).activePlayer.availableActions[0];
    const body = offered.type === 1 ? {Type: 1, Race: races.shift()}
      : offered.type === 3 ? {Type: 3, HexId: offered.interactionState.clickableHexes[0].id}
      : {Type: 4, Booster: offered.interactionState.clickableRoundBoosters[0]};
    const res = await api('api/GaiaProject/Action/'+id, {token: token[mover], method: 'POST', body});
    if (!res.json?.handled) throw new Error('refused move: setup move '+JSON.stringify(body)+' answered '+JSON.stringify(res));
  }
  // the player to move loses every ore in the stored game (a mine costs one)
  const mover = (await game()).activePlayer.id, tag = mover === userId('p1') ? 'p1' : 'p2';
  const {secretKey} = await localKeys();
  const {state} = (await rest('/games?id=eq.'+id+'&select=state', {key: secretKey})).json[0];
  state.Players.find(pl => pl.Id === mover).State.Resources.Ores = 0;
  const patched = await rest('/games?id=eq.'+id, {key: secretKey, method: 'PATCH', body: {state}, prefer: 'return=minimal'});
  if (patched.status !== 204) throw new Error('refused move: the game could not be changed: '+JSON.stringify(patched));

  const {p} = await open(browser, tag, logs, W+'/'+tag+'-state.json');
  await p.goto(APP+'/game/'+slug); await p.locator('#statusBar').waitFor({timeout:15000});
  if (!await until(async () => (await status(p)) === 'You should take an action Actions', 10000)) throw new Error('refused move: status "'+await status(p)+'"');
  await button(p, 'Actions').click();
  const sheet = p.getByRole('dialog', {name:'Actions'});
  await sheet.locator('li button', {hasText:/^\s*Colonize\s*$/}).click(); await sheet.waitFor({state:'hidden', timeout:5000});
  await p.locator('polygon.clickable').filter({visible:true}).first().click({force:true});
  await button(p, 'Build').click();
  const refused = await until(async () => /^You do not have the required .* Cancel Build & Pass Build$/.test(await status(p)), 10000);
  const said = await status(p);
  await p.screenshot({path:W+'/refused-move.png'});
  if (!refused) throw new Error('refused move: after Build the status is "'+said+'", expected the server\'s reason and the move\'s commands');
  await button(p, 'Cancel').click();
  const back = await until(async () => (await status(p)) === 'Select a planet to colonize Abort', 5000);
  await button(p, 'Abort').click();
  const actions = await until(async () => (await status(p)) === 'You should take an action Actions', 5000);
  const msg = 'refused move: '+tag+' without ore colonizes: "'+said+'"; Cancel: '+(back ? 'the planets again' : 'not the planets')+'; Abort: '+(actions ? 'the actions again' : '"'+await status(p)+'"');
  logs.push(msg);
  if (!back || !actions) throw new Error(msg);
} catch(e){ logs.push('ERROR '+e.stack); }
await api('api/GaiaProject/DeleteGame/'+id, {token: accessToken('p1'), method: 'DELETE'}).catch(() => {});
await finish(logs, browser);
