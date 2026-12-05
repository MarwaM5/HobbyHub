/* Classes & Events listing — renders from the SQL catalog. */
(function(){
 const loggedIn=isLoggedIn();document.body.classList.toggle("hasUserSession",loggedIn);
 if(!loggedIn){const shell=document.querySelector(".hhUserApp"),main=document.querySelector(".hhUserMain");if(shell)shell.classList.remove("hhUserApp");if(main)main.classList.remove("hhUserMain");const head=document.getElementById("hhUserHeaderSlot");if(head)head.remove();}
 mountSharedUi({userApp:loggedIn,active:loggedIn?"classesBrowse":"classes",title:"Classes & Events",subtitle:"Browse classes, events & training"});
 const grid=document.getElementById("activityGrid"), search=document.getElementById("activitySearch"), filters=document.getElementById("categoryFilters");
 let selected="all";
 let initialHobby=new URLSearchParams(location.search).get("hobby");
 const catalog = JSON.parse(document.getElementById("browseCatalog").textContent);
 const published = catalog.activities;
 const cats = catalog.categories;
 function card(a){
  const tint = categories.find(category => category.id === a.categoryId)?.tint || "pink";
  const cover = ActivityMedia.resolveCatalogCover(a);
  const spots=Math.max(0,Number(a.seats||0));
  return `<article class="cbCard reveal" data-activity-id="${escapeHtml(a.id)}">
   <div class="cbCardVisual tint-${tint}"><img class="cbCover featCardCover" src="${escapeHtml(cover)}" alt=""><span class="cbType">${escapeHtml(a.type||'Class')}</span>${String(a.delivery||"").toLowerCase().startsWith("online")?'<span class="cbOnline">● Online</span>':'<span class="cbInPerson">⌂ In person</span>'}<span class="cbVisualOrb" aria-hidden="true"></span></div>
   <div class="cbCardBody"><div class="cbMetaLine"><span>${escapeHtml(a.categoryName)}</span><span class="cbLevel">${escapeHtml(a.level||'All levels')}</span></div><h4>${escapeHtml(a.title)}</h4><p class="cbOrganizer">${escapeHtml(a.organizer||'HobbyHub partner')}</p><div class="cbCardFacts"><span>◷ ${escapeHtml(a.sessionCount ? a.sessionCount + (a.sessionCount === 1 ? ' session' : ' sessions') : 'Schedule to be confirmed')}</span><span class="cbSpots">● ${spots} spots left</span></div><div class="cbCardBottom"><strong class="${Number(a.priceJod||0)===0?'isFree':''}">${formatPrice(Number(a.priceJod||0))}</strong><a class="hhBtn hhBtnOutline cbView" href="${buildUrl('activityDetails','?id='+encodeURIComponent(a.id)+(loggedIn?'&u=1':''))}" data-activity-id="${escapeHtml(a.id)}">View <span aria-hidden="true">↗</span></a></div></div>
  </article>`;
 }
 function render(){
  const q=search.value.trim().toLowerCase();
  const list = published.filter(activity => {
   const matchesCategory = selected === "all" || activity.categoryId === selected;
   const matchesHobby = !initialHobby || activity.hobbyId === initialHobby;
   const matchesSearch = [activity.title, activity.organizer, activity.type, activity.description,
    activity.hobbyName, activity.categoryName].some(value => String(value || "").toLowerCase().includes(q));
   return matchesCategory && matchesHobby && matchesSearch;
  });
  grid.innerHTML=list.map(card).join("");document.getElementById("resultsCount").textContent=`${list.length} ${list.length===1?'experience':'experiences'}`;document.getElementById("resultsTitle").textContent=selected==="all"?"Explore all experiences":(cats.find(c=>c.id===selected)?.name||"Explore experiences");document.getElementById("activityEmpty").hidden=!!list.length;ActivityMedia.bind(grid);initReveal();
 }
 function renderFilters(){filters.innerHTML=[{id:"all",name:"All",emoji:"✦"},...cats].map(c=>`<button class="cbFilter ${selected===c.id?'isActive':''}" type="button" data-category="${escapeHtml(c.id)}" aria-pressed="${selected===c.id}">${escapeHtml(c.name)}</button>`).join("");}
 filters.addEventListener("click",e=>{const b=e.target.closest("[data-category]");if(!b)return;selected=b.dataset.category;initialHobby=null;renderFilters();render();});
 search.addEventListener("input",render);document.getElementById("clearFilters").addEventListener("click",()=>{selected="all";initialHobby=null;search.value="";renderFilters();render();});
 renderFilters();render();
})();
