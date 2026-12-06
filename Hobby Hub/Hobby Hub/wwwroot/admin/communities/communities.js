document.addEventListener('DOMContentLoaded', async () => {
  const u = AdminUI, e = u.esc;
  let records;
  async function load() {
    const response = await fetch('/admin/community-records');
    if (!response.ok || response.redirected) throw Error('Could not load communities.');
    records = await response.json();
  }

  function edit(id, refresh) {
    const row = records.find(item => item.id === id);
    const dialog = u.dialog('Edit community', '<form id="editCommunity" class="adminSettingsForm"><div class="adminFormGrid">' +
      '<div class="adminField"><label for="editCommunityName">Community name</label><input id="editCommunityName" name="name" maxlength="150" required value="' + e(row.name) + '"></div>' +
      '<div class="adminField"><label for="editCommunityHobby">Hobby</label><input id="editCommunityHobby" readonly value="' + e(row.hobby) + '"></div>' +
      '<div class="adminField adminFull"><label for="editCommunityDescription">Description</label><textarea id="editCommunityDescription" name="description" maxlength="2000">' + e(row.description) + '</textarea></div>' +
      '</div><p class="adminFormError" role="alert" hidden></p><button class="adminBtn" type="submit">Save changes</button></form>');
    const form = dialog.querySelector('form');
    form.addEventListener('submit', async event => {
      event.preventDefault();
      const save = form.querySelector('[type="submit"]');
      save.disabled = true;
      try {
        await sendCommunityRequest('/admin/community-records/' + id + '/details', {
          name: form.elements.name.value, description: form.elements.description.value,
        });
        await load();
        dialog.close();
        refresh();
      } catch (error) {
        const feedback = form.querySelector('[role="alert"]');
        feedback.textContent = error.message;
        feedback.hidden = false;
      } finally {
        save.disabled = false;
      }
    });
  }

  async function moderate(id) {
    const response = await fetch('/admin/community-records/' + id + '/posts');
    if (!response.ok || response.redirected) throw Error('Could not load discussion.');
    const posts = await response.json();
    const community = records.find(row => row.id === id);
    const action = (item, type) => `<button type="button" class="adminBtn link" data-moderate-url="/admin/community-${type}/${item.id}/visibility" data-visible="${item.status !== 'Visible'}">${item.status === 'Visible' ? 'Hide' : 'Restore'} ${type === 'posts' ? 'post' : 'reply'}</button>`;
    const reply = item => `<article class="adminModerationPost"><p><strong>${e(item.author)}</strong> ${u.badge(item.status.toLowerCase())}</p><p>${e(item.body)}</p>${action(item, 'replies')}</article>`;
    const dialog = u.dialog(community.name, posts.length ? posts.map(item =>
      `<article class="adminModerationPost"><p><strong>${e(item.author)}</strong> ${u.badge(item.status.toLowerCase())}</p><p>${e(item.body)}</p>
        ${action(item, 'posts')}${item.replies.length ? '<details><summary>Replies</summary>' + item.replies.map(reply).join('') + '</details>' : ''}
      </article>`).join('') : '<p>No posts in this community.</p>');
    dialog.addEventListener('click', async event => {
      const button = event.target.closest('[data-moderate-url]');
      if (!button) return;
      button.disabled = true;
      try {
        await sendCommunityRequest(button.dataset.moderateUrl, { visible: button.dataset.visible === 'true' });
        dialog.close();
        await moderate(id);
      } catch (error) {
        u.toast(error.message);
        button.disabled = false;
      }
    });
  }

  try { await load(); }
  catch (error) {
    document.querySelector('#adminWorkspace').textContent = error.message;
    return;
  }

  u.start({
    page: 'communities',
    bind(host, state, refresh) {
      for (const button of host.querySelectorAll('[data-moderate-community], [data-community-status], [data-edit-community]')) {
        button.addEventListener('click', async () => {
          button.disabled = true;
          try {
            if (button.dataset.moderateCommunity) await moderate(Number(button.dataset.moderateCommunity));
            else if (button.dataset.editCommunity) edit(Number(button.dataset.editCommunity), refresh);
            else {
              await sendCommunityRequest('/admin/community-records/' + button.dataset.communityStatus + '/status',
                { visible: button.dataset.visible === 'true' });
              await load();
              refresh();
            }
          } catch (error) { u.toast(error.message); }
          finally { button.disabled = false; }
        });
      }
    },
    tabs: [{
      id: 'communities',
      label: 'Communities',
      render: () => u.panel('Community management', u.table(records, [
        { key: 'name', label: 'Community' },
        { key: 'category', label: 'Category' },
        { key: 'members', label: 'Members' },
        { key: 'posts', label: 'Posts' },
        { label: 'Status', render: row => u.badge(row.status.toLowerCase()) },
        { label: 'Actions', render: row =>
          `<div class="adminRowActions"><button type="button" class="adminBtn link" data-edit-community="${row.id}">Edit</button><button type="button" class="adminBtn link" data-community-status="${row.id}" data-visible="${row.status !== 'Active'}">${row.status === 'Active' ? 'Archive' : 'Activate'}</button><button type="button" class="adminBtn link" data-moderate-community="${row.id}">Moderate</button></div>` },
      ], { status: true, label: 'communities' })),
    }],
  });
});
