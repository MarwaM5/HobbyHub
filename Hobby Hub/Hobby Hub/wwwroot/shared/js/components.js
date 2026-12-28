/* components.js | أجزاء الواجهة المشتركة (navbar, footer, modal) كدوال بترجع HTML.
   ينربط بعد data و dataService و utils */

function renderLogo(extraClass = "") {
  return `
    <a class="hhLogo ${extraClass}" id="logoLink" href="${buildUrl("home")}" aria-label="HobbyHub home">
      <img class="hhLogoIcon" src="${getRoot()}shared/assets/logo/logo-icon.svg" alt="">
      <span class="hhLogoText">
        <span class="hhLogoName" translate="no">${siteInfo.name.replace(/Hub$/, "<b>Hub</b>")}</span>
        <span class="hhLogoTag">${siteInfo.tagline}</span>
      </span>
    </a>`;
}

// زر الليل والنهار: بيظهر بس بالصفحات اللي وصلها التصميم الجديد (اللي عليها data-theme)
function renderThemeToggle() {
  const theme = document.documentElement.dataset.theme;
  if (!theme) return "";
  return `
        <button class="hhThemeToggle" type="button" data-theme-toggle aria-label="Dark mode" aria-pressed="${theme === "dark"}"
                title="${theme === "dark" ? "Switch to light mode" : "Switch to dark mode"}">
          <svg class="hhSun" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" aria-hidden="true"><circle cx="12" cy="12" r="4.2"/><path d="M12 2.5v2.2M12 19.3v2.2M2.5 12h2.2M19.3 12h2.2M5.3 5.3l1.6 1.6M17.1 17.1l1.6 1.6M18.7 5.3l-1.6 1.6M6.9 17.1l-1.6 1.6"/></svg>
          <svg class="hhMoon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round" aria-hidden="true"><path d="M20 14.2A8.3 8.3 0 0 1 9.8 4a8.3 8.3 0 1 0 10.2 10.2Z"/></svg>
        </button>`;
}

// زر اللغة: بيظهر بس بالصفحات اللي إلها ترجمة (Views/Shared/_Language.cshtml). الشغل نفسه بـ language.js
function renderLanguageToggle() {
  const root = document.documentElement;
  if (!root.dataset.languages) return "";
  const arabic = root.lang === "ar";
  return `
        <button class="hhLanguage" type="button" data-language-toggle aria-label="${arabic ? "Switch to English" : "التبديل إلى العربية"}">
          <span lang="en" class="${arabic ? "" : "isOn"}">English</span><span lang="ar" class="${arabic ? "isOn" : ""}">العربية</span>
        </button>`;
}

// الـ Navbar للزائر. active = اسم الصفحة الحالية لتظليل زرها
function renderNavbar(active = null) {
  const signedIn = isLoggedIn();
  const session = document.getElementById("accountSession")?.dataset;
  const dashboardRoute = session?.isAdmin === "true" ? "adminDashboard" :
    session?.isOrganizer === "true" ? "organizerDashboard" : "dashboard";
  const links = [["discover", "Discover"], ["classes", "Classes"], ["groupsIntro", "Communities"], ["journey", "Journey"], ["ai", "AI"]];
  const memberRoutes = { discover: "discoveryFlow", classes: "classesBrowse", groupsIntro: "groups", journey: "journeyApp", ai: "aiApp" };
  const pills = links.map(([key, label]) => `
        <li class="nav-item">
          <a class="nav-link hhPill ${active === key ? "isActive" : ""}" id="nav${label}" href="${buildUrl(isMember() ? memberRoutes[key] || key : key)}">${label}</a>
        </li>`).join("");
  return `
    <nav class="navbar navbar-expand-lg hhNavbar ${signedIn ? "isSignedIn" : ""}" aria-label="Main navigation">
      <div class="hhContainer d-flex flex-wrap align-items-center">
        ${renderLogo("navbar-brand")}
        ${renderLanguageToggle()}
        ${renderThemeToggle()}
        ${signedIn ? renderAccountMenu() : ""}
        <button class="navbar-toggler ms-auto" type="button" id="btnNavToggle"
                data-bs-toggle="collapse" data-bs-target="#hhNavMenu"
                aria-controls="hhNavMenu" aria-expanded="false" aria-label="Toggle navigation">
          <span class="navbar-toggler-icon"></span>
        </button>
        <div class="collapse navbar-collapse" id="hhNavMenu">
          <ul class="navbar-nav hhNavPills mx-lg-auto">${pills}</ul>
          <div class="d-flex hhNavActions">
            ${signedIn
              ? `<a class="hhBtn hhBtnPrimary" href="${buildUrl(dashboardRoute)}">My dashboard</a>`
              : `<a class="hhBtn hhBtnWhite" id="btnNavLogin" href="${buildUrl("login")}">Log in</a>
                 <a class="hhBtn hhBtnPrimary" id="btnNavSignup" href="${buildUrl("signup")}">Sign up</a>`}
          </div>
        </div>
      </div>
    </nav>`;
}

