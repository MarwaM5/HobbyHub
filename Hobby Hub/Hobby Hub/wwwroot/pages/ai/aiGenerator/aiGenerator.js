(function(){
  if(!isLoggedIn()){
    window.location.href=buildUrl("ai");
    return;
  }
  document.body.classList.add("hasUserSession");
  mountSharedUi({userApp:true,active:"aiApp",hideHeading:true});

  const form=document.getElementById("aiGeneratorForm");
  const toolsInput=document.getElementById("aiTools");
  const language=document.documentElement.lang==="ar"?"ar":"en";
  // The choices stay in this browser tab, so a reload, another page or the other language does not clear them.
  const choicesKey="hobbyhub.ideas.choices."+form.dataset.memberId;
  let durationPicker=null;
  const hobbySelect=document.getElementById("aiHobby");
  const preview=document.getElementById("aiGenPreviewCanvas");
  const saveButton=document.getElementById("btnSaveIdea");
  const regenerateButton=document.getElementById("btnRegenerateIdea");
  const toast=document.getElementById("aiGenToast");
  const generateButton=document.getElementById("btnGenerateIdeas");
  let busy=false;
  let currentIdea=null;
  let toastTimeout=null;


  function showToast(message){
    toast.textContent=message;toast.classList.add("isVisible");
    clearTimeout(toastTimeout);toastTimeout=setTimeout(()=>toast.classList.remove("isVisible"),2600);
  }
  function getSelected(name){return form.querySelector(`input[name="${name}"]:checked`)?.value||""}
  function updateChoiceStyles(){
    form.querySelectorAll('input[type="radio"]').forEach(input=>{
      const label=input.closest("label");
      if(label)label.classList.toggle("isSelected",input.checked);
    });
  }
  function saveChoices(){
    const duration=getSelected("aiDuration");
    const minutes=duration==="custom"?document.getElementById("aiDurationMinutes").value:duration;
    try { sessionStorage.setItem(choicesKey,JSON.stringify({hobbyId:hobbySelect.value,level:getSelected("level"),plannedMinutes:minutes,tools:toolsInput.value})); } catch { /* generating still works */ }
  }
  function readChoices(){
    try { return JSON.parse(sessionStorage.getItem(choicesKey)); } catch { return null; }
  }
  function showChoices(choices){
    if(choices){
      hobbySelect.value=choices.hobbyId;
      if(hobbySelect.selectedIndex<0)hobbySelect.value="";   // the hobby is no longer in the catalog
      form.querySelectorAll('input[name="level"]').forEach(input=>input.checked=input.value===choices.level);
      toolsInput.value=choices.tools||"";
    }
    const minutes=choices?Number(choices.plannedMinutes)||"":30;
    durationPicker=mountSessionDuration(document.getElementById("aiSessionDuration"),"aiDuration",minutes);
    updateChoiceStyles();
  }
  function showIdea(result){
    currentIdea=result;
    const {idea,hobbyName,level}=result;
    const time=result.plannedMinutes+" minutes";
    const tools=idea.tools||"Everyday materials";
    preview.innerHTML=`
      <div class="aiGenResults">
        <h2>${escapeHtml(idea.title)}</h2>
        <p class="aiGenIdeaMeta"><span class="myTag">${escapeHtml(hobbyName)}</span><span class="myTag">${escapeHtml(level)}</span><span class="myTag">${escapeHtml(time)}</span><span class="myTag">${escapeHtml(idea.place)}</span></p>
        <p class="aiGenResultsDescription">${escapeHtml(idea.description)}</p>
        <ol class="aiGenPlan">
          ${idea.steps.map((step,index)=>`<li style="--i:${index}"><h3>${escapeHtml(step.title)}</h3><p>${escapeHtml(step.instruction)}</p><small>${step.minutes} min</small></li>`).join("")}
        </ol>
        <p class="aiGenTools"><strong>What you will use:</strong> <span>${escapeHtml(tools)}</span></p>
        <p class="aiGenNote">Your time is a session estimate, not a deadline. If you need longer, keep unfinished milestones for your next session.</p>
      </div>`;
  }
  function setBusy(value) {
    busy=value;
    generateButton.disabled=value;
    saveButton.disabled=value || !currentIdea;
    regenerateButton.disabled=value || !currentIdea;
    generateButton.setAttribute("aria-busy",value);
  }

  /* The last idea is kept on the server, so opening the page again shows it without asking the AI. */
  async function readKeptIdea(){
    const response=await fetch("/journey/ideas/current?language="+language,{redirect:"manual"});
    if(!response.ok)throw Error("We could not load your last idea. Reload the page to see it.");
    return response.json();
  }
  async function openKeptIdea(kept){
    if(kept.latest)showIdea(kept.latest);
    setBusy(kept.working);
    if(kept.working){
      // The member left while the AI was writing. Wait for that idea instead of asking for another.
      showToast("Finding a project idea…");
      const before=kept.latest?.ideaId;
      while(kept.working){
        await new Promise(done=>setTimeout(done,2000));
        kept=await readKeptIdea();
      }
      if(!kept.latest || kept.latest.ideaId===before)throw Error("Ideas are temporarily unavailable. Please try again shortly.");
      showIdea(kept.latest);
      showToast("Your little idea is ready. Make it your own!");
    }
    if(currentIdea && currentIdea.language!==language)await translateIdea();
  }
  // The same idea in the language of the page. The server keeps it, so each idea is translated only once.
  async function translateIdea(){
    setBusy(true);
    showToast("Writing your idea in this language…");
    showIdea(await postJourney("/journey/ideas/translate",{ideaId:currentIdea.ideaId,language}));
    showToast("Your idea is ready in this language.");
  }

  async function generateIdea(tryAnother=false) {
    if(busy)return;
    if(!hobbySelect.value){document.getElementById("aiHobbySearch").focus();showToast("Choose a hobby first.");return;}
    const minutes=durationPicker.read();
    if(minutes===null)return;

    const tools=toolsInput.value.trim();
    const level=getSelected("level");
    setBusy(true);
    showToast("Finding a project idea…");
    try {
      const result=await postJourney("/journey/ideas/generate",{
        hobbyId:hobbySelect.value,level,plannedMinutes:minutes,tools,language,
        previousIdea:tryAnother ? currentIdea?.ideaId : null
      });
      showIdea(result);
      showToast("Your little idea is ready. Make it your own!");
      // On a phone the idea is below the form, so bring it into view.
      if(matchMedia("(max-width: 991.98px)").matches)preview.scrollIntoView({block:"start"});
    } catch(error) {
      showToast(error.message);
    } finally {
      setBusy(false);
    }
  }

  form.addEventListener("change",()=>{updateChoiceStyles();saveChoices();});
  form.addEventListener("input",saveChoices);
  form.addEventListener("submit",event=>{event.preventDefault();generateIdea();});
  regenerateButton.addEventListener("click",()=>generateIdea(true));
  saveButton.addEventListener("click",async ()=>{
    if(!currentIdea || busy)return;
    setBusy(true);
    try {
      await postJourney("/journey/ideas/save",{ideaId:currentIdea.ideaId,language:currentIdea.language});
      window.location.href=buildUrl("myJourney");
    } catch(error) {
      showToast(error.message);
      setBusy(false);
    }
  });

  async function openPage(){
    const choices=readChoices();
    if(choices)showChoices(choices);
    generateButton.disabled=true;
    let kept=null;
    try { kept=await readKeptIdea(); } catch(error) { showToast(error.message); }
    // A new tab has no choices of its own, so it starts with the ones behind the last idea.
    if(!choices)showChoices(kept?.latest);
    // A ticket or the classes page opens this form with its hobby chosen.
    const askedHobby=new URLSearchParams(location.search).get("hobby");
    if([...hobbySelect.options].some(option=>option.value&&option.value===askedHobby)){hobbySelect.value=askedHobby;saveChoices();}
    enhanceHobbySelect(hobbySelect);
    try { if(kept)await openKeptIdea(kept); } catch(error) { showToast(error.message); }
    setBusy(false);
  }
  openPage();
})();
