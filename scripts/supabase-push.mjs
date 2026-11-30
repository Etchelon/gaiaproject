// Applies the migrations of supabase/migrations/ that the hosted Supabase project lacks.
// The Supabase CLI lists them and asks before applying; pass --yes to skip the question
// (needed where the terminal cannot answer, such as Claude Code's ! prompt):
//
//   pnpm supabase:push            # asks
//   pnpm supabase:push --yes      # does not ask
//   pnpm supabase:push --dry-run  # only lists them
//
// Targets the project the repository is linked to (supabase/.temp, from supabase link). A plain
// "supabase db push" without --remote targets the local stack instead.
import {run, cleanRepo} from './deploy-common.mjs';

const root = cleanRepo();
run('pnpm', ['exec', 'supabase', 'db', 'push', '--remote', ...process.argv.slice(2)], {cwd: root});
