import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { test } from "node:test";
import { collect, compare, countTodo, memberOf, parseCobertura, parseExceptions, passedTests } from "./rules-coverage.mjs";

const fixture = (name) => readFileSync(new URL("./fixtures/rules-coverage/" + name, import.meta.url), "utf8");
const classes = parseCobertura(fixture("coverage.cobertura.xml"));
const exceptions = parseExceptions(fixture("COVERAGE-EXCEPTIONS.md"));

test("parseCobertura decodes entities in class and method names", () => {
	const names = classes.map((c) => c.name);
	assert.ok(names.includes("GaiaProject.Engine.Logic.GameManager.<HandleAction>d__15"));
	assert.ok(names.includes("GaiaProject.Engine.Logic.GameManager.<>c__DisplayClass20_0"));
	const closure = classes.find((c) => c.name.endsWith("<>c__DisplayClass20_0"));
	assert.ok(closure.methods.some((m) => m.name === "<PerformUpkeep>g__GotoActions|0"));
	assert.ok(closure.methods.some((m) => m.name === "<PerformUpkeep>b__8"));
});

test("memberOf attributes compiler-generated members to their source member", () => {
	assert.equal(memberOf("GaiaProject.Engine.Logic.GameManager.<HandleAction>d__15", "MoveNext"), "HandleAction");
	assert.equal(memberOf("GaiaProject.Engine.Logic.GameManager.<>c__DisplayClass20_0", "<PerformUpkeep>g__GotoActions|0"), "PerformUpkeep");
	assert.equal(memberOf("GaiaProject.Engine.Logic.GameManager.<>c__DisplayClass20_0", "<PerformUpkeep>b__8"), "PerformUpkeep");
	assert.equal(memberOf("GaiaProject.Engine.Logic.GameManager", "get_ActivePlayerId"), "ActivePlayerId");
	assert.equal(memberOf("GaiaProject.Engine.Logic.GameManager", "HandleAction"), "HandleAction");
	assert.equal(memberOf("GaiaProject.Engine.Logic.GameManager", ".ctor"), ".ctor");
	assert.equal(memberOf("GaiaProject.Engine.Logic.GameManager.<>c", ".cctor"), null);
});

test("compare reports unlisted uncovered members and listed members now covered", () => {
	const { uncovered } = collect(classes);
	const { unlisted, nowCovered } = compare(uncovered, exceptions);
	assert.deepEqual(
		unlisted.map((u) => u.file + " :: " + u.member),
		[
			"Logic/Board/Map/MapService.cs :: CreateMap",
			"Logic/GameManager.cs :: .ctor",
			"Logic/GameManager.cs :: GetActionHandler",
			"Logic/GameManager.cs :: GetHandlerType",
			"Logic/GameManager.cs :: HandleAction",
			"Logic/GameManager.cs :: HydrateActionId",
			"Logic/GameManager.cs :: PerformFinalScoring",
			"Logic/GameManager.cs :: PerformUpkeep",
			"Logic/GameManager.cs :: RandomizePlayersOrder",
			"Logic/GameManager.cs :: RandomizeRaces",
			"Logic/GameManager.cs :: UpdateFinalScorings",
			"Logic/GameManager.cs :: ValidateCreateGameCommand",
		],
	);
	assert.deepEqual(
		nowCovered.map((e) => e.file + " :: " + e.member),
		["Model/Players/Income.cs :: SourceType"],
	);
});

test("collect drops DataAccess classes and counts partly covered branches", () => {
	const { uncovered } = collect(classes);
	assert.equal(uncovered.some((u) => u.file.startsWith("DataAccess/")), false);
	const map = uncovered.find((u) => u.member === "CreateMap");
	assert.equal(map.lines, 0);
	assert.ok(map.branches > 0);
});

test("parseExceptions refuses a row without a valid reason", () => {
	assert.throws(() => parseExceptions("| File | Member | Reason | Note |\n|---|---|---|---|\n| A.cs | M | whatever | |\n"));
});

test("passedTests and countTodo read TRX and checklist text", () => {
	const trx = '<TestRun><Results><UnitTestResult testName="A" outcome="Passed" /><UnitTestResult testName="B" outcome="Failed" /></Results></TestRun>';
	assert.deepEqual(passedTests(trx), ["A"]);
	assert.equal(countTodo("| Id | Rule | Source | Status |\n|----|----|----|----|\n| X-01 | r | p | todo |\n| X-02 | r | p | tested |\n"), 1);
});
