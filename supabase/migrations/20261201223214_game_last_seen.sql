-- The last move of a game each player has seen on the website: the next visit animates what came after it.
-- Read and written by the game server only (service_role); a row follows its game and is kept when the game ends.
create table public.game_last_seen (
  game_id text not null references public.games (id) on delete cascade,
  user_id uuid not null references public.profiles (id),
  action_id int not null,
  updated_at timestamptz not null default now(),
  primary key (game_id, user_id)
);

alter table public.game_last_seen enable row level security;

grant select, insert, update, delete on public.game_last_seen to service_role;
