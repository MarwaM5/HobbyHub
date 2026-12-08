document.addEventListener('DOMContentLoaded', async () => {
  const ui = AdminUI;
  const accountUrl = '/admin/users/accounts';
  let members = [];
  let listError = '';

  try {
    const response = await fetch(accountUrl);
    if (!response.ok) throw new Error('Could not load members.');
    members = await response.json();
  } catch {
    listError = 'Could not load members. Refresh the page to try again.';
  }

  const savedMessage = sessionStorage.getItem('hobbyHubAddUserMessage');
  if (savedMessage) sessionStorage.removeItem('hobbyHubAddUserMessage');

  ui.start({
    page: 'users',
    bind: (host) => host.querySelector('[data-add-member]')?.addEventListener('click', addUser),
    tabs: [{
      label: 'Users',
      render: () => ui.panel('Users',
        '<div class="adminSectionActions"><button type="button" class="adminBtn" data-add-member>＋ Add user</button></div>' +
        (listError ? '<p class="adminFormError">' + listError + '</p>' : '') +
        ui.table(members, [
          { key: 'name', label: 'Name' },
          { key: 'email', label: 'Email' },
          { key: 'phoneNumber', label: 'Phone number' },
          { key: 'joinedAt', label: 'Join date' },
          { label: 'Status', render: (row) => ui.badge(row.status) }
        ], { label: 'users', status: true, openDetails: showMember }))
    }]
  });

  if (savedMessage) ui.toast(savedMessage);

  async function showMember(member) {
    const e = ui.esc;
    const url = accountUrl + '/' + encodeURIComponent(member.id) + '/status';
    const deactivate = member.status !== 'deactivated';
    const action = deactivate ? 'Deactivate' : 'Reactivate';
    const dialog = ui.dialog('User details', `
      <dl>
        <dt>Name</dt><dd>${e(member.name)}</dd><dt>Email</dt><dd>${e(member.email)}</dd>
        <dt>Phone number</dt><dd>${e(member.phoneNumber || '—')}</dd>
        <dt>Join date</dt><dd>${e(member.joinedAt)}</dd><dt>Status</dt><dd>${ui.badge(member.status)}</dd>
      </dl>
      <div class="memberBookingReview" data-status-review aria-live="polite"></div>
      <p class="adminFormError" role="alert" hidden></p>
      <button class="adminBtn secondary" type="button" data-member-status hidden>${action}</button>`);
    const review = dialog.querySelector('[data-status-review]');
    const button = dialog.querySelector('[data-member-status]');
    const error = dialog.querySelector('[role="alert"]');
    try {
      const response = await fetch(url);
      if (!response.ok || response.redirected) throw Error('Account status changes are unavailable for this account.');
      const bookings = await response.json();
      if (deactivate) {
        const blocked = bookings.unresolvedCheckoutAttempts.length || bookings.upcomingPaidBookings.length;
        const checkoutLabels = {
          inProgress: 'Checkout in progress',
          unknown: 'Payment needs verification',
          paidPendingConfirmation: 'Payment recorded · booking unconfirmed',
        };
        const rows = [
          ...bookings.unresolvedCheckoutAttempts.map(item => ({
            title: item.title, label: checkoutLabels[item.status] + (item.isDemo ? ' · Demo' : ''),
          })),
          ...bookings.upcomingPaidBookings.map(item => ({
            title: item.title, label: item.isDemo ? 'Confirmed demo booking' : 'Confirmed paid booking',
          })),
          ...bookings.upcomingFreeBookings.map(title => ({ title, label: 'Confirmed free booking' })),
        ];
        if (rows.length) {
          review.innerHTML = `<div class="adminPanel"><details ${blocked ? 'open' : ''}>
            <summary>Member bookings &amp; checkout (${rows.length})</summary>
            <ul>${rows.map(row => `<li><strong>${e(row.title)}</strong><span class="adminMuted">${e(row.label)}</span></li>`).join('')}</ul>
            ${blocked ? '<p class="adminMuted">Review the checkout attempts or upcoming paid bookings before deactivating this member.</p>' : ''}
          </details></div>`;
        }
        if (blocked) {
          return;
        }
      }
      button.hidden = false;
    } catch (failure) {
      error.textContent = failure.message;
      error.hidden = false;
      return;
    }
    button.addEventListener('click', () => {
      ui.dialog(action + ' member?', deactivate
        ? '<p>This signs the member out and prevents sign-in. Their bookings and account history are kept.</p>'
        : '<p>This lets the member sign in again with their existing account.</p>', async () => {
        button.disabled = true;
        error.hidden = true;
        try {
          const token = document.querySelector('#accountLogoutForm input[name="__RequestVerificationToken"]').value;
          const body = new URLSearchParams({ deactivate, __RequestVerificationToken: token });
          const response = await fetch(url, { method: 'POST', body });
          if (!response.ok || response.redirected) {
            const result = await response.json().catch(() => null);
            throw Error(result?.message || 'Could not update account status.');
          }
          sessionStorage.setItem('hobbyHubAddUserMessage', deactivate ? 'Member deactivated.' : 'Member reactivated.');
          location.reload();
        } catch (failure) {
          error.textContent = failure.message;
          error.hidden = false;
          button.disabled = false;
        }
      });
    });
  }

  function addUser() {
    const dialog = ui.dialog('Add user', `
      <form id="addMemberForm">
        <p class="adminNotice">The member will receive a temporary password by email.</p>
        <div class="adminFormGrid">
          <label>Full name<input name="name" required minlength="2" maxlength="120"></label>
          <label>Email address<input name="email" type="email" required maxlength="256"></label>
          <p class="adminFormError adminFull" role="alert" hidden></p>
          <div class="adminFormActions adminFull"><button type="submit" class="adminBtn">Create account</button></div>
        </div>
      </form>`);

    const form = dialog.querySelector('form');
    const submit = form.querySelector('button[type="submit"]');
    const error = form.querySelector('[role="alert"]');
    form.addEventListener('submit', async (event) => {
      event.preventDefault();
      const body = new FormData(form);
      const token = document.querySelector('#accountLogoutForm input[name="__RequestVerificationToken"]');
      body.append('__RequestVerificationToken', token.value);
      error.hidden = true;
      submit.disabled = true;

      try {
        const response = await fetch(accountUrl, { method: 'POST', body });
        if (response.redirected) throw new Error('Your session changed. Refresh the page and try again.');
        const result = await response.json();
        if (!response.ok) throw new Error(result.message || 'Could not create the account.');
        sessionStorage.setItem('hobbyHubAddUserMessage', result.message);
        window.location.reload();
      } catch (failure) {
        error.textContent = failure.message;
        error.hidden = false;
      } finally {
        submit.disabled = false;
      }
    });
  }
});
