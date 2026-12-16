// Product app: single-column form rendered from the product schema, live drawings, results.
"use strict";
const KEY = decodeURIComponent(location.pathname.split("/")[2] || "double_tee");
const CASES = ["D", "Dnc", "L", "Lr", "S", "R", "W", "E"];
let P = null;               // product schema {key, title, form: [sections], checks, ...}
let model = null;           // the JSON model being edited
let pv = null;              // last preview
let result = null;          // last analysis
let serverIssues = [];      // from /api/validate
let rawInvalid = {};        // path -> text that is not a number
let cur = "member";         // current section id
let view = "inputs";
let resTab = "charts";
let stale = false, dirty = false;
const openMore = new Set();
const groupToggles = {};    // table path -> {group: bool}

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
const pid = (p) => p.replace(/[^\w]/g, "_");
const clone = (o) => JSON.parse(JSON.stringify(o));
const fmt = (v, d = 1) => (v == null || !isFinite(v)) ? "—" : Number(v).toFixed(d);
const num = (v) => (v == null || v === "") ? null : Number(v);

// ---------------------------------------------------------------- schema helpers
const sections = () => P.form;
const secById = (id) => P.form.find((s) => s.id === id);
const secIndex = (id) => P.form.findIndex((s) => s.id === id);

function visible(f) {
  const c = f.show_if;
  if (!c) return true;
  const v = getPath(model, c.path);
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
    if (rawInvalid[f.path] != null) { out.push({path: f.path, section: s.id, level: "error", message: `${f.label}: enter a number`}); continue; }
    if (f.type !== "number" && f.type !== "int") continue;
    const v = getPath(model, f.path);
    if (v == null) {
      if (!f.nullable && f.default == null && !(f.path.startsWith("extras.") && f.default !== undefined))
        out.push({path: f.path, section: s.id, level: "error", message: `${f.label} is required`});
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
function allIssues() { return cIssues.concat(serverIssues); }
function sectionIssues(id) { return allIssues().filter((i) => i.section === id); }

// ---------------------------------------------------------------- navigator
function renderNav() {
  const items = sections().map((s, i) => {
    const iss = sectionIssues(s.id);
    const ne = iss.filter((x) => x.level === "error").length, nw = iss.filter((x) => x.level === "warning").length;
    let badge = ne ? `<span class="badge err" title="${ne} error(s)">${ne}</span>` : nw ? `<span class="badge warn" title="${nw} warning(s)">${nw}</span>` : `<span class="badge ok" aria-label="complete">✓</span>`;
    if (s.check) badge = getPath(model, "extras." + s.check) ? (ne ? badge : `<span class="badge ok">on</span>`) : `<span class="badge off">off</span>`;
    const label = `${s.title}${ne ? `, ${ne} errors` : nw ? `, ${nw} warnings` : ""}`;
    return `<li><button type="button" data-nav="${s.id}" ${view === "inputs" && cur === s.id ? 'aria-current="step"' : ""} aria-label="${esc(i + 1 + ". " + label)}">
      <span class="num">${i + 1}</span><span class="tt" title="${esc(s.title)}">${esc(s.title)}</span>${badge}</button></li>`;
  }).join("");
  let rb = `<span class="badge off">—</span>`;
  if (result) rb = `<span class="badge ${result.pass ? "ok" : "err"}">${result.pass ? "PASS" : "FAIL"}</span>`;
  $("outline").innerHTML = `<h2>Inputs</h2><ol>${items}</ol><h2>Results</h2><ol><li><button type="button" data-view="results" ${view === "results" ? 'aria-current="page"' : ""}>
    <span class="num">✓</span><span>Results${stale && result ? " (out of date)" : ""}</span>${rb}</button></li></ol>`;
}

// ---------------------------------------------------------------- form rendering
function fieldValue(f) {
  if (rawInvalid[f.path] != null) return rawInvalid[f.path];
  const v = getPath(model, f.path);
  return v ?? (f.default ?? null);
}
function msgsFor(path) {
  return allIssues().filter((i) => i.path === path && i.row == null);
}
function msgHTML(list, id) {
  return `<div class="msg ${list[0] ? list[0].level : ""}" id="${id}" role="${list.some((m) => m.level === "error") ? "alert" : "status"}">${list.map((m) => esc(m.message)).join("<br>")}</div>`;
}
function fieldCls(list) { return list.some((m) => m.level === "error") ? "error" : list.some((m) => m.level === "warning") ? "warning" : ""; }

function inputField(f) {
  const id = "f_" + pid(f.path), hid = id + "_h", mid = id + "_m";
  const ms = msgsFor(f.path);
  const help = f.help ? `<p class="help" id="${hid}">${esc(f.help)}</p>` : "";
  const desc = `aria-describedby="${f.help ? hid + " " : ""}${mid}"`;
  const v = fieldValue(f);
  if (f.type === "bool") {
    return `<div class="field ${fieldCls(ms)}" data-field="${esc(f.path)}"><label class="chk"><input type="checkbox" id="${id}" data-path="${esc(f.path)}" data-kind="bool" ${v ? "checked" : ""} ${desc}> ${esc(f.label)}</label>${help}${msgHTML(ms, mid)}</div>`;
  }
  if (f.type === "choice") {
    const ch = f.choices || [];
    if (ch.length <= 3) {
      return `<fieldset class="field ${fieldCls(ms)}" data-field="${esc(f.path)}"><legend>${esc(f.label)}</legend>${help}<div class="radios">${ch.map(([val, lab], k) =>
        `<label><input type="radio" name="${id}" id="${id}_${k}" data-path="${esc(f.path)}" data-kind="choice" value="${esc(JSON.stringify(val))}" ${JSON.stringify(val) === JSON.stringify(v) ? "checked" : ""}> ${esc(lab)}</label>`).join("")}</div>${msgHTML(ms, mid)}</fieldset>`;
    }
    return `<div class="field ${fieldCls(ms)}" data-field="${esc(f.path)}"><label for="${id}">${esc(f.label)}</label>${help}<div class="inp"><select id="${id}" data-path="${esc(f.path)}" data-kind="choice" ${desc}>${ch.map(([val, lab]) =>
      `<option value="${esc(JSON.stringify(val))}" ${JSON.stringify(val) === JSON.stringify(v) ? "selected" : ""}>${esc(lab)}</option>`).join("")}</select></div>${msgHTML(ms, mid)}</div>`;
  }
  const isText = f.type === "text";
  const ph = f.blank ? `placeholder="blank = ${esc(f.blank)}"` : "";
  return `<div class="field ${fieldCls(ms)}" data-field="${esc(f.path)}"><label for="${id}">${esc(f.label)}</label>${help}
    <div class="inp ${isText ? "text" : ""}"><input type="text" id="${id}" data-path="${esc(f.path)}" data-kind="${f.type}" ${isText ? "" : 'inputmode="decimal"'} autocomplete="off"
      value="${esc(v ?? "")}" ${ph} ${desc} ${ms.some((m) => m.level === "error") ? 'aria-invalid="true"' : ""}>${f.unit ? `<span class="unit">${esc(f.unit)}</span>` : ""}</div>${msgHTML(ms, mid)}</div>`;
}

function noteHTML(f) {
  let t = f.text;
  if (f.dynamic === "load_width" && pv && pv.load_width_ft) t = `Area loads act over ${pv.load_width_ft.toFixed(2)} ft (${(pv.load_width_ft * 12).toFixed(1)} in): 1 psf = ${pv.load_width_ft.toFixed(2)} plf.`;
  if (f.dynamic === "ledge_projection") {
    const s = model.section || {};
    const w = (s.flange_width ?? 0) - (s.stem_width ?? 0);
    t = KEY === "l_beam" ? `Ledge projection = ${fmt(w, 2)} in.` : s.stem_from_right == null ? `Ledge projection = ${fmt(w / 2, 2)} in each side.` : `Ledges: left ${fmt(w - s.stem_from_right, 2)} in, right ${fmt(s.stem_from_right, 2)} in.`;
  }
  return `<div class="formnote">${esc(t)}</div>`;
}

function fieldHTML(f) {
  if (!visible(f)) return "";
  if (isInput(f)) return inputField(f);
  if (f.type === "note") return noteHTML(f);
  if (f.type === "subhead") return `<h2 class="subhead">${esc(f.text)}</h2>`;
  if (f.type === "table") return tableHTML(f);
  if (f.type === "widget") return widgetHTML(f);
  if (f.type === "check_toggle") {
    const on = !!getPath(model, f.path);
    return `<div class="check-toggle"><label class="chk"><input type="checkbox" id="tg_${pid(f.path)}" data-toggle="${esc(f.path)}" ${on ? "checked" : ""}> ${esc(f.label)}</label>
      <p class="help" style="margin:4px 0 0 28px">${on ? "The check runs with the analysis; its results appear under Results." : "Off: this design check is not run."}</p></div>`;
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
    if (pending && pending !== last) { out += fieldHTML(pending); last = pending; }
    out += h;
  }
  return out;
}

function splitParts(s) {
  const main = [], adv = [];
  let sub = null;
  for (const f of s.fields) {
    if (f.type === "subhead") { sub = f; main.push(f); adv.push(f); continue; }
    (f.advanced ? adv : main).push(f);
  }
  return [main, adv];
}

function renderSection() {
  const s = secById(cur) || sections()[0];
  cur = s.id;
  const i = secIndex(s.id);
  const [mainF, advF] = splitParts(s);
  const fieldPaths = new Set(s.fields.filter((f) => f.path && visible(f)).map((f) => f.path));
  const loose = sectionIssues(s.id).filter((m) => !m.path || !fieldPaths.has(m.path));
  let h = `<div class="form-head"><h1 tabindex="-1" id="secHead"><span class="n">${i + 1}.</span> ${esc(s.title)}</h1>${s.intro ? `<p class="intro">${esc(s.intro)}</p>` : ""}</div>`;
  if (loose.length) h += `<ul class="msgs section-msgs">${loose.map((m) => `<li class="${m.level}">${esc(m.message)}</li>`).join("")}</ul>`;
  h += partHTML(mainF);
  const advHTML = partHTML(advF);
  const nAdv = advF.filter((f) => f.type !== "subhead" && visible(f)).length;
  if (advHTML) h += `<details class="more" id="more_${s.id}" ${openMore.has(s.id) ? "open" : ""}><summary>More options (${nAdv})</summary>${advHTML}</details>`;
  const prev = sections()[i - 1], next = sections()[i + 1];
  h += `<div class="form-foot">${prev ? `<button class="btn" type="button" data-nav="${prev.id}">← ${esc(prev.title)}</button>` : "<span></span>"}
    ${next ? `<button class="btn" type="button" data-nav="${next.id}">${esc(next.title)} →</button>` : `<button class="btn primary" type="button" data-act="analyze">▶ Analyze</button>`}</div>`;
  $("main").innerHTML = h;
}

// keep focus, scroll positions and open <details> across re-renders
function rerender() {
  if (view !== "inputs") { renderNav(); return; }
  const a = document.activeElement;
  const aid = a && a.id, sel = a && a.selectionStart != null ? [a.selectionStart, a.selectionEnd] : null;
  const scrolls = [...document.querySelectorAll(".tblwrap")].map((e) => [e.id, e.scrollTop, e.scrollLeft]);
  renderSection(); renderNav();
  for (const [id, t, l] of scrolls) { const e = $(id); if (e) { e.scrollTop = t; e.scrollLeft = l; } }
  if (aid) { const e = $(aid); if (e) { e.focus({preventScroll: true}); if (sel && e.setSelectionRange) try { e.setSelectionRange(...sel); } catch (x) {} } }
}

// ---------------------------------------------------------------- tables
const hasData = (v) => !(v == null || v === "" || v === 0 || v === false || v === "straight");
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
    return `${rows.length} strands, Aps ${aps.toFixed(3)} in²${deb ? `, ${deb} debonded` : ""}${dr ? `, ${dr} draped` : ""}`;
  }
  if (f.summary === "bars") return `${rows.length} bars, As ${rows.reduce((a, r) => a + (+r.area_in2 || 0), 0).toFixed(2)} in²`;
  return rows.length ? `${rows.length} ${f.row_label}${rows.length === 1 ? "" : "s"}` : "";
}
function tableHTML(f) {
  const rows = getPath(model, f.path) || [];
  const groups = f.groups || [];
  const on = new Set(groups.filter((g) => groupOn(f, g, rows)).map((g) => g.id));
  const cols = f.columns.filter((c) => !c.group || on.has(c.group));
  const tid = "t_" + pid(f.path);
  const iss = allIssues().filter((i) => i.path === f.path);
  const rowIss = {};
  for (const m of iss) if (m.row != null) (rowIss[m.row] = rowIss[m.row] || []).push(m);
  let tools = "";
  if (groups.length) {
    const cg = groups.filter((g) => g.case), og = groups.filter((g) => !g.case);
    tools = `<div class="tbl-tools" role="group" aria-label="Columns shown in ${esc(f.label)}">` +
      (cg.length ? `<span class="lab">Load cases:</span>` + cg.map((g) => `<button type="button" class="chip" data-grp="${esc(f.path)}" data-g="${g.id}" aria-pressed="${on.has(g.id)}" title="${esc(g.help || g.label)}">${esc(g.label)}</button>`).join("") : "") +
      (og.length ? `<span class="lab" style="margin-left:${cg.length ? 10 : 0}px">Show:</span>` + og.map((g) => `<button type="button" class="chip" data-grp="${esc(f.path)}" data-g="${g.id}" aria-pressed="${on.has(g.id)}">${esc(g.label)}</button>`).join("") : "") + `</div>`;
  }
  const head = `<tr><th scope="col">#</th>${cols.map((c) => `<th scope="col" title="${esc(c.help || "")}">${esc(c.label)}${c.unit ? ` <span class="u">(${esc(c.unit)})</span>` : ""}</th>`).join("")}<th><span class="sr-only">Delete</span></th></tr>`;
  const body = rows.map((r, i) => {
    const cls = rowIss[i] ? (rowIss[i].some((m) => m.level === "error") ? "err" : "warning") : "";
    return `<tr class="${cls}"><td class="idx">${i + 1}</td>${cols.map((c) => cellHTML(f, c, r, i)).join("")}
      <td><button type="button" class="btn ghost small danger" data-del="${esc(f.path)}" data-i="${i}" aria-label="Delete ${esc(f.row_label)} ${i + 1}">✕</button></td></tr>`;
  }).join("");
  const loose = iss.filter((m) => m.row == null), rowMsgs = iss.filter((m) => m.row != null);
  const msgs = loose.concat(rowMsgs);
  return `<div class="field tblfield" data-field="${esc(f.path)}"><div class="lab">${esc(f.label)}</div>${f.help ? `<p class="help">${esc(f.help)}</p>` : ""}${tools}
    <div class="tblwrap" id="${tid}_w">${rows.length ? `<table class="tbl" id="${tid}"><thead>${head}</thead><tbody>${body}</tbody></table>` : `<div class="empty-row">No ${esc(f.row_label)}s yet.</div>`}</div>
    <div class="tbl-foot"><button type="button" class="btn small" data-add="${esc(f.path)}">+ Add ${esc(f.row_label)}</button>
      ${rows.length > 1 ? `<button type="button" class="btn small ghost danger" data-clear="${esc(f.path)}">Clear all</button>` : ""}<span class="sum">${tableSummary(f, rows)}</span></div>
    ${msgs.length ? msgHTML(msgs, tid + "_m") : ""}</div>`;
}
function cellHTML(f, c, r, i) {
  const id = `c_${pid(f.path)}_${i}_${pid(c.key)}`;
  const v = getPath(r, c.key);
  const aria = `aria-label="${esc(f.row_label)} ${i + 1} ${esc(c.label)}${c.unit ? " (" + esc(c.unit) + ")" : ""}"`;
  const data = `data-tpath="${esc(f.path)}" data-i="${i}" data-k="${esc(c.key)}" data-ct="${c.type}"`;
  if (c.type === "bool") return `<td><input type="checkbox" id="${id}" ${data} ${v ? "checked" : ""} ${aria}></td>`;
  if (c.type === "choice") return `<td><select id="${id}" ${data} ${aria}>${c.choices.map((o) => `<option ${o === (v ?? c.choices[0]) ? "selected" : ""}>${esc(o)}</option>`).join("")}</select></td>`;
  return `<td><input type="text" id="${id}" ${data} ${c.type === "text" ? 'class="wide"' : 'inputmode="decimal"'} value="${esc(v ?? "")}" ${aria} autocomplete="off"></td>`;
}
function newRow(f) {
  const rows = getPath(model, f.path) || [];
  let r;
  if (f.row_label === "strand" && rows.length) r = clone(rows[rows.length - 1]);
  else r = clone(f.blank || {});
  for (const k of Object.keys(r)) {
    if (r[k] !== null) continue;
    if (k === "end_ft") r[k] = model.length_ft;
    else if (k === "x_ft") r[k] = +(model.length_ft / 2).toFixed(3);
    else delete r[k];
  }
  if (f.row_label === "strand" && !rows.length) r.pull = model.strands?.pull ?? 0.7;
  return r;
}

