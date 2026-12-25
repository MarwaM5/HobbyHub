/* profile.js | Photo preview and the password list on the profile page of an organizer or an administrator. */
(() => {
  'use strict';
  const { find, findAll, put, PASSWORD } = Workspace;
  let url = null;
  find('#profilePhoto')?.addEventListener('change', (event) => {
    const file = event.target.files[0], preview = find('#photoPreview');
    put(find('#photoError'), '');
    if (!file) return;
    if (!['image/jpeg', 'image/png'].includes(file.type) || file.size > 2 * 1024 * 1024) {
      event.target.value = '';
      put(find('#photoError'), 'Choose a JPG or PNG photo up to 2 MB.');
      return;
    }
    if (url) URL.revokeObjectURL(url);
    preview.src = url = URL.createObjectURL(file);
    preview.hidden = false;
    event.target.closest('.drop').querySelector('svg')?.remove();
    find('#photoText').textContent = 'Select “Save changes” to keep it.';
  });
  find('#newPassword')?.addEventListener('input', (event) => {
    findAll('.passList li').forEach((item, i) => item.classList.toggle('ok', PASSWORD[i][1](event.target.value)));
  });
})();
