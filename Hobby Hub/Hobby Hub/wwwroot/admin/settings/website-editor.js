/* website-editor.js | Changes the texts, pictures and colours of the site beside a live preview of the real page. */
(async () => {
  'use strict';
  const { find, findAll, icon, say, put, checkField } = Workspace;
  const { save, box, tab } = SiteSettings;
  let settings = await SiteSettings.loaded;
  if (!settings) return;
  const isColours = tab === 'colours';

  const PAGES = [['home', 'Home'], ['about', 'About'], ['hobbyDiscovery', 'Discover'], ['classes', 'Classes'], ['communities', 'Communities'],
    ['journey', 'Journey'], ['ai', 'AI ideas'], ['contact', 'Contact'], ['privacy', 'Privacy'], ['terms', 'Terms']];
  const ADDRESS = { home: '/', about: '/About', hobbyDiscovery: '/Discover', classes: '/Classes', communities: '/Communities',
    journey: '/Journey', ai: '/Ideas', contact: '/Contact', privacy: '/Privacy', terms: '/Terms' };
  const COLOURS = [['primary', 'Main', 'Buttons and links', '#1E6B52'], ['secondary', 'Accent', 'Small highlights', '#E0A83A'],
    ['background', 'Background', 'Behind every page', '#FAF3E8'], ['text', 'Text', 'Titles and paragraphs', '#403A34'],
    ['success', 'Success', '“Saved” and “Paid”', '#2F7D4F'], ['warning', 'Warning', '“Almost full”', '#B7791F'],
    ['error', 'Error', 'Mistakes in forms', '#B3363A'], ['info', 'Information', 'Tips and notes', '#0F766E']];
  const theme = { ...settings.site.theme };
  let page = 'home', key = '', onPhone = false;

  /* ---------- Layout ---------- */
  const address = () => ADDRESS[page];
  const pageName = () => PAGES.find(([id]) => id === page)[1];
  const preview = () => `<div class="browser"><div class="browserBar"><i></i><i></i><i></i><span id="siteName">${pageName()}</span>
    <div class="seg" role="group" aria-label="Screen"><button type="button" data-screen="computer" aria-pressed="true" aria-label="Computer">${icon('screen')}</button>
    <button type="button" data-screen="phone" aria-pressed="false" aria-label="Phone">${icon('phone')}</button></div></div>
    <div class="browserView"><iframe id="site" title="Preview of the website" src="${address()}"></iframe></div></div>`;

  function colourPanel() {
    // The pictures of the six first categories. Another category shows its chosen picture on the hobbies page.
    const known = ['creative', 'musicDance', 'outdoorAdventure', 'sportsFitness', 'foodHome', 'gamesMind'];
    return `<h2>Site colours</h2><p>The page beside this shows your choice.</p><div class="swatches">${COLOURS.map(([name, label, use, first]) => `<div class="swatch">
        <label><input type="color" data-colour="${name}" value="${escapeHtml(theme[name])}"><span><strong>${label}</strong><small>${use}</small></span></label>
        <button type="button" class="round" data-first="${name}" aria-label="Original colour: ${label}" title="Original colour">${icon('undo')}</button></div>`).join('')}</div>
      <small class="err" id="readError"></small><h3>Category colours</h3><div class="tints">${settings.categoryTints.map((category) => `<label>
        <input type="color" data-tint="${escapeHtml(category.id)}" value="${escapeHtml(category.tintColor)}">
        <img src="/animation/assets/home/island-${known.includes(category.id) ? category.id : 'creative'}.webp" alt="" style="background:${escapeHtml(category.tintColor)}"><span>${escapeHtml(category.name)}</span></label>`).join('')}</div>
      <small class="err" id="saveError"></small><div class="formEnd"><button type="button" class="hhBtn hhBtnPrimary" id="saveColours">Save colours</button></div>`;
  }
  const textPanel = () => `<div class="field"><label for="page">Page</label><select id="page">${PAGES.map(([id, label]) => `<option value="${id}">${label}</option>`).join('')}</select></div>
    <div id="pen">${penHint()}</div>
    <label class="mySearch">${icon('find')}<input type="search" id="findText" placeholder="Find a text" aria-label="Find a text on this page"></label>
    <div class="texts" id="texts"></div>`;
  const penHint = () => `<p class="hint">${icon('eye')}<span>Click any text on the page to change it, or find it here.</span></p>`;

  box.innerHTML = `<div class="editor"><section class="myPanel isPadded formBox">${isColours ? colourPanel() : textPanel()}</section>${preview()}</div>`;
  const site = find('#site');

  /* ---------- The page in the preview ---------- */
  const inside = () => site.contentDocument;
  const spots = () => [...(inside()?.querySelectorAll('[data-content-key],[data-content-image]') || [])];
  const keyOf = (node) => node.dataset.contentKey || node.dataset.contentImage;
  const spotsOf = (id) => spots().filter((node) => keyOf(node) === id);
  const isPicture = (id) => spotsOf(id).some((node) => node.dataset.contentImage === id);
  // The saved English text. The page itself may be showing Arabic.
  const savedText = (id) => isPicture(id) ? websiteContent.blocks[id].imageUrl : websiteContent.blocks[id].body;
  const write = (id, value) => spotsOf(id).forEach((node) => {
    if (node.dataset.contentImage) node.src = value;
    else node.textContent = value;
  });

  function fit() {
    const view = find('.browserView'), width = onPhone ? 390 : 1280, scale = Math.min(1, view.clientWidth / width);
    site.style.cssText = `width:${width}px;height:${view.clientHeight / scale}px;transform:scale(${scale})`;
  }

  function ready() {
    const page = inside();
    if (!page?.body) return;
    const style = page.createElement('style');
    style.textContent = '[data-content-key],[data-content-image]{cursor:pointer!important}' + (isColours ? '' :
      '[data-content-key]:hover,[data-content-image]:hover{outline:2px dashed #1E6B52!important;outline-offset:4px}.hhPen{outline:3px solid #E0A83A!important;outline-offset:4px}');
    page.head.append(style);
    // In the preview a click chooses a text. It never leaves the page or sends a form.
    page.addEventListener('click', (event) => {
      event.preventDefault();
      event.stopImmediatePropagation();
      const spot = event.target.closest('[data-content-key],[data-content-image]');
      if (spot && !isColours) openPen(keyOf(spot));
    }, true);
    page.addEventListener('submit', (event) => event.preventDefault(), true);
    fit();
    if (isColours) paint();
    else listTexts();
  }
  site.addEventListener('load', ready);
  if (inside()?.readyState === 'complete' && inside().location.href !== 'about:blank') ready();
  addEventListener('resize', fit);
  fit();

  /* ---------- Texts and pictures ---------- */
  function listTexts() {
    const words = find('#findText').value.trim().toLowerCase();
    const ids = [...new Set(spots().map(keyOf))].filter((id) => websiteContent.blocks[id]);
    const rows = ids.map((id) => [id, isPicture(id) ? `Picture: ${websiteContent.blocks[id].title}` : websiteContent.blocks[id].body])
      .filter(([, text]) => text.toLowerCase().includes(words));
    find('#texts').innerHTML = rows.map(([id, text]) => `<button type="button" data-text="${escapeHtml(id)}" aria-current="${id === key}">${escapeHtml(text.length > 74 ? text.slice(0, 74) + '…' : text)}</button>`).join('') ||
      '<p class="myMuted">No text matches.</p>';
  }

  function openPen(id) {
    if (!websiteContent.blocks[id]) return;
    if (key && key !== id) write(key, savedText(key));
    key = id;
    const picture = isPicture(id);
    spots().forEach((node) => node.classList.toggle('hhPen', keyOf(node) === id));
    spotsOf(id).find((node) => node.getClientRects().length)?.scrollIntoView({ block: 'center', behavior: 'smooth' });
    find('#pen').innerHTML = `<div class="field"><label for="ink">${picture ? 'Picture address' : 'Text'}</label>
      <textarea id="ink" data-check="text" rows="${picture ? 2 : 4}" maxlength="${picture ? 512 : 5000}" aria-describedby="inkError">${escapeHtml(savedText(id))}</textarea>
      ${picture ? '<small>An address that starts with https:// or a picture of the site.</small>' : ''}<small class="err" id="inkError"></small></div>
      <div class="pair"><button type="button" class="hhBtn isSoft" id="undo">Undo</button><button type="button" class="hhBtn hhBtnPrimary" id="saveText">${picture ? 'Save picture' : 'Save text'}</button></div>
      <button type="button" class="hhBtn isSoft" id="original">${picture ? 'Original picture' : 'Original text'}</button>`;
    showOriginal();
    find('#ink').focus({ preventScroll: true });
    listTexts();
    find('#texts [aria-current="true"]')?.scrollIntoView({ block: 'nearest' });
  }

  // The button is there only when the saved text is not the original one.
  const isOriginal = (id) => { const now = websiteContent.blocks[id], first = originalSiteBlocks[id]; return !first || now.body === first.body && (now.imageUrl || '') === (first.imageUrl || ''); };
  const showOriginal = () => { find('#original').hidden = isOriginal(key); };
  async function bringBack(button) {
    const id = key;
    button.disabled = true;
    try {
      settings = await save('content/' + encodeURIComponent(id), null, 'DELETE');
      write(id, savedText(id));
      openPen(id);
      say('The original is back. Visitors see it now.');
    } catch (error) {
      put(find('#inkError'), error.message);
      button.disabled = false;
    }
  }

  async function saveText(button) {
    const ink = find('#ink');
    if (!checkField(ink)) return;
    const block = websiteContent.blocks[key], picture = isPicture(key), id = key;
    button.disabled = true;
    try {
      settings = await save('content/' + encodeURIComponent(id), { body: picture ? block.body : ink.value.trim(), imageUrl: picture ? ink.value.trim() : block.imageUrl || '' });
      write(id, savedText(id));
      listTexts();
      showOriginal();
      say('Saved. Visitors see the change now.');
    } catch (error) {
      put(find('#inkError'), error.message);
    }
    button.disabled = false;
  }

  /* ---------- Colours ---------- */
  function brightness(colour) {
    const [red, green, blue] = [1, 3, 5].map((i) => parseInt(colour.slice(i, i + 2), 16) / 255)
      .map((value) => value <= .04045 ? value / 12.92 : ((value + .055) / 1.055) ** 2.4);
    return .2126 * red + .7152 * green + .0722 * blue;
  }
  function contrast(one, two) {
    const [light, dark] = [brightness(one), brightness(two)].sort((a, b) => b - a);
    return (light + .05) / (dark + .05);
  }
  function paint() {
    const root = inside()?.documentElement;
    if (root) COLOURS.forEach(([name]) => root.style.setProperty(siteThemeProperties[name], theme[name]));
    // 4.5 is the smallest contrast that everyone can read (WCAG AA).
    const wrong = [];
    if (contrast(theme.text, theme.background) < 4.5) wrong.push('Text is hard to read on this background. Choose a darker text or a lighter background.');
    if (contrast(theme.primary, '#FFFFFF') < 4.5) wrong.push('White words are hard to read on this main colour. Choose a darker one.');
    put(find('#readError'), wrong.join(' '));
    find('#saveColours').disabled = wrong.length > 0;
    findAll('[data-first]').forEach((button) => {
      const [name, , , first] = COLOURS.find(([id]) => id === button.dataset.first);
      button.disabled = theme[name].toUpperCase() === first.toUpperCase();
    });
  }
  async function saveColours(button) {
    button.disabled = true;
    put(find('#saveError'), '');
    try {
      settings = await save('theme', {
        theme, defaultCommissionPercent: settings.site.rates.defaultCommissionPercent,
        categoryTints: Object.fromEntries(findAll('[data-tint]').map((input) => [input.dataset.tint, input.value]))
      });
      say('Saved. Visitors see the new colours.');
    } catch (error) {
      put(find('#saveError'), error.message);
    }
    button.disabled = false;
  }

  // Hobi changed the colours while this page is open.
  document.addEventListener('hh:colours', (event) => {
    Object.assign(theme, event.detail);
    settings.site.theme = { ...event.detail };
    findAll('[data-colour]').forEach((input) => { input.value = theme[input.dataset.colour]; });
    if (find('#saveColours')) paint();
  });

  /* ---------- Clicks and typing ---------- */
  box.addEventListener('input', (event) => {
    const input = event.target;
    if (input.id === 'findText') listTexts();
    if (input.id === 'ink' && !isPicture(key)) write(key, input.value);
    if (input.dataset.colour) { theme[input.dataset.colour] = input.value; paint(); }
    if (input.dataset.tint) input.parentElement.querySelector('img').style.background = input.value;
  });
  box.addEventListener('change', (event) => {
    if (event.target.id === 'ink' && isPicture(key)) write(key, event.target.value);
    if (event.target.id !== 'page') return;
    page = event.target.value;
    key = '';
    find('#pen').innerHTML = penHint();
    find('#siteName').textContent = pageName();
    site.src = address();
  });
  box.addEventListener('click', (event) => {
    const button = event.target.closest('button');
    if (!button) return;
    if (button.dataset.text) openPen(button.dataset.text);
    if (button.id === 'undo') { write(key, savedText(key)); find('#ink').value = savedText(key); checkField(find('#ink')); }
    if (button.id === 'saveText') saveText(button);
    if (button.id === 'original') bringBack(button);
    if (button.id === 'saveColours') saveColours(button);
    if (button.dataset.first) {
      const [name, , , first] = COLOURS.find(([id]) => id === button.dataset.first);
      theme[name] = find(`[data-colour="${name}"]`).value = first;
      paint();
    }
    if (button.dataset.screen) {
      onPhone = button.dataset.screen === 'phone';
      find('.browser').classList.toggle('isPhone', onPhone);
      findAll('[data-screen]').forEach((other) => other.setAttribute('aria-pressed', String(other === button)));
      fit();
    }
  });
})();
