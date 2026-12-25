/* demo-clock.js | Shows the site on another day. It works only on this computer, in the development version. */
(() => {
  'use strict';
  const { find, send, reload, put, checkField } = Workspace;
  const form = find('#clock'), time = find('#demoTime');

  // An empty time returns to the real clock.
  async function set(value, message) {
    const data = new FormData();
    if (value) data.set('ammanTime', value);
    try {
      await send('/admin/activity-requests/preview-clock', data);
      reload(message);
    } catch (error) {
      put(find('#demoError'), error.message);
    }
  }
  form.addEventListener('submit', (event) => {
    event.preventDefault();
    if (checkField(time)) set(time.value, 'The site uses the demo time now.');
  });
  find('#realTime').addEventListener('click', () => set('', 'The site uses the real time again.'));
})();
