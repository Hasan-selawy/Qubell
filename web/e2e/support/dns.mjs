// Windows (and some CI images) do not resolve `*.localhost` in Node the way Chromium does.
// Playwright's APIRequestContext uses Node DNS, so map our test hosts to loopback here.
import dns from "node:dns";

const ROOT = process.env.ROOT_DOMAIN ?? "qubell.localhost";
const original = dns.lookup.bind(dns);

function isTestHost(hostname) {
  const name = hostname.toLowerCase();
  return name === ROOT || name.endsWith(`.${ROOT}`);
}

dns.lookup = (hostname, options, callback) => {
  if (typeof options === "function") {
    callback = options;
    options = undefined;
  }
  if (isTestHost(String(hostname))) {
    if (typeof options === "object" && options?.all) {
      callback(null, [{ address: "127.0.0.1", family: 4 }]);
      return;
    }
    callback(null, "127.0.0.1", 4);
    return;
  }
  return original(hostname, options, callback);
};