// ---------------------------------------------------------------- widgets
const STRAND_DIAS = [[0.375, 0.085, "3/8"], [0.4375, 0.115, "7/16"], [0.5, 0.153, "1/2"], [0.52, 0.167, "0.52 (1/2 special)"], [0.6, 0.217, "0.6"], [0.7, 0.294, "0.7"]];
const BAR = {3: [0.11, 0.375], 4: [0.20, 0.5], 5: [0.31, 0.625], 6: [0.44, 0.75], 7: [0.60, 0.875], 8: [0.79, 1.0], 9: [1.00, 1.128], 10: [1.27, 1.27], 11: [1.56, 1.41]};
const wState = {};   // widget input values kept across re-renders
function wInput(w, key, label, unit, def, help, opts = {}) {
  const id = `w_${w}_${key}`;
  const v = wState[id] ?? def;
  if (opts.choices) {
    return `<div class="field"><label for="${id}">${esc(label)}</label>${help ? `<p class="help">${esc(help)}</p>` : ""}<div class="inp"><select id="${id}" data-w="${id}">${opts.choices.map(([val, lab]) => `<option value="${esc(val)}" ${String(val) === String(v) ? "selected" : ""}>${esc(lab)}</option>`).join("")}</select></div></div>`;
  }
  if (opts.check) return `<div class="field"><label class="chk"><input type="checkbox" id="${id}" data-w="${id}" ${v ? "checked" : ""}> ${esc(label)}</label></div>`;
  return `<div class="field"><label for="${id}">${esc(label)}</label>${help ? `<p class="help">${esc(help)}</p>` : ""}<div class="inp"><input type="text" id="${id}" data-w="${id}" value="${esc(v ?? "")}" ${opts.text ? "" : 'inputmode="decimal"'} autocomplete="off">${unit ? `<span class="unit">${esc(unit)}</span>` : ""}</div></div>`;
}
const wv = (w, key, def) => { const e = $(`w_${w}_${key}`); if (!e) return def; return e.type === "checkbox" ? e.checked : e.value; };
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
  const tool = (inner) => `<div class="tool" role="group" aria-label="${esc(f.label)}"><div class="lab">${esc(f.label)}</div>${f.help ? `<p class="help">${esc(f.help)}</p>` : ""}${inner}</div>`;
  if (f.widget === "stem_rows") return stemRowsHTML(f);
  if (f.widget === "polygon") return polygonHTML(f);
  if (f.widget === "strand_pattern") {
    const modes = (o.modes || ["grid"]).map((m) => [m, m === "stem" ? "One strand per stem in each row" : "Rows × evenly spaced columns"]);
    const mode = wState["w_sp_mode"] ?? modes[0][0];
    return tool(wInput("sp", "mode", "Pattern", "", mode, "", {choices: modes}) +
      wInput("sp", "rows", "Row heights", "in", "2, 4, 6, 8", "Comma-separated heights above the bottom.", {text: true}) +
      (mode === "grid" ? wInput("sp", "cols", "Strands per row", "", 4, "") + wInput("sp", "xl", "First strand x", "in", 4, "From the left edge.") + wInput("sp", "xr", "Last strand x", "in", 20, "") : "") +
      wInput("sp", "dia", "Strand size", "", 0.5, "", {choices: STRAND_DIAS.map(([d, a, l]) => [d, l + " in"])}) +
      wInput("sp", "pull", "Pull", "fpj / fpu", model.strands?.pull ?? 0.7, "") +
      wInput("sp", "deb", "Debond length at each end", "in", 0, "0 = fully bonded.") +
      `<div class="row"><button type="button" class="btn" data-act="sp-append">Append strands</button><button type="button" class="btn" data-act="sp-replace">Replace all strands</button></div>`);
  }
  if (f.widget === "bar_row") {
    return tool(wInput("br", "size", "Bar size", "", 5, "", {choices: Object.keys(BAR).map((n) => [n, "#" + n])}) +
      wInput("br", "y", "Height y", "in", 2, "Above the bottom of the precast.") + wInput("br", "n", "Number of bars", "", 2, "") +
      wInput("br", "xl", "First bar x", "in", 4, "From the left edge.") + wInput("br", "xr", "Last bar x", "in", 20, "") +
      wInput("br", "from", "From", "ft", 0, "") + wInput("br", "to", "To", "ft", model.length_ft, "") +
      `<div class="row"><button type="button" class="btn" data-act="br-append">Add bars</button></div>`);
  }
  if (f.widget === "ledge_load") {
    const sides = (o.sides || ["left", "right"]).map((s) => [s, s === "left" ? "Left ledge" : "Right ledge"]);
    return tool((sides.length > 1 ? wInput("ll", "side", "Ledge", "", sides[0][0], "", {choices: sides.concat([["both", "Both ledges"]])}) : "") +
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
      wInput("ps", "off", "Bearing line from the wall face", "in", (getPath(model, o.ledge_path || "section.flange_width") || 8) / 2, "Eccentricity = wall thickness / 2 + this.") +
      wInput("ps", "replace", "Replace the existing point loads", "", false, "", {check: true}) +
      `<div class="row"><button type="button" class="btn" data-act="ps-add">Add reactions</button></div>`);
  }
  return "";
}

