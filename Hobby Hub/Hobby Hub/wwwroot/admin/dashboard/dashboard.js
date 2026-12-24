document.addEventListener('DOMContentLoaded', async () => {
  const u = AdminUI,
    e = u.esc,
    fmt = HobbyHubService.money;
  const route = (key, tab) => buildUrl(key, tab ? '?tab=' + tab : '');
  let records = null;
  let messages = null;

  async function getDashboardData(path) {
    const response = await fetch(path, { redirect: 'manual' });
    if (!response.ok) throw Error('Could not load the dashboard records.');
    return response.json();
  }

  async function refreshRecords() {
    [records, messages] = await Promise.all([
      getDashboardData('/admin/dashboard/overview').catch(() => null),
      getDashboardData('/admin/dashboard/messages').catch(() => null),
    ]);
  }

  async function markMessagesRead(panel) {
    if (!panel.open || panel.dataset.markingRead || !messages?.some(message => message.isNew)) return;
    const throughId = messages[0].id;
    panel.dataset.markingRead = 'true';
    try {
      const response = await fetch('/admin/dashboard/messages/read', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          RequestVerificationToken: document.querySelector('#accountLogoutForm input[name=__RequestVerificationToken]').value,
        },
        body: JSON.stringify({ throughId }),
      });
      if (!response.ok || response.redirected) throw Error('Could not mark messages as read.');
      const result = await response.json();
      messages?.forEach(message => { if (message.id <= throughId) message.isNew = false; });
      if (records) records.unread = result.unread;
    } catch (error) {
      u.toast(error.message);
    } finally {
      delete panel.dataset.markingRead;
    }
  }

  await Promise.all([AdminRequestFlow.load(), refreshRecords()]);
  const overview = () => {
    if (!records) return u.panel('Unable to load overview', '<p>Refresh this page to try again.</p>');
    const r = records;
    const testNote = 'Includes CliQ Sandbox test payments';
    const earnings = r.settlement.commissionFils + r.homepageIncomeFils + r.listingIncomeFils;
    const moneyCard = (label, value, note, tab, icon) => `<a class="dbMetric dbMoney" href="${route('adminPayments', tab)}"><span class="dbMetricIcon" aria-hidden="true">${u.icon(icon)}</span><p>${label}</p><strong>${e(fmt(value))}</strong><small>${note}</small></a>`;
    const stat = (label,value,key,tab,icon) => `<a class="dbMetric" href="${route(key,tab)}"><span class="dbMetricIcon">${u.icon(icon)}</span><p>${label}</p><strong>${value}</strong><small>View ${label.toLowerCase()} ↗</small></a>`;
    const breakdown = [['Paid bookings',r.paid,'coral'], ['Free bookings',r.free,'sage'], ['Awaiting payment',r.waiting,'gold']];
    const income = [['Booking commissions',r.settlement.commissionFils], ['Homepage placement',r.homepageIncomeFils], ['Advertising',0], ['Listing & other services',r.listingIncomeFils]];
    const incomeTotal = Math.max(1,...income.map(x=>x[1]));
    const task = (label,count,note,key,tab) => `<a class="dbTask" href="${route(key,tab)}"><span><strong>${label}</strong><small>${note}</small></span><b>${count}</b><span aria-hidden="true">→</span></a>`;
    return `<header class="dbHeading"><div><h2>Your HobbyHub dashboard</h2><p class="adminMuted">Current totals and the work waiting for you.</p></div><div class="dbTopActions"><a class="adminBtn" href="${route('adminCatalog','hobbies')}" title="Communities are created with hobbies">＋ Community</a></div></header>
      <section aria-label="Platform statistics" class="dbStats">${stat('Users',r.users,'adminUsers',undefined,'users')}${stat('Listed activities',r.listed,'adminActivities','activities&listed=true','activities')}${stat('Bookings',r.totalBookings,'adminPayments','payments','bookings')}${stat('Communities',r.communities,'adminCommunities',undefined,'communities')}</section>
      <section aria-label="Money overview" class="dbMoneyGrid">${moneyCard('HobbyHub earnings',earnings,'Commissions and service fees. ' + testNote,'payments','earnings')}${moneyCard('Organizer shares to pay',r.settlement.outstandingFils,r.settlement.outstandingFils ? testNote : 'No eligible organizer shares outstanding','payouts','payments')}${moneyCard('Display fees to collect',r.pendingFeesFils,r.pendingFeesFils ? 'Accepted offers awaiting payment' : 'No current offers have unpaid display fees','receipts','invoice')}</section>
      <div class="dbMainGrid"><section class="adminPanel"><div class="dashboardSectionTitle"><h2>Needs your attention</h2><a href="${route('adminDashboard','inbox')}">Open inbox →</a></div>${task('Activity requests',r.requests,'Requests still being reviewed or prepared','adminDashboard','inbox')}${task('Unread messages',r.unread,'General enquiries waiting to be read','adminDashboard','inbox')}${task('Display payments to verify',r.pendingFees,'Confirm incoming fees before publication','adminPayments','receipts')}${task('Organizer payments ready',r.settlement.ready,'Activities ended; ready to review and settle','adminPayments','payouts')}${task('Draft activities',r.drafts,'Activities not published yet','adminActivities','activities')}</section>
      <div class="adminPanel dbAnalytics"><section aria-label="Booking statistics"><div class="dashboardSectionTitle"><h2>Booking statistics</h2><a href="${route('adminPayments','payments')}">View bookings →</a></div><p class="adminMuted">${r.totalBookings} total bookings</p><div class="dbBookingBars">${breakdown.map(([label,count,color])=>`<div class="dbBarRow"><div><span>${label}</span><strong>${count}</strong></div><div class="dashboardIncomeTrack"><span class="${color}" style="width:${r.totalBookings ? count/r.totalBookings*100 : 0}%"></span></div></div>`).join('')}</div></section><section aria-label="Earnings breakdown"><h2>Earnings breakdown</h2><p class="adminMuted">Income belonging to HobbyHub. ${testNote}.</p>${income.map(([label,value])=>`<div class="dbBarRow"><div><span>${label}</span><strong>${e(fmt(value))}</strong></div><div class="dashboardIncomeTrack"><span class="coral" style="width:${value/incomeTotal*100}%"></span></div></div>`).join('')}</section></div></div>`;
  };
  const requestedId = new URLSearchParams(location.search).get("request");
  let openedRequest = false;
  u.start({
    page: 'dashboard',
    bind: (host, state, refresh) => {
      AdminRequestFlow.bind(host, state, async () => {
        await refreshRecords();
        refresh();
      });
      if (!openedRequest && /^\d+$/.test(requestedId || '')) {
        const request = host.querySelector('[data-saved-request="' + requestedId + '"]');
        if (request) {
          openedRequest = true;
          request.click();
        }
      }
      const panel = host.querySelector('#generalMessages');
      panel?.addEventListener('toggle', () => markMessagesRead(panel));
      if (panel && location.hash === '#generalMessages') {
        panel.open = true;
        panel.scrollIntoView({ block: 'start' });
      }
    },
    tabs: [
      { id: 'overview', label: 'Overview', render: overview },
      {
        id: 'inbox',
        label: 'Activity requests & messages',
        render: () => AdminRequestFlow.inbox(messages),
      },
    ],
  });
});
