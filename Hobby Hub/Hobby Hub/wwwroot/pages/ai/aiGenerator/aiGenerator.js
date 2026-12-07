(function(){
  if(!isLoggedIn()){
    window.location.href=buildUrl("ai");
    return;
  }
  document.body.classList.add("hasUserSession");
  mountSharedUi({userApp:true,active:"aiApp",title:"AI Generator",subtitle:"Turn your hobby into a doable idea."});

  const durationPicker=mountSessionDuration(document.getElementById("aiSessionDuration"),"aiDuration");
  const form=document.getElementById("aiGeneratorForm");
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
  function renderIdea(idea,inputs){
    const hobbyName=inputs.hobbyName;
    const tools=inputs.tools||"Everyday materials";
    preview.innerHTML=`
      <div class="aiGenResults">
        <div class="aiGenResultsHead"><span class="aiGenResultsEmoji" aria-hidden="true">${escapeHtml(inputs.emoji || "✦")}</span><div><small>YOUR GENERATED IDEA</small><h4>${escapeHtml(idea.title)}</h4><p>${escapeHtml(hobbyName)} · ${escapeHtml(inputs.level)}</p></div></div>
        <p class="aiGenResultsDescription">${escapeHtml(idea.description)}</p>
        <div class="aiGenPlan"><p class="aiGenEyebrow">YOUR LITTLE PLAN</p>
          ${idea.steps.map((step,index)=>`<div class="aiGenIdeaStep"><span>${index+1}</span><div><h5>${escapeHtml(step.title)}</h5><p>${escapeHtml(step.instruction)} · ${step.minutes} min</p></div></div>`).join("")}
        </div>
        <p class="aiGenResultsDescription">Your time is a session estimate, not a deadline. If you need longer, keep unfinished milestones for your next session.</p><div class="aiGenIdeaMeta"><span>⏱ ${escapeHtml(inputs.time)}</span><span>⌂ ${escapeHtml(idea.place)}</span><span>🧰 ${escapeHtml(tools)}</span></div>
      </div>`;
  }
  function setBusy(value) {
    busy=value;
    generateButton.disabled=value;
    saveButton.disabled=value || !currentIdea;
    regenerateButton.disabled=value || !currentIdea;
  }

  async function generateIdea(tryAnother=false) {
    if(busy)return;
    if(!hobbySelect.value){document.getElementById("aiHobbySearch").focus();showToast("Choose a hobby first.");return;}
    const minutes=durationPicker.read();
    if(minutes===null)return;

    const tools=document.getElementById("aiTools").value.trim();
    const level=getSelected("level");
    setBusy(true);
    generateButton.setAttribute("aria-busy","true");
    showToast("Finding a project idea…");
    try {
      const result=await postJourney("/journey/ideas/generate",{
        hobbyId:hobbySelect.value,level,plannedMinutes:minutes,tools,
        previousIdea:tryAnother ? currentIdea?.ideaId : null
      });
      currentIdea=result;
      renderIdea(result.idea,{
        hobbyName:result.hobbyName,emoji:result.emoji,level,time:minutes+" minutes",tools
      });
      showToast("Your little idea is ready. Make it your own!");
    } catch(error) {
      showToast(error.message);
    } finally {
      generateButton.removeAttribute("aria-busy");
      setBusy(false);
    }
  }

  form.addEventListener("change",updateChoiceStyles);
  form.addEventListener("submit",event=>{event.preventDefault();generateIdea();});
  regenerateButton.addEventListener("click",()=>generateIdea(true));
  saveButton.addEventListener("click",async ()=>{
    if(!currentIdea || busy)return;
    setBusy(true);
    try {
      await postJourney("/journey/ideas/save",{ideaId:currentIdea.ideaId});
      window.location.href=buildUrl("myJourney","?u=1");
    } catch(error) {
      showToast(error.message);
      setBusy(false);
    }
  });
  enhanceHobbySelect(hobbySelect);
  updateChoiceStyles();
})();
