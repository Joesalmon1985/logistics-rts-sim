// Checks a replay trace written by `god-train trace`: node check-trace.js <file.json>. Exits 1 on any failure.
var fs = require("fs");
var file = process.argv[2];
if (!file) { console.error("usage: node check-trace.js <file.json>"); process.exit(2); }
var T = JSON.parse(fs.readFileSync(file, "utf8"));
var st = T.static || {}, meta = T.meta || {}, fails = [];
function check(ok, msg) { console.log((ok ? "ok   " : "FAIL ") + msg); if (!ok) fails.push(msg); }

// every building id in the frames has a static row
var rows = {}; (st.buildings || []).forEach(function (r) { rows[r[0]] = r; });
var seenB = {}; (T.frames || []).forEach(function (f) { (f.b || []).forEach(function (r) { seenB[r[0]] = 1; }); });
var missing = Object.keys(seenB).filter(function (id) { return !rows[id]; });
check(missing.length === 0, Object.keys(seenB).length + " building ids in frames, " + missing.length + " without a static row" + (missing.length ? " (" + missing.slice(0, 10).join(",") + ")" : ""));

// every design id has a name (static.designNames)
var dn = st.designNames || {}, designs = {};
(st.buildings || []).forEach(function (r) { designs[r[1]] = 1; }); (st.sites || []).forEach(function (r) { designs[r[1]] = 1; });
var noName = Object.keys(designs).filter(function (d) { return !dn[d]; });
check(noName.length === 0, Object.keys(designs).length + " design ids used, " + noName.length + " without a name" + (noName.length ? " (" + noName.join(",") + ")" : ""));

// every ware id seen has a name
var wn = st.wareNames || {}, wares = {};
function w(id) { if (id) wares[id] = 1; }
(T.frames || []).forEach(function (f) { f.p.forEach(function (p) { w(p[6]); var c = p[17] || []; for (var i = 0; i < c.length; i += 2) w(c[i]); }); });
(T.events || []).forEach(function (e) { var k = e[1]; if (k === "collect" || k === "eat" || k === "forage" || k === "made" || k === "used") w(e[3]); else if (k === "deposit") w(e[4]); else if (k === "take") w(e[5]); });
(st.forage || []).forEach(function (r) { w(r[3]); }); (st.raw || []).forEach(function (r) { w(r[3]); });
var noW = Object.keys(wares).filter(function (id) { return !wn[id]; });
check(noW.length === 0, Object.keys(wares).length + " ware ids seen, " + noW.length + " without a name" + (noW.length ? " (" + noW.join(",") + ")" : ""));
var big = Object.keys(wares).filter(function (id) { return +id >= 256; }).length, bigAll = Object.keys(wn).filter(function (id) { return +id >= 256; }).length;
console.log("info ware ids >= 256: " + big + " seen, " + bigAll + " named in total");

// HQ and road counts are present
check(Array.isArray(st.hqs) && Array.isArray(st.roads), "static.hqs (" + (st.hqs || []).length + ") and static.roads (" + (st.roads || []).length + ") present");
check(Array.isArray(meta.tribe_territory) && meta.tribe_territory.length > 0, "meta.tribe_territory present (" + (meta.tribe_territory || []).length + " days)");

// personality when archetypes are on
var pc = Object.keys(meta.personality || {}).length;
if (meta.archetypes === 1) check(pc > 0, "archetypes on: personality present for " + pc + " persons");
else console.log("info archetypes off; personality for " + pc + " persons");

console.log(fails.length ? fails.length + " check(s) failed" : "all checks passed");
process.exit(fails.length ? 1 : 0);
