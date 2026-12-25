# Frontend control inventory

Extracted from the migrated views and local frontend scripts. Templates and event hooks are included as code evidence. Runtime reachability, anonymous controls and behavior still require reconciliation.

## Product route mapping

### /admin/activities/activities.html

View: Areas/Admin/Views/Pages/Activities.cshtml

~~~text
~~~

### /admin/catalog/catalog.html

View: Areas/Admin/Views/Pages/Catalog.cshtml

~~~text
~~~

### /admin/communities/communities.html

View: Areas/Admin/Views/Pages/Communities.cshtml

~~~text
~~~

### /admin/dashboard/dashboard.html

View: Areas/Admin/Views/Pages/Dashboard.cshtml

~~~text
~~~

### /admin/payments/payments.html

View: Areas/Admin/Views/Pages/Payments.cshtml

~~~text
~~~

### /admin/settings/settings.html

View: Areas/Admin/Views/Pages/Settings.cshtml

~~~text
~~~

### /admin/users/users.html

View: Areas/Admin/Views/Pages/Users.cshtml

~~~text
~~~

### /pages/about/about.html

View: Views/Public/About.cshtml

~~~text
~~~

### /pages/ai/aiGenerator/aiGenerator.html

View: Views/Journey/IdeaGenerator.cshtml

~~~text
form id=aiGeneratorForm
select id=aiHobby name=hobby
input type=radio name=level
input type=radio name=level
input type=radio name=level
input id=aiTools name=tools type=text
button id=btnGenerateIdeas type=submit
button type=button id=btnSaveIdea
button type=button id=btnRegenerateIdea
~~~

### /pages/ai/introAI/aiIntro.html

View: Views/Public/Ideas.cshtml

~~~text
a data-route=signup id=btnAiSignup
a href=#aiPreview id=btnAiPreview
a data-route=signup id=btnAiCtaSignup
a data-route=login id=btnAiCtaLogin
~~~

### /pages/category/category.html

View: Views/Public/Category.cshtml

~~~text
a data-route=home href=#
a href=#hobbyCollection
a data-route=discover href=#
~~~

### /pages/classes/checkout/checkout.html

View: Views/Classes/Checkout.cshtml

~~~text
a id=checkoutBack href=#
form id=checkoutForm
input id=cardholderName name=cardholderName
input id=cardNumber name=cardNumber
select id=country name=country
input id=city name=city
input id=expiry name=expiry
input id=cvv name=cvv
button type=submit id=btnPayEnroll
button type=button id=coMyEnrollments
button type=button id=coBackToActivity
~~~

### /pages/classes/classesBrowse/classesBrowse.html

View: Views/Classes/Browse.cshtml

~~~text
input id=activitySearch type=search aria-label=Search classes or events
button id=clearFilters
~~~

### /pages/classes/classesDetails/classesDetails.html

View: Views/Classes/Details.cshtml

~~~text
~~~

### /pages/classes/classesIntro/classesIntro.html

View: Views/Public/Classes.cshtml

~~~text
a data-route=signup id=btnClassesSignup
a href=#classExperiences id=btnExploreExperiences
a data-route=signup id=btnClassesCtaSignup
~~~

### /pages/communities/communitiesBrowse/communitiesBrowse.html

View: Views/Communities/Browse.cshtml

~~~text
input id=communitySearch type=search aria-label=Search communities by hobby or category
button id=showJoined type=button
button id=clearCommunityFilters type=button
button type=button id=manageCommunityJoins
~~~

### /pages/communities/introCommunities/introCommunities.html

View: Views/Public/Communities.cshtml

~~~text
a id=btnCommunitySignup data-route=signup
a href=#communityPreview
a id=btnCommunityCtaSignup data-route=signup
a id=btnCommunityCtaLogin data-route=login
~~~

### /pages/community/communityFeed/communityFeed.html

View: Views/Communities/Feed.cshtml

~~~text
a id=backToCommunities href=#
button id=feedJoinButton type=button
form id=communityPostForm
textarea id=communityPostText
button id=communityPostButton type=submit
a id=relatedClassesLink href=#
a id=relatedJourneyLink href=#
~~~

### /pages/contact/contact.html

View: Views/Public/Contact.cshtml

~~~text
a href=https://wa.me/962785477413 aria-label=Chat with HobbyHub on WhatsApp, opens a new tab
a href=mailto:albadarnehmarwa@gmail.com
a data-route=partner href=../partner/partner.html
form id=contactForm
input id=contactName name=name type=text
input id=contactEmail name=email type=email
textarea id=contactMessage name=message
button type=submit
a data-route=privacy href=../../pages/privacy/privacy.html
~~~

### /pages/dashboard/dashboard.html

View: Views/Member/Dashboard.cshtml

~~~text
a id=btnDashboardClass (next class, or browse classes)
a id=btnDashboardQuiz href=../hobbyDiscovery/discoveryFlow/discoveryFlow.html?u=1
a class=myIsland (one per saved hobby, opens its community or the profile)
a id=dashboardLearningAction (next class, or browse classes)
a id=dashboardJourneyAction (My Journey)
a id=dashboardDiscoverAction (hobby quiz)
~~~

### /pages/hobbyDiscovery/discoveryFlow/discoveryFlow.html

View: Views/Discovery/Flow.cshtml

~~~text
a id=dfStartQuiz href=quiz/quiz.html
a href=quiz/quiz.html
~~~

### /pages/hobbyDiscovery/discoveryFlow/quiz/quiz.html

View: Views/Discovery/Quiz.cshtml

~~~text
~~~

### /pages/hobbyDiscovery/hobbyDiscovery.html

View: Views/Public/Discover.cshtml

~~~text
a id=btnStartQuiz data-route=quiz
a id=btnDiscoveryLogin data-route=login
a id=btnDiscoverySignup data-route=signup
~~~