function stemRowsHTML(f) {
  const list = model.strands?.list || [];
  const rows = new Map();
  let draped = 0;
  list.forEach((s, i) => {
    if (s.drape_x1_ft != null || s.profile) { draped++; return; }
    const k = (+s.y_in).toFixed(3);
    if (!rows.has(k)) rows.set(k, {y: +s.y_in, idx: [], ds: new Set(), de: new Set(), dia: s.diameter_in, pull: s.pull});
    const r = rows.get(k); r.idx.push(i); r.ds.add(+(s.debond_start_in || 0)); r.de.add(+(s.debond_end_in || 0));
  });
  const sorted = [...rows.values()].sort((a, b) => a.y - b.y);
  const nStem = (model.section?.stems) || 2;
  const one = (set) => set.size === 1 ? [...set][0] : "";
  const body = sorted.map((r, k) => `<tr><td class="idx">${k + 1}</td>
    <td><input type="text" inputmode="decimal" id="sr_${k}_y" data-sr="${k}" data-k="y" value="${r.y}" aria-label="Row ${k + 1} height (in)"></td>
    <td class="idx" style="text-align:left">${r.idx.length} ${r.idx.length === nStem ? "" : `<span class="muted">(${nStem} stems)</span>`}</td>
    <td><input type="text" inputmode="decimal" id="sr_${k}_ds" data-sr="${k}" data-k="ds" value="${one(r.ds)}" placeholder="${r.ds.size > 1 ? "mixed" : ""}" aria-label="Row ${k + 1} debond left (in)"></td>
    <td><input type="text" inputmode="decimal" id="sr_${k}_de" data-sr="${k}" data-k="de" value="${one(r.de)}" placeholder="${r.de.size > 1 ? "mixed" : ""}" aria-label="Row ${k + 1} debond right (in)"></td>
    <td><button type="button" class="btn ghost small danger" data-srdel="${k}" aria-label="Delete row ${k + 1}">✕</button></td></tr>`).join("");
  srRows = sorted;
  const aps = list.reduce((a, s) => a + (+s.area_in2 || 0), 0);
  const iss = allIssues().filter((i) => i.path === "strands.list");
  return `<div class="field tblfield"><div class="lab">${esc(f.label)}</div><p class="help">${esc(f.help)} Heights from the bottom of the stems; debond lengths from each end.</p>
    <div class="tblwrap" id="sr_w"><table class="tbl"><thead><tr><th>#</th><th>Height <span class="u">(in)</span></th><th>Strands</th><th>Debond left <span class="u">(in)</span></th><th>Debond right <span class="u">(in)</span></th><th><span class="sr-only">Delete</span></th></tr></thead><tbody>${body || `<tr><td colspan="6" class="empty-row">No strand rows.</td></tr>`}</tbody></table></div>
    <div class="tbl-foot"><label class="sr-only" for="sr_new">New row height (in)</label><div class="inp" style="max-width:9rem"><input type="text" inputmode="decimal" id="sr_new" placeholder="height" autocomplete="off"><span class="unit">in</span></div>
      <button type="button" class="btn small" data-act="sr-add">+ Add row</button><span class="sum">${list.length} strands, Aps ${aps.toFixed(3)} in²${draped ? `, ${draped} draped (edit under More options)` : ""}</span></div>
    ${iss.length ? msgHTML(iss, "sr_m") : ""}</div>`;
}
let srRows = [];

