import "server-only";

export const serverConfig = {
  rootDomain: process.env.ROOT_DOMAIN ?? "qubell.store",
  singleHost: process.env.SINGLE_HOST === "true",
  apiUrl: process.env.API_INTERNAL_URL ?? "http://api:8080",
  vapidPublicKey: process.env.WebPush__PublicKey ?? "",
};
