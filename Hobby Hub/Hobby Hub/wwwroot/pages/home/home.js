/* home.js | سكريبت صفحة الهوم فقط.
   كل دالة إلها شغلة وحدة: بتجيب بيانات من dataService وبتعرضها بالصفحة. */

// كل تصنيف إله رسمة، وكل خطوة إلها طارة تطريز حيّة (animation/home/stitch-scenes.js)
const realmPictures = { creative: "pottery", musicDance: "oud", outdoorAdventure: "camping", sportsFitness: "cycling", foodHome: "bakingdesserts", gamesMind: "chess" };
const stepScenes = { stepDiscover: "discover", stepLearn: "learn", stepConnect: "connect", stepGrow: "grow" };
const homePicture = (name) => getRoot() + "animation/assets/home/" + name + ".webp";

function renderCategories() {
  const categoryList = JSON.parse(document.getElementById("homeCatalog").textContent);
  const grid = document.getElementById("categoryGrid");
  const tintClasses = { "#FBE3DA": "tintPink", "#FCE9D9": "tintOrange", "#E6EEE2": "tintGreen" };

  if (!categoryList.length) {
    grid.innerHTML = '<p class="hhSectionSub">No categories are available right now.</p>';
    return;
  }

  grid.innerHTML = categoryList.map((category, index) => {
    const tint = category.tintColor.toUpperCase();
    const tintClass = tintClasses[tint] || "tintPink";
    const customTint = !tintClasses[tint] && /^#[0-9A-F]{6}$/.test(tint)
      ? ` style="--catalog-category-tint:${tint}"`
      : "";
    const hobbyPreview = category.hobbies.slice(0, 3).map((hobby) => escapeHtml(hobby.name)).join(" • ");  // أول 3 هوايات
    // The picture the administrator chose comes first, then the category's own picture
    const picture = realmPictures[category.emoji] || realmPictures[category.id] || realmPictures.creative;
    return `
      <div class="realm reveal" style="--delay:${index % 2 * 90}ms">
        <a class="catCard ${tintClass}${customTint ? " catalogCustomTint" : ""}" id="${escapeHtml(category.id)}Card" data-category-id="${escapeHtml(category.id)}"${customTint}
           href="${buildUrl("category", "/" + encodeURIComponent(category.id))}">
          <img class="catCardPicture" src="${homePicture("realm-" + picture)}" alt="" width="1200" height="800" loading="lazy" decoding="async">
          <span class="catCardCloth">
            <h3 class="catCardName">${escapeHtml(category.name)}</h3>
            <span class="catCardHobbies">${hobbyPreview}</span>
            <span class="catCardLink">Explore category <span class="catCardArrow">→</span></span>
          </span>
        </a>
      </div>`;
  }).join("");
}

async function renderSteps() {
  const stepList = await getHowSteps();
  document.getElementById("stepsGrid").innerHTML = stepList.map((step) => `
      <div class="stepStop">
        <a class="stepCard" id="${step.id}Card" href="${buildUrl(step.route === "groups" ? "groupsIntro" : step.route)}">
          <span class="stepHoop" aria-hidden="true"><canvas data-scene="${stepScenes[step.id]}" width="608" height="608"></canvas></span>
          <span class="stepCardWords">
            <span class="stepCardNum">${step.num}</span>
            <h3 class="stepCardTitle">${escapeHtml(step.title)} <span class="stepCardArrow" aria-hidden="true">→</span></h3>
            <p class="stepCardText">${escapeHtml(step.text)}</p>
          </span>
        </a>
      </div>`).join("");
}

function renderFeatured() {
  const activityList = JSON.parse(document.getElementById("homeFeatured").textContent);
  const grid = document.getElementById("featuredGrid");
  if (!activityList.length) {
    // الزائر بيروح لصفحة التعريف، والعضو لقائمة الكلاسات جوّا الموقع
    grid.innerHTML = `
      <div class="featEmpty">
        <p>Nothing is featured right now. Browse the full list to see what is open.</p>
        <a class="hhBtn hhBtnOutline" href="${buildUrl(isMember() ? "classesBrowse" : "classes")}">Browse all classes</a>
      </div>`;
    return;
  }
  // تلفريك فوق التلال: كل نشاط كبينة معلّقة على الحبل، ولون الكبينة بيحكي النوع (الشكل بـ home.css)
  const types = ["Class", "Event", "Training"].filter(type => activityList.some(activity => activity.type === type));
  const filters = types.length < 2 ? "" : `
      <div class="featFilters" role="group" aria-label="Show activities by type">
        ${["All", ...types].map(type => `<button type="button" data-feat-filter="${type}" aria-pressed="${type === "All"}">${type}</button>`).join("")}
      </div>`;
  grid.innerHTML = filters + `
      <div class="ropeWay">
        <span class="ropePylon"></span><span class="ropePylon isLast"></span>
        <button class="ropeMove" type="button" data-rope-move="-1" aria-label="Previous activities"><span aria-hidden="true">←</span></button>
        <div class="ropeLine">${activityList.map(renderCabin).join("")}</div>
        <button class="ropeMove isNext" type="button" data-rope-move="1" aria-label="Next activities"><span aria-hidden="true">→</span></button>
      </div>`;
  startRopeWay(grid);
  ActivityMedia.bind(grid);
}

