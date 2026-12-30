/* payout.js | Pays one organizer for one finished activity.
   A test booking is paid through CliQ Sandbox. PayPal Sandbox is the second way. A real transfer is made in the bank first and only recorded here. */
(async () => {
  'use strict';
  const { find, icon, fils, send, sheet, field, checkBox, hobbyPicture } = Workspace;
  const { load, count, tick, today } = Records;
  const id = Number(find('#payout').dataset.id), order = find('#order'), box = find('#payoutForm');
  const records = await load('/admin/booking-payments', order);
  if (!records) return;
  const item = records.settlements.find((row) => row.id === id);
  if (!item || !item.ready) {
    order.innerHTML = '<h2>Nothing to pay yet</h2><p>An organizer is paid after the last session, when there are paid bookings.</p><a class="hhBtn isSoft" href="/admin/payments">Back to payments</a>';
    find('#till').closest('section').hidden = true;
    return;
  }

  const account = item.recipient, amount = fils(item.payableFils);
  // An organizer with an account keeps the IBAN in their own profile. For the others the administrator writes it here.
  const saved = item.portalRecipient;
  find('#tillAmount').textContent = amount;
  order.innerHTML = `<img class="cover" src="${hobbyPicture(item.hobby)}" alt=""><h2>${escapeHtml(item.title)}</h2><p class="myMuted">${escapeHtml(item.organizer)}</p>
    <dl class="ledger">
      <div><dt>Bookings<small>${count(item.bookings, 'paid booking', 'paid bookings')}</small></dt><dd>${fils(item.grossFils)}</dd></div>
      <div><dt>HobbyHub keeps<small>Taken from each paid booking</small></dt><dd>− ${fils(item.commissionFils)}</dd></div>
      <div class="total"><dt>To pay</dt><dd>${amount}</dd></div></dl>
    <div id="bankPart"><h3>Pay to this account</h3>${saved ? `<dl class="ledger"><div><dt>Account holder</dt><dd>${escapeHtml(account.name || '–')}</dd></div>
      <div><dt>Bank or wallet</dt><dd>${escapeHtml(account.provider || '–')}</dd></div><div><dt>IBAN</dt><dd class="isIban">${escapeHtml(account.identifier || '–')}</dd></div></dl>`
      : `<form id="account" novalidate>${field('name', 'Account holder', account.name || '', { check: 'name', extra: 'maxlength="120"' })}
        ${field('provider', 'Bank or wallet', account.provider || '', { check: 'name', extra: 'maxlength="100"' })}
        ${field('identifier', 'IBAN', account.identifier || '', { check: 'iban', extra: 'maxlength="45" autocomplete="off"' })}</form>`}</div>
    ${field('notes', 'Note for your records, optional', '', { area: true, extra: 'maxlength="500" data-optional id="payoutNotes"' })}`;

  const canUseCliq = !saved || item.recipientReady;
  if (!canUseCliq && !item.payPal) {
    find('#till').className = 'till is-slow';
    find('.tillLamp').textContent = 'The account is missing';
    box.innerHTML = `<p class="tillNote">${icon('warn')}<span>Ask the organizer to add their IBAN. They find it on the page of this activity.</span></p>`;
    return;
  }

  const ways = canUseCliq && item.payPal ? `<fieldset class="tillWays"><legend>Choose how to pay</legend>
    <label><input type="radio" name="payWay" value="cliq" checked><span translate="no">CliQ</span></label>
    <label><input type="radio" name="payWay" value="paypal"><span translate="no">PayPal</span></label></fieldset>` : '';
  const byPayPal = () => !canUseCliq || find('[name="payWay"]:checked')?.value === 'paypal';
  const payPalPart = item.payPal ? `<div class="payPalBox isForm" id="payPalPart">${field('payPalEmail', 'Email of the organizer’s PayPal account', '',
    { type: 'email', check: 'email', help: 'Ask the organizer for it. It can be different from their HobbyHub email.', extra: 'maxlength="100" autocomplete="off"' })}
    <small>PayPal sends dollars: USD ${item.payableUsd}. JOD 1 is USD ${item.usdPerJod}.</small></div>` : '';
  box.innerHTML = `<form id="pay" novalidate>${ways}${payPalPart}${tick('checked', 'I checked the account with the organizer')}
    <button class="hhBtn hhBtnPrimary tillPay">${item.simulated ? `Pay ${amount}` : 'Record the transfer you sent'}</button></form>`;

  function showWay() {
    const payPal = byPayPal();
    if (find('#payPalPart')) find('#payPalPart').hidden = !payPal;
    find('#payWayText').textContent = payPal ? 'Pay by PayPal' : 'Pay by CliQ';
    // PayPal needs only an email, so the bank account does not matter.
    find('#bankPart').hidden = payPal;
  }
  box.addEventListener('change', (event) => { if (event.target.name === 'payWay') showWay(); });
  showWay();

  async function pay(transfer) {
    const form = find('#account');
    const values = (name) => form ? form.elements[name].value.trim() : account[name];
    await send(`/admin/booking-payments/${id}/settle`, {
      ...(byPayPal() ? { name: item.organizer, provider: 'PayPal', method: 'paypal', identifier: find('[name="payPalEmail"]').value.trim() }
        : { name: values('name'), provider: values('provider'), method: 'cliq', identifier: String(values('identifier')).replaceAll(' ', '').toUpperCase() }),
      checkedWithOrganizer: true, confirmedReview: true, expectedAmountFils: item.payableFils,
      notes: find('[name="notes"]').value.trim() || null, ...transfer
    });
    Workspace.reload('Paid. The organizer gets a notification.', `/admin/payments/payout/${id}?paid=1`);
  }

  find('#pay').addEventListener('submit', async (event) => {
    event.preventDefault();
    const accountForm = find('#account');
    if (accountForm && !byPayPal() && !checkBox(accountForm) || !checkBox(event.target)) return;
    if (!item.simulated) { recordTransfer(); return; }
    Till.wait(byPayPal() ? 'PayPal' : 'CliQ');
    try {
      await pay({ mode: 'preview', externalTransferCompleted: false, paidOn: null, reference: null });
    } catch (error) {
      Till.show('slow', 'Not paid', error.message, 'Try again');
    }
  });

  function recordTransfer() {
    sheet({
      title: 'Record the transfer you sent',
      body: `<p>Use this after you sent <strong>${amount}</strong> from your bank or wallet. HobbyHub doesn’t send it again.</p>` +
        field('paidOn', 'Sent on', today(), { type: 'date', check: 'date', extra: `max="${today()}"` }) +
        field('reference', 'Transfer number', '', { help: 'Copy it from your bank or wallet.', extra: 'minlength="3" maxlength="100"' }) +
        tick('sent', 'The money left HobbyHub’s account'),
      action: 'Record the transfer',
      save(form) {
        const { paidOn, reference } = form.elements;
        if (paidOn.value > today()) { Workspace.show(paidOn, 'This date hasn’t come yet.'); return false; }
        if (reference.value.trim().length < 3) { Workspace.show(reference, 'Write at least 3 characters.'); return false; }
        return pay({ mode: 'external', externalTransferCompleted: true, paidOn: paidOn.value, reference: reference.value.trim() });
      }
    });
  }
})();
