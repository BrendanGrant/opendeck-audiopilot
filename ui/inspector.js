"use strict";
function connectElgatoStreamDeckSocket(port, uuid, registerEvent, info, actionInfo) {
  const {action, context, payload} = JSON.parse(actionInfo);
  const [output, mode, label, icon, refresh, status] =
    ["output","mode","label","icon","refresh","status"].map(id => document.getElementById(id));
  const socket = new WebSocket("ws://127.0.0.1:" + port);
  let settings = payload?.settings || {};
  let devices = [];
  const send = message => socket.send(JSON.stringify(message));
  const scan = () => send({event:"sendToPlugin", action, context, payload:{command:"list"}});
  function render() {
    output.replaceChildren(new Option("Choose an output…", ""));
    for (const d of devices) {
      const roles = [d.media && "Playback", d.calls && "Calls"].filter(Boolean);
      const suffix = devices.filter(x=>x.name===d.name).length>1 ? " · "+d.id.slice(-7,-1) : "";
      output.add(new Option(d.name + suffix + (roles.length ? " — "+roles.join(", ") : ""), d.id));
    }
    const exact = devices.find(x=>x.id===settings.id);
    const matches = settings.id && settings.name?.trim() ? devices.filter(x=>x.name===settings.name) : [];
    const d = exact || (matches.length===1 ? matches[0] : undefined);
    if (!d && settings.id) output.add(new Option("Offline — "+settings.name, settings.id));
    output.value = d?.id || settings.id || "";
    mode.value = settings.mode || "media";
    label.value = settings.label || "";
    label.placeholder = settings.name?.split(" (")[0] || "Automatic";
    icon.value = settings.icon || "auto";
    status.textContent = !settings.id ? (devices.length ? "Select an output for this key." : "No playback devices found.") :
      !d && matches.length>1 ? "Multiple devices have this name. Select the correct output." :
      !d ? "Offline. Reconnect the device or choose another output." :
      (mode.value==="calls" ? d.calls : d.media && (mode.value!=="all" || d.calls)) ?
      "Active · Already selected" : "Ready · Press the key to switch";
    if (d && !exact) status.textContent += " · Matched by device name";
  }
  function save(event) {
    const d = devices.find(x=>x.id===output.value);
    if (event.target === output) {
      settings.id = output.value;
      settings.name = d?.name || "";
    }
    settings = {...settings, label:label.value, mode:mode.value, icon:icon.value};
    send({event:"setSettings",context,payload:settings});
    render();
  }
  output.onchange = mode.onchange = icon.onchange = save;
  label.oninput = save;
  refresh.onclick = scan;
  socket.onopen = () => { send({event:registerEvent,uuid}); scan(); };
  socket.onmessage = e => {
    const m = JSON.parse(e.data);
    if (JSON.stringify(m.context)!==JSON.stringify(context)) return;
    if (m.event==="didReceiveSettings") { settings=m.payload.settings || {}; render(); }
    if (m.event!=="sendToPropertyInspector") return;
    if (m.payload.error) { status.textContent=m.payload.error; return; }
    devices=m.payload.outputs;
    render();
  };
  socket.onclose = () => { status.textContent="Disconnected. Reopen this action."; };
}
