/* messages.js | Messages from the Contact page. */
(async () => {
  'use strict';
  const { find, icon, send, sheet, say } = Workspace;
  const { row, show, load, pill, button } = Records;
  const messages = await load('/admin/dashboard/messages');
  if (!messages) return;

  const draw = () => show(messages.map((message) => row({
    mark: message.name[0], title: message.name, sub: message.message, info: escapeHtml(message.email),
    status: message.isNew ? pill('New', 'isYou') : pill('Read'),
    actions: button('Read', 'read', message.id, `Read the message from ${message.name}`)
  })), 'No messages yet');
  draw();

  find('#list').addEventListener('click', (event) => {
    const button = event.target.closest('[data-read]');
    if (!button) return;
    const message = messages.find((item) => String(item.id) === button.dataset.read);
    sheet({
      title: escapeHtml(message.name),
      body: `<p class="myMuted">${escapeHtml(message.email)}</p><p class="asWritten">${escapeHtml(message.message)}</p>
        <a class="hhBtn isSoft" href="mailto:${encodeURIComponent(message.email)}?subject=${encodeURIComponent('Your message to HobbyHub')}">${icon('mail')}<span>Reply by email</span></a>`
    });
  });

  // Seen in the list means read. The number in the menu is gone on the next page.
  const newest = messages.find((message) => message.isNew);
  if (!newest) return;
  try {
    await send('/admin/dashboard/messages/read', { throughId: messages[0].id });
  } catch (error) {
    say(error.message);
  }
})();