function polygonHTML(f) {
  const s = model.section || {};
  const txt = (pts) => (pts || []).map((p) => p.join(", ")).join("\n");
  const iss = allIssues().filter((i) => i.path === "section");
  return `<div class="field"><label for="polyOutline">Outline points</label><p class="help">${esc(f.help)}</p><textarea class="poly" id="polyOutline" data-poly="outline" rows="10">${esc(txt(s.outline))}</textarea></div>
    <div class="field"><label for="polyVoids">Voids</label><p class="help">Openings inside the outline. Blank line between voids.</p><textarea class="poly" id="polyVoids" data-poly="voids" rows="4">${esc((s.voids || []).map(txt).join("\n\n"))}</textarea></div>
    <div class="field"><label for="polyShear">Shear webs</label><p class="help">Polygons counted for bw·d; blank = the whole outline.</p><textarea class="poly" id="polyShear" data-poly="shear" rows="4">${esc((s.shear || []).map(txt).join("\n\n"))}</textarea></div>
    ${iss.length ? msgHTML(iss, "poly_m") : ""}`;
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
    const out = [];
    for (const y of ys) for (const x of xs) out.push({x_in: +x.toFixed(4), y_in: y, area_in2: area, diameter_in: dia, pull, debond_start_in: deb, debond_end_in: deb});
    model.strands.list = act === "sp-replace" ? out : model.strands.list.concat(out);
    status(`${out.length} strands ${act === "sp-replace" ? "placed" : "added"}`);
  } else if (act === "br-append") {
    const [a, d] = BAR[wv("br", "size", "5")], y = wn("br", "y", 2), n = Math.max(1, Math.round(wn("br", "n", 1)));
    const x0 = wn("br", "xl", 0), x1 = wn("br", "xr", x0), s0 = wn("br", "from", 0), s1 = wn("br", "to", L);
    const xs = n === 1 ? [x0] : Array.from({length: n}, (_, i) => x0 + (x1 - x0) * i / (n - 1));
    model.mild = model.mild || {}; model.mild.bars = (model.mild.bars || []).concat(xs.map((x) => ({x_in: +x.toFixed(4), y_in: y, area_in2: a, diameter_in: d, start_ft: s0, end_ft: s1, start_anchor: "straight", end_anchor: "straight"})));
    status(`${xs.length} bars added`);
  } else if (act === "ll-add") {
    const o = (secById(cur).fields.find((f) => f.widget === "ledge_load") || {}).options || {};
    const sw = getPath(model, o.stem_width_path || "section.stem_width") || 0;
    const e = sw / 2 + wn("ll", "off", 4);
    let side = wv("ll", "side", (o.sides || ["left"])[0]);
    const sides = side === "both" ? ["left", "right"] : [side];
    model.loads = model.loads || {}; model.loads.lines = model.loads.lines || [];
    for (const sd of sides) {
      const row = {start_ft: wn("ll", "from", 0), end_ft: wn("ll", "to", L), ecc_in: +(sd === "right" ? e : -e).toFixed(4)};
      for (const c of ["D", "Dnc", "L", "S"]) { const v = wn("ll", c, 0); if (v) row[c + "_plf"] = v; }
      model.loads.lines.push(row);
    }
    status(`ledge load added (eccentricity ${e.toFixed(2)} in)`);
  } else if (act === "ps-add") {
    const wall = getPath(model, "section.stem_thickness") || 8;
    const side = getPath(model, "section.flange_side") === "left" ? -1 : 1;
    const e = side * (wall / 2 + wn("ps", "off", 4));
    const first = wn("ps", "first", 2.5), sp = Math.max(0.1, wn("ps", "sp", 5)), n = wn("ps", "n", null);
    const pts = [];
    for (let x = first, k = 0; x < L - 1e-6 && (n == null || k < n); x += sp, k++) {
      const p = {x_ft: +x.toFixed(4), ecc_in: +e.toFixed(4)};
      for (const c of ["D", "Dnc", "L", "S"]) { const v = wn("ps", c, 0); if (v) p[c + "_k"] = v; }
      pts.push(p);
    }
    model.loads = model.loads || {};
    model.loads.points = (wv("ps", "replace", false) ? [] : (model.loads.points || [])).concat(pts);
    status(`${pts.length} reactions added`);
  } else if (act === "sr-add") {
    const y = parseFloat($("sr_new").value);
    if (isNaN(y)) return status("Enter the row height", true);
    const last = model.strands.list.filter((s) => s.drape_x1_ft == null).slice(-1)[0] || {area_in2: 0.153, diameter_in: 0.5, pull: model.strands.pull ?? 0.7};
    for (const x of stemCentres()) model.strands.list.push({x_in: +x.toFixed(4), y_in: y, area_in2: last.area_in2, diameter_in: last.diameter_in, pull: last.pull ?? model.strands.pull ?? 0.7, debond_start_in: 0, debond_end_in: 0});
  } else return;
  changed(true);
}

// ---------------------------------------------------------------- events
document.addEventListener("click", (e) => {
  const t = e.target.closest("button, [data-nav], [data-view]");
  if (!t) return;
  if (t.dataset.nav) { goSection(t.dataset.nav); return; }
  if (t.dataset.view) { setView(t.dataset.view); return; }
  if (t.dataset.act === "analyze") { analyze(); return; }
  if (t.dataset.act) { widgetAction(t.dataset.act); return; }
  if (t.dataset.add) {
    const f = findField(t.dataset.add); const arr = getPath(model, f.path) || [];
    arr.push(newRow(f)); setPath(model, f.path, arr); changed(true);
    setTimeout(() => { const w = $("t_" + pid(f.path) + "_w"); if (w) w.scrollTop = w.scrollHeight; const inp = document.querySelector(`#t_${pid(f.path)} tbody tr:last-child input`); if (inp) inp.focus(); }, 0);
    return;
  }
  if (t.dataset.del) { const arr = getPath(model, t.dataset.del); arr.splice(+t.dataset.i, 1); serverIssues = serverIssues.filter((m) => m.path !== t.dataset.del); changed(true); return; }
  if (t.dataset.clear) { if (confirm("Remove every row of this table?")) { setPath(model, t.dataset.clear, []); changed(true); } return; }
  if (t.dataset.grp) {
    const f = findField(t.dataset.grp); const g = (f.groups || []).find((x) => x.id === t.dataset.g);
    const rows = getPath(model, f.path) || [];
    groupToggles[f.path] = groupToggles[f.path] || {};
    groupToggles[f.path][g.id] = !groupOn(f, g, rows);
    rerender(); const b = document.querySelector(`[data-grp="${CSS.escape(f.path)}"][data-g="${g.id}"]`); if (b) b.focus();
    return;
  }
  if (t.dataset.srdel != null) {
    const r = srRows[+t.dataset.srdel]; const drop = new Set(r.idx);
    model.strands.list = model.strands.list.filter((_, i) => !drop.has(i)); changed(true); return;
  }
});
document.addEventListener("toggle", (e) => {
  const d = e.target;
  if (d.tagName === "DETAILS" && d.id.startsWith("more_")) { const id = d.id.slice(5); d.open ? openMore.add(id) : openMore.delete(id); }
}, true);

function findField(path) {
  for (const s of sections()) for (const f of s.fields) if (f.path === path) return f;
  return null;
}