function renderFooterColumn(title, links) {
  const items = links.map(([label, href]) => `<li><a href="${href}">${label}</a></li>`).join("");
  return `
    <div class="col-6 col-md-4 col-lg-2">
      <h4 class="hhFooterHeading">${title}</h4>
      <ul class="hhFooterList">${items}</ul>
    </div>`;
}

function renderFooter(memberApp = false) {
  if (document.getElementById("accountSession")?.dataset.isOrganizer === "true") {
    return `<footer class="hhFooter"><div class="hhContainer">
      <div class="row gy-4">
        <div class="col-12 col-lg-4">${renderLogo("hhLogoFooter")}</div>
        ${renderFooterColumn("Organizer workspace", [["Add a class or event", buildUrl("partner")], ["Profile", "/organizer/profile"]])}
        ${renderFooterColumn("Support", [["Contact Us", buildUrl("contact")]])}
      </div>
    </div></footer>`;
  }
  const aboutLinks = [["About Us", buildUrl("about")], ["FAQ", buildUrl("home", "#faq")], ["Contact Us", buildUrl("contact", memberApp ? "?from=member" : "")]];
  return `
    <footer class="hhFooter">
      <div class="hhContainer">
        <div class="row gy-4">
          <div class="col-12 col-lg-4">${renderLogo("hhLogoFooter")}</div>
          ${renderFooterColumn("Explore", [["Discover Hobbies", buildUrl(isMember() ? "discoveryFlow" : "discover")], ["Classes &amp; Events", buildUrl(isMember() ? "classesBrowse" : "classes")], ["Communities", buildUrl(isMember() ? "groups" : "groupsIntro")]])}
          ${renderFooterColumn("About", aboutLinks)}
          ${renderFooterColumn("Legal", [["Privacy Policy", buildUrl("privacy")], ["Terms &amp; Conditions", buildUrl("terms")]])}
        </div>
        <div class="hhFooterBottom">© ${siteInfo.year} HobbyHub — Discover · Learn · Connect · Grow</div>
      </div>
    </footer>`;
}

// الـ Modal: صندوق صغير بيطلع فوق الصفحة (هون: "لازم تعملي حساب")
function renderLoginModal() {
  return `
    <div class="modal fade hhModal" id="loginRequiredModal" tabindex="-1" aria-labelledby="loginRequiredTitle" aria-hidden="true">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content">
          <div class="modal-body text-center p-4 p-md-5">
            <div class="hhModalIcon" aria-hidden="true">🌱</div>
            <h2 class="hhModalTitle" id="loginRequiredTitle">Create a free account to continue</h2>
            <p class="hhModalText">You need an account to book, join communities and save your progress.</p>
            <a class="hhBtn hhBtnPrimary" id="btnModalSignup" href="${buildUrl("signup")}">Sign up</a>
            <a class="hhBtn hhBtnOutline" id="btnModalLogin" href="${buildUrl("login")}">Log in</a>
            <button type="button" class="hhLinkBtn" id="btnModalLater" data-bs-dismiss="modal">Maybe later</button>
          </div>
        </div>
      </div>
    </div>`;
}

function showLoginModal(returnUrl = "") {
  const modalElement = document.getElementById("loginRequiredModal");
  if (!modalElement) return;

  const loginLink = modalElement.querySelector("#btnModalLogin");
  const query = returnUrl ? "?ReturnUrl=" + encodeURIComponent(returnUrl) : "";
  loginLink.href = buildUrl("login", query);
  bootstrap.Modal.getOrCreateInstance(modalElement).show();
}

