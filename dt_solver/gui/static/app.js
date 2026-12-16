// Product app: single-column form rendered from the product schema, live drawings, results.
//
// Rendering rule: a value change never rebuilds the form. It updates the model, then only the messages,
// navigator badges, notes and row summaries in place. The form is rebuilt only when its structure changes
// (a field appears / disappears through show_if, a row is added or removed, a row card opens); the rebuild
// runs after the browser has moved focus (setTimeout 0) and restores the focused element, its selection
// and any text still being typed.
"use strict";
const KEY = decodeURIComponent(location.pathname.split("/")[2] || "double_tee");
const CASES = ["D", "Dnc", "L", "Lr", "S", "R", "W", "E"];
let P = null;               // product schema {key, title, form: [sections], checks, ledge, ...}
let model = null;           // the JSON model being edited
let pv = null;              // last preview
let result = null;          // last analysis
let serverIssues = [];      // from /api/validate
let rawInvalid = {};        // path (or "table#row#key") -> text that is not a number
let cur = "member";         // current section id
let view = "inputs";
let resTab = "strength";
let strGroup = "flexure", svcStage = "service";
let stale = false;
let dirty = false;          // autosave pending
let unsaved = false;        // changed since the last save / open
let lastSig = "";
let undoStack = [];        // [{label, model}] snapshots before destructive edits (Ctrl+Z)
function pushUndo(label) { undoStack.push({label, model: clone(model)}); if (undoStack.length > 40) undoStack.shift(); }
function undoHTML(text) { return `${esc(text)}. <button type="button" class="btn small" data-act="undo" aria-keyshortcuts="Control+Z">Undo</button>`; }
const openMore = new Set();
const groupToggles = {};    // table path -> {group: bool}
const openRows = new Set(); // "path#i" of expanded row cards

