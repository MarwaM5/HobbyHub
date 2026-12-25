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
    hideHeading: true,
  });
  const params = new URLSearchParams(location.search),
    id = params.get('id'),
    data = JSON.parse(document.getElementById('onlineSessionData').textContent),
    activity = data.session,
    host = document.getElementById('liveSessionPage');
  if (!loggedIn) {
    host.innerHTML = `<section class="myPanel myEmpty"><img src="/animation/assets/home/fly-compass.webp" alt=""><h1>Log in to access your session</h1><p>Your online session details are available to enrolled members.</p><button class="hhBtn hhBtnPrimary" id="lsLogin">Log in or sign up</button></section>`;
    document.getElementById('lsLogin').addEventListener('click', () => showLoginModal(location.pathname + location.search));
    return;
  }
  if (!activity && !data.enrollmentRequired) {
    host.innerHTML = `<section class="myPanel myEmpty"><img src="/animation/assets/home/fly-compass.webp" alt=""><h1>Online session not found</h1><p>This activity does not have an online session available.</p><a class="hhBtn hhBtnPrimary" href="${buildUrl('classesBrowse', '?u=1')}">Browse classes &amp; events</a></section>`;
    return;
  }
  if (data.enrollmentRequired) {
    host.innerHTML = `<section class="myPanel myEmpty"><img src="/animation/assets/home/fly-compass.webp" alt=""><h1>Enrollment required</h1><p>Enroll in this activity to access its online session.</p><a class="hhBtn hhBtnPrimary" href="${buildUrl('activityDetails', '?id=' + encodeURIComponent(id) + '&u=1')}">View activity</a></section>`;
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
  host.innerHTML = `<a class="myBack" href="${buildUrl('activityDetails', '?id=' + encodeURIComponent(activity.id) + '&u=1')}">← Back to activity</a>
 <section class="lsHero"><div class="lsHeroCopy"><p class="lsBadges"><span class="myTag lsBadgeOnline">Online · Zoom</span><span class="myTag">${escapeHtml(activity.type || 'Class')}</span></p><h1>${escapeHtml(activity.title)}</h1><p class="lsMeta myMuted">${escapeHtml(schedule.dates)}<br>${escapeHtml(schedule.hours)} · ${escapeHtml(schedule.days)}<br><span>Hosted by</span> <strong>${escapeHtml(activity.organizer || 'Your activity host')}</strong></p><p class="lsMeta myMuted">Your organizer hosts this activity on Zoom. Open the meeting link at your scheduled session time.</p></div><aside class="myPanel isPadded lsStatusCard"><h2>Your online session</h2>${zoomReady ? `<a class="hhBtn hhBtnPrimary lsJoin" id="lsJoin" href="${escapeHtml(activity.zoomUrl)}" target="_blank" rel="noopener noreferrer">Join Zoom meeting ↗</a><p class="lsStatusText">Opens Zoom in a new tab. The organizer controls meeting access.</p>` : `<button type="button" class="hhBtn hhBtnPrimary lsJoin" id="lsJoin" aria-describedby="lsJoinStatus" disabled>Join Zoom meeting ↗</button><p class="lsStatusText" id="lsJoinStatus" role="status">${escapeHtml(unavailableText)}</p>${['missing', 'unscheduled'].includes(activity.joinState) ? `<a class="hhBtn hhBtnOutline" href="${buildUrl('contact', '?u=1')}">Contact us</a>` : ''}`}</aside></section>
 <div class="lsGrid"><section class="myPanel isPadded"><h2>Meeting details</h2>${zoomReady ? `<div class="lsCopyRow"><div class="lsCopyText"><span>Meeting ID</span><strong>${escapeHtml(meetingId)}</strong></div>${activity.zoomMeetingId ? `<button class="lsCopy myChip" data-copy="${escapeHtml(activity.zoomMeetingId)}">Copy</button>` : ''}</div><div class="lsCopyRow"><div class="lsCopyText"><span>Passcode</span><strong>${escapeHtml(passcode)}</strong></div>${activity.zoomPasscode ? `<button class="lsCopy myChip" data-copy="${escapeHtml(activity.zoomPasscode)}">Copy</button>` : ''}</div><p class="lsMeta myMuted">Keep these details private. They are provided for enrolled participants.</p>` : '<p class="lsMeta myMuted">Meeting details are available during the scheduled session.</p>'}</section><section class="myPanel isPadded"><h2>Before you join</h2><ul class="lsTipList"><li class="lsTip"><span>Check your connection, microphone and camera.</span></li><li class="lsTip"><span>Have your materials ready and join from a quiet place.</span></li><li class="lsTip"><span>Follow the session schedule and your organizer’s joining instructions.</span></li></ul></section></div>`;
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
