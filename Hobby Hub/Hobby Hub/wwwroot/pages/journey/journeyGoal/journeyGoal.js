let activeJourneyGoal;

function renderGoalDetail(){
 document.getElementById("goalHobbyEyebrow").textContent=activeJourneyGoal.hobby;
 document.getElementById("goalTitle").textContent=activeJourneyGoal.title;document.getElementById("goalDescription").textContent=activeJourneyGoal.description;
 renderGoalMilestones();renderGoalNotes();
}
function updateGoalProgress(){
 const done=activeJourneyGoal.milestones.filter(m=>m.done).length;const total=activeJourneyGoal.milestones.length;const progress=total ? Math.round(done / total * 100) : 0;
 document.getElementById("goalProgressValue").textContent=progress+"%";
 // The tree in the sky grows with the progress.
 document.getElementById("goalProgressCircle").style.scale=.55+progress*.0045;
 document.getElementById("goalMilestoneCount").textContent=done+" of "+total;
 // The first unfinished step is the next one, and its hoop is larger.
 const next=document.querySelector(".jdMilestone:not(.isDone)");
 document.querySelectorAll(".jdMilestone").forEach(step=>step.classList.toggle("isNext",step===next));
}
function renderGoalMilestones(){
 document.getElementById("goalMilestones").innerHTML=activeJourneyGoal.milestones.map((m,index)=>`<label class="jdMilestone ${m.done?"isDone":""}" for="milestone-${m.id}"><input id="milestone-${m.id}" type="checkbox" data-milestone-id="${m.id}" ${m.done?"checked":""}><span class="hoop" aria-hidden="true"><span><b>${index+1}</b><i data-stitch="star"></i></span></span><span class="jdStep"><strong dir="auto">${escapeHtml(m.text)}</strong>${m.description ? `<small dir="auto">${escapeHtml(m.description)}</small>` : ""}</span></label>`).join("");
 updateGoalProgress();
 window.StitchPicture?.mount(document.getElementById("goalMilestones"));
 document.querySelectorAll("#goalMilestones input").forEach(input => input.addEventListener("change", saveMilestone));
}
function renderGoalNotes(){
 const notes=document.getElementById("goalNotes");notes.innerHTML=activeJourneyGoal.notes.length?activeJourneyGoal.notes.map(note=>`<article class="jdNote"><p>${escapeHtml(note.body)}</p><time>${escapeHtml(formatNoteDate(note.createdAt))}</time></article>`).join(""):'<p class="jdEmptyNote">Your practice notes will appear here.</p>';
}
function initJourneyGoal(){
 if(!isLoggedIn()){window.location.href=buildUrl("login");return;}
 mountSharedUi({userApp:true,active:"journeyApp",hideHeading:true});
 applyRoutes(document);
 const data=document.getElementById("journeyGoalData");
 if(!data)return;
 activeJourneyGoal=JSON.parse(data.textContent);
 renderGoalDetail();
 mountGoalSession(document.getElementById("goalSessionPanel"),activeJourneyGoal);
 const planForm = document.getElementById("goalPlanForm");
 document.getElementById("editGoalPlan").addEventListener("click", () => openGoalPlan(planForm));
 document.getElementById("addGoalPlanStep").addEventListener("click", () => {
   if (planForm.querySelector("#addGoalPlanStep").disabled) return;
   appendPlanField(planForm).focus();
   updatePlanControls(planForm);
 });
 document.getElementById("cancelGoalPlan").addEventListener("click", () => planForm.hidden = true);
 planForm.addEventListener("submit", savePlan);
 document.getElementById("goalNoteForm").addEventListener("submit", saveNote);
}
initJourneyGoal();

function formatNoteDate(value) {
  const amman = { dateStyle: "medium", timeStyle: "short", timeZone: "Asia/Amman" };
  return new Intl.DateTimeFormat("en-GB", amman).format(new Date(value.replace(/Z?$/, "Z")));
}

function goalEndpoint(action) {
  return "/journey/goals/" + activeJourneyGoal.id + "/" + action;
}

function showGoalError(error) {
  const alert = document.getElementById("goalSaveError");
  alert.textContent = error?.message || "";
  alert.hidden = !error;
}

