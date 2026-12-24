/* auth.js | Log in and sign up: the language and light/dark buttons above the form. */
document.addEventListener('DOMContentLoaded', () => {
  const tools = document.getElementById('authTools');
  if (tools) tools.innerHTML = renderLanguageToggle() + renderThemeToggle();
});
