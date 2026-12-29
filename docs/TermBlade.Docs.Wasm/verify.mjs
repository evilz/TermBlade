import assert from "node:assert/strict";
import { createReadStream, existsSync, mkdirSync, readFileSync } from "node:fs";
import { createServer } from "node:http";
import { extname, resolve, sep } from "node:path";
import { chromium } from "playwright-core";

const root = resolve("obj/site/wwwroot");
assert(existsSync(resolve(root, "index.html")), "Publish the Release site to obj/site first");
const types = { ".wasm": "application/wasm", ".js": "text/javascript", ".css": "text/css",
  ".json": "application/json", ".html": "text/html", ".png": "image/png", ".svg": "image/svg+xml" };

const server = createServer((request, response) => {
  const name = new URL(request.url, "http://localhost").pathname;
  const wasm = name.startsWith("/docs/wasm/");
  const docs = !wasm && name.startsWith("/docs/");
  const directory = docs ? resolve("..") : root;
  const prefix = docs ? "/docs" : "";
  const path = name.slice(wasm ? "/docs/wasm".length : prefix.length);
  const file = resolve(directory, "." + (path === "/" ? "/index.html" : path));
  if (!file.startsWith(directory + sep) || !existsSync(file) || !extname(file)) {
    response.writeHead(404).end();
    return;
  }
  response.setHeader("Content-Type", types[extname(file)] ?? "application/octet-stream");
  if (wasm && path === "/") {
    response.end(readFileSync(file, "utf8").replace('<base href="/"', '<base href="/docs/wasm/"'));
    return;
  }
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
  const waitFor = async text => {
    try { await rows.filter({ hasText: text }).waitFor({ timeout: 15000 }); }
    catch (error) {
      console.error(errors, (await page.locator("body").innerText()).slice(0, 1300));
      throw error;
    }
  };
  await page.goto(base);
  await waitFor("help");
  if (process.argv.includes("--workshop")) await page.screenshot({path: "../assets/workshop/shell.png"});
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

  const workshop = process.argv.includes("--workshop");
  const save = async name => {
    if (!workshop) return;
    mkdirSync("../assets/workshop", { recursive: true });
    await page.screenshot({ path: "../assets/workshop/" + name + ".png" });
  };
  const press = async key => page.keyboard.press(key);
  await page.keyboard.type("run todo");
  await press("Enter");
  await waitFor("Review the pull request");
  await save("todo");
  await press("a");
  await page.keyboard.type("Ship the guide");
  await press("Enter");
  await waitFor("Ship the guide");
  await press("p");
  await press("Space");
  await waitFor("2/5 complete");
  await press("x");
  await waitFor("Deleted.");
  await press("u");
  await waitFor("Last change undone.");
  await press("/");
  await page.keyboard.type("guide");
  await press("Enter");
  await waitFor("1 match");
  await save("search");
  await page.setViewportSize({ width: 380, height: 360 });
  await waitFor("Ship the guide");
  await press("c");
  await waitFor("5 matches");
  await press("Control+c");
  await waitFor("run dashboard");
  await page.setViewportSize({ width: 540, height: 390 });
  await page.keyboard.type("run dashboard");
  await press("Enter");
  await waitFor("Selected: Build");
  await press("ArrowDown");
  await waitFor("Selected: Test");
  await save("dashboard");
  await page.goto(base + "/?app=starter");
  await waitFor("Available tasks");
  await save("starter");
  await page.goto(base + "/?app=todo");
  await waitFor("TASKS");
  await page.locator(".xterm-screen").click();
  await press("ArrowDown");
  await press("e");
  await waitFor("Edit > Write the release notes");
  await press("Escape");
  await press("f");
  await waitFor("Open  ·");
  await press("Control+c");
  await waitFor("run dashboard");
  await page.keyboard.type("run Slider");
  await press("Enter");
  await page.locator("h1").filter({ hasText: "Slider" }).waitFor();
  await press("ArrowRight");
  await press("Control+c");
  await waitFor("run dashboard");
  console.log("Verified live Razor applications, resize and shell return");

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
  await page.setViewportSize({ width: 1280, height: 900 });
  const embedded = page.frameLocator(".lab iframe").locator(".xterm-rows");
  const checkFrame = async text => {
    try { await embedded.filter({ hasText: text }).waitFor({ timeout: 15000 }); }
    catch (error) {
      console.error(errors, await page.locator(".lab-info").textContent());
      throw error;
    }
  };
  await page.goto(base + "/docs/components.html#text");
  const demo = page.frameLocator(".component-preview-frame").locator(".xterm-rows");
  await page.locator("#text .run-preview").click();
  await demo.filter({ hasText: "Strikethrough" }).waitFor();
  await page.locator("#table .run-preview").click();
  await demo.filter({ hasText: "Package" }).waitFor();
  assert.equal(await page.locator(".component-preview-frame").count(), 1);
  await page.locator("#table .run-preview").click();
  assert.equal(await page.locator(".component-preview-frame").count(), 0);
  await page.locator("#table .terminal-body code").waitFor();
  await page.goto(base + "/docs/learn.html");
  await checkFrame("TASKS");
  await page.getByLabel("New task title").fill("Ship the guide");
  await page.getByRole("button", { name: "+ Add task" }).click();
  await checkFrame("Ship the guide");
  await page.locator(".lab").getByRole("button", { name: "Done" }).click();
  await checkFrame("2/5 complete");
  if (workshop) await page.screenshot({path: "obj/workshop-desktop.png", scale: "css"});
  await page.locator(".lab [data-stage=dashboard]").click();
  await checkFrame("Selected: Build");
  await page.getByRole("button", {name: "Move down"}).click();
  await checkFrame("Selected: Test");
  await page.goto(base + "/docs/guides.html");
  await checkFrame("TASKS");
  for (const [recipe, result] of Object.entries({
    add: "2/5 complete", edit: "release notes!", filter: "1 match", undo: "Last change undone", empty: "No matches"
  })) {
    await page.locator('[data-replay="' + recipe + '"]').click();
    await checkFrame(result);
  }
  await page.setViewportSize({ width: 375, height: 790 });
  for (const path of ["index.html", "examples.html", "learn.html"]) {
    await page.goto(base + "/docs/" + path);
    await checkFrame("TASKS");
    assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), "Horizontal overflow on " + path);
  }
  if (workshop) await page.screenshot({path: "obj/workshop-mobile.png", scale: "css"});
  console.log("Verified tutorial, form, touch controls and all guide replays");
  assert.deepEqual(errors, []);
} finally {
  await browser.close();
  server.close();
}
