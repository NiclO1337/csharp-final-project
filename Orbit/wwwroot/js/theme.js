// Dark/light mode (§8). Loaded in <head> without defer, so the theme is set before the page is drawn
// (no white flash in dark mode). Follows the system setting until the user picks a theme with the toggle.
(() => {
  const storageKey = "orbit-theme";
  const themes = ["light", "dark"];
  const systemPrefersDark = window.matchMedia("(prefers-color-scheme: dark)");

  // localStorage can throw a DOMException when storage is blocked (some privacy settings): then nothing is saved
  function savedTheme() {
    try {
      const value = localStorage.getItem(storageKey);
      return themes.includes(value) ? value : null; // never trust a stored value
    } catch (error) {
      if (error instanceof DOMException) {
        return null;
      }
      throw error;
    }
  }

  function saveTheme(theme) {
    try {
      localStorage.setItem(storageKey, theme);
    } catch (error) {
      if (!(error instanceof DOMException)) {
        throw error;
      }
    }
  }

  function preferredTheme() {
    return savedTheme() ?? (systemPrefersDark.matches ? "dark" : "light");
  }

  function applyTheme(theme) {
    document.documentElement.setAttribute("data-bs-theme", theme);
    document.getElementById("theme-toggle")?.setAttribute("aria-pressed", String(theme === "dark"));
  }

  applyTheme(preferredTheme());

  // The system setting changed (e.g. the OS switched to dark at sunset): follow it unless the user has chosen
  systemPrefersDark.addEventListener("change", () => {
    if (savedTheme() === null) {
      applyTheme(preferredTheme());
    }
  });

  document.addEventListener("DOMContentLoaded", () => {
    const toggle = document.getElementById("theme-toggle");
    if (!toggle) {
      return;
    }

    toggle.hidden = false; // hidden in the HTML, because it can't work without JavaScript
    applyTheme(preferredTheme());
    toggle.addEventListener("click", () => {
      const next = document.documentElement.getAttribute("data-bs-theme") === "dark" ? "light" : "dark";
      saveTheme(next);
      applyTheme(next);
    });
  });
})();
