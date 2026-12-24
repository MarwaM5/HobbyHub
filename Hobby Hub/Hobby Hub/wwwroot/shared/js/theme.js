/* theme.js | Light and dark mode. The page <head> sets data-theme before painting; this file handles the button. */
(() => {
  'use strict';
  const root = document.documentElement;

  function describe(button) {
    const dark = root.dataset.theme === 'dark';
    button.setAttribute('aria-pressed', String(dark));
    button.title = dark ? 'Switch to light mode' : 'Switch to dark mode';
  }

  document.addEventListener('click', (event) => {
    const button = event.target.closest('[data-theme-toggle]');
    if (!button) return;
    root.dataset.theme = root.dataset.theme === 'dark' ? 'light' : 'dark';
    try {
      localStorage.setItem('hhTheme', root.dataset.theme);
    } catch {
      // Private browsing can block storage. The choice then lasts for this page only.
    }
    describe(button);
    document.dispatchEvent(new Event('hh:theme'));
  });

  window.HobbyTheme = Object.freeze({ describe });
})();
