// Rule-test coverage: runs the Rules.Test project (known bugs excluded), keeps the engine's coverage,
// compares the uncovered members with COVERAGE-EXCEPTIONS.md and lists known-bug tests that now pass.
// Exit 0: no gaps. Exit 1: ran and found gaps. Exit 2: could not run.
import { spawnSync } from "node:child_process";
import { existsSync, mkdtempSync, readFileSync, readdirSync, realpathSync, rmSync, statSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

const ROOT = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const RULES = "Backend/Test/Rules.Test";
const ENGINE_PACKAGE = "GaiaProject.Engine";
const ENGINE_DIR = "Backend/Libraries/Engine/";
const SKIPPED_DIRS = ["DataAccess/", "Commands/"];
const REASONS = ["dead", "not a rule", "known bug"];

const ENTITIES = { lt: "<", gt: ">", quot: '"', apos: "'" };

function decode(text) {
	return text
		.replace(/&#x([0-9a-fA-F]+);/g, (_, h) => String.fromCodePoint(parseInt(h, 16)))
		.replace(/&#(\d+);/g, (_, d) => String.fromCodePoint(Number(d)))
		.replace(/&(lt|gt|quot|apos);/g, (_, n) => ENTITIES[n])
		.replace(/&amp;/g, "&");
}

function attributes(text) {
	const attrs = {};
	for (const m of text.matchAll(/([\w-]+)="([^"]*)"/g)) attrs[m[1]] = decode(m[2]);
	return attrs;
}

/** Cobertura text to [{ pkg, name, file, methods: [{ name, lines: [{ number, hits, covered, valid }] }] }]. Line elements outside a method (the class-level copy) are ignored. */
export function parseCobertura(xml) {
	const classes = [];
	let pkg = "";
	let cls = null;
	let method = null;
	for (const m of xml.matchAll(/<(\/?)(package|class|method|line)\b([^>]*?)(\/?)>/g)) {
		const [, closing, tag, rest, selfClosing] = m;
		if (closing) {
			if (tag === "method") method = null;
			if (tag === "class") cls = null;
			continue;
		}
		const a = attributes(rest);
		if (tag === "package") pkg = a.name;
		else if (tag === "class") {
			cls = { pkg, name: a.name, file: a.filename, methods: [] };
			classes.push(cls);
			if (selfClosing) cls = null;
		} else if (tag === "method" && cls) {
			method = { name: a.name, lines: [] };
			cls.methods.push(method);
			if (selfClosing) method = null;
		} else if (tag === "line" && method) {
			const branch = a.branch === "True" ? /\((\d+)\/(\d+)\)/.exec(a["condition-coverage"] ?? "") : null;
			method.lines.push({
				number: Number(a.number),
				hits: Number(a.hits),
				covered: branch ? Number(branch[1]) : 0,
				valid: branch ? Number(branch[2]) : 0,
			});
		}
	}
	return classes;
}

/** The C# member a compiler-generated or accessor method belongs to. null: a compiler helper with no member of its own. */
export function memberOf(className, methodName) {
	const outer = (name) => /^<+([^<>]+)>/.exec(name)?.[1];
	const plain = (name) => name.replace(/^(get|set)_/, "");
	const fromMethod = outer(methodName);
	if (fromMethod) return plain(fromMethod);
	const last = className.slice(className.lastIndexOf(".") + 1);
	const fromClass = outer(last);
	if (fromClass) return plain(fromClass);
	if (last.startsWith("<>")) return null;
	return plain(methodName);
}

function relativeFile(filename) {
	const at = filename.replaceAll("\\", "/").lastIndexOf(ENGINE_DIR);
	return at < 0 ? filename : filename.slice(at + ENGINE_DIR.length);
}

/** Engine classes of the report, without the skipped folders: { uncovered: [{ file, member, lines, branches }], lines, branches }. */
export function collect(classes) {
	const byKey = new Map();
	const total = { lines: { covered: 0, valid: 0 }, branches: { covered: 0, valid: 0 } };
	for (const cls of classes) {
		if (cls.pkg !== ENGINE_PACKAGE) continue;
		const file = relativeFile(cls.file);
		if (SKIPPED_DIRS.some((d) => file.startsWith(d))) continue;
		for (const method of cls.methods) {
			const member = memberOf(cls.name, method.name);
			if (member === null) continue;
			const key = file + "|" + member;
			if (!byKey.has(key)) byKey.set(key, { file, member, lines: new Set(), branches: 0 });
			const entry = byKey.get(key);
			for (const line of method.lines) {
				total.lines.valid++;
				if (line.hits > 0) total.lines.covered++;
				else entry.lines.add(line.number);
				total.branches.valid += line.valid;
				total.branches.covered += line.covered;
				entry.branches += line.valid - line.covered;
			}
		}
	}
	const uncovered = [...byKey.values()]
		.filter((e) => e.lines.size > 0 || e.branches > 0)
		.map((e) => ({ file: e.file, member: e.member, lines: e.lines.size, branches: e.branches }))
		.sort((x, y) => x.file.localeCompare(y.file) || x.member.localeCompare(y.member));
	return { uncovered, lines: total.lines, branches: total.branches };
}

function tableRows(markdown) {
	return markdown
		.split(/\r?\n/)
		.filter((l) => l.trimStart().startsWith("|"))
		.map((l) => l.trim().replace(/^\||\|$/g, "").split("|").map((c) => c.trim()))
		.filter((cells) => !cells.every((c) => /^:?-+:?$/.test(c)));
}

/** COVERAGE-EXCEPTIONS.md to [{ file, member, reason, note }]; throws on a row without a valid reason. */
export function parseExceptions(markdown) {
	return tableRows(markdown)
		.filter((cells) => cells[0] !== "File")
		.map((cells) => {
			const [file, member, reason, note = ""] = cells;
			if (!file || !member || !REASONS.includes(reason)) {
				throw new Error(`bad exceptions row (reason must be one of ${REASONS.join(", ")}): | ${cells.join(" | ")} |`);
			}
			return { file, member, reason, note };
		});
}

/** unlisted: uncovered members without an exception. nowCovered: exceptions whose member has no uncovered line or branch left. */
export function compare(uncovered, exceptions) {
	const same = (a, b) => a.file === b.file && a.member === b.member;
	return {
		unlisted: uncovered.filter((u) => !exceptions.some((e) => same(e, u))),
		nowCovered: exceptions.filter((e) => !uncovered.some((u) => same(e, u))),
	};
}

/** Names of the tests that passed in a TRX file. */
export function passedTests(trx) {
	return [...trx.matchAll(/<UnitTestResult\b([^>]*)>/g)]
		.map((m) => attributes(m[1]))
		.filter((a) => a.outcome === "Passed")
		.map((a) => a.testName);
}

/** Rows of CHECKLIST.md whose Status is todo. */
export function countTodo(markdown) {
	return tableRows(markdown).filter((cells) => cells.length >= 4 && cells[3] === "todo").length;
}

class CannotRun extends Error {}

function dotnetTest(args, resultsDir) {
	const run = spawnSync("dotnet", ["test", RULES, ...args, "--results-directory", resultsDir], {
		cwd: ROOT,
		encoding: "utf8",
		maxBuffer: 256 * 1024 * 1024,
	});
	if (run.error) throw new CannotRun(`dotnet could not start: ${run.error.message}`);
	return run;
}

function newest(dir, suffix) {
	const found = [];
	const walk = (d) => {
		for (const name of readdirSync(d)) {
			const p = join(d, name);
			if (statSync(p).isDirectory()) walk(p);
			else if (name.endsWith(suffix)) found.push({ p, t: statSync(p).mtimeMs });
		}
	};
	walk(dir);
	return found.sort((a, b) => b.t - a.t)[0]?.p;
}

function section(title, items) {
	console.log(`\n${title} (${items.length})`);
	for (const i of items) console.log("  " + i);
}

const pct = (x) => (x.valid === 0 ? "n/a" : ((100 * x.covered) / x.valid).toFixed(1) + "%");

function main() {
	const tmp = mkdtempSync(join(tmpdir(), "rules-coverage-"));
	try {
		const exceptionsPath = join(ROOT, RULES, "COVERAGE-EXCEPTIONS.md");
		let exceptions;
		try {
			exceptions = parseExceptions(readFileSync(exceptionsPath, "utf8"));
		} catch (e) {
			throw new CannotRun(`cannot read ${exceptionsPath}: ${e.message}`);
		}

		const cover = dotnetTest(["--filter", "Status!=KnownBug", "--collect", "Code Coverage;Format=cobertura"], join(tmp, "cover"));
		if (cover.status !== 0) throw new CannotRun("dotnet test (coverage run) failed:\n" + (cover.stdout + cover.stderr).split("\n").slice(-40).join("\n"));
		const report = newest(join(tmp, "cover"), ".cobertura.xml");
		if (!report) throw new CannotRun("the coverage run produced no *.cobertura.xml");
		const { uncovered, lines, branches } = collect(parseCobertura(readFileSync(report, "utf8")));
		const { unlisted, nowCovered } = compare(uncovered, exceptions);

		const bugs = dotnetTest(["--filter", "Status=KnownBug", "--logger", "trx;LogFileName=known-bugs.trx"], join(tmp, "bugs"));
		const trx = newest(join(tmp, "bugs"), ".trx");
		let passing = [];
		if (trx) passing = passedTests(readFileSync(trx, "utf8"));
		else if (!/No test matches|no test is available/i.test(bugs.stdout + bugs.stderr)) {
			throw new CannotRun("dotnet test (known-bug run) failed:\n" + (bugs.stdout + bugs.stderr).split("\n").slice(-40).join("\n"));
		}

		const checklist = join(ROOT, RULES, "CHECKLIST.md");
		const todo = existsSync(checklist) ? countTodo(readFileSync(checklist, "utf8")) : 0;

		console.log(`Engine line coverage:   ${pct(lines)} (${lines.covered}/${lines.valid})`);
		console.log(`Engine branch coverage: ${pct(branches)} (${branches.covered}/${branches.valid})`);
		section("Uncovered members not in COVERAGE-EXCEPTIONS.md", unlisted.map((u) => `${u.file} :: ${u.member} (${u.lines} lines, ${u.branches} branches)`));
		section("Listed members that are now fully covered", nowCovered.map((e) => `${e.file} :: ${e.member} (${e.reason})`));
		section("Known-bug tests that pass", passing);
		console.log(`\nChecklist rows still todo: ${todo}`);
		return unlisted.length === 0 && nowCovered.length === 0 && passing.length === 0 && todo === 0 ? 0 : 1;
	} finally {
		rmSync(tmp, { recursive: true, force: true });
	}
}

// Run as a script (not imported by the tests): compare real paths, so a symlinked path to this file still counts
if (process.argv[1] && import.meta.url === pathToFileURL(realpathSync(process.argv[1])).href) {
	try {
		process.exitCode = main();
	} catch (e) {
		console.error("rules-coverage: " + (e instanceof CannotRun ? e.message : e.stack));
		process.exitCode = 2;
	}
}
