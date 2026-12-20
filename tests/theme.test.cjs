const test = require("node:test");
const assert = require("node:assert/strict");
const vm = require("node:vm");
const fs = require("node:fs");
const script = fs.readFileSync(require.resolve("../src/Overtime.Web/wwwroot/js/theme-init.js"), "utf8");

function fixture(saved, blocked = false) {
  const root = { dataset: {} };
  const system = Object.assign(new EventTarget(), { matches: true });
  const window = Object.assign(new EventTarget(), { matchMedia: () => system });
  const document = Object.assign(new EventTarget(), {
    documentElement: root,
    closest: selector => selector === "[data-theme-toggle]"
  });
  let reconcile;
  const context = vm.createContext({
    document, window,
    MutationObserver: class {
      constructor(callback) { reconcile = callback; }
      observe() {}
    },
    localStorage: {
      getItem() { if (blocked) throw Error(); return saved; },
      setItem(key, value) {
        if (blocked) throw Error();
        assert.equal(key, "overtime_theme");
        saved = value;
      }
    }
  });
  const run = () => vm.runInContext(script, context);
  run();
  return {
    root, system, window, run, reconcile,
    click: () => document.dispatchEvent(new Event("click")),
    saved: () => saved,
    saveElsewhere(value) { saved = value; },
    theme: () => root.dataset.theme
  };
}

test("system preference applies until the first manual selection", () => {
  const f = fixture("invalid");
  assert.equal(f.theme(), "dark");
  f.system.matches = false;
  f.system.dispatchEvent(new Event("change"));
  assert.equal(f.theme(), "light");
  f.click();
  assert.equal(f.saved(), "dark");
  f.system.dispatchEvent(new Event("change"));
  assert.equal(f.theme(), "dark");
});

test("explicit light survives dark system, navigation, duplicate init and rapid clicks", () => {
  const f = fixture("light");
  assert.equal(f.theme(), "light");
  delete f.root.dataset.theme;
  f.reconcile();
  assert.equal(f.theme(), "light");
  f.run();
  f.click();
  assert.equal(f.theme(), "dark");
  f.click();
  assert.equal(f.saved(), "light");
});

test("other tabs and history restores use the latest preference", () => {
  const f = fixture("light");
  f.saveElsewhere("dark");
  f.window.dispatchEvent(Object.assign(new Event("storage"), { key: "overtime_theme" }));
  assert.equal(f.theme(), "dark");
  f.saveElsewhere("light");
  f.window.dispatchEvent(Object.assign(new Event("pageshow"), { persisted: true }));
  assert.equal(f.theme(), "light");
});

test("blocked storage keeps manual selection in the document", () => {
  const f = fixture(null, true);
  f.click();
  f.window.dispatchEvent(Object.assign(new Event("pageshow"), { persisted: true }));
  assert.equal(f.theme(), "light");
});