async function saveMilestone(event) {
  const input = event.target;
  const milestone = activeJourneyGoal.milestones.find(step => step.id === Number(input.dataset.milestoneId));
  input.disabled = true;
  showGoalError();
  try {
    await postJourney(goalEndpoint("milestones/" + milestone.id), { done: input.checked });
    milestone.done = input.checked;
    input.closest(".jdMilestone").classList.toggle("isDone", milestone.done);
    updateGoalProgress();
  } catch (error) {
    input.checked = milestone.done;
    showGoalError(error);
  } finally {
    input.disabled = false;
  }
}

function openGoalPlan(form) {
  if (!form.hidden) return;
  form.dataset.milestoneCount = activeJourneyGoal.milestones.length;
  form.querySelector("#goalPlanFields").replaceChildren();
  form.querySelector("#goalPlanError").hidden = true;
  const remaining = activeJourneyGoal.milestones.filter(step => !step.done);
  remaining.forEach(step => appendPlanField(form, step));
  updatePlanControls(form);
  form.hidden = false;
}

function appendPlanField(form, milestone) {
  const fields = form.querySelector("#goalPlanFields");
  const label = document.createElement("label");
  label.className = "jdPlanLabel";
  const caption = document.createElement("span");
  const input = document.createElement("input");
  input.type = "text";
  input.required = true;
  input.maxLength = 250;
  input.dataset.planId = milestone?.id ?? "";
  input.value = milestone?.text ?? "";
  label.append(caption, input);

  if (milestone) {
    fields.append(label);
  } else {
    const row = document.createElement("div");
    row.className = "jdPlanNewStep";
    const remove = document.createElement("button");
    remove.type = "button";
    remove.className = "ngRemoveMilestone";
    remove.textContent = "×";
    remove.setAttribute("aria-label", "Remove unsaved milestone");
    remove.addEventListener("click", () => {
      row.remove();
      updatePlanControls(form);
      form.querySelector("#addGoalPlanStep").focus();
    });
    row.append(label, remove);
    fields.append(row);
  }
  return input;
}

function updatePlanControls(form) {
  const fields = [...form.querySelectorAll("[data-plan-id]")];
  const drafts = fields.filter(input => !input.dataset.planId);
  fields.forEach((input, index) => {
    input.closest("label").querySelector("span").textContent = "Step " + (index + 1);
  });
  form.querySelector('[type="submit"]').disabled = fields.length === 0;
  form.querySelector("#addGoalPlanStep").disabled =
    Number(form.dataset.milestoneCount) + drafts.length >= Number(form.dataset.maxMilestones);
}

async function savePlan(event) {
  event.preventDefault();
  const form = event.currentTarget;
  const errorBox = form.querySelector("#goalPlanError");
  const submit = form.querySelector('[type="submit"]');
  const fields = [...form.querySelectorAll("[data-plan-id]")];
  const steps = fields.map(input => ({
    id: input.dataset.planId ? Number(input.dataset.planId) : null,
    text: input.value.trim()
  }));
  if (submit.disabled || steps.length === 0) return;
  if (steps.some(step => !step.text)) {
    errorBox.textContent = "Give each milestone a name before saving.";
    errorBox.hidden = false;
    return;
  }

  const controls = [...form.querySelectorAll("input, button")].filter(control => !control.disabled);
  controls.forEach(control => control.disabled = true);
  errorBox.hidden = true;
  try {
    activeJourneyGoal.milestones = await postJourney(goalEndpoint("plan"), {
      milestoneCount: Number(form.dataset.milestoneCount),
      steps
    });
    form.hidden = true;
    renderGoalMilestones();
  } catch (error) {
    errorBox.textContent = error.message;
    errorBox.hidden = false;
  } finally {
    controls.forEach(control => control.disabled = false);
  }
}

async function saveNote(event) {
  event.preventDefault();
  const form = event.currentTarget;
  const input = document.getElementById("goalNoteInput");
  const submit = form.querySelector("button");
  const body = input.value.trim();
  if (!body || submit.disabled) return;
  showGoalError();
  submit.disabled = true;
  try {
    const note = await postJourney(goalEndpoint("notes"), { body });
    activeJourneyGoal.notes.unshift(note);
    if (input.value.trim() === body) input.value = "";
    renderGoalNotes();
  } catch (error) {
    showGoalError(error);
  } finally {
    submit.disabled = false;
  }
}
