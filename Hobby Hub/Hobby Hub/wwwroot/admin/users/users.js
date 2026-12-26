/* users.js | Members and organizers. */
(async () => {
  'use strict';
  const { find, send, read, sheet, ask, say, put, field } = Workspace;
  const { row, show, load, pill, count, button } = Records;
  const line = (label, value) => value ? `<div><dt>${label}</dt><dd>${escapeHtml(value)}</dd></div>` : '';

  /* ---------- Organizers: they sign up by themselves, so this list only shows them ---------- */
  if (find('#people').dataset.tab === 'organizers') {
    const records = await load('/admin/activities/records');
    if (!records) return;
    const hosted = (organizer) => records.activities.filter((activity) => activity.organizerId === organizer.id);
    show(['Organizer', 'Mobile', 'Activities', 'Account', 'Action'], records.organizers.map((organizer) => row({
      photo: organizer.photo, mark: organizer.name[0], title: organizer.name, sub: organizer.email, info: [escapeHtml(organizer.phone || '–'), hosted(organizer).length],
      status: organizer.isActive ? pill('Active', 'isLive') : pill('Turned off'), actions: button('Open', 'open', organizer.id, `Open ${organizer.name}`)
    })), 'No organizers yet');
    find('#list').addEventListener('click', (event) => {
      const button = event.target.closest('[data-open]');
      if (!button) return;
      const organizer = records.organizers.find((item) => item.id === Number(button.dataset.open));
      sheet({
        title: escapeHtml(organizer.name),
        body: `${organizer.photo ? `<img class="sheetPhoto" src="${escapeHtml(organizer.photo)}" alt="Photo of ${escapeHtml(organizer.name)}">` : ''}<dl class="ledger">${line('Contact person', organizer.contactName)}${line('Email', organizer.email)}${line('Mobile', organizer.phone)}</dl>
          <h3>Their activities</h3><div class="posts">${hosted(organizer).map((activity) => `<div><span><strong>${escapeHtml(activity.title)}</strong><small>${Records.day(activity.firstSession)}</small></span>
          ${activity.requestId ? `<a class="hhBtn isSoft" href="/admin/requests/${activity.requestId}" aria-label="Open ${escapeHtml(activity.title)}">Open</a>` : ''}</div>`).join('') || '<p class="myMuted">No activities yet.</p>'}</div>`
      });
    });
    return;
  }

  /* ---------- Members ---------- */
  const url = '/admin/users/accounts';
  const states = { active: pill('Active', 'isLive'), pending: pill('Not logged in yet'), deactivated: pill('Turned off') };
  let members = await load(url);
  if (!members) return;
  const joined = (member) => Records.day(member.joinedAt + 'T00:00:00');
  const draw = () => show(['Member', 'Mobile', 'Joined', 'Account', 'Action'], members.map((member) => row({
    photo: member.photo, mark: member.name[0], title: member.name, sub: member.email, info: [escapeHtml(member.phoneNumber || '–'), joined(member)],
    status: states[member.status], actions: button('Open', 'open', member.id, `Open ${member.name}`)
  })), 'No members yet');
  async function saved(message) {
    members = await read(url);
    draw();
    say(message);
  }

  // What stops an account from being turned off, and what continues without it.
  function bookingText(review) {
    const waiting = { inProgress: 'Payment in progress', unknown: 'Payment needs a check', paidPendingConfirmation: 'Paid, booking not confirmed' };
    const lines = [
      ...review.unresolvedCheckoutAttempts.map((item) => [item.title, waiting[item.status]]),
      ...review.upcomingPaidBookings.map((item) => [item.title, item.isDemo ? 'Paid booking, test payment' : 'Paid booking']),
      ...review.upcomingFreeBookings.map((title) => [title, 'Free booking'])
    ];
    return lines.length ? `<h3>Coming bookings</h3><div class="posts">${lines.map(([title, text]) =>
      `<div><span><strong>${escapeHtml(title)}</strong><small>${text}</small></span></div>`).join('')}</div>` : '';
  }

  async function open(member) {
    const isOn = member.status !== 'deactivated';
    const review = await read(`${url}/${encodeURIComponent(member.id)}/status`);
    const blocked = isOn && review.unresolvedCheckoutAttempts.length + review.upcomingPaidBookings.length > 0;
    const form = sheet({
      title: escapeHtml(member.name),
      body: `<dl class="ledger">${line('Email', member.email)}${line('Mobile', member.phoneNumber)}${line('Joined', joined(member))}</dl>${isOn ? bookingText(review) : ''}
        ${blocked ? Records.hint('help', 'This member has a paid booking or an open payment, so the account can’t be turned off yet.') : ''}`,
      second: `<button type="button" class="hhBtn ${isOn ? 'isDanger' : 'isSoft'}" data-status ${blocked ? 'disabled' : ''}>${isOn ? 'Turn off account' : 'Turn on account'}</button>`
    });
    find('[data-status]', form).addEventListener('click', () => {
      const change = async () => {
        const data = new FormData();
        data.set('deactivate', String(isOn));
        await send(`${url}/${encodeURIComponent(member.id)}/status`, data);
        await saved(isOn ? 'The account is off.' : 'The account is on again.');
      };
      if (isOn) ask('Turn off this account?', 'The member is logged out and can’t log in. Their bookings and history are kept.', 'Turn off account', change);
      else change().then(Workspace.closeSheet).catch((error) => put(find('.sheetError', form), error.message));
    });
  }

  draw();
  find('#add').disabled = false;
  find('#add').addEventListener('click', () => sheet({
    title: 'Add a member',
    body: field('name', 'Full name', '', { check: 'name', extra: 'maxlength="120"' }) +
      field('email', 'Email', '', { type: 'email', check: 'email', help: 'We send a temporary password. They choose their own at the first login.', extra: 'maxlength="256"' }),
    action: 'Send invitation',
    async save(form) {
      const result = await send(url, new FormData(form));
      await saved(result?.message || 'The invitation was sent.');
    }
  }));
  find('#list').addEventListener('click', async (event) => {
    const button = event.target.closest('[data-open]');
    if (!button) return;
    button.disabled = true;
    try {
      await open(members.find((member) => member.id === button.dataset.open));
    } catch {
      say('This account can’t be changed right now.', 'wrong');
    }
    button.disabled = false;
  });
})();