// أي عنصر عليه data-requires-login: الزائر (مش مسجل) بنفتحله الصندوق بدل ما ينفذ الفعل
document.addEventListener("click", (event) => {
  const gatedElement = event.target.closest("[data-requires-login]");
  if (gatedElement && !isLoggedIn()) {
    event.preventDefault();
    showLoginModal();
  }
});

let notificationBadgeTimer;
function mountNotificationBadge() {
  if (notificationBadgeTimer) return;
  // The last number is remembered for this tab, so the red mark does not disappear on every page.
  const who = document.getElementById("accountSession")?.dataset.memberName || "";
  function showBadge(unread) {
    for (const link of document.querySelectorAll("[data-notification-link]")) {
      const badge = link.querySelector(".hhNotificationBadge");
      badge.textContent = unread > 30 ? "30+" : unread;
      badge.hidden = unread === 0;
      link.setAttribute("aria-label", unread ? `Notifications, ${badge.textContent} unread` : "Notifications");
    }
  }
  function refreshBadge() {
    const links = document.querySelectorAll("[data-notification-link]");
    if (!links.length || document.hidden) return;
    fetch("/notifications/count", { headers: { Accept: "application/json" } })
      .then(response => response.ok && !response.redirected ? response.json() : null)
      .then(result => {
        if (!Number.isInteger(result?.unread)) return;
        showBadge(result.unread);
        try { sessionStorage.setItem("hhUnread", JSON.stringify([who, result.unread])); } catch { }
      })
      .catch(() => {});
  }
  try {
    const [name, unread] = JSON.parse(sessionStorage.getItem("hhUnread")) || [];
    if (name === who && Number.isInteger(unread)) showBadge(unread);
  } catch { }
  refreshBadge();
  notificationBadgeTimer = setInterval(refreshBadge, 30000);
  document.addEventListener("visibilitychange", refreshBadge);
  window.addEventListener("pageshow", event => { if (event.persisted) refreshBadge(); });
}

function renderNotificationLink() {
  return `<a href="/notifications" class="hhNotificationLink" data-notification-link aria-label="Notifications">
    <svg aria-hidden="true" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round"><path d="M18 8a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9m-8 12a2 2 0 0 0 4 0"/></svg>
    <span class="hhNotificationBadge" hidden aria-hidden="true"></span>
  </a>`;
}

const memberNavIcons = {
  dashboard: '<path d="M4 11 12 4l8 7v8a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1ZM10 20v-6h4v6"/>',
  discover: '<circle cx="12" cy="12" r="8.5"/><path d="m15.5 8.5-2 5-5 2 2-5Z"/>',
  classesBrowse: '<rect x="4" y="5.5" width="16" height="14.5" rx="3"/><path d="M4 10.5h16M8.5 3.5v4M15.5 3.5v4"/>',
  groups: '<circle cx="9" cy="9" r="3.2"/><path d="M3 19c.5-3.5 3-5 6-5s5.500 1.500 6 5M15.500 6.200a3 3 0 0 1 0 5.600M17.500 14.500c2 .6 3.200 2.200 3.500 4.500"/>',
  journeyApp: '<path d="M12 21v-9M12 14c-5 0-7-2.500-7-6.500 4.500 0 7 2 7 6.500ZM12 11c0-4 2.500-6.500 7-6.500 0 4.500-2.500 6.500-7 6.500Z"/>',
  aiApp: '<path d="M12 4c.8 5 3 7.200 8 8-5 .8-7.200 3-8 8-.8-5-3-7.200-8-8 5-.8 7.200-3 8-8Z"/>'
};

// رابط واحد بالنافبار. shortLabel = اسم أقصر لشريط الموبايل
function renderMemberNavLink([key, label, route, tone, shortLabel], active) {
  const current = active === key;
  return `<a class="${current ? "isActive" : ""}" id="userTop${key}" href="${buildUrl(route, "?u=1")}" ${current ? 'aria-current="page"' : ""} style="--tone: var(--tone${tone})">
            ${current ? '<i class="hhUserTopNavHere" aria-hidden="true"></i>' : ""}
            <span class="hhUserTopNavItem">
              <svg aria-hidden="true" width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">${memberNavIcons[key]}</svg>
              <span class="hhNavLong">${label}</span>${shortLabel ? `<span class="hhNavShort">${shortLabel}</span>` : ""}
            </span>
          </a>`;
}

