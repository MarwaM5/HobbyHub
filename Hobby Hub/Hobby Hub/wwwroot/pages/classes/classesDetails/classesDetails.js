(function(){
 const loggedIn=isMember();document.body.classList.toggle("hasUserSession",loggedIn);
 if(!loggedIn){const shell=document.querySelector(".hhUserApp"),main=document.querySelector(".hhUserMain");if(shell)shell.classList.remove("hhUserApp");if(main)main.classList.remove("hhUserMain");const head=document.getElementById("hhUserHeaderSlot");if(head)head.remove();}
 mountSharedUi({userApp:loggedIn,active:loggedIn?"classesBrowse":"classes",title:"Classes & Events",subtitle:"Explore an experience that fits you"});
 const databaseData = document.getElementById("databaseActivity");
 const returnHere = location.pathname + location.search;
 // An admin or organizer account cannot enroll, so that page explains it and offers to change the account.
 const showActivityLogin = () => {
  if (isLoggedIn()) location.href = "/pages/login/access-denied?ReturnUrl=" + encodeURIComponent(returnHere);
  else showLoginModal(returnHere);
 };
 const id = new URLSearchParams(location.search).get("id");
 const activity = databaseData
  ? JSON.parse(databaseData.textContent)
  : activities.find(a => a.id === id && (a.status || "published") === "published" &&
      (hasActivityEnrollment(id) || isActivityListed(a)) && (loggedIn || isActivityFeatured(a)));
 const alreadyEnrolled = databaseData ? activity?.isEnrolled : hasActivityEnrollment(id);
 const host = document.getElementById("activityDetails");
 if(!activity){host.innerHTML=`<section class="adNotFound"><span>🌱</span><h2>We couldn't find this experience</h2><p>It may have been removed or is no longer available.</p><a class="hhBtn hhBtnPrimary" href="${buildUrl('classesBrowse',loggedIn?'?u=1':'')}">Browse classes & events</a></section>`;return;}
 const hobby = databaseData ? { name: activity.hobbyName } : hobbies.find(h => h.id === activity.hobbyId);
 const category = databaseData
  ? { name: activity.categoryName, tint: categories.find(c => c.id === activity.categoryId)?.tint || "pink" }
  : categories.find(c => c.id === (activity.categoryId || hobby?.categoryId));
 const free = Number(activity.priceJod || 0) === 0;
 const online = String(activity.delivery || "").toLowerCase().startsWith("online");
 const cover = ActivityMedia.resolveCatalogCover(activity);
 const schedule = databaseData ? databaseSchedule(activity.scheduledSessions) : activitySchedule(activity);
 const price=free?'Free':`JOD ${Number(activity.priceJod).toFixed(2)}`;
 host.innerHTML=`<a class="adBack" href="${buildUrl('classesBrowse',loggedIn?'?u=1':'')}">← Back to Classes &amp; Events</a>
 <section class="adHero"><div class="adHeroArt ${category?'tint-'+category.tint:''}"><img class="adHeroCover featCardCover" src="${escapeHtml(cover)}" alt=""><span class="adBigEmoji">${escapeHtml(activity.emoji||'✦')}</span><span class="adOrb"></span><span class="adArtCaption">${escapeHtml(activity.type)}</span></div>
 <div class="adMainInfo"><div class="adBadges"><span class="adType">${escapeHtml(activity.type)}</span><span class="adDelivery">${online?escapeHtml(activity.delivery):'⌂ In person'}</span>${free?'<span class="adFree">Free experience</span>':''}</div><p class="adEyebrow">YOUR NEXT EXPERIENCE</p><h2>${escapeHtml(activity.title)}</h2><p class="adOrganizer">Hosted by <strong>${escapeHtml(activity.organizer||'HobbyHub partner')}</strong></p>
 <p class="adTaxonomy">Category: ${escapeHtml(category?category.name:'Activities')} <span>•</span> Hobby: ${escapeHtml(hobby?hobby.name:'Various')} <span>•</span> Level: ${escapeHtml(activity.level||'All levels')}</p>
 <div class="adMetaGrid">${!online?`<div><span>Location</span><strong>${alreadyEnrolled && activityVenue(activity)
    ? '<a href="https://www.google.com/maps/search/?api=1&amp;query=' + escapeHtml(encodeURIComponent(activityVenue(activity))) +
      '" target="_blank" rel="noopener noreferrer">' + escapeHtml(activityVenue(activity)) + ' ↗</a>'
    : escapeHtml(activityVenue(activity)||(alreadyEnrolled?'Venue details are currently unavailable. Contact HobbyHub for directions.':'Venue details are currently unavailable. Contact HobbyHub for the location.'))}</strong></div>`:''}<div><span>Activity dates &amp; session times</span><strong>${escapeHtml(schedule.dates)}<br>${escapeHtml(schedule.hours)}<br>${escapeHtml(schedule.days)}</strong>${schedule.individual?.length ? '<details><summary>View session times</summary><ul>' + schedule.individual.map(value => '<li>' + escapeHtml(value) + '</li>').join('') + '</ul></details>' : ''}</div><div><span>Duration</span><strong>${escapeHtml([...new Set([schedule.duration || activity.duration,activity.sessions].filter(Boolean))].join(' · ')||'Details provided by host')}</strong></div><div><span>Spots available</span><strong class="adAvailable">${Number(activity.seats||0)} spots left</strong></div></div>
 <div class="adDescription"><h3>About this experience</h3><p>${escapeHtml(activity.description||'A welcoming experience to explore your interests and build new skills.')}</p><h3>What you will learn</h3><p>${escapeHtml(activity.whatYouLearn||'Explore the activity, practice at your own pace, and build confidence.')}</p></div>
 </div><aside class="adPriceCard"><p>Price</p><div class="adPrice ${free?'isFree':''}">${price}</div><small>${free?'No payment needed to enroll.':'Secure checkout for paid activities.'}</small><button class="hhBtn hhBtnPrimary adEnroll" id="btnEnroll">${alreadyEnrolled&&online?'Continue to Live Session':alreadyEnrolled?'Continue to my enrollments':free?'Enroll for free':'Enroll now'} <span>→</span></button><p class="adCardNote">${alreadyEnrolled?(online?'Your enrollment is confirmed. Open your online session when it is time to join.':'Your enrollment is confirmed. Check the venue and schedule for your session.'):(online?'Your online session will be available after enrollment.':'Review the venue and schedule above before booking.')}</p></aside></section>
 <div class="adInfoNote"><span>✦</span><p>${online?'Open your online session after enrolling.':'Bring your curiosity — all listed details are provided by the activity host.'}</p></div>`;
 ActivityMedia.bind(host);
 if (databaseData) {
  const button = document.getElementById("btnEnroll");
  if (!loggedIn) {
   button.addEventListener("click", showActivityLogin);
   return;
  }
  function showEnrollmentLink() {
   button.textContent = online ? "Continue to Live Session →" : "Continue to my enrollments →";
   const url = online
    ? buildUrl("liveSession", "?id=" + encodeURIComponent(activity.id))
    : buildUrl("profile", "?u=1#myEnrollments");
   button.onclick = () => location.href = url;
  }
  if (alreadyEnrolled) {
   showEnrollmentLink();
   return;
  }
  const note = host.querySelector(".adCardNote");
  if (activity.seats <= 0) {
   button.disabled = true;
   button.textContent = "Sold out";
   return;
  }
  if (!free) {
   button.onclick = () => location.href = buildUrl("checkout", "?id=" + encodeURIComponent(activity.id));
   return;
  }
  button.onclick = async () => {
   button.disabled = true;
   try {
    const token = document.querySelector("#accountLogoutForm input[name=__RequestVerificationToken]").value;
    const response = await fetch("/pages/classes/activities/" + encodeURIComponent(activity.id) + "/enrollment", {
     method: "POST", headers: { RequestVerificationToken: token }, redirect: "manual",
    });
    if (response.type === "opaqueredirect" || response.status === 401) {
     showActivityLogin();
     return;
    }
    if (response.status !== 204) {
     const failure = await response.json().catch(() => null);
     throw Error(failure?.message || "Could not confirm your enrollment. Try again.");
    }
    note.textContent = "Your enrollment is confirmed.";
    note.classList.add("adSuccessNote");
    showEnrollmentLink();
   } catch (error) {
    note.textContent = error.message;
   } finally {
    button.disabled = false;
   }
  };
  return;
 }
 const bookingOpen=isActivityListed(activity);if(!bookingOpen&&!alreadyEnrolled){document.getElementById('btnEnroll').disabled=true;document.getElementById('btnEnroll').textContent='Bookings closed';}
 let isEnrolled=alreadyEnrolled;
 document.getElementById('btnEnroll').addEventListener('click',()=>{
  if(!loggedIn){showActivityLogin();return;}
  const btn=document.getElementById('btnEnroll');
  if(isEnrolled){
   if(online){location.href=buildUrl('liveSession','?id='+encodeURIComponent(activity.id)+'&u=1');}else{location.href=buildUrl('profile','?u=1#myEnrollments');}
   return;
  }
  if(free){
   try { enrollInActivity(activity.id); } catch(error) { document.querySelector('.adCardNote').textContent=error.message; return; }
   isEnrolled=true;
   const note=document.querySelector('.adCardNote');
   note.textContent=online?'You’re enrolled! Your online session is ready to open.':'You’re enrolled! Your enrollment is confirmed.';
   note.classList.add('adSuccessNote');
   history.replaceState({},'',buildUrl('activityDetails','?id='+encodeURIComponent(activity.id)+'&u=1&enrolled=1'));
   if(online){btn.disabled=false;btn.innerHTML='Continue to Live Session <span>→</span>';}
   else {btn.innerHTML='Continue to my enrollments <span>→</span>';btn.disabled=false;}
   return;
  }
  location.href=buildUrl('checkout','?id='+encodeURIComponent(activity.id)+'&u=1');
 });
})();
