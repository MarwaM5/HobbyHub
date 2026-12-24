/* One next action per organizer request. Internal invoices stay behind this flow. */
window.AdminRequestFlow = (() => {
  const e = (value) => AdminUI.esc(value),
    money = (value) => HobbyHubService.money(value);
  const labels = {
    review: 'Review request',
    reply: 'Waiting for organizer reply',
    changes: 'Changes requested',
    declined: 'Declined',
    payment: 'Verify incoming fees',
    publish: 'Ready to schedule',
    published: 'Scheduled / published',
    expired: 'Offer expired',
  };
  let savedRequests = [];
  let loadError = false;

  async function load() {
    try {
      const response = await fetch('/admin/activity-requests');
      if (!response.ok || response.redirected) throw Error();
      savedRequests = await response.json();
      loadError = false;
    } catch {
      loadError = true;
    }
  }


  function savedCard(request) {
    const stage = request.offerExpired ? labels.expired : {
      Review: 'Review request', AwaitingReply: 'Waiting for organizer reply', ChangesRequested: 'Changes requested',
      Declined: 'Declined', AwaitingFees: 'Verify incoming fees', ReadyToPublish: 'Ready to schedule',
      Published: 'Scheduled / published',
    }[request.reviewStatus];
    const action = request.reviewStatus === 'Published' ? 'View approved request' : 'Continue request';
    return '<article class="adminPanel requestCard"><div><span class="adminBadge">' + e(stage) +
      '</span><h3>' + e(request.title) + '</h3><p>' + e(request.submittedBusinessName) + ' · ' +
      e(request.submitterEmail) + '</p></div><button class="adminBtn" data-saved-request="' +
      e(request.id) + '">' + e(action) + ' →</button></article>';
  }

  async function openSavedRequest(id, refresh, existingDialog) {
    try {
      const response = await fetch('/admin/activity-requests/' + encodeURIComponent(id));
      if (!response.ok || response.redirected) throw Error();
      const item = await response.json();
      const amman = new Intl.DateTimeFormat('en-GB', {
        timeZone: 'Asia/Amman', dateStyle: 'medium', timeStyle: 'short',
      });
      const time = utc => amman.format(new Date(utc.endsWith('Z') ? utc : utc + 'Z'));
      const row = (label, value) => value ? '<div><dt>' + e(label) + '</dt><dd>' + e(value) + '</dd></div>' : '';
      const contact = [item.submitterName, item.submitterEmail, item.submitterPhone].join(' · ');
      const receipt = [item.payoutAccountName, item.payoutMethod, item.payoutProvider, item.payoutAccountNumber]
        .filter(Boolean).join(' · ');
      const schedule = sessionSummary(item.sessions);
      const detail =
        '<details class="adminPanel"><summary>Activity & organizer details</summary><dl class="requestActivityFacts">' +
        row('Organizer', item.submittedBusinessName) + row('Contact', contact) + row('Preferred contact', item.preferredContact) +
        row('Submitted (Amman)', time(item.submittedAt)) + row('Description', item.description) + row('Message', item.message) +
        row('Experience', [item.activityType, item.hobby, item.level.replace('AllLevels', 'All levels')].join(' · ')) +
        row('Seats', item.capacity) + row('Ticket price', money(Math.round(item.priceJod * 1000))) +
        row('Delivery', item.delivery === 'InPerson' ? 'In person' : 'Online') + row('Venue', item.venueAddress) +
        row('Zoom link', item.zoomLink) + row('Zoom meeting ID', item.zoomMeetingId) + row('Zoom passcode', item.zoomPasscode) +
        row('Proposed listing starts (Amman)', time(item.publishAt)) + row('Booking closes (Amman)', time(item.bookingClosesAt)) +
        row('Home placement', item.isHomepageFeatured ? 'Requested' : 'Not requested') + row('Organizer account for booking payouts', receipt) +
        row('Sessions (Amman)', schedule) + '</dl>' +
        (item.coverImage?.startsWith('/activity-covers/') ? '<p><a href="' + e(item.coverImage) +
          '" target="_blank" rel="noopener">View submitted image ↗</a></p>' : '') +
        '</details>';
      showSavedWorkflow(id, item, detail, time, refresh, existingDialog);
    } catch {
      AdminUI.toast('Could not load the activity request. Try again.');
    }
  }

  function sessionSummary(sessions) {
    if (!sessions.length) return '';
    const zone = { timeZone: 'Asia/Amman' };
    const dates = new Intl.DateTimeFormat('en-GB', { ...zone, dateStyle: 'medium' });
    const times = new Intl.DateTimeFormat('en-GB', { ...zone, timeStyle: 'short' });
    const weekdays = new Intl.DateTimeFormat('en-GB', { ...zone, weekday: 'long' });
    const utc = value => new Date(value.endsWith('Z') ? value : value + 'Z');
    const start = utc(sessions[0].startsAt);
    const finish = utc(sessions.at(-1).startsAt);
    const days = [...new Set(sessions.map(session => weekdays.format(utc(session.startsAt))))].join(', ');
    const timeRanges = [...new Set(sessions.map(session =>
      times.format(utc(session.startsAt)) + '–' + times.format(utc(session.endsAt))))];
    return [dates.formatRange(start, finish), timeRanges.join(', '), days,
      sessions.length + (sessions.length === 1 ? ' session' : ' sessions')].join(' · ');
  }

  function publicationProgress(item, offer, fees) {
    const approved = item.reviewStatus === 'Published';
    const accepted = offer?.replyDecision === 'Accepted';
    const revising = item.reviewStatus === 'Review' || item.reviewStatus === 'ChangesRequested' || item.reviewStatus === 'Declined';
    const sent = !revising && !!offer?.sentAt;
    const paid = !!item.receipt && accepted && !revising;
    const states = [
      ['Review', !revising && offer ? 'Done' : 'Current'],
      ['Send offer', sent ? 'Done' : !revising && offer ? 'Current' : 'Upcoming'],
      ['Organizer reply', accepted && !revising ? 'Done' : sent ? 'Current' : 'Upcoming'],
      ['Publication fees', !revising && offer && fees === 0 ? 'Not required' : paid ? 'Done' :
        accepted && !revising ? 'Current' : 'Upcoming'],
      ['Publication', approved ? (item.publicationStarted ? 'Published' : 'Scheduled') :
        accepted && !revising && (fees === 0 || paid) ? 'Current' : 'Upcoming'],
    ];
    return states.map(([label, state], index) => {
      const tone = state === 'Current' ? 'current' :
        ['Done', 'Scheduled', 'Published'].includes(state) ? 'complete' : 'upcoming';
      const text = state === 'Current' && item.offerExpired ? 'Needs review' : state;
      return '<li class="' + tone + '"' + (state === 'Current' ? ' aria-current="step"' : '') +
        '><span class="requestStepNumber">' + (index + 1) + '</span><span><strong>' + label +
        '</strong><small>' + text + '</small></span></li>';
    }).join('');
  }

  function showSavedWorkflow(id, item, detail, time, refresh, existingDialog) {
    const offer = item.offer;
    const stage = item.offerExpired ? 'expired' : {
      Review: 'review', AwaitingReply: 'reply', ChangesRequested: 'changes', Declined: 'declined',
      AwaitingFees: 'payment', ReadyToPublish: 'publish', Published: 'published',
    }[item.reviewStatus];
    const fees = offer ? (offer.listingFeeFils + offer.homepageFeeFils) : 0;
    const progress = publicationProgress(item, offer, fees);
    const summary = offer ? '<dl class="requestOfferFacts">' +
      '<div><dt>Offer version</dt><dd>' + e(offer.versionNumber) + '</dd></div>' +
      '<div><dt>Listing fee</dt><dd>' + e(money(offer.listingFeeFils)) + '</dd></div>' +
      '<div><dt>Homepage fee</dt><dd>' + e(money(offer.homepageFeeFils)) + '</dd></div>' +
      '<div class="requestOfferTotal"><dt>Total publication fees</dt><dd>' + e(money(fees)) + '</dd></div></dl>' : '';
    let action = '';
    if (['review', 'changes', 'declined'].includes(stage)) {
      const heading = stage === 'changes' ? 'Revise the offer' : stage === 'declined' ? 'Offer declined' : 'Review the proposal';
      action = '<h3>' + heading + '</h3>' + (item.firstSessionPassed
        ? '<p>Ask the organizer to submit a new request with future session dates.</p>'
        : item.listingStartPassed
          ? '<p>The proposed listing start has passed. Update the dates before preparing an offer.</p>' +
            '<button class="adminBtn" id="sqlEdit">Update publication dates</button>'
          : '<p>Check the dates, activity and organizer details.</p>' +
            '<button class="adminBtn" id="sqlPrepare">Review &amp; prepare final offer</button>' +
            '<button class="adminBtn secondary" id="sqlEdit">Edit activity details</button>');
    }
    if (stage === 'expired') {
      action = '<h3>Publication window needs review</h3>' + (item.receipt
        ? '<p>Publication fees were already recorded. Review the saved receipt with the organizer before changing the offer.</p>'
        : ['Pending', 'Unknown'].includes(item.portalPaymentStatus)
        ? '<p>A CliQ payment for this offer was never completed. Close it before preparing a new version.</p>' +
          '<label class="adminWorkflowCheck"><input id="sqlNotReceived" type="checkbox"> I checked HobbyHub’s receiving account and this payment was not received.</label>' +
          '<button class="adminBtn" id="sqlClosePayment">Close unpaid attempt</button>'
        : item.firstSessionPassed
          ? '<p>Ask the organizer to submit a new request with future session dates.</p>'
          : '<p>Update the dates and prepare a new version for the organizer to approve.</p>' +
            '<button class="adminBtn" id="sqlEdit">Update publication dates</button>');
    }
    if (stage === 'reply') action = replyFields(item, offer, time, fees);
    if (stage === 'payment') {
      action = item.portalPaymentStatus
        ? '<h3>Publication payment</h3><p>JoPACC Sandbox attempt: <strong>' +
          e(item.portalPaymentStatus) + '</strong>. Check the payment from the organizer account.</p>'
        : item.publicationCheckoutEnabled && offer.replyChannel === 'Portal' && offer.receivingMethod === 'CliQ' &&
            /^JO[0-9]{2}[A-Z0-9]{26}$/.test((offer.receivingAccountNumber || '').replaceAll(' ', '').toUpperCase())
          ? '<h3>Publication payment</h3><p>Waiting for the organizer to pay this invoice through CliQ Sandbox.</p>'
          : receiptFields(fees);
    }
    if (stage === 'publish') {
      action = '<h3>Schedule publication</h3><p>The organizer approved. ' +
        (item.receipt?.executionMode === 'Demo' ? 'Publication payment recorded via CliQ Sandbox.' :
          fees > 0 ? 'Publication fees are recorded as received.' : 'No fixed publication fees are due.') +
        '</p><p>Display: ' + e(time(offer.publishAt)) + ' → ' + e(time(offer.bookingClosesAt)) +
        ' (Amman time).</p><button class="adminBtn" id="sqlSchedule">Approve &amp; schedule publication →</button>';
    }
    if (stage === 'published') {
      action = item.publicationStarted
        ? '<h3>Activity published</h3><p>The activity follows the approved display and booking window.</p>'
        : '<h3>Publication scheduled</h3><p>Listing starts ' + e(time(item.publishAt)) + ' (Amman).</p>';
    }
    const replyLabel = { Accepted: 'Offer accepted', ChangesRequested: 'Changes requested', Declined: 'Offer declined' };
    const recordedReply = offer?.replyDecision ? '<section class="requestReplyNote"><strong>' +
      e(replyLabel[offer.replyDecision]) + '</strong><small>' +
      e(offer.replyChannel === 'Portal' ? 'Reply from organizer portal' : offer.replyChannel) + '</small>' +
      (offer.replyReference ? '<p>' + e(offer.replyReference) + '</p>' : '') + '</section>' : '';
    const receipt = item.receipt ? '<details class="adminPanel"><summary>Publication receipt &amp; invoice</summary>' +
      '<p>' + (item.receipt.executionMode === 'Demo' ? 'Amount: ' : 'Received: ') + e(money(item.receipt.amountFils)) + ' · ' + e(time(item.receipt.confirmedAt).split(',')[0]) + '</p>' +
      '<p>Reference: ' + e(item.receipt.transferReference) + '</p><p>Internal invoice: ' + e(item.receipt.invoiceNumber) +
      '</p></details>' : '';
    const body =
       '<ol class="requestProgress" aria-label="Publication progress">' + progress + '</ol><section class="adminPanel requestCurrent">' +
      action + recordedReply + summary +
      '</section>' + detail + receipt + '<p id="sqlError" class="adminFormError" role="alert" hidden></p>';
    const box = existingDialog || AdminUI.dialog('Activity request — ' + item.title, body);
    if (existingDialog) {
      box.querySelector('.adminDialogBody').innerHTML = body;
      box.querySelector('.adminDialogHead h2').textContent = 'Activity request — ' + item.title;
      box.querySelector('.adminDialogHead [data-close]').focus({ preventScroll: true });
    }
    box.classList.add('adminRequestDialog');
    const get = id => box.querySelector('#' + id);
    function error(message) {
      get('sqlError').textContent = message;
      get('sqlError').hidden = false;
      get('sqlError').scrollIntoView({ block: 'nearest' });
    }
    async function save(button, endpoint, fields, dialog = box) {
      button.disabled = true;
      try {
        const data = new FormData();
        data.set('offerId', offer?.offerId ?? 0);
        const token = document.querySelector('#accountLogoutForm input[name="__RequestVerificationToken"]');
        data.set('__RequestVerificationToken', token.value);
        for (const [key, value] of Object.entries(fields)) data.set(key, value);
        const response = await fetch('/admin/activity-requests/' + encodeURIComponent(id) + '/' + endpoint,
          { method: 'POST', body: data });
        if (!response.ok || response.redirected) {
          const failure = await response.json().catch(() => null);
          throw Error(failure?.message || 'Could not save the request. Try again.');
        }
        if (dialog !== box) dialog.close();
        await load();
        refresh();
        if (box.open) await openSavedRequest(id, refresh, box);
        if (endpoint === 'send-offer')
          AdminUI.toast('Offer sent. It is now available in the organizer’s account.');
        if (endpoint === 'offer' && fields.accountNumber)
          AdminUI.toast('Receiving details saved. Review and send the updated offer.');
      } catch (failure) {
        const message = dialog.querySelector('[role="alert"]');
        message.textContent = failure.message;
        message.hidden = false;
        message.scrollIntoView({ block: 'nearest' });
      } finally {
        button.disabled = false;
      }
    }
    get('sqlPrepare')?.addEventListener('click', event => save(event.currentTarget, 'offer', {}));
    get('sqlSendOffer')?.addEventListener('click', event => save(event.currentTarget, 'send-offer', {}));
    get('sqlEmailOffer')?.addEventListener('click', event => {
      const button = event.currentTarget;
      AdminUI.dialog('Send offer by email?',
        '<p>Send version ' + e(offer.versionNumber) + ' to <strong>' + e(item.submitterEmail) + '</strong>?</p>',
        () => save(button, 'email-offer', {}));
    });
    get('sqlCopy')?.addEventListener('click', async () => {
      if (fees > 0 && !offer.receivingMethod) {
        error('Save HobbyHub’s receiving details before sharing this offer.');
        return;
      }
      const text = get('sqlOffer');
      try {
        await navigator.clipboard.writeText(text.value);
        AdminUI.toast('Offer copied. Send it using the agreed contact method.');
      } catch {
        text.focus();
        text.select();
      }
    });
    const identifier = get('sqlIdentifier');
    function validateAccountNumber() {
      identifier.setCustomValidity('');
      if (item.portalOrganizer) {
        identifier.value = identifier.value.replaceAll(' ', '').toUpperCase();
        if (!/^JO[0-9]{2}[A-Z0-9]{26}$/.test(identifier.value))
          identifier.setCustomValidity('Enter HobbyHub’s Jordanian IBAN starting with JO.');
        return;
      }
      if (!identifier.value) return;
      try {
        validateOrganizerPayout({ name: 'Account holder', provider: 'Provider',
          method: get('sqlMethod').value, identifier: identifier.value });
      } catch (failure) {
        identifier.setCustomValidity(failure.message);
      }
    }
    identifier?.addEventListener('input', validateAccountNumber);
    get('sqlMethod')?.addEventListener('change', validateAccountNumber);
    get('sqlAccount')?.addEventListener('click', event => {
      validateAccountNumber();
      if (!identifier.reportValidity()) return;
      save(event.currentTarget, 'offer', {
        accountName: get('sqlHolder').value, method: get('sqlMethod').value,
        provider: get('sqlProvider').value, accountNumber: identifier.value,
      });
    });
    get('sqlReply')?.addEventListener('click', event => save(event.currentTarget, 'reply', {
      decision: get('sqlDecision').value, channel: get('sqlChannel').value, reference: get('sqlReference').value,
      confirmed: get('sqlConfirmed').checked,
    }));
    get('sqlReceipt')?.addEventListener('click', event => save(event.currentTarget, 'receipt', {
      amountJod: get('sqlAmount').value, receivedOn: get('sqlReceivedOn').value,
      reference: get('sqlTransferReference').value, confirmed: get('sqlFunds').checked,
    }));
    get('sqlSchedule')?.addEventListener('click', event => save(event.currentTarget, 'schedule', {}));
    get('sqlClosePayment')?.addEventListener('click', event => save(event.currentTarget, 'close-payment', {
      confirmed: get('sqlNotReceived').checked,
    }));
    get('sqlEdit')?.addEventListener('click', () => editProposal(item, save));
  }

  function field(id, label, input) {
    return '<div class="adminField"><label for="' + id + '">' + label + '</label>' + input + '</div>';
  }

  function choice(id, label, options, selected) {
    return field(id, label, '<select id="' + id + '">' + options.map(([value, text]) =>
      '<option value="' + e(value) + '"' + (selected === value ? ' selected' : '') + '>' + e(text) + '</option>').join('') +
      '</select>');
  }

  function input(id, label, value, attributes = '') {
    return field(id, label, '<input id="' + id + '" value="' + e(value ?? '') + '" ' + attributes + '>');
  }

  function receiptFields(fees) {
    const today = new Intl.DateTimeFormat('sv-SE', { timeZone: 'Asia/Amman', dateStyle: 'short' }).format(new Date());
    return '<h3>Verify publication fees</h3><p>Organizer approval is recorded. Verify the transfer in HobbyHub’s receiving account before continuing.</p>' +
      '<p><strong>Expected: ' + e(money(fees)) + '</strong></p><div class="adminFormGrid">' +
      input('sqlAmount', 'Amount received (JOD)', fees / 1000, 'type="number" min="0" step=".001"') +
      input('sqlReceivedOn', 'Received on', '', 'type="date" max="' + e(today) + '"') +
      input('sqlTransferReference', 'Transfer reference', '', 'maxlength="100"') +
      '</div><label class="adminWorkflowCheck"><input id="sqlFunds" type="checkbox"> I checked HobbyHub’s bank or wallet account and confirmed this amount was received.</label>' +
      '<button class="adminBtn" id="sqlReceipt">Record receipt &amp; continue →</button>';
  }

  function replyFields(item, offer, time, fees) {
    const contact = item.preferredContact === 'Email' ? item.submitterEmail : item.submitterPhone;
    const account = [offer.receivingAccountName, offer.receivingMethod, offer.receivingProvider, offer.receivingAccountNumber];
    const text = [
      'HobbyHub activity offer · Version ' + offer.versionNumber, item.title, 'Organizer: ' + item.submittedBusinessName,
      'Publication: ' + time(offer.publishAt) + ' → ' + time(offer.bookingClosesAt) + ' (Amman)',
      'Home placement: ' + (offer.isHomepageFeatured ? 'Included' : 'Not included'),
      'Ticket: ' + money(offer.ticketPriceFils) + ' · Commission: ' + offer.commissionPercent + '%',
      'Listing fee: ' + money(offer.listingFeeFils), 'Homepage placement fee: ' + money(offer.homepageFeeFils),
      'Total publication fees: ' + money(fees),
      fees > 0 ? (offer.receivingMethod ? 'Pay HobbyHub: ' + account.filter(Boolean).join(' · ') : 'Receiving details pending.') : 'No fixed publication payment due.',
      'Please reply before ' + time(offer.publishAt) + ' (Amman) to confirm, request changes, or decline this offer.',
    ].join('\n');
    const savedIdentifier = offer.receivingAccountNumber || '';
    const savedIban = /^JO[0-9]{2}[A-Z0-9]{26}$/.test(savedIdentifier.replaceAll(' ', '').toUpperCase());
    const receivingReady = item.portalOrganizer ? savedIban : !!offer.receivingMethod;
    const receivingOpen = fees > 0 && !receivingReady ? ' open' : '';
    const receivingSummary = receivingReady
      ? '<div class="requestReplyNote"><strong>Saved receiving details · Version ' + e(offer.versionNumber) +
        '</strong><p>' + e(account.filter(Boolean).join(' · ')) + '</p></div>'
      : '<p>Add HobbyHub’s receiving details before sending this offer.</p>';
    const viaEmail = item.preferredContact === 'Email';
    const viaWhatsApp = item.preferredContact === 'WhatsApp';
    const whatsAppNumber = viaWhatsApp ? jordanianWhatsAppNumber(item.submitterPhone) : null;
    const whatsAppButton = whatsAppNumber && (fees === 0 || offer.receivingMethod)
      ? '<a class="adminBtn" href="https://wa.me/' + whatsAppNumber + '?text=' + e(encodeURIComponent(text)) +
        '" target="_blank" rel="noopener noreferrer">Open in WhatsApp ↗</a>'
      : '';
    const emailStatus = viaEmail && offer.sentAt
      ? '<p>Version ' + e(offer.versionNumber) + ' emailed on ' + e(time(offer.sentAt)) + ' (Amman).</p>'
      : '';
    const emailButton = viaEmail && !offer.sentAt
      ? '<button class="adminBtn" type="button" id="sqlEmailOffer">Send offer by email</button>'
      : '';
    const receivingFields = (fees > 0 ? receivingSummary + '<details' + receivingOpen + '><summary>Edit HobbyHub receiving details</summary>' +
        '<p>' + (item.portalOrganizer ? 'For CliQ Sandbox checkout, enter HobbyHub’s sandbox test IBAN.' :
          'Enter HobbyHub’s receiving details to include them in the offer.') + '</p><div class="adminFormGrid">' +
        input('sqlHolder', 'Account holder', offer.receivingAccountName, 'maxlength="120"') +
        choice('sqlMethod', 'Method', [['cliq','CliQ']], offer.receivingMethod?.toLowerCase()) +
        input('sqlProvider', 'Bank or wallet provider', offer.receivingProvider, 'maxlength="100"') +
        input('sqlIdentifier', item.portalOrganizer ? 'HobbyHub IBAN' : 'Receiving alias / mobile / IBAN',
          item.portalOrganizer && !savedIban ? '' : savedIdentifier, 'maxlength="120"') +
        '</div><button class="adminBtn secondary" id="sqlAccount">Update account &amp; offer</button></details>' : '');
    if (item.portalOrganizer) {
      return '<h3>' + (offer.sentAt ? 'Waiting for the organizer' : 'Send offer to organizer') + '</h3><p>' + (offer.sentAt
        ? 'Version ' + e(offer.versionNumber) + ' is available in the organizer’s account. Waiting for their reply.'
        : 'Send version ' + e(offer.versionNumber) + ' to the organizer’s HobbyHub account.') + '</p>' +
        (!offer.sentAt && (fees === 0 || receivingReady)
          ? '<button class="adminBtn" type="button" id="sqlSendOffer">Send to organizer</button>' : '') +
        '<button class="adminBtn secondary" id="sqlEdit">Edit activity details</button>' + receivingFields;
    }
    return '<h3>Confirm with the organizer</h3><p>' + (viaEmail ? 'Organizer email: <strong>' : 'Share this offer with <strong>') + e(contact) +
      '</strong>. Record the actual reply when it arrives.</p>' + emailStatus +
      '<textarea id="sqlOffer" readonly rows="9" style="width:100%">' +
      e(text) + '</textarea>' + emailButton + whatsAppButton + '<button class="adminBtn secondary" id="sqlCopy">Copy offer</button>' +
      '<button class="adminBtn secondary" id="sqlEdit">Edit activity details</button>' +
      receivingFields +
      '<div class="adminFormGrid">' +
      choice('sqlDecision', 'Organizer reply', [['Accepted','Accepted'],['ChangesRequested','Requested changes'],['Declined','Declined']]) +
      choice('sqlChannel', 'Received through', [['email','Email'],['whatsapp','WhatsApp'],['phone','Phone']], item.preferredContact.toLowerCase()) +
      input('sqlReference', 'Dated reply / conversation reference', '', 'maxlength="300"') +
      '</div><label class="adminWorkflowCheck"><input id="sqlConfirmed" type="checkbox"> I received this response from the organizer.</label>' +
      '<button class="adminBtn" id="sqlReply">Record organizer reply →</button>';
  }

  function editProposal(item, save) {
    const formatter = new Intl.DateTimeFormat('sv-SE', { timeZone: 'Asia/Amman', year: 'numeric', month: '2-digit',
      day: '2-digit', hour: '2-digit', minute: '2-digit', hourCycle: 'h23' });
    const local = utc => formatter.format(new Date(utc.endsWith('Z') ? utc : utc + 'Z')).replace(' ', 'T');
    const box = AdminUI.dialog('Edit activity details', '<form class="adminFormGrid">' +
      input('sqlTitle', 'Title', item.title, 'required minlength="3" maxlength="150"') +
      field('sqlDescription', 'Description', '<textarea id="sqlDescription" required minlength="10" maxlength="3000">' + e(item.description) + '</textarea>') +
      input('sqlPrice', 'Ticket price (JOD)', item.priceJod, 'type="number" min="0" step=".001" required') +
      input('sqlCapacity', 'Seats', item.capacity, 'type="number" min="1" max="100000" required') +
      input('sqlStart', 'Display starts (Amman)', local(item.publishAt), 'type="datetime-local" required') +
      input('sqlDeadline', 'Booking deadline (Amman)', local(item.bookingClosesAt), 'type="datetime-local" required') +
      '<label class="adminWorkflowCheck"><input id="sqlFeatured" type="checkbox"' + (item.isHomepageFeatured ? ' checked' : '') +
      '> Homepage placement</label><p class="adminFormError adminFull" role="alert" hidden></p>' +
      '<div class="adminFormActions adminFull"><button class="adminBtn" type="submit">Save draft</button></div></form>');
    box.querySelector('form').addEventListener('submit', event => {
      event.preventDefault();
      const get = id => box.querySelector('#' + id);
      save(box.querySelector('[type=submit]'), 'proposal', {
        title: get('sqlTitle').value, description: get('sqlDescription').value, priceJod: get('sqlPrice').value,
        capacity: get('sqlCapacity').value, publishAt: get('sqlStart').value, bookingClosesAt: get('sqlDeadline').value,
        isHomepageFeatured: get('sqlFeatured').checked,
      }, box);
    });
  }

  function inbox(messages) {
    const proposals = savedRequests.map(savedCard).join('');
    const enquiries = messages === null
      ? '<p role="alert">Could not load general messages. Refresh the page to try again.</p>'
      : messages.map(item => `<article class="adminModerationPost"><strong>${e(item.name)} · ${e(item.email)}</strong><p>${e(item.message)}</p></article>`).join('');
    return `<div class="requestIntro"><h2>Activity requests</h2><p>Review → organizer approval → fees received if due → schedule publication.</p></div><div class="requestCards">${loadError ? '<p role="alert">Could not load activity requests. Refresh the page to try again.</p>' : proposals || '<p>No activity requests yet.</p>'}</div><details class="adminPanel" id="generalMessages"><summary>General messages${messages === null ? '' : ' (' + messages.length + ')'}</summary>${enquiries}</details>`;
  }
  function bind(host, s, refresh) {
    host
      .querySelectorAll('[data-saved-request]')
      .forEach((b) => b.addEventListener('click', () => openSavedRequest(b.dataset.savedRequest, refresh)));
  }
  return { load, inbox, bind, open: openSavedRequest, records: () => savedRequests };
})();
