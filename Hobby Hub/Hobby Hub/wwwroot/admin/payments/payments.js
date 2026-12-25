/* payments.js | The three lists of money: organizers' share, publishing fees and member bookings. */
(async () => {
  'use strict';
  const { find, fils, hobbyPicture } = Workspace;
  const { row, show, load, pill, count, link, day } = Records;
  const tab = find('#payments').dataset.tab;
  const cash = (amount, note = '') => `<b class="cash">${fils(amount)}</b>${note ? `<small>${note}</small>` : ''}`;

  if (tab === 'receipts') {
    const requests = await load('/admin/activity-requests');
    if (!requests) return;
    // Only offers with a fee have something to pay.
    show(requests.filter((request) => request.agreedFeeFils > 0).map((request) => {
      const paid = ['ReadyToPublish', 'Published'].includes(request.reviewStatus);
      const status = request.reviewStatus === 'Declined' ? pill('Declined') : paid ? pill('Paid', 'isLive')
        : request.offerExpired ? pill('Expired', 'isYou') : pill(request.reviewStatus === 'AwaitingFees' ? 'Not paid yet' : 'Not agreed yet');
      return row({
        picture: hobbyPicture(request.hobby), title: request.title, sub: request.submittedBusinessName, info: cash(request.agreedFeeFils), status,
        actions: paid ? link('Invoice', `/admin/invoices/fee/${request.id}`, `Invoice for ${request.title}`)
          : link('Open request', `/admin/requests/${request.id}`, `Open ${request.title}`)
      });
    }), 'No publishing fees yet');
    return;
  }

  const records = await load('/admin/booking-payments');
  if (!records) return;

  if (tab === 'payments') {
    const only = new URLSearchParams(location.search).get('activity');
    show(records.bookings.filter((booking) => !only || String(booking.activityId) === only).map((booking) => {
      const payment = booking.payment, paid = payment?.status === 'Succeeded';
      const kept = paid ? HobbyHubService.split(payment.amountFils, booking.bookedCommissionPercent).commissionFils : 0;
      const status = paid ? pill('Paid', 'isLive') : booking.priceFils === 0 ? pill('Free')
        : payment?.status === 'Unknown' ? pill('Needs a check', 'isYou') : pill('Not paid yet');
      return row({
        picture: hobbyPicture(booking.hobby), title: booking.user, sub: booking.activity + (paid && booking.confirmedAt ? `, ${day(booking.confirmedAt)}` : ''),
        info: booking.priceFils === 0 ? '<b class="cash">Free</b>' : cash(payment?.amountFils ?? booking.priceFils, paid ? `<span>commission</span> ${fils(kept)}` : ''),
        status, actions: paid ? link('Receipt', `/admin/invoices/booking/${booking.enrollmentId}`, `Receipt for ${booking.user}, ${booking.activity}`) : ''
      });
    }), 'No bookings yet');
    return;
  }

  /* ---------- Organizers' share ---------- */
  const rows = records.settlements;
  const sum = (list, key) => list.reduce((total, item) => total + item[key], 0);
  const paid = rows.filter((item) => item.status === 'paidOut'), open = rows.filter((item) => item.status !== 'paidOut');
  const ready = open.filter((item) => item.ready), later = open.filter((item) => !item.ready);
  const fact = (label, amount, note) => `<div><dt>${label}</dt><dd><b>${fils(amount)}</b><span>${note}</span></dd></div>`;
  find('#totals').innerHTML =
    fact('Members paid', sum(rows, 'grossFils'), count(sum(rows, 'bookings'), 'paid booking', 'paid bookings')) +
    fact('HobbyHub keeps', sum(rows, 'commissionFils'), 'commission') +
    fact('Ready to pay now', sum(ready, 'payableFils'), count(ready.length, 'activity', 'activities')) +
    fact('For organizers later', sum(later, 'payableFils'), 'after the last session');

  const order = (item) => item.status === 'paidOut' ? 2 : item.ready ? 0 : 1;
  show([...rows].sort((a, b) => order(a) - order(b)).map((item) => {
    const isPaid = item.status === 'paidOut';
    return row({
      picture: hobbyPicture(item.hobby), title: item.title, sub: `${item.organizer}, ${count(item.bookings, 'paid booking', 'paid bookings')}`,
      info: cash(item.payableFils, `<span>commission</span> ${fils(item.commissionFils)}`),
      status: isPaid ? pill('Paid', 'isLive') : item.ready ? pill('Ready', 'isYou') : pill('After the last session'),
      actions: isPaid ? link('Statement', `/admin/invoices/payout/${item.id}`, `Statement for ${item.title}`)
        : item.ready ? link('Pay', `/admin/payments/payout/${item.id}`, `Pay for ${item.title}`, 'hhBtnPrimary')
          : item.requestId ? link('View', `/admin/requests/${item.requestId}`, `View ${item.title}`) : ''
    });
  }), 'No paid bookings yet');
})();