document.addEventListener("change", (e) => {
  const t = e.target;
  if (t.dataset.w) { wState[t.dataset.w] = t.type === "checkbox" ? t.checked : t.value; if (t.dataset.w === "w_sp_mode") rerender(); return; }
  if (t.id === "designName") { model.name = t.value; changed(false); return; }
  if (t.dataset.toggle) {
    const f = findField(t.dataset.toggle);
    if (t.checked) setPath(model, f.path, clone(f.defaults || {}));
    else { delPath(model, f.path); if (model.extras && !Object.keys(model.extras).length) delete model.extras; }
    changed(true); return;
  }
  if (t.dataset.poly) {
    const parse = (s) => s.trim() ? s.trim().split(/\n\s*\n/).map((b) => b.trim().split("\n").map((l) => l.split(/[,;\s]+/).filter(Boolean).map(Number))) : [];
    const k = t.dataset.poly; const v = parse(t.value);
    model.section[k] = k === "outline" ? (v[0] || []) : v;
    changed(false); return;
  }
  if (t.dataset.sr != null) {
    const r = srRows[+t.dataset.sr]; const v = t.value.trim() === "" ? 0 : parseFloat(t.value);
    if (isNaN(v)) return status("Enter a number", true);
    for (const i of r.idx) {
      const s = model.strands.list[i];
      if (t.dataset.k === "y") s.y_in = v; else if (t.dataset.k === "ds") s.debond_start_in = v; else s.debond_end_in = v;
    }
    changed(true); return;
  }
  if (t.dataset.tpath) {
    const row = getPath(model, t.dataset.tpath)[+t.dataset.i];
    const k = t.dataset.k, ct = t.dataset.ct;
    if (ct === "bool") setPath(row, k, t.checked);
    else if (ct === "choice" || ct === "text") setPath(row, k, t.value);
    else {
      const s = t.value.trim();
      if (s === "") delPath(row, k);
      else { const v = Number(s); if (isNaN(v)) { status(`"${s}" is not a number`, true); t.setAttribute("aria-invalid", "true"); return; } setPath(row, k, v); }
    }
    changed(t.dataset.tpath === "strands.list" || t.dataset.tpath === "mild.bars"); return;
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
      else { v = Number(s); if (isNaN(v)) { rawInvalid[p] = t.value; changed(true); return; } }
    }
    if (v === undefined) delPath(model, p); else setPath(model, p, v);
    for (const m of (f && f.mirror) || []) { if (v === undefined) delPath(model, m); else setPath(model, m, v); }
    if (p === "name") $("designName").value = model.name || "";
    changed(true);
  }
});
document.addEventListener("keydown", (e) => {
  if ((e.ctrlKey || e.metaKey) && e.key === "Enter") { e.preventDefault(); document.activeElement?.blur?.(); setTimeout(analyze, 0); }
  if ((e.ctrlKey || e.metaKey) && (e.key === "s" || e.key === "S")) { e.preventDefault(); save(); }
  if (e.key === "Enter" && e.target.id === "sr_new") { e.preventDefault(); widgetAction("sr-add"); }
});

function goSection(id) {
  cur = id; view = "inputs"; applyView();
  renderSection(); renderNav();
  $("main").scrollTop = 0; window.scrollTo(0, 0);
  const h = $("secHead"); if (h) h.focus({preventScroll: true});
  store.set("precast.section." + KEY, cur);
}

// ---------------------------------------------------------------- change handling, preview, validation
let timer = null;
function changed(rerenderNow) {
  dirty = true;
  if (result) { stale = true; $("staleText").hidden = false; }
  cIssues = clientIssues();
  if (rerenderNow) rerender(); else renderNav();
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
  else { $("secDesc").innerHTML = `<span class="err">Drawing not updated — ${esc(p.reason.message.replace(/^\w+Error: /, ""))}</span>`; }
  cIssues = clientIssues();
  if (view === "inputs") rerender(); else renderNav();
}

function status(s, bad) { $("statusText").textContent = s; $("statusText").style.color = bad ? "var(--bad)" : ""; }

// ---------------------------------------------------------------- drawings
function drawAll() {
  if (!pv) return;
  drawSection(pv);
  drawElevation(pv.elevation);
  drawProps(pv);
}
function drawSection(p) {
  const all = p.solids.flat().concat(p.topping.flat());
  const xs = all.map((q) => q[0]), ys = all.map((q) => q[1]);
  const x0 = Math.min(...xs), x1 = Math.max(...xs), y0 = Math.min(...ys), y1 = Math.max(...ys);
  const W = 520, H = 300, pad = 26;
  const s = Math.min((W - 2 * pad) / (x1 - x0 || 1), (H - 2 * pad) / (y1 - y0 || 1));
  const ox = (W - s * (x1 - x0)) / 2, oy = (H - s * (y1 - y0)) / 2;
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
  // dimensions: overall width and depth
  g += `<text x="${(X(x0) + X(x1)) / 2}" y="${Math.max(12, Y(y1) - 8)}" font-size="11" text-anchor="middle" fill="var(--muted)">${fmt(x1 - x0, 2)} in</text>`;
  g += `<text x="${X(x1) + 6}" y="${(Y(y0) + Y(y1)) / 2}" font-size="11" fill="var(--muted)" dominant-baseline="middle">${fmt(y1 - y0, 2)}</text>`;
  $("secSvg").innerHTML = `<svg viewBox="0 0 ${W} ${H}" aria-hidden="true">${g}</svg>`;
  $("secLegend").innerHTML = `<span><i style="background:var(--concrete)"></i>precast</span>${p.topping.length ? `<span><i style="background:var(--topping)"></i>topping</span>` : ""}<span><i style="background:var(--strand)"></i>strand</span><span>○ debonded</span>${p.strands.some((q) => q.y_mid != null) ? "<span>◌ draped (midspan)</span>" : ""}${(p.bars || []).length ? `<span><i style="background:var(--bar)"></i>bar</span>` : ""}<span><i style="background:none;border:1px dashed var(--accent)"></i>shear web</span>`;
  $("secDesc").textContent = p.describe;
}

