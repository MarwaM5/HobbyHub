/* request.js | One activity request: its details and the single next step.
   The server checks every step again; this page only shows what is possible now. */
(async () => {
  'use strict';
  const { find, icon, fils, send, sheet, say, reload, field, put } = Workspace;
  const { time, hint, tick, choose, today, utc, forField } = Records;
  const box = find('#request'), id = box.dataset.id, url = `/admin/activity-requests/${id}`;
  const details = find('#details'), next = find('#next');
  const record = await Records.load(url, details);
  if (!record) return;
  const item = record.details, organizerPhoto = record.organizerPhoto;

  const offer = item.offer;
  const fee = offer ? offer.listingFeeFils + offer.homepageFeeFils : 0;
  const priceFils = Math.round(item.priceJod * 1000);
  const cleanIban = (value) => String(value || '').replaceAll(' ', '').toUpperCase();
  const isIban = (value) => /^JO[0-9]{2}[A-Z0-9]{26}$/.test(cleanIban(value));
  // The database writes the CliQ name in two ways.
  const methodName = (value) => value?.toLowerCase() === 'cliq' ? 'CliQ' : value;
  const accountText = (...parts) => parts.filter(Boolean).join(', ');

  // Every step sends the offer the administrator is looking at, so an old page cannot change a newer offer.
  async function step(action, values, message) {
    const data = new FormData();
    data.set('offerId', offer?.offerId ?? 0);
    for (const [name, value] of Object.entries(values)) data.set(name, value);
    await send(`${url}/${action}`, data);
    reload(message);
    return false;
  }

  /* ---------- Details ---------- */
  function sessionText() {
    const sessions = item.sessions;
    if (!sessions.length) return '';
    const zone = { timeZone: 'Asia/Amman' };
    const clock = (value) => utc(value).toLocaleTimeString('en-GB', { ...zone, hour: '2-digit', minute: '2-digit' });
    const days = [...new Set(sessions.map((session) => utc(session.startsAt).toLocaleDateString('en-GB', { ...zone, weekday: 'long' })))];
    const hours = [...new Set(sessions.map((session) => `${clock(session.startsAt)} to ${clock(session.endsAt)}`))];
    return `${Records.count(sessions.length, 'session', 'sessions')}, ${days.join(', ')}, ${hours.join(', ')}`;
  }

  function showDetails() {
    const row = (label, value) => value ? `<div><dt>${label}</dt><dd>${escapeHtml(value)}</dd></div>` : '';
    const link = /^https:\/\//.test(item.zoomLink || '') ? `<div><dt>Zoom link</dt><dd><a href="${escapeHtml(item.zoomLink)}" target="_blank" rel="noopener">Open the meeting</a></dd></div>` : '';
    const pin = item.venueLatitude == null ? '' : `<div><dt>On the map</dt><dd><a href="https://www.google.com/maps/search/?api=1&query=${item.venueLatitude},${item.venueLongitude}" target="_blank" rel="noopener">Open the map</a></dd></div>`;
    const cover = item.coverImage?.startsWith('/activity-covers/') ? item.coverImage : box.dataset.picture;
    const sessions = item.sessions;
    // A published activity keeps its details. A request can change until the organizer accepts the offer.
    const canEdit = ['Review', 'ChangesRequested', 'Declined', 'AwaitingReply'].includes(item.reviewStatus) && !item.firstSessionPassed;
    details.innerHTML = `<div class="myPanel isPadded">
      <img class="cover" src="${escapeHtml(cover)}" alt="">
      <h2>The activity</h2><p class="asWritten">${escapeHtml(item.description)}</p>
      <dl class="about">
        ${row('Price', priceFils ? fils(priceFils) : 'Free')}${row('Seats', item.capacity)}
        ${row('Type', item.activityType)}${row('Level', item.level === 'AllLevels' ? 'All levels' : item.level)}
        ${row('Hobby', item.hobby)}${row('Sessions', sessionText())}
        ${row('First session', time(sessions[0]?.startsAt))}${row('Last session ends', time(sessions.at(-1)?.endsAt))}
        ${row('Place', item.delivery === 'Online' ? 'Online' : item.venueAddress)}${pin}${link}
        ${row('Meeting ID', item.zoomMeetingId)}${row('Passcode', item.zoomPasscode)}
        ${row('Show it from', time(item.publishAt))}${row('Close bookings', time(item.bookingClosesAt))}
        ${row('Homepage', item.isHomepageFeatured ? 'Yes' : 'No')}
      </dl>${canEdit ? '<div class="cardEnd"><button type="button" class="hhBtn isSoft" data-do="edit">Edit details and dates</button></div>' : ''}</div>
      <div class="myPanel isPadded"><div class="person">${organizerPhoto ? `<img class="pic isPerson" src="${escapeHtml(organizerPhoto)}" alt="">` : ''}<h2>The organizer</h2></div>
      <dl class="about">
        ${row('Organization', item.submittedBusinessName)}${row('Contact person', item.submitterName)}
        ${row('Email', item.submitterEmail)}${row('Mobile', item.submitterPhone)}
        ${row('Answers best by', item.preferredContact)}${row('Sent to HobbyHub', time(item.submittedAt))}
        ${row('We pay them at', accountText(item.payoutAccountName, item.payoutProvider, methodName(item.payoutMethod)))}${row('IBAN', item.payoutAccountNumber)}
      </dl>${item.message ? `<div class="quiet"><span><strong>Their message</strong><br><span class="asWritten">${escapeHtml(item.message)}</span></span></div>` : ''}<div class="cardEnd"><button type="button" class="hhBtn isSoft" data-do="write">${icon('mail')}<span>Write to the organizer</span></button></div></div>`;
  }

  /* ---------- The next step ---------- */
  const button = (name, text, kind = 'hhBtnPrimary') => `<button type="button" class="hhBtn ${kind}" data-do="${name}">${text}</button>`;
  const title = (text, note) => `<h2>${text}</h2>${note ? `<p>${note}</p>` : ''}`;

  function terms() {
    const line = (label, value) => `<div><dt>${label}</dt><dd>${value}</dd></div>`;
    return `<dl class="ledger">${line('Ticket', offer.ticketPriceFils ? fils(offer.ticketPriceFils) : 'Free')}
      ${offer.ticketPriceFils ? line('HobbyHub keeps', `${offer.commissionPercent}% of each ticket`) : ''}
      ${line('Show it from', time(offer.publishAt))}${line('Close bookings', time(offer.bookingClosesAt))}
      ${line('Shown on the Activities page', offer.listingFeeFils ? fils(offer.listingFeeFils) : 'Included')}
      ${offer.isHomepageFeatured ? line('Shown on the homepage', fils(offer.homepageFeeFils)) : ''}
      <div class="total"><dt>Publishing fee, paid once</dt><dd>${fils(fee)}</dd></div></dl>`;
  }

  function lastReply() {
    if (!offer?.replyDecision) return '';
    const words = { Accepted: 'They accepted the offer', ChangesRequested: 'They asked for a change', Declined: 'They declined the offer' };
    return `<div class="quiet"><span><strong>${words[offer.replyDecision]}</strong>
      <small>${offer.replyChannel === 'Portal' ? 'Answered on HobbyHub' : escapeHtml(offer.replyChannel || '')}</small>
      ${offer.replyReference ? `<br><span class="asWritten">${escapeHtml(offer.replyReference)}</span>` : ''}</span></div>`;
  }

  // HobbyHub's own account, where the publishing fee arrives. An offer with a fee cannot be sent without it.
  const accountReady = () => fee === 0 || (item.portalOrganizer ? isIban(offer.receivingAccountNumber) : Boolean(offer.receivingMethod));
  const accountPart = () => fee === 0 ? '' : `<h3>Where they pay the fee</h3>${accountReady()
    ? `<p>${escapeHtml(accountText(offer.receivingAccountName, offer.receivingProvider, offer.receivingAccountNumber))}</p>`
    : `<p class="said isWrong">${icon('warn')}<span>Add HobbyHub’s account before you send this offer.</span></p>`}
    ${button('account', accountReady() ? 'Change the account' : 'Add the account', accountReady() ? 'isSoft' : 'hhBtnPrimary')}`;

  function offerText() {
    return [`HobbyHub activity offer, version ${offer.versionNumber}`, item.title, `Organizer: ${item.submittedBusinessName}`,
      `On HobbyHub: ${time(offer.publishAt)} to ${time(offer.bookingClosesAt)} (Amman time)`,
      `Homepage: ${offer.isHomepageFeatured ? 'included' : 'not included'}`,
      `Ticket: ${fils(offer.ticketPriceFils)}, HobbyHub keeps ${offer.commissionPercent}%`,
      `Activities page fee: ${fils(offer.listingFeeFils)}`, `Homepage fee: ${fils(offer.homepageFeeFils)}`, `Publishing fee: ${fils(fee)}`,
      fee ? `Pay HobbyHub: ${accountText(offer.receivingAccountName, methodName(offer.receivingMethod), offer.receivingProvider, offer.receivingAccountNumber)}` : 'There is nothing to pay before publishing.',
      `Please answer before ${time(offer.publishAt)} (Amman time): accept, ask for a change or decline.`].join('\n');
  }

  // The first session has passed, so no new date can save this activity.
  const closeOld = () => {
    const isClosed = item.reviewStatus === 'Declined';
    return title(isClosed ? 'This request is closed' : 'The dates have passed',
      `The first session was on ${time(item.sessions[0]?.startsAt)}, and the activity was never published. The organizer can send it again with new dates.`) +
      (isClosed ? '' : button('close', 'Close this request')) + button('write', 'Write to the organizer', 'isSoft');
  };

  const parts = {
    // A new request, a change the organizer asked for, or an offer they declined.
    prepare() {
      const heading = { ChangesRequested: 'Change the offer', Declined: 'They declined the offer' }[item.reviewStatus] || 'Review the activity';
      if (item.firstSessionPassed) return closeOld();
      if (item.listingStartPassed) return title(heading, 'The date to show it has passed. Choose new dates first.') + button('edit', 'Choose new dates');
      return title(heading, 'Check the details on this page and change what is needed. Then prepare the offer.') +
        button('prepare', 'Prepare the offer') + hint('help', 'HobbyHub calculates the fees and saves the offer. Nothing is sent yet.');
    },
    // The date of the offer passed before everything was finished.
    expired() {
      const heading = 'The offer expired';
      if (item.receipt) return title('The dates passed after the fee was paid', 'Agree with the organizer on what happens next. Their answer arrives by email or in your messages.') + button('write', 'Write to the organizer');
      if (['Created', 'Pending', 'Unknown'].includes(item.portalPaymentStatus)) {
        return title(heading, 'A payment for this offer was never finished. Close it before you prepare new dates.') +
          `<form id="closeForm" novalidate>${tick('confirmed', 'I checked HobbyHub’s account and the money didn’t arrive')}
          <button class="hhBtn hhBtnPrimary">Close the unpaid payment</button></form>`;
      }
      if (item.firstSessionPassed) return closeOld();
      return title(heading, 'Choose new dates, then prepare a new offer.') + button('edit', 'Choose new dates');
    },
    reply() {
      if (item.portalOrganizer) {
        if (offer.sentAt) return title('Waiting for their answer', 'The offer is in the organizer’s account. You get a notification when they answer.') + terms();
        return title('Send the offer', 'The organizer gets a notification and answers from their account.') + terms() +
          (accountReady() ? button('send', 'Send to the organizer') : '') + accountPart();
      }
      // An organizer without an account answers by email, WhatsApp or phone.
      const contact = item.preferredContact === 'Email' ? item.submitterEmail : item.submitterPhone;
      const number = item.preferredContact === 'WhatsApp' && accountReady() ? jordanianWhatsAppNumber(item.submitterPhone) : null;
      return title('Send the offer yourself', `This organizer has no account. Send the offer to ${escapeHtml(contact)}.`) + terms() +
        (item.preferredContact !== 'Email' || !accountReady() ? '' : offer.sentAt ? hint('mail', `Sent by email on ${time(offer.sentAt)}.`) : button('email', 'Send it by email')) +
        (number ? `<a class="hhBtn hhBtnPrimary" href="https://wa.me/${number}?text=${encodeURIComponent(offerText())}" target="_blank" rel="noopener noreferrer">Open in WhatsApp</a>` : '') +
        (accountReady() ? button('copy', 'Copy the offer', 'isSoft') : '') + accountPart() +
        `<h3>Did they answer?</h3>${button('reply', 'Record their answer', 'isSoft')}`;
    },
    payment() {
      if (['Created', 'Pending', 'Unknown', 'Failed'].includes(item.portalPaymentStatus)) {
        return title('Waiting for the payment', `The organizer started the payment, and ${item.portalPaymentMethod} hasn’t confirmed it yet. They can check it from their account.`) + terms();
      }
      const paysHere = item.publicationCheckoutEnabled && offer.replyChannel === 'Portal' &&
        methodName(offer.receivingMethod) === 'CliQ' && isIban(offer.receivingAccountNumber);
      if (paysHere) return title('Waiting for the publishing fee', 'The organizer pays from their account. You get a notification when it arrives.') + terms();
      return title('Check the publishing fee', 'The organizer accepted and sends the fee to HobbyHub’s account. Record it when it arrives.') + terms() + button('receipt', 'Record the payment');
    },
    publish() {
      const paid = fee === 0 ? 'There is no publishing fee.' : `The fee of ${fils(fee)} has arrived.`;
      return title('Publish the activity', `${paid} Members will see it on ${time(offer.publishAt)}.`) + button('schedule', 'Publish the activity') + terms();
    },
    published() {
      return `<dl class="ledger"><div><dt>${item.publicationStarted ? 'On the site since' : 'Members see it from'}</dt><dd>${time(item.publishAt)}</dd></div>
        <div><dt>Bookings close</dt><dd>${time(item.bookingClosesAt)}</dd></div></dl>
        ${priceFils ? '<a class="hhBtn hhBtnPrimary" href="/admin/payments/payments.html">See payments</a>' : ''}`;
    }
  };
  const part = () => item.offerExpired ? 'expired' : { AwaitingReply: 'reply', AwaitingFees: 'payment', ReadyToPublish: 'publish', Published: 'published' }[item.reviewStatus] || 'prepare';

  // The dates can pass while this page is open. Then the card changes to "Choose new dates".
  function datesJustPassed() {
    const passed = (value) => Boolean(value) && utc(value) <= new Date();
    const waiting = ['AwaitingReply', 'AwaitingFees', 'ReadyToPublish'].includes(item.reviewStatus);
    const before = item.listingStartPassed || item.offerExpired;
    item.listingStartPassed ||= passed(item.publishAt);
    item.offerExpired ||= waiting && passed(offer?.publishAt);
    return !before && (waiting ? item.offerExpired : item.listingStartPassed);
  }

  function showNext() {
    const receipt = item.receipt ? `<h3>Publishing fee</h3><p>${fils(item.receipt.amountFils)}, paid on ${time(item.receipt.confirmedAt)}</p><p>Paid by ${item.receipt.method}</p>
      <a class="hhBtn isSoft" href="/admin/invoices/fee/${id}">Open receipt</a>` : '';
    next.innerHTML = parts[part()]() + lastReply() + receipt + '<small class="err" id="stepError"></small>';
  }

  /* ---------- Windows ---------- */
  function editWindow() {
    const form = sheet({
      title: 'Edit details and dates',
      body: field('title', 'Name of the activity', item.title, { extra: 'maxlength="150"' }) +
        field('description', 'What will people do?', item.description, { area: true, extra: 'maxlength="3000"' }) +
        `<div class="two">${field('priceJod', 'Ticket price, JOD', item.priceJod, { check: 'money', extra: 'inputmode="decimal"' })}
        ${field('capacity', 'Seats', item.capacity, { check: 'seats', extra: 'inputmode="numeric"' })}</div>
        <div class="two">${field('publishAt', 'Show it from', forField(item.publishAt), { type: 'datetime-local', check: 'date', help: 'Amman time' })}
        ${field('bookingClosesAt', 'Close bookings', forField(item.bookingClosesAt), { type: 'datetime-local', check: 'date', help: 'Amman time' })}</div>
        <label class="tick"><input type="checkbox" name="isHomepageFeatured" value="true" ${item.isHomepageFeatured ? 'checked' : ''}><span><strong>Also show it on the homepage</strong></span></label>` +
        hint('help', offer ? 'The offer you have now is replaced. Prepare a new one after you save.' : 'The organizer sees your changes in the offer.'),
      save(form) {
        const get = (name) => form.elements[name];
        const first = item.sessions[0]?.startsAt, start = get('publishAt'), end = get('bookingClosesAt');
        const now = forField(new Date().toISOString());
        const wrong = [
          [get('title'), get('title').value.trim().length < 3 && 'Write at least 3 letters.'],
          [get('description'), get('description').value.trim().length < 10 && 'Write at least 10 letters.'],
          [start, start.value <= now && 'Choose a time that hasn’t passed.'],
          [end, end.value <= start.value ? 'Bookings close after the activity is shown.' : first && end.value > forField(first) && `Close bookings before the first session, ${time(first)}.`]
        ].filter(([, text]) => text);
        wrong.forEach(([input, text]) => Workspace.show(input, text));
        if (wrong.length) { wrong[0][0].focus(); return false; }
        return step('proposal', { title: get('title').value, description: get('description').value, priceJod: get('priceJod').value,
          capacity: get('capacity').value, publishAt: start.value, bookingClosesAt: end.value, isHomepageFeatured: get('isHomepageFeatured').checked },
        'Saved. Prepare the offer when the details are right.');
      }
    });
    form.elements.title.focus();
  }

  // One window keeps one submission ID, so sending it twice is saved once.
  function writeForm(form, submissionId) {
    const data = new FormData();
    data.set('text', form.elements.text.value.trim());
    data.set('submissionId', submissionId);
    return data;
  }

  const windows = {
    edit: editWindow,
    write: (submissionId = crypto.randomUUID()) => sheet({
      title: 'Write to the organizer',
      body: (item.portalOrganizer ? '<p>The organizer reads it on the activity’s page and gets it by email.</p>'
        : `<p>It is sent to ${escapeHtml(item.submitterEmail)} from HobbyHub.</p>`) +
        field('text', 'Your message', `About “${item.title}”: `, { area: true, extra: 'maxlength="2000"' }),
      action: 'Send the message',
      async save(form) {
        const result = await send(`${url}/message`, writeForm(form, submissionId));
        Workspace.closeSheet();
        say(result.message);
        return false;
      }
    }),
    close: (submissionId = crypto.randomUUID()) => sheet({
      title: 'Close this request?',
      body: '<p>Nothing is published and nothing has to be paid. An organizer with an account sees this on the activity’s page.</p>' +
        field('text', 'Message to the organizer', `The dates of “${item.title}” have passed, so we closed this request. You are welcome to send it again with new dates.`,
          { area: true, help: item.portalOrganizer ? 'The organizer reads it on HobbyHub and by email. You can leave it empty.' : 'It is sent by email. Leave it empty to send nothing.', extra: 'maxlength="2000" data-optional' }),
      action: 'Close the request',
      async save(form) {
        const data = writeForm(form, submissionId);
        data.set('offerId', offer?.offerId ?? 0);
        const result = await send(`${url}/close`, data);
        reload(result.message);
        return false;
      }
    }),
    account: () => sheet({
      title: 'Where they pay the fee',
      body: '<p>The organizer sends the publishing fee to this HobbyHub account.</p>' +
        field('accountName', 'Account holder', offer.receivingAccountName || '', { check: 'name', extra: 'maxlength="120"' }) +
        field('provider', 'Bank or wallet', offer.receivingProvider || '', { check: 'name', extra: 'maxlength="100"' }) +
        field('accountNumber', 'IBAN', isIban(offer.receivingAccountNumber) ? offer.receivingAccountNumber : '', { check: 'iban', extra: 'maxlength="45" autocomplete="off"' }),
      action: 'Save account',
      save: (form) => step('offer', { accountName: form.elements.accountName.value, provider: form.elements.provider.value, method: 'cliq',
        accountNumber: cleanIban(form.elements.accountNumber.value) }, 'Account saved. Check the offer and send it.')
    }),
    reply: () => sheet({
      title: 'Record their answer',
      body: '<p>Use this when the organizer answers by phone, email or WhatsApp.</p>' +
        choose('decision', 'Their answer', [['Accepted', 'They accept the offer'], ['ChangesRequested', 'They want a change'], ['Declined', 'They decline the offer']]) +
        choose('channel', 'They answered by', [['email', 'Email'], ['whatsapp', 'WhatsApp'], ['phone', 'Phone']], item.preferredContact.toLowerCase()) +
        field('reference', 'What did they say, and when?', '', { area: true, extra: 'maxlength="300"' }) + tick('confirmed', 'This answer came from the organizer'),
      action: 'Save their answer',
      save: (form) => step('reply', { decision: form.elements.decision.value, channel: form.elements.channel.value,
        reference: form.elements.reference.value, confirmed: true }, 'Their answer was saved.')
    }),
    receipt: () => sheet({
      title: 'Record the payment',
      body: `<p>Expected amount: <strong>${fils(fee)}</strong></p>` +
        field('amountJod', 'Amount received, JOD', (fee / 1000).toFixed(3), { check: 'money', extra: 'inputmode="decimal"' }) +
        field('receivedOn', 'Received on', today(), { type: 'date', check: 'date', extra: `max="${today()}"` }) +
        field('reference', 'Transfer number', '', { help: 'Copy it from your bank or wallet.', extra: 'maxlength="100"' }) +
        tick('confirmed', 'I saw this amount in HobbyHub’s account'),
      action: 'Record the payment',
      save(form) {
        const date = form.elements.receivedOn;
        if (date.value > today()) { Workspace.show(date, 'This date hasn’t come yet.'); return false; }
        return step('receipt', { amountJod: form.elements.amountJod.value, receivedOn: date.value, reference: form.elements.reference.value,
          confirmed: true }, 'Payment recorded. You can publish the activity now.');
      }
    }),
    async copy() {
      try {
        await navigator.clipboard.writeText(offerText());
        say('Copied. Paste it in WhatsApp or an email.');
      } catch {
        sheet({ title: 'Copy the offer', body: `<textarea rows="12" readonly aria-label="The offer">${escapeHtml(offerText())}</textarea>` });
      }
    },
    email: () => sheet({ title: 'Send the offer by email?', body: `<p>It goes to ${escapeHtml(item.submitterEmail)}.</p>`, action: 'Send the email', save: () => step('email-offer', {}, 'The offer was sent by email.') })
  };
  // Steps without a window. The button waits for the answer.
  const quick = {
    prepare: () => step('offer', {}, 'The offer is ready. Check the fees, then send it.'),
    send: () => step('send-offer', {}, 'Sent. The organizer can answer from their account.'),
    schedule: () => step('schedule', {}, 'Done. Members see it on the chosen date.')
  };

  async function run(button, work) {
    button.disabled = true;
    put(find('#stepError'), '');
    try {
      await work();
    } catch (error) {
      put(find('#stepError'), error.message);
      button.disabled = false;
    }
  }

  showDetails();
  showNext();
  box.addEventListener('click', (event) => {
    const button = event.target.closest('[data-do]');
    if (!button) return;
    const name = button.dataset.do;
    if (quick[name] && datesJustPassed()) showNext();
    else if (quick[name]) run(button, quick[name]);
    else windows[name]();
  });
  find('#closeForm')?.addEventListener('submit', (event) => {
    event.preventDefault();
    if (Workspace.checkBox(event.target)) run(find('.hhBtn', event.target), () => step('close-payment', { confirmed: true }, 'Closed. You can choose new dates now.'));
  });
})();
