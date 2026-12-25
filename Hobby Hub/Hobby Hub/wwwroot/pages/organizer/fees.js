/* fees.js | The calculator on "How fees work". Nothing is saved. */
(() => {
  'use strict';
  const { find, fils, show, RULES } = Workspace;
  const form = find('#feeForm');
  const later = (days, time) => new Date(Date.now() + days * 86400000).toISOString().slice(0, 10) + 'T' + time;
  form.open.value = later(3, '09:00');
  form.close.value = later(17, '18:00');

  function draw() {
    const plan = { price: form.price.value, featured: form.featured.checked, open: form.open.value, close: form.close.value, last: form.close.value };
    const sum = Fees.bill(plan), seats = Number(form.seats.value);
    show(form.close, plan.open && plan.close && sum.hours > 0 ? '' : 'Close bookings after the time you show the activity.');
    find('#feeRules').innerHTML = Fees.rules(plan, sum);
    const full = sum.price && !RULES.seats(form.seats.value) ? `<p>If all ${seats} seats fill, you receive <strong>${fils(sum.share * seats)}</strong>.</p>` : '';
    find('#feeAnswer').innerHTML = (sum.price ? Fees.ticket(sum) + full : '') + '<h3>Your publishing fee</h3>' + Fees.publishing(plan, sum);
    if (sum.hours > 0) find('#feeTimeline').innerHTML = Fees.timeline(plan, sum);
  }
  form.addEventListener('input', draw);
  form.addEventListener('submit', (event) => event.preventDefault());
  draw();
})();
