-- Which game a row holds: the base game or The Lost Fleet. A copy of Options.Expansion in the document, kept for
-- queries (statistics); the game server writes it with every save. No index: two values, and nothing reads it yet.
alter table public.games
  add column expansion text not null default 'none'
  constraint games_expansion_check check (expansion in ('none', 'lost_fleet'));
