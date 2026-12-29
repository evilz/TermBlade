// Each page keeps at most one running Blazor application.
const lab = document.querySelector(".lab");
const screen = lab.querySelector(".lab-screen");
const still = screen.querySelector("img");
const note = lab.querySelector(".lab-info");
screen.insertAdjacentHTML("beforebegin", `
  <fieldset class="lab-choices" aria-label="Launch a fresh demo">
        <button data-stage="starter">First frame</button><button data-stage="dashboard">Select</button><button data-stage="todo" aria-pressed="true">Tasks</button><button data-stage="shell">Shell</button>
      </fieldset>`);
screen.insertAdjacentHTML("afterend", `
  <div class="lab-tools" hidden>
        <fieldset class="lab-keys" aria-label="Send a key to the application">
          <button data-key="up" aria-label="Move up">↑</button><button data-key="down" aria-label="Move down">↓</button>
          <button data-key="space">Done</button><button data-key="p">Pin</button><button data-key="f">Filter</button>
          <button data-key="x">Delete</button><button data-key="u">Undo</button><button data-key="c">Clear filter</button>
        </fieldset>
        <form class="lab-add"><input aria-label="New task title" maxlength="80" placeholder="New task title" required /><button type="submit">+ Add task</button></form>
      </div>`);
const tools = lab.querySelector(".lab-tools");
const open = lab.querySelector(".open-lab");
const keys = { up: "\x1b[A", down: "\x1b[B", space: " " };
const captions = {
  starter: "First frame with a title and one task inside a border.",
  dashboard: "Keyboard selector with Test selected and the updated footer.",
  todo: still.alt,
  shell: "TermBlade command prompt with the list of applications."
};
const hints = {
  starter: "This stage only draws a frame. Choose Select to add keyboard input.",
  dashboard: "Click inside the terminal and press ↑ or ↓. Watch the footer update.",
  todo: "Click the terminal to type. Press a to add, e to edit or / to search. Enter saves and Esc cancels. Switching demos resets the list.",
  shell: "Click inside and type run todo, run Slider or components. This prompt runs bundled Razor apps only."
};
const recipes = {
  add: "aShip the guide\rp ",
  edit: "\x1b[Be!\r",
  filter: "f/test\r",
  undo: "xu",
  empty: "/missing\r"
};
let frame, stage, timeout, replay;

function send(text) {
  frame?.contentWindow?.postMessage({ type: "termblade:keys", keys: text }, location.origin);
}

function start(name, recipe) {
  clearTimeout(timeout);
  frame?.remove();
  stage = name;
  replay = recipe;
  still.src = "assets/workshop/" + name + ".png";
  still.alt = captions[name];
  still.hidden = false;
  tools.hidden = true;
  note.textContent = "Starting .NET in your browser…";
  open.href = name === "shell" ? "wasm/" : "wasm/?app=" + name;
  lab.querySelectorAll("[data-stage]").forEach(b => b.setAttribute("aria-pressed", String(b.dataset.stage === stage)));
  frame = document.createElement("iframe");
  frame.title = "TermBlade interactive terminal · " + name;
  frame.src = open.href;
  frame.style.visibility = "hidden";
  screen.append(frame);
  timeout = setTimeout(() => {
    note.textContent = "Showing a screenshot while the terminal is unavailable. Select a demo to retry.";
  }, 16000);
}

window.addEventListener("message", event => {
  if (event.origin !== location.origin || event.source !== frame?.contentWindow) return;
  if (event.data?.type === "termblade:ready") {
    clearTimeout(timeout);
    frame.style.visibility = "visible";
    still.hidden = true;
    if (replay) send(recipes[replay]);
  } else if (event.data?.type === "termblade:app") {
    stage = event.data.name;
    open.href = stage === "shell" ? "wasm/" : "wasm/?app=" + encodeURIComponent(stage);
  } else return;
  note.textContent = hints[stage] || "Try the arrow keys. Press Ctrl+C to return to the shell.";
  tools.hidden = !["todo", "dashboard"].includes(stage);
  for (const button of tools.querySelectorAll("button[data-key]"))
    button.hidden = stage !== "todo" && !["up", "down"].includes(button.dataset.key);
  lab.querySelector("form").hidden = stage !== "todo";
  lab.querySelectorAll("[data-stage]").forEach(b => b.setAttribute("aria-pressed", String(b.dataset.stage === stage)));
});
document.querySelectorAll("[data-stage]").forEach(button => button.addEventListener("click", () => {
  start(button.dataset.stage, button.dataset.replay);
  if (!lab.contains(button)) lab.scrollIntoView({ block: "nearest" });
}));
tools.querySelectorAll("button[data-key]").forEach(button => button.addEventListener("click", () =>
  send(keys[button.dataset.key] ?? button.dataset.key)));
lab.querySelector("form").addEventListener("submit", event => {
  event.preventDefault();
  const field = event.target.querySelector("input");
  const title = field.value.replace(/[\x00-\x1f\x7f]/g, "").trim();
  if (!title) return;
  send("\x1b");
  send("a" + title + "\r");
  field.value = "";
});
if (location.protocol !== "file:" && typeof WebAssembly !== "undefined") start("todo");
