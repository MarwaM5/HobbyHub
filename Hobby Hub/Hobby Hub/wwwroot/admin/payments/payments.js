/* payments.js | The three lists of money: what organizers earned, publishing fees and member bookings. */
(async () => {
  'use strict';
  const { find, fils, smallPicture } = Workspace;
  const { row, show, load, pill, count, link, day } = Records;
  const tab = find('#payments').dataset.tab;
  const cash = (amount) => `<b class="cash">${fils(amount)}</b>`;

  if (tab === 'receipts') {
    const requests = await load('/admin/activity-requests');
    if (!requests) return;
    // Only offers with a fee have something to pay.
    show(['Activity', 'Organizer pays', 'Status', 'Action'], requests.filter((request) => request.agreedFeeFils > 0).map((request) => {
      const paid = ['ReadyToPublish', 'Published'].includes(request.reviewStatus);
      const status = request.reviewStatus === 'Declined' ? pill('Declined') : paid ? pill(request.paidWith ? `Paid by ${request.paidWith}` : 'Paid', 'isLive')
        : request.offerExpired ? pill('Expired', 'isYou') : pill(request.reviewStatus === 'AwaitingFees' ? 'Not paid yet' : 'Not agreed yet');
      return row({
        picture: smallPicture(request.hobby), title: request.title, sub: request.submittedBusinessName, info: [cash(request.agreedFeeFils)], status,
        actions: paid ? link('Receipt', `/admin/invoices/fee/${request.id}`, `Receipt for ${request.title}`)
          : link('Open request', `/admin/requests/${request.id}`, `Open ${request.title}`)
      });
    }), 'No publishing fees yet');
    return;
  }

  const records = await load('/admin/booking-payments');
  if (!records) return;

  if (tab === 'payments') {
    const only = new URLSearchParams(location.search).get('activity');
    show(['Member', 'Paid on', 'Member paid', 'HobbyHub keeps', 'Status', 'Action'], records.bookings.filter((booking) => !only || String(booking.activityId) === only).map((booking) => {
      const payment = booking.payment, paid = payment?.status === 'Succeeded';
      const kept = paid ? HobbyHubService.split(payment.amountFils, booking.bookedCommissionPercent).commissionFils : 0;
      const status = paid ? pill(`Paid by ${payment.method}`, 'isLive') : booking.priceFils === 0 ? pill('Free')
        : payment?.status === 'Unknown' ? pill('Needs a check', 'isYou') : pill('Not paid yet');
      return row({
        picture: smallPicture(booking.hobby), title: booking.user, sub: booking.activity,
        info: [paid ? day(booking.confirmedAt) : '–', booking.priceFils === 0 ? 'Free' : cash(payment?.amountFils ?? booking.priceFils), paid ? fils(kept) : '–'],
        status, actions: paid ? link('Receipt', `/admin/invoices/booking/${booking.enrollmentId}`, `Receipt for ${booking.user}, ${booking.activity}`) : ''
      });
    }), 'No bookings yet');
    return;
  }

  /* ---------- What organizers earned ---------- */
  const rows = records.settlements;
  const order = (item) => item.status === 'paidOut' ? 2 : item.ready ? 0 : 1;
  show(['Activity', 'Members paid', 'HobbyHub keeps', 'Organizer gets', 'Status', 'Action'], [...rows].sort((a, b) => order(a) - order(b)).map((item) => {
    const isPaid = item.status === 'paidOut';
    return row({
      picture: smallPicture(item.hobby), title: item.title, sub: `${item.organizer}, ${count(item.bookings, 'paid booking', 'paid bookings')}`,
      info: [fils(item.grossFils), fils(item.commissionFils), cash(item.payableFils)],
      status: isPaid ? pill(`Paid by ${item.recipient.method === 'paypal' ? 'PayPal' : 'CliQ'}`, 'isLive') : item.ready ? pill('Ready', 'isYou') : pill('After the last session'),
      actions: isPaid ? link('Receipt', `/admin/invoices/payout/${item.id}`, `Receipt for ${item.title}`)
        : item.ready ? link('Pay', `/admin/payments/payout/${item.id}`, `Pay for ${item.title}`, 'hhBtnPrimary')
          : item.requestId ? link('View', `/admin/requests/${item.requestId}`, `View ${item.title}`) : ''
    });
  }), 'No paid bookings yet');
})();