### /pages/home/home.html

View: Views/Public/Home.cshtml

~~~text
a id=btnHeroQuiz data-route=login
a id=btnHeroHow href=#howItWorks
a id=btnScrollDown href=#explore aria-label=Scroll to categories
a id=btnBannerQuiz data-route=login
a id=btnPanelGroups data-route=groupsIntro
a id=btnPanelAi data-route=ai
a id=btnChapterSignup data-route=signup href=../signup/signup.html
~~~

### /pages/journey/introJourney/journeyIntro.html

View: Views/Public/Journey.cshtml

~~~text
a data-route=signup id=btnJourneySignup
a href=#journeyPreview id=btnJourneyPreview
a data-route=signup id=btnJourneyCtaSignup
a data-route=login id=btnJourneyCtaLogin
~~~

### /pages/journey/journeyGoal/journeyGoal.html

View: Views/Journey/Goal.cshtml

~~~text
a id=btnJourneyBack data-route=myJourney data-query=?u=1
button type=button id=editGoalPlan
form id=goalPlanForm
button type=submit
button type=button id=cancelGoalPlan
form id=goalNoteForm
textarea id=goalNoteInput
button type=submit
~~~

### /pages/journey/journeyNewGoal/journeyNewGoal.html

View: Views/Journey/NewGoal.cshtml

~~~text
a data-route=myJourney data-query=?u=1 id=btnCancelNewGoal
form id=newGoalForm
select id=goalHobby
input id=goalTitleInput type=text
button type=button id=btnSuggestGoal
button type=button id=btnAddMilestone
a data-route=myJourney data-query=?u=1
button type=submit id=btnCreateGoal
~~~

### /pages/journey/myJourney/myJourney.html

View: Views/Journey/Index.cshtml

~~~text
a id=btnCreateNewGoal data-route=journeyNewGoal data-query=?u=1
~~~

### /pages/liveSession/liveSession.html

View: Views/Classes/LiveSession.cshtml

~~~text
~~~

### /pages/login/login.html

View: Views/AccountDemo/Login.cshtml

~~~text
a id=btnBackHome data-route=home href=../../pages/home/home.html
form id=loginForm
input id=loginEmail name=email type=email
button type=button id=btnForgotPassword
input id=loginPassword name=password type=password
button type=button id=btnTogglePassword aria-label=Show password
button id=btnLogin type=submit
a id=linkCreateAccount data-route=signup href=../../pages/signup/signup.html
button type=button id=btnCloseForgot aria-label=Close dialog
form id=forgotForm
input id=forgotEmail type=email
button type=submit
~~~

### /pages/partner/partner.html

View: Views/Public/Partner.cshtml

~~~text
a href=https://wa.me/962785477413
form id=contactForm
input id=contactName name=name type=text
input id=contactEmail name=email type=email
input type=hidden id=contactTopic name=topic
input id=contactBusinessName name=businessName
input id=contactPhone name=phone type=tel
input id=request-title data-request-field=title type=text
select id=request-type data-request-field=type
select id=request-hobbyId data-request-field=hobbyId
select id=request-level data-request-field=level
textarea id=request-description data-request-field=description
input id=request-seats data-request-field=seats type=number
input id=request-priceJod data-request-field=priceJod type=number
input id=request-duration data-request-field=duration type=text
input id=request-sessions data-request-field=sessions type=text
input id=request-date data-request-field=date type=date
input id=request-endDate data-request-field=endDate type=date
input id=request-time data-request-field=time type=time
input id=request-endTime data-request-field=endTime type=time
input type=checkbox data-session-day=1
input type=checkbox data-session-day=2
input type=checkbox data-session-day=3
input type=checkbox data-session-day=4
input type=checkbox data-session-day=5
input type=checkbox data-session-day=6
input type=checkbox data-session-day=0
input id=request-meetingDays data-request-field=meetingDays type=hidden
select id=request-delivery data-request-field=delivery
select id=request-onlineProvider data-request-field=onlineProvider
input id=request-location data-request-field=location type=text
input id=request-zoomUrl data-request-field=zoomUrl type=url
input id=request-zoomMeetingId data-request-field=zoomMeetingId type=text
input id=request-zoomPasscode data-request-field=zoomPasscode
input id=request-publishAt data-request-field=publishAt type=datetime-local
input id=request-bookingClosesAt data-request-field=bookingClosesAt type=datetime-local
input type=checkbox id=requestFeatured
input id=requestCover type=file
select id=requestContactMethod
input id=payoutName
select id=payoutMethod
input id=payoutProvider
input id=payoutIdentifier
input type=checkbox id=requestTerms
textarea id=contactMessage name=message
button type=submit
a data-route=privacy href=../../pages/privacy/privacy.html
~~~

### /pages/privacy/privacy.html

View: Views/Public/Privacy.cshtml

~~~text
a href=#information
a href=#use
a href=#sharing
a href=#choices
a href=#children
a href=#changes
~~~

### /pages/profile/profile.html

View: Views/Member/Profile.cshtml

~~~text
button id=btnEditProfile type=button
form id=profileEditForm (full name, phone number, profile photo)
input id=editProfileName
input id=editProfilePhone type=tel
input id=editProfilePhoto type=file
button id=btnCancelEdit type=button
button type=submit
nav.pfNumbers: links to my enrollments, communities and My Journey
a (Explore classes), and for each enrollment: View, Join online (online activities), venue map
details id=enrollmentHistory (ended activities)
a (Open community) on each saved hobby that has one
~~~

### /pages/signup/signup.html

View: Views/AccountDemo/Signup.cshtml

