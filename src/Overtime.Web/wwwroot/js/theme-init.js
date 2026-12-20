// Run before styles load, including on pages rendered without an interactive circuit.
(() => {
  // A second execution on the same document must not register a second toggle.
  const initialized = Symbol.for("overtime.theme.initialized");
  if (document[initialized]) return;
  document[initialized] = true;
  const key = "overtime_theme";
  const root = document.documentElement;
  const system = window.matchMedia("(prefers-color-scheme: dark)");
  let choice = null;
  let memoryOnly = false;

  function apply() {
    const theme = choice ?? (system.matches ? "dark" : "light");
    if (root.dataset.theme !== theme) root.dataset.theme = theme;
  }

  function restore() {
    try {
      const saved = localStorage.getItem(key);
      choice = saved === "dark" || saved === "light" ? saved : null;
      memoryOnly = false;
    } catch {
      // Storage can be blocked. Keep the current document's choice.
    }
    apply();
  }

  restore();

  // Enhanced navigation can reconcile <html> against server markup without data-theme.
  new MutationObserver(apply).observe(root, { attributes: true, attributeFilter: ["data-theme"] });

  document.addEventListener("click", event => {
    if (!event.target.closest?.("[data-theme-toggle]")) return;
    choice = root.dataset.theme === "dark" ? "light" : "dark";
    apply();
    try {
      localStorage.setItem(key, choice);
      memoryOnly = false;
    } catch {
      memoryOnly = true;
    }
  });

  system.addEventListener("change", apply);
  window.addEventListener("storage", event => {
    if (event.key === key || event.key === null) restore();
  });
  window.addEventListener("pageshow", event => {
    if (event.persisted && !memoryOnly) restore();
    else apply();
  });
})();
