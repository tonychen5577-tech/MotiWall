(function () {
  try {
    if (document.prerendering || document.visibilityState === "prerender") return;
    if (/bot|crawl|spider|slurp|headless/i.test(navigator.userAgent)) return;
    var sp = new URLSearchParams(location.search || "");
    var utm = sp.get("utm_source") || "";

    function sendEvent(path, ref) {
      var payload = JSON.stringify({
        path: path,
        ref: ref,
        utm: utm,
        lang: navigator.language || ""
      });
      if (navigator.sendBeacon) {
        navigator.sendBeacon(
          "https://dl.motiwalls.com/_pv",
          new Blob([payload], { type: "text/plain" })
        );
      } else {
        fetch("https://dl.motiwalls.com/_pv", {
          method: "POST",
          body: payload,
          keepalive: true,
          mode: "cors"
        });
      }
    }

    sendEvent(location.pathname || "/", document.referrer || "");

    document.addEventListener("click", function (e) {
      var a = e.target && e.target.closest ? e.target.closest("a[href]") : null;
      if (!a) return;
      var href = a.getAttribute("href") || "";
      var channel = "";
      var target = "";
      if (/^https:\/\/dl\.motiwalls\.com\//i.test(href)) {
        channel = "r2";
        target = href.split("/").pop().split("?")[0] || "r2";
      } else if (/^https:\/\/github\.com\/.*\/releases\//i.test(href)) {
        channel = "github";
        target = href.split("/").pop().split("?")[0] || "releases";
      } else if (/^https:\/\/pan\.baidu\.com\//i.test(href)) {
        channel = "baidu";
        target = "pan-baidu";
      }
      if (channel) {
        sendEvent("/_dl_click/" + channel + "/" + target, location.pathname || "/");
      }
    }, true);
  } catch (_) {}
})();
