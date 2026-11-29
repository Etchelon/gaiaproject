alter table public.games add column slug text not null;

create unique index games_slug_key on public.games (slug);
