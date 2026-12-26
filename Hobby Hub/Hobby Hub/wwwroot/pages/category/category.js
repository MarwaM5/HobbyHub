/* Category template: the address (/Category/creative) selects which category to display. */
const categoryContent = {
  creative: {
    description: "Make room for imagination. Try something with your hands, find your style, and let small ideas become something wonderful.",
    note: "Make time to make", collection: "The creative collection",
    intro: "From first sketches to handmade treasures, creative hobbies give your ideas a place to land.",
  },
  musicDance: {
    description: "Find your rhythm, learn a melody or move to the beat. There’s more than one way to make music part of your life.",
    note: "Follow the feeling", collection: "The music & movement collection",
    intro: "Whether you love the sound of strings or the energy of a dance floor, start with what moves you.",
  },
  outdoorAdventure: {
    description: "Trade the usual view for a new horizon. Find fresh air, small adventures and new ways to explore the world around you.",
    note: "Step outside", collection: "The outdoor & adventure collection",
    intro: "From easy rides to bigger adventures, there’s a way to explore that fits your pace.",
  },
  sportsFitness: {
    description: "Move in a way that feels good to you. Build a skill, find your pace and celebrate progress one session at a time.",
    note: "Progress over perfect", collection: "The sports & fitness collection",
    intro: "Find an activity that brings you energy, whether you love friendly competition or moving just for you.",
  },
  foodHome: {
    description: "Make everyday moments a little more delicious and green. Learn a recipe, try a new brew or grow something of your own.",
    note: "Good things grow", collection: "The food & home collection",
    intro: "Find joy in small rituals, homemade favourites and the satisfaction of making something yourself.",
  },
  gamesMind: {
    description: "Slow down, think sideways or get everyone around the table. Explore hobbies that keep your mind curious and your time well spent.",
    note: "Stay curious", collection: "The games & mind collection",
    intro: "From quiet reading time to friendly strategy, choose the kind of mental reset you’re craving.",
  }
};

const hobbyVisuals = {
  drawing: ["✏️", "Sketch & shade"], calligraphy: ["✒️", "Letters with flow"], photography: ["📷", "Catch the light"], pottery: ["🏺", "Shape something"], crochet: ["🧶", "Loop by loop"], tatreez: ["🪡", "Stitch a story"], accessoriesHandicrafts: ["🪡", "Make it yours"],
  guitar: ["🎸", "Find your sound"], oud: ["🪕", "Strings & stories"], singing: ["🎤", "Use your voice"], piano: ["🎹", "Keys to explore"], dabke: ["🕺", "Move together"], modernDance: ["💃", "Move your way"],
  hiking: ["🥾", "Take the trail"], camping: ["⛺", "Sleep under stars"], snorkeling: ["🤿", "Look beneath"], windsurfing: ["🏄", "Catch the wind"], cycling: ["🚲", "Find a new route"],
  football: ["⚽", "Play together"], running: ["👟", "Find your pace"], swimming: ["🏊", "Make a splash"], tennis: ["🎾", "Serve & rally"], padel: ["🏓", "Try the rally"],
  cooking: ["🍳", "Make something tasty"], bakingDesserts: ["🥐", "A little sweetness"], homeGardening: ["🪴", "Grow something"], coffeeBrewing: ["☕", "Brew your ritual"],
  chess: ["♟️", "Think ahead"], tawleh: ["🎲", "Luck meets strategy"], reading: ["📚", "Get lost in a story"], groupBoardGames: ["🎲", "Game night awaits"]
};

function categoryTags(id, categoryId) {
  const tags = {
    creative: ["Indoor", "Solo", "Low cost"], musicDance: ["Indoor / Outdoor", "Solo or group", "Any level"], outdoorAdventure: ["Outdoor", "Solo or group", "Explore"], sportsFitness: ["Active", "Solo or group", "All levels"], foodHome: ["At home", "Relaxed", "Hands-on"], gamesMind: ["Indoor", "Calm or social", "Curious minds"]
  };
  return tags[categoryId] || ["Try something new", "Your own pace"];
}

// Hobbies that have a painting in animation/assets/hobbies. A hobby added later shows its emoji on cloth.
const paintedHobbies = Object.keys(hobbyVisuals);

