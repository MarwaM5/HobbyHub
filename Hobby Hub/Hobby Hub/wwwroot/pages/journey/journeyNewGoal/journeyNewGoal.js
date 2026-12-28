function addNewGoalMilestone(value=""){
 const container=document.getElementById("newGoalMilestones");const row=document.createElement("div");row.className="ngMilestoneRow";row.dataset.milestoneRow="true";
 row.innerHTML=`<span class="ngMilestoneNumber">${container.children.length+1}</span><input type="text" maxlength="100" aria-label="Milestone ${container.children.length+1}" placeholder="e.g. Practice for 15 minutes" value="${escapeHtml(value)}" required><button type="button" class="ngRemoveMilestone" aria-label="Remove milestone">×</button>`;
 row.querySelector("button").addEventListener("click",()=>{row.remove();renumberNewGoalMilestones();});container.appendChild(row);renumberNewGoalMilestones();
}
function renumberNewGoalMilestones(){document.querySelectorAll(".ngMilestoneRow").forEach((row,index)=>{row.querySelector(".ngMilestoneNumber").textContent=index+1;row.querySelector("input").setAttribute("aria-label","Milestone "+(index+1));});}
function showNewGoalToast(message){const toast=document.getElementById("newGoalToast");toast.textContent=message;toast.hidden=false;}
function initJourneyNewGoal(){
 if(!isLoggedIn()){window.location.href=buildUrl("login");return;}
 mountSharedUi({userApp:true,active:"journeyApp",hideHeading:true});applyRoutes(document);
 const hobbySelect=document.getElementById('goalHobby');
 // The page of a hobby opens this form with that hobby chosen. An unknown one leaves the list empty.
 const askedHobby=new URLSearchParams(location.search).get('hobby');
 if([...hobbySelect.options].some(option=>option.value===askedHobby))hobbySelect.value=askedHobby;
 enhanceHobbySelect(hobbySelect);
 const durationPicker=mountSessionDuration(document.getElementById("goalSessionDuration"),"goalDuration");
 addNewGoalMilestone();addNewGoalMilestone();addNewGoalMilestone();
 document.getElementById("btnAddMilestone").addEventListener("click",()=>addNewGoalMilestone());
 const suggest=document.getElementById("btnSuggestGoal");
 const suggestion=document.getElementById("goalSuggestion");
 hobbySelect.addEventListener("change",()=>suggestion.hidden=true);
 suggest.addEventListener("click",async ()=>{
  const hobbyId=hobbySelect.value;
  suggestion.hidden=false;
  if(!hobbyId){suggestion.textContent="Choose a hobby first and we’ll suggest a goal for it.";return;}
  suggest.disabled=true;
  suggestion.textContent="Finding a goal idea…";
  try {
   const {title}=await postJourney("/journey/ideas/suggest-title",{hobbyId,language:document.documentElement.lang});
   if(hobbySelect.value!==hobbyId)return;
   suggestion.innerHTML="<b>Suggested goal:</b> " + escapeHtml(title) + ' <button type="button" class="ngUseSuggestion">Use this</button>';
   suggestion.querySelector("button").addEventListener("click",()=>{
    document.getElementById("goalTitleInput").value=title;
   });
  } catch(error) {
   suggestion.textContent=error.message;
  } finally {
   suggest.disabled=false;
  }
 });
 // The message goes away as soon as the member continues writing.
 document.getElementById("newGoalForm").addEventListener("input",()=>document.getElementById("newGoalToast").hidden=true);
 document.getElementById("newGoalForm").addEventListener("submit",async event=>{event.preventDefault();const hobby=document.getElementById("goalHobby").value;const title=document.getElementById("goalTitleInput").value.trim();const milestones=[...document.querySelectorAll(".ngMilestoneRow input")].map(input=>input.value.trim());const time=durationPicker.read();if(time===null)return;
 if(!hobby||!title||!time||milestones.length===0||milestones.some(item=>!item)){showNewGoalToast("Please complete the hobby, goal, session time, and each milestone.");return;}
 const button=document.getElementById("btnCreateGoal");
 if(button.disabled)return;
 button.disabled=true;
 try {
  await postJourney("/journey/goals",{hobbyId:hobby,title,plannedMinutes:time,milestones});
  window.location.href=buildUrl("myJourney");
 } catch(error) {
  showNewGoalToast(error.message);
  button.disabled=false;
 }
 });
}
initJourneyNewGoal();
