/* workspace.js | What every admin and organizer page shares: menu, messages, windows, checks while typing, charts.
   Loads after the shared scripts (utils.js, theme.js, components.js). A page uses it as Workspace.name(). */
const Workspace = (() => {
  'use strict';
  const find = (selector, place = document) => place.querySelector(selector);
  const findAll = (selector, place = document) => [...place.querySelectorAll(selector)];
  const root = document.documentElement;

  const icon = (name) => `<svg class="ic" aria-hidden="true"><use href="/shared/assets/icons/workspace.svg#${name}"></use></svg>`;
  const hobbyPicture = (slug) => `/animation/assets/hobbies/${encodeURIComponent(String(slug).toLowerCase())}.webp`;
  // The same picture at 160 pixels, for lists.
  const smallPicture = (slug) => hobbyPicture(slug).replace('/hobbies/', '/hobbies/small/');
  const jod = (amount) => 'JOD ' + Number(amount).toLocaleString('en', { minimumFractionDigits: 3, maximumFractionDigits: 3 });
  const fils = (amount) => jod(amount / 1000);
  const token = () => find('#accountLogoutForm input[name="__RequestVerificationToken"]').value;

  /* ---------- Menu and header ---------- */
  const menu = find('.side');
  const foldButton = find('[data-small]');

  // One glass lens slides behind the open page.
  function moveLens() {
    const link = find('.side nav [aria-current]');
    const lens = find('.lens');
    if (!lens) return;
    lens.style.opacity = link ? 1 : 0;
    if (!link) return;
    lens.style.height = link.offsetHeight + 'px';
    lens.style.transform = `translateY(${link.offsetTop}px)`;
  }

  function describeFold() {
    const folded = document.body.classList.contains('isSmall');
    const label = folded ? 'Open the menu' : 'Fold the menu';
    foldButton.setAttribute('aria-expanded', String(!folded));
    foldButton.setAttribute('aria-label', label);
    foldButton.title = label;
    // Without its words, an icon shows its name beside it.
    findAll('.side nav a, .sideNew').forEach((link) => {
      if (folded) link.dataset.tip = link.dataset.label;
      else delete link.dataset.tip;
    });
  }

  function openDrawer(open) {
    document.body.classList.toggle('isOpen', open);
    find('[data-drawer]').setAttribute('aria-expanded', String(open));
    if (open) find('.side a').focus();
  }

  foldButton.addEventListener('click', () => {
    const folded = document.body.classList.toggle('isSmall');
    try { localStorage.setItem('hhMenuFolded', folded ? '1' : '0'); } catch { /* the choice lasts for this page */ }
    describeFold();
    moveLens();
  });
  find('[data-drawer]').addEventListener('click', () => openDrawer(true));
  findAll('[data-close]').forEach((place) => place.addEventListener('click', () => {
    openDrawer(false);
    find('[data-drawer]').focus();
  }));
  document.addEventListener('keydown', (event) => {
    if (event.key !== 'Escape' || !document.body.classList.contains('isOpen')) return;
    openDrawer(false);
    find('[data-drawer]').focus();
  });
  menu.addEventListener('pointermove', (event) => {
    const box = menu.getBoundingClientRect();
    menu.style.setProperty('--mx', event.clientX - box.x + 'px');
    menu.style.setProperty('--my', event.clientY - box.y + 'px');
  });
  addEventListener('scroll', () => document.body.classList.toggle('isDown', scrollY > 150), { passive: true });
  addEventListener('resize', moveLens);
  new ResizeObserver(moveLens).observe(menu);
  document.addEventListener('hh:menu-mark', moveLens);   // components.js, when a link is clicked

  if (typeof applySiteSettings === 'function') applySiteSettings();
  find('[data-language-slot]').outerHTML = renderLanguageToggle();
  window.HobbyTheme?.describe(find('[data-theme-toggle]'));
  bindUserAccount(find('.hhUserAccountMenu'));
  mountNotificationBadge();
  describeFold();
  moveLens();

  /* ---------- Short message and tooltip ---------- */
  // kind: 'done' for good news, 'wrong' when something did not work.
  let toastTimer;
  const hideToast = () => find('#toast').classList.remove('on');
  function startToastTimer() {
    clearTimeout(toastTimer);
    toastTimer = setTimeout(hideToast, 6000);
  }
  function say(text, kind = 'done') {
    const toast = find('#toast');
    // A window covers the page, so its message has to appear inside the window.
    const sheetOpen = find('#sheet').open;
    (sheetOpen ? find('#sheet') : document.body).append(toast);
    toast.className = kind === 'wrong' ? 'isWrong' : '';
    toast.innerHTML = `<span class="toastIcon">${icon(kind === 'wrong' ? 'warn' : 'ok')}</span><span>${escapeHtml(text)}</span>
      <button type="button" aria-label="Close">×</button>`;
    // The browser draws the hidden state first, so the message slides in.
    void toast.offsetWidth;
    toast.classList.add('on');
    startToastTimer();
  }
  find('#toast').addEventListener('click', (event) => { if (event.target.closest('button')) hideToast(); });
  // It waits while someone is still reading it.
  find('#toast').addEventListener('pointerenter', () => clearTimeout(toastTimer));
  find('#toast').addEventListener('pointerleave', startToastTimer);

  // The page opens again with fresh records, and then shows the message.
  function reload(text, url = location.href) {
    sessionStorage.setItem('hhSaid', text);
    if (url === location.href) location.reload();
    else location.href = url;
  }

  function showTip(target) {
    const tip = find('#tip');
    tip.hidden = !target;
    if (!target) return;
    const box = target.getBoundingClientRect();
    const inMenu = Boolean(target.closest('.side'));
    tip.classList.toggle('isBeside', inMenu);
    if ('html' in target.dataset) tip.innerHTML = target.dataset.tip;
    else tip.textContent = target.dataset.tip;
    tip.style.left = Math.min(innerWidth - 90, Math.max(90, box.x + box.width / 2)) + 'px';
    tip.style.top = Math.max(110, box.y + ('html' in target.dataset ? 30 : 0)) + 'px';
    if (inMenu) {
      tip.style.left = (root.dir === 'rtl' ? box.left - 12 : box.right + 12) + 'px';
      tip.style.top = box.y + box.height / 2 + 'px';
    }
  }
  for (const name of ['mouseover', 'focusin']) {
    document.addEventListener(name, (event) => showTip(event.target.closest?.('[data-tip]')));
  }
  addEventListener('scroll', () => showTip(null), { passive: true });

  /* ---------- Requests to the server ---------- */
  // body: FormData for a form, or an object that is sent as JSON.
  async function send(url, body, method = 'POST') {
    const headers = { RequestVerificationToken: token(), Accept: 'application/json' };
    const isForm = body instanceof FormData;
    if (body && !isForm) headers['Content-Type'] = 'application/json';
    let response;
    try {
      response = await fetch(url, { method, headers, body: isForm ? body : body ? JSON.stringify(body) : undefined });
    } catch {
      throw Error('HobbyHub could not be reached. Check your connection and try again.');
    }
    const result = response.headers.get('Content-Type')?.includes('json') ? await response.json() : null;
    if (response.redirected || response.status === 401) throw Error('Your session ended. Log in again to continue.');
    if (!response.ok) throw Error(result?.message || 'This could not be saved. Refresh the page and try again.');
    return result;
  }
  async function read(url) {
    const response = await fetch(url, { headers: { Accept: 'application/json' } });
    if (!response.ok || response.redirected) throw Error('The records could not be loaded.');
    return response.json();
  }

  /* ---------- Side window ---------- */
  const sheetBox = find('#sheet');
  let sheetSave = null;

  /* title and body are HTML that the caller already made safe. save(form) returns a promise; the window closes when it
     succeeds and shows the server's message when it does not. */
  function sheet({ title, body, action = 'Save changes', save, second = '', small = false, danger = false }) {
    sheetSave = save || null;
    sheetBox.className = small ? 'isSmall' : '';
    sheetBox.innerHTML = `<form method="dialog" novalidate>
      <header><h2>${title}</h2>${small ? '' : '<button type="button" class="round" data-shut aria-label="Close">×</button>'}</header>
      <div class="sheetBody">${body}<p class="err sheetError"></p></div>
      <footer>${small ? '<button type="button" class="hhBtn isSoft" data-shut>Keep it</button>' : second}
        ${save ? `<button class="hhBtn ${danger ? 'isDanger' : 'hhBtnPrimary'}">${action}</button>`
          : '<button type="button" class="hhBtn hhBtnPrimary" data-shut>Done</button>'}</footer></form>`;
    if (!sheetBox.open) sheetBox.showModal();
    return find('form', sheetBox);
  }
  const ask = (title, text, action, run) =>
    sheet({ title, body: `<p>${text}</p>`, action, save: run, small: true, danger: true });
  const closeSheet = () => sheetBox.close();

  sheetBox.addEventListener('submit', async (event) => {
    event.preventDefault();
    const form = event.target, button = find('footer .hhBtn:last-child', form);
    if (!sheetSave || button.disabled || !checkBox(form)) return;
    button.disabled = true;
    try {
      // "false" keeps the window open: the page already shows what is missing.
      if (await sheetSave(form) !== false && find('form', sheetBox) === form) closeSheet();
    } catch (error) {
      put(find('.sheetError', form), error.message);
    } finally {
      button.disabled = false;
    }
  });
  sheetBox.addEventListener('click', (event) => {
    if (event.target === sheetBox || event.target.closest('[data-shut]')) closeSheet();
  });
  sheetBox.addEventListener('close', () => document.body.append(find('#toast')));

  /* ---------- Checks while typing ---------- */
  const PASSWORD = [
    ['8 characters', (value) => value.length >= 8], ['a capital letter', (value) => /[A-Z]/.test(value)],
    ['a small letter', (value) => /[a-z]/.test(value)], ['a number', (value) => /\d/.test(value)],
    ['a symbol', (value) => /[^A-Za-z0-9]/.test(value)]
  ];
  // Each rule returns the message to show, or an empty text when the value is right.
  const RULES = {
    name: (value) => value.trim().length < 2 || !/\p{L}/u.test(value) ? 'Write at least 2 letters.' : '',
    text: (value) => value.trim() ? '' : 'Fill this in.',
    email: (value) => !value.trim() ? 'Write an email address.'
      : /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(value.trim()) ? '' : 'Write a full email, like name@example.com.',
    phone: (value) => {
      if (!value) return 'Write a mobile number.';
      if (!/^\d*$/.test(value)) return 'Use digits only.';
      if (!/^(0|07|07[789]\d*)$/.test(value)) return 'Start with 077, 078 or 079.';
      return value.length === 10 ? '' : `Use 10 digits. You have ${value.length}.`;
    },
    iban: (value) => {
      const iban = value.replace(/\s/g, '').toUpperCase();
      if (!iban) return 'Write the IBAN.';
      if (!/^J(O.*)?$/.test(iban)) return 'A Jordanian IBAN starts with JO.';
      if (/[^A-Z0-9]/.test(iban)) return 'Use letters and numbers only.';
      if (iban.length > 2 && !/^JO\d{1,2}/.test(iban)) return 'After JO come 2 digits.';
      if (iban.length !== 30) return `An IBAN has 30 characters. You have ${iban.length}.`;
      return /^JO\d{2}[A-Z0-9]{26}$/.test(iban) ? '' : 'Check the IBAN again.';
    },
    money: (value) => value === '' ? 'Enter an amount.'
      : !/^\d+(\.\d{1,3})?$/.test(value) ? 'Use a number with up to 3 decimals.' : '',
    dailyRate: (value) => RULES.money(value) || (Number(value) > 1000 ? 'Use an amount up to 1000.' : ''),
    percent: (value) => value === '' ? 'Enter a percentage.'
      : /^\d+(\.\d{1,2})?$/.test(value) && Number(value) <= 100 ? '' : 'Use a number from 0 to 100, with up to 2 decimals.',
    seats: (value) => /^\d+$/.test(value) && Number(value) >= 1 && Number(value) <= 100000 ? '' : 'Use a whole number from 1.',
    date: (value) => value ? '' : 'Choose a date.',
    password: (value) => {
      const missing = PASSWORD.filter(([, test]) => !test(value)).map(([label]) => label);
      return missing.length ? `Still needs ${missing.join(', ')}.` : '';
    },
    tick: () => ''
  };

  // Puts a message under a field, in red with an icon, and announces it to screen readers.
  function put(node, text) {
    if (!node || node.dataset.text === text) return;
    node.dataset.text = text;
    node.setAttribute('role', 'alert');
    node.innerHTML = text ? `${icon('warn')}<span>${escapeHtml(text)}</span>` : '';
  }
  function show(input, text) {
    if (!input) return;
    put(input.closest('.field')?.querySelector('.err') || input.closest('.tick')?.parentElement.querySelector('.tick + .err'), text);
    input.classList.toggle('bad', Boolean(text));
    input.classList.toggle('good', !text && Boolean(input.value) && input.type !== 'checkbox' && input.tagName !== 'SELECT');
    if (text) input.setAttribute('aria-invalid', 'true');
    else input.removeAttribute('aria-invalid');
  }
  // <input data-check="phone">. data-optional lets it stay empty. data-same="#id" must equal another field.
  function checkField(input) {
    const value = input.value;
    let text = 'optional' in input.dataset && !value.trim() ? '' : RULES[input.dataset.check](value);
    if (input.type === 'checkbox') text = input.checked ? '' : input.dataset.message || 'Select this to continue.';
    if (!text && input.dataset.same && value !== find(input.dataset.same).value) text = 'The two passwords are different.';
    show(input, text);
    return !text;
  }
  function checkBox(box) {
    const wrong = findAll('[data-check]', box).filter((input) => !input.disabled && !input.closest('[hidden]') && !checkField(input));
    wrong[0]?.focus();
    return wrong.length === 0;
  }
  // A field turns red after the first visit. From then on the message follows every letter.
  document.addEventListener('focusout', (event) => {
    if (!event.target.matches?.('[data-check]') || !event.target.value) return;
    event.target.dataset.seen = '1';
    checkField(event.target);
  });
  document.addEventListener('input', (event) => {
    if (event.target.matches?.('[data-check]') && (event.target.dataset.seen || event.target.classList.contains('bad'))) checkField(event.target);
  });
  document.addEventListener('submit', (event) => {
    if (!event.target.matches('form[data-checked]')) return;
    if (!checkBox(event.target)) { event.preventDefault(); return; }
    // One click is one request.
    if (event.target.dataset.sent) { event.preventDefault(); return; }
    event.target.dataset.sent = '1';
  });
  addEventListener('pageshow', () => findAll('form[data-sent]').forEach((form) => delete form.dataset.sent));

  /* ---------- Buttons written in the page ---------- */
  document.addEventListener('click', (event) => {
    // data-show="id" opens and closes a part of the page.
    const opener = event.target.closest('[data-show]');
    if (opener) {
      const box = find('#' + opener.dataset.show);
      box.hidden = !box.hidden;
      opener.setAttribute('aria-expanded', String(!box.hidden));
      if (!box.hidden) find('input:not([type=hidden]),textarea', box)?.focus();
    }
    // data-ask-first="formId" sends a form only after a second yes.
    const asker = event.target.closest('[data-ask-first]');
    if (asker) {
      ask(asker.dataset.title, asker.dataset.text, asker.dataset.action, async () => { find('#' + asker.dataset.askFirst).submit(); return false; });
    }
  });

  /* ---------- Write to HobbyHub ---------- */
  // <a data-write="subject"> opens a window. The administrator reads the message on the Messages page.
  // With data-reply="what HobbyHub wrote" it is a reply, so the subject stays the same.
  document.addEventListener('click', (event) => {
    const writer = event.target.closest('[data-write]');
    if (!writer) return;
    event.preventDefault();
    openDrawer(false);
    const { write: subject, reply: quote } = writer.dataset;
    const isReply = quote !== undefined, shortest = isReply ? 2 : 10;
    const showsMessages = /^\/organizer\/(messages|activities\/\d)/.test(location.pathname);
    sheet({
      title: isReply ? 'Reply to HobbyHub' : 'Write to HobbyHub',
      body: (isReply
        ? quote && `<div class="quiet"><span><strong>HobbyHub</strong><br><span class="asWritten">${escapeHtml(quote)}</span></span></div>`
        : '<p>HobbyHub answers on your Messages page and by email.</p>' + field('topic', 'About', subject, { extra: 'maxlength="150"' })) +
        field('message', 'Your message', '', { area: true, extra: 'maxlength="1000"' }),
      action: 'Send',
      async save(form) {
        const { topic, message } = form.elements;
        if (message.value.trim().length < shortest) { show(message, `Write at least ${shortest} letters.`); return false; }
        await send('/Contact?from=member',
          { topic: isReply ? subject : topic.value.trim(), message: message.value.trim() });
        const sent = isReply ? 'Your reply was sent.' : 'Sent. The answer shows on your Messages page.';
        if (showsMessages) { reload(sent); return false; }
        closeSheet();
        say(sent);
        return false;
      }
    });
    find('[name="message"]', sheetBox).focus();
  });

  /* ---------- Titles of the columns ---------- */
  // A phone has no room for a line of titles, so every value carries its own. The style sheet decides which one shows.
  function nameCells(list) {
    const names = findAll('.itemHead span', list).map((title) => title.textContent);
    findAll('.item', list).forEach((item) => findAll('.info, .pill', item).forEach((cell, i) => {
      if (cell.innerHTML.trim() && !find('.cellName', cell)) cell.insertAdjacentHTML('afterbegin', `<small class="cellName">${escapeHtml(names[i + 1] || '')}</small>`);
    }));
  }
  findAll('.rows').forEach(nameCells);

  /* ---------- Search in a list ---------- */
  // <input data-find> hides the rows (data-row="words") that do not match. data-none is the "nothing matches" box.
  document.addEventListener('input', (event) => {
    if (!event.target.matches?.('[data-find]')) return;
    const words = event.target.value.trim().toLowerCase(), list = event.target.closest('.myPanel');
    const rows = findAll('[data-row]', list);
    rows.forEach((row) => { row.hidden = !row.dataset.row.toLowerCase().includes(words); });
    const none = find('[data-none]', list);
    if (none) none.hidden = rows.some((row) => !row.hidden);
  });

  // A field with its label, help and message. All texts are plain text.
  let fieldNumber = 0;
  function field(name, label, value = '', { type = 'text', check = 'text', help = '', area = false, extra = '' } = {}) {
    const id = `field${++fieldNumber}`;
    const shared = `id="${id}" name="${name}" data-check="${check}" aria-describedby="${id}Help ${id}Error" ${extra}`;
    const control = area ? `<textarea rows="4" ${shared}>${escapeHtml(value)}</textarea>`
      : `<input type="${type}" value="${escapeHtml(value)}" ${shared}>`;
    return `<div class="field"><label for="${id}">${escapeHtml(label)}</label>${control}
      <small id="${id}Help">${escapeHtml(help)}</small><small class="err" id="${id}Error"></small></div>`;
  }

  /* ---------- Column chart ---------- */
  // rows: one list of numbers for each name. The colours are --c1, --c2, --c3 in the same order.
  function columns(rows, labels, names, unit = '') {
    const phone = innerWidth < 768;
    const width = phone ? 330 : 640, height = phone ? 210 : rows.length > 1 ? 240 : 330, bottom = 26;
    const highest = Math.max(...labels.map((_, i) => rows.reduce((total, row) => total + row[i], 0)));
    const step = [1, 2, 5, 10, 20, 25, 50, 100, 250, 500, 1000, 2500, 5000].find((size) => highest / size <= 4) || 10000;
    const top = Math.max(1, Math.ceil(highest / step)) * step;
    const y = (value) => (height - bottom - 14) * (1 - value / top) + 14;
    const slot = (width - 40) / labels.length;
    const write = (value) => unit + Number(value.toFixed(3)).toLocaleString('en');

    let drawing = '';
    for (let value = 0; value <= top; value += step) {
      drawing += `<line x1="34" x2="${width}" y1="${y(value)}" y2="${y(value)}"/><text x="28" y="${y(value) + 4}" text-anchor="end">${value}</text>`;
    }
    labels.forEach((label, i) => {
      const centre = 40 + slot * i + slot / 2, bar = Math.min(24, slot * .5);
      const parts = rows.map((row, k) => [k, row[i]]).filter(([, value]) => value > 0);
      let total = 0, shapes = '';
      parts.forEach(([k, value], j) => {
        const from = y(total) - (j ? 2 : 0), to = Math.min(from, y(total + value));
        const round = j === parts.length - 1 ? Math.min(4, from - to) : 0;
        shapes += `<path class="col" style="--d:${i * 50}ms;fill:var(--c${k + 1})" d="M${centre - bar / 2} ${from}V${to + round}q0-${round} ${round}-${round}h${bar - 2 * round}q${round} 0 ${round} ${round}V${from}z"/>`;
        total += value;
      });
      const tip = `<strong>${escapeHtml(label)}</strong>` + rows.map((row, k) =>
        `<div><span>${rows.length > 1 ? `<i style="--c:var(--c${k + 1})"></i>` : ''}${escapeHtml(names[k])}</span><b>${write(row[i])}</b></div>`).join('') +
        (rows.length > 1 ? `<div><span>Total</span><b>${write(total)}</b></div>` : '');
      const last = i === labels.length - 1;
      drawing += `<g tabindex="0" role="img" aria-label="${escapeHtml(label)}: ${write(total)}" data-tip="${escapeHtml(tip)}" data-html>
        <rect class="hit" x="${40 + slot * i}" y="0" width="${slot}" height="${height - bottom}" rx="8"/>${shapes}
        ${last && total ? `<text class="val" x="${centre}" y="${y(total) - 7}" text-anchor="middle">${write(total)}</text>` : ''}
        ${phone && labels.length > 6 && i % 2 === 0 ? '' : `<text x="${centre}" y="${height - 4}" text-anchor="middle">${escapeHtml(label)}</text>`}</g>`;
    });
    return `<svg class="chart" viewBox="0 0 ${width} ${height}">${drawing}</svg>`;
  }

  const said = sessionStorage.getItem('hhSaid');
  if (said) {
    sessionStorage.removeItem('hhSaid');
    say(said);
  }

  return { find, findAll, icon, reload, hobbyPicture, smallPicture, jod, fils, token, say, send, read, sheet, ask, closeSheet, put, show, checkField, checkBox, field, columns, nameCells, RULES, PASSWORD };
})();
