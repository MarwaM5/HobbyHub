/* workspace-fees.js | The fees explained in words and numbers. Used by the activity form and the "How fees work" page.
   The prices come from the page (#rates), so they always match what the administrator saved. */
const Fees = (() => {
  'use strict';
  const { icon, fils } = Workspace;
  const rates = JSON.parse(Workspace.find('#rates').textContent);
  const percent = Number(rates.defaultCommissionPercent), yours = Number((100 - percent).toFixed(2));

  const day = (date) => new Date(date.slice(0, 10) + 'T00:00:00Z').toLocaleDateString('en-GB', { weekday: 'short', day: 'numeric', month: 'short', timeZone: 'UTC' });
  const when = (value) => `${day(value)}, ${value.slice(11, 16)}`;
  const ammanNow = () => new Date().toLocaleString('sv-SE', { timeZone: 'Asia/Amman' }).replace(' ', 'T').slice(0, 16);

  function periodText(hours) {
    const days = Math.floor(hours / 24), rest = Math.round(hours % 24);
    const parts = [];
    if (days) parts.push(`${days} ${days === 1 ? 'day' : 'days'}`);
    if (rest) parts.push(`${rest} ${rest === 1 ? 'hour' : 'hours'}`);
    return parts.join(' and ');
  }

  // plan: { price, featured, open, close, last }. The server calculates the final fee again in the offer.
  function bill(plan) {
    const hours = (new Date(plan.close + 'Z') - new Date(plan.open + 'Z')) / 3600000 || 0;
    const known = /^\d+(\.\d{1,3})?$/.test(plan.price), price = known ? HobbyHubService.toFils(plan.price) : 0;
    const perDay = (rate) => hours > 0 ? Math.round(hours / 24 * rate) : 0;
    const listing = known && price === 0 ? perDay(rates.freeListingDailyFils) : 0;
    const homepage = plan.featured ? perDay(rates.homepageDailyFils) : 0;
    const share = HobbyHubService.split(price, percent);
    return { known, price, hours, period: periodText(hours), listing, homepage, total: listing + homepage,
      share: share.payableFils, commission: share.commissionFils };
  }

  const rules = (plan, sum) => `<div class="rules">
    <article class="${sum.known && sum.price ? 'isOn' : ''}"><h3>Paid activity</h3><p>HobbyHub keeps <b>${percent}% of each paid booking</b>. You receive the other ${yours}%. There is no publishing fee, and nothing to pay for empty seats.</p></article>
    <article class="${sum.known && !sum.price ? 'isOn' : ''}"><h3>Free activity</h3><p>Members join for free and HobbyHub takes nothing from the ticket. You pay <b>${fils(rates.freeListingDailyFils)} a day</b> while it is listed.</p></article>
    <article class="${plan.featured ? 'isOn' : ''}"><h3>Homepage, optional</h3><p>Your activity also appears on the homepage until bookings close. It adds <b>${fils(rates.homepageDailyFils)} a day</b>, for paid and free activities.</p></article></div>`;

  const ticket = (sum) => `<h3>Each ${fils(sum.price)} ticket</h3><div class="ticket">
    <div style="--w:${yours}%;--c:var(--c1)"><b>${fils(sum.share)}</b><span>You receive, ${yours}%</span></div>
    <div style="--w:${percent}%;--c:var(--c2)"><b>${fils(sum.commission)}</b><span>HobbyHub, ${percent}%</span></div></div>`;

  function publishing(plan, sum) {
    if (!sum.known) return '<p class="said">Enter the ticket price above to see your amounts.</p>';
    if (sum.hours <= 0) return `<p class="said isWrong">${icon('warn')}<span>Fix the dates above to see your fee.</span></p>`;
    const line = (name, rate, amount) => `<div><dt>${name}<small>${sum.period} × ${fils(rate)} a day</small></dt><dd>${fils(amount)}</dd></div>`;
    return `<dl class="ledger">${sum.price ? '' : line('Shown on the Activities page', rates.freeListingDailyFils, sum.listing)}
      ${plan.featured ? line('Shown on the homepage', rates.homepageDailyFils, sum.homepage) : ''}
      <div class="total"><dt>Publishing fee, paid once<small>${sum.total ? 'Part of a day is charged by the hour. HobbyHub confirms the final amount in your offer.'
        : 'A paid activity without the homepage has nothing to pay before it goes live.'}</small></dt><dd>${fils(sum.total)}</dd></div></dl>`;
  }

  function timeline(plan, sum) {
    const step = (time, title, text) => `<li><b>${time}</b><div><strong>${title}</strong><span>${text}</span></div></li>`;
    return `<ol class="when">
      ${step('Today', 'You send the activity', 'You pay nothing now.')}
      ${step('Next', 'HobbyHub sends you an offer', 'You can accept it, ask for a change or decline it.')}
      ${sum.total ? step(`Before ${when(plan.open)}`, 'You pay the publishing fee by CliQ', `${fils(sum.total)}, after you accept the offer. The activity is not published until it arrives.`)
        : step('No payment', 'Nothing to pay before publishing', 'Your activity is published after you accept the offer.')}
      ${step(when(plan.open), 'Your activity goes live', sum.price ? 'Members pay HobbyHub when they book.' : 'Members can reserve a free seat.')}
      ${sum.price ? step(`After ${day(plan.last)}`, 'HobbyHub sends you your earnings by CliQ', `${fils(sum.share)} for every paid booking, sent to your IBAN after the last session.`)
        : step(day(plan.last), 'Your last session', 'There is no payout for a free activity.')}</ol>`;
  }

  return { rates, percent, day, when, ammanNow, bill, rules, ticket, publishing, timeline };
})();
