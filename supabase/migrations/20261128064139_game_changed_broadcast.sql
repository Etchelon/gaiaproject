-- Live updates: the database announces "this game changed" on the private Realtime channel game:<id>.
-- Event "changed", payload {"gameId": "<id>"}; nothing else travels (each viewer fetches its own view).

-- Sends the announcement; realtime.send catches its own errors, so a failed announcement never fails the save.
create function public.announce_game_changed()
returns trigger
language plpgsql
security invoker
set search_path = ''
as $$
begin
  perform realtime.send(jsonb_build_object('gameId', new.id), 'changed', 'game:' || new.id, true);
  return new;
end;
$$;

revoke execute on function public.announce_game_changed() from public, anon, authenticated;

-- After every saved action or rollback (not on create or delete).
create trigger games_announce_changed
after update on public.games
for each row execute function public.announce_game_changed();

-- A signed-in user may receive on a game's topic; signed-out people may not.
create policy "signed-in users receive on game topics"
on realtime.messages for select
to authenticated
using (realtime.topic() like 'game:%');

-- A signed-in user may say "I am here" (presence) on a game's topic; no policy lets a client send a broadcast,
-- so only the database can say "changed".
create policy "signed-in users track presence on game topics"
on realtime.messages for insert
to authenticated
with check (realtime.topic() like 'game:%' and extension = 'presence');
