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
        ], { label: 'users', title: 'User details' }))
    }]
  });

  if (savedMessage) ui.toast(savedMessage);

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
