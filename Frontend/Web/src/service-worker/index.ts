import { self } from '$app/service-worker';

// Present because some browsers want a service worker before they offer to install the site, and deliberately
// minimal: the site is online only. It caches nothing and never answers a page or a data request from a cache; a page
// asked for without a network gets a plain page saying so.

const OFFLINE_PAGE = `<!doctype html>
<html lang="en">
	<head>
		<meta charset="utf-8" />
		<meta name="viewport" content="width=device-width, initial-scale=1" />
		<meta name="color-scheme" content="light dark" />
		<title>Offline · Gaia Project Online</title>
	</head>
	<body style="font-family: sans-serif; padding: 2rem">
		<h1>You are offline</h1>
		<p>Gaia Project Online needs a connection. Reconnect, then <a href="">try again</a>.</p>
	</body>
</html>`;

self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', (event) => event.waitUntil(self.clients.claim()));

self.addEventListener('fetch', (event) => {
	if (event.request.mode !== 'navigate') return;
	event.respondWith(
		fetch(event.request).catch(
			() => new Response(OFFLINE_PAGE, { status: 503, headers: { 'content-type': 'text/html; charset=utf-8' } })
		)
	);
});