// دائرة الحساب: نفسها بنافبار الموقع برّا وبصفحات العضو جوّا. الملف الشخصي للعضو بس
function renderAccountMenu(profileActive = false) {
  const name = signedInMemberName();
  return `<details class="hhUserAccountMenu">
          <summary class="hhUserAvatar ${profileActive ? "isActive" : ""}" aria-label="Account options">
            <span aria-hidden="true">${escapeHtml(name.charAt(0).toUpperCase())}</span>
          </summary>
          <div class="hhUserAccountPanel">
            <p class="hhUserAccountName">${escapeHtml(name)}</p>
            ${isMember() ? `<a id="userNavProfile" href="${buildUrl("profile")}" ${profileActive ? 'aria-current="page"' : ""}>My profile</a>` : ""}
            <a id="userNavLogout" data-account-logout href="${buildUrl("home")}">Log out</a>
            <div class="hhUserAccountSettings">${renderLanguageToggle()}${renderThemeToggle()}</div>
          </div>
        </details>`;
}

function renderUserHeader(options = {}) {
  const arabic = document.documentElement.lang === "ar";
  const links = [
    ["dashboard", "Dashboard", "dashboard", "Dashboard", "Home"],
    ["discover", "Discover", "discoveryFlow", "Discover"],
    ["classesBrowse", "Classes", "classesBrowse", "Classes"],
    ["groups", "Communities", "groups", "Groups"],
    ["journeyApp", "Journey", "journeyApp", "Journey"],
    ["aiApp", "AI ideas", "aiApp", "Ai", arabic ? "أفكار" : "Ideas"]
  ];
  return `
    <header class="hhUserHeader">
      <div class="hhUserHeaderInner">
        ${renderLogo("hhUserLogo")}
        <nav class="hhUserTopNav" aria-label="Member navigation">
          ${links.map((link) => renderMemberNavLink(link, options.active)).join("")}
        </nav>
        <div class="hhUserHeaderActions">
        ${renderLanguageToggle()}
        ${renderThemeToggle()}
        ${renderNotificationLink()}
        ${renderAccountMenu(options.active === "profile")}
        </div>
      </div>
    </header>
    ${options.hideHeading ? "" : `<div class="hhUserPageHeading">
      <h1>${escapeHtml(options.title || "Dashboard")}</h1>
      <p>${escapeHtml(options.subtitle || "Your HobbyHub overview")}</p>
    </div>`}`;
}

function bindUserAccount(account) {
  if (!account) return;
  const toggle = account.querySelector("summary");
  account.addEventListener("keydown", (event) => {
    if (event.key === "Escape" && account.open) {
      account.open = false;
      toggle.focus();
    }
  });
  account.addEventListener("focusout", (event) => {
    if (event.relatedTarget && !account.contains(event.relatedTarget)) account.open = false;
  });
}

document.addEventListener("click", (event) => {
  const account = document.querySelector(".hhUserAccountMenu[open]");
  if (account && !account.contains(event.target)) account.open = false;
});

function renderUserFooter() {
  return renderFooter(true);
}

// بتركّب الأجزاء المشتركة بأماكنها. صفحات الزوار بتحتفظ بالـ navbar العام.
function mountSharedUi(options = {}) {
  if (typeof applySiteSettings === "function") applySiteSettings();
  const navbarSlot = document.getElementById("hhNavbar");
  const footerSlot = document.getElementById("hhFooter");
  const modalsSlot = document.getElementById("hhModals");
  if (options.userApp) {
    const headerSlot = document.getElementById("hhUserHeaderSlot");
    if (headerSlot) {
      headerSlot.innerHTML = renderUserHeader(options);
      bindUserAccount(headerSlot.querySelector(".hhUserAccountMenu"));
      mountNotificationBadge();
    }
    if (footerSlot) footerSlot.innerHTML = renderUserFooter();
    if (navbarSlot) navbarSlot.innerHTML = "";
  } else {
    if (navbarSlot) {
      navbarSlot.innerHTML = renderNavbar(options.active || null);
      bindUserAccount(navbarSlot.querySelector(".hhUserAccountMenu"));
    }
    if (footerSlot) footerSlot.innerHTML = renderFooter();
  }
  if (modalsSlot) modalsSlot.innerHTML = renderLoginModal();
  applyRoutes(document);
  if (typeof applyWebsiteContent === "function") applyWebsiteContent();
}

