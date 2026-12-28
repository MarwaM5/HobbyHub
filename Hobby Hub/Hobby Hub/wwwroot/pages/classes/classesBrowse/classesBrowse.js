/* Classes & Events listing — renders from the SQL catalog. */
(function(){
 const loggedIn=isMember();document.body.classList.toggle("hasUserSession",loggedIn);
 if(!loggedIn){const shell=document.querySelector(".hhUserApp"),main=document.querySelector(".hhUserMain");if(shell)shell.classList.remove("hhUserApp");if(main)main.classList.remove("hhUserMain");const head=document.getElementById("hhUserHeaderSlot");if(head)head.remove();}
 mountSharedUi({userApp:loggedIn,active:loggedIn?"classesBrowse":"classes",hideHeading:true});
 const element=id=>document.getElementById(id);
 const grid=element("activityGrid"), search=element("activitySearch"), box=element("activityEmpty");
 const catalog = JSON.parse(element("browseCatalog").textContent);
 // The nearest one first. A missing date goes to the end.
 const published = catalog.activities.sort((a,b)=>String(a.nextStartsAt||"9").localeCompare(String(b.nextStartsAt||"9")));
 const cats = catalog.categories;
 const TYPES={all:"All types",Class:"Classes",Event:"Events",Training:"Training"};
 const PLACES={all:"Anywhere",person:"In person",online:"Online"};
 // Everything the visitor has chosen. The quiz, a hobby page or a ticket can open this page with one hobby.
 const nothingChosen={category:"all",type:"all",place:"all",price:"all",search:"",hobby:null};
 let chosen={...nothingChosen,hobby:new URLSearchParams(location.search).get("hobby")};
 const isOnline=a=>String(a.delivery||"").toLowerCase().startsWith("online");
 const categoryOf=id=>cats.find(c=>c.id===id);
 const hobbyOf=id=>cats.flatMap(c=>c.hobbies).find(h=>h.id===id);
 const icon='<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 6h16v14H4zM4 10h16M8 3v4M16 3v4"/></svg>';

 // The same stall as Views/Shared/_Stall.cshtml
 function card(a){
  const spots=Math.max(0,Number(a.seats||0));
  const sessions=a.sessionCount ? a.sessionCount+(a.sessionCount===1?" session":" sessions") : "Schedule to be confirmed";
  const level=a.level==="AllLevels"?"All levels":a.level||"All levels";
  return `<article class="stall ${spots===0?"isFull":""}" data-type="${escapeHtml(a.type)}" data-activity-id="${escapeHtml(a.id)}">
   <span class="stallRoof" aria-hidden="true"></span>
   <div class="stallBody">
    <div class="stallPicture"><img class="featCardCover" src="${escapeHtml(ActivityMedia.resolveCatalogCover(a))}" alt="" loading="lazy"><b>${spots===0?"Sold out":escapeHtml(a.type)}</b></div>
    <div class="stallWords">
     <p class="stallSmall" translate="no" dir="auto">${escapeHtml(a.organizer||"HobbyHub partner")}</p>
     <h3 translate="no" dir="auto">${escapeHtml(a.title)}</h3>
     <p class="stallWhen">${icon}<span>${ActivityMedia.when(a.nextStartsAt)}</span></p>
     <p class="stallSmall">${isOnline(a)?"Online":escapeHtml(a.venue||"In person")}</p>
     <p class="stallSmall"><span>${escapeHtml(level)}</span> · <span>${sessions}</span></p>
     <div class="stallFoot"><p><strong>${formatPrice(Number(a.priceJod||0))}</strong>${spots>0?`<span class="stallSmall ${spots<=3?"isFew":""}">${spots===1?"1 spot left":spots+" spots left"}</span>`:""}</p>
      <a class="hhBtn hhBtnOutline" href="${activityUrl(a.id)}" data-activity-id="${escapeHtml(a.id)}">View ${escapeHtml(a.type).toLowerCase()}</a></div>
    </div>
   </div>
  </article>`;
 }
 // The island in the sky belongs to the open category
 const island=document.getElementById("classesIsland");
 function showIsland(){
  const known=["creative","musicDance","outdoorAdventure","sportsFitness","foodHome","gamesMind"];
  const picture=categoryOf(chosen.category)?.emoji;
  const name=known.includes(picture)?picture:known.includes(chosen.category)?chosen.category:chosen.category==="all"?"musicDance":"creative";
  const path="/animation/assets/home/island-"+name+".webp";
  if(island.getAttribute("src")===path)return;
  island.src=path;
  island.animate?.([{opacity:0,scale:.8},{opacity:1,scale:1}],{duration:matchMedia("(prefers-reduced-motion: reduce)").matches?0:500,easing:"cubic-bezier(.22,.8,.3,1)"});
 }
 function matching(filter){
  const words=filter.search.trim().toLowerCase();
  return published.filter(a=>
   (filter.category==="all"||a.categoryId===filter.category) &&
   (filter.type==="all"||a.type===filter.type) &&
   (filter.place==="all"||isOnline(a)===(filter.place==="online")) &&
   (filter.price==="all"||Number(a.priceJod||0)===0) &&
   (!filter.hobby||a.hobbyId===filter.hobby) &&
   [a.title,a.organizer,a.type,a.description,a.hobbyName,a.categoryName].some(value=>String(value||"").toLowerCase().includes(words)));
 }
 // Each chosen filter by name, and what removing it changes
 function activeFilters(){
  return [
   chosen.hobby && [hobbyOf(chosen.hobby)?.name||"Hobby",{hobby:null}],
   chosen.category!=="all" && [categoryOf(chosen.category)?.name,{category:"all"}],
   chosen.type!=="all" && [TYPES[chosen.type],{type:"all"}],
   chosen.place!=="all" && [PLACES[chosen.place],{place:"all"}],
   chosen.price!=="all" && ["Free",{price:"all"}],
   chosen.search.trim() && ["“"+chosen.search.trim()+"”",{search:""}]
  ].filter(Boolean);
 }
 function showEmpty(){
  const filters=activeFilters(), hobby=hobbyOf(chosen.hobby);
  // A hobby can have no classes yet, and that is not a failed search.
  if(hobby&&filters.length===1){
   const own=loggedIn?`<a class="hhBtn hhBtnPrimary" href="/Communities/Feed/${encodeURIComponent(hobby.id)}">Visit the community</a>
    <a class="hhBtn hhBtnOutline" href="/Journey/IdeaGenerator?hobby=${encodeURIComponent(hobby.id)}">Get a practice idea</a>`:"";
   box.innerHTML=`<img src="/animation/assets/home/fly-compass.webp" alt=""><h2>No ${escapeHtml(hobby.name)} classes or events right now</h2>
    <p>New ones appear here as soon as they are published. You can still start today.</p>
    <div class="emptyActions">${own}<button class="hhBtn hhBtnOutline" type="button" data-clear>See all classes &amp; events</button></div>`;
   return;
  }
  const helpful=filters.map(([name,change])=>[name,change,matching({...chosen,...change}).length]).filter(item=>item[2]>0);
  box.innerHTML=`<img src="/animation/assets/home/fly-compass.webp" alt=""><h2>${filters.length?"Nothing matches all of these together":"Nothing is open for booking right now"}</h2>
   <p>${helpful.length?"Remove one to see more:":filters.length?"Try other words or clear the filters.":"New classes and events appear here as soon as they are published."}</p>
   <div class="emptyActions">${helpful.map(([name,change,count])=>`<button class="myChip" type="button" data-remove="${Object.keys(change)[0]}"><span aria-hidden="true">×</span> <span>${escapeHtml(name)}</span> <small>shows ${count}</small></button>`).join("")}</div>
   ${filters.length?'<button class="hhBtn hhBtnPrimary" type="button" data-clear>Clear all filters</button>':""}`;
 }
 function render(){
  const list=matching(chosen), hobby=hobbyOf(chosen.hobby);
  grid.innerHTML=list.map(card).join("");
  element("resultsCount").textContent=list.length===1?"1 result":list.length+" results";
  element("resultsTitle").textContent=!loggedIn?"Featured right now":hobby?hobby.name+" classes & events":categoryOf(chosen.category)?.name||"All classes & events";
  element("resultsHead").hidden=!list.length;
  box.hidden=list.length>0;
  if(!list.length)showEmpty();
  const banner=element("onlyHobby");
  banner.hidden=!hobby||!list.length;
  if(hobby){
   element("onlyHobbyName").textContent="Showing "+hobby.name+" only";
   banner.dataset.cloth=cats.find(c=>c.hobbies.includes(hobby)).emoji;
   banner.querySelector("img").src=ActivityMedia.resolveCatalogCover({hobbyId:hobby.id});
  }
  ActivityMedia.bind(document);showIsland();
 }
 // The three lists beside the search
 const lists={type:element("typeFilter"),place:element("placeFilter"),price:element("priceFilter")};
 function renderFilters(){
  element("categoryFilters").innerHTML=[{id:"all",name:"All"},...cats].map(c=>`<button class="myChip" type="button" data-category="${escapeHtml(c.id)}" aria-pressed="${chosen.category===c.id}">${escapeHtml(c.name)}</button>`).join("");
  for(const [name,list] of Object.entries(lists)){list.value=chosen[name];list.classList.toggle("isChosen",chosen[name]!=="all");}
  element("clearFilters").hidden=!loggedIn||!activeFilters().length;
 }
 function change(values){
  chosen={...chosen,...values};
  if(search.value.trim()!==chosen.search.trim())search.value=chosen.search;
  renderFilters();render();
 }
 const find=document.querySelector(".myFind");
 // Visitors see only the few featured ones, so they need no filters.
 find.hidden=!loggedIn;
 if(!loggedIn)element("classesLead").textContent="Open one to see all its details.";
 find.addEventListener("click",event=>{
  const category=event.target.closest("[data-category]")?.dataset.category;
  if(!category)return;
  // Another category means the member no longer wants only one hobby.
  change({category,hobby:null});
  find.querySelector(`[data-category="${CSS.escape(category)}"]`).focus();
 });
 for(const [name,list] of Object.entries(lists))list.addEventListener("change",()=>change({[name]:list.value}));
 element("clearFilters").addEventListener("click",()=>change(nothingChosen));
 element("allHobbies").addEventListener("click",()=>change({hobby:null}));
 search.addEventListener("input",()=>change({search:search.value}));
 box.addEventListener("click",event=>{
  const remove=event.target.closest("[data-remove]")?.dataset.remove;
  if(remove)change({[remove]:nothingChosen[remove]});
  else if(event.target.closest("[data-clear]"))change(nothingChosen);
 });
 renderFilters();render();
})();