function renderCabin(activity, index) {
  const type = String(activity.type || "Class");
  return `
      <div class="featStop" data-feat-type="${escapeHtml(type)}" style="--place:${index}">
        <a class="featCard" id="${activity.id}Card" data-activity-id="${activity.id}" data-activity-type="${escapeHtml(type.toLowerCase())}"
           href="${activityUrl(activity.id)}">
          <span class="cabin">
            <span class="cabinArm" aria-hidden="true"></span>
            <span class="cabinBody">
              <span class="featPhoto"><img class="featCardCover" src="${escapeHtml(ActivityMedia.resolve(activity))}" alt="" width="1536" height="1024" loading="lazy" decoding="async"></span>
              <span class="cabinWords">
                <span class="featType">${escapeHtml(type)}</span>
                <span class="featCardTitle">${escapeHtml(activity.title)}</span>
                <span class="featCardWhen">${ActivityMedia.when(activity.nextStartsAt)}</span>
                <span class="featCardRow">
                  <span class="featCardMeta"><span>${formatPrice(activity.priceJod)}</span><small>${activity.seats <= 0 ? "Sold out" : activity.seats === 1 ? "1 spot left" : activity.seats + " spots left"}</small></span>
                  <span class="featCardView">View</span>
                </span>
              </span>
            </span>
          </span>
        </a>
      </div>`;
}

// الكبائن بتمشي على الحبل لحالها، وبتوقف لما الماوس يكون عليها
function startRopeWay(grid) {
  const way = grid.querySelector(".ropeWay"), line = grid.querySelector(".ropeLine");
  const stops = [...line.querySelectorAll(".featStop")];
  const calm = matchMedia("(prefers-reduced-motion: reduce)");
  const direction = document.documentElement.dir === "rtl" ? 1 : -1;     // بالعربي بتمشي لليمين
  const speed = 45;                                                      // بكسل بالثانية
  let shown = stops, gap = 0, circle = 0, moved = 0, push = 0, now = 0, last = 0;
  let onScreen = false, resting = false, drag = null, dragged = false;

  // كل كبينة إلها مكان على دائرة أطول من الشاشة: بتطلع من طرف وبترجع من الطرف الثاني بدون ما تتكرر
  function place() {
    shown.forEach((stop, index) => {
      const width = stop.offsetWidth;
      const at = shown.length === 1 ? (line.clientWidth - width) / 2
        : (((index * gap + moved) % circle) + circle) % circle - width;
      stop.style.transform = `translateX(${direction === 1 ? line.clientWidth - width - at : at}px)`;
    });
  }
  function measure() {
    const width = shown[0].offsetWidth;
    circle = Math.max(shown.length * width, line.clientWidth + width);
    gap = circle / shown.length;
    place();
  }
  function frame(time) {
    const seconds = Math.min(time - last, 60) / 1000;
    last = time;
    if (!onScreen) return;
    // السرعة بتنزل وبتطلع بهدوء، وكبسة السهم بتضيف مسافة كبينة
    const wanted = resting || drag || calm.matches || shown.length === 1 ? 0 : speed;
    now += (wanted - now) * Math.min(1, seconds * 7);
    const step = calm.matches ? push : push * Math.min(1, seconds * 6);
    push -= step;
    moved -= now * seconds + step;
    place();
    requestAnimationFrame(frame);
  }

  grid.querySelectorAll("[data-rope-move]").forEach(button =>
    button.addEventListener("click", () => push += Number(button.dataset.ropeMove) * gap));

  way.addEventListener("pointerenter", event => resting = event.pointerType === "mouse");
  way.addEventListener("pointerleave", () => resting = way.contains(document.activeElement) && document.activeElement.matches(":focus-visible"));
  // بالكيبورد: الكبينة المختارة بتيجي لنص الشاشة وبتوقف
  way.addEventListener("focusin", event => {
    if (!event.target.matches(":focus-visible")) return;
    resting = true;
    const stop = event.target.closest(".featStop");
    if (!stop || shown.length === 1) return;
    line.scrollLeft = 0;
    moved = (line.clientWidth + stop.offsetWidth) / 2 - shown.indexOf(stop) * gap;
    push = 0;
    place();
  });
  way.addEventListener("focusout", () => resting = way.matches(":hover"));

  // سحب بالإصبع أو بالماوس
  line.addEventListener("dragstart", event => event.preventDefault());
  line.addEventListener("pointerdown", event => { drag = { x: event.clientX, from: moved }; dragged = false; push = 0; });
  addEventListener("pointermove", event => {
    if (!drag || shown.length === 1) return;
    const distance = event.clientX - drag.x;
    if (Math.abs(distance) > 8) dragged = true;
    if (dragged) moved = drag.from - direction * distance;
  });
  ["pointerup", "pointercancel"].forEach(name => addEventListener(name, () => drag = null));
  line.addEventListener("click", event => { if (dragged) event.preventDefault(); dragged = false; }, true);

  grid.querySelectorAll("[data-feat-filter]").forEach(button => button.addEventListener("click", () => {
    const chosen = button.dataset.featFilter;
    grid.querySelectorAll("[data-feat-filter]").forEach(other => other.setAttribute("aria-pressed", String(other === button)));
    stops.forEach(stop => stop.hidden = chosen !== "All" && stop.dataset.featType !== chosen);
    shown = stops.filter(stop => !stop.hidden);
    start();
  }));

  // أول كبينة بتبدأ من طرف الشاشة، والأسهم بتظهر إذا في أكثر من كبينة
  function start() {
    measure();
    moved = shown[0].offsetWidth * 1.15;
    push = 0;
    grid.querySelectorAll("[data-rope-move]").forEach(button => button.hidden = shown.length === 1);
    place();
  }
  start();
  new ResizeObserver(measure).observe(line);
  new IntersectionObserver(([entry]) => {
    const arrived = entry.isIntersecting && !onScreen;
    onScreen = entry.isIntersecting;                       // ما في حركة وهي برّا الشاشة
    grid.classList.toggle("isMoving", onScreen);
    if (arrived) { last = performance.now(); requestAnimationFrame(frame); }
  }, { threshold: 0.05 }).observe(line);
}

