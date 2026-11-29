// Deploys the C# server (Backend/) to the Cloud Run service, then checks it reads the database.
// Only a new image goes up: the service keeps its settings (environment variables, the secret key, scaling),
// which the README's first-time steps set. Needs gcloud, signed in with access to the project (gcloud auth login).
//
//   pnpm server:deploy
import {run, read, cleanRepo} from './deploy-common.mjs';

const PROJECT = 'gaiaproject-o6cqq';
const REGION = 'europe-west1';
const SERVICE = 'gaiaproject-server';

if (read('gcloud', ['--version']) === null) {
	console.error('gcloud is not installed: see "Deploying the server to Google Cloud Run" in README.md.');
	process.exit(1);
}
const root = cleanRepo();

// --source Backend: Google Cloud Build builds Backend/Dockerfile with Backend/ as the context
run('gcloud', ['run', 'deploy', SERVICE, '--source', 'Backend', '--project', PROJECT, '--region', REGION, '--quiet'], {cwd: root});

const url = read('gcloud', ['run', 'services', 'describe', SERVICE, '--project', PROJECT, '--region', REGION, '--format=value(status.url)']);
if (!url) { console.error('Deployed, but the service address could not be read.'); process.exit(1); }

// /healthz/db answers 200 after one real read of the database (/healthz is swallowed by Cloud Run).
// A new instance can take a few seconds to start, so a few tries.
for (let attempt = 1; attempt <= 5; attempt++) {
	try {
		const res = await fetch(url + '/healthz/db');
		if (res.ok) { console.log(`${url}/healthz/db: ${res.status}. The server is live.`); process.exit(0); }
		console.log(`${url}/healthz/db: ${res.status} (try ${attempt} of 5)`);
	} catch (e) {
		console.log(`${url}/healthz/db: ${e.message} (try ${attempt} of 5)`);
	}
	await new Promise(r => setTimeout(r, 3000));
}
console.error(`The server does not read the database. Its log: gcloud run services logs read ${SERVICE} --project ${PROJECT} --region ${REGION} --limit 50`);
process.exit(1);
