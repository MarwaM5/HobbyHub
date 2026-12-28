/* messages.js | Messages that visitors, members and organizers sent from the site. */
(async () => {
  'use strict';
  const { find, icon, send, sheet, say, field } = Workspace;
  const { row, show, load, pill, button, time } = Records;
  let messages = await load('/admin/dashboard/messages');
  if (!messages) return;

  // Every message belongs to one section. The server decides which one.
  const kinds = {
    reply: { name: 'Replies to you', one: 'Reply to you', icon: 'undo', look: 'isReply', empty: 'No replies yet' },
    organizer: { name: 'From organizers', one: 'Organizer', icon: 'shop', look: 'isOrganizer', empty: 'No messages from organizers' },
    contact: { name: 'Contact page', one: 'Contact page', icon: 'mail', look: 'isContact', empty: 'No messages from the Contact page' }
  };
  let open = 'all';
  // A message without a subject is saved as "General".
  const topicOf = (message) => message.topic === 'General' ? 'General question' : message.topic;
  const statusOf = (message) => message.isNew ? pill('New', 'isYou') : message.isAnswered ? pill('Answered', 'isLive') : pill('Seen');
  const short = (text) => text.length > 90 ? text.slice(0, 90).trim() + '…' : text;
  const kindOf = ({ kind }) => `<small class="kind ${kinds[kind].look}">${icon(kinds[kind].icon)}<span>${kinds[kind].one}</span></small>`;
  function draw() {
    const chip = (key, name) => `<button type="button" class="myChip" data-kind="${key}" aria-pressed="${key === open}"><span>${name}</span> · ${messages.filter((message) => key === 'all' || message.kind === key).length}</button>`;
    find('#kinds').innerHTML = chip('all', 'All') + Object.entries(kinds).map(([key, kind]) => chip(key, kind.name)).join('');
    const shown = messages.filter((message) => open === 'all' || message.kind === open);
    show(['From', 'About and message', 'Sent', 'Status', 'Action'], shown.map((message) => row({
      photo: message.photo, mark: message.name[0], title: message.name, sub: message.email,
      info: [`${open === 'all' ? kindOf(message) : ''}<strong>${escapeHtml(topicOf(message))}</strong><small>${escapeHtml(short(message.message))}</small>`, time(message.sentAt)],
      status: statusOf(message),
      actions: button('Open', 'read', message.id, `Read the message from ${message.name}`)
    })), open === 'all' ? 'No messages yet' : kinds[open].empty);
  }
  draw();

  find('#kinds').addEventListener('click', (event) => {
    const chip = event.target.closest('[data-kind]');
    if (!chip) return;
    open = chip.dataset.kind;
    draw();
    find(`#kinds [data-kind="${open}"]`).focus();
  });

  find('#list').addEventListener('click', (event) => {
    const button = event.target.closest('[data-read]');
    if (!button) return;
    const message = messages.find((item) => String(item.id) === button.dataset.read);
    // One window keeps one submission ID, so sending it twice is saved once.
    const submissionId = crypto.randomUUID();
    const form = sheet({
      title: escapeHtml(message.name),
      body: `<dl class="ledger"><div><dt>Email</dt><dd>${escapeHtml(message.email)}</dd></div><div><dt>About</dt><dd>${escapeHtml(topicOf(message))}</dd></div>
        <div><dt>Sent</dt><dd>${time(message.sentAt)}</dd></div></dl>${message.before ? `<div class="quiet"><span><strong>You wrote before</strong><br><span class="asWritten">${escapeHtml(message.before)}</span></span></div>` : ''}<p class="asWritten letter">${escapeHtml(message.message)}</p>` +
        field('text', 'Your answer', '', { area: true, help: 'It is sent to their email. An organizer who wrote while logged in also reads it on HobbyHub.', extra: 'maxlength="2000"' }),
      action: 'Send the answer',
      second: `<button type="button" class="hhBtn isSoft" data-archive>${icon('ok')}<span>Remove from the list</span></button>`,
      async save(form) {
        const result = await send(`/admin/messages/${message.id}/reply`, { text: form.elements.text.value.trim(), submissionId });
        // Only an answer to an organizer is saved on the site, so only it can say "Answered".
        if (message.kind !== 'contact') message.isAnswered = true;
        message.isNew = false;
        draw();
        Workspace.closeSheet();
        say(result.message);
        return false;
      }
    });
    find('[data-archive]', form).addEventListener('click', async () => {
      try {
        await send(`/admin/messages/${message.id}/archive`);
        messages = messages.filter((item) => item !== message);
        draw();
        Workspace.closeSheet();
        say('Removed from the list.');
      } catch (error) {
        say(error.message, 'wrong');
      }
    });
  });

  // Seen in the list means read. The number in the menu is gone on the next page.
  if (!messages.some((message) => message.isNew)) return;
  try {
    await send('/admin/dashboard/messages/read', { throughId: messages[0].id });
  } catch (error) {
    say(error.message, 'wrong');
  }
})();
