/* records.js | One row of an administrator list, and the list itself. */
const Records = (() => {
  'use strict';
  const { find, icon } = Workspace;

  // kind: isYou (needs an answer), isLive (active, shown, paid) or empty.
  const pill = (text, kind = '') => `<span class="turn ${kind}">${text}</span>`;
  const count = (number, one, many) => `${number} ${number === 1 ? one : many}`;
  const button = (text, name, id, label = text, kind = 'isSoft') =>
    `<button type="button" class="hhBtn ${kind}" data-${name}="${escapeHtml(id)}" aria-label="${escapeHtml(label)}">${text}</button>`;
  const link = (text, url, label = text, kind = 'isSoft') =>
    `<a class="hhBtn ${kind}" href="${escapeHtml(url)}" aria-label="${escapeHtml(label)}">${text}</a>`;

  // title and sub are plain text. info, status and actions are HTML that the page already made safe.
  // info is a list: one value for each column between the name and the status. photo is the picture of a person.
  function row({ picture, photo, tint, mark, title, sub, info = [], status = '', actions = '' }) {
    const front = photo ? `<img class="pic isPerson" src="${escapeHtml(photo)}" alt="" loading="lazy">` : picture
      ? `<img class="pic ${tint ? 'isIsle' : ''}" ${tint ? `style="background:${escapeHtml(tint)}"` : ''} src="${escapeHtml(picture)}" alt="" loading="lazy">`
      : `<span class="num ${mark?.length === 1 ? 'isPerson' : ''}" aria-hidden="true">${escapeHtml(mark ?? '')}</span>`;
    return `<div class="item" data-row="${escapeHtml(`${title} ${sub}`)}">${front}
      <div><strong>${escapeHtml(title)}</strong><small>${escapeHtml(sub)}</small></div>
      ${info.map((value) => `<div class="info">${value}</div>`).join('')}<div class="pill">${status}</div><div class="acts">${actions}</div></div>`;
  }

  // Draws the titles of the columns and the rows. It keeps the words that are already in the search box.
  function show(titles, rows, empty = 'Nothing here yet') {
    const list = find('#list');
    list.className = 'rows';
    list.style.setProperty('--middle', titles.length - 3);
    list.innerHTML = rows.length
      ? `<div class="itemHead">${titles.map((title) => `<span>${title}</span>`).join('')}</div>${rows.join('')}`
      : `<div class="myEmpty"><h2>${empty}</h2></div>`;
    Workspace.nameCells(list);
    const search = find('[data-find]');
    if (search?.value) search.dispatchEvent(new Event('input', { bubbles: true }));
  }

  // Loads the records of a page. When it fails, the page says so and offers to try again.
  async function load(url, box = find('#list')) {
    try {
      return await Workspace.read(url);
    } catch (error) {
      box.innerHTML = `<div class="myEmpty" role="alert"><h2>${escapeHtml(error.message)}</h2><p>Check your connection.</p>
        <button type="button" class="hhBtn isSoft" data-again>Try again</button></div>`;
      find('[data-again]', box).addEventListener('click', () => location.reload());
      return null;
    }
  }

  const amman = new Intl.DateTimeFormat('en-GB', { timeZone: 'Asia/Amman', day: 'numeric', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' });
  const ammanDay = new Intl.DateTimeFormat('en-GB', { timeZone: 'Asia/Amman', day: 'numeric', month: 'short', year: 'numeric' });
  // The database keeps UTC without a letter at the end.
  const utc = (value) => new Date(value.endsWith('Z') ? value : value + 'Z');
  const time = (value) => value ? amman.format(utc(value)) : '';
  const day = (value) => value ? ammanDay.format(utc(value)) : '';
  // For a date and time field: 2027-01-14T16:00 in Amman.
  const forField = (value) => utc(value).toLocaleString('sv-SE', { timeZone: 'Asia/Amman' }).replace(' ', 'T').slice(0, 16);
  const today = () => new Date().toLocaleDateString('sv-SE', { timeZone: 'Asia/Amman' });

  const hint = (name, text) => `<p class="hint">${icon(name)}<span>${text}</span></p>`;
  const tick = (name, text) => `<div class="tickBox"><label class="tick"><input type="checkbox" name="${name}" value="true" data-check="tick"><span><strong>${text}</strong></span></label><small class="err"></small></div>`;
  const choose = (name, label, options, selected) => `<div class="field"><label for="choose-${name}">${label}</label>
    <select id="choose-${name}" name="${name}">${options.map(([value, text]) =>
      `<option value="${escapeHtml(value)}" ${String(value) === String(selected) ? 'selected' : ''}>${escapeHtml(text)}</option>`).join('')}</select></div>`;

  return { row, show, load, pill, count, button, link, time, day, utc, forField, today, hint, tick, choose };
})();