/* Accessible, searchable replacement for hobby selects. The original select remains the form control. */
function enhanceHobbySelect(select){
 if(!select||select.dataset.searchReady)return;
 select.dataset.searchReady='true';
 const items=[...select.querySelectorAll('option')].filter(o=>o.getAttribute('value')!==''&&o.value!=='' && o.textContent.trim()).map(o=>({value:o.value||o.getAttribute('value')||o.textContent,label:o.textContent.trim(),group:o.parentElement?.tagName?.toLowerCase()==='optgroup'?o.parentElement.getAttribute('label'):categories.find(c=>hobbies.some(h=>(h.id===(o.value||o.getAttribute('value'))||h.name===o.textContent.trim())&&h.categoryId===c.id))?.name||'Hobbies'}));
 const wrap=document.createElement('div');wrap.className='hhHobbyPicker';
 select.parentElement.insertBefore(wrap,select);wrap.appendChild(select);select.classList.add('hhHobbyOriginal');select.tabIndex=-1;
 const input=document.createElement('input');input.type='text';input.className='hhHobbySearch';input.id=select.id+'Search';input.placeholder='Search or choose a hobby…';input.autocomplete='off';input.setAttribute('role','combobox');input.setAttribute('aria-required',String(select.required||select.hasAttribute('required')));input.setAttribute('aria-autocomplete','list');input.setAttribute('aria-expanded','false');input.setAttribute('aria-controls',select.id+'Options');input.setAttribute('aria-label','Search and choose a hobby');
 const list=document.createElement('div');list.id=select.id+'Options';list.className='hhHobbyOptions';list.setAttribute('role','listbox');list.hidden=true;
 wrap.appendChild(input);wrap.appendChild(list);
 const label=document.querySelector('label[for="'+select.id+'"]');if(label)label.setAttribute('for',input.id);
 let visible=[],active=-1;
 function selected(){input.value=items.find(item=>item.value===select.value)?.label||'';}
 function close(){list.hidden=true;input.setAttribute('aria-expanded','false');input.removeAttribute('aria-activedescendant');active=-1;}
 function mark(index){active=index;const rows=list.querySelectorAll('[role="option"]');rows.forEach((row,i)=>{row.classList.toggle('isHighlighted',i===active);if(i===active){input.setAttribute('aria-activedescendant',row.id);row.scrollIntoView?.({block:'nearest'});}});}
 function choose(index){const item=visible[index];if(!item)return;select.value=item.value;selected();select.dispatchEvent(new Event('change',{bubbles:true}));close();input.focus();}
 function show(query=''){
  visible=items.filter(item=>(item.label+' '+item.group).toLowerCase().includes(query.trim().toLowerCase()));active=-1;let group='';
  list.innerHTML=visible.length?visible.map((item,index)=>{const heading=group===item.group?'':`<div class="hhHobbyGroup" role="presentation">${escapeHtml(item.group)}</div>`;group=item.group;return heading+`<div class="hhHobbyOption" role="option" id="${select.id}-option-${index}" aria-selected="${item.value===select.value}" data-picker-index="${index}">${escapeHtml(item.label)}<span aria-hidden="true">${item.value===select.value?'✓':''}</span></div>`;}).join(''):'<p class="hhHobbyNoResults" role="status">No hobbies found. Try another name or category.</p>';
  list.hidden=false;input.setAttribute('aria-expanded','true');input.removeAttribute('aria-activedescendant');
  list.querySelectorAll('[data-picker-index]').forEach(row=>row.addEventListener('pointerdown',event=>{event.preventDefault();choose(Number(row.dataset.pickerIndex));}));
 }
 input.addEventListener('focus',()=>show());input.addEventListener('click',()=>{if(list.hidden)show();});input.addEventListener('input',()=>show(input.value));
 input.addEventListener('keydown',event=>{
  if(event.key==='ArrowDown'||event.key==='ArrowUp'){event.preventDefault();if(list.hidden)show();if(visible.length)mark((active+(event.key==='ArrowDown'?1:-1)+visible.length)%visible.length);}
  if(event.key==='Enter'&&!list.hidden){event.preventDefault();if(active>=0)choose(active);else if(visible.length===1)choose(0);}
  if(event.key==='Escape'){event.preventDefault();selected();close();}
 });
 input.addEventListener('blur',()=>{selected();close();});select.addEventListener('change',selected);select.addEventListener('invalid',()=>input.focus());selected();
}

