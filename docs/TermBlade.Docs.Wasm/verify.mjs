import assert from "node:assert/strict";
import { createReadStream, existsSync, mkdirSync, readFileSync } from "node:fs";
import { createServer } from "node:http";
import { extname, resolve, sep } from "node:path";
import { chromium } from "playwright-core";

const root = resolve("obj/site/wwwroot");
assert(existsSync(resolve(root, "index.html")), "Publish the Release site to obj/site first");
const types = { ".wasm": "application/wasm", ".js": "text/javascript", ".css": "text/css",
  ".json": "application/json", ".html": "text/html", ".png": "image/png" };

const server = createServer((request, response) => {
  const name = new URL(request.url, "http://localhost").pathname;
  const file = resolve(root, "." + (name === "/" ? "/index.html" : name));
  if (!file.startsWith(root + sep) || !existsSync(file) || !extname(file)) {
    response.writeHead(404).end();
    return;
  }
  response.setHeader("Content-Type", types[extname(file)] ?? "application/octet-stream");
  createReadStream(file).on("error", () => response.destroy()).pipe(response);
});

const browser = await chromium.launch({ executablePath: process.env.CHROME_BIN });
try {
  await new Promise(done => server.listen(0, "127.0.0.1", done));
  const base = "http://127.0.0.1:" + server.address().port;
  const page = await browser.newPage({ viewport: { width: 540, height: 390 }, deviceScaleFactor: 2 });
  const errors = [];
  page.on("pageerror", error => errors.push(error.message));
  page.on("console", event => { if (event.type() === "error") errors.push(event.text()); });
  const rows = page.locator(".xterm-rows");
  const waitFor = text => rows.filter({ hasText: text }).waitFor({ timeout: 15000 });
  await page.goto(base);
  await waitFor("help");
  await page.keyboard.type("discard");
  await page.keyboard.press("Control+c");
  await waitFor("^C");
  await page.keyboard.type("hex");
  await page.keyboard.press("Backspace");
  await page.keyboard.press("ArrowLeft");
  await page.keyboard.type("lp");
  await page.keyboard.press("Enter");
  await waitFor("Available Commands");
  await page.keyboard.type("no_such_demo");
  await page.keyboard.press("Enter");
  await waitFor("Unknown command");

  const capture = process.argv.includes("--capture");
  const output = "../assets/components";
  if (capture) mkdirSync(output, { recursive: true });
  const catalog = readFileSync("../components.html", "utf8");
  const names = [...catalog.matchAll(/Demo Source <small>\((\w+)Demo\.razor\)/g)].map(match => match[1]);
  assert(names.includes("Table") && names.includes("Text"));
  for (const name of capture ? names : ["Table", "Text", "BarChart", "Button"]) {
    await page.goto(base + "/?preview=" + encodeURIComponent(name));
    const markers = { Table: "Package", Text: "Strikethrough" };
    await waitFor(markers[name] ?? /\S/);
    const content = await rows.textContent();
    assert(!content.includes("Unknown preview"), name);
    if (name === "Table") assert(content.includes("TermBlade.Core"));
    if (capture) await page.screenshot({ path: output + "/" + name + ".png" });
    console.log("Verified", name);
  }
  assert.deepEqual(errors, []);
} finally {
  await browser.close();
  server.close();
}
