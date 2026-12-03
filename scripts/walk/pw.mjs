import { chromium } from "playwright";
export { chromium };
export const MAIL = "http://127.0.0.1:55324";
export async function latestLink(email, since) {
  for (let i = 0; i < 40; i++) {
    const r = await (await fetch(MAIL + "/api/v1/search?query=" + encodeURIComponent("to:" + email))).json();
    const m = (r.messages || []).filter((x) => !since || new Date(x.Created) > since)[0];
    if (m) {
      const full = await (await fetch(MAIL + "/api/v1/message/" + m.ID)).json();
      const html = full.HTML || full.Text;
      // the website's link: <origin>/auth/confirm?token_hash=...&type=email (it signs in whichever browser opens it)
      const mm = html.match(/href="([^"]*\/auth\/confirm[^"]*)"/);
      if (!mm) throw new Error("the mail to " + email + " has no /auth/confirm link");
      return mm[1].replace(/&amp;/g, "&");
    }
    await new Promise((r) => setTimeout(r, 500));
  }
  throw new Error("no mail for " + email);
}
