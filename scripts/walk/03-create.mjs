import {chromium, open, W, APP, finish, api, accessToken, userId} from './common.mjs';
import fs from 'node:fs';
const other = process.argv[2]; const gameName = process.argv[3];
// WALK_EXPANSION=lost-fleet: a Lost Fleet game. WALK_SETUP=<a JSON file holding a setup>: the game is created by the API
// with that setup (factions and tiles as named) instead of by the form.
const lostFleet = process.env.WALK_EXPANSION === 'lost-fleet';
const setup = process.env.WALK_SETUP ? JSON.parse(fs.readFileSync(process.env.WALK_SETUP, 'utf8')) : null;
const logs=[]; const browser = await chromium.launch();
const {ctx,p} = await open(browser, 'p1', logs, W+'/p1-state.json');
async function byForm() {
  await p.goto(APP+'/games'); await p.waitForLoadState('networkidle');
  await p.screenshot({path:W+'/p1-07-games.png'});
  await p.getByRole('link', {name:'New game'}).click(); await p.waitForURL(APP+'/new-game'); await p.waitForLoadState('networkidle');
  await p.getByLabel('Search players').fill(other.slice(0,5));
  const found = p.getByRole('button', {name: other, exact: true});
  await found.waitFor({timeout:10000});
  await p.screenshot({path:W+'/p1-08-search.png'});
  await found.click();
  await p.getByLabel('Game name').fill(gameName);
  if (lostFleet) await p.getByRole('radio', {name:'The Lost Fleet'}).click();
  await p.getByRole('radio', {name:'Random'}).click();
  await p.screenshot({path:W+'/p1-09-new-game-form.png'});
  await p.getByRole('button', {name:'Launch game'}).click();
}
async function byApi() {
  const options = {factionSelectionMode: 0, turnOrderSelectionMode: 0, auction: false, rotateSectorsInSetup: false, mapShape: 1, startingVPs: 10, gameName, ...(lostFleet ? {expansion: 1} : {})};
  const made = await api('api/GaiaProject/CreateGame', {token: accessToken('p1'), method: 'POST', body: {playerIds: [userId('p2')], options, setup}});
  if (made.status !== 200 || !made.json?.slug) throw new Error('CreateGame with a setup answered '+JSON.stringify(made));
  logs.push('created with the setup of '+process.env.WALK_SETUP);
  await p.goto(APP+'/game/'+made.json.slug);
}
try {
  if (setup) await byApi(); else await byForm();
  await p.waitForURL(/\/game\/[a-z0-9-]+-[0-9]{6}$/, {timeout:15000});
  await p.getByRole('heading', {name: gameName}).waitFor({timeout:10000});
  logs.push('URL after start: '+p.url());
  await p.screenshot({path:W+'/p1-10-game-created.png'});
  const slug = p.url().split('/game/')[1]||'';
  if (!slug) throw new Error('no game page after Launch game: '+p.url());
  const bySlug = await api('api/GaiaProject/GameBySlug/'+slug, {token: accessToken('p1')});
  if (bySlug.status !== 200 || !bySlug.json?.id) throw new Error('GameBySlug/'+slug+' answered '+JSON.stringify(bySlug));
  fs.writeFileSync(W+'/game-id.txt', bySlug.json.id);
  fs.writeFileSync(W+'/game-slug.txt', slug);
  // the game read back is the one asked for: its expansion (no key for a base game), the dictated faction of each seat
  const game = bySlug.json;
  if (lostFleet ? game.expansion !== 1 : 'expansion' in game) throw new Error('the game read back has expansion '+JSON.stringify(game.expansion)+(lostFleet ? ', not 1' : ': a base game has none'));
  if (setup?.factions) {
    const seats = [userId('p1'), userId('p2')];
    const races = seats.map((id) => game.players.find((pl) => pl.id === id)?.raceId);
    if (races.some((r, i) => r !== setup.factions[i])) throw new Error('the players have the factions '+JSON.stringify(races)+', not the dictated '+JSON.stringify(setup.factions));
  }
  // the page marks a Lost Fleet game beside its title, and nothing else
  const marked = await p.getByText('Lost Fleet', {exact: true}).count() > 0;
  if (marked !== lostFleet) throw new Error(lostFleet ? 'the game page does not show "Lost Fleet"' : 'the page of a base game shows "Lost Fleet"');
  logs.push('game read back: expansion '+JSON.stringify(game.expansion)+', races '+JSON.stringify(game.players.map((pl) => pl.raceId))+', page mark '+marked);
} catch(e){ logs.push('ERROR '+e.stack); await p.screenshot({path:W+'/p1-error.png'}); }
await finish(logs, browser);