// Bootstrap accordion: سؤال واحد مفتوح بكل مرة، والأول مفتوح من البداية
async function renderFaq() {
  const faqList = await getFaqs();
  document.getElementById("faqAccordion").innerHTML = faqList.map((faq, index) => {
    const isOpen = index === 0;
    return `
      <div class="accordion-item">
        <h3 class="accordion-header">
          <button class="accordion-button ${isOpen ? "" : "collapsed"}" type="button" id="${faq.id}Button"
                  data-bs-toggle="collapse" data-bs-target="#${faq.id}Answer"
                  aria-expanded="${isOpen}" aria-controls="${faq.id}Answer">${escapeHtml(faq.question)}</button>
        </h3>
        <div id="${faq.id}Answer" class="accordion-collapse collapse ${isOpen ? "show" : ""}" data-bs-parent="#faqAccordion">
          <div class="accordion-body">${escapeHtml(faq.answer)}</div>
        </div>
      </div>`;
  }).join("");
}

// تشغيل الصفحة: أول شي الأجزاء المشتركة، وبعدين المحتوى، وأخيراً الحركات والروابط
async function initHome() {
  mountSharedUi({ active: null });                                  // الهوم ما إلها زر نشط بالـ navbar
  await Promise.all([renderCategories(), renderSteps(), renderFeatured(), renderFaq()]);
  applyRoutes(document);                                            // روابط data-route (زر الكويز مثلاً)
  // زر الكويز رابط عادي: السيرفر بيطلب تسجيل الدخول، وبعده بيرجّع الشخص للكويز
  initReveal();                                                     // حركة الظهور عند النزول
  document.dispatchEvent(new Event("hh:home-ready")); // Decorate the completed page without changing its data flow.
}

initHome();

/* Approved active campaigns only; no empty advertising placeholders. */
document.addEventListener('DOMContentLoaded',async()=>{
 for(const placement of ['home-banner','home-premium','home-featured']){
  const campaigns=await getVisibleCampaigns(placement);if(!campaigns.length)continue;
  const section=document.createElement('section');section.className='hhContainer hhSponsoredSection';section.setAttribute('aria-label','Sponsored');
  section.innerHTML=campaigns.map(c=>`<a class="hhSponsoredCard" href="${escapeHtml(c.destinationUrl)}" target="_blank" rel="noopener noreferrer"><img src="${escapeHtml(ActivityMedia.resolve({imageUrl:c.imageUrl}))}" alt="${escapeHtml(c.name)}"><span><small>Sponsored</small><strong>${escapeHtml(c.name)}</strong></span></a>`).join('');
  const target=document.getElementById('featuredGrid')?.closest('section');if(target)target.before(section);
 }
});
