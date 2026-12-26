/* communities.js | Hobby groups: their text, whether members see them, and their posts. */
(async () => {
  'use strict';
  const { find, send, read, sheet, say, put, field, smallPicture } = Workspace;
  const { row, show, load, pill, count, button } = Records;
  const url = '/admin/community-records';
  let groups = await load(url);
  if (!groups) return;

  const isShown = (item) => item.status === 'Active' || item.status === 'Visible';
  const draw = () => show(['Group', 'Members', 'Posts', 'On the site', 'Action'], groups.map((group) => row({
    picture: smallPicture(group.slug), title: group.name, sub: group.category,
    info: [group.members, group.posts],
    status: isShown(group) ? pill('Shown', 'isLive') : pill('Hidden'), actions: button('Open', 'open', group.id, `Open ${group.name}`)
  })));
  async function saved(message) {
    groups = await read(url);
    draw();
    say(message);
  }

  // One post or reply with its own button.
  const line = (item, kind) => `<div class="${kind === 'replies' ? 'isReply' : ''}"><span><strong>${escapeHtml(item.author)}</strong><small class="asWritten">${escapeHtml(item.body)}</small></span>
    <button type="button" class="hhBtn isSoft" data-kind="${kind}" data-item="${item.id}" data-shown="${isShown(item)}" aria-label="${isShown(item) ? 'Hide' : 'Show'} the ${kind === 'posts' ? 'post' : 'reply'} from ${escapeHtml(item.author)}">${label(kind, isShown(item))}</button></div>`;
  const label = (kind, shown) => (shown ? 'Hide ' : 'Show ') + (kind === 'posts' ? 'post' : 'reply');

  async function open(group) {
    const posts = await read(`${url}/${group.id}/posts`);
    const form = sheet({
      title: escapeHtml(group.name),
      body: field('name', 'Name', group.name, { extra: 'maxlength="150"' }) +
        field('description', 'Description', group.description || '', { area: true, extra: 'maxlength="2000" data-optional' }) +
        `<h3>Posts</h3><div class="posts">${posts.map((post) => line(post, 'posts') + post.replies.map((reply) => line(reply, 'replies')).join('')).join('') || '<p class="myMuted">No posts yet.</p>'}</div>`,
      second: `<button type="button" class="hhBtn ${isShown(group) ? 'isDanger' : 'isSoft'}" data-status>${isShown(group) ? 'Hide group' : 'Show group'}</button>`,
      async save(form) {
        await send(`${url}/${group.id}/details`, { name: form.elements.name.value, description: form.elements.description.value });
        await saved('Saved.');
      }
    });
    form.addEventListener('click', async (event) => {
      const button = event.target.closest('[data-item],[data-status]');
      if (!button) return;
      button.disabled = true;
      try {
        if ('status' in button.dataset) {
          await send(`${url}/${group.id}/status`, { visible: !isShown(group) });
          Workspace.closeSheet();
          await saved(isShown(group) ? 'Members don’t see this group now.' : 'Members can see this group again.');
          return;
        }
        const { kind, item } = button.dataset, shown = button.dataset.shown === 'true';
        await send(`/admin/community-${kind}/${item}/visibility`, { visible: !shown });
        button.dataset.shown = String(!shown);
        button.textContent = label(kind, !shown);
        say(shown ? 'Hidden from members.' : 'Members can see it again.');
      } catch (error) {
        put(find('.sheetError', form), error.message);
      }
      button.disabled = false;
    });
  }

  draw();
  find('#list').addEventListener('click', async (event) => {
    const button = event.target.closest('[data-open]');
    if (!button) return;
    button.disabled = true;
    try {
      await open(groups.find((group) => group.id === Number(button.dataset.open)));
    } catch (error) {
      say(error.message, 'wrong');
    }
    button.disabled = false;
  });
})();
