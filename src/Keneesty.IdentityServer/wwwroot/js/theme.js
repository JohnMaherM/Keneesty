(() => {
  const root = document.documentElement;
  const saved = localStorage.getItem("keneesty-theme");
  const preferred = matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light";
  root.dataset.theme = saved || preferred;
  document.addEventListener("DOMContentLoaded", () => {
    const button = document.querySelector("[data-theme-toggle]");
    if (!button) return;
    const refresh = () => { button.textContent = root.dataset.theme === "dark" ? "☀" : "☾"; };
    refresh();
    button.addEventListener("click", () => {
      root.dataset.theme = root.dataset.theme === "dark" ? "light" : "dark";
      localStorage.setItem("keneesty-theme", root.dataset.theme);
      refresh();
    });
  });
})();
