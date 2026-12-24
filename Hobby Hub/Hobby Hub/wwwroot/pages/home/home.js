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
    const picture = realmPictures[category.id];      // تصنيف جديد من الأدمن بدون رسمة: بنعرض الإيموجي تبعه
    return `
      <div class="realm reveal" style="--delay:${index % 2 * 90}ms">
        <a class="catCard ${tintClass}${customTint ? " catalogCustomTint" : ""}" id="${escapeHtml(category.id)}Card" data-category-id="${escapeHtml(category.id)}"${customTint}
           href="${buildUrl("category", "?c=" + encodeURIComponent(category.id))}">
          ${picture ? `<img class="catCardPicture" src="${homePicture("realm-" + picture)}" alt="" width="1200" height="800" loading="lazy" decoding="async">`
            : `<span class="catCardEmoji" aria-hidden="true">${escapeHtml(category.emoji || "✦")}</span>`}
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
  // شكل البطاقة بيحكي النوع: الدورة دفتر، والفعالية تذكرة، والتدريب ختم (الأشكال بـ home.css)
  const types = ["Class", "Event", "Training"].filter(type => activityList.some(activity => activity.type === type));
  const filters = types.length < 2 ? "" : `
      <div class="featFilters" role="group" aria-label="Show activities by type">
        ${["All", ...types].map(type => `<button type="button" data-feat-filter="${type}" aria-pressed="${type === "All"}">${type}</button>`).join("")}
      </div>`;
  grid.innerHTML = filters + activityList.map((activity, index) => `
      <div class="featStop reveal" data-feat-type="${escapeHtml(activity.type)}" style="--delay:${index % 3 * 90}ms">
        <a class="featCard" id="${activity.id}Card" data-activity-id="${activity.id}" data-activity-type="${escapeHtml(String(activity.type || "Class").toLowerCase())}"
           href="${buildUrl("activity", "?id=" + encodeURIComponent(activity.id))}">
          <span class="featStage">
            <span class="featShape">
              <span class="featPhoto"><img class="featCardCover" src="${escapeHtml(ActivityMedia.resolve(activity))}" alt="" width="1536" height="1024" loading="lazy" decoding="async"></span>
              <span class="featType">${escapeHtml(activity.type)}</span>
            </span>
          </span>
          <span class="featCardTitle">${escapeHtml(activity.title)}</span>
          <span class="featCardRow">
            <span class="featCardMeta">${formatPrice(activity.priceJod)}</span>
            <span class="featCardView">View</span>
          </span>
        </a>
      </div>`).join("");
  grid.querySelectorAll("[data-feat-filter]").forEach(button => button.addEventListener("click", () => {
    const chosen = button.dataset.featFilter;
    grid.querySelectorAll("[data-feat-filter]").forEach(other => other.setAttribute("aria-pressed", String(other === button)));
    grid.querySelectorAll(".featStop").forEach(stop => {
      stop.hidden = chosen !== "All" && stop.dataset.featType !== chosen;
      if (!stop.hidden) stop.classList.add("isVisible");
    });
  }));
  ActivityMedia.bind(grid);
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
