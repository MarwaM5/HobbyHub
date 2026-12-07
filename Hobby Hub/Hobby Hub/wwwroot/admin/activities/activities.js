document.addEventListener('DOMContentLoaded', async () => {
  const u = AdminUI,
    money = HobbyHubService.money,
    activityFilter = new URLSearchParams(location.search).get('activity');
  const amman = new Intl.DateTimeFormat('en-GB', {
    timeZone: 'Asia/Amman', dateStyle: 'medium', timeStyle: 'short',
  });
  const time = value => value ? amman.format(new Date(value.endsWith('Z') ? value : value + 'Z')) : '—';
  async function loadRecords() {
    const response = await fetch('/admin/activities/records' + (new URLSearchParams(location.search).has('listed') ? '?listed=true' : ''));
    if (!response.ok) throw Error('Could not load activities and organizers.');
    return response.json();
  }
  let records;
  try {
    records = await loadRecords();
  } catch (error) {
    document.querySelector('#adminWorkspace').textContent = error.message;
    return;
  }

  u.start({
    page: 'activities',
    bind(host, state, refresh) {
      AdminRequestFlow.bind(host, state, async () => {
        try {
          records = await loadRecords();
          refresh();
        } catch (error) {
          u.toast(error.message);
        }
      });
      const linked = records.activities.find(activity => String(activity.id) === activityFilter);
      const search = host.querySelector('.adminSearch');
      if (linked && search && host.querySelector('[data-saved-request="' + linked.requestId + '"]')) {
        search.value = linked.title;
        search.dispatchEvent(new Event('input', { bubbles: true }));
      }
    },
    tabs: [
      {
        id: 'activities',
        label: 'Activities',
        render: () => u.panel('Classes, events & training', u.table(
          records.activities,
          [
            { key: 'title', label: 'Title', wrap: true },
            { key: 'type', label: 'Type' },
            { key: 'organizer', label: 'Organizer' },
            { label: 'Date (Amman)', render: row => u.esc(time(row.firstSession)) },
            { label: 'Price', render: row => row.ticketPriceFils ? u.esc(money(row.ticketPriceFils)) : 'Free' },
            { label: 'Status', render: row => u.badge(row.status.toLowerCase()) },
            { label: 'Request', render: row => row.requestId
              ? '<button type="button" class="adminBtn link" data-saved-request="' + u.esc(row.requestId) + '">Open request</button>'
              : '—' },
          ],
          {
            status: true, label: 'activities',
            details: row => ({
              title: row.title, type: row.type, organizer: row.organizer, hobby: row.hobby, category: row.category,
              firstSessionAmman: time(row.firstSession), listingStartsAmman: time(row.publishAt),
              bookingsCloseAmman: time(row.bookingClosesAt), price: row.ticketPriceFils ? money(row.ticketPriceFils) : 'Free',
              commissionRate: row.commissionPercent + '%', status: row.status,
            }),
          },
        )),
      },
      {
        id: 'organizers',
        label: 'Organizers',
        render: () => u.panel('External organizers', u.table(
          records.organizers,
          [
            { key: 'name', label: 'Business name' },
            { key: 'email', label: 'Email' },
            { key: 'phone', label: 'Phone' },
          ],
          {
            label: 'organizers',
            details: row => ({
              businessName: row.name, contactName: row.contactName, email: row.email, phone: row.phone,
              status: row.isActive ? 'Active' : 'Inactive',
              activities: records.activities.filter(activity => activity.organizerId === row.id).map(activity => activity.title),
            }),
          },
        )),
      },
    ],
  });
});
