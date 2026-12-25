(() => {
  const get = id => document.getElementById(id);
  const data = JSON.parse(get('communityData').textContent);
  const community = data?.community;
  document.body.classList.add('hasUserSession');
  mountSharedUi({ userApp: true, active: 'groups', hideHeading: true });
  if (!community) {
    document.querySelector('.communityFeedPage').innerHTML =
      '<section class="myPanel myEmpty"><img src="/animation/assets/home/fly-compass.webp" alt=""><h1>Community unavailable</h1><p>This community is not currently active.</p><a class="hhBtn hhBtnOutline" href="' +
      buildUrl('communitiesBrowse') + '">All communities</a></section>';
    return;
  }

  const e = escapeHtml;
  const slug = encodeURIComponent(community.hobbySlug);
  const endpoint = '/communities/' + slug;
  const joinButton = get('feedJoinButton'), form = get('communityPostForm'), list = get('communityPostList');
  const format = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeZone: 'Asia/Amman' });
  const date = value => format.format(new Date(value.endsWith('Z') ? value : value + 'Z'));

  document.title = community.name + ' — HobbyHub';
  get('feedHobbyIcon').src = ActivityMedia.resolveCatalogCover({ hobbyId: community.hobbySlug });
  ActivityMedia.bind(document);
  get('feedCategory').textContent = community.category;
  get('feedCommunityTitle').textContent = community.name;
  get('feedCommunityDescription').textContent = community.description ||
    'A place to share what you’re learning, ask questions, and celebrate the little wins in ' + community.hobby.toLowerCase() + '.';
  get('feedMemberCount').textContent = community.members === 1 ? '1 member' : community.members + ' members';
  get('feedAboutText').textContent = 'Share your questions, tips, and small wins with people who enjoy ' + community.hobby.toLowerCase() + ' just as much as you do.';
  get('backToCommunities').href = buildUrl('communitiesBrowse');
  get('relatedClassesLink').href = buildUrl('classesBrowse', '?hobby=' + slug);
  get('relatedJourneyLink').href = buildUrl('journeyApp');
  document.querySelector('.composerAvatar').textContent = signedInMemberName().charAt(0).toUpperCase();
  joinButton.classList.toggle('hhBtnPrimary', !community.joined);
  joinButton.classList.toggle('hhBtnOutline', community.joined);
  joinButton.innerHTML = community.joined ? '✓ Joined' : 'Join community';
  joinButton.setAttribute('aria-pressed', String(community.joined));

  joinButton.addEventListener('click', async () => {
    joinButton.disabled = true;
    try {
      await sendCommunityRequest(endpoint + '/membership', { joined: !community.joined });
      location.reload();
    } catch (error) {
      showCommunityNotice(error.message);
      joinButton.disabled = false;
    }
  });

  if (!community.joined) {
    get('communityPostText').readOnly = true;
    get('feedPostCount').hidden = true;
    form.querySelector('.composerFooter span').textContent =
      'Join this community to read posts and take part in the conversation.';
    form.noValidate = true;
    form.addEventListener('submit', event => {
      event.preventDefault();
      showCommunityNotice('Join this community before sharing a post.');
    });
    return;
  }

  function avatar(item) {
    const initial = e(item.author.charAt(0).toUpperCase() || 'M');
    const image = item.avatarAuthorId
      ? `<img alt="" src="${endpoint}/avatars/${item.avatarAuthorId}" loading="lazy">` : '';
    return `<span class="postAvatar"><span aria-hidden="true">${initial}</span>${image}</span>`;
  }

  function helpfulButton(item, postId, isReply = false) {
    const path = '/posts/' + postId + (isReply ? '/replies/' + item.id : '') + '/helpful';
    return `<button type="button" class="postLikeButton ${item.isHelpful ? 'isLiked' : ''}" data-helpful-path="${path}" data-helpful="${item.isHelpful}" aria-pressed="${item.isHelpful}">${item.isHelpful ? '♥' : '♡'} <span>Helpful</span> <b>${item.helpful}</b></button>`;
  }

  function renderPosts(posts) {
    const open = new Set([...list.querySelectorAll('details[open]')].map(thread => thread.dataset.thread));
    const drafts = new Map([...list.querySelectorAll('[data-reply-post]')].map(form =>
      [form.dataset.replyPost, form.elements.body.value]));
    list.innerHTML = posts.map((post, index) => `<article id="post-${post.id}" class="communityPost myPanel" style="--i:${index}">
      <div class="communityPostHead">${avatar(post)}<div class="postAuthor"><strong>${e(post.author)}</strong><small>${e(date(post.createdAt))}</small></div></div>
      <p>${e(post.body)}</p>
      <div class="communityPostFoot"><span class="postReplyCount">${post.replies.length} ${post.replies.length === 1 ? 'reply' : 'replies'}</span>${helpfulButton(post, post.id)}</div>
      <details data-thread="${post.id}" ${open.has(String(post.id)) ? 'open' : ''}><summary>Replies</summary>
        ${post.replies.map(reply => `<article class="communityPost"><div class="communityPostHead">${avatar(reply)}<div class="postAuthor"><strong>${e(reply.author)}</strong><small>${e(date(reply.createdAt))}</small></div></div><p>${e(reply.body)}</p><div class="communityPostFoot">${helpfulButton(reply, post.id, true)}</div></article>`).join('')}
        <form class="composerBody" data-reply-post="${post.id}"><label for="reply-${post.id}">Write a reply</label><textarea id="reply-${post.id}" name="body" rows="2" maxlength="500" required></textarea><div class="composerFooter"><button class="hhBtn hhBtnPrimary" type="submit">Reply</button></div></form>
      </details>
    </article>`).join('');
    for (const form of list.querySelectorAll('[data-reply-post]')) {
      form.elements.body.value = drafts.get(form.dataset.replyPost) || '';
    }
    get('feedPostCount').textContent = posts.length + (posts.length === 1 ? ' post' : ' posts');
    get('communityFeedEmpty').hidden = posts.length > 0;
  }

  async function refresh() {
    const response = await fetch(endpoint + '/feed');
    if (response.status === 403 || response.redirected) {
      location.reload();
      return;
    }
    if (!response.ok) throw Error('Please reload to see the latest conversation.');
    renderPosts((await response.json()).posts);
  }

  async function save(button, url, payload, onSuccess) {
    button.disabled = true;
    try {
      await sendCommunityRequest(url, payload);
      onSuccess?.();
      await refresh();
    } catch (error) {
      showCommunityNotice(error.message);
    } finally {
      button.disabled = false;
    }
  }

  form.addEventListener('submit', event => {
    event.preventDefault();
    const field = get('communityPostText');
    save(get('communityPostButton'), endpoint + '/posts', { body: field.value }, () => { field.value = ''; });
  });
  list.addEventListener('click', event => {
    const button = event.target.closest('[data-helpful-path]');
    if (!button) return;
    save(button, endpoint + button.dataset.helpfulPath, {
      helpful: button.dataset.helpful !== 'true',
    });
  });
  list.addEventListener('submit', event => {
    const reply = event.target.closest('[data-reply-post]');
    if (!reply) return;
    event.preventDefault();
    save(reply.querySelector('button[type="submit"]'), endpoint + '/posts/' + reply.dataset.replyPost + '/replies',
      { body: reply.elements.body.value }, () => { reply.elements.body.value = ''; });
  });
  list.addEventListener('error', event => {
    if (event.target.matches('.postAvatar img')) event.target.remove();
  }, true);
  renderPosts(data.posts);
  if (/^#post-[0-9]+$/.test(location.hash)) {
    const post = document.getElementById(location.hash.slice(1));
    if (post) {
      post.querySelector('details').open = true;
      post.scrollIntoView({ block: 'center' });
    }
  }

 function showCommunityNotice(message){
  let overlay=document.getElementById("communityNoticeOverlay");
  if(!overlay){
   overlay=document.createElement("div");
   overlay.id="communityNoticeOverlay";
   overlay.className="communityNoticeOverlay";
   overlay.innerHTML=`<section class="communityNoticeDialog" role="alertdialog" aria-modal="true" aria-labelledby="communityNoticeTitle" aria-describedby="communityNoticeText">
    <button type="button" class="communityNoticeClose" aria-label="Close notice">&times;</button>
    <h2 id="communityNoticeTitle">Join the conversation</h2>
    <p class="communityNoticeText" id="communityNoticeText"></p>
    <button type="button" class="hhBtn hhBtnPrimary communityNoticeOkay">Got it</button>
   </section>`;
   document.body.appendChild(overlay);
   const closeNotice=()=>{overlay.classList.remove("isVisible");document.removeEventListener("keydown",onNoticeKeydown);};
   const onNoticeKeydown=(event)=>{if(event.key==="Escape")closeNotice();};
   overlay.querySelector(".communityNoticeClose").addEventListener("click",closeNotice);
   overlay.querySelector(".communityNoticeOkay").addEventListener("click",closeNotice);
   overlay.addEventListener("click",event=>{if(event.target===overlay)closeNotice();});
   overlay._closeNotice=closeNotice;
   overlay._onNoticeKeydown=onNoticeKeydown;
  }
  overlay.querySelector("#communityNoticeText").textContent=message;
  overlay.classList.add("isVisible");
  document.addEventListener("keydown",overlay._onNoticeKeydown);
 }
})();