function renderHobbyCard(hobby, index, categoryId) {
  const visual = hobbyVisuals[hobby.id] || [hobby.emoji || "✦", hobby.definition];
  const tags = categoryTags(hobby.id, categoryId);
  // Members go straight to the classes of this hobby. Guests read the introduction first.
  const classesUrl = isMember()
    ? buildUrl("classesBrowse", "?hobby=" + encodeURIComponent(hobby.id))
    : buildUrl("classes", "?hobby=" + encodeURIComponent(hobby.id));
  const communityUrl = isMember()
    ? buildUrl("communityFeed", "?id=" + encodeURIComponent(hobby.id))
    : buildUrl("groupsIntro");
  const picture = paintedHobbies.includes(hobby.id)
    ? `<img src="${getRoot()}animation/assets/hobbies/${hobby.id.toLowerCase()}.webp" alt="" width="900" height="600" loading="lazy" decoding="async">`
    : `<span class="hobbyEmoji" aria-hidden="true">${escapeHtml(visual[0])}</span>`;
  return `<article class="hobbyCard reveal" style="--delay:${(index % 3) * 90}ms">
    <div class="hobbyPicture">${picture}</div>
    <div class="hobbyCloth">
      <h3>${escapeHtml(hobby.name)}</h3>
      <p class="hobbyCardDescription">${escapeHtml(visual[1])}</p>
      <p class="hobbyTags">${tags.map(tag => escapeHtml(tag)).join(" • ")}</p>
      <div class="hobbyCardActions">
        <a class="hobbyActionPrimary" href="${classesUrl}" aria-label="See classes for ${escapeHtml(hobby.name)}">See classes</a>
        <a class="hobbyActionSecondary" href="${communityUrl}" aria-label="Explore the ${escapeHtml(hobby.name)} community">Community</a>
      </div>
    </div>
  </article>`;
}

function initCategoryPage() {
  mountSharedUi({ active: null });
  const category = JSON.parse(document.getElementById("categoryCatalog").textContent);
  const hobbyGrid = document.getElementById("hobbyGrid");

  if (!category) {
    document.getElementById("categoryDescription").textContent = "Choose another category to keep exploring.";
    document.querySelector(".categoryStats").hidden = true;
    document.querySelector(".categoryHeroButton").hidden = true;
    document.querySelector(".categoryNote").hidden = true;
    document.getElementById("hobbyCollection").hidden = true;
    initReveal();
    return;
  }

  const content = categoryContent[category.id] || {
    description: "Explore the hobbies in this category.",
    note: "Start small",
    collection: category.name, intro: "See what sparks your curiosity."
  };
  document.title = `${category.name} Hobbies | HobbyHub`;
  document.getElementById("categoryDescription").textContent = content.description;
  document.getElementById("hobbyCount").textContent = category.hobbies.length;
  document.getElementById("artNoteTitle").textContent = content.note;
  document.getElementById("collectionBadge").textContent = content.collection;
  document.getElementById("collectionIntro").textContent = content.intro;
  hobbyGrid.innerHTML = category.hobbies.length
    ? category.hobbies.map((hobby, index) => renderHobbyCard(hobby, index, category.id)).join("")
    : '<p class="hobbyNone">No hobbies are available in this category yet.</p>';
  document.getElementById("categoryDeck").innerHTML = category.hobbies.filter(hobby => paintedHobbies.includes(hobby.id))
    .map(hobby => `<figure><img src="${getRoot()}animation/assets/hobbies/${hobby.id.toLowerCase()}.webp" alt="" width="900" height="600"><figcaption>${escapeHtml(hobby.name)}</figcaption></figure>`).join("");
  document.dispatchEvent(new Event("hh:deck-ready"));
  // Rows stay full: 4 or 7 hobbies start with rows of two, 5 starts with one row of two.
  const wideCards = { 1: 4, 2: 2, 0: 0 }[category.hobbies.length % 3];
  [...hobbyGrid.querySelectorAll(".hobbyCard")].slice(0, wideCards).forEach(card => card.classList.add("isWide"));
  initReveal();
  applyRoutes(document);
}

document.addEventListener("DOMContentLoaded", initCategoryPage);
