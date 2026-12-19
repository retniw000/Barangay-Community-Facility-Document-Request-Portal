// Live table updates: on pages marked data-live="true", ask the server every 4 seconds whether
// any table changed (/Home/Stamp). If it did, reload the page (keeping the scroll position)
// and highlight the rows that are new. Pages with forms aren't live, so typing is never lost.
(function () {
  const live = document.getElementById("live");
  const isLive = document.body.dataset.live === "true";

  // After a live reload: restore the scroll position and highlight rows that weren't there before
  const seenKey = "rows:" + location.pathname;
  const rows = [...document.querySelectorAll("tr[data-row]")].map(r => r.dataset.row);
  const seen = JSON.parse(sessionStorage.getItem(seenKey) || "null");
  if (seen && sessionStorage.getItem("liveReload") === "1") {
    document.querySelectorAll("tr[data-row]").forEach(r => { if (!seen.includes(r.dataset.row)) r.classList.add("fresh"); });
    window.scrollTo(0, Number(sessionStorage.getItem("scrollY") || 0));
  }
  sessionStorage.setItem(seenKey, JSON.stringify(rows));
  sessionStorage.removeItem("liveReload");

  let stamp = null;
  async function check() {
    try {
      const res = await fetch("/Home/Stamp", { cache: "no-store" });
      if (!res.ok) throw new Error();
      const data = await res.json();
      live.classList.remove("off");
      live.lastChild.textContent = " Live";
      if (stamp && data.stamp !== stamp && isLive && !document.querySelector(".modal.show")
          && !document.activeElement?.matches("input, textarea, select")) {
        sessionStorage.setItem("liveReload", "1");
        sessionStorage.setItem("scrollY", String(window.scrollY));
        location.reload();
        return;
      }
      stamp = data.stamp;
    } catch {
      live.classList.add("off");
      live.lastChild.textContent = " Offline";
    }
  }
  check();
  setInterval(check, 4000);
})();
