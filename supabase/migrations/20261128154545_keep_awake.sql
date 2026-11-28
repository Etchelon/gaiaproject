-- Keep-awake: every 10 minutes the database sends one GET to an address kept in Supabase Vault, so a server that sleeps
-- when idle (Cloud Run) is woken, and the project itself sees regular activity.
--
-- The address is deliberately not in this file: it exists only once the server is deployed, and a local stack must
-- ping nothing. On a hosted project, set it once, in the SQL editor, with:
--   select vault.create_secret('https://<service address>/healthz/db', 'keep_awake_url');
-- To change it later (do not create a second secret with the same name):
--   select vault.update_secret((select id from vault.secrets where name = 'keep_awake_url'), 'https://<new address>/healthz/db');
-- To stop the pings: delete from vault.secrets where name = 'keep_awake_url';
-- With no such secret, the job does nothing and raises no error.

-- The job scheduler; Supabase keeps pg_cron in pg_catalog.
create extension if not exists pg_cron with schema pg_catalog;

-- Asynchronous HTTP requests from the database; Supabase keeps pg_net in extensions (it makes its own schema "net").
create extension if not exists pg_net with schema extensions;

-- A schema the API does not expose (supabase/config.jsonc lists only public and graphql_public), for what only the
-- database itself may call.
create schema if not exists private;

-- Sends one GET to the address in the Vault secret "keep_awake_url" when it is set and starts with http:// or https://;
-- otherwise does nothing. Not callable by API roles (and the API does not expose its schema anyway).
create or replace function private.keep_awake()
returns void
language plpgsql
security definer
set search_path = ''
as $$
declare
  address text;
begin
  select decrypted_secret into address from vault.decrypted_secrets where name = 'keep_awake_url';
  if address is null or not (address like 'https://%' or address like 'http://%') then
    return;
  end if;
  perform net.http_get(url := address);
end;
$$;

revoke execute on function private.keep_awake() from public, anon, authenticated, service_role;

-- The schedule, every 10 minutes. cron.schedule with a name replaces the job of that name, so running this again does
-- not create a second job.
select cron.schedule('keep-awake', '*/10 * * * *', 'select private.keep_awake()');
