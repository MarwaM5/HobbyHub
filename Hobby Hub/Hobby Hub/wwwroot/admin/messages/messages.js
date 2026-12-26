/* messages.js | Messages that visitors, members and organizers sent from the site. */
(async () => {
  'use strict';
  const { find, icon, send, sheet, say, field } = Workspace;
  const { row, show, load, pill, button, time } = Records;
  let messages = await load('/admin/dashboard/messages');
  if (!messages) return;

  // The contact page has no subject, so the server saves "General" for it.
  const topicOf = (message) => message.topic === 'General' ? 'Contact page' : message.topic;
  const short = (text) => text.length > 90 ? text.slice(0, 90).trim() + '…' : text;
  const draw = () => show(['From', 'About and message', 'Sent', 'Status', 'Action'], messages.map((message) => row({
    photo: message.photo, mark: message.name[0], title: message.name, sub: message.email,
    info: [`<strong>${escapeHtml(topicOf(message))}</strong><small>${escapeHtml(short(message.message))}</small>`, time(message.sentAt)],
    status: message.isNew ? pill('New', 'isYou') : pill('Read'),
    actions: button('Read', 'read', message.id, `Read the message from ${message.name}`)
  })), 'No messages yet');
  draw();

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
