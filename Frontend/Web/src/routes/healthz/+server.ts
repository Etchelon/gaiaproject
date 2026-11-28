import type { RequestHandler } from './$types';

// For hosts that check the website is up: answers without calling Supabase or the C# server.
export const GET: RequestHandler = () => new Response('ok', { headers: { 'content-type': 'text/plain', 'cache-control': 'no-store' } });