function drawElevation(e) {
  if (!e) return;
  const W = 640, H = 250, l = 34, r = 34, top = 78, hpx = 70;
  const L = e.L, Ht = e.H_total || e.H;
  const sx = (W - l - r) / L, sy = hpx / Math.max(Ht - (e.ymin || 0), 1);
  const X = (x) => l + x * sx, Y = (y) => top + hpx - (y - (e.ymin || 0)) * sy;
  let g = "";
  // concrete with dap notches
  const notch = (end) => { const n = (e.extras || []).find((s) => s.type === "notch" && s.end === end); return n ? {...n, length: Math.max(n.length, 10 / sx)} : null; };
  const ns = notch("start"), ne = notch("end");
  const dd = (n) => Math.min(n.depth, e.H * 0.8);
  const pts = [[0, ns ? dd(ns) : 0], ...(ns ? [[ns.length, dd(ns)], [ns.length, 0]] : []), ...(ne ? [[L - ne.length, 0], [L - ne.length, dd(ne)], [L, dd(ne)]] : [[L, 0]]), [L, e.H], [0, e.H]];
  g += `<path d="M${pts.map((p) => `${X(p[0]).toFixed(1)},${Y(p[1]).toFixed(1)}`).join("L")}Z" fill="var(--concrete)" stroke="var(--concrete-edge)" stroke-width="1"/>`;
  if (e.topping > 0) g += `<rect x="${X(0)}" y="${Y(Ht)}" width="${L * sx}" height="${(Ht - e.H) * sy}" fill="var(--topping)" stroke="var(--concrete-edge)" stroke-width=".8"/>`;
  for (const s of [ns, ne]) if (s) g += `<text x="${X(s.end === "start" ? s.length / 2 : L - s.length / 2)}" y="${Y(0) + 12}" font-size="10" text-anchor="middle" fill="var(--muted)">dap</text>`;
  // stirrups
  for (const z of e.stirrups || []) {
    const n = Math.min(80, Math.floor((z.x1 - z.x0) / Math.max(z.s, 1)) + 1);
    for (let k = 0; k < n; k++) { const x = X(z.x0 + k * (z.x1 - z.x0) / Math.max(n - 1, 1)); g += `<line x1="${x}" x2="${x}" y1="${Y(e.H) + 3}" y2="${Y(0) - 3}" stroke="var(--accent)" stroke-width=".7" opacity=".55"/>`; }
  }
  // bars
  for (const b of e.bars || []) g += `<line x1="${X(b.x0)}" x2="${X(b.x1)}" y1="${Y(b.y)}" y2="${Y(b.y)}" stroke="${b.kind === "mesh" ? "var(--muted)" : "var(--bar)"}" stroke-width="1.4"/>`;
  // strands: bonded solid, debonded dashed
  for (const s of e.strands || []) {
    const prof = s.profile || [[0, s.y], [L, s.y]];
    const yAt = (x) => { if (x <= prof[0][0]) return prof[0][1]; for (let i = 1; i < prof.length; i++) if (x <= prof[i][0]) { const [a, b] = [prof[i - 1], prof[i]]; return b[0] > a[0] ? a[1] + (b[1] - a[1]) * (x - a[0]) / (b[0] - a[0]) : b[1]; } return prof[prof.length - 1][1]; };
    const seg = (x0, x1, dash) => { if (x1 <= x0) return; const xs = [x0, ...prof.map((p) => p[0]).filter((x) => x > x0 && x < x1), x1]; g += `<path d="M${xs.map((x) => `${X(x).toFixed(1)},${Y(yAt(x)).toFixed(1)}`).join("L")}" fill="none" stroke="var(--strand)" stroke-width="${dash ? 1 : 1.3}" ${dash ? 'stroke-dasharray="3 3" opacity=".6"' : ""}><title>${s.n} strand(s) at ${s.y} in${s.ds || s.de ? `, debonded ${s.ds}/${s.de} in` : ""}</title></path>`; };
    seg(0, s.ds, true); seg(s.ds, L - s.de, false); seg(L - s.de, L, true);
  }
  // supports
  for (const x of e.bearings) {
    const cx = X(x), y = Y(e.ymin || 0) + (ns || ne ? 0 : 0);
    g += `<path d="M${cx},${y + 1} l-7,12 h14 z" fill="var(--panel)" stroke="var(--ink)" stroke-width="1.2"><title>support at ${(x / 12).toFixed(2)} ft</title></path>`;
  }
  // lift points
  const liftCol = {stripping: "var(--c4)", transportation: "var(--c3)", erection: "var(--c1)"};
  let k = 0;
  for (const [name, xs] of Object.entries(e.lifts || {})) {
    for (const x of xs) g += `<path d="M${X(x)},${Y(Ht) - 2} v-14 m-4,4 l4,-4 l4,4" fill="none" stroke="${liftCol[name]}" stroke-width="1.4" transform="translate(${k * 4},0)"><title>${name} lift at ${(x / 12).toFixed(2)} ft</title></path>`;
    k++;
  }
  // loads above the member
  const base = Y(Ht) - 22;
  const wmax = Math.max(1, ...e.lines.map((ln) => Math.max(Math.abs(ln.w0), Math.abs(ln.w1))));
  e.lines.forEach((ln, i) => {
    const h0 = 6 + 26 * Math.abs(ln.w0) / wmax, h1 = 6 + 26 * Math.abs(ln.w1) / wmax;
    const ledge = Math.abs(ln.ecc) > 1e-9;
    const yb = base - i * 0;
    g += `<path d="M${X(ln.x0)},${yb} L${X(ln.x0)},${yb - h0} L${X(ln.x1)},${yb - h1} L${X(ln.x1)},${yb} Z" fill="var(--load)" fill-opacity="${ledge ? .08 : .14}" stroke="var(--load)" stroke-width="1" ${ledge ? 'stroke-dasharray="4 3"' : ""}><title>${ln.cases.join("+")}: ${ln.w0.toFixed(0)}${ln.w1 !== ln.w0 ? "–" + ln.w1.toFixed(0) : ""} plf${ledge ? `, ecc ${ln.ecc} in (ledge)` : ""}</title></path>`;
  });
  for (const p of e.points) g += `<path d="M${X(p.x)},${base - 34} V${base - 2} m-4,-6 l4,6 l4,-6" fill="none" stroke="var(--load)" stroke-width="1.6"><title>${p.P.toFixed(1)} kip at ${(p.x / 12).toFixed(2)} ft${p.ecc ? `, ecc ${p.ecc} in` : ""}</title></path>`;
  for (const m of e.moments) g += `<path d="M${X(m.x) - 8},${base - 12} a8,8 0 1 1 16,0" fill="none" stroke="var(--load)" stroke-width="1.5"><title>applied moment at ${(m.x / 12).toFixed(2)} ft</title></path>`;
  // dimension line
  const yd = H - 16;
  g += `<line x1="${X(0)}" x2="${X(L)}" y1="${yd}" y2="${yd}" stroke="var(--muted)" stroke-width=".8"/><line x1="${X(0)}" x2="${X(0)}" y1="${yd - 4}" y2="${yd + 4}" stroke="var(--muted)"/><line x1="${X(L)}" x2="${X(L)}" y1="${yd - 4}" y2="${yd + 4}" stroke="var(--muted)"/>`;
  const span = (e.bearings[1] - e.bearings[0]) / 12;
  g += `<text x="${X(L / 2)}" y="${yd - 4}" font-size="11" text-anchor="middle" fill="var(--muted)">length ${(L / 12).toFixed(2)} ft · span ${span.toFixed(2)} ft</text>`;
  $("elvSvg").innerHTML = `<svg viewBox="0 0 ${W} ${H}" aria-hidden="true">${g}</svg>`;
  const lifts = Object.keys(e.lifts || {});
  $("elvLegend").innerHTML = `<span><i style="background:var(--strand)"></i>strands (dashed = debonded)</span>${(e.bars || []).length ? `<span><i style="background:var(--bar)"></i>bars</span>` : ""}${(e.stirrups || []).length ? `<span><i style="background:var(--accent)"></i>stirrups</span>` : ""}<span><i style="background:var(--load)"></i>loads${e.lines.some((x) => x.ecc) ? " (dashed = ledge/eccentric)" : ""}</span>${lifts.map((n) => `<span><i style="background:${liftCol[n]}"></i>${n} lifts</span>`).join("")}`;
}