~~~text
a id=btnSignupBackHome data-route=home href=../../pages/home/home.html
form id=signupForm
input id=signupName name=name type=text
input id=signupEmail name=email type=email data-form-type=other
input id=signupPassword name=password type=password
button type=button data-toggle-password=signupPassword aria-label=Show password
input id=signupConfirmPassword name=confirmPassword type=password
button type=button data-toggle-password=signupConfirmPassword aria-label=Show confirm password
input id=signupTerms name=terms type=checkbox
a data-route=terms href=../../pages/terms/terms.html
a data-route=privacy href=../../pages/privacy/privacy.html
button id=btnCreateAccount type=submit
a id=linkSignupLogin data-route=login href=../../pages/login/login.html
~~~

### /pages/terms/terms.html

View: Views/Public/Terms.cshtml

~~~text
a href=#acceptance
a href=#accounts
a href=#conduct
a href=#content
a href=#activities
a href=#availability
a href=#disclaimer
a href=#contact
~~~

## Browser-generated controls and event hooks

### admin/activities/activities.js

~~~text
Line 1: document.addEventListener('DOMContentLoaded', () => {
~~~

### admin/catalog/catalog.js

~~~text
Line 1: document.addEventListener('DOMContentLoaded', () => {
~~~

### admin/catalog/discovery-editor.js

~~~text
textarea id=discovery-${e(name)} name=${e(name)}
input id=discovery-${e(name)} name=${e(name)}
select id=discovery-${e(name)} name=${e(name)}
form id=discoveryEditorForm
button type=submit
button
button
button data-discovery-edit=${e(q.id)}
button data-discovery-move=${e(q.id)} data-direction=-1 aria-label=Move question up
button data-discovery-move=${e(q.id)} data-direction=1 aria-label=Move question down
button data-discovery-delete=${e(q.id)}
input type=checkbox name=linked
input type=checkbox name=patterns
summary
input type=checkbox name=support
input type=checkbox name=${key}
Line 17: form.addEventListener('submit', async (event) => {
Line 248: host.querySelector('[data-discovery-preview]')?.addEventListener('click', () => {
Line 258: host.querySelector('[data-discovery-add]')?.addEventListener('click', () => editQuestion(null, refresh));
Line 261: .forEach((b) => (b.onclick = () => editQuestion(b.dataset.discoveryEdit, refresh)));
Line 264: (b.onclick = () => {
Line 283: (b.onclick = () => {
~~~

### admin/communities/communities.js

~~~text
Line 1: document.addEventListener('DOMContentLoaded', () => {
~~~

### admin/dashboard/dashboard.js

~~~text
a href=${route('adminPayments', tab)}
a href=${route(key,tab)}
a href=${route(key,tab)}
a href=${route('adminDashboard','inbox')}
a href=${route('adminPayments','payments')}
Line 1: document.addEventListener('DOMContentLoaded', () => {
~~~

### admin/payments/payments.js

~~~text
Line 1: document.addEventListener('DOMContentLoaded', () => {
~~~

### admin/settings/settings.js

~~~text
form id=themeForm
input id=theme-${key} type=color name=${key}
button type=button data-reset-color=${key}
input type=color id=tint-${c.id} name=tint-${c.id}
input id=defaultCommission name=defaultCommission type=number
button type=submit
a href=${buildUrl('adminDashboard')}
form id=requestPricingForm
input id=freeDaily type=number
input id=homeDaily type=number
input id=platformAccountHolder
select id=platformAccountMethod
input id=platformAccountProvider
input id=platformAccountId
button type=submit
form id=contentForm
select id=contentBlock
textarea id=contentBody
input id=contentImage
button type=submit
a href=${buildUrl('adminActivities')}
button type=button data-edit-faq=
button type=button data-edit-faq=${f.id}
button type=button data-delete-faq=${f.id}
select id=ideaTemplate
button id=editIdeaTemplate
form id=faqForm
input id=faqQuestion
textarea id=faqAnswer
button
form id=ideaForm
input id=ideaTitle
textarea id=ideaDescription
textarea id=ideaSteps
button
form id=contactSettingsForm
input id=siteContactEmail type=email
input id=siteContactPhone
button
Line 1: document.addEventListener('DOMContentLoaded', () => {
Line 74: host.querySelector('#contactSettingsForm')?.addEventListener('submit', async (event) => {
Line 83: host.querySelector('#requestPricingForm')?.addEventListener('submit', (event) => {
Line 115: b.addEventListener('click', () => {
Line 119: host.querySelector('#themeForm')?.addEventListener('submit', async (event) => {
Line 159: select.addEventListener('change', load);
Line 160: body.addEventListener('input', () => {
Line 163: cf.addEventListener('submit', async (event) => {
Line 173: host.querySelector('#featuredForm')?.addEventListener('submit', async (event) => {
Line 183: button.addEventListener('click', () => {
Line 189: dialog.querySelector('#faqForm').addEventListener('submit', async (event) => {
Line 206: button.addEventListener('click', () =>
Line 213: host.querySelector('#editIdeaTemplate')?.addEventListener('click', () => {
Line 219: dialog.querySelector('#ideaForm').addEventListener('submit', async (event) => {
~~~

### admin/shared/js/admin-manager.js

~~~text
button type=button data-command=${command} data-kind=${kind} data-key=${e(id || '')}
select
textarea
input type=${field.type}
button type=button id=editorAddOption
input id=editorPreviewFile type=file
form id=adminEditorForm
button type=submit
button type=submit id=editorPublish
input data-option-label=${i}
input type=number data-option-value=${i}
button type=button data-remove-option=${i} aria-label=Remove option ${i + 1}
Line 391: form.addEventListener('input', period);
Line 392: form.addEventListener('change', period);
Line 415: input.addEventListener('input', () => {
Line 420: input.addEventListener('input', () => {
Line 425: button.addEventListener('click', () => {
Line 433: dialog.querySelector('#editorAddOption').addEventListener('click', () => {
Line 457: form.elements.delivery.addEventListener('change', delivery);
Line 458: form.elements.onlineProvider.addEventListener('change', delivery);
Line 475: form.elements.imageUrl.addEventListener('change', preview);
Line 477: dialog.querySelector('#editorPreviewFile').addEventListener('change', (event) => {
Line 486: dialog.addEventListener(
Line 494: form.addEventListener('submit', async (event) => {
Line 553: button.addEventListener('click', () => {
~~~

### admin/shared/js/admin-settlement.js

~~~text
form id=settlementForm
input id=settleName
select id=settleMethod
input id=settleProvider
input id=settleIdentifier
input type=checkbox id=settleRecipientChecked
button type=button id=settleNext
select id=settleMode
input id=settleReference
input id=settleDate type=date
input type=checkbox id=settleExternalCompleted
textarea id=settleNotes
input type=checkbox id=settleReviewChecked
button type=button id=settleBack
button type=submit id=settleSubmit
form id=invoiceReceiptForm
select id=receiptMethod
input id=receiptReference
input id=receiptDate type=date
textarea id=receiptNotes
input type=checkbox id=receiptConfirmed
button type=submit
Line 48: method.addEventListener('change', updateLabel);
Line 68: dialog.querySelector('#settleNext').addEventListener('click', () => {
Line 83: dialog.querySelector('#settleBack').addEventListener('click', () => {
Line 101: mode.addEventListener('change', modeChanged);
Line 103: form.addEventListener('submit', async (event) => {
Line 145: dialog.querySelector('#invoiceReceiptForm').addEventListener('submit', async (event) => {
~~~

### admin/shared/js/admin-shell.js

~~~text
button type=button aria-label=Close dialog
button type=button
button type=button
a href=${buildUrl(route)}
a href=${buildUrl('adminSettings')}
a href=${buildUrl('login')}
button id=adminMenuToggle aria-label=Toggle admin navigation
button id=adminIdentity aria-label=Admin account
a href=${buildUrl('contact')}
a href=${buildUrl('about')}
a href=${buildUrl('privacy')}
select id=${scope}-filter
input id=${scope}-search type=search
button type=button data-view=${key}
input id=adminDemoClock type=datetime-local
button type=button id=applyDemoClock
button type=button id=realDemoClock
button type=button id=resetDemoData
button id=adminTab-${index}
Line 52: .forEach((button) => button.addEventListener('click', () => node.close()));
Line 54: node.querySelector('[data-confirm]').addEventListener('click', () => {
Line 58: node.addEventListener(
Line 66: node.addEventListener('click', (event) => {
Line 140: menu.addEventListener('click', () => {
Line 144: document.addEventListener('keydown', (event) => {
Line 150: document.addEventListener('click', (event) => {
Line 160: .addEventListener('click', () =>
Line 212: search?.addEventListener('input', filterRows);
Line 213: filter?.addEventListener('change', filterRows);
Line 216: button.addEventListener('click', () => {
Line 233: controls.querySelector('#applyDemoClock').addEventListener('click', () => {
Line 241: controls.querySelector('#realDemoClock').addEventListener('click', () => {
Line 247: .addEventListener('click', () =>
Line 278: document.addEventListener('hh:demo-data-updated', () => {
Line 289: button.addEventListener('click', () => {
Line 294: tabs.addEventListener('keydown', (event) => {
Line 310: window.addEventListener('pagehide', () => {
~~~

### admin/shared/js/request-workflow.js

~~~text
button data-guided-request=${e(r.id)}
summary
summary
summary
button id=wfPrepare
button id=wfEdit
textarea id=wfOffer
button id=wfCopy
summary
input id=wfHolder
select id=wfMethod
input id=wfProvider
input id=wfIdentifier
button id=wfAccount
select id=wfReply
select id=wfChannel
input id=wfReference
input id=wfConfirmed type=checkbox
button id=wfSaveReply
input id=wfAmount type=number
input id=wfDate type=date
input id=wfPaymentRef
input id=wfFunds type=checkbox
button id=wfReceipt
button id=wfPublish
a href=${buildUrl('adminActivities', '?activity=' + encodeURIComponent(r.activityId))}
a href=${buildUrl('adminPayments', '?tab=payments&activity=' + encodeURIComponent(r.activityId))}
Line 22: .forEach((b) => b.addEventListener('click', () => open(b.dataset.guidedRequest, refresh)));
Line 71: box.addEventListener('close', () => refresh(), { once: true });
Line 85: get('wfPrepare')?.addEventListener('click', () =>
Line 91: get('wfEdit')?.addEventListener('click', () => {
Line 111: get('wfCopy')?.addEventListener('click', async () => {
Line 120: get('wfAccount')?.addEventListener('click', () =>
Line 137: get('wfSaveReply')?.addEventListener('click', () =>
Line 147: get('wfReceipt')?.addEventListener('click', () =>
Line 157: get('wfPublish')?.addEventListener('click', () =>
~~~

### admin/users/users.js

~~~text
Line 1: document.addEventListener('DOMContentLoaded', () => {
~~~

### animation/home/city-hero.js

~~~text
scroll, resize, visibilitychange, pointermove, pointerleave: move and draw the hero
.cityTourSkip click: scrolls to #quizBannerSection
#btnHeroHow click: scrolls to the first tour stop (its link #howItWorks still works without the tour)
hh:theme: changes day to night
~~~

### animation/home/home-animation.js

~~~text
a href=${link}: communityFeed for members, groupsIntro for guests
scroll, resize: sews the thread in How HobbyHub Works
hh:home-ready: starts the page movement once
~~~

### animation/home/stitch-scenes.js

~~~text
canvas inside .stepHoop: living embroidery for the four steps on Home (discover, learn, connect, grow)
pointermove, pointerleave: the embroidery answers the pointer. Reduced motion shows one still picture.
~~~

### shared/js/places.js

~~~text
.wheel (Discover): turns by itself; pointer drag turns it by hand
.idea (AI): writes a wish, then shows its picture
.deck (category pages): the front picture goes to the back every few seconds
All three stand still with reduced motion.
~~~

### animation/home/chapter-sky.js

~~~text
#nextChapter canvas: stars form one hobby after another. Pointer pushes the stars, click calls the next hobby.
~~~

### Views/AccountDemo/AccessDenied.cshtml

~~~text
Shown when an admin or organizer opens a member page (quiz, community, checkout).
Log out and switch account: POST /pages/login/logout with returnUrl, then login, then the same page.
~~~

### shared/js/stitch-picture.js

~~~text
<span data-stitch="heart">: filled with a small cross-stitch picture. Names are the keys of PICTURES.
~~~

### animation/shared/world.js

~~~text
Line 73: target.addEventListener(name, fn, opts);
Line 272: item.addEventListener('pointermove', move, { passive: true });
Line 273: item.addEventListener('pointerleave', reset);
Line 274: preference.addEventListener('change', reset);
Line 275: fine.addEventListener('change', reset);
~~~

### pages/about/about.js

~~~text
Line 1: document.addEventListener("DOMContentLoaded", () => {
~~~

### pages/ai/aiGenerator/aiGenerator.js

~~~text
Line 68: form.addEventListener("change",updateChoiceStyles);
Line 69: form.addEventListener("submit",event=>{event.preventDefault();generateIdea()});
Line 70: regenerateButton.addEventListener("click",()=>{if(!currentIdea)return;generateIdea()});
Line 71: saveButton.addEventListener("click",()=>{
~~~

### pages/category/category.js

~~~text
a.hobbyActionPrimary: classesBrowse?hobby=... for members, classes introduction for guests
a href=${buildUrl( id= + encodeURIComponent(hobby.id))} aria-label=Explore the ${escapeHtml(hobby.name)} community
document.addEventListener("DOMContentLoaded", initCategoryPage);
~~~

### pages/classes/checkout/checkout.js

~~~text
button id=coLoginBtn
a href='+buildUrl('classesBrowse','?u=1')+'
Line 7: if(!loggedIn){document.querySelector(".coLayout").innerHTML='<section class="coLoginRequired"><span>🌱</span><h2>Log in to continue</h2><p>You need an account to enroll in an activity.</p><b
Line 10: const detailsUrl=buildUrl("activityDetails","?id="+encodeURIComponent(a.id)+"&u=1");const enrolledDetailsUrl=buildUrl("activityDetails","?id="+encodeURIComponent(a.id)+"&u=1&enrolled=1");con
Line 12: cardNumber.addEventListener("input",e=>{const digits=e.target.value.replace(/\D/g,"").slice(0,19);e.target.value=digits.replace(/(.{4})/g,"$1 ").trim();});
Line 13: expiry.addEventListener("input",e=>{let v=e.target.value.replace(/\D/g,"").slice(0,4);if(v.length>2)v=v.slice(0,2)+" / "+v.slice(2);e.target.value=v;});
Line 14: cvv.addEventListener("input",e=>e.target.value=e.target.value.replace(/\D/g,"").slice(0,4));
Line 16: expiry.addEventListener("input",validateExpiry);expiry.addEventListener("change",validateExpiry);
Line 17: cardholder.addEventListener("input",()=>cardholder.setCustomValidity(/^[A-Za-zÀ-ÖØ-öø-ÿ][A-Za-zÀ-ÖØ-öø-ÿ .’'-]{1,79}$/.test(cardholder.value.trim())?"":"Enter the cardholder name using lette
Line 18: city.addEventListener("input",()=>city.setCustomValidity(/^[A-Za-zÀ-ÖØ-öø-ÿ][A-Za-zÀ-ÖØ-öø-ÿ .'-]{1,59}$/.test(city.value.trim())?"":"Enter a valid city name."));
Line 19: cardNumber.addEventListener("input",()=>{const digits=cardNumber.value.replace(/\D/g,"");cardNumber.setCustomValidity(digits.length>=13&&digits.length<=19?"":"Enter a card number containing 
Line 20: cvv.addEventListener("input",()=>cvv.setCustomValidity(/^\d{3,4}$/.test(cvv.value)?"":"Enter a 3 or 4 digit security code."));
Line 21: form.addEventListener("submit",e=>{e.preventDefault();form.classList.add("was-validated");validateExpiry();if(!form.checkValidity()){form.reportValidity();return;}try{enrollInActivity(a.id,t
~~~

### pages/classes/classesBrowse/classesBrowse.js

~~~text
a href=${buildUrl('activityDetails','?id='+encodeURIComponent(a.id)+(loggedIn?'&u=1':''))} data-activity-id=${escapeHtml(a.id)}
button type=button data-category=${c.id}
Line 26: filters.addEventListener("click",e=>{const b=e.target.closest("[data-category]");if(!b)return;selected=b.dataset.category;initialHobby=null;renderFilters();render();});
Line 27: search.addEventListener("input",render);document.getElementById("clearFilters").addEventListener("click",()=>{selected="all";search.value="";renderFilters();render();});
~~~

### pages/classes/classesDetails/classesDetails.js

~~~text
a href=${buildUrl('classesBrowse',loggedIn?'?u=1':'')}
a href=${buildUrl('classesBrowse',loggedIn?'?u=1':'')}
button id=btnEnroll
Line 22: document.getElementById('btnEnroll').addEventListener('click',()=>{
~~~

### pages/communities/communitiesBrowse/communitiesBrowse.js

~~~text
a href=${buildUrl('communityFeed','?id='+encodeURIComponent(h.id)+(loggedIn?'&u=1':'')+(loggedIn&&joined.has(h.id)?'&joined=1':''))}
button type=button data-join-hobby=${escapeHtml(h.id)}
button type=button data-category=${c.id}
a href=${buildUrl('communityFeed','?id='+encodeURIComponent(h.id)+(loggedIn?'&u=1':'')+(loggedIn&&joined.has(h.id)?'&joined=1':''))}
Line 17: filters.addEventListener("click",e=>{const b=e.target.closest("[data-category]");if(!b)return;selected=b.dataset.category;renderFilters();render()});search.addEventListener("input",render);
Line 18: grid.addEventListener("click",e=>{const button=e.target.closest("[data-join-hobby]");if(button){e.preventDefault();e.stopPropagation();if(!loggedIn){showLoginModal();return}const id=button.d
Line 19: document.getElementById("showJoined").addEventListener("click",()=>{if(!loggedIn){showLoginModal();return}showOnlyJoined=!showOnlyJoined;render()});document.getElementById("manageCommunityJo
~~~

### pages/community/communityFeed/communityFeed.js

~~~text
button type=button aria-label=Close notice
button type=button
button type=button data-like-post=${escapeHtml(p.id)}
Line 35: overlay.querySelector(".communityNoticeClose").addEventListener("click",closeNotice);
Line 36: overlay.querySelector(".communityNoticeOkay").addEventListener("click",closeNotice);
Line 37: overlay.addEventListener("click",event=>{if(event.target===overlay)closeNotice();});
Line 43: document.addEventListener("keydown",overlay._onNoticeKeydown);
Line 47: joinButton.addEventListener("click",()=>{if(!loggedIn){showLoginModal();return}if(joined.has(hobby.id)){joined.delete(hobby.id);const i=memberships.findIndex(m=>m.userId===currentUser.id&&m.
Line 48: form.addEventListener("submit",e=>{e.preventDefault();if(!loggedIn){showLoginModal();return}const text=postText.value.trim();if(!text)return;if(!joined.has(hobby.id)){showCommunityNotice("Jo
Line 49: list.addEventListener("click",e=>{const button=e.target.closest("[data-like-post]");if(!button)return;if(!loggedIn){showLoginModal();return}const post=posts.find(p=>p.id===button.dataset.lik
Line 50: if(!loggedIn){const note=document.createElement("p");note.className="feedGuestNote";note.textContent="You’re welcome to look around. Join this community or post when you’re ready to create a
~~~

### pages/contact/contact.js

~~~text
Line 2: document.addEventListener('DOMContentLoaded', () => {
Line 37: get(id).addEventListener('input', () => {
Line 45: form.addEventListener('submit', (event) => {
~~~

### pages/dashboard/dashboard.js

~~~text
No controls. Greeting by time of day and the living sky (living-sky.js). Links are in the view.
~~~

### pages/hobbyDiscovery/discoveryFlow/quiz/quiz.js

~~~text
a href=${escape(buildUrl('classesBrowse', '?u=1'))}
a href=${escape(buildUrl('profile', '?u=1'))}
button id=quizStart
input type=${q.type === 'multi' ? 'checkbox' : 'radio'} name=${escape(q.id)}
form id=discoveryForm
button type=button id=quizBack
button type=submit
summary
button type=button data-save-hobby=${escape(h.id)}
button id=quizReview
button id=quizRestart
a href=${escape(buildUrl('discoveryFlow', '?u=1'))}
Line 27: document.getElementById('quizStart').onclick = () => {
Line 43: input.addEventListener('change', () => {
Line 62: document.getElementById('quizBack').onclick = () => {
Line 67: document.getElementById('discoveryForm').onsubmit = (event) => {
Line 101: (button.onclick = () => {
Line 116: document.getElementById('quizReview').onclick = () => {
Line 121: document.getElementById('quizRestart').onclick = () => {
~~~

### pages/home/home.js

~~~text
a id=${category.id}Card data-category-id=${category.id} href=${buildUrl(
a id=${step.id}Card href=${buildUrl(step.route === 
a id=${activity.id}Card data-activity-id=${activity.id} data-activity-type=${escapeHtml(String(activity.type ||  href=${buildUrl( id= + activity.id)}
button type=button id=${faq.id}Button data-bs-toggle=collapse data-bs-target=#${faq.id}Answer
a href=${escapeHtml(c.destinationUrl)}
Line 77: link.addEventListener("click", (event) => {
Line 92: document.addEventListener('DOMContentLoaded',async()=>{
~~~

### pages/journey/journeyGoal/journeyGoal.js

~~~text
input id=milestone-${m.id} type=checkbox data-milestone-id=${m.id}
input id=planStep${i} data-plan-id=${escapeHtml(m.id)} type=text
Line 41: document.getElementById("goalMilestones").querySelectorAll("input").forEach(input=>input.addEventListener("change",()=>{const milestone=activeJourneyGoal.milestones.find(m=>m.id===input.data
Line 52: document.getElementById('editGoalPlan').addEventListener('click',()=>{
Line 55: document.getElementById('cancelGoalPlan').addEventListener('click',()=>planForm.hidden=true);
Line 56: planForm.addEventListener('submit',event=>{event.preventDefault();const fields=[...planForm.querySelectorAll('[data-plan-id]')];if(fields.some(input=>!input.value.trim())){const error=docume
Line 59: document.getElementById("goalNoteForm").addEventListener("submit",event=>{event.preventDefault();const input=document.getElementById("goalNoteInput");const note=input.value.trim();if(!note)r
~~~

### pages/journey/journeyGoal/sessionTimer.js

~~~text
button type=button id=sessionStart
button type=button id=sessionPause
button type=button id=sessionEnd
input id=sessionExtraMinutes type=number
button type=button id=sessionExtend
Line 28: get('sessionStart').addEventListener('click',()=>{
Line 32: get('sessionPause').addEventListener('click',()=>{clock.pause();get('sessionFeedback').textContent='Paused. This break does not count toward your practice time.';draw();});
Line 33: get('sessionExtend').addEventListener('click',()=>{try{clock.extend(Number(get('sessionExtraMinutes').value));goal.plannedMinutes=clock.plannedMinutes;get('sessionTimeError').hidden=true;get
Line 34: get('sessionEnd').addEventListener('click',()=>{const record=clock.end();if(!record)return;const done=goal.milestones.filter(m=>m.done).length;goal.sessions.push({...record,completedMileston
Line 35: history();draw();interval=setInterval(draw,250);window.addEventListener('pagehide',()=>clearInterval(interval),{once:true});
~~~

### pages/journey/journeyNewGoal/journeyNewGoal.js

~~~text
input type=text aria-label=Milestone ${container.children.length+1}
button type=button aria-label=Remove milestone
button type=button
Line 7: row.querySelector("button").addEventListener("click",()=>{row.remove();renumberNewGoalMilestones();});container.appendChild(row);renumberNewGoalMilestones();
Line 19: document.getElementById("btnAddMilestone").addEventListener("click",()=>addNewGoalMilestone());
Line 20: document.getElementById("btnSuggestGoal").addEventListener("click",()=>{const hobby=document.getElementById("goalHobby").value;const suggestion=document.getElementById("goalSuggestion");if(!
Line 21: document.getElementById("newGoalForm").addEventListener("submit",event=>{event.preventDefault();const hobby=document.getElementById("goalHobby").value;const title=document.getElementById("go
~~~

### pages/journey/myJourney/myJourney.js

~~~text
a href=${buildUrl( id=+encodeURIComponent(goal.id)+
~~~

### pages/liveSession/liveSession.js

~~~text
button id=lsLogin
a href=${buildUrl('classesBrowse', '?u=1')}
a href=${buildUrl('activityDetails', '?id=' + encodeURIComponent(activity.id) + '&u=1')}
a href=${buildUrl('activityDetails', '?id=' + encodeURIComponent(activity.id) + '&u=1')}
a id=lsJoin href=${escapeHtml(activity.zoomUrl)}
a href=${buildUrl('contact', '?u=1')}
button data-copy=${escapeHtml(activity.zoomMeetingId)}
button data-copy=${escapeHtml(activity.zoomPasscode)}
Line 24: document.getElementById('lsLogin').addEventListener('click', showLoginModal);
Line 53: button.addEventListener('click', async () => {
~~~

### pages/login/login.js

~~~text
Line 2: document.addEventListener("DOMContentLoaded", () => {
Line 40: input.addEventListener("input", () => {
Line 47: togglePassword.addEventListener("click", () => {
Line 57: form.addEventListener("submit", (event) => {
Line 97: document.getElementById("btnForgotPassword").addEventListener("click", openForgotDialog);
Line 98: document.getElementById("btnCloseForgot").addEventListener("click", closeForgotDialog);
Line 99: forgotDialog.addEventListener("click", (event) => {
Line 102: document.addEventListener("keydown", (event) => {
Line 106: forgotForm.addEventListener("submit", (event) => {
~~~

### pages/partner/partner.js

~~~text
Line 2: document.addEventListener('DOMContentLoaded', () => {
Line 218: get('contactPhone').addEventListener('input', phone);
Line 219: get('contactPhone').addEventListener('blur', phone);
Line 220: get('contactPhone').addEventListener('paste', (event) => {
Line 226: get(id).addEventListener('blur', () => {
Line 235: get('request-seats').addEventListener('keydown', (event) => {
Line 238: get('request-seats').addEventListener('input', () => {
Line 248: get('request-priceJod').addEventListener('input', () => {
Line 259: get('request-zoomMeetingId').addEventListener('input', () => {
Line 267: get('request-zoomUrl').addEventListener('input', () => {
Line 282: get(id).addEventListener('blur', () => {
Line 300: get('payoutIdentifier').addEventListener('blur', recipientIdentifier);
Line 301: get('payoutIdentifier').addEventListener('input', () => {
Line 316: get('payoutMethod').addEventListener('change', () => {
Line 321: get('contactTopic').addEventListener('change', update);
Line 322: host.addEventListener('change', update);
Line 323: host.addEventListener('input', () => {
Line 327: get('request-priceJod').addEventListener('input', update);
Line 328: get('contactMessage').addEventListener(
Line 332: get('requestCover').addEventListener('change', (event) => {
Line 368: form.addEventListener('submit', async (event) => {
Line 421: window.addEventListener(
~~~

### pages/privacy/privacy.js

~~~text
Line 1: document.addEventListener("DOMContentLoaded", () => {
Line 6: link.addEventListener("click", (event) => {
~~~

### pages/profile/profile.js

~~~text
a href=${buildUrl('activityDetails','?id='+encodeURIComponent(a.id)+'&u=1')}
a href=${buildUrl('liveSession','?id='+encodeURIComponent(a.id)+'&u=1')}
Line 27: editButton.addEventListener("click",()=>{
Line 33: photoInput.addEventListener("change",()=>{
Line 42: document.getElementById("btnCancelEdit").addEventListener("click",()=>{
Line 46: form.addEventListener("submit",e=>{
~~~

### pages/signup/signup.js

~~~text
Line 2: document.addEventListener("DOMContentLoaded", () => {
Line 128: input.addEventListener("input", clearAlert);
Line 130: nameInput.addEventListener("blur", () => validateName(Boolean(nameInput.value.trim())));
Line 131: emailInput.addEventListener("blur", () => validateEmail(Boolean(emailInput.value.trim())));
Line 132: emailInput.addEventListener("input", () => {
Line 135: passwordInput.addEventListener("input", () => {
Line 140: passwordInput.addEventListener("blur", () => validatePassword(Boolean(passwordInput.value)));
Line 141: confirmInput.addEventListener("input", () => {
Line 145: confirmInput.addEventListener("blur", () => validateConfirm(Boolean(confirmInput.value)));
Line 146: termsInput.addEventListener("change", () => {
Line 152: button.addEventListener("click", () => {
Line 164: form.addEventListener("submit", (event) => {
~~~

### pages/terms/terms.js

~~~text
Line 1: document.addEventListener("DOMContentLoaded", () => {
Line 4: link.addEventListener("click", (event) => {
~~~

### shared/js/activity-media.js

~~~text
Line 24: image.addEventListener('error', () => {
~~~

### shared/js/components.js

~~~text
a id=logoLink href=${buildUrl( aria-label=HobbyHub home
a id=nav${label} href=${buildUrl(key)}
button type=button id=btnNavToggle data-bs-toggle=collapse data-bs-target=#hhNavMenu aria-label=Toggle navigation
a id=btnNavLogin href=${buildUrl(
a id=btnNavSignup href=${buildUrl(
a href=${href}
a id=btnModalSignup href=${buildUrl(
a id=btnModalLogin href=${buildUrl(
button type=button id=btnModalLater data-bs-dismiss=modal
a id=userTop${key} href=${buildUrl(route, 
summary aria-label=Account options
a id=userNavProfile href=${buildUrl(
a id=userNavLogout href=${buildUrl(
input type=radio name=${id}
input id=${id}Minutes type=number
Line 93: document.addEventListener("click", (event) => {
Line 141: account.addEventListener("keydown", (event) => {
Line 147: account.addEventListener("focusout", (event) => {
Line 152: document.addEventListener("click", (event) => {
Line 207: list.querySelectorAll('[data-picker-index]').forEach(row=>row.addEventListener('pointerdown',event=>{event.preventDefault();choose(Number(row.dataset.pickerIndex));}));
Line 209: input.addEventListener('focus',()=>show());input.addEventListener('click',()=>{if(list.hidden)show();});input.addEventListener('input',()=>show(input.value));
Line 210: input.addEventListener('keydown',event=>{
Line 215: input.addEventListener('blur',()=>{selected();close();});select.addEventListener('change',selected);select.addEventListener('invalid',()=>input.focus());selected();
Line 224: radios.forEach(r=>r.addEventListener('change',()=>{custom.hidden=choice()!=='custom';input.required=!custom.hidden;input.disabled=custom.hidden;error.hidden=true;if(!custom.hidden)input.focu
Line 226: input.addEventListener('input',()=>{error.hidden=true;input.setCustomValidity('');});
~~~

### shared/js/demo-store.js

~~~text
Line 56: window.addEventListener('storage', (event) => {
Line 88: document.addEventListener(event, () => Promise.resolve().then(save), true);
Line 89: window.addEventListener('pagehide', save);
Line 90: document.addEventListener('visibilitychange', () => {
~~~

### shared/js/utils.js

~~~text
a data-route=classes
Line 127: document.addEventListener('click',event=>{
~~~

### shared/js/language.js

~~~text
[data-language-toggle] (navbar): English / Arabic, saved in localStorage.hhLang, then the page reloads.
shared/lang/ar.js: every Arabic text. Key = the English text on the page. Correct a translation there.
shared/css/arabic.css: Arabic fonts and right-to-left details.
Works on the public and member pages. Organizer and admin pages are English.
~~~

### Member page look (shared files)

~~~text
Views/Shared/_MemberHead.cshtml and _MemberScripts.cshtml: the styles and scripts every member page loads.
shared/css/member.css: glass navigation. shared/css/member-pages.css: sky, panels, chips, fields and one tone per section (main data-section).
shared/js/living-sky.js: birds, leaves, stars and fireflies in the sky. It stops when the device asks for reduced motion.
Views/Shared/_GoalPlant.cshtml: the plant that grows with the finished steps of a goal.
pages/notifications/memberNotifications.css: member notifications only. Admin and organizer notifications keep their own look.
~~~

### shared/js/language.js: limits

~~~text
Activity titles, organizer names and text changed by the admin stay as they were written.
~~~

### pages/home/home.js: featured activities

~~~text
Class = notebook, Event = ticket, Training = seal (shapes in home.css).
[data-feat-filter]: shows all or one type. Hidden when only one type is featured.
~~~

### Logo

~~~text
shared/assets/logo/logo-icon.svg (light), logo-icon-dark.svg (dark theme), favicon.ico (browser tab).
Name: renderLogo() in components.js. Colours and font: .hhLogoName / .hhBrandName in layout.css.
Emails write the name as coloured text, because many mail apps block pictures.
~~~

### Log in and sign up: the hobby machine

~~~text
Views/Shared/_HobbyMachine.cshtml: the place of the machine. Both pages use it.
animation/shared/hobby-machine-form.js: watches the fields and tells the machine what happened. Start reading here.
  written = what every field does. listen() = the events. submit = the photograph, then the form goes to the server (1.9 seconds at most).
animation/shared/hobby-machine.js: the 3D machine. It never sees the form. Its first comment explains the way of the ball.
animation/shared/hobby-machine.css: place, dark stage, photograph, phone layout.
shared/css/auth.css: the forms and password windows, light and dark. #authTools (shared/js/auth.js): language and light/dark.
Checks stay in login.js, signup.js and AccountDemoController. animation/assets/machine/: the same machine as a picture. It shows while the 3D one starts, and stays without WebGL. The forms work the same.
~~~
