import {spawnSync} from 'node:child_process';

// Runs a command in the terminal, its output shown as it comes; stops the script when it fails.
export function run(cmd, args, opts = {}) {
	const r = spawnSync(cmd, args, {stdio: 'inherit', ...opts});
	if (r.error) { console.error(`${cmd}: ${r.error.message}`); process.exit(1); }
	if (r.status !== 0) process.exit(r.status ?? 1);
}

// Reads a command's output, or null when the command fails.
export function read(cmd, args, opts = {}) {
	const r = spawnSync(cmd, args, {encoding: 'utf8', ...opts});
	return r.status === 0 ? r.stdout.trimEnd() : null;
}

// The repository root, after checking nothing is uncommitted (.omc/ is tool state, never committed):
// what goes up must be a commit, so the deploy can be traced back to it.
export function cleanRepo() {
	const root = read('git', ['rev-parse', '--show-toplevel']);
	if (!root) { console.error('Not inside the repository.'); process.exit(1); }
	const dirty = read('git', ['status', '--porcelain'], {cwd: root})
		.split('\n').filter(l => l && !l.startsWith('?? .omc/'));
	if (dirty.length) {
		console.error('Uncommitted changes; commit them or set them aside first:\n' + dirty.join('\n'));
		process.exit(1);
	}
	const head = read('git', ['log', '-1', '--format=%h %s'], {cwd: root});
	const branch = read('git', ['branch', '--show-current'], {cwd: root});
	console.log(`From ${branch || '(no branch)'} at ${head}`);
	return root;
}
