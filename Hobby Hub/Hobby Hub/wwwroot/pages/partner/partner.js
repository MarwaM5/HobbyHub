/* partner.js | The four steps of a new activity: checks while typing, live preview, draft, and sending. */
(() => {
  'use strict';
  const { find, findAll, icon, fils, hobbyPicture, put, show, RULES } = Workspace;
  const form = find('#activityForm');
  const DAYS = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
  const weekday = (date) => new Date(date + 'T00:00:00Z').getUTCDay();
  let step = 0, reached = 0;
  let coverUrl = null, coverBlob = null, coverReady = Promise.resolve();

  /* ---------- What is written now ---------- */
  function read() {
    const values = Object.fromEntries([...new FormData(form)].map(([key, value]) => [key, String(value).trim()]));
    values.sessionDays = findAll('[name=sessionDays]:checked', form).map((box) => Number(box.value));
    values.isFeatured = form.isFeatured.checked;
    values.acceptedTerms = form.acceptedTerms.checked;
    return values;
  }
  const plan = (now) => ({ price: now.priceJod, featured: now.isFeatured, open: now.publishAt, close: now.bookingClosesAt, last: now.endDate || now.date });

  function schedule(now) {
    try {
      const found = calculateRequestSchedule(now.date, now.endDate, now.sessionDays);
      const dates = now.endDate === now.date ? Fees.day(now.date) : `${Fees.day(now.date)} to ${Fees.day(now.endDate)}`;
      const hours = now.time && now.endTime > now.time ? `${now.time} to ${now.endTime}` : '';
      return { count: found.sessions, days: now.endDate === now.date ? '' : dayNames(now.sessionDays), dates, hours };
    } catch {
      return null;
    }
  }
  // [0,1,2,3,4] is "Sunday to Thursday", and [0,2,4] is "Sunday, Tuesday, Thursday".
  function dayNames(days) {
    if (days.length === 7) return 'Every day';
    // The week is a circle, so Friday to Sunday is also one run.
    const first = days.find((day) => !days.includes((day + 6) % 7));
    const inOneRun = days.every((day, i) => days.includes((first + i) % 7));
    if (days.length > 2 && inOneRun) return `${DAYS[first]} to ${DAYS[(first + days.length - 1) % 7]}`;
    return days.map((day) => DAYS[day]).join(', ');
  }
  // Each part is its own piece, so Arabic can translate it.
  const lines = (parts) => parts.filter(Boolean).map((part) => `<span>${part}</span>`).join('<br>');

  /* ---------- The checks of each step ---------- */
  // Returns { fieldName: message } for what is still wrong. The server checks everything again.
  function errors(number, now) {
    const wrong = {}, today = Fees.ammanNow();
    const need = (name, text) => { if (text) wrong[name] = text; };
    if (number === 0) {
      need('title', now.title.length < 3 || !/\p{L}/u.test(now.title) ? 'Write a name with at least 3 letters.' : '');
      need('hobbyId', now.hobbyId ? '' : 'Choose a hobby.');
      need('description', now.description.length < 10 ? `Write a little more. ${10 - now.description.length} more characters.` : '');
    }
    if (number === 1) {
      need('date', !now.date ? 'Choose the first date.' : now.date < today.slice(0, 10) ? 'This date has passed. Choose a later one.'
        : now.time && `${now.date}T${now.time}` <= today ? 'This session has already started. Choose a later date or time.' : '');
      need('endDate', !now.endDate ? 'Choose the last date.' : now.date && now.endDate < now.date ? `The last session can’t be before the first, ${Fees.day(now.date)}.`
        : (new Date(now.endDate) - new Date(now.date)) / 86400000 > 729 ? 'Choose dates within two years.' : '');
      need('sessionDays', dayError(now, wrong));
      need('time', now.time ? '' : 'Choose a start time.');
      need('endTime', !now.endTime ? 'Choose an end time.' : now.endTime <= now.time ? `End after ${now.time}, on the same day.` : '');
      if (now.delivery === 'online') {
        need('zoomUrl', !now.zoomUrl ? 'Paste the Zoom link.' : isZoomLink(now.zoomUrl) ? '' : 'Use a link that starts with https://zoom.us/');
        need('zoomMeetingId', /^\d{9,11}$/.test(now.zoomMeetingId) ? '' : /\D/.test(now.zoomMeetingId) ? 'Use digits only.' : `A meeting ID has 9 to 11 digits. You have ${now.zoomMeetingId.length}.`);
      } else {
        need('latitude', now.latitude ? '' : 'Choose the place: search for it, or click the map.');
        need('location', now.location.length < 3 ? 'Write the building, street and city.' : '');
      }
    }
    if (number === 2) {
      const sum = Fees.bill(plan(now)), firstSession = `${now.date}T${now.time}`;
      need('priceJod', now.priceJod === '' ? 'Enter a price, or 0 if it is free.' : RULES.money(now.priceJod));
      need('seats', RULES.seats(now.seats));
      need('publishAt', !now.publishAt ? 'Choose when to show it.' : now.publishAt <= today ? 'This time has passed in Amman. Choose a later one.' : '');
      need('bookingClosesAt', !now.bookingClosesAt ? 'Choose when bookings close.' : now.publishAt && sum.hours <= 0 ? `Close bookings after ${Fees.when(now.publishAt)}, when the activity is shown.`
        : now.bookingClosesAt > firstSession ? `Close bookings by ${Fees.when(firstSession)}, when the first session starts.` : '');
      if (sum.price) {
        need('payoutName', RULES.name(now.payoutName));
        need('payoutProvider', RULES.name(now.payoutProvider));
        need('payoutIdentifier', RULES.iban(now.payoutIdentifier));
      }
    }
    if (number === 3) need('acceptedTerms', now.acceptedTerms ? '' : 'Tick the box to send your activity.');
    return wrong;
  }

  // The first and the last date must fall on a selected weekday.
  function dayError(now, wrong) {
    if (!now.sessionDays.length) return 'Choose at least one day.';
    for (const [name, date] of [['first', now.date], ['last', wrong.endDate ? '' : now.endDate]]) {
      if (date && !now.sessionDays.includes(weekday(date))) {
        return `The ${name} session, ${Fees.day(date)}, is a ${DAYS[weekday(date)]}. Select ${DAYS[weekday(date)]} too, or change the ${name} date.`;
      }
    }
    return '';
  }
  function isZoomLink(text) {
    try {
      const url = new URL(text);
      return url.protocol === 'https:' && /(^|\.)zoom\.(us|com)$/.test(url.hostname);
    } catch {
      return false;
    }
  }

  // Chosen fields explain a wrong choice at once. Typed fields wait until the first visit ends.
  const CHOSEN = ['date', 'endDate', 'sessionDays', 'time', 'endTime', 'publishAt', 'bookingClosesAt'];
  const visited = new Set();
  function showErrors(all = false) {
    const now = read(), wrong = errors(step, now);
    if (all) Object.keys(wrong).forEach((name) => visited.add(name));
    for (const input of findAll(`[data-step="${step}"] [name]`, form)) {
      if (['type', 'delivery', 'level', 'message', 'isFeatured', 'zoomPasscode', 'longitude'].includes(input.name)) continue;
      const chosen = CHOSEN.includes(input.name) && (input.name === 'sessionDays' ? now.sessionDays.length : input.value);
      const text = chosen || visited.has(input.name) ? wrong[input.name] || '' : '';
      if (input.name === 'sessionDays') put(find('#daysError'), text);
      else show(input, text);
    }
    const missingDay = [now.date, now.endDate].find((date) => date && !now.sessionDays.includes(weekday(date)));
    const box = find('#daysError');
    if (step === 1 && box.textContent && now.sessionDays.length && missingDay && !find('button', box)) {
      box.insertAdjacentHTML('beforeend', `<button type="button" class="hhBtn isSoft isFix" data-add-day="${weekday(missingDay)}">Select ${DAYS[weekday(missingDay)]}</button>`);
    }
    return wrong;
  }

  // The map is drawn the first time its step is open.
  let picker = null;
  function showMap() {
    if (picker) { picker.refresh(); return; }
    picker = { refresh() { } };   // choose() sends an input event, which draws again
    picker = VenueMap.choose(find('[data-place-picker]', form));
  }

  /* ---------- Drawing ---------- */
  function draw() {
    const now = read(), sum = Fees.bill(plan(now)), sessions = schedule(now);
    const hobby = form.hobbyId.selectedOptions[0];
    const place = now.delivery === 'online' ? 'Online' : now.location || 'In person';
    findAll('[data-place]', form).forEach((box) => { box.hidden = box.dataset.place !== now.delivery; });
    if (step === 1 && now.delivery === 'inperson') showMap();

    const line = find('#schedule');
    line.classList.toggle('isWrong', !sessions && Boolean(now.date && now.endDate && now.sessionDays.length));
    line.innerHTML = sessions ? `${icon('cal')}<span><strong>${sessions.count}</strong><br>${lines([sessions.days, sessions.dates, sessions.hours])}</span>` : `${icon('cal')}<span>Choose the dates and days to see your sessions.</span>`;

    find('#featuredHelp').textContent = `Adds ${fils(Fees.rates.homepageDailyFils)} a day until bookings close.`;
    find('#rules').innerHTML = Fees.rules(plan(now), sum);
    find('#ticket').innerHTML = sum.price ? Fees.ticket(sum) : '';
    find('#publishing').innerHTML = Fees.publishing(plan(now), sum);
    find('#payoutBox').hidden = !sum.price;

    if (step === 3) {
      const rows = [['Activity', `${now.title}, ${now.type}, ${now.level}`, 0], ['Sessions', lines([sessions?.count, sessions?.days, sessions?.dates, sessions?.hours]), 1, true], ['Place', now.delivery === 'online' ? 'Online, on Zoom' : now.location, 1],
        ['Price and seats', `${sum.price ? fils(sum.price) : 'Free'}, ${now.seats} seats`, 2],
        ['Publishing fee', sum.total ? `${fils(sum.total)}, ${now.isFeatured ? 'with' : 'without'} the homepage` : 'Nothing to pay', 2]];
      find('#review').innerHTML = rows.map(([label, text, target, isReady]) =>
        `<div><span><small>${label}</small><strong>${isReady ? text : escapeHtml(text)}</strong></span><button type="button" class="hhBtn isSoft" data-go="${target}" aria-label="Edit ${label.toLowerCase()}">Edit</button></div>`).join('');
      find('#timeline').innerHTML = Fees.timeline(plan(now), sum);
      find('#termsText').textContent = (sum.price ? `HobbyHub keeps ${Fees.percent}% of each paid booking. ` : 'HobbyHub takes nothing from a free ticket. ') +
        (sum.total ? `The publishing fee is about ${fils(sum.total)}. ` : 'There is no publishing fee. ') + 'HobbyHub reviews the activity with me before it goes live.';
    }

    const seats = RULES.seats(now.seats) ? 0 : Number(now.seats);
    const money = !sum.known ? '<div><dt>Ticket price</dt><dd>Step 3</dd></div>'
      : (sum.price ? `<div><dt>You receive per ticket</dt><dd>${fils(sum.share)}</dd></div>${seats ? `<div><dt>If all ${seats} seats fill</dt><dd>${fils(sum.share * seats)}</dd></div>` : ''}`
        : '<div><dt>Ticket</dt><dd>Free</dd></div>') + `<div><dt>Publishing fee</dt><dd>${sum.hours > 0 ? fils(sum.total) : 'Choose the dates'}</dd></div>`;
    find('#live').innerHTML = `<img src="${coverUrl || hobbyPicture(now.hobbyId || 'drawing')}" alt=""><div>
      <small class="myMuted">Members will see</small><h3>${escapeHtml(now.title || 'Your activity’s name')}</h3>
      <p class="myMuted"><span>${now.type}</span>, <span>${now.level}</span>${now.hobbyId ? `, <span>${escapeHtml(hobby.textContent)}</span>` : ''}<br>${sessions ? lines([sessions.count, sessions.days, sessions.dates]) : '<span>Dates come in step 2</span>'}<br><span>${escapeHtml(place)}</span></p>
      <small class="myMuted liveOwn">Only you see this</small><dl class="ledger">${money}</dl><a class="hhBtn isSoft" href="/organizer/fees">How fees work</a></div>`;
  }

  function go(number, scroll = true) {
    step = number;
    reached = Math.max(reached, number);
    findAll('[data-step]', form).forEach((box) => { box.hidden = Number(box.dataset.step) !== step; });
    findAll('.wizSteps button').forEach((button, i) => {
      button.disabled = i > reached;
      button.classList.toggle('ok', i < step);
      find('b', button).textContent = i < step ? '✓' : i + 1;
      if (i === step) button.setAttribute('aria-current', 'step'); else button.removeAttribute('aria-current');
    });
    find('#back').hidden = step === 0;
    find('#next').textContent = step < 3 ? 'Continue' : 'Send to HobbyHub';
    draw();
    showErrors();
    if (scroll) find('#wizBox').scrollIntoView({ block: 'start', behavior: 'smooth' });
  }

  // Moves only when the current step is complete. Otherwise it goes to the first wrong field.
  function finish(number) {
    if (step !== number) go(number);
    const first = Object.keys(showErrors(true))[0];
    if (!first) return true;
    const input = find(`[name="${first}"]`, form);
    input.focus({ preventScroll: true });
    (input.closest('.field') || input).scrollIntoView({ block: 'center', behavior: 'smooth' });
    return false;
  }

  /* ---------- Draft of this browser tab ---------- */
  const draftKey = 'hobbyhub.organizer.activity-draft.' + form.dataset.organizerId;
  // Meeting and bank details are private, so they are not kept in the browser.
  const PRIVATE = ['zoomUrl', 'zoomMeetingId', 'zoomPasscode', 'payoutName', 'payoutProvider', 'payoutIdentifier'];
  function saveDraft() {
    const values = read();
    PRIVATE.forEach((name) => delete values[name]);
    try { sessionStorage.setItem(draftKey, JSON.stringify({ values, hadCover: Boolean(coverUrl) })); } catch { /* sending still works */ }
  }
  function restoreDraft() {
    let draft;
    try { draft = JSON.parse(sessionStorage.getItem(draftKey)); } catch { return; }
    if (!draft?.values?.title && !draft?.values?.description && !draft?.values?.date) return;
    for (const input of findAll('input:not([type=hidden],[type=file],[type=search]),select,textarea', form)) {
      const value = draft.values[input.name];
      if (value === undefined || input.name === 'hobbyId' && !value) continue;
      if (input.name === 'sessionDays') input.checked = value.includes(Number(input.value));
      else if (input.type === 'checkbox') input.checked = value === true;
      else if (input.type === 'radio') input.checked = input.value === value;
      else input.value = value;
    }
    form.latitude.value = draft.values.latitude || '';
    form.longitude.value = draft.values.longitude || '';
    const note = find('#draftNote');
    note.hidden = false;
    note.innerHTML = `${icon('ok')}<span>We kept what you wrote.${draft.hadCover ? ' Choose the picture again.' : ''}${draft.values.delivery === 'online' ? ' Add the Zoom details again.' : ''}</span>`;
  }

  /* ---------- Cover picture ---------- */
  // Makes the picture at most 900 px, so the request stays small.
  async function prepareCover(url) {
    const image = new Image();
    image.src = url;
    try { await image.decode(); } catch { throw Error('This picture could not be opened. Choose another one.'); }
    const scale = Math.min(1, 900 / Math.max(image.width, image.height)), canvas = document.createElement('canvas');
    canvas.width = Math.round(image.width * scale);
    canvas.height = Math.round(image.height * scale);
    canvas.getContext('2d').drawImage(image, 0, 0, canvas.width, canvas.height);
    const blob = await new Promise((done) => canvas.toBlob(done, 'image/jpeg', .75));
    if (!blob) throw Error('This picture could not be prepared. Choose another one.');
    if (coverUrl === url) coverBlob = blob;
  }
  find('#coverFile').addEventListener('change', (event) => {
    const file = event.target.files[0];
    if (coverUrl) URL.revokeObjectURL(coverUrl);
    coverUrl = coverBlob = null;
    coverReady = Promise.resolve();
    put(find('#coverError'), '');
    if (file && (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type) || file.size > 5 * 1024 * 1024)) {
      event.target.value = '';
      put(find('#coverError'), 'Choose a JPG, PNG or WebP picture up to 5 MB.');
    } else if (file) {
      coverUrl = URL.createObjectURL(file);
      coverReady = prepareCover(coverUrl);
      coverReady.catch((error) => put(find('#coverError'), error.message));
    }
    find('#coverText').textContent = coverUrl ? 'Change the picture' : 'Choose a picture';
    draw();
  });

  /* ---------- Clicks and typing ---------- */
  function changed(event) {
    const input = event.target;
    if (input.name === 'date' && input.value) {
      form.endDate.min = input.value;
      if (!find('[name=sessionDays]:checked', form)) find(`[name=sessionDays][value="${weekday(input.value)}"]`, form).checked = true;
    }
    if (input.name === 'zoomMeetingId') input.value = input.value.replace(/[\s-]/g, '');
    if (input.name === 'zoomUrl') {
      const id = isZoomLink(input.value) && input.value.match(/\/j\/(\d{9,11})(?:\D|$)/);
      if (id) form.zoomMeetingId.value = id[1];
    }
    // Bookings close at the first session, until the organizer chooses another time.
    if (['date', 'time'].includes(input.name) && form.date.value && form.time.value) {
      const start = `${form.date.value}T${form.time.value}`, close = form.bookingClosesAt;
      if (!close.value || close.value === close.dataset.suggested) close.value = start;
      close.dataset.suggested = start;
    }
    draw();
    showErrors();
    saveDraft();
  }
  form.addEventListener('input', changed);
  form.addEventListener('focusout', (event) => {
    if (event.target.name && event.target.value) { visited.add(event.target.name); showErrors(); }
  });
  document.addEventListener('click', (event) => {
    const target = event.target.closest('[data-go]'), add = event.target.closest('[data-add-day]');
    if (add) {
      find(`[name=sessionDays][value="${add.dataset.addDay}"]`, form).click();
    } else if (target) {
      const number = Number(target.dataset.go);
      if (number < step || finish(step)) go(number);
    }
  });
  find('#back').addEventListener('click', () => go(step - 1));

  /* ---------- Sending ---------- */
  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    const button = find('#next');
    if (button.disabled || !finish(step)) return;
    if (step < 3) { go(step + 1); return; }
    // Time passes while someone writes, so every step is checked once more.
    for (const number of [0, 1, 2]) if (Object.keys(errors(number, read())).length) { finish(number); return; }

    button.disabled = true;
    put(find('#sendError'), '');
    try {
      await coverReady;
      const now = read();
      const hobbies = findAll('option', form.hobbyId).map((option) => option.value).filter(Boolean);
      const activity = validateActivityRequest(now, hobbies);
      // An activity in a venue has no meeting details, and the other way round.
      for (const name of now.delivery === 'online' ? ['location', 'latitude', 'longitude'] : ['zoomUrl', 'zoomMeetingId', 'zoomPasscode', 'onlineProvider']) delete activity[name];
      for (const name of ['payoutName', 'payoutProvider', 'payoutIdentifier']) delete activity[name];
      if (activity.priceJod > 0) {
        const payout = validateActivityPayout({ name: now.payoutName, method: 'cliq', provider: now.payoutProvider, identifier: now.payoutIdentifier });
        Object.assign(activity, { payoutName: payout.name, payoutMethod: payout.method, payoutProvider: payout.provider, payoutIdentifier: payout.identifier });
      }
      const data = new FormData();
      for (const [key, value] of Object.entries(activity)) if (key !== 'sessionDays') data.set(key, value);
      activity.sessionDays.forEach((day) => data.append('sessionDays', day));
      if (coverBlob) data.set('cover', coverBlob, 'activity.jpg');
      await Workspace.send('/pages/partner/requests', data);

      try { sessionStorage.removeItem(draftKey); } catch { /* nothing was kept */ }
      form.hidden = find('#live').hidden = find('.wizSteps').hidden = find('#draftNote').hidden = true;
      find('#sent').hidden = false;
      find('#sent').focus();
      scrollTo({ top: 0, behavior: 'smooth' });
    } catch (error) {
      put(find('#sendError'), error.message);
    } finally {
      button.disabled = false;
    }
  });

  restoreDraft();
  go(0, false);
})();
