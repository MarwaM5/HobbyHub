(function(){
 const loggedIn=isMember();document.body.classList.toggle("hasUserSession",loggedIn);
 if(!loggedIn){const shell=document.querySelector(".hhUserApp"),main=document.querySelector(".hhUserMain");if(shell)shell.classList.remove("hhUserApp");if(main)main.classList.remove("hhUserMain");const head=document.getElementById("hhUserHeaderSlot");if(head)head.remove();}
 mountSharedUi({userApp:loggedIn,active:loggedIn?"classesBrowse":"classes",hideHeading:true});
 const databaseData = document.getElementById("databaseActivity");
 const returnHere = location.pathname + location.search;
 // An admin or organizer account cannot enroll, so that page explains it and offers to change the account.
 const showActivityLogin = () => {
  if (isLoggedIn()) location.href = "/Account/AccessDenied?ReturnUrl=" + encodeURIComponent(returnHere);
  else showLoginModal(returnHere);
 };
 // The address is /Classes/Details/11, so the ID is its last part.
 const id = decodeURIComponent(location.pathname.split("/").pop());
 const activity = databaseData
  ? JSON.parse(databaseData.textContent)
  : activities.find(a => a.id === id && (a.status || "published") === "published" &&
      (hasActivityEnrollment(id) || isActivityListed(a)) && (loggedIn || isActivityFeatured(a)));
 const alreadyEnrolled = databaseData ? activity?.isEnrolled : hasActivityEnrollment(id);
 const host = document.getElementById("activityDetails");
 if(!activity){host.innerHTML=`<section class="myPanel myEmpty"><img src="/animation/assets/home/fly-compass.webp" alt=""><h1>We couldn't find this experience</h1><p>It may have been removed or is no longer available.</p><a class="hhBtn hhBtnPrimary" href="${buildUrl('classesBrowse')}">Browse classes & events</a></section>`;return;}
 const hobby = databaseData ? { name: activity.hobbyName } : hobbies.find(h => h.id === activity.hobbyId);
 const category = databaseData
  ? { name: activity.categoryName, tint: categories.find(c => c.id === activity.categoryId)?.tint || "pink" }
  : categories.find(c => c.id === (activity.categoryId || hobby?.categoryId));
 const free = Number(activity.priceJod || 0) === 0;
 const online = String(activity.delivery || "").toLowerCase().startsWith("online");
 // The server sends the pin only to people who booked.
 const hasPin = !online && activity.latitude != null;
 const cover = ActivityMedia.resolveCatalogCover(activity);
 const schedule = databaseData ? databaseSchedule(activity.scheduledSessions) : activitySchedule(activity);
 const price=free?'Free':`JOD ${Number(activity.priceJod).toFixed(2)}`;
 const icon=path=>`<svg viewBox="0 0 24 24" aria-hidden="true">${path}</svg>`;
 const seats=Math.max(0,Number(activity.seats||0));
 host.innerHTML=`<a class="myBack" href="${buildUrl('classesBrowse')}"><i aria-hidden="true">←</i><span>Back to Classes &amp; Events</span></a>
 <article class="activity">
  <div class="activityPicture"><img class="featCardCover" src="${escapeHtml(cover)}" alt=""></div>
  <header class="activityWords">
   <p class="activityTags"><span class="myTag">${escapeHtml(activity.type)}</span><span class="myTag">${online?escapeHtml(activity.delivery):'In person'}</span></p>
   <h1>${escapeHtml(activity.title)}</h1>
   <p class="activityHost">Hosted by <strong>${escapeHtml(activity.organizer||'HobbyHub partner')}</strong></p>
   <p class="myMuted activityFacts"><span>Category: ${escapeHtml(category?category.name:'Activities')}</span><span>Hobby: ${escapeHtml(hobby?hobby.name:'Various')}</span><span>Level: ${escapeHtml(activity.level==='AllLevels'?'All levels':activity.level||'All levels')}</span></p>
  </header>
  <aside class="myPanel isPadded activityPrice"><p class="myMuted">Price</p><p class="activityCost">${price}</p>${alreadyEnrolled?'':`<p class="myMuted">${free?'No payment needed to book.':'Secure checkout for paid activities.'}</p>`}<button class="hhBtn hhBtnPrimary adEnroll" id="btnEnroll">${alreadyEnrolled&&online?'Continue to Live Session':alreadyEnrolled?'Go to my bookings':free?'Book for free':'Book your seat'} <span>→</span></button><p class="adCardNote" role="status">${alreadyEnrolled?(online?'Your booking is confirmed. Open your online session when it is time to join.':'Your booking is confirmed. Check the venue and schedule for your session.'):(online?'Your online session opens after you book.':'Review the venue and schedule before booking.')}</p></aside>
  <section class="myPanel activityPlan" aria-label="Details">
   ${!online?`<div>${icon('<path d="M12 21s-7-6.200-7-11a7 7 0 0 1 14 0c0 4.800-7 11-7 11Z"/><circle cx="12" cy="10" r="2.500"/>')}<span>Location</span><strong>${activityVenue(activity)
    ? '<a href="' + escapeHtml(VenueMap.link(activity.latitude, activity.longitude, activityVenue(activity))) +
      '" target="_blank" rel="noopener noreferrer">' + escapeHtml(activityVenue(activity)) + ' ↗</a>'
    : escapeHtml(activityVenue(activity)||(alreadyEnrolled?'Venue details are currently unavailable. Contact HobbyHub for directions.':'Venue details are currently unavailable. Contact HobbyHub for the location.'))}</strong></div>`:''}
   <div>${icon('<rect x="4" y="5.500" width="16" height="14.500" rx="3"/><path d="M4 10.500h16M8.500 3.500v4M15.500 3.500v4"/>')}<span>Dates &amp; session times</span><strong>${escapeHtml(schedule.dates)}<br>${escapeHtml(schedule.hours)}<br>${escapeHtml(schedule.days)}</strong>${schedule.individual?.length ? '<details><summary>View session times</summary><ul>' + schedule.individual.map(value => '<li>' + escapeHtml(value) + '</li>').join('') + '</ul></details>' : ''}</div>
   <div>${icon('<circle cx="12" cy="12" r="8.500"/><path d="M12 7.500V12l3 2"/>')}<span>Duration</span><strong>${escapeHtml([...new Set([schedule.duration || activity.duration,activity.sessions].filter(Boolean))].join(' · ')||'Details provided by host')}</strong></div>
   <div>${icon('<path d="M6 12V6a2 2 0 0 1 2-2h8a2 2 0 0 1 2 2v6M4 12h16v5H4ZM6 17v3M18 17v3"/>')}<span>Spots available</span><strong>${seats===1?'1 spot left':seats+' spots left'}</strong></div>
   ${hasPin ? `<div class="activityWay"><div class="venueMap" id="venueMap" dir="ltr" role="application" aria-label="Map"></div><a class="hhBtn hhBtnPrimary" href="${VenueMap.link(activity.latitude, activity.longitude)}" target="_blank" rel="noopener noreferrer">Get directions ↗</a></div>` : ''}
  </section>
  <section class="activityAbout"><h2>About this experience</h2><p>${escapeHtml(activity.description||'A welcoming experience to explore your interests and build new skills.')}</p><h2>What you will learn</h2><p>${escapeHtml(activity.whatYouLearn||'Explore the activity, practice at your own pace, and build confidence.')}</p></section>
 </article>`;
 ActivityMedia.bind(host);
 // The map file is large, so the page does not wait for it. The map is drawn when the file has arrived.
 const showMap = () => VenueMap.show(document.getElementById("venueMap"), activity.latitude, activity.longitude);
 if (hasPin) document.readyState === "loading" ? document.addEventListener("DOMContentLoaded", showMap) : showMap();
 if (databaseData) {
  const button = document.getElementById("btnEnroll");
  if (!loggedIn) {
   button.addEventListener("click", showActivityLogin);
   return;
  }
  // After booking, the page says what the member can do until the first session.
  function showNextSteps() {
   const step = (title, text, button, url) => `<li><h3>${title}</h3><p>${text}</p><a class="hhBtn hhBtnOutline" href="${escapeHtml(url)}">${button}</a></li>`;
   const slug = encodeURIComponent(activity.hobbyId);
   host.querySelector(".activity").insertAdjacentHTML("beforeend", `<section class="myPanel isPadded activityNext"><h2>What to do next</h2><ol class="nextSteps">
    ${step("Find your booking", "Your date, place and receipt are in your profile.", "My bookings", buildUrl("profile", "#myEnrollments"))}
    ${step("Get to know your hobby", "Its first step, its community and more classes in one page.", "Open the hobby page", "/Member/Hobby/" + slug)}
    ${step("Follow your progress", "Set a small goal and tick off its steps.", "Set a goal", "/Journey/NewGoal?hobby=" + slug)}
   </ol></section>`);
  }
  function showEnrollmentLink() {
   showNextSteps();
   button.textContent = online ? "Continue to Live Session →" : "Go to my bookings →";
   const url = online
    ? liveSessionUrl(activity.id)
    : buildUrl("profile", "#myEnrollments");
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
   button.onclick = () => location.href = buildUrl("checkout", "/" + encodeURIComponent(activity.id));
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
     throw Error(failure?.message || "Your booking could not be confirmed. Try again.");
    }
    note.textContent = "Your booking is confirmed.";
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
   if(online){location.href=liveSessionUrl(activity.id);}else{location.href=buildUrl('profile','#myEnrollments');}
   return;
  }
  if(free){
   try { enrollInActivity(activity.id); } catch(error) { document.querySelector('.adCardNote').textContent=error.message; return; }
   isEnrolled=true;
   const note=document.querySelector('.adCardNote');
   note.textContent=online?'You’re booked! Your online session is ready to open.':'You’re booked! Your booking is confirmed.';
   note.classList.add('adSuccessNote');
   history.replaceState({},'',activityUrl(activity.id));
   if(online){btn.disabled=false;btn.innerHTML='Continue to Live Session <span>→</span>';}
   else {btn.innerHTML='Go to my bookings <span>→</span>';btn.disabled=false;}
   return;
  }
  location.href=buildUrl('checkout','/'+encodeURIComponent(activity.id));
 });
})();
