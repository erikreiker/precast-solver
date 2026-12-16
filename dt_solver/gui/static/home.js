// Launcher: product cards, open .ebf / .json, recent designs.
"use strict";
let PRODUCTS = [];

function card(p) {
  return `<a class="pcard ${p.primary ? "" : "minor"}" href="/app/${p.key}?new=1" aria-label="New ${esc(p.title)}">
    <svg viewBox="0 0 120 60" aria-hidden="true">${p.icon}</svg>
    <span class="t">${esc(p.title)}</span><span class="d">${esc(p.short)}</span></a>`;
}

function renderRecent() {
  const list = recentList();
  const byKey = Object.fromEntries(PRODUCTS.map((p) => [p.key, p]));
  if (!list.length) { $("recent").innerHTML = `<p class="note">Designs you open, analyze or save appear here.</p>`; return; }
  $("recent").innerHTML = `<ul class="recent">${list.map((r) => {
    const p = byKey[r.product] || {title: r.product, icon: ""};
    const v = r.verdict == null ? "" : `<span class="vchip ${r.verdict ? "pass" : "fail"}">${r.verdict ? "PASS" : "FAIL"}</span>`;
    return `<li><svg viewBox="0 0 120 60" aria-hidden="true">${p.icon}</svg>
      <div style="flex:1;min-width:0"><div class="nm">${esc(r.name)} ${v}</div><div class="meta">${esc(p.title)} · ${ago(r.time)}</div></div>
      <a class="btn" href="/app/${r.product}?recent=${r.id}">Open</a>
      <button class="btn ghost small" data-rm="${r.id}" aria-label="Remove ${esc(r.name)} from recent">Remove</button></li>`;
  }).join("")}</ul>`;
}

async function open(file) {
  $("openMsg").textContent = "";
  try {
    $("openMsg").textContent = "";
    $("openBtn").disabled = true; $("openBtn").textContent = "Opening…";
    const r = await openFile(file);
    addRecent(r.product, r.model, null);
    handOff(r.product, r.model);
  } catch (e) {
    $("openMsg").textContent = "Could not open " + file.name + ": " + e.message;
  } finally { $("openBtn").disabled = false; $("openBtn").textContent = "Choose a file…"; }
}

(async function init() {
  $("brand").insertAdjacentHTML("afterbegin", BRAND_SVG);
  try {
    PRODUCTS = await api("/api/products");
  } catch (e) { $("mainCards").innerHTML = `<p class="err">Server not reachable: ${esc(e.message)}</p>`; return; }
  $("mainCards").innerHTML = PRODUCTS.filter((p) => p.primary).map(card).join("");
  $("otherCards").innerHTML = PRODUCTS.filter((p) => !p.primary).map(card).join("");
  renderRecent();
  $("openBtn").onclick = () => $("fileIn").click();
  $("fileIn").onchange = (e) => { const f = e.target.files[0]; if (f) open(f); e.target.value = ""; };
  const d = $("drop");
  d.addEventListener("dragover", (e) => { e.preventDefault(); d.classList.add("over"); });
  d.addEventListener("dragleave", () => d.classList.remove("over"));
  d.addEventListener("drop", (e) => { e.preventDefault(); d.classList.remove("over"); const f = e.dataTransfer.files[0]; if (f) open(f); });
  document.addEventListener("click", (e) => {
    const id = e.target.dataset && e.target.dataset.rm;
    if (id) { removeRecent(id); renderRecent(); }
  });
})();