/* Shared session-length choice: one meaning on AI and manual goals. */
function mountSessionDuration(host,id,initial=30){
 const preset=[15,30,60].includes(initial)?String(initial):'custom';
 host.innerHTML=`<fieldset class="hhSessionDuration"><legend>Time for one session</legend><div class="hhDurationChoices">${[[15,'15 min'],[30,'30 min'],[60,'1 hour'],['custom','Your time']].map(([value,label])=>`<label><input type="radio" name="${id}" value="${value}" ${String(value)===preset?'checked':''}><span>${label}</span></label>`).join('')}</div><div class="hhDurationCustom" id="${id}Custom" ${preset==='custom'?'':'hidden'}><label for="${id}Minutes">Your session length, in minutes</label><input id="${id}Minutes" type="number" min="5" max="480" step="1" inputmode="numeric" placeholder="e.g. 45" ${preset==='custom'?`value="${initial}" required`:''} aria-describedby="${id}Help ${id}Error"></div><p id="${id}Help" class="hhDurationHint">A session, not a deadline for your whole goal. Custom time: 5–480 minutes.</p><p id="${id}Error" class="hhDurationError" role="alert" hidden></p></fieldset>`;
 const radios=[...host.querySelectorAll('input[type="radio"]')],custom=host.querySelector('#'+id+'Custom'),input=host.querySelector('#'+id+'Minutes'),error=host.querySelector('#'+id+'Error');
 function choice(){return radios.find(r=>r.checked)?.value||preset;}
 radios.forEach(r=>r.addEventListener('change',()=>{custom.hidden=choice()!=='custom';input.required=!custom.hidden;input.disabled=custom.hidden;error.hidden=true;if(!custom.hidden)input.focus();}));
 input.disabled=preset!=='custom';
 input.addEventListener('input',()=>{error.hidden=true;input.setCustomValidity('');});
 return {read(){const raw=choice()==='custom'?input.value:choice();const n=Number(raw);if(!String(raw).trim()||!Number.isInteger(n)||n<5||n>480){error.textContent='Enter a whole number from 5 to 480 minutes.';error.hidden=false;input.focus();return null;}return n;}};
}

document.addEventListener("click", (event) => {
  if (!event.target.closest("[data-account-logout]")) return;
  const form = document.getElementById("accountLogoutForm");
  if (!form) return;
  event.preventDefault();
  form.requestSubmit();
});

/* ---------- Moving to another page ---------- */
// The menu answers the click at once: the coloured mark moves to the chosen section while the next page is on its way.
let undoLeaving = null;

function showWhereWeGo(link) {
  const menu = link.closest(".hhUserTopNav, .side nav");
  const from = menu?.querySelector("[aria-current]");
  const moves = menu && from !== link;
  if (moves) moveMenuMark(from, link);
  document.documentElement.classList.add("isLeaving");
  const stop = () => document.documentElement.classList.remove("isLeaving");
  const timer = setTimeout(stop, 8000);          // the page did not change, for example a file was downloaded
  undoLeaving = () => {
    clearTimeout(timer);
    stop();
    if (moves) moveMenuMark(link, from);
  };
}

function moveMenuMark(from, to) {
  from?.removeAttribute("aria-current");
  to?.setAttribute("aria-current", "page");
  document.dispatchEvent(new Event("hh:menu-mark"));   // the admin and organizer menu moves its own mark (workspace.js)
  const mark = from?.querySelector(".hhUserTopNavHere");
  if (!mark || !to) return;
  to.prepend(mark);
}

document.addEventListener("click", (event) => {
  const link = event.target.closest("a[href]");
  if (!link || event.defaultPrevented || event.button || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
  if (link.origin !== location.origin || link.target || link.hasAttribute("download")) return;
  if (link.pathname === location.pathname && link.search === location.search) return;   // the same page, or a place in it
  showWhereWeGo(link);
});

// The Back button can bring this page exactly as it was left.
window.addEventListener("pageshow", (event) => { if (event.persisted) { undoLeaving?.(); undoLeaving = null; } });
