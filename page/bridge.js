// Asking aLogs from this page (postMessage bridge, see aLogs docs/plugin-makers.md).
"use strict";
const alogs = (() => {
  let next = 0;
  const waiting = new Map();
  addEventListener("message", (e) => {
    const d = e.data;
    if (!d || d.alogs !== 1 || !waiting.has(d.request)) return;
    const w = waiting.get(d.request);
    waiting.delete(d.request);
    d.ok ? w.resolve(d) : w.reject(new Error(d.error || "aLogs said no"));
  });
  function ask(msg) {
    const request = ++next;
    return new Promise((resolve, reject) => {
      waiting.set(request, { resolve, reject });
      parent.postMessage({ ...msg, request }, "*");
      setTimeout(() => waiting.delete(request) && reject(new Error("no answer from aLogs")), 5000);
    });
  }
  return {
    state: () => ask({ type: "state" }).then((a) => a.state),
    command: (command, more = {}) => ask({ type: "command", body: { command, ...more } }),
    save: (changes) => ask({ type: "save", changes }).then((a) => a.settings),
  };
})();
