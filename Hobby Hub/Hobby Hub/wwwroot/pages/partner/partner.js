/* Submit the existing organizer form to HobbyHub. */
document.addEventListener('DOMContentLoaded', () => {
  mountSharedUi({ active: 'partner' });
  const get = (id) => document.getElementById(id),
    form = get('contactForm'),
    host = get('contactActivityFields'),
    feedback = get('contactFeedback');
  const inputs = [...host.querySelectorAll('[data-request-field]')],
    featured = get('requestFeatured'),
    terms = get('requestTerms');
  let coverUrl = null,
    coverBlob = null,
    coverReady = Promise.resolve();
  const business = () => true;
  const hobby = get('request-hobbyId');
  const catalog = JSON.parse(get('partnerCatalog').textContent);
  hobby.innerHTML =
    '<option value="">Choose a hobby</option>' +
    catalog
      .map(
        (c) =>
          `<optgroup label="${escapeHtml(c.name)}">${c.hobbies
            .map((h) => `<option value="${escapeHtml(h.id)}">${escapeHtml(h.name)}</option>`)
            .join('')}</optgroup>`,
      )
      .join('');
  const draftKey = 'hobbyhub.partner.request-draft';
  const draftFields = [
    'contactName', 'contactEmail', 'contactBusinessName', 'contactPhone', 'contactMessage',
    'request-title', 'request-type', 'request-hobbyId', 'request-level', 'request-description',
    'request-seats', 'request-priceJod', 'request-date', 'request-endDate', 'request-time',
    'request-endTime', 'request-delivery', 'request-location', 'request-publishAt',
    'request-bookingClosesAt', 'requestFeatured', 'requestContactMethod', 'requestTerms', 'payoutMethod',
  ].map(get);
  const sessionDays = [...host.querySelectorAll('[data-session-day]')];

  function saveDraft() {
    const fields = Object.fromEntries(draftFields.map(field =>
      [field.id, field.type === 'checkbox' ? field.checked : field.value]));
    const days = sessionDays.filter(field => field.checked).map(field => field.dataset.sessionDay);
    try {
      sessionStorage.setItem(draftKey, JSON.stringify({ fields, days, hadCover: Boolean(coverUrl) }));
    } catch {
      // Submission still works when browser storage is unavailable.
    }
  }

  function restoreDraft() {
    try {
      const draft = JSON.parse(sessionStorage.getItem(draftKey));
      if (!draft?.fields || !Array.isArray(draft.days)) return null;
      for (const field of draftFields) {
        const value = draft.fields[field.id];
        if (field.type === 'checkbox') field.checked = value === true;
        else if (typeof value === 'string') field.value = value;
      }
      for (const field of sessionDays) field.checked = draft.days.includes(field.dataset.sessionDay);
      return draft;
    } catch {
      return null;
    }
  }

  function clearDraft() {
    try {
      sessionStorage.removeItem(draftKey);
    } catch {
      // Storage may be blocked by the browser.
    }
  }

  const restoredDraft = restoreDraft();
  enhanceHobbySelect(hobby);
  get('requestTariffs').innerHTML =
    `<p><b>Paid activity:</b> ${platformSettings.defaultCommissionPercent}% per paid booking, no daily listing fee.</p><p><b>Free activity:</b> ${escapeHtml(HobbyHubService.money(platformSettings.requestPricing.freeListingDailyFils))} per day for listing.</p><p><b>Homepage:</b> add ${escapeHtml(HobbyHubService.money(platformSettings.requestPricing.homepageDailyFils))} per day for the same listing period.</p><small>Estimated rates. A day is 24 hours; partial days are prorated by the actual hours, rounded to the nearest fils. Admin confirms the final offer.</small>`;
  function requestValue() {
    const a = Object.fromEntries(
      inputs
        .filter((input) => !input.disabled)
        .map((input) => [input.dataset.requestField, input.value.trim()]),
    );
    a.isFeatured = featured.checked;
    a.acceptedTerms = terms.checked;
    a.sessionDays = [...host.querySelectorAll('[data-session-day]')]
      .filter((input) => input.checked)
      .map((input) => Number(input.dataset.sessionDay));
    if (a.isFeatured) {
      a.featuredStartsAt = a.publishAt;
      a.featuredEndsAt = a.bookingClosesAt;
    }
    return a;
  }
  function message(text, error = false) {
    feedback.textContent = text;
    feedback.hidden = false;
    feedback.classList.toggle('isError', error);
    feedback.setAttribute('role', error ? 'alert' : 'status');
  }
  function errorFor(id, text) {
    const input = get(id);
    input.setCustomValidity(text);
    input.setAttribute('aria-invalid', String(Boolean(text)));
    let error = get(id + 'LiveError');
    if (!error) {
      error = document.createElement('small');
      error.id = id + 'LiveError';
      error.className = 'fieldError';
      error.setAttribute('aria-live', 'polite');
      input.parentElement.appendChild(error);
      input.setAttribute('aria-describedby', error.id);
    }
    error.textContent = text;
  }
  function updateSchedule() {
    const start = activityRequestClock(get('request-time').value),
      end = activityRequestClock(get('request-endTime').value);
    errorFor('request-endTime', start && end && end <= start
      ? 'Session end time must be after its start time on the same day.'
      : '');
    const first = get('request-date'),
      last = get('request-endDate');
    last.setCustomValidity('');
    if (first.value) {
      last.min = first.value;
      if (!last.value) last.value = first.value;
    }
    const days = [...host.querySelectorAll('[data-session-day]')];
    if (first.value && !days.some((input) => input.checked)) {
      const d = new Date(first.value + 'T00:00:00Z').getUTCDay();
      days.find((input) => Number(input.dataset.sessionDay) === d)?.click?.();
    }
    const selected = days.filter((input) => input.checked).map((input) => Number(input.dataset.sessionDay));
    get('request-duration').value = '';
    get('request-sessions').value = '';
    get('request-meetingDays').value = '';
    if (!first.value || !last.value || !selected.length) {
      get('requestScheduleHelp').textContent =
        'Choose the first and last dates, then select the session days.';
      return;
    }
    try {
      const s = calculateRequestSchedule(first.value, last.value, selected);
      get('request-duration').value = s.duration;
      get('request-sessions').value = s.sessions;
      get('request-meetingDays').value = s.meetingDays;
      get('requestScheduleHelp').textContent = s.sessions + ' · ' + s.meetingDays;
      errorFor('request-endDate', '');
    } catch (error) {
      get('requestScheduleHelp').textContent = error.message;
      errorFor('request-endDate', error.message);
    }
  }
  const ammanDateTime = new Intl.DateTimeFormat('sv-SE', {
    timeZone: 'Asia/Amman', year: 'numeric', month: '2-digit', day: '2-digit',
    hour: '2-digit', minute: '2-digit', hourCycle: 'h23',
  });
  function updatePeriod() {
    const first = get('request-date').value,
      startTime = activityRequestClock(get('request-time').value),
      close = get('request-bookingClosesAt'),
      start = get('request-publishAt');
    const sessionStart = first && startTime ? first + 'T' + startTime : '';
    const oldLimit = close.max;

    close.max = sessionStart;
    // Default to the first session, while preserving a deadline the organizer entered.
    if (sessionStart && (!close.value || close.value === oldLimit)) {
      close.value = sessionStart;
    }
    start.max = close.value;
    const ammanNow = ammanDateTime.format(new Date()).replace(' ', 'T');
    const startError = start.value && start.value <= ammanNow
      ? 'Choose a display start after the current time in Amman.'
      : '';
    errorFor('request-publishAt', startError);
    errorFor('request-bookingClosesAt', '');
    const raw = get('request-priceJod').value;
    let amount = null;
    try {
      amount = HobbyHubService.toFils(raw);
      const q = HobbyHubService.split(amount, 15);
      get('requestFeePreview').textContent =
        amount === 0
          ? 'Free for attendees. Your organization pays the publication fee shown below.'
          : `For each ${HobbyHubService.money(amount)} paid booking: HobbyHub ${HobbyHubService.money(q.commissionFils)} · Your share ${HobbyHubService.money(q.payableFils)}. Publication/homepage charges are shown separately.`;
    } catch {
      get('requestFeePreview').textContent =
        'Enter a ticket price, or 0 for a free activity, to see your fees.';
    }
    if (startError) {
      get('requestPeriod').textContent = startError;
      get('requestFeeTotal').textContent = 'Check your display dates to calculate the total.';
      return;
    }
    if (!start.value || !close.value || amount === null) {
      get('requestPeriod').textContent = !start.value || !close.value
        ? 'Choose the display start and booking deadline. Homepage placement uses the same period.'
        : 'Enter a ticket price, or 0 for a free activity, to calculate display fees.';
      get('requestFeeTotal').textContent = 'Your total display fees will appear here.';
      return;
    }
    try {
      const a = requestValue(),
        q = quoteActivityPublication({ ...a, time: startTime }, undefined, { checkSession: Boolean(sessionStart) });
      get('requestPeriod').textContent =
        'Display period: ' +
        formatDisplayPeriod(q.publicationHours) +
        (featured.checked ? ' · Same period on the homepage' : '');
      get('requestFeeTotal').innerHTML =
        `<strong>Total display fees: ${escapeHtml(HobbyHubService.money(q.totalFils))}</strong><span>Free-activity listing: ${escapeHtml(HobbyHubService.money(q.listingFeeFils))}</span><span>Homepage placement: ${escapeHtml(HobbyHubService.money(q.featuredFeeFils))}</span><small>Separate from the ${platformSettings.defaultCommissionPercent}% commission on paid bookings. No booking commission on free registrations.</small>`;
      errorFor('request-bookingClosesAt', '');
    } catch (error) {
      get('requestPeriod').textContent = error.message;
      get('requestFeeTotal').textContent = 'Check your display dates to calculate the total.';
      errorFor('request-bookingClosesAt', error.message);
    }
  }
  function payoutHint() {
    const method = get('payoutMethod').value;
    get('payoutIdentifierLabel').textContent =
      method === 'bank'
        ? 'IBAN *'
        : method === 'cliq'
          ? 'CliQ alias, email or mobile *'
          : 'Wallet mobile number *';
    get('payoutIdentifier').placeholder =
      method === 'bank' ? 'JO…' : method === 'cliq' ? 'Your registered CliQ alias' : '0791234567';
    get('payoutIdentifier').maxLength = method === 'bank' ? 34 : method === 'wallet' ? 14 : 80;
  }
  function update() {
    const active = business();
    host.hidden = !active;
    get('contactBusinessFields').hidden = !active;
    get('contactBusinessName').required = active;
    get('contactPhone').required = active;
    get('contactPhone').disabled = !active;
    get('contactBusinessName').disabled = !active;
    get('contactMessage').required = !active;
    inputs.forEach((input) => (input.disabled = !active));
    featured.disabled = !active;
    terms.disabled = !active;
    get('requestCover').disabled = !active;
    get('requestContactMethod').disabled = !active;
    get('request-onlineProvider').value = 'zoom';
    const online = get('request-delivery').value === 'online',
      zoom = online && get('request-onlineProvider').value === 'zoom';
    for (const [key, show] of [
      ['onlineProvider', online],
      ['location', !online],
      ['zoomUrl', zoom],
      ['zoomMeetingId', zoom],
      ['zoomPasscode', zoom],
    ]) {
      const input = get('request-' + key);
      input.disabled = !active || !show;
      input.closest('.fieldGroup').hidden = !show;
      if (['zoomUrl', 'zoomMeetingId', 'location'].includes(key)) input.required = show;
    }
    get('requestOnlineInfo').hidden = !online;
    get('requestZoomFields').hidden = !zoom;

    const paid =
      active && get('request-priceJod').value.trim() !== '' && Number(get('request-priceJod').value) > 0;
    get('requestPayout').hidden = !paid;
    for (const id of ['payoutName', 'payoutMethod', 'payoutProvider', 'payoutIdentifier']) {
      get(id).disabled = !paid;
      get(id).required = paid;
    }
    host.querySelectorAll('[data-session-day]').forEach((input) => (input.disabled = !active));
    document.querySelector('.contactSubmit').innerHTML = active
      ? 'Submit activity request <span>→</span>'
      : 'Send message <span>→</span>';
    updateSchedule();
    updatePeriod();
    payoutHint();
  }
  function phone() {
    const input = get('contactPhone');
    const text = input.value && !isJordanianMobile(input.value) ? jordanianMobileError : '';
    input.setCustomValidity(text);
    input.setAttribute('aria-invalid', String(Boolean(text)));
    get('phoneError').textContent = text;
  }
  bindJordanianMobile(get('contactPhone'), phone);
  get('contactPhone').addEventListener('blur', phone);
  for (const id of ['contactName', 'contactEmail', 'contactBusinessName'])
    get(id).addEventListener('blur', () => {
      const value = get(id).value.trim();
      let text = '';
      if (value && id === 'contactEmail' && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value))
        text = 'Enter a valid email, for example name@example.com.';
      else if (value && id !== 'contactEmail' && (value.length < 2 || !/[\p{L}]/u.test(value)))
        text = 'Use a name with at least two characters and letters.';
      errorFor(id, text);
    });
  get('request-seats').addEventListener('keydown', (event) => {
    if (['e', 'E', '+', '-', '.'].includes(event.key)) event.preventDefault();
  });
  get('request-seats').addEventListener('input', () => {
    const input = get('request-seats'),
      n = Number(input.value);
    errorFor(
      input.id,
      input.value && (!Number.isInteger(n) || n < 1 || n > 100000)
        ? 'Choose a whole number of seats from 1 to 100000.'
        : '',
    );
  });
  get('request-priceJod').addEventListener('input', () => {
    try {
      if (get('request-priceJod').value) HobbyHubService.toFils(get('request-priceJod').value);
      errorFor('request-priceJod', '');
    } catch {
      errorFor(
        'request-priceJod',
        'Use 0 for a free activity, or a positive JOD amount with up to 3 decimals.',
      );
    }
  });
  get('request-zoomMeetingId').addEventListener('input', () => {
    const input = get('request-zoomMeetingId');
    input.value = input.value.replace(/\D/g, '').slice(0, 11);
    errorFor(
      input.id,
      input.value && !/^\d{9,11}$/.test(input.value) ? 'Zoom meeting IDs contain 9–11 digits.' : '',
    );
  });
  get('request-zoomUrl').addEventListener('input', () => {
    const input = get('request-zoomUrl');
    let valid = false;
    try {
      const url = new URL(input.value);
      valid = url.protocol === 'https:' && /(^|\.)zoom\.us$|(^|\.)zoom\.com$/.test(url.hostname);
      const id = url.pathname.match(/\/j\/(\d{9,11})(?:\/|$)/);
      if (valid && id) {
        get('request-zoomMeetingId').value = id[1];
        errorFor('request-zoomMeetingId', '');
      }
    } catch {}
    errorFor(input.id, input.value && !valid ? 'Use a valid HTTPS Zoom meeting link.' : '');
  });
  for (const id of ['payoutName', 'payoutProvider'])
    get(id).addEventListener('blur', () => {
      if (!get('requestPayout').hidden)
        errorFor(id, get(id).value.trim().length < 2 ? 'Enter at least two characters.' : '');
    });
  function recipientIdentifier() {
    if (get('requestPayout').hidden) return;
    try {
      validateOrganizerPayout({
        name: 'Account holder',
        method: get('payoutMethod').value,
        provider: 'Provider',
        identifier: get('payoutIdentifier').value,
      });
      errorFor('payoutIdentifier', '');
    } catch (error) {
      errorFor('payoutIdentifier', error.message);
    }
  }
  get('payoutIdentifier').addEventListener('blur', recipientIdentifier);
  get('payoutIdentifier').addEventListener('input', () => {
    const input = get('payoutIdentifier'),
      method = get('payoutMethod').value;
    if (method === 'wallet') {
      let digits = input.value.replace(/\D/g, '');
      if (digits.startsWith('962')) digits = '0' + digits.slice(3);
      input.value = digits.slice(0, 10);
    } else if (method === 'bank')
      input.value = input.value
        .replace(/[^a-zA-Z0-9]/g, '')
        .toUpperCase()
        .slice(0, 34);
    if (input.value) recipientIdentifier();
    else errorFor('payoutIdentifier', '');
  });
  get('payoutMethod').addEventListener('change', () => {
    payoutHint();
    get('payoutIdentifier').value = '';
    errorFor('payoutIdentifier', '');
  });
  get('contactTopic').addEventListener('change', update);
  host.addEventListener('change', update);
  host.addEventListener('input', () => {
    updateSchedule();
    updatePeriod();
  });
  get('request-priceJod').addEventListener('input', update);
  get('contactMessage').addEventListener(
    'input',
    () => (get('messageCount').textContent = get('contactMessage').value.length + ' / 1000'),
  );
  get('requestCover').addEventListener('change', (event) => {
    coverBlob = null;
    coverReady = Promise.resolve();
    const file = event.target.files?.[0];
    if (coverUrl) URL.revokeObjectURL(coverUrl);
    coverUrl = null;
    get('requestImagePreview').hidden = true;
    if (!file) return;
    if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type) || file.size > 5 * 1024 * 1024) {
      event.target.value = '';
      message('Choose a JPG, PNG or WebP image up to 5 MB.', true);
      return;
    }
    coverUrl = URL.createObjectURL(file);
    const selectedUrl = coverUrl;
    coverReady = new Promise((resolve, reject) => {
      const image = new Image();
      image.onload = () => {
        try {
          const canvas = document.createElement('canvas'),
            scale = Math.min(1, 900 / Math.max(image.width, image.height));
          canvas.width = Math.round(image.width * scale);
          canvas.height = Math.round(image.height * scale);
          canvas.getContext('2d').drawImage(image, 0, 0, canvas.width, canvas.height);
          canvas.toBlob(blob => {
            if (!blob) { reject(Error('The image could not be prepared. Choose another image.')); return; }
            if (coverUrl === selectedUrl) coverBlob = blob;
            resolve();
          }, 'image/jpeg', 0.75);
        } catch (error) {
          reject(error);
        }
      };
      image.onerror = () => reject(Error('The image could not be prepared. Choose another image.'));
      image.src = selectedUrl;
    });
    coverReady.catch(() => {});
    get('requestImagePreview').src = coverUrl;
    get('requestImagePreview').hidden = false;
  });
  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    feedback.hidden = true;
    phone();
    updateSchedule();
    updatePeriod();
    saveDraft();
    if (!form.reportValidity()) return;
    const submit = form.querySelector('.contactSubmit');
    if (submit.disabled) return;
    submit.disabled = true;
    try {
      await coverReady;
      const activity = validateActivityRequest(requestValue(), catalog.flatMap(category => category.hobbies.map(item => item.id)));
      const data = new FormData();
      data.set('__RequestVerificationToken', form.querySelector('[name="__RequestVerificationToken"]').value);
      for (const [key, value] of Object.entries(activity)) {
        if (key !== 'sessionDays') data.set(key, value);
      }
      for (const day of activity.sessionDays) data.append('sessionDays', day);
      for (const [name, id] of Object.entries({
        name: 'contactName', email: 'contactEmail', message: 'contactMessage',
        businessName: 'contactBusinessName', phone: 'contactPhone', preferredContact: 'requestContactMethod',
      })) data.set(name, get(id).value.trim());
      if (activity.priceJod > 0) {
        const payout = validateOrganizerPayout({
          name: get('payoutName').value, method: get('payoutMethod').value,
          provider: get('payoutProvider').value, identifier: get('payoutIdentifier').value,
        });
        data.set('payoutName', payout.name);
        data.set('payoutMethod', payout.method);
        data.set('payoutProvider', payout.provider);
        data.set('payoutIdentifier', payout.identifier);
      }
      if (coverBlob) data.set('cover', coverBlob, 'activity.jpg');
      let response;
      try {
        response = await fetch('/pages/partner/requests', { method: 'POST', body: data });
      } catch {
        throw Error('Could not reach HobbyHub. Keep this page open and try again when the site is running.');
      }
      if (!response.ok || response.redirected) {
        const result = await response.json().catch(() => null);
        throw Error(result?.message || 'Could not submit your activity request. Please try again.');
      }
      message('Your activity request was submitted. HobbyHub will review it and contact you through your preferred channel.');
      clearDraft();
      form.reset();
      get('messageCount').textContent = '0 / 1000';
      host.querySelectorAll('[aria-invalid]').forEach((input) => input.setCustomValidity(''));
      get('request-hobbyIdSearch').value = '';
      if (coverUrl) URL.revokeObjectURL(coverUrl);
      coverUrl = null;
      coverBlob = null;
      coverReady = Promise.resolve();
      get('requestImagePreview').hidden = true;
      update();
    } catch (error) {
      message(error.message, true);
    } finally {
      submit.disabled = false;
    }
  });
  window.addEventListener(
    'pagehide',
    (event) => {
      if (!event.persisted && coverUrl) URL.revokeObjectURL(coverUrl);
    },
  );
  update();
  if (restoredDraft) {
    get('messageCount').textContent = get('contactMessage').value.length + ' / 1000';
    message('Draft restored.' + (restoredDraft.hadCover ? ' Choose the activity image again.' : '') +
      (Number(get('request-priceJod').value) > 0 ? ' Re-enter the payout details.' : '') +
      (get('request-delivery').value === 'online' ? ' Re-enter your Zoom details.' : ''));
  }
  form.addEventListener('input', saveDraft);
  form.addEventListener('change', saveDraft);
});
