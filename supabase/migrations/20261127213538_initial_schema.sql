create table public.profiles (
  id uuid primary key references auth.users (id) on delete cascade,
  username text not null check (char_length(btrim(username)) > 0),
  first_name text,
  middle_name text,
  last_name text,
  avatar_url text,
  birthdate date,
  created_at timestamptz not null default now(),
  updated_at timestamptz not null default now()
);

create unique index profiles_username_key on public.profiles (lower(btrim(username)));

create function public.set_updated_at() returns trigger
language plpgsql
set search_path = ''
as $$
begin
  new.updated_at = now();
  return new;
end;
$$;

create trigger profiles_set_updated_at
  before update on public.profiles
  for each row execute function public.set_updated_at();

create table public.games (
  id text primary key,
  name text not null,
  created_by uuid not null references public.profiles (id),
  created timestamptz not null,
  ended timestamptz,
  player_ids uuid[] not null,
  state jsonb not null
);

create index games_player_ids_idx on public.games using gin (player_ids);
create index games_created_idx on public.games (created desc);

create table public.initial_game_states (
  game_id text primary key references public.games (id) on delete cascade,
  state jsonb
);

create table public.game_notes (
  game_id text not null references public.games (id) on delete cascade,
  user_id uuid not null references public.profiles (id),
  notes text,
  primary key (game_id, user_id)
);

alter table public.profiles enable row level security;
alter table public.games enable row level security;
alter table public.initial_game_states enable row level security;
alter table public.game_notes enable row level security;

create policy "profiles_select_own" on public.profiles
  for select to authenticated using ((select auth.uid()) = id);

create policy "profiles_insert_own" on public.profiles
  for insert to authenticated with check ((select auth.uid()) = id);

create policy "profiles_update_own" on public.profiles
  for update to authenticated
  using ((select auth.uid()) = id) with check ((select auth.uid()) = id);