// ---------------------------------------------------------------- paths
const getPath = (o, p) => p.split(".").reduce((a, k) => (a == null ? undefined : a[k]), o);
function setPath(o, p, v) {
  const ks = p.split("."); let a = o;
  for (let i = 0; i < ks.length - 1; i++) { if (a[ks[i]] == null || typeof a[ks[i]] !== "object") a[ks[i]] = {}; a = a[ks[i]]; }
  a[ks[ks.length - 1]] = v;
}
function delPath(o, p) {
  const ks = p.split("."); let a = o;
  for (let i = 0; i < ks.length - 1; i++) { a = a?.[ks[i]]; if (a == null) return; }
  delete a[ks[ks.length - 1]];
}
const pid = (p) => String(p).replace(/[^\w]/g, "_");
const clone = (o) => JSON.parse(JSON.stringify(o));
const fmt = (v, d = 1) => (v == null || !isFinite(v)) ? "—" : Number(v).toFixed(d);
const g3 = (v) => (v == null || v === "" || !isFinite(v)) ? "—" : String(+Number(v).toFixed(3));
const pr = (s) => String(s ?? "").replace(/\bphi ?(?=[A-Z])/g, "φ").replace(/\bphi\b/g, "φ").replace(/\bin2\b/g, "in²").replace(/\bmu_e\b/g, "μe").replace(/sqrt\(f'c\)/g, "√f'c");
const plural = (n, w) => `${n} ${w}${n === 1 ? "" : "s"}`;

// ---------------------------------------------------------------- schema helpers
const sections = () => P.form;
const secById = (id) => P.form.find((s) => s.id === id);
const secIndex = (id) => P.form.findIndex((s) => s.id === id);
function findField(path) {
  for (const s of sections()) for (const f of s.fields) if (f.path === path) return f;
  return null;
}
const checkOn = (name) => { const x = model.extras?.[name]; return !!x && x.enabled !== false; };

function visible(f) {
  const c = f.show_if;
  if (!c) return true;
  const m = /^extras\.(\w+)$/.exec(c.path);
  const v = m ? checkOn(m[1]) : getPath(model, c.path);
  if ("eq" in c) return v === c.eq;
  if ("ne" in c) return v !== c.ne;
  if ("in" in c) return c.in.includes(v);
  if ("gt" in c) return (v ?? 0) > c.gt;
  if ("truthy" in c) return !!v === !!c.truthy;
  return true;
}
const isInput = (f) => ["number", "int", "text", "bool", "choice"].includes(f.type);

// ---------------------------------------------------------------- issues (client + server)
function clientIssues() {
  const out = [];
  for (const s of sections()) for (const f of s.fields) {
    if (!f.path || !visible(f)) continue;
    if (f.type === "table") {
      for (const [k, txt] of Object.entries(rawInvalid)) {
        const [tp, i, ck] = k.split("#");
        if (tp !== f.path) continue;
        const c = f.columns.find((x) => x.key === ck) || {label: ck};
        out.push({path: f.path, row: +i, section: s.id, level: "error", key: ck,
                  message: `${f.row_label[0].toUpperCase() + f.row_label.slice(1)} ${+i + 1}: ${c.label} “${txt}” is not a number`});
      }
      continue;
    }
    if (rawInvalid[f.path] != null) { out.push({path: f.path, section: s.id, level: "error", message: `${f.label}: enter a number`}); continue; }
    if (f.type !== "number" && f.type !== "int") continue;
    const v = getPath(model, f.path);
    if (v == null) {
      if (!f.nullable && f.default == null) out.push({path: f.path, section: s.id, level: "error", message: `${f.label} is required`});
      continue;
    }
    if (typeof v !== "number" || !isFinite(v)) { out.push({path: f.path, section: s.id, level: "error", message: `${f.label}: enter a number`}); continue; }
    if (f.type === "int" && !Number.isInteger(v)) out.push({path: f.path, section: s.id, level: "error", message: `${f.label} must be a whole number`});
    else if (f.min != null && v < f.min) out.push({path: f.path, section: s.id, level: "error", message: `${f.label} must be at least ${f.min}`});
    else if (f.max != null && v > f.max) out.push({path: f.path, section: s.id, level: "error", message: `${f.label} must be at most ${f.max}`});
  }
  return out;
}
let cIssues = [];
function allIssues() {
  // server info notes (e.g. release limits from an .ebf) are shown once, on their field
  return cIssues.concat(serverIssues);
}
function sectionIssues(id) { return allIssues().filter((i) => i.section === id && i.level !== "info"); }

// ---------------------------------------------------------------- navigator
function renderNav() {
  const items = sections().map((s, i) => {
    const iss = sectionIssues(s.id);
    const ne = iss.filter((x) => x.level === "error").length, nw = iss.filter((x) => x.level === "warning").length;
    let badge = ne ? `<span class="badge err">${ne}</span>` : nw ? `<span class="badge warn">${nw}</span>` : `<span class="badge ok">✓</span>`;
    let state = ne ? `${ne} error${ne > 1 ? "s" : ""}` : nw ? `${nw} warning${nw > 1 ? "s" : ""}` : "complete";
    if (s.check) {
      const on = checkOn(s.check);
      if (!on) { badge = `<span class="badge off">off</span>`; state = "check off"; }
      else if (!ne && !nw) { badge = `<span class="badge ok">on</span>`; state = "check on"; }
    }
    return `<li><button type="button" data-nav="${s.id}" ${view === "inputs" && cur === s.id ? 'aria-current="step"' : ""} aria-label="${esc(`${i + 1}. ${s.title}, ${state}`)}">
      <span class="num" aria-hidden="true">${i + 1}</span><span class="tt">${esc(s.title)}</span>${badge}</button></li>`;
  }).join("");
  let rb = `<span class="badge off">—</span>`;
  if (result) rb = result.verdict === "fail" ? `<span class="badge err">FAIL</span>` : `<span class="badge ok">${result.verdict === "required" ? "PASS*" : "PASS"}</span>`;
  const html = `<h2>Inputs</h2><ol>${items}</ol><h2>Results</h2><ol><li><button type="button" data-view="results" ${view === "results" ? 'aria-current="page"' : ""}>
    <span class="num" aria-hidden="true">✓</span><span class="tt">Results${stale && result ? " (out of date)" : ""}</span>${rb}</button></li></ol>`;
  const o = $("outline");
  if (o.innerHTML !== html) {
    const f = document.activeElement && o.contains(document.activeElement) ? document.activeElement.dataset.nav || document.activeElement.dataset.view : null;
    o.innerHTML = html;
    if (f) { const b = o.querySelector(`[data-nav="${f}"], [data-view="${f}"]`); if (b) b.focus({preventScroll: true}); }
  }
}

// ---------------------------------------------------------------- form rendering
function fieldValue(f) {
  if (rawInvalid[f.path] != null) return rawInvalid[f.path];
  let v = getPath(model, f.path);
  if (v == null) v = f.default ?? null;
  if (v != null && f.scale && typeof v === "number") v = +(v * f.scale).toPrecision(10);
  return v;
}
function msgsFor(path) { return allIssues().filter((i) => i.path === path && i.row == null); }
function msgInner(list) { return list.map((m) => esc(m.message)).join("<br>"); }
function msgHTML(list, id) {
  const lvl = list.some((m) => m.level === "error") ? "error" : list.some((m) => m.level === "warning") ? "warning" : list.length ? "info" : "";
  return `<div class="msg ${lvl}" id="${id}">${msgInner(list)}</div>`;
}
function fieldCls(list) { return list.some((m) => m.level === "error") ? "error" : list.some((m) => m.level === "warning") ? "warning" : ""; }

function inputField(f) {
  const id = "f_" + pid(f.path), hid = id + "_h", mid = id + "_m";
  const ms = msgsFor(f.path);
  const help = f.help ? `<p class="help" id="${hid}">${esc(f.help)}</p>` : "";
  const desc = `aria-describedby="${f.help ? hid + " " : ""}${mid}"`;
  const v = fieldValue(f);
  const fa = `data-field="${esc(f.path)}"`;
  if (f.type === "bool") {
    return `<div class="field ${fieldCls(ms)}" ${fa}><label class="chk"><input type="checkbox" id="${id}" data-path="${esc(f.path)}" data-kind="bool" ${v ? "checked" : ""} ${desc}> ${esc(f.label)}</label>${help}${msgHTML(ms, mid)}</div>`;
  }
  if (f.type === "choice") {
    const ch = f.choices || [];
    if (ch.length <= 3 && ch.every((c) => String(c[1]).length < 24)) {
      return `<fieldset class="field ${fieldCls(ms)}" ${fa} aria-describedby="${f.help ? hid + " " : ""}${mid}"><legend>${esc(f.label)}</legend>${help}<div class="radios">${ch.map(([val, lab], k) =>
        `<label><input type="radio" name="${id}" id="${id}_${k}" data-path="${esc(f.path)}" data-kind="choice" value="${esc(JSON.stringify(val))}" ${JSON.stringify(val) === JSON.stringify(v) ? "checked" : ""}> ${esc(lab)}</label>`).join("")}</div>${msgHTML(ms, mid)}</fieldset>`;
    }
    return `<div class="field ${fieldCls(ms)}" ${fa}><label for="${id}">${esc(f.label)}</label>${help}<div class="inp"><select id="${id}" data-path="${esc(f.path)}" data-kind="choice" ${desc}>${ch.map(([val, lab]) =>
      `<option value="${esc(JSON.stringify(val))}" ${JSON.stringify(val) === JSON.stringify(v) ? "selected" : ""}>${esc(lab)}</option>`).join("")}</select></div>${msgHTML(ms, mid)}</div>`;
  }
  const isText = f.type === "text";
  const ph = f.blank ? `placeholder="blank = ${esc(f.blank)}"` : "";
  return `<div class="field ${fieldCls(ms)}" ${fa}><label for="${id}">${esc(f.label)}</label>${help}
    <div class="inp ${isText ? "text" : ""}"><input type="text" id="${id}" data-path="${esc(f.path)}" data-kind="${f.type}" ${isText ? "" : 'inputmode="decimal"'} autocomplete="off"
      value="${esc(v ?? "")}" ${ph} ${desc} ${ms.some((m) => m.level === "error") ? 'aria-invalid="true"' : ""}>${f.unit ? `<span class="unit">${esc(f.unit)}</span>` : ""}</div>${msgHTML(ms, mid)}</div>`;
}

function noteText(f) {
  let t = f.text;
  if (f.dynamic === "load_width" && pv && pv.load_width_ft) t = `Area loads act over ${pv.load_width_ft.toFixed(2)} ft (${(pv.load_width_ft * 12).toFixed(1)} in): 1 psf = ${pv.load_width_ft.toFixed(2)} plf.`;
  if (f.dynamic === "ledge_projection") {
    const s = model.section || {};
    const w = (s.flange_width ?? 0) - (s.stem_width ?? 0);
    t = KEY === "l_beam" ? `Ledge projection = ${fmt(w, 2)} in.` : s.stem_from_right == null ? `Ledge projection = ${fmt(w / 2, 2)} in each side.` : `Ledges: left ${fmt(w - s.stem_from_right, 2)} in, right ${fmt(s.stem_from_right, 2)} in.`;
  }
  return t;
}
function noteHTML(f, k) { return `<div class="formnote" data-note="${k}">${esc(noteText(f))}</div>`; }

let noteFields = [];
function fieldHTML(f) {
  if (!visible(f)) return "";
  if (isInput(f)) return inputField(f);
  if (f.type === "note") { noteFields.push(f); return noteHTML(f, noteFields.length - 1); }
  if (f.type === "subhead") return `<h2 class="subhead">${esc(f.text)}</h2>`;
  if (f.type === "table") return tableHTML(f);
  if (f.type === "widget") return widgetHTML(f);
  if (f.type === "check_toggle") {
    const on = checkOn(f.check);
    const kept = !on && model.extras?.[f.check];
    return `<div class="check-toggle"><label class="chk"><input type="checkbox" id="tg_${pid(f.path)}" data-toggle="${esc(f.path)}" ${on ? "checked" : ""} aria-describedby="tg_${pid(f.path)}_h"> ${esc(f.label)}</label>
      <p class="help" id="tg_${pid(f.path)}_h" style="margin:4px 0 0 28px">${on ? "The check runs with the analysis; its results appear under Results." : kept ? "Off: the check is not run. Your inputs are kept and come back when you turn it on." : "Off: this design check is not run."}</p></div>`;
  }
  return "";
}

function partHTML(fields) {
  // subheads are emitted only when a visible field follows them in this part
  let out = "", pending = null, last = null;
  for (const f of fields) {
    if (f.type === "subhead") { pending = f; continue; }
    const h = fieldHTML(f);
    if (!h) continue;
    if (pending && pending !== last && visible(pending)) { out += fieldHTML(pending); last = pending; }
    out += h;
  }
  return out;
}
function splitParts(s) {
  const main = [], adv = [];
  for (const f of s.fields) {
    if (f.type === "subhead") { (f.advanced ? adv : main).push(f); if (!f.advanced) adv.push(f); continue; }
    (f.advanced ? adv : main).push(f);
  }
  return [main, adv];
}

function looseMsgs(s) {
  const fieldPaths = new Set(s.fields.filter((f) => f.path && visible(f)).map((f) => f.path));
  return allIssues().filter((m) => m.section === s.id && (!m.path || !fieldPaths.has(m.path)));
}
function looseHTML(list) { return list.map((m) => `<li class="${m.level}">${esc(m.message)}</li>`).join(""); }

function renderSection() {
  const s = secById(cur) || sections()[0];
  cur = s.id;
  noteFields = [];
  const i = secIndex(s.id);
  const [mainF, advF] = splitParts(s);
  let h = `<div class="form-head"><h1 tabindex="-1" id="secHead"><span class="n">${i + 1}.</span> ${esc(s.title)}</h1>${s.intro ? `<p class="intro">${esc(s.intro)}</p>` : ""}</div>`;
  h += `<ul class="msgs section-msgs" id="secMsgs">${looseHTML(looseMsgs(s))}</ul>`;
  h += partHTML(mainF);
  const advHTML = partHTML(advF);
  const nAdv = advF.filter((f) => f.type !== "subhead" && visible(f)).length;
  const advPaths = new Set(advF.map((f) => f.path).filter(Boolean));
  const advErr = allIssues().some((m) => m.level !== "info" && advPaths.has(m.path));
  if (advHTML) h += `<details class="more" id="more_${s.id}" ${openMore.has(s.id) || advErr ? "open" : ""}><summary>More options (${nAdv})</summary>${advHTML}</details>`;
  const prev = sections()[i - 1], next = sections()[i + 1];
  h += `<div class="form-foot">${prev ? `<button class="btn" type="button" data-nav="${prev.id}" aria-label="Previous step: ${esc(prev.title)}">← ${esc(prev.title)}</button>` : "<span></span>"}
    ${next ? `<button class="btn" type="button" data-nav="${next.id}" aria-label="Next step: ${esc(next.title)}">${esc(next.title)} →</button>` : `<button class="btn primary" type="button" data-act="analyze">▶ Analyze</button>`}</div>`;
  $("main").innerHTML = h;
  lastSig = sig();
}

// structure signature of the current section: when it changes the form is rebuilt
function sig() {
  const s = secById(cur);
  if (!s) return "";
  const parts = [cur];
  for (const f of s.fields) {
    if (!visible(f)) { parts.push("-"); continue; }
    parts.push(f.path || f.type);
    if (f.type === "table") {
      const rows = getPath(model, f.path) || [];
      parts.push(rows.length, (f.groups || []).map((g) => +groupOn(f, g, rows)).join(""));
      if (f.path === "strands.list") parts.push(rows.map((r) => r.y_in).join(","));
    }
    if (f.widget === "stem_rows" || f.widget === "girder_rows") parts.push(stemRowKeys());
    if (f.type === "check_toggle") parts.push(checkOn(f.check));
  }
  parts.push([...openRows].sort().join(","), wState.w_sp_mode || "");
  // errors in advanced fields or table rows open "More options" / the row card: rebuild when they change
  parts.push(allIssues().filter((m) => m.section === cur && m.level === "error" && m.path).map((m) => m.path + "#" + (m.row ?? "")).sort().join(","));
  return parts.join("|");
}

let rerenderQueued = false;
function queueRerender() {
  if (rerenderQueued) return;
  rerenderQueued = true;
  setTimeout(() => { rerenderQueued = false; rerender(); }, 0);
}
// rebuild the section keeping focus, selection, typed-but-uncommitted text, scroll and open <details>
function rerender() {
  if (view !== "inputs") { renderNav(); return; }
  const a = document.activeElement;
  let aid = a && a.id && $("main").contains(a) ? a.id : null;
  if (srIdRemap) {
    const m = aid && /^sr_(\d+)_(\w+)$/.exec(aid);
    if (m && srIdRemap[m[1]] != null) aid = `sr_${srIdRemap[m[1]]}_${m[2]}`;
    srIdRemap = null;
  }
  const sel = a && a.selectionStart != null ? [a.selectionStart, a.selectionEnd] : null;
  const typed = {};
  for (const e of $("main").querySelectorAll("input[type=text], textarea")) if (e.id && e.value !== e.defaultValue) typed[e.id] = e.value;
  const y = window.scrollY;
  renderSection(); renderNav();
  for (const [id, v] of Object.entries(typed)) { const e = $(id); if (e) e.value = v; }
  window.scrollTo(0, y);
  if (aid) { const e = $(aid); if (e) { e.focus({preventScroll: true}); if (sel && e.setSelectionRange) try { e.setSelectionRange(...sel); } catch (x) {} } }
}

// update messages, notes and summaries in place (no rebuild)
function updateInPlace() {
  if (view !== "inputs") return;
  const main = $("main");
  for (const el of main.querySelectorAll("[data-field]")) {
    const path = el.dataset.field;
    const f = findField(path);
    if (!f) continue;
    if (f.type === "table") { updateTable(f, el); continue; }
    const ms = msgsFor(path);
    el.classList.toggle("error", fieldCls(ms) === "error");
    el.classList.toggle("warning", fieldCls(ms) === "warning");
    const m = el.querySelector(":scope > .msg, :scope .msg");
    if (m) {
      const inner = msgInner(ms);
      if (m.innerHTML !== inner) m.innerHTML = inner;
      m.className = "msg " + (fieldCls(ms) || (ms.length ? "info" : ""));
    }
    const inp = el.querySelector("input[type=text]");
    if (inp) { if (ms.some((x) => x.level === "error")) inp.setAttribute("aria-invalid", "true"); else inp.removeAttribute("aria-invalid"); }
  }
  for (const el of main.querySelectorAll("[data-note]")) { const f = noteFields[+el.dataset.note]; if (f) { const t = noteText(f); if (el.textContent !== t) el.textContent = t; } }
  const sm = $("secMsgs");
  if (sm) { const h = looseHTML(looseMsgs(secById(cur))); if (sm.innerHTML !== h) sm.innerHTML = h; }
  const srm = $("sr_m"); if (srm) { const iss = allIssues().filter((i) => i.path === "strands.list"); const h = msgInner(iss); if (srm.innerHTML !== h) srm.innerHTML = h; }
  const srs = $("sr_sum"); if (srs) srs.textContent = stemRowsSummary();
}
function updateTable(f, el) {
  const rows = getPath(model, f.path) || [];
  const iss = allIssues().filter((i) => i.path === f.path);
  for (const card of el.querySelectorAll("[data-card]")) {
    const i = +card.dataset.i;
    const r = rows[i]; if (!r) continue;
    const st = card.querySelector(".sumtext"); const t = rowSummary(f, r, i);
    if (st && st.textContent !== t) st.textContent = t;
    const ri = iss.filter((m) => m.row === i);
    card.classList.toggle("err", ri.some((m) => m.level === "error"));
    card.classList.toggle("warning", !ri.some((m) => m.level === "error") && ri.some((m) => m.level === "warning"));
    const cm = card.querySelector(".card-msg"); if (cm) { const h = msgInner(ri); if (cm.innerHTML !== h) cm.innerHTML = h; cm.className = "msg card-msg " + fieldCls(ri); }
  }
  const sum = el.querySelector(".tbl-foot .sum"); if (sum) { const t = tableSummary(f, rows); if (sum.textContent !== t) sum.textContent = t; }
  const tm = el.querySelector(":scope > .msg"); if (tm) { const loose = iss.filter((m) => m.row == null); const h = msgInner(loose); if (tm.innerHTML !== h) tm.innerHTML = h; tm.className = "msg " + fieldCls(loose); }
}

// ---------------------------------------------------------------- sizes
const STRAND_DIAS = [[0.375, 0.085, "3/8 in"], [0.4375, 0.115, "7/16 in"], [0.5, 0.153, "1/2 in"], [0.52, 0.167, "1/2 in special (0.52)"], [0.6, 0.217, "0.6 in"], [0.7, 0.294, "0.7 in"]];
const BAR = {3: [0.11, 0.375], 4: [0.20, 0.5], 5: [0.31, 0.625], 6: [0.44, 0.75], 7: [0.60, 0.875], 8: [0.79, 1.0], 9: [1.00, 1.128], 10: [1.27, 1.27], 11: [1.56, 1.41]};
const barSizeOf = (area) => { const k = Object.keys(BAR).find((n) => Math.abs(BAR[n][0] - area) < 0.005); return k ? "#" + k : ""; };
const strandSizeOf = (d) => STRAND_DIAS.find((s) => Math.abs(s[0] - d) < 1e-4);

// ---------------------------------------------------------------- tables as row cards
const hasData = (v) => !(v == null || v === "" || v === 0 || v === false || v === "straight" || (Array.isArray(v) && !v.length));
function groupOn(f, g, rows) {
  const t = groupToggles[f.path];
  if (t && g.id in t) return t[g.id];
  const cols = f.columns.filter((c) => c.group === g.id);
  if (rows.some((r) => cols.some((c) => hasData(getPath(r, c.key))))) return true;
  return g.case ? (g.id === "case-D" || g.id === "case-L") : false;
}
function tableSummary(f, rows) {
  if (f.summary === "strands") {
    const aps = rows.reduce((a, r) => a + (+r.area_in2 || 0), 0);
    const deb = rows.filter((r) => (r.debond_start_in || 0) > 0 || (r.debond_end_in || 0) > 0).length;
    const dr = rows.filter((r) => r.drape_x1_ft != null || r.profile).length;
    return `${plural(rows.length, "strand")}, Aps ${aps.toFixed(3)} in²${deb ? `, ${deb} debonded` : ""}${dr ? `, ${dr} draped` : ""}`;
  }
  if (f.summary === "bars") return `${plural(rows.length, "bar")}, As ${rows.reduce((a, r) => a + (+r.area_in2 || 0), 0).toFixed(2)} in²`;
  return rows.length ? plural(rows.length, f.row_label) : "";
}
function ledgeWord(ecc) {
  const L = P.ledge;
  if (!ecc) return L ? (L.origin === "wall" ? "on the wall" : "on the stem") : "";
  if (!L) return "";
  if (L.positive === "right") return ecc > 0 ? "right ledge" : "left ledge";
  return ecc > 0 ? "ledge side" : "away from the ledge";
}
function casesText(r, suf, unit) {
  const parts = CASES.filter((c) => r[c + suf]).map((c) => `${c} ${g3(r[c + suf])}`);
  return parts.length ? parts.join(", ") + " " + unit : "no load";
}
function rowSummary(f, r, i) {
  const n = `${i + 1}`;
  const ecc = (e) => e ? ` · ecc ${e > 0 ? "+" : ""}${g3(e)} in${P.ledge ? ` (${ledgeWord(e)})` : ""}` : (P.ledge ? " · " + ledgeWord(0) : "");
  switch (f.path) {
    case "loads.lines": {
      const vary = CASES.some((c) => r[c + "_plf_end"] != null);
      return `${g3(r.start_ft ?? 0)}–${g3(r.end_ft ?? model.length_ft)} ft · ${casesText(r, "_plf", "plf")}${vary ? ` → ${casesText(r, "_plf_end", "plf")} at the end` : ""}${ecc(r.ecc_in)}`;
    }
    case "loads.points": return `at ${g3(r.x_ft ?? model.length_ft / 2)} ft · ${casesText(r, "_k", "kip")}${ecc(r.ecc_in)}`;
    case "loads.moments": return `at ${g3(r.x_ft ?? model.length_ft / 2)} ft · ${casesText(r, "_kft", "kip-ft")}`;
    case "strands.list": {
      const sz = strandSizeOf(r.diameter_in);
      const deb = (r.debond_start_in || 0) || (r.debond_end_in || 0) ? ` · debonded ${g3(r.debond_start_in || 0)} / ${g3(r.debond_end_in || 0)} in` : "";
      const dr = r.profile ? ` · draped (${r.profile.length} points)` : r.drape_x1_ft != null ? ` · draped at ${g3(r.drape_x1_ft)}${r.drape_x2_ft != null ? " and " + g3(r.drape_x2_ft) : ""} ft` : "";
      return `x ${g3(r.x_in)}, y ${g3(r.y_in)} in · ${sz ? sz[2] : g3(r.area_in2) + " in²"} · pull ${g3(r.pull ?? model.strands?.pull)}${deb}${dr}`;
    }
    case "mild.bars": {
      const anc = [r.start_anchor, r.end_anchor].filter((a) => a && a !== "straight");
      return `${barSizeOf(r.area_in2) || g3(r.area_in2) + " in²"} at x ${g3(r.x_in)}, y ${g3(r.y_in)} in · ${g3(r.start_ft ?? 0)}–${g3(r.end_ft ?? model.length_ft)} ft${anc.length ? " · " + anc.join("/") : ""}`;
    }
    case "mild.wires": return `${g3(r.area_in2)} in² at x ${g3(r.x_in)}, y ${g3(r.y_in)} in · ${g3(r.start_ft ?? 0)}–${g3(r.end_ft ?? model.length_ft)} ft${r.use_for_flexure === false ? " · not in φMn" : ""}`;
    case "mild.groups": return `${r.size || "?"} · ${r.rows ?? 1} × ${r.columns ?? 1} bars · y ${g3(r.bottom_in)}–${g3(r.top_in)} in · x ${g3(r.x_left_in)}–${g3(r.x_right_in ?? r.x_left_in)} in`;
    case "mild.mesh": return `${r.orientation || "horizontal"} at ${g3(r.at_in)} in · from ${g3(r.from_in)} to ${g3(r.to_in)} in @ ${g3(r.spacing_in)} in · ${g3(r.wire_area_in2)} in² wires`;
    case "stirrups.zones": return `from ${g3(r.start_in)} in, ${g3(r.length_in)} in long @ ${g3(r.spacing_in)} in · Av ${g3(r.av_in2)} in²${r.symmetric ? " · both ends" : ""}`;
    case "analysis_points": return `${g3(r.x_ft)} ft (x/L ${model.length_ft ? (r.x_ft / model.length_ft).toFixed(3) : "—"})${r.label ? " · " + r.label : ""}`;
    case "strands.draping": return `strands ${(r.strand_ids || []).join(", ") || "—"} · ${plural((r.points || []).length, "point")}`;
    case "criteria.service_combos": case "criteria.strength_combos": {
      const fx = Object.entries(r.factors || {}).filter(([, v]) => v).map(([k, v]) => `${g3(v)}${k}`).join(" + ");
      return `${r.label || "—"}${fx && fx.replace(/\s/g, "") !== String(r.label).replace(/\s/g, "") ? ` (${fx})` : ""}${r.include === false ? " · not used" : ""}`;
    }
  }
  return f.columns.filter((c) => hasData(getPath(r, c.key))).map((c) => `${c.label} ${getPath(r, c.key)}`).join(" · ") || `${f.row_label} ${n}`;
}

function tableHTML(f) {
  const rows = getPath(model, f.path) || [];
  const groups = f.groups || [];
  const on = new Set(groups.filter((g) => groupOn(f, g, rows)).map((g) => g.id));
  const cols = f.columns.filter((c) => !c.group || on.has(c.group));
  const tid = "t_" + pid(f.path);
  const iss = allIssues().filter((i) => i.path === f.path);
  let tools = "";
  if (groups.length) {
    const cg = groups.filter((g) => g.case), og = groups.filter((g) => !g.case);
    tools = `<div class="tbl-tools" role="group" aria-label="Inputs shown for each ${esc(f.row_label)}">` +
      (cg.length ? `<span class="lab" id="${tid}_cl">Load cases:</span>` + cg.map((g) => `<button type="button" class="chip" data-grp="${esc(f.path)}" data-g="${g.id}" aria-pressed="${on.has(g.id)}" aria-label="${esc(g.label)}: ${esc(g.help || g.label)}">${esc(g.label)}</button>`).join("") : "") +
      (og.length ? `<span class="lab">Show:</span>` + og.map((g) => `<button type="button" class="chip" data-grp="${esc(f.path)}" data-g="${g.id}" aria-pressed="${on.has(g.id)}">${esc(g.label)}</button>`).join("") : "") + `</div>`;
  }
  let order = rows.map((_, i) => i);
  const strands = f.path === "strands.list";
  if (strands) order.sort((a, b) => (rows[a].y_in - rows[b].y_in) || (rows[a].x_in - rows[b].x_in));
  let body = "", lastY = null;
  for (const i of order) {
    const r = rows[i];
    if (strands && r.y_in !== lastY) {
      lastY = r.y_in;
      const n = rows.filter((q) => q.y_in === lastY).length;
      body += `<li class="rgroup" role="presentation"><h3>Row at y = ${g3(lastY)} in · ${plural(n, "strand")}</h3></li>`;
    }
    body += cardHTML(f, cols, r, i, iss.filter((m) => m.row === i));
  }
  const loose = iss.filter((m) => m.row == null);
  return `<div class="field tblfield" data-field="${esc(f.path)}"><div class="lab" id="${tid}_l">${esc(f.label)}</div>${f.help ? `<p class="help">${esc(f.help)}</p>` : ""}${tools}
    ${rows.length ? `<ol class="rcards" id="${tid}" aria-labelledby="${tid}_l">${body}</ol>` : `<div class="empty-row">No ${esc(f.row_label)}s yet.</div>`}
    <div class="tbl-foot"><button type="button" class="btn small" data-add="${esc(f.path)}" aria-label="Add a ${esc(f.row_label)} to ${esc(f.label)}">+ Add ${esc(f.row_label)}</button>
      ${rows.length > 1 ? `<button type="button" class="btn small ghost danger" data-clear="${esc(f.path)}" aria-label="Remove every ${esc(f.row_label)} of ${esc(f.label)}">Clear all</button>` : ""}<span class="sum">${tableSummary(f, rows)}</span></div>
    ${msgHTML(loose, tid + "_m")}</div>`;
}
function cardHTML(f, cols, r, i, ri) {
  const key = `${f.path}#${i}`;
  const open = openRows.has(key) || ri.some((m) => m.level === "error" && m.key);
  const cid = `card_${pid(f.path)}_${i}`;
  const cls = ri.some((m) => m.level === "error") ? "err" : ri.some((m) => m.level === "warning") ? "warning" : "";
  const name = `${f.row_label[0].toUpperCase() + f.row_label.slice(1)} ${i + 1}`;
  let h = `<li class="rcard ${cls} ${open ? "open" : ""}" data-card="${esc(key)}" data-i="${i}">
    <div class="card-sum"><span class="idx" aria-hidden="true">${i + 1}</span><span class="sumtext">${esc(rowSummary(f, r, i))}</span>
      <button type="button" class="btn ghost small" data-edit="${esc(f.path)}" data-i="${i}" aria-expanded="${open}" aria-controls="${cid}" aria-label="${open ? "Close" : "Edit"} ${esc(name)}">${open ? "Done" : "Edit"}</button>
      <button type="button" class="btn ghost small danger" data-del="${esc(f.path)}" data-i="${i}" aria-label="Delete ${esc(name)}">Delete</button></div>
    <div class="msg card-msg ${fieldCls(ri)}">${msgInner(ri)}</div>`;
  if (open) {
    h += `<div class="card-body" id="${cid}" role="group" aria-label="${esc(name)}">`;
    if (P.ledge && (f.path === "loads.lines" || f.path === "loads.points")) h += ledgeSideHTML(f, r, i);
    let grp = null;
    for (const c of cols) {
      if (c.group && c.group !== grp && !c.group.startsWith("case-")) {
        const g = (f.groups || []).find((x) => x.id === c.group);
        if (g) h += `<div class="card-sub">${esc(g.label)}</div>`;
      }
      grp = c.group;
      h += cellField(f, c, r, i);
    }
    h += `</div>`;
  }
  return h + `</li>`;
}
function ledgeSideHTML(f, r, i) {
  const L = P.ledge;
  const sides = L.sides || [getPath(model, L.side_path) || "right"];
  const e = +r.ecc_in || 0;
  let curSide = "stem";
  if (e) curSide = sides.find((s) => Math.sign(e) === sideSign(s)) || "other";
  const opts = [["stem", L.origin === "wall" ? "On the spandrel wall (no eccentricity)" : "On the stem (no eccentricity)"]].concat(sides.map((s) => [s, (s === "left" ? "Left" : "Right") + " ledge"]));
  if (curSide === "other") opts.push(["other", "Other side (custom eccentricity)"]);
  const id = `ls_${pid(f.path)}_${i}`;
  return `<div class="field cf"><label for="${id}">Where the load acts</label><p class="help" id="${id}_h">Sets the sign of the eccentricity (${esc(L.ecc_help)}).</p>
    <div class="inp"><select id="${id}" data-ledgeside="${esc(f.path)}" data-i="${i}" aria-describedby="${id}_h">${opts.map(([v, l]) => `<option value="${v}" ${v === curSide ? "selected" : ""}>${esc(l)}</option>`).join("")}</select></div></div>`;
}
const sideSign = (side) => (P.ledge.sign || {})[side] ?? (side === "right" ? 1 : -1);

function cellField(f, c, r, i) {
  const id = `c_${pid(f.path)}_${i}_${pid(c.key)}`;
  const rk = `${f.path}#${i}#${c.key}`;
  let v = rawInvalid[rk] ?? getPath(r, c.key);
  const data = `data-tpath="${esc(f.path)}" data-i="${i}" data-k="${esc(c.key)}" data-ct="${c.type}"`;
  const help = c.help ? `<p class="help" id="${id}_h">${esc(c.help)}</p>` : "";
  const desc = c.help ? `aria-describedby="${id}_h"` : "";
  const bad = rawInvalid[rk] != null ? ' aria-invalid="true"' : "";
  if (c.type === "bool") return `<div class="field cf"><label class="chk"><input type="checkbox" id="${id}" ${data} ${v ? "checked" : ""} ${desc}> ${esc(c.label)}</label>${help}</div>`;
  let ctl;
  if (c.type === "choice") ctl = `<select id="${id}" ${data} ${desc}>${c.choices.map((o) => `<option ${o === (v ?? c.choices[0]) ? "selected" : ""}>${esc(o)}</option>`).join("")}</select>`;
  else if (c.type === "bar_size") {
    const sz = barSizeOf(r.area_in2);
    ctl = `<select id="${id}" ${data} ${desc}><option value="">custom (area below)</option>${Object.keys(BAR).map((n) => `<option value="#${n}" ${sz === "#" + n ? "selected" : ""}>#${n} (${BAR[n][0]} in²)</option>`).join("")}</select>`;
  } else if (c.type === "strand_size") {
    const sz = strandSizeOf(r.diameter_in);
    ctl = `<select id="${id}" ${data} ${desc}>${sz ? "" : `<option value="" selected>custom ${g3(r.diameter_in)} in</option>`}${STRAND_DIAS.map(([d, a, l]) => `<option value="${d}" ${sz && sz[0] === d ? "selected" : ""}>${esc(l)} (${a} in²)</option>`).join("")}</select>`;
  } else if (c.type === "points") {
    const txt = rawInvalid[rk] ?? (Array.isArray(v) ? v.map((p) => p.join(", ")).join("\n") : "");
    return `<div class="field cf"><label for="${id}">${esc(c.label)}${c.unit ? ` <span class="u">(${esc(c.unit)})</span>` : ""}</label>${help}<textarea class="poly" rows="3" id="${id}" ${data} ${desc}${bad}>${esc(txt)}</textarea></div>`;
  } else {
    if (c.type === "intlist" && Array.isArray(v)) v = v.join(", ");
    ctl = `<input type="text" id="${id}" ${data} ${c.type === "text" || c.type === "intlist" ? "" : 'inputmode="decimal"'} value="${esc(v ?? "")}" autocomplete="off" ${desc}${bad}>`;
  }
  return `<div class="field cf"><label for="${id}">${esc(c.label)}</label>${help}<div class="inp ${c.type === "text" ? "text" : ""}">${ctl}${c.unit && c.type !== "strand_size" ? `<span class="unit">${esc(c.unit)}</span>` : ""}</div></div>`;
}

// x ranges of the precast at height y (from the preview polygons), for sensible defaults
function solidIntervals(y) {
  if (!pv) return [];
  const xs = [];
  for (const poly of pv.solids) for (let k = 0; k < poly.length; k++) {
    const [a, b] = [poly[k], poly[(k + 1) % poly.length]];
    if ((a[1] <= y && b[1] > y) || (b[1] <= y && a[1] > y)) xs.push(a[0] + (y - a[1]) * (b[0] - a[0]) / (b[1] - a[1]));
  }
  xs.sort((p, q) => p - q);
  const out = []; for (let k = 0; k + 1 < xs.length; k += 2) out.push([xs[k], xs[k + 1]]);
  return out;
}
const yMin = () => pv ? Math.min(...pv.solids.flat().map((q) => q[1])) : 0;
function barLayout(y) {
  const iv = solidIntervals(y);
  if (!iv.length) return {xs: [2], n: 1};
  if (iv.length > 1) return {xs: iv.map(([a, b]) => (a + b) / 2), n: iv.length};
  const [a, b] = iv[0];
  return {xs: [a + 2, b - 2], n: 2};
}

function newRow(f) {
  const rows = getPath(model, f.path) || [];
  let r;
  if ((f.row_label === "strand" || f.row_label === "bar") && rows.length) r = clone(rows[rows.length - 1]);
  else r = clone(f.blank || {});
  for (const k of Object.keys(r)) {
    if (r[k] !== null) continue;
    if (k === "end_ft") r[k] = model.length_ft;
    else if (k === "x_ft") r[k] = +(model.length_ft / 2).toFixed(3);
    else delete r[k];
  }
  if (f.row_label === "strand" && !rows.length) r.pull = model.strands?.pull ?? 0.7;
  if (f.row_label === "bar" && !rows.length) {
    const y = yMin() + 2; const L = barLayout(y);
    r.x_in = +L.xs[0].toFixed(3); r.y_in = +y.toFixed(3);
  }
  if (f.path === "mild.groups") {
    const y = yMin() + 2 + 2 * rows.length, L = barLayout(y);
    Object.assign(r, {bottom_in: +y.toFixed(3), top_in: +y.toFixed(3), x_left_in: +L.xs[0].toFixed(3), x_right_in: +L.xs[L.xs.length - 1].toFixed(3), columns: L.n});
  }
  const tee = solidIntervals(yMin() + 1).length > 1;   // stems: mesh and wires go in the flange
  const yTop = pv ? Math.max(...pv.solids.flat().map((q) => q[1])) : 0;
  if (f.path === "mild.mesh") {
    const y = tee ? yTop - 1 : yMin() + 1;
    const iv = solidIntervals(y);
    r.orientation = "horizontal"; r.at_in = +y.toFixed(3);
    if (iv.length) { r.from_in = +(iv[0][0] + 1).toFixed(3); r.to_in = +(iv[iv.length - 1][1] - 1).toFixed(3); }
  }
  if (f.path === "mild.wires" && !rows.length) {
    const y = tee ? yTop - 1 : yMin() + 1, iv = solidIntervals(y);
    r.y_in = +y.toFixed(3); r.x_in = iv.length ? +((iv[0][0] + iv[iv.length - 1][1]) / 2).toFixed(3) : 1;
  }
  return r;
}

// ---------------------------------------------------------------- widgets
const wState = {};
const eccMemo = {};   // widget input values kept across re-renders
function wInput(w, key, label, unit, def, help, opts = {}) {
  const id = `w_${w}_${key}`;
  const v = wState[id] ?? def;
  const h = help ? `<p class="help" id="${id}_h">${esc(help)}</p>` : "";
  const d = help ? `aria-describedby="${id}_h"` : "";
  if (opts.choices) return `<div class="field"><label for="${id}">${esc(label)}</label>${h}<div class="inp"><select id="${id}" data-w="${id}" ${d}>${opts.choices.map(([val, lab]) => `<option value="${esc(val)}" ${String(val) === String(v) ? "selected" : ""}>${esc(lab)}</option>`).join("")}</select></div></div>`;
  if (opts.check) return `<div class="field"><label class="chk"><input type="checkbox" id="${id}" data-w="${id}" ${v ? "checked" : ""}> ${esc(label)}</label></div>`;
  return `<div class="field"><label for="${id}">${esc(label)}</label>${h}<div class="inp"><input type="text" id="${id}" data-w="${id}" value="${esc(v ?? "")}" ${opts.text ? "" : 'inputmode="decimal"'} autocomplete="off" ${d}>${unit ? `<span class="unit">${esc(unit)}</span>` : ""}</div></div>`;
}
const wv = (w, key, def) => { const e = $(`w_${w}_${key}`); if (!e) return wState[`w_${w}_${key}`] ?? def; return e.type === "checkbox" ? e.checked : e.value; };
const wn = (w, key, def) => { const s = wv(w, key, ""); const v = parseFloat(s); return isNaN(v) ? def : v; };
const listN = (s) => String(s).split(/[,;\s]+/).map((x) => parseFloat(x)).filter((x) => !isNaN(x));

function stemCentres() {
  const s = model.section || {};
  const n = s.stems || 2, sp = s.stem_spacing_in || 0;
  const x0 = s.first_stem_in ?? ((s.flange_width_in || 0) / 2 - sp * (n - 1) / 2);
  return Array.from({length: n}, (_, i) => x0 + i * sp);
}

function widgetHTML(f) {
  const o = f.options || {};
  const tool = (inner) => `<div class="tool" role="group" aria-labelledby="wl_${pid(f.widget)}"><div class="lab" id="wl_${pid(f.widget)}">${esc(f.label)}</div>${f.help ? `<p class="help">${esc(f.help)}</p>` : ""}${inner}</div>`;
  if (f.widget === "stem_rows" || f.widget === "girder_rows") return stemRowsHTML(f);
  if (f.widget === "polygon") return polygonHTML(f);
  const y0 = yMin() + 2, lay = barLayout(y0);
  if (f.widget === "strand_pattern") {
    const modes = (o.modes || ["grid"]).map((m) => [m, m === "stem" ? "One strand per stem in each row" : "Rows × evenly spaced columns"]);
    const mode = wState["w_sp_mode"] ?? modes[0][0];
    return tool(wInput("sp", "mode", "Pattern", "", mode, "", {choices: modes}) +
      wInput("sp", "rows", "Row heights", "in", "2, 4, 6, 8", "Comma-separated heights above the bottom.", {text: true}) +
      (mode === "grid" ? wInput("sp", "cols", "Strands per row", "", Math.max(2, lay.n), "") + wInput("sp", "xl", "First strand x", "in", +lay.xs[0].toFixed(2), "From the left edge.") + wInput("sp", "xr", "Last strand x", "in", +lay.xs[lay.xs.length - 1].toFixed(2), "") : "") +
      wInput("sp", "dia", "Strand size", "", (model.strands?.list || []).slice(-1)[0]?.diameter_in ?? 0.5, "", {choices: STRAND_DIAS.map(([d, a, l]) => [d, `${l} (${a} in²)`])}) +
      wInput("sp", "pull", "Pull", "× fpu", model.strands?.pull ?? 0.7, "") +
      wInput("sp", "deb", "Debond length at each end", "in", 0, "0 = fully bonded.") +
      `<div class="row"><button type="button" class="btn" data-act="sp-append">Append strands</button><button type="button" class="btn" data-act="sp-replace">Replace all strands…</button></div>`);
  }
  if (f.widget === "bar_row") {
    return tool(wInput("br", "size", "Bar size", "", 5, "", {choices: Object.keys(BAR).map((n) => [n, `#${n} (${BAR[n][0]} in²)`])}) +
      wInput("br", "y", "Height y", "in", +y0.toFixed(2), "Above the bottom of the precast.") + wInput("br", "n", "Number of bars", "", lay.n, "") +
      wInput("br", "xl", "First bar x", "in", +lay.xs[0].toFixed(2), "From the left edge.") + wInput("br", "xr", "Last bar x", "in", +lay.xs[lay.xs.length - 1].toFixed(2), "") +
      wInput("br", "from", "From", "ft", 0, "") + wInput("br", "to", "To", "ft", model.length_ft, "") +
      `<div class="row"><button type="button" class="btn" data-act="br-append">Add bars</button></div>`);
  }
  if (f.widget === "points_quick") {
    const b = (act, lab) => `<button type="button" class="btn small" data-act="${act}">${esc(lab)}</button>`;
    return tool(`<div class="row" style="display:flex;flex-wrap:wrap;gap:6px">${b("pt-mid", "Midspan")}${b("pt-quarter", "Quarter points")}${b("pt-h", "h from each support")}${b("pt-loads", "At each point load")}${b("pt-tenth", "Tenth points")}</div>`);
  }
  if (f.widget === "ledge_load") {
    const sides = (o.sides || ["left", "right"]).map((s) => [s, s === "left" ? "Left ledge" : "Right ledge"]);
    return tool((sides.length > 1 ? wInput("ll", "side", "Ledge", "", sides[0][0], "", {choices: sides.concat([["both", "Both ledges (one row each)"]])}) : "") +
      wInput("ll", "off", "Load line from the stem face", "in", o.default_offset_in ?? 4, "Where the supported members bear on the ledge.") +
      wInput("ll", "D", "Superimposed dead (composite) D", "plf", 0, "") + wInput("ll", "Dnc", "Dead, non-composite Dnc", "plf", 0, "Members and topping placed before the girder acts compositely.") +
      wInput("ll", "L", "Live L", "plf", 0, "") + wInput("ll", "S", "Snow S", "plf", 0, "") +
      wInput("ll", "from", "From", "ft", 0, "") + wInput("ll", "to", "To", "ft", model.length_ft, "") +
      `<div class="row"><button type="button" class="btn" data-act="ll-add">Add ledge load</button></div>`);
  }
  if (f.widget === "point_series") {
    return tool(wInput("ps", "first", "First reaction at", "ft", 2.5, "From the left end.") + wInput("ps", "sp", "Spacing", "ft", 5, "Tee stem spacing along the spandrel.") +
      wInput("ps", "n", "Number of reactions", "", "", "Blank = fill to the right end.") +
      wInput("ps", "D", "Dead D per reaction", "kip", 0, "") + wInput("ps", "Dnc", "Dead, non-composite Dnc per reaction", "kip", 0, "") +
      wInput("ps", "L", "Live L per reaction", "kip", 0, "") + wInput("ps", "S", "Snow S per reaction", "kip", 0, "") +
      wInput("ps", "off", "Bearing line from the wall face", "in", (getPath(model, o.ledge_path || "section.flange_width") || 8) / 2, "Eccentricity = wall thickness / 2 + this, toward the ledge (+).") +
      wInput("ps", "replace", "Replace the existing point loads", "", false, "", {check: true}) +
      `<div class="row"><button type="button" class="btn" data-act="ps-add">Add reactions</button></div>`);
  }
  return "";
}

let srRows = [];
function stemRowKeys() {
  return (model.strands?.list || []).filter((s) => !(s.drape_x1_ft != null || s.profile)).map((s) => (+s.y_in).toFixed(3)).sort().join(",");
}
function stemRowsSummary() {
  const list = model.strands?.list || [];
  const draped = list.filter((s) => s.drape_x1_ft != null || s.profile).length;
  return `${plural(list.length, "strand")}, Aps ${list.reduce((a, s) => a + (+s.area_in2 || 0), 0).toFixed(3)} in²${draped ? `, ${draped} draped (edit under More options)` : ""}`;
}
let srMode = "stem";
let srIdRemap = null;   // old strand index -> new, after strands were removed (see rerender)   // stem: one strand per stem (double tee); girder: n strands across a row
function stemRowsHTML(f) {
  srMode = f.widget === "girder_rows" ? "girder" : "stem";
  const G = srMode === "girder";
  const list = model.strands?.list || [];
  const rows = new Map();
  list.forEach((s, i) => {
    if (s.drape_x1_ft != null || s.profile) return;
    const k = (+s.y_in).toFixed(3);
    if (!rows.has(k)) rows.set(k, {y: +s.y_in, idx: [], ds: new Set(), de: new Set(), d: new Set()});
    const r = rows.get(k); r.idx.push(i); r.ds.add(+(s.debond_start_in || 0)); r.de.add(+(s.debond_end_in || 0)); r.d.add(+s.diameter_in);
  });
  const sorted = [...rows.values()].sort((a, b) => a.y - b.y);
  for (const r of sorted) { const xs = r.idx.map((i) => +list[i].x_in).sort((a, b) => a - b); r.xl = xs[0]; r.xr = xs[xs.length - 1]; }
  const nStem = (model.section?.stems) || 2;
  const one = (set) => set.size === 1 ? [...set][0] : "";
  const inp = (id, k, val, label, ph = "") => `<td><input type="text" inputmode="decimal" id="sr_${id}_${k}" data-sr="${id}" data-k="${k}" value="${esc(val)}" placeholder="${ph}" aria-label="${esc(label)}"></td>`;
  // ids follow the row's first strand (stable while heights are edited and rows re-sort)
  const body = sorted.map((r, k) => {
    const id = r.idx[0], R = `Row ${k + 1}`;
    const sz = r.d.size === 1 ? strandSizeOf([...r.d][0]) : null;
    const mid = G ? inp(id, "n", r.idx.length, `${R}: number of strands`) + inp(id, "xl", +r.xl.toFixed(3), `${R}: first strand x (in)`) + inp(id, "xr", +r.xr.toFixed(3), `${R}: last strand x (in)`) +
        `<td><select id="sr_${id}_sz" data-sr="${id}" data-k="sz" aria-label="${R}: strand size">${sz ? "" : `<option value="" selected>mixed</option>`}${STRAND_DIAS.map(([d, , l]) => `<option value="${d}" ${sz && sz[0] === d ? "selected" : ""}>${esc(l)}</option>`).join("")}</select></td>`
      : `<td class="idx" style="text-align:left">${r.idx.length === nStem ? `${r.idx.length}, one per stem` : `${r.idx.length} <span class="muted">(member has ${nStem} stems)</span>`}</td>`;
    return `<tr><th scope="row" class="idx">${k + 1}</th>${inp(id, "y", r.y, `${R}: height (in)`)}${mid}
    ${inp(id, "ds", one(r.ds), `${R}: debond left (in)`, r.ds.size > 1 ? "mixed" : "")}${inp(id, "de", one(r.de), `${R}: debond right (in)`, r.de.size > 1 ? "mixed" : "")}
    <td><button type="button" class="btn ghost small danger" tabindex="-1" data-srdel="${id}" title="Delete this row" aria-label="Delete strand row ${k + 1} (${r.idx.length} strands at ${r.y} in)">✕</button></td></tr>`; }).join("");
  srRows = sorted;
  const iss = allIssues().filter((i) => i.path === "strands.list");
  const head = G ? `<th scope="col">Strands</th><th scope="col">First x <span class="u">(in)</span></th><th scope="col">Last x <span class="u">(in)</span></th><th scope="col">Size</th>` : `<th scope="col">Strands</th>`;
  const ncol = G ? 9 : 6;
  return `<div class="field tblfield"><div class="lab" id="sr_l">${esc(f.label)}</div><p class="help">${esc(f.help)} ${G ? "Strands are spaced evenly from the first to the last x (from the left edge). " : "Heights from the bottom of the stems; "}Debond lengths from each end.</p>
    <div class="tblwrap" id="sr_w"><table class="tbl" aria-labelledby="sr_l"><thead><tr><th scope="col">#</th><th scope="col">Height <span class="u">(in)</span></th>${head}<th scope="col">Debond left <span class="u">(in)</span></th><th scope="col">Debond right <span class="u">(in)</span></th><th scope="col"><span class="sr-only">Delete</span></th></tr></thead><tbody>${body || `<tr><td colspan="${ncol}" class="empty-row">No strand rows.</td></tr>`}</tbody></table></div>
    <div class="tbl-foot"><label for="sr_new">New row at height</label><div class="inp" style="max-width:9rem"><input type="text" inputmode="decimal" id="sr_new" autocomplete="off"><span class="unit">in</span></div>
      <button type="button" class="btn small" data-act="sr-add" aria-label="Add a strand row at that height">+ Add row</button>
      ${sorted.length ? `<label for="sr_delsel" class="sr-del-l">Delete row</label><select id="sr_delsel" style="max-width:10rem">${sorted.map((r, k) => `<option value="${r.idx[0]}">${k + 1}: ${r.y} in (${r.idx.length})</option>`).join("")}</select><button type="button" class="btn small ghost danger" data-act="sr-del">Delete</button>` : ""}
      <span class="sum" id="sr_sum">${stemRowsSummary()}</span></div>
    <div class="msg ${fieldCls(iss)}" id="sr_m">${msgInner(iss)}</div></div>`;
}

function polygonHTML(f) {
  const s = model.section || {};
  const txt = (pts) => (pts || []).map((p) => p.join(", ")).join("\n");
  const iss = allIssues().filter((i) => i.path === "section");
  return `<div class="field" data-field="section"><label for="polyOutline">Outline points</label><p class="help">${esc(f.help)}</p><textarea class="poly" id="polyOutline" data-poly="outline" rows="10">${esc(txt(s.outline))}</textarea>
    <div class="msg ${fieldCls(iss)}" id="poly_m">${msgInner(iss)}</div></div>
    <div class="field"><label for="polyVoids">Voids</label><p class="help">Openings inside the outline. Blank line between voids.</p><textarea class="poly" id="polyVoids" data-poly="voids" rows="4">${esc((s.voids || []).map(txt).join("\n\n"))}</textarea></div>
    <div class="field"><label for="polyShear">Shear webs</label><p class="help">Polygons counted for bw·d; blank = the whole outline.</p><textarea class="poly" id="polyShear" data-poly="shear" rows="4">${esc((s.shear || []).map(txt).join("\n\n"))}</textarea></div>`;
}

function widgetAction(act) {
  const L = model.length_ft;
  model.strands = model.strands || {}; model.strands.list = model.strands.list || [];
  if (act === "sp-append" || act === "sp-replace") {
    const ys = listN(wv("sp", "rows", "")), dia = wn("sp", "dia", 0.5), pull = wn("sp", "pull", 0.7), deb = wn("sp", "deb", 0);
    const area = (STRAND_DIAS.find((d) => d[0] === dia) || [0, 0.153])[1];
    let xs;
    if (wv("sp", "mode", "grid") === "stem") xs = stemCentres();
    else { const n = Math.max(1, Math.round(wn("sp", "cols", 1))), a = wn("sp", "xl", 0), b = wn("sp", "xr", a); xs = n === 1 ? [a] : Array.from({length: n}, (_, i) => a + (b - a) * i / (n - 1)); }
    if (!ys.length) return status("Enter at least one row height", true);
    if (act === "sp-replace" && model.strands.list.length && !confirm(`Replace all ${model.strands.list.length} strands with ${ys.length * xs.length} new strands? (Undo with Ctrl+Z)`)) return;
    pushUndo(act === "sp-replace" ? "strands replaced" : "strands added");
    const out = [];
    for (const y of ys) for (const x of xs) out.push({x_in: +x.toFixed(4), y_in: y, area_in2: area, diameter_in: dia, pull, debond_start_in: deb, debond_end_in: deb});
    model.strands.list = act === "sp-replace" ? out : model.strands.list.concat(out);
    status(`${plural(out.length, "strand")} ${act === "sp-replace" ? "placed" : "added"}`);
  } else if (act === "br-append") {
    pushUndo("bars added");
    const [a, d] = BAR[wv("br", "size", "5")], y = wn("br", "y", 2), n = Math.max(1, Math.round(wn("br", "n", 1)));
    const x0 = wn("br", "xl", 0), x1 = wn("br", "xr", x0), s0 = wn("br", "from", 0), s1 = wn("br", "to", L);
    const xs = n === 1 ? [x0] : Array.from({length: n}, (_, i) => x0 + (x1 - x0) * i / (n - 1));
    model.mild = model.mild || {}; model.mild.bars = (model.mild.bars || []).concat(xs.map((x) => ({x_in: +x.toFixed(4), y_in: y, area_in2: a, diameter_in: d, start_ft: s0, end_ft: s1, start_anchor: "straight", end_anchor: "straight"})));
    status(`${plural(xs.length, "bar")} added`);
  } else if (act === "ll-add") {
    pushUndo("ledge load added");
    const o = P.ledge || {};
    const sw = getPath(model, o.stem_width_path || "section.stem_width") || 0;
    const e = sw / 2 + wn("ll", "off", 4);
    const side = wv("ll", "side", (o.sides || ["left"])[0]);
    const sides = side === "both" ? ["left", "right"] : [side];
    model.loads = model.loads || {}; model.loads.lines = model.loads.lines || [];
    for (const sd of sides) {
      const row = {start_ft: wn("ll", "from", 0), end_ft: wn("ll", "to", L), ecc_in: +(sideSign(sd) * e).toFixed(4)};
      for (const c of ["D", "Dnc", "L", "S"]) { const v = wn("ll", c, 0); if (v) row[c + "_plf"] = v; }
      model.loads.lines.push(row);
    }
    status(`${plural(sides.length, "ledge load")} added (eccentricity ${sides.map((s) => (sideSign(s) > 0 ? "+" : "−") + e.toFixed(2)).join(", ")} in)`);
  } else if (act === "ps-add") {
    const wall = getPath(model, "section.stem_thickness") || 8;
    const e = wall / 2 + wn("ps", "off", 4);   // + = toward the ledge
    const first = wn("ps", "first", 2.5), sp = Math.max(0.1, wn("ps", "sp", 5)), n = wn("ps", "n", null);
    const pts = [];
    for (let x = first, k = 0; x < L - 1e-6 && (n == null || k < n); x += sp, k++) {
      const p = {x_ft: +x.toFixed(4), ecc_in: +e.toFixed(4)};
      for (const c of ["D", "Dnc", "L", "S"]) { const v = wn("ps", c, 0); if (v) p[c + "_k"] = v; }
      pts.push(p);
    }
    model.loads = model.loads || {};
    if (wv("ps", "replace", false) && (model.loads.points || []).length && !confirm(`Replace the ${model.loads.points.length} existing point loads?`)) return;
    pushUndo("reactions added");
    model.loads.points = (wv("ps", "replace", false) ? [] : (model.loads.points || [])).concat(pts);
    status(`${plural(pts.length, "reaction")} added`);
  } else if (act.startsWith("pt-")) {
    pushUndo("analysis points added");
    const b = model.bearing || {}, a = (b.start_in || 0) / 12, e = L - (b.end_in || 0) / 12, sp = e - a, h = (pv?.depth || 0) / 12;
    let add = [];
    if (act === "pt-mid") add = [[a + sp / 2, "midspan"]];
    if (act === "pt-quarter") add = [[a + sp / 4, "quarter point"], [a + 3 * sp / 4, "quarter point"]];
    if (act === "pt-tenth") add = Array.from({length: 9}, (_, k) => [a + sp * (k + 1) / 10, `0.${k + 1} span`]);
    if (act === "pt-h") add = [[a + h, "h from support"], [e - h, "h from support"]];
    if (act === "pt-loads") add = (model.loads?.points || []).map((p) => [p.x_ft ?? L / 2, "point load"]);
    model.analysis_points = model.analysis_points || [];
    const have = new Set(model.analysis_points.map((p) => (+p.x_ft).toFixed(3)));
    add = add.filter(([x]) => x >= 0 && x <= L && !have.has(x.toFixed(3)));
    for (const [x, lab] of add) model.analysis_points.push({x_ft: +x.toFixed(4), label: lab});
    model.analysis_points.sort((p, q) => p.x_ft - q.x_ft);
    status(add.length ? `${plural(add.length, "point")} added` : "Those points are already in the list");
  } else if (act === "sr-del") {
    const id = +$("sr_delsel").value; const r = srRows.find((q) => q.idx[0] === id); if (!r) return;
    pushUndo(`Strand row at ${r.y} in deleted`);
    const drop = new Set(r.idx);
    model.strands.list = model.strands.list.filter((_, i) => !drop.has(i));
    statusHTML(undoHTML(`Strand row at ${r.y} in deleted`));
    changed(); setTimeout(() => ($("sr_delsel") || $("sr_new"))?.focus(), 0); return;
  } else if (act === "sr-add") {
    const y = parseFloat($("sr_new").value);
    if (isNaN(y)) return status("Enter the row height", true);
    const last = model.strands.list.filter((s) => s.drape_x1_ft == null).slice(-1)[0] || {area_in2: 0.153, diameter_in: 0.5, pull: model.strands.pull ?? 0.7};
    let xs = stemCentres();
    if (srMode === "girder") { const L = barLayout(y); xs = L.xs.length > 1 ? L.xs : [L.xs[0]]; }
    pushUndo(`strand row at ${y} in added`);
    for (const x of xs) model.strands.list.push({x_in: +x.toFixed(4), y_in: y, area_in2: last.area_in2, diameter_in: last.diameter_in, pull: last.pull ?? model.strands.pull ?? 0.7, debond_start_in: 0, debond_end_in: 0});
    $("sr_new").value = ""; $("sr_new").defaultValue = "";
    status(`Row at ${y} in added`);
    changed(); setTimeout(() => $("sr_new")?.focus(), 0); return;
  } else return;
  changed();
}

// ---------------------------------------------------------------- events
document.addEventListener("click", (e) => {
  const t = e.target.closest("button, [data-nav], [data-view]");
  if (!t) return;
  if (t.dataset.nav) { goSection(t.dataset.nav); return; }
  if (t.dataset.view) { setView(t.dataset.view); return; }
  if (t.dataset.act === "analyze") { analyze(); return; }
  if (t.dataset.act === "undo") { undoDelete(); return; }
  if (t.dataset.act === "rename") { if (pendingName) { model.name = pendingName; $("designName").value = pendingName; const nf = $("f_name"); if (nf) { nf.value = pendingName; nf.defaultValue = pendingName; } status(`Renamed to “${pendingName}”`); pendingName = null; changed(); } return; }
  if (t.dataset.act) { widgetAction(t.dataset.act); return; }
  if (t.dataset.add) {
    const f = findField(t.dataset.add); const arr = getPath(model, f.path) || [];
    arr.push(newRow(f)); setPath(model, f.path, arr);
    const i = arr.length - 1;
    openRows.add(`${f.path}#${i}`);
    changed();
    setTimeout(() => { const inp = document.querySelector(`#card_${pid(f.path)}_${i} input, #card_${pid(f.path)}_${i} select`); if (inp) { inp.focus(); inp.scrollIntoView({block: "nearest"}); } }, 20);
    status(`${f.row_label[0].toUpperCase() + f.row_label.slice(1)} ${i + 1} added`);
    return;
  }
  if (t.dataset.edit) {
    const k = `${t.dataset.edit}#${t.dataset.i}`;
    const wasOpen = openRows.has(k);
    wasOpen ? openRows.delete(k) : openRows.add(k);
    rerender();
    const b = document.querySelector(`[data-edit="${CSS.escape(t.dataset.edit)}"][data-i="${t.dataset.i}"]`);
    if (!wasOpen) { const inp = document.querySelector(`#card_${pid(t.dataset.edit)}_${t.dataset.i} input, #card_${pid(t.dataset.edit)}_${t.dataset.i} select`); (inp || b)?.focus(); }
    else b?.focus();
    return;
  }
  if (t.dataset.del) {
    const path = t.dataset.del, i = +t.dataset.i, f = findField(path);
    const arr = getPath(model, path); const [row] = arr.splice(i, 1);
    undoStack.push({label: `${f.row_label} ${i + 1} deleted`, model: (() => { const m = clone(model); const a = getPath(m, path); a.splice(i, 0, clone(row)); return m; })()});
    clearRowState(path);
    serverIssues = serverIssues.filter((m) => m.path !== path);
    changed(); rerender();
    const next = document.querySelector(`[data-edit="${CSS.escape(path)}"][data-i="${Math.min(i, arr.length - 1)}"]`) || document.querySelector(`[data-add="${CSS.escape(path)}"]`);
    next?.focus();
    statusHTML(undoHTML(`${f.row_label[0].toUpperCase() + f.row_label.slice(1)} ${i + 1} deleted`));
    const foot = document.querySelector(`[data-add="${CSS.escape(path)}"]`)?.parentElement;
    if (foot && !foot.querySelector("[data-act=undo]")) foot.insertAdjacentHTML("beforeend", `<button type="button" class="btn small ghost" data-act="undo">Undo delete</button>`);
    return;
  }
  if (t.dataset.clear) {
    const f = findField(t.dataset.clear);
    const n = (getPath(model, t.dataset.clear) || []).length;
    if (confirm(`Remove all ${plural(n, f.row_label)}? (Undo with Ctrl+Z)`)) { pushUndo(`${plural(n, f.row_label)} removed`); setPath(model, t.dataset.clear, []); clearRowState(t.dataset.clear); changed(); statusHTML(undoHTML(`${plural(n, f.row_label)} removed`)); }
    return;
  }
  if (t.dataset.grp) {
    const f = findField(t.dataset.grp); const g = (f.groups || []).find((x) => x.id === t.dataset.g);
    const rows = getPath(model, f.path) || [];
    groupToggles[f.path] = groupToggles[f.path] || {};
    groupToggles[f.path][g.id] = !groupOn(f, g, rows);
    rerender(); const b = document.querySelector(`[data-grp="${CSS.escape(f.path)}"][data-g="${g.id}"]`); if (b) b.focus();
    return;
  }
  if (t.dataset.srdel != null) {
    const r = srRows.find((q) => q.idx[0] === +t.dataset.srdel); if (!r) return;
    pushUndo(`Strand row at ${r.y} in deleted`);
    const drop = new Set(r.idx);
    model.strands.list = model.strands.list.filter((_, i) => !drop.has(i)); changed();
    statusHTML(`Strand row at ${r.y} in deleted. <button type="button" class="btn small" data-act="undo">Undo</button>`);
    setTimeout(() => $("sr_new")?.focus(), 0);
    return;
  }
});
function clearRowState(path) { for (const k of [...openRows]) if (k.startsWith(path + "#")) openRows.delete(k); for (const k of Object.keys(rawInvalid)) if (k.startsWith(path + "#")) delete rawInvalid[k]; }
function undoDelete() {
  const u = undoStack.pop();
  if (!u) { status("Nothing to undo"); return; }
  model = u.model; rawInvalid = {}; openRows.clear();
  status(`Undone: ${u.label}${undoStack.length ? ` (${undoStack.length} more)` : ""}`);
  changed(); queueRerender();
}
document.addEventListener("toggle", (e) => {
  const d = e.target;
  if (d.tagName === "DETAILS" && d.id.startsWith("more_")) { const id = d.id.slice(5); d.open ? openMore.add(id) : openMore.delete(id); }
}, true);
document.addEventListener("input", (e) => { const t = e.target; if (t.dataset.w) wState[t.dataset.w] = t.type === "checkbox" ? t.checked : t.value; });

function parsePoints(s) {
  const pts = s.trim() ? s.trim().split(/\s*[;\n]\s*/).filter(Boolean).map((l) => l.split(/[,\s]+/).filter(Boolean).map(Number)) : [];
  if (pts.some((p) => p.length !== 2 || p.some((x) => isNaN(x)))) return null;
  return pts;
}

document.addEventListener("change", (e) => {
  const t = e.target;
  if (t.matches("input[type=text], textarea")) t.defaultValue = t.value;   // committed
  if (t.dataset.w) { wState[t.dataset.w] = t.type === "checkbox" ? t.checked : t.value; if (t.dataset.w === "w_sp_mode") queueRerender(); return; }
  if (t.id === "designName") { model.name = t.value; const nf = $("f_name"); if (nf) { nf.value = t.value; nf.defaultValue = t.value; } changed(); return; }
  if (t.dataset.toggle) {
    const f = findField(t.dataset.toggle);
    const name = f.check;
    model.extras = model.extras || {};
    if (t.checked) {
      if (model.extras[name]) delete model.extras[name].enabled;
      else {
        const d = clone(f.defaults || {});
        for (const [p, src] of Object.entries(f.default_from || {})) { const v = getPath(model, src); if (v != null) setPath(d, p.slice(`extras.${name}.`.length), v); }
        model.extras[name] = d;
      }
    } else if (model.extras[name]) model.extras[name].enabled = false;
    changed(); return;
  }
  if (t.dataset.poly) {
    const parse = (s) => s.trim() ? s.trim().split(/\n\s*\n/).map((b) => b.trim().split("\n").map((l) => l.split(/[,;\s]+/).filter(Boolean).map(Number))) : [];
    const k = t.dataset.poly; const v = parse(t.value);
    model.section[k] = k === "outline" ? (v[0] || []) : v;
    changed(); return;
  }
  if (t.dataset.sr != null && t.dataset.k === "sz") {
    const r = srRows.find((q) => q.idx[0] === +t.dataset.sr); const s = strandSizeOf(parseFloat(t.value));
    if (!r || !s) return;
    pushUndo("strand size changed");
    for (const i of r.idx) { model.strands.list[i].diameter_in = s[0]; model.strands.list[i].area_in2 = s[1]; }
    changed(); return;
  }
  if (t.dataset.sr != null) {
    const r = srRows.find((q) => q.idx[0] === +t.dataset.sr); if (!r) return;
    const blank = t.value.trim() === "";
    const v = blank ? (t.dataset.k === "y" ? NaN : 0) : parseFloat(t.value);
    if (isNaN(v)) { t.setAttribute("aria-invalid", "true"); return status(blank ? "Enter the row height" : `“${t.value}” is not a number`, true); }
    t.removeAttribute("aria-invalid");
    if (t.dataset.k === "y" && Math.abs(v - r.y) > 1e-9) {
      const other = srRows.find((q) => q !== r && Math.abs(q.y - v) < 1e-6);
      if (other && !confirm(`A strand row is already at ${v} in. Merge the ${plural(r.idx.length, "strand")} into that row?`)) { t.value = r.y; t.defaultValue = String(r.y); return; }
      pushUndo("Strand row height changed");
    }
    const k = t.dataset.k, L = model.strands.list;
    if (k === "n" || k === "xl" || k === "xr") {   // girder rows: count and x range, strands evenly spaced
      // the row as the model holds it now (the cached rows are only refreshed when the form is rebuilt)
      const y0 = L[r.idx[0]].y_in;
      let idx = L.map((s, i) => i).filter((i) => !(L[i].drape_x1_ft != null || L[i].profile) && Math.abs(L[i].y_in - y0) < 1e-9)
        .sort((a, b) => L[a].x_in - L[b].x_in);
      r.xl = L[idx[0]].x_in; r.xr = L[idx[idx.length - 1]].x_in;
      const n = k === "n" ? Math.round(v) : idx.length;
      if (n < 1) { t.setAttribute("aria-invalid", "true"); return status("A row needs at least one strand (delete the row instead)", true); }
      pushUndo("strand row changed");
      const xl = k === "xl" ? v : r.xl, xr = k === "xr" ? v : r.xr;
      if (n > idx.length) { for (let q = idx.length; q < n; q++) { L.push(clone(L[idx[0]])); idx.push(L.length - 1); } }
      let drop = new Set();
      if (n < idx.length) { const keep = idx.slice().sort((a, b) => a - b).slice(0, n); drop = new Set(idx.filter((i) => !keep.includes(i))); idx = idx.filter((i) => !drop.has(i)); }
      idx.sort((a, b) => a - b).forEach((i, q) => { L[i].x_in = +(n === 1 ? xl : xl + (xr - xl) * q / (n - 1)).toFixed(4); });
      if (drop.size) {
        // strand-row ids are strand indices: remember how the remaining ones shift so focus stays in its row
        let shift = 0; srIdRemap = {};
        L.forEach((_, i) => { if (drop.has(i)) shift++; else if (shift) srIdRemap[i] = i - shift; });
        model.strands.list = L.filter((_, i) => !drop.has(i));
      }
      changed(); return;
    }
    for (const i of r.idx) {
      const s = L[i];
      if (k === "y") s.y_in = v; else if (k === "ds") s.debond_start_in = v; else s.debond_end_in = v;
    }
    changed(); return;
  }
  if (t.dataset.ledgeside) {
    const row = getPath(model, t.dataset.ledgeside)[+t.dataset.i];
    const L = P.ledge, side = t.value, mk = `${t.dataset.ledgeside}#${t.dataset.i}`;
    if (Math.abs(+row.ecc_in || 0) > 0) eccMemo[mk] = Math.abs(+row.ecc_in);   // arrowing through the options keeps a custom value
    if (side === "stem") row.ecc_in = 0;
    else if (side !== "other") {
      const sw = getPath(model, L.stem_width_path) || 0;
      const mag = Math.abs(+row.ecc_in || 0) || eccMemo[mk] || +(sw / 2 + (L.default_offset_in ?? 4)).toFixed(4);
      row.ecc_in = sideSign(side) * mag;
      groupToggles[t.dataset.ledgeside] = groupToggles[t.dataset.ledgeside] || {}; groupToggles[t.dataset.ledgeside].ecc = true;
    }
    const ei = $(`c_${pid(t.dataset.ledgeside)}_${t.dataset.i}_ecc_in`); if (ei) { ei.value = row.ecc_in; ei.defaultValue = String(row.ecc_in); }
    changed(); return;
  }
  if (t.dataset.tpath) {
    const tp = t.dataset.tpath, i = +t.dataset.i;
    const row = getPath(model, tp)[i];
    const k = t.dataset.k, ct = t.dataset.ct, rk = `${tp}#${i}#${k}`;
    delete rawInvalid[rk];
    if (ct === "bool") setPath(row, k, t.checked);
    else if (ct === "choice" || ct === "text") setPath(row, k, t.value);
    else if (ct === "bar_size") {
      if (t.value) { const n = +t.value.slice(1); row.area_in2 = BAR[n][0]; row.diameter_in = BAR[n][1]; syncCell(tp, i, "area_in2", row.area_in2); syncCell(tp, i, "diameter_in", row.diameter_in); }
    } else if (ct === "strand_size") {
      const d = parseFloat(t.value); const s = strandSizeOf(d);
      if (s) { row.diameter_in = s[0]; row.area_in2 = s[1]; syncCell(tp, i, "area_in2", row.area_in2); }
    } else if (ct === "points") {
      const pts = parsePoints(t.value);
      if (pts == null) rawInvalid[rk] = t.value;
      else if (!pts.length) delete row[k]; else setPath(row, k, pts);
    } else if (ct === "intlist") {
      const s = t.value.trim(); const v = s ? s.split(/[,;\s]+/).map(Number) : [];
      if (v.some((x) => !Number.isInteger(x))) rawInvalid[rk] = t.value; else setPath(row, k, v);
    } else {
      const s = t.value.trim().replace(/,/g, "");
      if (s === "") delPath(row, k);
      else { const v = Number(s); if (isNaN(v)) rawInvalid[rk] = t.value; else setPath(row, k, v); }
    }
    if (rawInvalid[rk] != null) { t.setAttribute("aria-invalid", "true"); openRows.add(`${tp}#${i}`); } else t.removeAttribute("aria-invalid");
    if (k === "area_in2" && tp === "mild.bars") { const sz = $(`c_${pid(tp)}_${i}_size`); if (sz) sz.value = barSizeOf(row.area_in2); }
    changed(); return;
  }
  if (t.dataset.path) {
    const f = findField(t.dataset.path); const p = t.dataset.path;
    let v;
    delete rawInvalid[p];
    if (t.dataset.kind === "bool") v = t.checked;
    else if (t.dataset.kind === "choice") v = JSON.parse(t.value);
    else if (t.dataset.kind === "text") v = t.value;
    else {
      const s = t.value.trim().replace(/,/g, "");
      if (s === "") v = (f && f.nullable) ? null : undefined;
      else { v = Number(s); if (isNaN(v)) { rawInvalid[p] = t.value; changed(); return; } if (f && f.scale) v = v / f.scale; }
    }
    const before = getPath(model, p);
    if (v === undefined) delPath(model, p); else setPath(model, p, v);
    if (p === "length_ft" && typeof v === "number" && typeof before === "number" && v !== before) offerRename(before, v);
    for (const m of (f && f.mirror) || []) { if (v === undefined) delPath(model, m); else setPath(model, m, v); }
    if (p === "name") $("designName").value = model.name || "";
    changed();
  }
});
// the design name usually carries the length ("..., 50 ft"): offer to keep it in step
let pendingName = null;
function offerRename(oldL, newL) {
  const nm = model.name || "";
  const re = new RegExp(`(^|[^\\d.])${String(+oldL).replace(".", "\\.")}(\\s*(?:ft|'|-?foot))`);
  if (!re.test(nm)) return;
  pendingName = nm.replace(re, `$1${+newL}$2`);
  statusHTML(`Length changed. Rename the design to “${esc(pendingName)}”? <button type="button" class="btn small" data-act="rename">Rename</button>`);
}
function syncCell(tp, i, k, v) { const e = $(`c_${pid(tp)}_${i}_${pid(k)}`); if (e) { e.value = v; e.defaultValue = String(v); } }

document.addEventListener("keydown", (e) => {
  if ((e.ctrlKey || e.metaKey) && e.key === "Enter") { e.preventDefault(); document.activeElement?.blur?.(); setTimeout(analyze, 0); }
  if ((e.ctrlKey || e.metaKey) && (e.key === "s" || e.key === "S")) { e.preventDefault(); save(); }
  if ((e.ctrlKey || e.metaKey) && !e.shiftKey && (e.key === "z" || e.key === "Z")) {
    const a = e.target;   // text fields keep their own typing undo while they hold uncommitted text
    if (a.matches?.("input[type=text], textarea") && a.value !== a.defaultValue) return;
    if (undoStack.length) { e.preventDefault(); undoDelete(); }
  }
  if (e.key === "Enter" && e.target.id === "sr_new") { e.preventDefault(); widgetAction("sr-add"); }
  // result tabs: arrow keys move between tabs (roving tabindex)
  const tab = e.target.closest?.("[role=tab][data-rtab]");
  if (tab && ["ArrowLeft", "ArrowRight", "Home", "End"].includes(e.key)) {
    e.preventDefault();
    const tabs = [...document.querySelectorAll("[role=tab][data-rtab]")]; let k = tabs.indexOf(tab);
    k = e.key === "Home" ? 0 : e.key === "End" ? tabs.length - 1 : (k + (e.key === "ArrowRight" ? 1 : -1) + tabs.length) % tabs.length;
    selectTab(tabs[k].dataset.rtab, true);
  }
});
window.addEventListener("beforeunload", (e) => { if (unsaved && model) { e.preventDefault(); e.returnValue = ""; } });

function goSection(id) {
  cur = id; view = "inputs"; applyView();
  renderSection(); renderNav();
  window.scrollTo(0, 0);
  const h = $("secHead"); if (h) h.focus({preventScroll: true});
  store.set("precast.section." + KEY, cur);
}

// ---------------------------------------------------------------- change handling, preview, validation
let timer = null;
function changed() {
  dirty = true; unsaved = true;
  if (result && !stale) { stale = true; $("staleText").hidden = false; }
  cIssues = clientIssues();
  if (view === "inputs") { if (sig() !== lastSig) queueRerender(); else updateInPlace(); }
  renderNav();
  clearTimeout(timer); timer = setTimeout(refresh, 300);
}
let refreshSeq = 0;
async function refresh() {
  const seq = ++refreshSeq;
  const m = clone(model);
  const [v, p] = await Promise.allSettled([api("/api/validate", m), api("/api/preview", m)]);
  if (seq !== refreshSeq) return;
  if (v.status === "fulfilled") serverIssues = v.value.issues || [];
  if (p.status === "fulfilled") { pv = p.value; drawAll(); }
  else $("secDesc").innerHTML = `<span class="err">Drawing not updated — ${esc(p.reason.message.replace(/^\w+Error: /, ""))}</span>`;
  cIssues = clientIssues();
  if (view === "inputs") { if (sig() !== lastSig) queueRerender(); else updateInPlace(); }
  renderNav();
}

function status(s, bad) { const e = $("statusText"); e.textContent = s; e.style.color = bad ? "var(--bad)" : ""; }
function statusHTML(h) { const e = $("statusText"); e.innerHTML = h; e.style.color = ""; }

// ---------------------------------------------------------------- drawings
function drawAll() {
  if (!pv) return;
  drawSection(pv);
  drawElevation(pv.elevation);
  drawProps(pv);
}
function ledgeOrigin(p, x0, x1) {
  const L = P.ledge, s = model.section || {};
  if (!L) return null;
  if (L.origin === "wall") {
    const t = s.stem_thickness || 8;
    return (s.flange_side || "right") === "right" ? x0 + t / 2 : x1 - t / 2;
  }
  const fw = s.flange_width ?? (x1 - x0), sw = s.stem_width ?? 0;
  return x0 + (s.stem_from_right == null ? fw / 2 : fw - s.stem_from_right - sw / 2);
}
function ledgeDir() {   // drawing direction (+1 right, -1 left) of a positive eccentricity
  const L = P.ledge; if (!L) return 1;
  if (L.positive === "right") return 1;
  const side = L.sides ? L.sides[0] : (getPath(model, L.side_path) || "right");
  return side === "right" ? 1 : -1;
}
function topAt(p, x) {
  let best = null;
  for (const poly of p.solids) for (let k = 0; k < poly.length; k++) {
    const [a, b] = [poly[k], poly[(k + 1) % poly.length]];
    if ((a[0] <= x && b[0] >= x) || (b[0] <= x && a[0] >= x)) {
      const y = a[0] === b[0] ? Math.max(a[1], b[1]) : a[1] + (x - a[0]) * (b[1] - a[1]) / (b[0] - a[0]);
      if (best == null || y > best) best = y;
    }
  }
  return best;
}
function drawSection(p) {
  const all = p.solids.flat().concat(p.topping.flat());
  const xs = all.map((q) => q[0]), ys = all.map((q) => q[1]);
  const x0 = Math.min(...xs), x1 = Math.max(...xs), y0 = Math.min(...ys), y1 = Math.max(...ys);
  const W = 520, H = 300, pad = 30;
  const s = Math.min((W - 2 * pad - 40) / (x1 - x0 || 1), (H - 2 * pad) / (y1 - y0 || 1));
  const ox = (W - 40 - s * (x1 - x0)) / 2, oy = (H - s * (y1 - y0)) / 2;
  const X = (x) => ox + (x - x0) * s, Y = (y) => H - oy - (y - y0) * s;
  const path = (pts) => "M" + pts.map((q) => `${X(q[0]).toFixed(1)},${Y(q[1]).toFixed(1)}`).join("L") + "Z";
  let g = "";
  for (const t of p.topping) g += `<path d="${path(t)}" fill="var(--topping)" stroke="var(--concrete-edge)" stroke-width="1"/>`;
  g += `<path d="${p.solids.map(path).join(" ")} ${p.voids.map(path).join(" ")}" fill="var(--concrete)" fill-rule="evenodd" stroke="var(--concrete-edge)" stroke-width="1.2"/>`;
  for (const sh of p.shear) g += `<path d="${path(sh)}" fill="none" stroke="var(--accent)" stroke-dasharray="4 3" stroke-width="1" opacity=".5"/>`;
  const r = Math.max(2.2, Math.min(5.5, 0.28 * s));
  for (const st of p.strands) {
    const c = st.pull < 0.5 ? "var(--strand2)" : "var(--strand)";
    g += st.debonded ? `<circle cx="${X(st.x)}" cy="${Y(st.y)}" r="${r}" fill="var(--panel)" stroke="${c}" stroke-width="1.8"><title>debonded strand (${st.x}, ${st.y})</title></circle>`
      : `<circle cx="${X(st.x)}" cy="${Y(st.y)}" r="${r}" fill="${c}"><title>strand (${st.x}, ${st.y}), pull ${st.pull}</title></circle>`;
    if (st.y_mid != null) g += `<circle cx="${X(st.x)}" cy="${Y(st.y_mid)}" r="${r * 0.8}" fill="none" stroke="var(--strand)" stroke-dasharray="2 2"><title>draped: ${st.y} in at the ends, ${st.y_mid.toFixed(2)} in at midspan</title></circle>`;
  }
  for (const b of p.bars || []) {
    const h = Math.max(2, Math.min(5, Math.sqrt(b.area) * 0.9 * s));
    g += `<rect x="${X(b.x) - h}" y="${Y(b.y) - h}" width="${2 * h}" height="${2 * h}" fill="${b.kind === "mesh" ? "var(--muted)" : "var(--bar)"}"><title>${b.kind} ${b.area} in² (${b.x}, ${b.y})</title></rect>`;
  }
  const cg = p.props["precast gross"];
  g += `<line x1="${X(x0) - 6}" x2="${X(x1) + 6}" y1="${Y(y0 + cg.yb)}" y2="${Y(y0 + cg.yb)}" stroke="var(--muted)" stroke-dasharray="2 4"><title>centroid, yb ${cg.yb.toFixed(2)} in</title></line>`;
  // eccentric (ledge) loads: arrows at their line of action
  const sxs = p.solids.flat().map((q) => q[0]);
  const org = ledgeOrigin(p, Math.min(...sxs), Math.max(...sxs));
  let nLedge = 0;
  if (org != null) {
    const seen = new Set();
    for (const ln of (model.loads?.lines || []).concat(model.loads?.points || [])) {
      const e = +ln.ecc_in || 0; if (!e) continue;
      const x = org + ledgeDir() * e; const k = x.toFixed(2); if (seen.has(k)) continue; seen.add(k);
      const yt = topAt(p, x) ?? y0; nLedge++;
      g += `<path d="M${X(x)},${Y(yt) - 30} V${Y(yt) - 2} m-4,-6 l4,6 l4,-6" fill="none" stroke="var(--load)" stroke-width="1.8"><title>load at ${e > 0 ? "+" : ""}${g3(e)} in from the ${P.ledge.origin === "wall" ? "wall" : "stem"} centre line</title></path>`;
    }
    g += `<line x1="${X(org)}" x2="${X(org)}" y1="${Y(y1) - 4}" y2="${Y(y0) + 4}" stroke="var(--load)" stroke-dasharray="1 3" opacity=".7"><title>centre line for eccentricities</title></line>`;
  }
  // dimensions: overall width and depth
  g += `<text x="${(X(x0) + X(x1)) / 2}" y="${Math.max(12, Y(y1) - 8)}" font-size="11" text-anchor="middle" fill="var(--muted)">width ${fmt(x1 - x0, 2)} in</text>`;
  const xd = X(x1) + 14;
  g += `<line x1="${xd}" x2="${xd}" y1="${Y(y0)}" y2="${Y(y1)}" stroke="var(--muted)" stroke-width=".8"/><line x1="${xd - 4}" x2="${xd + 4}" y1="${Y(y0)}" y2="${Y(y0)}" stroke="var(--muted)"/><line x1="${xd - 4}" x2="${xd + 4}" y1="${Y(y1)}" y2="${Y(y1)}" stroke="var(--muted)"/>`;
  g += `<text x="${xd + 5}" y="${(Y(y0) + Y(y1)) / 2}" font-size="11" fill="var(--muted)" dominant-baseline="middle">h ${fmt(y1 - y0, 2)} in</text>`;
  $("secSvg").innerHTML = `<svg viewBox="0 0 ${W} ${H}" aria-hidden="true">${g}</svg>`;
  $("secLegend").innerHTML = `<span><i style="background:var(--concrete)"></i>precast</span>${p.topping.length ? `<span><i style="background:var(--topping)"></i>topping</span>` : ""}<span><i style="background:var(--strand)"></i>strand</span><span>○ debonded</span>${p.strands.some((q) => q.y_mid != null) ? "<span>◌ draped (midspan)</span>" : ""}${(p.bars || []).length ? `<span><i style="background:var(--bar)"></i>bar</span>` : ""}<span><i style="background:none;border:1px dashed var(--accent)"></i>shear web</span>${nLedge ? `<span><i style="background:var(--load)"></i>eccentric loads</span>` : ""}`;
  $("secDesc").textContent = p.describe;
}

function drawElevation(e) {
  if (!e) return;
  const W = 640, H = 260, l = 34, r = 34, top = 78, hpx = 70;
  const L = e.L, Ht = e.H_total || e.H;
  const sx = (W - l - r) / L, sy = hpx / Math.max(Ht - (e.ymin || 0), 1);
  const X = (x) => l + x * sx, Y = (y) => top + hpx - (y - (e.ymin || 0)) * sy;
  let g = "";
  const notch = (end) => { const n = (e.extras || []).find((s) => s.type === "notch" && s.end === end); return n ? {...n, length: Math.max(n.length, 12 / sx)} : null; };
  const ns = notch("start"), ne = notch("end");
  const dd = (n) => Math.min(n.depth, e.H * 0.8);
  const pts = [[0, ns ? dd(ns) : 0], ...(ns ? [[ns.length, dd(ns)], [ns.length, 0]] : []), ...(ne ? [[L - ne.length, 0], [L - ne.length, dd(ne)], [L, dd(ne)]] : [[L, 0]]), [L, e.H], [0, e.H]];
  g += `<path d="M${pts.map((p) => `${X(p[0]).toFixed(1)},${Y(p[1]).toFixed(1)}`).join("L")}Z" fill="var(--concrete)" stroke="var(--concrete-edge)" stroke-width="1.2"/>`;
  if (e.topping > 0) g += `<rect x="${X(0)}" y="${Y(Ht)}" width="${L * sx}" height="${(Ht - e.H) * sy}" fill="var(--topping)" stroke="var(--concrete-edge)" stroke-width=".8"/>`;
  for (const s of [ns, ne]) if (s) {
    const xa = s.end === "start" ? 0 : L - s.length, xb = s.end === "start" ? s.length : L;
    g += `<rect x="${X(xa)}" y="${Y(dd(s))}" width="${(xb - xa) * sx}" height="${dd(s) * sy}" fill="none" stroke="var(--accent)" stroke-width="1.4" stroke-dasharray="3 2"><title>dap ${g3(s.length)} in long × ${g3(s.depth)} in high</title></rect>`;
    g += `<text x="${X((xa + xb) / 2)}" y="${Y(0) + 26}" font-size="10" text-anchor="middle" fill="var(--accent)">dap</text>`;
  }
  for (const z of e.stirrups || []) {
    const n = Math.min(80, Math.floor((z.x1 - z.x0) / Math.max(z.s, 1)) + 1);
    for (let k = 0; k < n; k++) { const x = X(z.x0 + k * (z.x1 - z.x0) / Math.max(n - 1, 1)); g += `<line x1="${x}" x2="${x}" y1="${Y(e.H) + 3}" y2="${Y(0) - 3}" stroke="var(--accent)" stroke-width=".7" opacity=".55"/>`; }
  }
  for (const b of e.bars || []) g += `<line x1="${X(b.x0)}" x2="${X(b.x1)}" y1="${Y(b.y)}" y2="${Y(b.y)}" stroke="${b.kind === "mesh" ? "var(--muted)" : "var(--bar)"}" stroke-width="1.4"/>`;
  for (const s of e.strands || []) {
    const prof = s.profile || [[0, s.y], [L, s.y]];
    const yAt = (x) => { if (x <= prof[0][0]) return prof[0][1]; for (let i = 1; i < prof.length; i++) if (x <= prof[i][0]) { const [a, b] = [prof[i - 1], prof[i]]; return b[0] > a[0] ? a[1] + (b[1] - a[1]) * (x - a[0]) / (b[0] - a[0]) : b[1]; } return prof[prof.length - 1][1]; };
    const seg = (x0, x1, dash) => { if (x1 <= x0) return; const xs = [x0, ...prof.map((p) => p[0]).filter((x) => x > x0 && x < x1), x1]; g += `<path d="M${xs.map((x) => `${X(x).toFixed(1)},${Y(yAt(x)).toFixed(1)}`).join("L")}" fill="none" stroke="var(--strand)" stroke-width="${dash ? 1 : 1.3}" ${dash ? 'stroke-dasharray="3 3" opacity=".6"' : ""}><title>${s.n} strand(s) at ${s.y} in${s.ds || s.de ? `, debonded ${s.ds}/${s.de} in` : ""}</title></path>`; };
    seg(0, s.ds, true); seg(s.ds, L - s.de, false); seg(L - s.de, L, true);
  }
  // supports: under the nib when the end is dapped
  e.bearings.forEach((x, k) => {
    const n = k === 0 ? ns : ne;
    const yb = n && ((k === 0 && x <= n.length) || (k === 1 && x >= L - n.length)) ? Y(dd(n)) : Y(e.ymin || 0);
    const cx = X(x);
    g += `<path d="M${cx},${yb + 1} l-8,13 h16 z" fill="var(--ink)" fill-opacity=".85"><title>support at ${(x / 12).toFixed(2)} ft</title></path><line x1="${cx - 11}" x2="${cx + 11}" y1="${yb + 16}" y2="${yb + 16}" stroke="var(--ink)" stroke-width="1.4"/>`;
  });
  // user analysis points
  (model.analysis_points || []).forEach((p, k) => {
    if (p.x_ft == null) return;
    const x = X(p.x_ft * 12);
    g += `<line x1="${x}" x2="${x}" y1="${Y(e.H) - 4}" y2="${Y(e.ymin || 0) + 22}" stroke="var(--c5)" stroke-dasharray="2 2" stroke-width="1"><title>${esc(p.label || "user point")} at ${g3(p.x_ft)} ft</title></line><text x="${x}" y="${Y(e.ymin || 0) + 32}" font-size="9" text-anchor="middle" fill="var(--c5)">P${k + 1}</text>`;
  });
  const liftCol = {stripping: "var(--c4)", transportation: "var(--c3)", erection: "var(--c1)"};
  let k = 0;
  for (const [name, xs] of Object.entries(e.lifts || {})) {
    for (const x of xs) g += `<path d="M${X(x)},${Y(Ht) - 2} v-14 m-4,4 l4,-4 l4,4" fill="none" stroke="${liftCol[name]}" stroke-width="1.4" transform="translate(${k * 4},0)"><title>${name} lift at ${(x / 12).toFixed(2)} ft</title></path>`;
    k++;
  }
  const base = Y(Ht) - 22;
  const wmax = Math.max(1, ...e.lines.map((ln) => Math.max(Math.abs(ln.w0), Math.abs(ln.w1))));
  e.lines.forEach((ln) => {
    const h0 = 6 + 26 * Math.abs(ln.w0) / wmax, h1 = 6 + 26 * Math.abs(ln.w1) / wmax;
    const ledge = Math.abs(ln.ecc) > 1e-9;
    g += `<path d="M${X(ln.x0)},${base} L${X(ln.x0)},${base - h0} L${X(ln.x1)},${base - h1} L${X(ln.x1)},${base} Z" fill="var(--load)" fill-opacity="${ledge ? .08 : .14}" stroke="var(--load)" stroke-width="1" ${ledge ? 'stroke-dasharray="4 3"' : ""}><title>${ln.cases.join("+")}: ${ln.w0.toFixed(0)}${ln.w1 !== ln.w0 ? "–" + ln.w1.toFixed(0) : ""} plf${ledge ? `, ecc ${ln.ecc} in (${ledgeWord(ln.ecc)})` : ""}</title></path>`;
  });
  for (const p of e.points) g += `<path d="M${X(p.x)},${base - 34} V${base - 2} m-4,-6 l4,6 l4,-6" fill="none" stroke="var(--load)" stroke-width="1.6"><title>${p.P.toFixed(1)} kip at ${(p.x / 12).toFixed(2)} ft${p.ecc ? `, ecc ${p.ecc} in` : ""}</title></path>`;
  for (const m of e.moments) g += `<path d="M${X(m.x) - 8},${base - 12} a8,8 0 1 1 16,0" fill="none" stroke="var(--load)" stroke-width="1.5"><title>applied moment at ${(m.x / 12).toFixed(2)} ft</title></path>`;
  const yd = H - 14;
  g += `<line x1="${X(0)}" x2="${X(L)}" y1="${yd}" y2="${yd}" stroke="var(--muted)" stroke-width=".8"/><line x1="${X(0)}" x2="${X(0)}" y1="${yd - 4}" y2="${yd + 4}" stroke="var(--muted)"/><line x1="${X(L)}" x2="${X(L)}" y1="${yd - 4}" y2="${yd + 4}" stroke="var(--muted)"/>`;
  const span = (e.bearings[1] - e.bearings[0]) / 12;
  g += `<text x="${X(L / 2)}" y="${yd - 4}" font-size="11" text-anchor="middle" fill="var(--muted)">length ${(L / 12).toFixed(2)} ft · span ${span.toFixed(2)} ft</text>`;
  $("elvSvg").innerHTML = `<svg viewBox="0 0 ${W} ${H}" aria-hidden="true">${g}</svg>`;
  const lifts = Object.keys(e.lifts || {});
  $("elvLegend").innerHTML = `<span><i style="background:var(--strand)"></i>strands (dashed = debonded)</span>${(e.bars || []).length ? `<span><i style="background:var(--bar)"></i>bars</span>` : ""}${(e.stirrups || []).length ? `<span><i style="background:var(--accent)"></i>stirrups</span>` : ""}<span><i style="background:var(--load)"></i>loads${e.lines.some((x) => x.ecc) ? " (dashed = eccentric)" : ""}</span>${ns || ne ? `<span><i style="background:none;border:1px dashed var(--accent)"></i>dap</span>` : ""}<span>▲ supports</span>${(model.analysis_points || []).length ? `<span><i style="background:var(--c5)"></i>user points P1…</span>` : ""}${lifts.map((n) => `<span><i style="background:${liftCol[n]}"></i>${n} lifts</span>`).join("")}`;
}

function drawProps(p) {
  const rows = Object.entries(p.props).map(([k, v]) => `<tr><th scope="row">${k}</th><td>${v.A.toFixed(1)}</td><td>${v.yb.toFixed(2)}</td><td>${v.I.toFixed(0)}</td><td>${v.Sb.toFixed(0)}</td><td>${v.St.toFixed(0)}</td></tr>`).join("");
  $("props").innerHTML = `<table class="props"><thead><tr><th scope="col"><span class="sr-only">Section</span></th><th scope="col">A in²</th><th scope="col">yb in</th><th scope="col">I in⁴</th><th scope="col">Sb in³</th><th scope="col">St in³</th></tr></thead><tbody>${rows}</tbody></table>
    <dl class="facts"><dt>Self weight</dt><dd>${p.self_weight_plf.toFixed(0)} plf${p.topping_plf ? `, topping ${p.topping_plf.toFixed(0)} plf` : ""}</dd>
    <dt>Strands</dt><dd>${p.strands.length}, Aps ${p.aps.toFixed(3)} in²</dd><dt>Depth</dt><dd>${fmt(p.depth, 2)} in</dd><dt>V/S</dt><dd>${p.vs.toFixed(2)} in</dd></dl>`;
}

// ---------------------------------------------------------------- analysis and results
async function analyze() {
  if (!model) return;
  const errs = clientIssues().filter((m) => m.level === "error");
  if (errs.length) { status(`Fix ${errs.length} input error(s) first: ${errs[0].message}`, true); goSection(errs[0].section); return; }
  status("Analyzing…"); $("runBtn").disabled = true;
  try {
    result = await api("/api/analyze", clone(model));
    stale = false; $("staleText").hidden = true;
    status(`Analysis complete ${new Date().toLocaleTimeString()}`);
    addRecent(KEY, model, result.verdict === "fail" ? false : true);
    updateStatusBar();
    setView("results");
  } catch (e) {
    status("Analysis failed: " + e.message, true);
    result = null; updateStatusBar();
  } finally { $("runBtn").disabled = false; }
}

const VERDICT = {pass: ["pass", "PASS"], required: ["req", "PASS — reinforcement required"], fail: ["fail", "FAIL"]};
function updateStatusBar() {
  const c = $("verdictChip");
  if (!result) { c.className = "verdict-chip none"; c.textContent = "Not analyzed"; $("govText").textContent = ""; return; }
  const [cls, txt] = VERDICT[result.verdict] || VERDICT.fail;
  c.className = "verdict-chip " + cls;
  c.textContent = (result.verdict === "fail" ? "✗ " : "✓ ") + (result.verdict === "required" ? "PASS*" : txt);
  c.title = txt;
  const g = result.governing;
  $("govText").textContent = result.verdict === "required" ? `Reinforcement required: ${result.required.map((r) => r.check).join(", ")}` : g ? `Governing: ${g.name}${g.util != null ? " " + g.util.toFixed(2) : ""}` : "";
  renderNav();
}

function ubar(u, label) {
  if (u == null) return `<span class="muted">—</span>`;
  const w = Math.min(u, 1.2) / 1.2 * 100;
  const cls = u > 1 ? "over" : u > 0.9 ? "hi" : "";
  return `<div class="ubar" role="img" aria-label="utilization ${u.toFixed(2)}${label ? " (" + esc(label) + ")" : ""}" ${label ? `title="${esc(label)}"` : ""}><div class="track"><div class="fill ${cls}" style="width:${w.toFixed(1)}%"></div><div class="one"></div></div><span class="val">${u.toFixed(2)}</span></div>`;
}
const reqText = (rq) => Object.entries(rq.required || {}).filter(([, v]) => typeof v === "number").map(([k, v]) => `${k} ${v.toFixed(3)}`).join(", ");

function renderResults() {
  const m = $("main");
  if (!result) {
    m.innerHTML = `<div class="form-head"><h1 tabindex="-1" id="secHead">Results</h1></div><div class="empty"><p>Run the analysis to see the checks.</p><button class="btn primary" data-act="analyze" type="button">▶ Analyze</button></div>` + loadTableHTML();
    return;
  }
  const r = result, g = r.governing;
  const [cls, txt] = VERDICT[r.verdict] || VERDICT.fail;
  const nFail = r.checks.filter((c) => !c.ok).length;
  let h = `<div class="form-head"><h1 tabindex="-1" id="secHead">Results <span class="n" style="font-size:14px">${esc(model.name || "")}</span></h1></div>`;
  if (stale) h += `<div class="msgs" role="status" style="color:var(--warn)">Inputs changed after this analysis — press Analyze to update.</div>`;
  let gov = "";
  if (r.verdict === "required") gov = "All checks pass with the reinforcement below provided";
  else if (g) gov = `Governing: ${esc(pr(g.name))}` + (g.util != null ? ` — utilization ${g.util.toFixed(2)}` : !g.ok ? " — not satisfied" : "");
  h += `<section class="verdict ${cls}" aria-label="Overall result"><div class="big">${esc(txt)}</div>
    <div class="gov">${gov}</div>
    <div class="sub">${g && r.verdict !== "required" ? esc(pr(g.detail)) + " · " : ""}${r.checks.length} checks, ${nFail ? `<b>${nFail} failing</b>` : "none failing"} · span ${r.span_ft.toFixed(2)} ft</div>
    ${r.required?.length ? `<ul class="req">${r.required.map((q) => `<li><b>${esc(q.check)}</b>${q.group ? ` <span class="grp">${esc(q.group)}</span>` : ""}: ${esc(reqText(q) || q.detail)}</li>`).join("")}</ul>` : ""}</section>`;
  const warns = (r.warnings || []).filter((w) => !w.startsWith("release limits"));
  const notes = (r.warnings || []).filter((w) => w.startsWith("release limits"));
  if (warns.length) h += `<ul class="msgs">${warns.map((w) => `<li class="warning">${esc(w)}</li>`).join("")}</ul>`;
  if (notes.length) h += `<ul class="msgs">${notes.map((w) => `<li class="info">Note: ${esc(w)}</li>`).join("")}</ul>`;
  h += `<h2 class="subhead">Key results for ${esc(P.title)}</h2><ul class="hl-list">${r.highlights.map((x) => `<li class="hl ${x.status}"><span class="k">${esc(x.label)}</span><span class="v">${esc(x.value)}</span><span class="d">${esc(pr(x.detail))}</span></li>`).join("")}</ul>`;
  const rank = {fail: 0, required: 1, pass: 2, info: 3};
  const rows = r.checks.slice().sort((a, b) => (rank[a.status] - rank[b.status]) || ((b.util ?? -1) - (a.util ?? -1)));
  h += `<h2 class="subhead">All checks, highest utilization first</h2><table class="checks"><thead><tr><th scope="col">Result</th><th scope="col">Check</th><th scope="col">Utilization</th><th scope="col">Value</th></tr></thead><tbody>${rows.map((c) =>
    `<tr><td class="st ${c.status}">${{pass: "✓ ok", fail: "✗ FAIL", required: "▲ REQ", info: "i"}[c.status]}</td><th scope="row">${esc(pr(c.name))}${c.group !== "member" && c.group !== "stage" ? ` <span class="grp">${esc(({dap: "Dapped ends", bearing: "Bearing", shortening: "Volume change"})[c.group] || c.group)}</span>` : ""}${c.util_label ? `<div class="grp">${esc(c.util_label)}</div>` : ""}</th><td class="u">${ubar(c.util, c.util_label)}</td><td>${esc(pr(c.detail))}</td></tr>`).join("")}</tbody></table>`;
  const tabs = resultTabs();
  if (!tabs.some((t) => t[0] === resTab)) resTab = "strength";
  h += `<div class="tabs" role="tablist" aria-label="Result details">${tabs.map(([k, t]) => `<button type="button" role="tab" id="rt_${k}" data-rtab="${k}" aria-selected="${k === resTab}" tabindex="${k === resTab ? 0 : -1}" aria-controls="rpanel">${esc(t)}</button>`).join("")}</div><div id="rpanel" role="tabpanel" tabindex="0" aria-labelledby="rt_${resTab}">${resPanel(resTab)}</div>`;
  m.innerHTML = h;
}
function resultTabs() {
  const r = result;
  return [["strength", "Strength"], ["service", "Service"], ["charts", "Charts"], ["stages", "Stages"]].concat(Object.keys(r.extras || {}).map((k) => ["x-" + k, (r.extras_titles[k] || k).split(" (")[0]]))
    .concat([["report", "Report"], ["loadtable", "Load table"], ["messages", `Messages (${r.messages.length})`]]);
}
function selectTab(k, focus) {
  resTab = k;
  document.querySelectorAll("[data-rtab]").forEach((b) => { const on = b.dataset.rtab === k; b.setAttribute("aria-selected", on); b.tabIndex = on ? 0 : -1; if (on && focus) b.focus(); });
  const p = $("rpanel"); p.setAttribute("aria-labelledby", "rt_" + k); p.innerHTML = resPanel(k);
}

function markers() {
  const s = model.bearing || {}, L = model.length_ft;
  const a = (s.start_in || 0) / 12, b = L - (s.end_in || 0) / 12, h2 = (pv?.depth || 0) / 24;
  return [{x: a, n: "support"}, {x: b, n: "support"}, {x: a + h2, n: "h/2", dash: true}, {x: b - h2, n: "h/2", dash: true}];
}
// ---- per-location summary tables (Eriksson's strength / service summaries)
function locCell(L) {
  return `<th scope="row" class="loc">${esc(L.labels.join(", "))}${L.user ? ' <span class="badge-user">user</span>' : ""}<div class="muted">${L.x_ft.toFixed(2)} ft · x/L ${L.xr.toFixed(3)}</div></th>`;
}
function locTable(cols, rows, caption) {
  // cols: [{h, u, get(L) -> number|null|string, d (decimals), gov: "max"|"min"|null, util: bool}]
  const gov = cols.map((c) => {
    if (!c.gov) return null;
    const v = rows.filter((L) => !(c.crit && L.crit_zone)).map((L) => c.get(L)).filter((x) => typeof x === "number" && isFinite(x));
    return v.length ? (c.gov === "max" ? Math.max(...v) : Math.min(...v)) : null;
  });
  const cell = (c, L, k) => {
    const v = c.get(L);
    if (c.crit && L.crit_zone && typeof v === "number") return `<td data-l="${esc(c.h)}" class="nc" title="Not checked: within h/2 of the support">(${v.toFixed(2)})<span class="sr-only"> not checked, within h/2 of the support</span></td>`;
    let txt = v == null ? "—" : typeof v === "number" ? (c.util ? v.toFixed(2) : (v + 0).toFixed(c.d ?? 1).replace(/^-(0\.?0*)$/, "$1")) : esc(v);
    const isG = gov[k] != null && typeof v === "number" && Math.abs(v - gov[k]) < 1e-9 && Math.abs(v) > 1e-9;
    const over = c.util && typeof v === "number" && v > 1;
    return `<td data-l="${esc(c.h + (c.u ? " (" + c.u + ")" : ""))}" class="${isG ? "gov" : ""} ${over ? "over" : ""}">${txt}</td>`;
  };
  return `<div class="loctable"><table class="checks loc-t"><caption class="sr-only">${esc(caption)}</caption><thead><tr><th scope="col">Location</th>${cols.map((c) => `<th scope="col">${esc(c.h)}${c.u ? `<div class="u">${esc(c.u)}</div>` : ""}</th>`).join("")}</tr></thead>
    <tbody>${rows.map((L) => `<tr class="${L.user ? "user" : ""}">${locCell(L)}${cols.map((c, k) => cell(c, L, k)).join("")}</tr>`).join("")}</tbody></table></div>
    <p class="help">Highlighted: the largest value of each column (governing). Values are the envelope of the strength combinations at each location.${cols.some((c) => c.crit) && rows.some((L) => L.crit_zone) ? " Utilizations in grey brackets are not checked: within h/2 of the support, shear and torsion are designed for the values at h/2 (ACI 318-14 9.4.3.2); a point load or dap inside that zone makes them count." : ""}</p>`;
}
function chooser(name, items, cur) {
  return `<div class="seg chooser" role="group" aria-label="${esc(name)}">${items.map(([k, l]) => `<button type="button" data-chooser="${esc(name)}" data-k="${k}" aria-pressed="${k === cur}">${esc(l)}</button>`).join("")}</div>`;
}
function strengthPanel() {
  const rows = result.locations || [];
  if (!rows.length) return `<p class="muted">No locations.</p>`;
  const hasT = rows.some((L) => L.torsion && L.torsion.Tu > 1e-6), hasH = result.topped && rows.some((L) => L.hs);
  const hasNeg = rows.some((L) => L.flexure.Mu_min != null);
  const groups = [["flexure", "Flexure"], ["shear", "Shear"]].concat(hasH ? [["hs", "Horizontal shear"]] : []).concat(hasT ? [["torsion", "Torsion"]] : []);
  if (!groups.some((g) => g[0] === strGroup)) strGroup = "flexure";
  let cols;
  if (strGroup === "flexure") cols = [
    {h: "Mu", u: "kip-ft", get: (L) => L.flexure.Mu, gov: "max"}, {h: "φMn", u: "kip-ft", get: (L) => L.flexure.phiMn},
    {h: "Mu / φMn", get: (L) => L.flexure.util, gov: "max", util: true}].concat(hasNeg ? [
    {h: "Mu (hogging)", u: "kip-ft", get: (L) => L.flexure.Mu_min, gov: "min"}, {h: "φMn (hogging)", u: "kip-ft", get: (L) => L.flexure.phiMn_neg}] : []);
  if (strGroup === "shear") cols = [
    {h: "Vu", u: "kip", get: (L) => L.shear.Vu, gov: "max"}, {h: "φVc", u: "kip", get: (L) => L.shear.phiVc},
    {h: "Vs req'd", u: "kip", get: (L) => L.shear.Vs_req, gov: "max"}, {h: "Av/s req'd", u: "in²/ft", get: (L) => L.shear.Av_req, gov: "max", d: 3},
    {h: "Av/s provided", u: "in²/ft", get: (L) => L.shear.Av_prov, d: 3}, {h: "φVn", u: "kip", get: (L) => L.shear.phiVn},
    {h: "Vu / φVn", get: (L) => L.shear.util, gov: "max", util: true, crit: true}];
  if (strGroup === "hs") cols = [
    {h: "Vuh", u: "kip", get: (L) => L.hs?.Vuh, gov: "max"}, {h: "vuh", u: "psi", get: (L) => L.hs?.vuh, gov: "max", d: 0},
    {h: "Interface", get: (L) => L.hs?.surface}, {h: "Ties Av/s req'd", u: "in²/ft", get: (L) => L.hs?.ties, gov: "max", d: 3},
    {h: "vuh / φ500λ", get: (L) => L.hs?.util, gov: "max", util: true}];
  if (strGroup === "torsion") {
    const slender = rows.some((L) => L.torsion?.Asv_s != null);
    cols = [{h: "Tu", u: "kip-ft", get: (L) => L.torsion?.Tu, gov: "max"},
      {h: "φTth (threshold)", u: "kip-ft", get: (L) => L.torsion?.Tmin}].concat(slender ? [
      {h: "Asv/s inside face", u: "in²/ft", get: (L) => L.torsion?.Asv_s, gov: "max", d: 3}] : [
      {h: "At/s per leg", u: "in²/ft", get: (L) => L.torsion?.At_s, gov: "max", d: 3},
      {h: "(Av + 2At)/s closed ties", u: "in²/ft", get: (L) => L.torsion ? L.shear.Av_req + 2 * L.torsion.At_s : null, gov: "max", d: 3}]).concat([
      {h: "Aℓ", u: "in²", get: (L) => L.torsion?.Al, gov: "max", d: 2},
      {h: "Section limit", get: (L) => L.torsion?.util, gov: "max", util: true, crit: true}]);
  }
  const t0 = rows.find((L) => L.torsion)?.torsion;
  const note = strGroup === "torsion" ? `<p class="help">Method: ${esc(t0?.method === "Slender" ? "slender spandrel (PCI): Asv/s is the vertical web steel at the inside face; Aℓ the longitudinal steel" : t0?.method === "PCI" ? "PCI Zia-Hsu" : "ACI 318-14 22.7 (thin-walled tube)")}. Av/s in the shear table does not include torsion; closed ties need (Av + 2At)/s.${P.ledge && !model.pattern_live ? " Live load on one ledge at a time is considered only with 'Pattern live load' on (Loads, More options)." : ""} Section: the ACI 22.7.7.1 cross-section limit ratio (Eriksson's geometry limit) or Tu / φTn,max.</p>` : "";
  return chooser("Strength check", groups, strGroup) + note + locTable(cols, rows, "Strength summary by location");
}
function servicePanel() {
  const rows = result.locations || [];
  const st = Object.keys(rows[0]?.service || {});
  const names = {transfer: "Release", stripping: "Stripping", transportation: "Transport", erection: "Erection", construction: "Construction", service: "In service"};
  if (!st.includes(svcStage)) svcStage = "service";
  const lim = result.service_limits;
  const cols = svcStage === "service" ? [
    {h: "Bottom, max", u: "psi", get: (L) => L.service.service.bot, gov: "max", d: 0},
    {h: "Top, min", u: "psi", get: (L) => L.service.service.top, gov: "min", d: 0},
    {h: "Top, max", u: "psi", get: (L) => L.service.service.top_max, d: 0}] : [
    {h: "Top", u: "psi", get: (L) => L.service[svcStage]?.top, d: 0}, {h: "Bottom", u: "psi", get: (L) => L.service[svcStage]?.bot, d: 0},
    {h: "Tension limit", u: "psi", get: (L) => L.service[svcStage]?.t_lim, d: 0}, {h: "Compression limit", u: "psi", get: (L) => L.service[svcStage] ? -L.service[svcStage].c_lim : null, d: 0}];
  return chooser("Stage", st.map((k) => [k, names[k] || k]), svcStage) +
    `<p class="help">Stresses in psi, tension +.${svcStage === "service" ? ` Limits: Class U ${lim.class_u.toFixed(0)}, Class T ${lim.class_t.toFixed(0)}, compression ${lim.comp.toFixed(0)} psi.` : ""}</p>` + locTable(cols, rows, "Stresses by location");
}
document.addEventListener("click", (e) => {
  const b = e.target.closest("[data-chooser]"); if (!b) return;
  if (b.dataset.chooser === "Strength check") strGroup = b.dataset.k; else svcStage = b.dataset.k;
  $("rpanel").innerHTML = resPanel(resTab);
  document.querySelector(`[data-chooser="${CSS.escape(b.dataset.chooser)}"][data-k="${b.dataset.k}"]`)?.focus();
});

function resPanel(k) {
  const r = result;
  if (k === "strength") return strengthPanel();
  if (k === "service") return servicePanel();
  if (k === "charts") {
    const c = r.curves, X = c.x_ft, mk = markers();
    let h = `<p class="help">Move the pointer over a chart to read the values. Solid vertical lines: supports; dashed: h/2 from the supports.</p><div class="charts">`;
    h += chart("Moment (kip-ft)", X, [{n: "Mu (max of strength combinations)", d: c.Mu, col: "var(--c2)"}, {n: "φMn", d: c.phiMn, col: "var(--c1)"}].concat(c.phiMn_neg.some((v) => v != null) ? [{n: "Mu min", d: c.Mu_min, col: "var(--c5)", dash: true}, {n: "φMn (hogging)", d: c.phiMn_neg.map((v) => v == null ? null : -v), col: "var(--c6)", dash: true}] : []), [], mk);
    h += chart("Shear (kip)", X, [{n: "|Vu|", d: c.Vu, col: "var(--c2)"}, {n: "φVn", d: c.phiVn, col: "var(--c1)"}], [], mk);
    if (c.Av_req.some((v) => v > 1e-9) || c.Av_prov.some((v) => v > 1e-9)) h += chart("Stirrups Av/s (in²/ft)", X, [{n: "required (or minimum)", d: c.Av_req, col: "var(--c2)"}, {n: "provided", d: c.Av_prov, col: "var(--c3)"}], [], mk);
    if (c.Tu.some((v) => v > 1e-6)) h += chart("Torsion Tu (kip-ft)", X, [{n: "|Tu|", d: c.Tu, col: "var(--c4)"}], [], mk);
    const lim = r.service_limits;
    h += chart("In-place service stresses (psi, tension +)", X, [{n: "max bottom", d: c.f_bot, col: "var(--c2)"}, {n: "min top", d: c.f_top, col: "var(--c1)"}],
      [{v: lim.class_u, n: "Class U limit", col: "var(--c4)"}, {v: lim.class_t, n: "Class T limit", col: "var(--c5)"}, {v: lim.comp, n: "compression limit", col: "var(--c6)"}], mk);
    h += chart("Effective prestress force (kip)", X, [{n: "P (final)", d: c.P, col: "var(--c3)"}], [], mk);
    return h + `</div>`;
  }
  if (k === "stages") {
    const X = r.curves.x_ft;
    let h = `<table class="checks"><thead><tr><th scope="col">Stage</th><th scope="col">Tension / limit (psi)</th><th scope="col">Utilization</th><th scope="col">Compression / limit (psi)</th><th scope="col">Utilization</th></tr></thead><tbody>`;
    for (const [n, st] of Object.entries(r.stages)) {
      const s = st.summary;
      h += `<tr><th scope="row">${esc(n)}</th><td>${fmt(s.max_tension_psi, 0)} / ${fmt(s.tension_limit_psi, 0)}${s.As_req_max ? `<div class="muted">bonded steel ${fmt(s.As_req_at_short, 2)} in² req., ${fmt(s.As_prov_at_req, 2)} provided</div>` : ""}</td><td class="u">${ubar(s.max_tension_psi / s.tension_limit_psi)}</td>
        <td>${fmt(s.max_compression_psi, 0)} / ${fmt(s.compression_limit_psi, 0)}</td><td class="u">${ubar(s.max_compression_psi / s.compression_limit_psi)}</td></tr>`;
    }
    h += `</tbody></table><div class="charts" style="margin-top:12px">`;
    for (const [n, st] of Object.entries(r.stages))
      h += chart(`${n[0].toUpperCase() + n.slice(1)} stresses (psi, tension +)`, X, [{n: "bottom", d: st.f_bot, col: "var(--c2)"}, {n: "top", d: st.f_top, col: "var(--c1)"}, {n: "tension limit", d: st.t_lim, col: "var(--c4)", dash: true}, {n: "compression limit", d: st.c_lim, col: "var(--c6)", dash: true}]);
    return h + `</div>`;
  }
  if (k.startsWith("x-")) {
    const name = k.slice(2);
    const rows = r.checks.filter((c) => c.group === name);
    let h = rows.length ? `<table class="checks"><thead><tr><th scope="col">Result</th><th scope="col">Check</th><th scope="col">Utilization</th><th scope="col">Value</th></tr></thead><tbody>${rows.map((c) => `<tr><td class="st ${c.status}">${{pass: "✓ ok", fail: "✗ FAIL", required: "▲ REQ", info: "i"}[c.status]}</td><th scope="row">${esc(pr(c.name))}</th><td class="u">${ubar(c.util)}</td><td>${esc(pr(c.detail))}</td></tr>`).join("")}</tbody></table>` : "";
    return h + `<h2 class="subhead">Details</h2>` + valueHTML(r.extras[name]);
  }
  if (k === "report") return `<div class="row" style="display:flex;gap:8px;margin-bottom:8px"><button class="btn" type="button" data-act2="dlreport">Download report (.txt)</button><button class="btn" type="button" data-act2="copyreport">Copy</button></div><pre class="report" tabindex="0" aria-label="Report text">${esc(r.report)}</pre>`;
  if (k === "loadtable") return loadTableHTML();
  if (k === "messages") return r.messages.length ? `<ul class="msgs">${r.messages.map((m) => `<li>${esc(m)}</li>`).join("")}</ul>` : `<p class="muted">No messages.</p>`;
  return "";
}

// labels and units for the details of the check modules (lb -> kip)
const KIP = 1 / 1000;
const DETAIL = {
  Vu: ["Vu", "kip", KIP], VuSus: ["Vu, sustained part", "kip", KIP], Vs: ["Service reaction", "kip", KIP], Nu: ["Nu", "kip", KIP],
  Vu_max: ["Largest Vu", "kip", KIP], phiBn: ["φBn, plain-concrete bearing", "kip", KIP], A1: ["A1 (pad area)", "in²"], A2: ["A2", "in²"],
  Cr: ["Cr", ""], utilization: ["Vu / φBn", ""], eriksson_utilization: ["Eriksson's “Utilization” field (As in in² when reinforcement is required, else −φBn/Vu)", ""],
  Acr_vf: ["Acr, vertical crack", "in²"], Acr_sh: ["Acr, horizontal crack", "in²"], mu_e: ["μe", ""], Avf: ["Avf", "in²"], An: ["An", "in²"],
  As: ["As = Avf + An", "in²"], Ash: ["Ash", "in²"], ld: ["Horizontal crack length", "in"], fy: ["fy", "psi"], fc: ["f'c", "psi"], lambda: ["λ", ""],
  reinforcement_required: ["Reinforcement required", ""], confinement_required: ["Confinement required", ""], b: ["Crack-plane width b", "in"],
  h: ["Depth h", "in"], bearing_points: ["Bearing points per end", ""], As_max: ["Largest As", "in²"], Ash_max: ["Largest Ash", "in²"], label: ["Combination", ""],
  rows: ["Strength combinations", ""], governing: ["Governing combination", ""], start: ["Start", ""], end: ["End", ""], ends: ["Dapped ends", ""],
  webs: ["Webs sharing the reaction", ""], height: ["Dap height", "in"], length: ["Dap length", "in"], d: ["d", "in"], bn: ["bn", "in"], a: ["Shear span a", "in"],
  a_geometric: ["Reaction to hanger", "in"], support: ["Support from the end", "in"], phi: ["φ", ""], mu: ["μ", ""], mue: ["μe", ""], mue_uncapped: ["μe before the cap", ""],
  mue_cap: ["μe cap", ""], As_shear: ["As, direct shear", "in²"], As_flexure: ["As, flexure + tension", "in²"], As_req: ["As required", "in²"], Ah_req: ["Ah required", "in²"],
  Ash_req: ["Ash required", "in²"], Av_req: ["Av required", "in²"], As_prov: ["As provided", "in²"], Ah_prov: ["Ah provided", "in²"], Ash_prov: ["Ash provided", "in²"], Av_prov: ["Av provided", "in²"],
  Vc_term: ["2λ√f'c bn d", "kip", KIP], phiVn: ["φVn", "kip", KIP], phiVn_limit: ["φVn thin-web limit", "kip", KIP], Acr: ["Acr = bn h", "in²"],
  phiVn_shear_friction_max: ["φVn,max (shear friction)", "kip", KIP], a_over_d: ["a / d", ""], deck_held_back: ["Deck held back", ""],
  util_As: ["Utilization As", ""], util_Ash: ["Utilization Ash", ""], util_Av: ["Utilization Av", ""], util_Ah: ["Utilization Ah", ""], util_shear: ["Utilization φVn", ""],
  util_shear_friction_max: ["Utilization φVn,max", ""], ok: ["OK", ""], eriksson: ["Eriksson mode", ""], design: ["φVn from", ""], warnings: ["Warnings", ""],
  no_shear_zones: ["No member shear capacity (in)", ""],
  // volume change (shortening, in; + = shortening)
  time_days: ["Age at construction", "days"], humidity: ["Relative humidity", "%"], vs: ["V/S", "in"],
  elastic: ["Elastic shortening", "in"], creep_coefficient: ["Creep coefficient Ct", ""], creep: ["Elastic + creep", "in"],
  shrinkage: ["Shrinkage", "in"], axial: ["Axial (at the centroid)", "in"], end_rotation: ["End rotation", "rad"],
  flexure_top: ["Flexure, top", "in"], flexure_bottom: ["Flexure, bottom", "in"], total_top: ["Total, top", "in"],
  total_centroid: ["Total, centroid", "in"], total_bottom: ["Total, bottom", "in"],
  // dapped ends
  ld_As: ["Development length of As", "in"], ld_As_bar: ["As bar", ""], ldh_Ah: ["Hook development of Ah", "in"], ldh_Ah_bar: ["Ah bar", ""],
  ldh_Ash: ["Hook development of Ash", "in"], ldh_Ash_bar: ["Ash bar", ""], no_demand: ["No reaction (not designed)", ""],
  uplift: ["Uplift (net upward reaction)", ""], bars: ["Bars", ""], size: ["Size", ""], qty: ["Quantity", ""], legs: ["Legs", ""],
  area: ["Area", "in²"], Ah: ["Ah", "in²"], Av: ["Av", "in²"], fc_psi: ["f'c", "psi"], As_crack_location: ["As crack location", "in"], Ash_crack_location: ["Ash crack location", "in"],
};
function detailLabel(k) {
  if (DETAIL[k]) return DETAIL[k];
  const m = /^(.*)_(in2|in|psi|ksi|kip|ft|lb|plf|psf|hz|pct)$/i.exec(k);
  if (m) {
    const u = m[2].toLowerCase(), lab = m[1].replace(/_/g, " ");
    if (u === "lb") return [lab, "kip", KIP];
    return [lab, u === "in2" ? "in²" : u, 1];
  }
  return [k.replace(/_/g, " "), ""];
}
function valueHTML(v, depth = 0, scale = 1) {
  if (v == null) return "—";
  if (typeof v === "number") { const x = v * scale; return Math.abs(x) >= 1000 || Number.isInteger(x) ? x.toLocaleString(undefined, {maximumFractionDigits: 1}) : (+x.toPrecision(4)).toString(); }
  if (typeof v === "boolean") return v ? "yes" : "no";
  if (typeof v !== "object") return esc(v);
  if (Array.isArray(v)) {
    if (!v.length) return "none";
    if (v.every((x) => x && typeof x === "object" && !Array.isArray(x))) {
      const cols = [...new Set(v.flatMap((x) => Object.keys(x)))].filter((c) => c !== "eriksson_utilization" && v.some((x) => typeof x[c] !== "object" || x[c] == null));
      if (cols.length > 5) {   // too wide for the column: one stacked block per item
        return v.map((x, i) => `<details class="kvblock" ${i === 0 ? "open" : ""}><summary>${esc(x.label ?? x.name ?? `Item ${i + 1}`)}</summary>${valueHTML(x, depth + 1)}</details>`).join("");
      }
      return `<div class="tblwrap" style="max-height:420px"><table class="tbl"><thead><tr>${cols.map((c) => { const [l, u] = detailLabel(c); return `<th scope="col">${esc(l)}${u ? ` <span class="u">(${esc(u)})</span>` : ""}</th>`; }).join("")}</tr></thead><tbody>${v.map((x) => `<tr>${cols.map((c) => `<td style="padding:4px 8px">${valueHTML(x[c], depth + 1, detailLabel(c)[2] || 1)}</td>`).join("")}</tr>`).join("")}</tbody></table></div>`;
    }
    return v.map((x) => valueHTML(x, depth + 1)).join(", ");
  }
  return `<table class="kv">${Object.entries(v).filter(([k]) => k !== "eriksson_utilization").map(([k, x]) => { const [l, u, s] = detailLabel(k); return `<tr><th scope="row">${esc(l)}${u ? ` <span class="u">(${esc(u)})</span>` : ""}</th><td>${valueHTML(x, depth + 1, s || 1)}</td></tr>`; }).join("")}</table>`;
}

document.addEventListener("click", async (e) => {
  const t = e.target.closest("button");
  if (!t) return;
  if (t.dataset.rtab) selectTab(t.dataset.rtab);
  if (t.dataset.act2 === "dlreport") download((model.name || "design") + " report.txt", result.report, "text/plain");
  if (t.dataset.act2 === "copyreport") { try { await navigator.clipboard.writeText(result.report); status("Report copied"); } catch (x) { status("Copy failed", true); } }
  if (t.dataset.act2 === "loadtable") runLoadTable();
});

function loadTableHTML() {
  return `<h2 class="subhead">Load table</h2><p class="help">Allowable uniform live load for a range of spans, holding this section and strand pattern. Bars, stirrup zones and drape points follow each span; connection checks (dapped ends, bearing) are not part of it.</p>
    <div class="field"><label for="ltSpans">Spans</label><p class="help" id="ltSpans_h">start:stop:step (e.g. 30:60:5), or a list (30, 40, 50).</p><div class="inp"><input id="ltSpans" type="text" aria-describedby="ltSpans_h ltMsg" value="${esc(store.get("precast.lt.spans", "30:60:5"))}"><span class="unit">ft</span></div><div class="msg error" id="ltMsg"></div></div>
    <div class="field"><label for="ltSdl">Superimposed dead load</label><p class="help" id="ltSdl_h">Blank = the design's.</p><div class="inp"><input id="ltSdl" type="text" inputmode="decimal" aria-describedby="ltSdl_h"><span class="unit">plf</span></div></div>
    <div class="field"><label class="chk"><input type="checkbox" id="ltU"> Require Class U (uncracked)</label></div>
    <button class="btn primary" type="button" data-act2="loadtable">Run load table</button><div id="ltOut" style="margin-top:12px" aria-live="polite"></div>`;
}
async function runLoadTable() {
  const txt = $("ltSpans").value.trim(); store.set("precast.lt.spans", txt);
  let spans = [], bad = "";
  if (txt.includes(":")) {
    const [a, b, c] = txt.split(":").map(Number);
    if ([a, b, c].some((x) => !isFinite(x))) bad = "Write start:stop:step, e.g. 30:60:5.";
    else if (!(c > 0)) bad = "The step must be greater than 0.";
    else if (b < a) bad = "Stop must not be less than start.";
    else for (let s = a; s <= b + 1e-9 && spans.length < 200; s += c) spans.push(+s.toFixed(3));
  } else spans = listN(txt);
  if (!bad && !spans.length) bad = "Enter at least one span.";
  if (!bad && spans.some((s) => s <= 0)) bad = "Spans must be greater than 0.";
  $("ltMsg").textContent = bad;
  if (bad) { $("ltSpans").setAttribute("aria-invalid", "true"); $("ltSpans").focus(); return; }
  $("ltSpans").removeAttribute("aria-invalid");
  $("ltOut").innerHTML = `<p class="muted">Running ${plural(spans.length, "span")}…</p>`;
  try {
    const sdl = $("ltSdl").value.trim() === "" ? null : parseFloat($("ltSdl").value);
    const rows = await api("/api/loadtable", {model: clone(model), spans, sdl_plf: sdl, class_u: $("ltU").checked});
    $("ltOut").innerHTML = `<table class="checks"><thead><tr><th scope="col">Span (ft)</th><th scope="col">Live (plf)</th><th scope="col">Live (psf)</th><th scope="col">Release camber (in)</th><th scope="col">Erection (in)</th><th scope="col">Long-term (in)</th><th scope="col">Controlled by (member checks)</th></tr></thead><tbody>` +
      rows.map((r) => `<tr><th scope="row">${r.span_ft}</th><td>${fmt(r.live_plf, 0)}</td><td>${fmt(r.live_psf, 1)}</td><td>${fmt(r.camber_release_in, 2)}</td><td>${fmt(r.camber_erection_in, 2)}</td><td>${fmt(r.camber_longterm_in, 2)}</td><td>${esc(r.controls)}</td></tr>`).join("") + `</tbody></table>`;
  } catch (e) { $("ltOut").innerHTML = `<div class="err">${esc(e.message.replace(/^\w+Error: /, ""))}</div>`; }
}

const chartData = {};
let chartSeq = 0;
function chart(title, X, series, hlines = [], vmarks = []) {
  const W = 560, H = 230, l = 52, rp = 12, t = 10, b = 28;
  const vals = series.flatMap((s) => s.d).concat(hlines.map((h) => h.v)).filter((v) => v != null && isFinite(v));
  let lo = Math.min(0, ...vals), hi = Math.max(0, ...vals); if (hi === lo) hi = lo + 1;
  const padv = (hi - lo) * 0.06; lo -= padv; hi += padv;
  const x0 = X[0], x1 = X[X.length - 1];
  const px = (x) => l + (x - x0) / (x1 - x0 || 1) * (W - l - rp), py = (v) => t + (hi - v) / (hi - lo) * (H - t - b);
  let g = "";
  const step = niceStep((hi - lo) / 5);
  for (let v = Math.ceil(lo / step) * step; v <= hi; v += step) g += `<line x1="${l}" x2="${W - rp}" y1="${py(v)}" y2="${py(v)}" stroke="var(--grid)"/><text x="${l - 5}" y="${py(v) + 3}" font-size="10" text-anchor="end" fill="var(--muted)">${+v.toFixed(6)}</text>`;
  const xs = niceStep((x1 - x0) / 6);
  for (let v = Math.ceil(x0 / xs) * xs; v <= x1 + 1e-9; v += xs) g += `<text x="${px(v)}" y="${H - 10}" font-size="10" text-anchor="middle" fill="var(--muted)">${+v.toFixed(2)}</text>`;
  g += `<line x1="${l}" x2="${W - rp}" y1="${py(0)}" y2="${py(0)}" stroke="var(--muted)" stroke-width=".6"/>`;
  for (const m of vmarks) if (m.x >= x0 && m.x <= x1) g += `<line x1="${px(m.x)}" x2="${px(m.x)}" y1="${t}" y2="${H - b}" stroke="var(--muted)" stroke-width="${m.dash ? .8 : 1.2}" ${m.dash ? 'stroke-dasharray="2 3"' : ""} opacity=".7"><title>${m.n}</title></line>`;
  for (const h of hlines) g += `<line x1="${l}" x2="${W - rp}" y1="${py(h.v)}" y2="${py(h.v)}" stroke="${h.col}" stroke-dasharray="5 4"/>`;
  for (const s of series) {
    let d = "", pen = false;
    s.d.forEach((v, i) => { if (v == null || !isFinite(v)) { pen = false; return; } d += (pen ? "L" : "M") + px(X[i]).toFixed(1) + "," + py(v).toFixed(1); pen = true; });
    g += `<path d="${d}" fill="none" stroke="${s.col}" stroke-width="2" ${s.dash ? 'stroke-dasharray="6 4"' : ""}/>`;
  }
  const id = "ch" + (++chartSeq);
  chartData[id] = {X, series, l, rp, W, H, t, b, px};
  g += `<line class="cursor" x1="0" x2="0" y1="${t}" y2="${H - b}" stroke="var(--ink)" stroke-width=".8" visibility="hidden"/>`;
  const leg = series.map((s) => `<span><i style="background:${s.col}${s.dash ? ";opacity:.6" : ""}"></i>${esc(s.n)}</span>`).concat(hlines.map((h) => `<span><i style="background:${h.col};height:2px"></i>${esc(h.n)}</span>`)).join("");
  return `<figure class="chart" style="margin:0"><figcaption class="t">${esc(title)}</figcaption><svg viewBox="0 0 ${W} ${H}" data-chart="${id}" role="img" aria-label="${esc(title)} along the member">${g}</svg><div class="readout" id="${id}_r" aria-live="off"></div><div class="legend">${leg}<span style="margin-left:auto">x (ft)</span></div></figure>`;
}
function niceStep(raw) { const p = Math.pow(10, Math.floor(Math.log10(raw || 1))); const m = raw / p; return (m < 1.5 ? 1 : m < 3 ? 2 : m < 7 ? 5 : 10) * p; }
document.addEventListener("mousemove", (e) => {
  const svg = e.target.closest?.("svg[data-chart]"); if (!svg) return;
  const c = chartData[svg.dataset.chart]; if (!c) return;
  const box = svg.getBoundingClientRect();
  const sx = (e.clientX - box.left) / box.width * c.W;
  let best = 0, bd = Infinity;
  c.X.forEach((x, i) => { const d = Math.abs(c.px(x) - sx); if (d < bd) { bd = d; best = i; } });
  const cur = svg.querySelector(".cursor"); const xx = c.px(c.X[best]);
  cur.setAttribute("x1", xx); cur.setAttribute("x2", xx); cur.setAttribute("visibility", "visible");
  $(svg.dataset.chart + "_r").innerHTML = `x ${c.X[best].toFixed(2)} ft · ` + c.series.map((s) => `<span style="color:${s.col}">${esc(s.n)} ${s.d[best] == null ? "—" : (+s.d[best].toPrecision(4))}</span>`).join(" · ");
});

// ---------------------------------------------------------------- views, files
function applyView() {
  $("layout").classList.toggle("results-mode", view === "results");
  $("viewInputs").setAttribute("aria-pressed", view === "inputs");
  $("viewResults").setAttribute("aria-pressed", view === "results");
}
function setView(v) {
  view = v; applyView();
  if (v === "results") renderResults(); else renderSection();
  renderNav(); window.scrollTo(0, 0);
  const h = $("secHead"); if (h) h.focus({preventScroll: true});
}

function save() {
  if (!model) return;
  const name = (model.name || "design") + ".json";
  const done = (as) => {
    addRecent(KEY, model, result && !stale ? result.verdict !== "fail" : null);
    unsaved = false;
    status("Saved " + (as || name));
  };
  const host = window.chrome && window.chrome.webview;   // inside Revit: the host's Save As can be cancelled
  if (host) {
    const onMsg = (e) => {
      const m = e.data || {};
      if (m.type !== "download") return;
      host.removeEventListener("message", onMsg);
      if (m.saved) done(m.name); else status("Save cancelled");
    };
    host.addEventListener("message", onMsg);
  }
  download(name, JSON.stringify(model, null, 1), "application/json");
  if (!host) done();
}

function normalizeModel(m) {
  m.loads = m.loads || {}; for (const k of ["lines", "points", "moments"]) m.loads[k] = m.loads[k] || [];
  m.mild = m.mild || {}; m.mild.bars = m.mild.bars || []; m.mild.wires = m.mild.wires || [];
  m.mild.groups = m.mild.groups || []; m.mild.mesh = m.mild.mesh || [];
  m.stirrups = m.stirrups || {}; m.stirrups.zones = m.stirrups.zones || [];
  m.strands = m.strands || {}; m.strands.list = m.strands.list || [];
  m.criteria = m.criteria || {}; m.topping = m.topping || {thickness_in: 0};
  m.bearing = m.bearing || {};
  for (const k of ["stripping", "transportation", "erection"]) m[k] = m[k] || {};
  return m;
}

function loadModel(m, how) {
  model = normalizeModel(m);
  result = null; stale = false; rawInvalid = {}; serverIssues = []; openRows.clear(); undoStack = [];
  $("designName").value = model.name || "";
  $("staleText").hidden = true;
  cIssues = clientIssues();
  updateStatusBar();
  view = "inputs"; applyView();
  renderSection(); renderNav();
  refresh();
  dirty = true; unsaved = false;
  if (how) status(how);
}

async function openInApp(file) {
  try {
    if (unsaved && !confirm("Open another design? Changes to this one since the last save are kept in Recent designs on the start page.")) return;
    status("Opening " + file.name + "…");
    const r = await openFile(file);
    if (unsaved) addRecent(KEY, model, null);
    addRecent(r.product, r.model, null);
    if (r.product !== KEY) { unsaved = false; handOff(r.product, r.model); return; }
    cur = P.form[0].id;
    loadModel(r.model, "Opened " + file.name);
  } catch (e) { status("Could not open " + file.name + ": " + e.message, true); }
}
async function newDesign() {
  if (unsaved && !confirm(`Start a new ${P.title}? The current design stays in Recent designs on the start page.`)) return;
  if (model) addRecent(KEY, model, result && !stale ? result.verdict !== "fail" : null);
  const m = await api(`/api/product/${encodeURIComponent(KEY)}/template`);
  cur = P.form[0].id;
  loadModel(m, `New ${P.title} from the template`);
}

(async function init() {
  $("brand").insertAdjacentHTML("afterbegin", BRAND_SVG);
  try { P = await api(`/api/product/${encodeURIComponent(KEY)}`); }
  catch (e) { $("main").innerHTML = `<div class="err">Unknown product or server not reachable: ${esc(e.message)}. <a href="/">All products</a></div>`; return; }
  document.title = P.title + " — Precast Solver";
  $("prodTitle").innerHTML = `<svg viewBox="0 0 120 60" aria-hidden="true">${P.icon}</svg>${esc(P.title)}`;
  cur = store.get("precast.section." + KEY, "member");
  if (!secById(cur)) cur = P.form[0].id;
  const q = new URLSearchParams(location.search);
  let m = null, how = "";
  try {
    const h = JSON.parse(sessionStorage.getItem("precast.open") || "null");
    if (h && h.product === KEY) { m = h.model; how = `Opened “${m.name || ""}”`; }
    sessionStorage.removeItem("precast.open");
  } catch (e) {}
  if (!m && q.get("recent")) { const r = recentList().find((x) => x.id === q.get("recent")); if (r) { m = clone(r.model); how = `Opened “${r.name}”`; } }
  const auto = store.get("precast.autosave." + KEY);
  if (!m && !q.get("new") && auto) { m = auto; how = "Restored your last session (autosaved)"; }
  if (m !== auto && auto) addRecent(KEY, auto, null);   // a new / opened design never loses the autosaved one
  if (!m) { m = await api(`/api/product/${encodeURIComponent(KEY)}/template`); how = `New ${P.title} from the template`; if (q.get("new")) cur = P.form[0].id; }
  history.replaceState(null, "", "/app/" + KEY);
  loadModel(m, how);
  $("viewInputs").onclick = () => setView("inputs");
  $("viewResults").onclick = () => setView("results");
  $("runBtn").onclick = analyze;
  $("saveBtn").onclick = save;
  $("newBtn").onclick = newDesign;
  $("drawToggle").onclick = () => { const a = $("drawings"); const c = a.classList.toggle("collapsed"); $("drawToggle").setAttribute("aria-expanded", !c); $("drawToggle").textContent = c ? "Show drawings" : "Hide drawings"; };
  $("reportBtn").onclick = async () => {
    if (!result || stale) await analyze();
    if (result) download((model.name || "design") + " report.txt", result.report, "text/plain");
  };
  $("openBtn").onclick = () => $("fileIn").click();
  $("fileIn").onchange = (e) => { const f = e.target.files[0]; if (f) openInApp(f); e.target.value = ""; };
  // drop a .json / .ebf anywhere on the page to open it (as on the start page)
  document.addEventListener("dragover", (e) => { if (e.dataTransfer && [...e.dataTransfer.types].includes("Files")) e.preventDefault(); });
  document.addEventListener("drop", (e) => {
    const f = e.dataTransfer && e.dataTransfer.files[0];
    if (!f) return;
    e.preventDefault(); openInApp(f);
  });
  let lastRecent = 0;
  setInterval(() => {
    if (dirty && model) {
      store.set("precast.autosave." + KEY, model); dirty = false;
      if (Date.now() - lastRecent > 15000) { addRecent(KEY, model, result && !stale ? result.verdict !== "fail" : null); lastRecent = Date.now(); }
    }
  }, 2000);
})();
