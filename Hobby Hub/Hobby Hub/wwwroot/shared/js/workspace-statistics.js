/* workspace-statistics.js | The numbers and charts of both dashboards. The page gives the data in #statistics. */
(() => {
  'use strict';
  const { find, findAll, fils, columns } = Workspace;
  const data = JSON.parse(find('#statistics').textContent);
  const admin = document.body.dataset.workspace === 'admin';
  const sum = (list) => list.reduce((total, value) => total + value, 0);
  const inDinars = (list) => list.map((value) => value / 1000);

  // up: a rising number is good news, so it is green and has an arrow. A lower number is said plainly.
  function compare(now, before, period) {
    const words = period === 'weeks' ? 'than the 8 weeks before' : 'than the 6 months before';
    if (now === before) return `<span>the same as before</span>`;
    return now > before ? `<span class="up">↑ ${now - before}</span> <span>more ${words}</span>` : `<span>${before - now} fewer ${words}</span>`;
  }
  const fact = (label, value, note) => `<div><dt>${label}</dt><dd><b>${value}</b><span>${note}</span></dd></div>`;

  function draw(period) {
    const now = data[period], box = find('#facts');
    const booked = Number(box.dataset.booked), seats = Number(box.dataset.seats);
    const filled = fact('Seats filled', seats ? Math.round(100 * booked / seats) + '%' : '0%', `${booked} of ${seats} seats`);
    const bookings = fact('Bookings', sum(now.bookings), compare(sum(now.bookings), now.earlierBookings, period));
    const top = data.hobbies[0];

    if (admin) {
      const income = [now.commissionFils, now.homepageFils, now.listingFils];
      const total = sum(income.map(sum));
      box.innerHTML = fact('Members', data.members, now.newMembers ? `<span class="up">↑ ${now.newMembers}</span> <span>new members</span>` : 'no new members') +
        bookings + filled + fact('Organizers', box.dataset.organizers, `${box.dataset.hosting} offering something now`);
      find('#earnings').textContent = fils(total);
      find('#earningsPeriod').textContent = period === 'weeks' ? 'Last 8 weeks' : 'Last 6 months';
      find('#earningsSplit').innerHTML = income.map((list, i) => sum(list)
        ? `<span style="--w:${100 * sum(list) / total}%;--c:var(--c${i + 1})"></span>` : '').join('');
      find('#earningsSplit').hidden = !total;
      findAll('[data-income]').forEach((node, i) => { node.textContent = fils(sum(income[i])); });
      find('#chartTitle').textContent = period === 'weeks' ? 'HobbyHub income per week, JOD' : 'HobbyHub income per month, JOD';
      find('#chart').innerHTML = columns(income.map(inDinars), now.labels, ['Commission', 'Homepage fees', 'Free listing fees']);
    } else {
      box.innerHTML = bookings + filled + fact('Your earnings', fils(now.shareFils), 'after HobbyHub’s part') +
        fact('Most booked', top ? escapeHtml(top.name) : '–', top ? `${top.bookings} ${top.bookings === 1 ? 'booking' : 'bookings'} in 8 weeks` : 'no bookings yet');
      find('#chartTitle').textContent = period === 'weeks' ? 'Bookings per week' : 'Bookings per month';
      find('#chart').innerHTML = columns([now.bookings], now.labels, ['Bookings']);
    }
    findAll('[data-period]').forEach((button) => button.setAttribute('aria-pressed', String(button.dataset.period === period)));
  }

  document.addEventListener('click', (event) => {
    const button = event.target.closest('[data-period]');
    if (button) draw(button.dataset.period);
  });
  let wide = innerWidth >= 768;
  addEventListener('resize', () => {
    if (wide === (innerWidth >= 768)) return;
    wide = !wide;
    draw(find('[data-period][aria-pressed="true"]').dataset.period);
  });
  draw('weeks');
})();
