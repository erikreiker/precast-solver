// Shared helpers for the launcher and the product apps (no external libraries).
"use strict";
const $ = (id) => document.getElementById(id);
const esc = (s) => String(s ?? "").replace(/[&<>"']/g, (c) => ({"&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"}[c]));

async function api(path, body, raw) {
  const opts = {method: body === undefined ? "GET" : "POST"};
  if (body !== undefined) {
    opts.body = raw ? body : JSON.stringify(body);
    opts.headers = {"Content-Type": raw ? "application/octet-stream" : "application/json"};
  }
  const r = await fetch(path, opts);
  let j;
  try { j = await r.json(); } catch (e) { throw new Error(`${r.status} ${r.statusText}`); }
  if (!r.ok) throw new Error(j.error || r.statusText);
  return j;
}

function download(name, text, type) {
  const a = document.createElement("a");
  a.href = URL.createObjectURL(new Blob([text], {type}));
  a.download = name.replace(/[\\/:*?"<>|]+/g, "_");
  document.body.appendChild(a); a.click(); a.remove();
  setTimeout(() => URL.revokeObjectURL(a.href), 1500);
}

// ---- local storage: recent designs, autosave, files handed from the launcher to an app
const store = {
  get(k, d = null) { try { const v = localStorage.getItem(k); return v == null ? d : JSON.parse(v); } catch (e) { return d; } },
  set(k, v) { try { localStorage.setItem(k, JSON.stringify(v)); return true; } catch (e) { return false; } },
  del(k) { try { localStorage.removeItem(k); } catch (e) {} },
};
const RECENT_KEY = "precast.recent";
function recentList() { return store.get(RECENT_KEY, []) || []; }
function addRecent(product, model, verdict) {
  if (!model) return;
  const name = model.name || "Untitled";
  let list = recentList().filter((r) => !(r.product === product && r.name === name));
  list.unshift({id: Date.now().toString(36) + Math.random().toString(36).slice(2, 6), name, product, time: Date.now(), verdict: verdict ?? null, model});
  list = list.slice(0, 12);
  while (list.length && !store.set(RECENT_KEY, list)) list.pop();   // quota: drop the oldest
}
function removeRecent(id) { store.set(RECENT_KEY, recentList().filter((r) => r.id !== id)); }
function handOff(product, model) {   // open `model` in the product app
  try { sessionStorage.setItem("precast.open", JSON.stringify({product, model})); } catch (e) {}
  location.href = "/app/" + product;
}

async function openFile(file) {
  const buf = await file.arrayBuffer();
  return api("/api/open?name=" + encodeURIComponent(file.name), buf, true);   // {product, model}
}

function ago(t) {
  const s = (Date.now() - t) / 1000;
  if (s < 60) return "just now";
  if (s < 3600) return Math.round(s / 60) + " min ago";
  if (s < 86400) return Math.round(s / 3600) + " h ago";
  return new Date(t).toLocaleDateString();
}

const BRAND_SVG = `<svg viewBox="0 0 32 32" aria-hidden="true"><path d="M2 9h28v4h-6l-2 15h-4l-2-15h-4l-2 15H6L4 13H2z" fill="currentColor"/></svg>`;
