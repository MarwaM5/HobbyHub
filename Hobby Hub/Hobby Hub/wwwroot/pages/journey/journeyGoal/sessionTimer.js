function mountGoalSession(host,goal){
 const minutes=Number.isInteger(goal.plannedMinutes)&&goal.plannedMinutes>=5&&goal.plannedMinutes<=480?goal.plannedMinutes:30;
 let session=goal.activeSession;
 let receivedAt=Date.now();
 let busy=false;
 host.innerHTML=`<div class="jdSessionHeader"><div><p class="jdEyebrow">A LITTLE TIME FOR YOURSELF</p><h2>Your practice session</h2><p>Work at your pace. Tick milestones only when you finish them.</p></div><div class="jdSessionClock" role="timer" aria-label="Session time remaining"><strong id="sessionClock">00:00</strong><small id="sessionPhase">Ready when you are</small></div></div><div id="sessionDurationChoice"></div><div class="jdSessionActions"><button type="button" class="journeyMainBtn" id="sessionStart">Start session</button><button type="button" class="hhBtn hhBtnOutline" id="sessionPause" hidden>Pause</button><button type="button" class="hhBtn hhBtnOutline" id="sessionEnd" hidden>End session &amp; keep progress</button></div><p id="sessionFeedback" class="jdSessionFeedback" role="status" aria-live="polite">Your goal can take more than one session.</p><div id="sessionExtra" class="jdSessionExtra" hidden><label for="sessionExtraMinutes">Need more time? Add minutes</label><div><input id="sessionExtraMinutes" type="number" min="5" max="180" step="1" inputmode="numeric" value="5"><button type="button" class="hhBtn hhBtnOutline" id="sessionExtend">Add time</button></div><small>5–180 minutes extra; up to 8 hours per session.</small><p id="sessionTimeError" role="alert" hidden></p></div><div class="jdSessionSummary" id="sessionHistory"></div>`;
 const get=id=>host.querySelector('#'+id),picker=mountSessionDuration(get('sessionDurationChoice'),'practiceDuration',minutes);
 let previous=null;
 function history(){const rows=goal.sessions;get('sessionHistory').textContent=rows.length?`${rows.length} recent session${rows.length===1?'':'s'} · ${Math.round(rows.reduce((sum,row)=>sum+(Number(row.elapsedSeconds)||0),0)/60)} min practised`:'No sessions logged yet.';}
 function draw(){
  const elapsed=session?.elapsedSeconds || 0;
  const since=session?.status === "Running" ? Math.max(0,(Date.now()-receivedAt)/1000) : 0;
  const seconds=Math.max(0,Math.ceil((session?.plannedMinutes ?? minutes)*60-elapsed-since));
  const phase=session ? (session.status==="Running" && !seconds ? "expired" : session.status.toLowerCase()) : "ready";
  get("sessionClock").textContent=String(Math.floor(seconds/60)).padStart(2,"0")+":"+String(seconds%60).padStart(2,"0");
  const started=!["ready","ended"].includes(phase);
  get('sessionPhase').textContent={ready:'Ready when you are',running:'A little focus, a little progress',paused:'Paused — take your time',expired:'Time for a check-in',ended:'Session logged'}[phase];
  get('sessionDurationChoice').hidden=started;get('sessionStart').hidden=['running','expired'].includes(phase);get('sessionStart').textContent=phase==='paused'?'Resume session':phase==='ended'?'Start next session':'Start session';
  get('sessionPause').hidden=phase!=='running';get('sessionEnd').hidden=!started;get('sessionExtra').hidden=!started;
  if(phase==='expired'&&previous!=='expired')get('sessionFeedback').textContent='Your planned time is up. What did you finish? Tick completed milestones below, then add time or end this session. Unfinished steps stay ready for next time.';
  previous=phase;
 }
 async function update(action, chosenMinutes = 0) {
  if(busy)return;
  busy=true;
  const buttons=["sessionStart","sessionPause","sessionExtend","sessionEnd"].map(get);
  buttons.forEach(button=>button.disabled=true);
  const errorBox=get("sessionTimeError");
  errorBox.hidden=true;
  try {
   session=await postJourney("/journey/goals/"+goal.id+"/session",{action,sessionId:session?.id,minutes:chosenMinutes});
   receivedAt=Date.now();
   previous=null;
   const feedback=get("sessionFeedback");
   const done=goal.milestones.filter(step=>step.done).length;
   if(session.status==="Ended") {
    goal.sessions=[session,...goal.sessions].slice(0,20);
    history();
    feedback.textContent=done===goal.milestones.length ? "Every milestone is complete. Take a moment to celebrate what you made!" : done+" of "+goal.milestones.length+" milestones complete. Your remaining steps are ready for your next session.";
   } else if(session.status==="Paused") feedback.textContent="Paused. This break does not count toward your practice time.";
   else feedback.textContent="Your session is running. You can pause, add time, or end whenever you need.";
   draw();
  } catch(error) {
   const target=get("sessionExtra").hidden ? get("sessionFeedback") : errorBox;
   target.textContent=error.message;
   target.hidden=false;
  } finally {
   buttons.forEach(button=>button.disabled=false);
   busy=false;
  }
 }
 get("sessionStart").addEventListener("click",()=>{
  if(session?.status==="Paused") { update("resume"); return; }
  const duration=picker.read();
  if(duration!==null)update("start",duration);
 });
 get("sessionPause").addEventListener("click",()=>update("pause"));
 get("sessionExtend").addEventListener("click",()=>{
  const input=get("sessionExtraMinutes");
  if(input.reportValidity())update("extend",Number(input.value));
 });
 get("sessionEnd").addEventListener("click",()=>update("end"));
 history();draw();
 let interval=setInterval(draw,250);
 window.addEventListener("pagehide",()=>clearInterval(interval));
 window.addEventListener("pageshow",event=>{if(event.persisted){draw();interval=setInterval(draw,250);}});
}
