/* The database owns the community directory and signed-in membership. */
(() => {
  const loggedIn = isLoggedIn();
  document.body.classList.toggle('hasUserSession', loggedIn);
  if (!loggedIn) {
    document.querySelector('.hhUserApp')?.classList.remove('hhUserApp');
    document.querySelector('.hhUserMain')?.classList.remove('hhUserMain');
    document.getElementById('hhUserHeaderSlot')?.remove();
  }
  mountSharedUi({ userApp: loggedIn, active: 'groups', title: 'Communities', subtitle: 'Find your hobby people.' });
  const items = JSON.parse(document.getElementById('communityData').textContent);
  const get = id => document.getElementById(id);
  const search = get('communitySearch'), filters = get('communityFilters'), grid = get('communityGrid');
  const feedback = get('communityBrowseFeedback');
  const categories = [...new Map(items.map(item => [item.categorySlug, item.category])).entries()];
  const e = escapeHtml;
  let selected = 'all', showOnlyJoined = false;
  const colors = tint => ({
    '#E6EEE2': ['#7da477', '#e6eee2'],
    '#FCE9D9': ['#e69a4b', '#fce9d9'],
  })[tint?.toUpperCase()] || ['#ed7052', '#fbe3da'];
  const feedLink = item => buildUrl('communityFeed', '?id=' + encodeURIComponent(item.hobbySlug));

  function card(item, index) {
    const [accent, tint] = colors(item.tint);
    const mark = item.members >= 1000 ? (item.members / 1000).toFixed(1) + 'k' : item.members;
    return `<article class="communityCard" style="--community-accent:${accent};--community-tint:${tint};animation-delay:${(index % 9) * 35}ms" data-hobby-id="${e(item.hobbySlug)}">
      <div class="communityCardTop"><span class="communityHobbyIcon" aria-hidden="true">${e(item.icon || '✦')}</span><span class="communityMemberMark"><span>♡</span> ${mark}</span></div>
      <h5><a class="communityCardTitleLink" href="${feedLink(item)}">${e(item.name)}</a></h5><p>Questions · Tips · Advice</p>
      <span class="communityCategoryTag">${e(item.category)}</span>
      <div class="communityCardBottom"><span class="communityMemberCount">${item.members} members</span><button class="communityCardAction ${item.joined ? 'isJoined' : ''}" type="button" data-join-hobby="${e(item.hobbySlug)}" aria-pressed="${item.joined}">${item.joined ? 'Joined' : 'Join'} <span aria-hidden="true">${item.joined ? '✓' : '+'}</span></button></div>
    </article>`;
  }

  function render() {
    const query = search.value.trim().toLowerCase();
    const results = items.filter(item =>
      (selected === 'all' || item.categorySlug === selected) &&
      (!showOnlyJoined || item.joined) &&
      [item.hobby, item.name, item.category, item.hobbySlug].some(value => value.toLowerCase().includes(query)));
    grid.innerHTML = results.map(card).join('');
    filters.innerHTML = [['all', 'All hobbies'], ...categories].map(([id, name]) =>
      `<button class="communityFilter ${selected === id ? 'isActive' : ''}" type="button" data-category="${e(id)}" aria-pressed="${selected === id}">${e(name)}</button>`).join('');
    get('communityCount').textContent = results.length;
    get('communityResultsCount').textContent = results.length + (results.length === 1 ? ' community' : ' communities');
    get('communityResultsTitle').textContent = showOnlyJoined ? 'Your joined hobby spaces' :
      selected === 'all' ? 'A little something for everyone' :
        (categories.find(([slug]) => slug === selected)?.[1] || 'Hobby') + ' communities';
    get('communityEmpty').hidden = results.length > 0;
    get('showJoined').classList.toggle('isActive', showOnlyJoined);
    get('showJoined').setAttribute('aria-pressed', String(showOnlyJoined));

    const joined = items.filter(item => item.joined);
    get('joinedCount').textContent = joined.length;
    get('myCommunityList').innerHTML = joined.length > 0
      ? joined.slice(0, 4).map(item => `<a class="myCommunityItem" href="${feedLink(item)}" style="--community-tint:${colors(item.tint)[1]}"><span>${e(item.icon || '✦')}</span><span><strong>${e(item.hobby)}</strong><small>${e(item.category)}</small></span></a>`).join('') +
        (joined.length > 4 ? `<small class="myCommunityMore">+ ${joined.length - 4} more communities</small>` : '')
      : '<div class="myCommunityNoJoins">Your next favourite corner is waiting.<br>Join a hobby community to see it here.</div>';
  }

  filters.addEventListener('click', event => {
    const filter = event.target.closest('[data-category]');
    if (!filter) return;
    selected = filter.dataset.category;
    render();
  });
  search.addEventListener('input', render);
  grid.addEventListener('click', async event => {
    const button = event.target.closest('[data-join-hobby]');
    const slug = event.target.closest('[data-hobby-id]')?.dataset.hobbyId;
    const item = items.find(entry => entry.hobbySlug === slug);
    if (!item) return;
    if (!button) {
      if (!event.target.closest('a')) location.href = feedLink(item);
      return;
    }
    if (!loggedIn) {
      showLoginModal(location.pathname + location.search);
      return;
    }
    button.disabled = true;
    try {
      Object.assign(item, await sendCommunityRequest('/communities/' + encodeURIComponent(slug) + '/membership', {
        joined: !item.joined,
      }));
      feedback.hidden = true;
      render();
    } catch (error) {
      feedback.textContent = error.message;
      feedback.hidden = false;
    } finally {
      button.disabled = false;
    }
  });
  const filterJoined = manage => {
    if (!loggedIn) {
      showLoginModal(location.pathname + location.search);
      return;
    }
    showOnlyJoined = manage || !showOnlyJoined;
    render();
    if (manage) document.querySelector('.communityExplore').scrollIntoView({ behavior: 'smooth', block: 'start' });
  };
  get('showJoined').addEventListener('click', () => filterJoined(false));
  get('manageCommunityJoins').addEventListener('click', () => filterJoined(true));
  get('clearCommunityFilters').addEventListener('click', () => {
    selected = 'all';
    search.value = '';
    showOnlyJoined = false;
    render();
  });
  const initial = new URLSearchParams(location.search).get('hobby');
  search.value = items.find(item => item.hobbySlug === initial)?.hobby || '';
  render();
})();
