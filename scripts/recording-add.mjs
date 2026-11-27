// Copies a game recorded by the development recorder (.recordings/, see Backend/Endpoint/Recording) into the replay
// test's recordings, gzipped. Usage: npm run recording:add -- <game id> <name>
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import zlib from "node:zlib";

const [gameId, name] = process.argv.slice(2);
if (!gameId || !name) {
  console.error("recording:add: usage: npm run recording:add -- <game id> <name>");
  process.exit(2);
}
const root = fileURLToPath(new URL("..", import.meta.url));
const source = path.join(root, ".recordings", gameId + ".jsonl");
const target = path.join(root, "Backend/Test/Endpoint.Test/Recordings", name + ".jsonl.gz");
if (!fs.existsSync(source)) {
  console.error("recording:add: no recording " + source + " (games are recorded by the API run in Development)");
  process.exit(1);
}
if (fs.existsSync(target)) {
  console.error("recording:add: " + target + " exists already; choose another name");
  process.exit(1);
}
const text = fs.readFileSync(source);
fs.mkdirSync(path.dirname(target), { recursive: true });
fs.writeFileSync(target, zlib.gzipSync(text, { level: 9 }), { flag: "wx" });
const lines = text.toString("utf8").split("\n").filter((l) => l.length > 0).length;
console.log("recording:add: " + path.relative(root, target) + " (" + lines + " lines, " + fs.statSync(target).size + " bytes)");
