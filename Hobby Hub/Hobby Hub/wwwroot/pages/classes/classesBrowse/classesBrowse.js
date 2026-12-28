/* Classes & Events listing — renders from the SQL catalog. */
(function(){
 const loggedIn=isMember();document.body.classList.toggle("hasUserSession",loggedIn);
 if(!loggedIn){const shell=document.querySelector(".hhUserApp"),main=document.querySelector(".hhUserMain");if(shell)shell.classList.remove("hhUserApp");if(main)main.classList.remove("hhUserMain");const head=document.getElementById("hhUserHeaderSlot");if(head)head.remove();}
 mountSharedUi({userApp:loggedIn,active:loggedIn?"classesBrowse":"classes",hideHeading:true});
 const grid=document.getElementById("activityGrid"), search=document.getElementById("activitySearch"), filters=document.getElementById("categoryFilters");
 let selected="all";
 let initialHobby=new URLSearchParams(location.search).get("hobby");
 const catalog = JSON.parse(document.getElementById("browseCatalog").textContent);
 const published = catalog.activities;
 const cats = catalog.categories;
 // The quiz opens this page with one hobby, so the title and the category say what is shown.
 const hobbyName=()=>cats.flatMap(c=>c.hobbies).find(h=>h.id===initialHobby)?.name;
 function card(a,index){
  const spots=Math.max(0,Number(a.seats||0)), price=Number(a.priceJod||0);
  const online=String(a.delivery||"").toLowerCase().startsWith("online");
  const sessions=a.sessionCount ? a.sessionCount+(a.sessionCount===1?" session":" sessions") : "Schedule to be confirmed";
  return `<article class="classCard myPanel ${spots===0?"isFull":""}" style="--i:${index}" data-activity-id="${escapeHtml(a.id)}">
   <div class="classPicture"><img class="featCardCover" src="${escapeHtml(ActivityMedia.resolveCatalogCover(a))}" alt="" loading="lazy">${spots===0?'<b>Sold out</b>':""}</div>
   <div class="classWords">
    <p class="classKind"><span>${escapeHtml(a.type||"Class")}</span><span>${online?"Online":"In person"}</span></p>
    <h3>${escapeHtml(a.title)}</h3>
    <p class="classHost">${escapeHtml(a.organizer||"HobbyHub partner")}</p>
    <p class="classFacts"><span>${escapeHtml(a.level||"All levels")}</span><span>${sessions}</span></p>
    <div class="classFoot"><p><strong>${formatPrice(price)}</strong>${spots>0?`<span class="${spots<=3?"isFew":""}">${spots===1?"1 spot left":spots+" spots left"}</span>`:""}</p>
     <a class="hhBtn hhBtnOutline" href="${activityUrl(a.id)}" data-activity-id="${escapeHtml(a.id)}">View</a></div>
   </div>
  </article>`;
 }
 // The island in the sky belongs to the open category
 const island=document.getElementById("classesIsland");
 function showIsland(){
  const known=["creative","musicDance","outdoorAdventure","sportsFitness","foodHome","gamesMind"];
  const chosen=cats.find(c=>c.id===selected)?.emoji;
  const name=known.includes(chosen)?chosen:known.includes(selected)?selected:selected==="all"?"musicDance":"creative";
  const path="/animation/assets/home/island-"+name+".webp";
  if(island.getAttribute("src")===path)return;
  island.src=path;
  island.animate?.([{opacity:0,scale:.8},{opacity:1,scale:1}],{duration:matchMedia("(prefers-reduced-motion: reduce)").matches?0:500,easing:"cubic-bezier(.22,.8,.3,1)"});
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
  grid.innerHTML=list.map(card).join("");document.getElementById("resultsCount").textContent=`${list.length} ${list.length===1?'experience':'experiences'}`;document.getElementById("resultsTitle").textContent=hobbyName()?"Classes for "+hobbyName():selected==="all"?"Explore all experiences":(cats.find(c=>c.id===selected)?.name||"Explore experiences");showEmpty(!list.length);ActivityMedia.bind(grid);showIsland();
 }
 // One hobby can have no classes yet, and that is not a failed search.
 function showEmpty(empty){
  const box=document.getElementById("activityEmpty"), noClasses=!!initialHobby&&!search.value.trim();
  box.hidden=!empty;
  box.querySelector("h2").textContent=noClasses?"No classes in this hobby right now":"No experiences found";
  box.querySelector("p").textContent=noClasses?"New classes are added often. You can look at the other classes meanwhile.":"Try another search or clear the selected category.";
  document.getElementById("clearFilters").textContent=noClasses?"See all classes":"Clear filters";
 }
 function renderFilters(){filters.innerHTML=[{id:"all",name:"All",emoji:"✦"},...cats].map(c=>`<button class="myChip" type="button" data-category="${escapeHtml(c.id)}" aria-pressed="${selected===c.id}">${escapeHtml(c.name)}</button>`).join("");}
 filters.addEventListener("click",e=>{const b=e.target.closest("[data-category]");if(!b)return;selected=b.dataset.category;initialHobby=null;renderFilters();render();});
 search.addEventListener("input",render);document.getElementById("clearFilters").addEventListener("click",()=>{selected="all";initialHobby=null;search.value="";renderFilters();render();});
 renderFilters();render();
})();
