import { chromium } from "playwright";
export { chromium };
export const MAIL = "http://127.0.0.1:55324";
// The sign-in link of the latest mail to email (after since), on the website at origin: Supabase may mail its own default
// address, so the link is rebuilt on the website the walk drives, from the query string that holds the token_hash.
export async function latestLink(email, since, origin) {
  for (let i = 0; i < 40; i++) {
    const r = await (await fetch(MAIL + "/api/v1/search?query=" + encodeURIComponent("to:" + email))).json();
    const m = (r.messages || []).filter((x) => !since || new Date(x.Created) > since)[0];
    if (m) {
      const full = await (await fetch(MAIL + "/api/v1/message/" + m.ID)).json();
      const html = full.HTML || full.Text;
      // the link's query is token_hash=...&type=email: it signs in whichever browser opens it
      const mm = html.match(/href="([^"]*token_hash=[^"]*)"/);
      if (!mm) throw new Error("the mail to " + email + " has no link with a token_hash");
      return origin + "/auth/confirm?" + new URL(mm[1].replace(/&amp;/g, "&")).search.slice(1);
    }
    await new Promise((r) => setTimeout(r, 500));
  }
  throw new Error("no mail for " + email);
}
