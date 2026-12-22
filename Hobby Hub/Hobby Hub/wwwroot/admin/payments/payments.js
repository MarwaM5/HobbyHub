document.addEventListener('DOMContentLoaded', async () => {
  const activityFilter = new URLSearchParams(location.search).get('activity');
  const u = AdminUI,
    m = AdminManager,
    fmt = HobbyHubService.money,
    e = u.esc;
  async function loadPayments() {
    const response = await fetch('/admin/booking-payments');
    if (!response.ok) throw Error('Could not load payments.');
    return response.json();
  }

  let records;
  try {
    [records] = await Promise.all([loadPayments(), AdminRequestFlow.load()]);
  } catch (error) {
    document.querySelector('#adminWorkspace').textContent = error.message;
    return;
  }
  const liveSettlement = {
    details: id => records.settlements.find(row => row.id === id),
    recipientFor: id => ({ recipient: liveSettlement.details(id).recipient }),
    async complete(id, request) {
      const row = liveSettlement.details(id);
      const recipient = SettlementService.validateRecipient(request.recipient);
      if (!request.confirmedReview) throw Error('Confirm the recipient and amount.');
      if (request.mode === 'preview' && !row.simulated) {
        return { ...row, simulated: true, recipientSnapshot: recipient };
      }
      const response = await fetch('/admin/booking-payments/' + id + '/settle', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          RequestVerificationToken: document.querySelector('#accountLogoutForm input[name="__RequestVerificationToken"]').value,
        },
        body: JSON.stringify({
          ...recipient,
          mode: request.mode,
          confirmedReview: request.confirmedReview,
          externalTransferCompleted: request.externalTransferCompleted,
          expectedAmountFils: request.expectedAmountFils,
          paidOn: request.paidOn || null,
          reference: request.reference || null,
          notes: request.notes || null,
        }),
      });
      if (!response.ok) {
        const problem = await response.json().catch(() => ({}));
        throw Error(problem.message || 'Could not record the transfer.');
      }
      records = await loadPayments();
      return liveSettlement.details(id);
    },
  };
  u.start({
    page: 'payments',
    bind(host, state, refresh) {
      m.bind(host, state, refresh);
      AdminRequestFlow.bind(host, state, refresh);
      host.querySelectorAll('[data-sql-payout]').forEach(button => {
        button.addEventListener('click', () => AdminSettlement.open(Number(button.dataset.sqlPayout), refresh, liveSettlement));
      });
    },
    tabs: [
      {
        id: 'payments',
        label: 'Student bookings',
        render: (s) =>
          u.panel(
            'Student bookings',
            u.table(
              records.bookings.filter(row => !activityFilter || String(row.activityId) === activityFilter).map(row => {
                const payment = row.payment;
                const split = payment?.status === 'Succeeded'
                  ? HobbyHubService.split(payment.amountFils, row.bookedCommissionPercent)
                  : null;
                const paymentMode = payment?.executionMode === 'Demo'
                  ? (payment.paymentProvider === 'JoPACC' ? ' · CliQ Sandbox' : ' · Payment preview')
                  : '';
                return {
                  ...row,
                  paid: (split ? fmt(payment.amountFils) : row.priceFils === 0 ? 'Free' :
                    payment?.status === 'Unknown' ? 'Needs verification' : 'Awaiting payment') + paymentMode,
                  commission: split ? fmt(split.commissionFils) : '—',
                  organizerShare: split ? fmt(split.payableFils) : '—',
                };
              }),
              [
                { key: 'user', label: 'Student' },
                { key: 'activity', label: 'Activity', wrap: true },
                { key: 'paid', label: 'Payment' },
                { key: 'commission', label: 'HobbyHub share' },
                { key: 'organizerShare', label: 'Organizer share' },
              ],
                            {
                label: 'bookings',
                details: row => ({
                  student: row.user, activity: row.activity, payment: row.paid,
                  commissionRate: row.commission === '—' ? '—' : row.bookedCommissionPercent + '%',
                  hobbyHubCommission: row.commission, organizerShare: row.organizerShare,
                  ...(row.payment?.providerMessageId && { providerReference: row.payment.providerMessageId }),
                  ...(row.payment?.providerInstructionId && { instructionReference: row.payment.providerInstructionId }),
                }),
              },
            ),
            'These are student ticket payments. Publication/homepage fees are separate.',
          ),
      },
      {
        id: 'receipts',
        label: 'Fees paid to HobbyHub',
        render: (s) =>
          u.panel(
            'Organizer publication payments',
            u.table(
              AdminRequestFlow.records().filter(request => request.agreedFeeFils !== null).map(request => ({
                ...request,
                businessName: request.submittedBusinessName,
                amount: fmt(request.agreedFeeFils),
                receipt: request.offerExpired ? (request.reviewStatus === 'ReadyToPublish' && request.agreedFeeFils > 0
                  ? 'Received · review required' : 'Offer expired') : request.reviewStatus === 'AwaitingFees' ? 'Awaiting payment' :
                  ['ReadyToPublish', 'Published'].includes(request.reviewStatus) ?
                    (request.agreedFeeFils === 0 ? 'Not required' : 'Received') :
                    request.reviewStatus === 'Declined' ? 'Declined' : 'Awaiting approval',
              })),
              [
                { key: 'businessName', label: 'Organizer' },
                { key: 'title', label: 'Activity', wrap: true },
                { key: 'amount', label: 'Agreed display fees' },
                { key: 'receipt', label: 'Status' },
                {
                  label: 'Next step',
                  render: (r) => '<button class="adminBtn secondary" data-saved-request="' + e(r.id) + '">Open request</button>',
                },
              ],
                            {
                label: 'organizer payments',
                details: row => ({
                  activity: row.title, organizer: row.businessName, email: row.submitterEmail,
                  agreedDisplayFees: row.amount, receipt: row.receipt,
                }),
              },
            ),
            'Verify incoming funds inside the request. The invoice and reference are kept with that receipt; no separate invoice creation is needed.',
          ),
      },
      {
        id: 'payouts',
        label: 'Pay organizers',
        render: (s) =>
          u.panel(
            'Organizer booking proceeds',
            u.table(
              records.settlements,
              [
                                { key: 'organizer', label: 'Organizer' },
                { key: 'title', label: 'Activity', wrap: true },
                { label: 'Student payments', render: (r) => fmt(r.grossFils) },
                { label: 'HobbyHub commission', render: (r) => fmt(r.commissionFils) },
                { label: 'To organizer', render: (r) => fmt(r.payableFils) },
                {
                  label: 'Next step',
                  render: (r) => {
                    if (r.status !== 'paidOut' && !r.ready)
                      return '<span class="adminMuted">Available after the final session</span>';
                    const label = r.status === 'paidOut' ? 'View receipt' : 'Review & settle';
                    return '<button class="adminBtn secondary" data-sql-payout="' + e(r.id) + '">' + label + '</button>';
                  },
                },
              ],
                            {
                label: 'settlements',
                details: row => ({
                  activity: row.title, organizer: row.organizer,
                  recipient: row.recipient, paidBookings: fmt(row.grossFils),
                  hobbyHubCommission: fmt(row.commissionFils), organizerReceives: fmt(row.payableFils),
                  status: row.status === 'paidOut' ? 'Recorded' : row.ready ? 'Ready to review' : 'Awaiting final session',
                  paymentMode: row.simulated ? (row.payoutProvider === 'JoPACC' ? 'CliQ Sandbox' : 'Payment preview') : 'External transfer',
                  transferReference: row.transferReference, transferDate: row.transferDate,
                }),
              },
            ),
            'Review the organizer’s receiving account and the booking proceeds before recording a payout.',
          ),
      },
    ],
  });
});
