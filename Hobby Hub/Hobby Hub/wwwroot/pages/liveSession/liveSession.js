(function () {
  const loggedIn = isLoggedIn();
  document.body.classList.toggle('hasUserSession', loggedIn);
  if (!loggedIn) {
    const shell = document.querySelector('.hhUserApp'),
      main = document.querySelector('.hhUserMain');
    if (shell) shell.classList.remove('hhUserApp');
    if (main) main.classList.remove('hhUserMain');
    const head = document.getElementById('hhUserHeaderSlot');
    if (head) head.remove();
  }
  mountSharedUi({
    userApp: loggedIn,
    active: loggedIn ? 'classesBrowse' : 'classes',
    title: 'Live Session',
    subtitle: 'Your online hobby space',
  });
  const params = new URLSearchParams(location.search),
    id = params.get('id'),
    data = JSON.parse(document.getElementById('onlineSessionData').textContent),
    activity = data.session,
    host = document.getElementById('liveSessionPage');
  if (!loggedIn) {
    host.innerHTML = `<section class="lsNotFound"><h2>Log in to access your session</h2><p>Your online session details are available to enrolled members.</p><button class="hhBtn hhBtnPrimary" id="lsLogin">Log in or sign up</button></section>`;
    document.getElementById('lsLogin').addEventListener('click', () => showLoginModal(location.pathname + location.search));
    return;
  }
  if (!activity && !data.enrollmentRequired) {
    host.innerHTML = `<section class="lsNotFound"><h2>Online session not found</h2><p>This activity does not have an online session available.</p><a class="hhBtn hhBtnPrimary" href="${buildUrl('classesBrowse', '?u=1')}">Browse classes &amp; events</a></section>`;
    return;
  }
  if (data.enrollmentRequired) {
    host.innerHTML = `<section class="lsNotFound"><h2>Enrollment required</h2><p>Enroll in this activity to access its online session.</p><a class="hhBtn hhBtnPrimary" href="${buildUrl('activityDetails', '?id=' + encodeURIComponent(id) + '&u=1')}">View activity</a></section>`;
    return;
  }

  const zoomReady = activity.joinState === 'open';
  const schedule = databaseSchedule(activity.sessions);
  const nextStart = activity.nextSessionStartsAt;
  const nextTime = nextStart
    ? new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeStyle: 'short', timeZone: 'Asia/Amman' })
      .format(new Date(nextStart.endsWith('Z') ? nextStart : nextStart + 'Z'))
    : '';
  const unavailableText = {
    upcoming: 'Next session: ' + nextTime + ' (Amman time). The Zoom link opens when the session starts.',
    finished: 'All scheduled sessions have ended.',
    unscheduled: 'The session time has not been confirmed yet.',
    missing: 'The organizer’s Zoom details are not available yet. Contact the HobbyHub team.',
  }[activity.joinState] ?? 'Session availability could not be checked. Refresh the page to try again.';
  const meetingId = activity.zoomMeetingId || 'Not provided yet',
    passcode = activity.zoomPasscode || 'No separate passcode provided';
  host.innerHTML = `<a class="lsBack" href="${buildUrl('activityDetails', '?id=' + encodeURIComponent(activity.id) + '&u=1')}">← Back to activity</a>
 <section class="lsHero"><div class="lsHeroCopy"><div class="lsBadges"><span class="lsBadge lsBadgeOnline">● Online · Zoom</span><span class="lsBadge">${escapeHtml(activity.type || 'Class')}</span></div><p class="lsEyebrow">YOUR HOBBY, LIVE</p><h1>${escapeHtml(activity.title)}</h1><p class="lsMeta">${escapeHtml(schedule.dates)}<br>${escapeHtml(schedule.hours)} · ${escapeHtml(schedule.days)}<br>Hosted by ${escapeHtml(activity.organizer || 'Your activity host')}</p><p class="lsMeta">Your organizer hosts this activity on Zoom. Open the meeting link at your scheduled session time.</p></div><aside class="lsStatusCard"><p class="lsStatusLabel">YOUR ONLINE SESSION</p><h2>Meet. Learn. Create.</h2>${zoomReady ? `<a class="hhBtn hhBtnPrimary lsJoin" id="lsJoin" href="${escapeHtml(activity.zoomUrl)}" target="_blank" rel="noopener noreferrer">Join Zoom meeting ↗</a><p class="lsStatusText">Opens Zoom in a new tab. The organizer controls meeting access.</p>` : `<button type="button" class="hhBtn hhBtnPrimary lsJoin" id="lsJoin" aria-describedby="lsJoinStatus" disabled>Join Zoom meeting ↗</button><p class="lsStatusText" id="lsJoinStatus" role="status">${escapeHtml(unavailableText)}</p>${['missing', 'unscheduled'].includes(activity.joinState) ? `<a class="hhBtn hhBtnOutline" href="${buildUrl('contact', '?u=1')}">Contact us</a>` : ''}`}</aside></section>
 <div class="lsGrid"><section class="lsPanel"><h2>Meeting details</h2>${zoomReady ? `<div class="lsCopyRow"><div class="lsCopyText"><span>Meeting ID</span><strong>${escapeHtml(meetingId)}</strong></div>${activity.zoomMeetingId ? `<button class="lsCopy" data-copy="${escapeHtml(activity.zoomMeetingId)}">Copy</button>` : ''}</div><div class="lsCopyRow"><div class="lsCopyText"><span>Passcode</span><strong>${escapeHtml(passcode)}</strong></div>${activity.zoomPasscode ? `<button class="lsCopy" data-copy="${escapeHtml(activity.zoomPasscode)}">Copy</button>` : ''}</div><p class="lsMeta">Keep these details private. They are provided for enrolled participants.</p>` : '<p class="lsMeta">Meeting details are available during the scheduled session.</p>'}</section><section class="lsPanel"><h2>Before you join</h2><div class="lsTipList"><div class="lsTip"><span class="lsTipIcon">✓</span><span>Check your connection, microphone and camera.</span></div><div class="lsTip"><span class="lsTipIcon">♫</span><span>Have your materials ready and join from a quiet place.</span></div><div class="lsTip"><span class="lsTipIcon">✦</span><span>Follow the session schedule and your organizer’s joining instructions.</span></div></div></section></div>`;
  if (Number.isFinite(activity.refreshAfterMilliseconds) && activity.refreshAfterMilliseconds > 0) {
    const delay = Math.min(activity.refreshAfterMilliseconds, 2_147_483_647);
    const refreshAt = performance.now() + delay;
    window.setTimeout(() => location.reload(), delay);
    window.addEventListener('pageshow', event => {
      if (event.persisted) location.reload();
    });
    document.getElementById('lsJoin')?.addEventListener('click', event => {
      if (performance.now() < refreshAt) return;
      event.preventDefault();
      location.reload();
    });
  }

  host.querySelectorAll('[data-copy]').forEach((button) =>
    button.addEventListener('click', async () => {
      try {
        await navigator.clipboard.writeText(button.dataset.copy);
        button.textContent = 'Copied!';
      } catch {
        button.textContent = 'Select and copy the details';
      }
      setTimeout(() => (button.textContent = 'Copy'), 1600);
    }),
  );
})();
