const BOT_UA_RE = /bot|crawl|spider|slurp|curl|wget|headless|ahrefs|semrush|bingpreview/i;

async function sha256Hex16(input) {
  const data = new TextEncoder().encode(input);
  const buf = await crypto.subtle.digest("SHA-256", data);
  return Array.from(new Uint8Array(buf))
    .slice(0, 8)
    .map((b) => b.toString(16).padStart(2, "0"))
    .join("");
}

export async function onRequest(context) {
  const url = new URL(context.request.url);
  const res = await context.env.ASSETS.fetch(context.request);

  if (
    context.request.method === "GET" &&
    (url.pathname === "/updates/version.json" || url.pathname === "/updates/scenes/manifest.json")
  ) {
    const ua = context.request.headers.get("user-agent") || "";
    if (!BOT_UA_RE.test(ua)) {
      const ip = context.request.headers.get("cf-connecting-ip") || "";
      const cc = context.request.cf?.country ? String(context.request.cf.country) : "";
      const lang = (context.request.headers.get("accept-language") || "").split(",")[0].split(";")[0].trim();
      const isScene = url.pathname === "/updates/scenes/manifest.json";
      const ver = isScene ? "v2.0.8+ (sync)" : "v2.0.4+ (check)";
      const ch = isScene ? "all" : "direct";

      context.waitUntil(
        (async () => {
          try {
            const cid = ip ? `pf_${await sha256Hex16(ip)}` : "pf_anon";
            const pingUrl =
              `https://dl.motiwalls.com/_ping?v=${encodeURIComponent(ver)}` +
              `&ch=${encodeURIComponent(ch)}&lang=${encodeURIComponent(lang)}` +
              `&cc=${encodeURIComponent(cc)}&cid=${encodeURIComponent(cid)}`;
            await fetch(pingUrl);
          } catch {}
        })()
      );
    }
  }

  return res;
}
