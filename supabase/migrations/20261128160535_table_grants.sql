-- Table rights for the API roles, spelled out. A hosted project does not hand them out for new tables (the local stack
-- still does, which hid this until the first real deploy: "permission denied for table games"). Row level security
-- then narrows what each role may do.

-- The game server (it uses the secret key, so it acts as service_role) reads and writes every table.
grant select, insert, update, delete on public.profiles, public.games, public.initial_game_states, public.game_notes to service_role;

-- A signed-in user reads and saves their own profile through the website (the "own row" policies decide which row).
grant select, insert, update on public.profiles to authenticated;

-- Signed-out visitors get nothing: every read they see comes from the game server.