function drawProps(p) {
  const rows = Object.entries(p.props).map(([k, v]) => `<tr><td>${k}</td><td>${v.A.toFixed(1)}</td><td>${v.yb.toFixed(2)}</td><td>${v.I.toFixed(0)}</td><td>${v.Sb.toFixed(0)}</td><td>${v.St.toFixed(0)}</td></tr>`).join("");
  $("props").innerHTML = `<table class="props"><thead><tr><th></th><th>A in²</th><th>yb in</th><th>I in⁴</th><th>Sb in³</th><th>St in³</th></tr></thead><tbody>${rows}</tbody></table>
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
    addRecent(KEY, model, result.pass);
    updateStatusBar();
    setView("results");
  } catch (e) {
    status("Analysis failed: " + e.message, true);
    result = null; updateStatusBar();
  } finally { $("runBtn").disabled = false; }
}

function updateStatusBar() {
  const c = $("verdictChip");
  if (!result) { c.className = "verdict-chip none"; c.textContent = "Not analyzed"; $("govText").textContent = ""; return; }
  c.className = "verdict-chip " + (result.pass ? "pass" : "fail");
  c.textContent = result.pass ? "✓ PASS" : "✗ FAIL";
  const g = result.governing;
  $("govText").textContent = g ? `Governing: ${g.name}${g.util != null ? " " + g.util.toFixed(2) : ""}` : "";
  renderNav();
}

function ubar(u) {
  if (u == null) return `<span class="muted">—</span>`;
  const w = Math.min(u, 1.2) / 1.2 * 100;
  const cls = u > 1 ? "over" : u > 0.9 ? "hi" : "";
  return `<div class="ubar" role="img" aria-label="utilization ${u.toFixed(2)}"><div class="track"><div class="fill ${cls}" style="width:${w.toFixed(1)}%"></div><div class="one"></div></div><span class="val">${u.toFixed(2)}</span></div>`;
}

function renderResults() {
  const m = $("main");
  if (!result) {
    m.innerHTML = `<div class="form-head"><h1 tabindex="-1" id="secHead">Results</h1></div><div class="empty"><p>Run the analysis to see the checks.</p><button class="btn primary" data-act="analyze" type="button">▶ Analyze</button></div>` + loadTableHTML();
    return;
  }
  const r = result, g = r.governing;
  const nFail = r.checks.filter((c) => !c.ok).length;
  let h = `<div class="form-head"><h1 tabindex="-1" id="secHead">Results <span class="n" style="font-size:14px">${esc(model.name || "")}</span></h1></div>`;
  if (stale) h += `<div class="msgs" role="status" style="color:var(--warn)">Inputs changed after this analysis — press Analyze to update.</div>`;
  h += `<section class="verdict ${r.pass ? "pass" : "fail"}" aria-label="Overall result"><div class="big">${r.pass ? "PASS" : "FAIL"}</div>
    <div class="gov">${g ? `Governing: ${esc(g.name)}${g.util != null ? ` — utilization ${g.util.toFixed(2)}` : ""}` : ""}</div>
    <div class="sub">${g ? esc(g.detail) + " · " : ""}${r.checks.length} checks, ${nFail ? `<b>${nFail} failing</b>` : "none failing"} · span ${r.span_ft.toFixed(2)} ft</div></section>`;
  if (r.warnings?.length) h += `<ul class="msgs">${r.warnings.map((w) => `<li class="warning">${esc(w)}</li>`).join("")}</ul>`;
  h += `<h2 class="subhead">Key results for ${esc(P.title)}</h2><div class="hl-grid">${r.highlights.map((x) => `<div class="hl ${x.status}"><div class="k">${esc(x.label)}</div><div class="v">${esc(x.value)}</div><div class="d">${esc(x.detail)}</div></div>`).join("")}</div>`;
  const rows = r.checks.slice().sort((a, b) => (a.ok - b.ok) || ((b.util ?? -1) - (a.util ?? -1)));
  h += `<h2 class="subhead">All checks, highest utilization first</h2><table class="checks"><thead><tr><th>Result</th><th>Check</th><th>Utilization</th><th>Value</th></tr></thead><tbody>${rows.map((c) =>
    `<tr><td class="st ${c.status}">${c.status === "pass" ? "✓ ok" : c.status === "fail" ? "✗ FAIL" : "i"}</td><td>${esc(c.name)}${c.group !== "member" && c.group !== "stage" ? ` <span class="grp">${esc(c.group_title || c.group)}</span>` : ""}</td><td class="u">${ubar(c.util)}</td><td>${esc(c.detail)}</td></tr>`).join("")}</tbody></table>`;
  const tabs = [["charts", "Charts along the member"], ["stages", "Stages"]].concat(Object.keys(r.extras || {}).map((k) => ["x-" + k, r.extras_titles[k] || k]))
    .concat([["report", "Report"], ["loadtable", "Load table"], ["messages", `Messages (${r.messages.length})`]]);
  if (!tabs.some((t) => t[0] === resTab)) resTab = "charts";
  h += `<div class="tabs" role="tablist">${tabs.map(([k, t]) => `<button type="button" role="tab" id="rt_${k}" data-rtab="${k}" aria-selected="${k === resTab}" aria-controls="rpanel">${esc(t)}</button>`).join("")}</div><div id="rpanel" role="tabpanel">${resPanel(resTab)}</div>`;
  m.innerHTML = h;
}

function resPanel(k) {
  const r = result;
  if (k === "charts") {
    const c = r.curves, X = c.x_ft;
    let h = `<div class="charts">`;
    h += chart("Moment (kip-ft)", X, [{n: "Mu (max of strength combinations)", d: c.Mu, col: "var(--c2)"}, {n: "φMn", d: c.phiMn, col: "var(--c1)"}].concat(c.phiMn_neg.some((v) => v != null) ? [{n: "Mu min", d: c.Mu_min, col: "var(--c2)", dash: true}, {n: "φMn (hogging)", d: c.phiMn_neg.map((v) => v == null ? null : -v), col: "var(--c1)", dash: true}] : []));
    h += chart("Shear (kip)", X, [{n: "|Vu|", d: c.Vu, col: "var(--c2)"}, {n: "φVn", d: c.phiVn, col: "var(--c1)"}]);
    if (c.Av_req.some((v) => v > 1e-9) || c.Av_prov.some((v) => v > 1e-9)) h += chart("Stirrups Av/s (in²/ft)", X, [{n: "required (or minimum)", d: c.Av_req, col: "var(--c2)"}, {n: "provided", d: c.Av_prov, col: "var(--c3)"}]);
    if (c.Tu.some((v) => v > 1e-6)) h += chart("Torsion Tu (kip-ft)", X, [{n: "|Tu|", d: c.Tu, col: "var(--c4)"}]);
    const lim = r.service_limits;
    h += chart("In-place service stresses (psi, tension +)", X, [{n: "max bottom", d: c.f_bot, col: "var(--c2)"}, {n: "min top", d: c.f_top, col: "var(--c1)"}],
      [{v: lim.class_u, n: "Class U", col: "var(--c4)"}, {v: lim.class_t, n: "Class T", col: "var(--c2)"}, {v: lim.comp, n: "compression limit", col: "var(--c1)"}]);
    h += chart("Effective prestress force (kip)", X, [{n: "P (final)", d: c.P, col: "var(--c3)"}]);
    return h + `</div>`;
  }
  if (k === "stages") {
    const X = r.curves.x_ft;
    let h = `<table class="checks"><thead><tr><th>Stage</th><th>Tension / limit (psi)</th><th>Utilization</th><th>Compression / limit (psi)</th><th>Utilization</th></tr></thead><tbody>`;
    for (const [n, st] of Object.entries(r.stages)) {
      const s = st.summary;
      h += `<tr><td>${esc(n)}</td><td>${fmt(s.max_tension_psi, 0)} / ${fmt(s.tension_limit_psi, 0)}${s.As_req_max ? `<div class="muted">bonded steel ${fmt(s.As_req_at_short, 2)} in² req., ${fmt(s.As_prov_at_req, 2)} provided</div>` : ""}</td><td class="u">${ubar(s.max_tension_psi / s.tension_limit_psi)}</td>
        <td>${fmt(s.max_compression_psi, 0)} / ${fmt(s.compression_limit_psi, 0)}</td><td class="u">${ubar(s.max_compression_psi / s.compression_limit_psi)}</td></tr>`;
    }
    h += `</tbody></table><div class="charts" style="margin-top:12px">`;
    for (const [n, st] of Object.entries(r.stages))
      h += chart(`${n[0].toUpperCase() + n.slice(1)} stresses (psi, tension +)`, X, [{n: "bottom", d: st.f_bot, col: "var(--c2)"}, {n: "top", d: st.f_top, col: "var(--c1)"}, {n: "tension limit", d: st.t_lim, col: "var(--c4)", dash: true}, {n: "compression limit", d: st.c_lim, col: "var(--c3)", dash: true}]);
    return h + `</div>`;
  }
  if (k.startsWith("x-")) {
    const name = k.slice(2);
    const rows = r.checks.filter((c) => c.group === name);
    let h = rows.length ? `<table class="checks"><thead><tr><th>Result</th><th>Check</th><th>Utilization</th><th>Value</th></tr></thead><tbody>${rows.map((c) => `<tr><td class="st ${c.status}">${c.ok ? "✓ ok" : "✗ FAIL"}</td><td>${esc(c.name)}</td><td class="u">${ubar(c.util)}</td><td>${esc(c.detail)}</td></tr>`).join("")}</tbody></table>` : "";
    return h + `<h2 class="subhead">Details</h2>` + valueHTML(r.extras[name]);
  }
  if (k === "report") return `<div class="row" style="display:flex;gap:8px;margin-bottom:8px"><button class="btn" type="button" data-act2="dlreport">Download report (.txt)</button><button class="btn" type="button" data-act2="copyreport">Copy</button></div><pre class="report" tabindex="0">${esc(r.report)}</pre>`;
  if (k === "loadtable") return loadTableHTML();
  if (k === "messages") return r.messages.length ? `<ul class="msgs">${r.messages.map((m) => `<li>${esc(m)}</li>`).join("")}</ul>` : `<p class="muted">No messages.</p>`;
  return "";
}

const pretty = (k) => String(k).replace(/_/g, " ").replace(/\bpsi\b|\bin2\b|\bkip\b|\bin\b|\bft\b|\blb\b/g, (u) => `(${u})`);
function valueHTML(v, depth = 0) {
  if (v == null) return "—";
  if (typeof v === "number") return Math.abs(v) >= 1000 || Number.isInteger(v) ? v.toLocaleString(undefined, {maximumFractionDigits: 1}) : (+v.toPrecision(4)).toString();
  if (typeof v === "boolean") return v ? "yes" : "no";
  if (typeof v !== "object") return esc(v);
  if (Array.isArray(v)) {
    if (!v.length) return "none";
    if (v.every((x) => x && typeof x === "object" && !Array.isArray(x))) {
      const cols = [...new Set(v.flatMap((x) => Object.keys(x)))];
      return `<div class="tblwrap" style="max-height:420px"><table class="tbl"><thead><tr>${cols.map((c) => `<th>${esc(pretty(c))}</th>`).join("")}</tr></thead><tbody>${v.map((x) => `<tr>${cols.map((c) => `<td style="padding:4px 8px">${valueHTML(x[c], depth + 1)}</td>`).join("")}</tr>`).join("")}</tbody></table></div>`;
    }
    return v.map((x) => valueHTML(x, depth + 1)).join(", ");
  }
  return `<table class="kv">${Object.entries(v).map(([k, x]) => `<tr><th scope="row">${esc(pretty(k))}</th><td>${valueHTML(x, depth + 1)}</td></tr>`).join("")}</table>`;
}

document.addEventListener("click", async (e) => {
  const t = e.target.closest("button");
  if (!t) return;
  if (t.dataset.rtab) { resTab = t.dataset.rtab; document.querySelectorAll("[data-rtab]").forEach((b) => b.setAttribute("aria-selected", b === t)); $("rpanel").innerHTML = resPanel(resTab); }
  if (t.dataset.act2 === "dlreport") download((model.name || "design") + " report.txt", result.report, "text/plain");
  if (t.dataset.act2 === "copyreport") { try { await navigator.clipboard.writeText(result.report); status("Report copied"); } catch (x) { status("Copy failed", true); } }
  if (t.dataset.act2 === "loadtable") runLoadTable();
});

function loadTableHTML() {
  return `<h2 class="subhead">Load table</h2><p class="help">Allowable uniform live load for a range of spans, holding this section and strand pattern.</p>
    <div class="field"><label for="ltSpans">Spans</label><p class="help">start:stop:step, or a comma list.</p><div class="inp"><input id="ltSpans" type="text" value="${esc(store.get("precast.lt.spans", "30:60:5"))}"><span class="unit">ft</span></div></div>
    <div class="field"><label for="ltSdl">Superimposed dead load</label><p class="help">Blank = the design's.</p><div class="inp"><input id="ltSdl" type="text" inputmode="decimal"><span class="unit">plf</span></div></div>
    <div class="field"><label class="chk"><input type="checkbox" id="ltU"> Require Class U (uncracked)</label></div>
    <button class="btn primary" type="button" data-act2="loadtable">Run load table</button><div id="ltOut" style="margin-top:12px"></div>`;
}
async function runLoadTable() {
  const txt = $("ltSpans").value.trim(); store.set("precast.lt.spans", txt);
  let spans = [];
  if (txt.includes(":")) { const [a, b, c] = txt.split(":").map(Number); for (let s = a; s <= b + 1e-9 && spans.length < 200; s += c) spans.push(+s.toFixed(3)); }
  else spans = listN(txt);
  $("ltOut").innerHTML = `<p class="muted">Running ${spans.length} spans…</p>`;
  try {
    const sdl = $("ltSdl").value.trim() === "" ? null : parseFloat($("ltSdl").value);
    const rows = await api("/api/loadtable", {model: clone(model), spans, sdl_plf: sdl, class_u: $("ltU").checked});
    $("ltOut").innerHTML = `<table class="checks"><thead><tr><th>Span (ft)</th><th>Live (plf)</th><th>Live (psf)</th><th>Release camber (in)</th><th>Erection (in)</th><th>Long-term (in)</th><th>Controls</th></tr></thead><tbody>` +
      rows.map((r) => `<tr><td>${r.span_ft}</td><td>${fmt(r.live_plf, 0)}</td><td>${fmt(r.live_psf, 1)}</td><td>${fmt(r.camber_release_in, 2)}</td><td>${fmt(r.camber_erection_in, 2)}</td><td>${fmt(r.camber_longterm_in, 2)}</td><td>${esc(r.controls)}</td></tr>`).join("") + `</tbody></table>`;
  } catch (e) { $("ltOut").innerHTML = `<div class="err">${esc(e.message)}</div>`; }
}

function chart(title, X, series, hlines = []) {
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
  for (const h of hlines) g += `<line x1="${l}" x2="${W - rp}" y1="${py(h.v)}" y2="${py(h.v)}" stroke="${h.col}" stroke-dasharray="5 4"/>`;
  for (const s of series) {
    let d = "", pen = false;
    s.d.forEach((v, i) => { if (v == null || !isFinite(v)) { pen = false; return; } d += (pen ? "L" : "M") + px(X[i]).toFixed(1) + "," + py(v).toFixed(1); pen = true; });
    g += `<path d="${d}" fill="none" stroke="${s.col}" stroke-width="1.8" ${s.dash ? 'stroke-dasharray="5 4"' : ""}/>`;
  }
  const leg = series.map((s) => `<span><i style="background:${s.col}"></i>${esc(s.n)}</span>`).concat(hlines.map((h) => `<span><i style="background:${h.col}"></i>${esc(h.n)}</span>`)).join("");
  return `<figure class="chart" style="margin:0"><figcaption class="t">${esc(title)}</figcaption><svg viewBox="0 0 ${W} ${H}" role="img" aria-label="${esc(title)} along the member">${g}</svg><div class="legend">${leg}<span style="margin-left:auto">x (ft)</span></div></figure>`;
}
function niceStep(raw) { const p = Math.pow(10, Math.floor(Math.log10(raw || 1))); const m = raw / p; return (m < 1.5 ? 1 : m < 3 ? 2 : m < 7 ? 5 : 10) * p; }

// ---------------------------------------------------------------- views, files
function applyView() {
  $("layout").classList.toggle("results-mode", view === "results");
  $("viewInputs").setAttribute("aria-selected", view === "inputs");
  $("viewResults").setAttribute("aria-selected", view === "results");
}
function setView(v) {
  view = v; applyView();
  if (v === "results") renderResults(); else renderSection();
  renderNav(); window.scrollTo(0, 0);
  const h = $("secHead"); if (h) h.focus({preventScroll: true});
}

function save() {
  if (!model) return;
  download((model.name || "design") + ".json", JSON.stringify(model, null, 1), "application/json");
  addRecent(KEY, model, result && !stale ? result.pass : null);
  status("Saved " + (model.name || "design") + ".json");
}

function normalizeModel(m) {
  m.loads = m.loads || {}; for (const k of ["lines", "points", "moments"]) m.loads[k] = m.loads[k] || [];
  m.mild = m.mild || {}; m.mild.bars = m.mild.bars || []; m.mild.wires = m.mild.wires || [];
  m.stirrups = m.stirrups || {}; m.stirrups.zones = m.stirrups.zones || [];
  m.strands = m.strands || {}; m.strands.list = m.strands.list || [];
  m.criteria = m.criteria || {}; m.topping = m.topping || {thickness_in: 0};
  m.bearing = m.bearing || {};
  for (const k of ["stripping", "transportation", "erection"]) m[k] = m[k] || {};
  return m;
}

function loadModel(m, how) {
  model = normalizeModel(m);
  result = null; stale = false; rawInvalid = {}; serverIssues = [];
  $("designName").value = model.name || "";
  $("staleText").hidden = true;
  cIssues = clientIssues();
  updateStatusBar();
  view = "inputs"; applyView();
  renderSection(); renderNav();
  refresh();
  dirty = true;
  if (how) status(how);
}

async function openInApp(file) {
  try {
    status("Opening " + file.name + "…");
    const r = await openFile(file);
    addRecent(r.product, r.model, null);
    if (r.product !== KEY) { handOff(r.product, r.model); return; }
    loadModel(r.model, "Opened " + file.name);
  } catch (e) { status("Could not open " + file.name + ": " + e.message, true); }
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
  if (!m && !q.get("new")) { m = store.get("precast.autosave." + KEY); if (m) how = "Restored your last session (autosaved)"; }
  if (!m) { m = await api(`/api/product/${encodeURIComponent(KEY)}/template`); how = `New ${P.title} from the template`; if (q.get("new")) cur = P.form[0].id; }
  history.replaceState(null, "", "/app/" + KEY);
  loadModel(m, how);
  $("viewInputs").onclick = () => setView("inputs");
  $("viewResults").onclick = () => setView("results");
  $("runBtn").onclick = analyze;
  $("saveBtn").onclick = save;
  $("reportBtn").onclick = async () => {
    if (!result || stale) await analyze();
    if (result) download((model.name || "design") + " report.txt", result.report, "text/plain");
  };
  $("openBtn").onclick = () => $("fileIn").click();
  $("fileIn").onchange = (e) => { const f = e.target.files[0]; if (f) openInApp(f); e.target.value = ""; };
  setInterval(() => { if (dirty && model) { store.set("precast.autosave." + KEY, model); dirty = false; } }, 2000);
})();
