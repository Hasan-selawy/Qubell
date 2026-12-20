import type { Page } from "@playwright/test";
import { adminUrl, expect, expectAccessible, expectDocument, PASSWORDS, test } from "./support/fixtures";
import { copy } from "./support/text";

test("provisions owners, restaurants and branches", async ({ page, appLocale }) => {
  const t = copy(appLocale);
  await page.goto(adminUrl("/"));
  await page.waitForURL("**/login");
  await expect(page.getByRole("heading", { name: t.auth.adminTitle })).toBeVisible();
  await expectDocument(page, appLocale);
  await expectAccessible(page);

  await page.getByLabel(t.auth.adminLogin).fill("admin@qubell.store");
  await page.getByLabel(t.auth.password).fill("Wrong-password-123!");
  await page.getByRole("button", { name: t.auth.signIn }).click();
  await expect(page.getByTestId("notice")).toHaveText(t.errors.auth.invalid_login);
  await page.getByLabel(t.auth.password).fill(PASSWORDS.admin);
  await page.getByRole("button", { name: t.auth.signIn }).click();

  await expect(page.getByRole("heading", { level: 1, name: t.admin.tabs.restaurants })).toBeVisible();
  await expectDocument(page, appLocale);

  await expect(page.getByLabel(t.auth.code)).toHaveCount(0);
  const nav = page.getByRole("navigation", { name: t.admin.navigation });

  // Owners.
  await nav.getByRole("link", { name: t.admin.tabs.owners }).click();
  await expect(page.getByTestId("admin-owner")).toHaveCount(1);
  await expect(page.getByLabel(t.admin.name, { exact: true })).toHaveCount(1);
  await expectAccessible(page);
  await page.getByLabel(t.admin.name, { exact: true }).fill("Salem");
  await page.getByLabel(t.admin.login, { exact: true }).fill("salem");
  await page.getByLabel(t.common.newPassword).fill("short");
  await page.getByRole("button", { name: t.admin.createOwner, exact: true }).click();
  await expect(page.getByText(t.validation.password)).toBeVisible();
  await page.getByRole("button", { name: t.common.generate, exact: true }).click();
  await page.getByRole("button", { name: t.admin.createOwner, exact: true }).click();
  await expect(page.getByTestId("admin-owner")).toHaveCount(2);
  await expect(page.getByTestId("notice")).toContainText("salem");
  await expectAccessible(page);

  const search = page.getByRole("searchbox", { name: t.admin.searchOwners });
  await search.fill("salem");
  await expect(page.getByTestId("admin-owner")).toHaveCount(1);
  await search.clear();
  const owner = page.getByTestId("admin-owner").nth(1);
  await owner.getByRole("button", { name: t.common.resetPassword }).click();
  let dialog = page.getByRole("dialog");
  await dialog.getByRole("button", { name: t.common.generate, exact: true }).click();
  await dialog.getByRole("button", { name: t.common.save }).click();
  await expect(dialog.getByText(t.common.passwordSaved)).toBeVisible();
  await dialog.getByRole("button", { name: t.common.close }).first().click();

  await owner.getByRole("button", { name: t.admin.disable }).click();
  await page.getByRole("dialog").getByRole("button", { name: t.admin.disable }).click();
  await expect(owner.getByText(t.admin.disabled)).toBeVisible();

  // Restaurants, with one-click numbering.
  await nav.getByRole("link", { name: t.admin.tabs.restaurants }).click();
  // The owners form also has a Name field; wait until only the restaurant form remains before typing.
  await expect(page.getByRole("heading", { level: 2, name: t.admin.newRestaurant })).toBeVisible();
  await expect(page.getByLabel(t.admin.name, { exact: true })).toHaveCount(1);
  await page.getByLabel(t.admin.name, { exact: true }).fill("Layali Cafe");
  await page.getByLabel(t.admin.slug).fill("NOT valid");
  await page.getByLabel(t.admin.owner).selectOption({ label: "Rana" });
  await page.getByRole("button", { name: t.admin.createRestaurant }).click();
  await expect(page.getByText(t.validation.slug)).toBeVisible();
  await page.getByLabel(t.admin.slug).fill("layali");
  // Owner must stay selected after the failed submit; re-assert before creating.
  await expect(page.getByLabel(t.admin.owner)).toHaveValue(/.+/);
  await page.getByRole("button", { name: t.admin.createRestaurant }).click();
  const restaurant = page.getByTestId("restaurant-layali");
  await expect(restaurant).toBeVisible();
  await expectAccessible(page);

  const numbering = restaurant.getByTestId("numbering-toggle");
  await expect(numbering).toHaveAttribute("data-mode", "MANUAL");
  await numbering.click();
  await expect(numbering).toHaveAttribute("data-mode", "AUTO");
  await numbering.click();
  await expect(numbering).toHaveAttribute("data-mode", "MANUAL");

  await restaurant.getByRole("button", { name: t.admin.edit }).click();
  await restaurant.getByLabel(t.admin.name).fill("Layali Roastery");
  await restaurant.getByRole("button", { name: t.common.save }).click();
  await expect(restaurant.getByRole("heading", { name: "Layali Roastery" })).toBeVisible();

  await restaurant.getByRole("button", { name: t.admin.archive }).click();
  await expect(restaurant.getByText(t.admin.archived)).toBeVisible();
  await expectAccessible(page);
  await restaurant.getByRole("button", { name: t.admin.restore }).click();
  await expect(restaurant.getByText(t.admin.archived)).toHaveCount(0);

  // Branches.
  await nav.getByRole("link", { name: t.admin.tabs.branches }).click();
  await page
    .getByRole("combobox", { name: t.admin.restaurant, exact: true })
    .selectOption({ label: "Layali Roastery" });
  // The branch form appears once a restaurant is chosen; the restaurant form's Name field must be gone first.
  await expect(page.getByRole("heading", { level: 2, name: t.admin.newBranch })).toBeVisible();
  await expect(page.getByLabel(t.admin.name, { exact: true })).toHaveCount(1);
  await page.getByLabel(t.admin.name, { exact: true }).fill("Abdoun");
  await page.getByLabel(t.admin.login, { exact: true }).fill("abdoun");
  await page.getByRole("button", { name: t.common.generate, exact: true }).click();
  await page.getByRole("button", { name: t.admin.createBranch }).click();
  const branch = page.getByTestId("admin-branch");
  await expect(branch).toHaveCount(1);
  await expectAccessible(page);

  await branch.getByRole("button", { name: t.admin.archive }).click();
  await expect(branch.getByText(t.admin.archived)).toBeVisible();
  await branch.getByRole("button", { name: t.admin.restore }).click();
  await expect(branch.getByText(t.admin.archived)).toHaveCount(0);

  await branch.getByRole("button", { name: t.common.resetPassword }).click();
  dialog = page.getByRole("dialog");
  await dialog.getByRole("button", { name: t.common.generate, exact: true }).click();
  await dialog.getByRole("button", { name: t.common.save }).click();
  await expect(dialog.getByText(t.common.passwordSaved)).toBeVisible();
  await dialog.getByRole("button", { name: t.common.close }).first().click();

  await page.getByLabel(t.admin.branchId).fill("0195f7a0-1111-7000-8000-000000000001");
  await page.getByRole("button", { name: t.admin.addBranchId }).click();
  await expect(branch).toHaveCount(2);
});

// A 1x1 PNG stands in for a restaurant's logo file.
const LOGO = Buffer.from(
  "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==",
  "base64",
);

async function signInAsAdmin(page: Page, locale: "ar" | "en") {
  const t = copy(locale);
  await page.goto(adminUrl("/"));
  await page.waitForURL("**/login");
  await page.getByLabel(t.auth.adminLogin).fill("admin@qubell.store");
  await page.getByLabel(t.auth.password).fill(PASSWORDS.admin);
  await page.getByRole("button", { name: t.auth.signIn }).click();
  await expect(page.getByRole("heading", { level: 1, name: t.admin.tabs.restaurants })).toBeVisible();
}

test("brands any restaurant from the admin dashboard", async ({ page, appLocale }) => {
  const t = copy(appLocale);
  await signInAsAdmin(page, appLocale);
  await expect(page.getByLabel(t.admin.name, { exact: true })).toHaveCount(1);
  await page.getByLabel(t.admin.name, { exact: true }).fill("Crispy Chicken");
  await page.getByLabel(t.admin.slug).fill("crispy-chicken");
  await page.getByLabel(t.admin.owner).selectOption({ label: "Rana" });
  await page.getByRole("button", { name: t.admin.createRestaurant }).click();
  const restaurant = page.getByTestId("restaurant-crispy-chicken");
  await expect(restaurant).toBeVisible();
  await expect(restaurant.getByTestId("restaurant-colors")).toHaveCount(0);

  await restaurant.getByTestId("branding-toggle").click();
  const editor = restaurant.getByTestId("admin-branding");
  await editor.getByRole("textbox", { name: t.owner.primaryColor }).last().fill("#E3263E");
  await editor.getByRole("textbox", { name: t.owner.secondaryColor }).last().fill("#F7E21A");
  await editor.getByRole("button", { name: t.common.save }).click();
  await expect(editor.getByText(t.owner.brandingSaved)).toBeVisible();
  await expect(restaurant.getByTestId("restaurant-colors").locator("span")).toHaveCount(2);

  await editor.getByTestId("logo-input").setInputFiles({ name: "logo.png", mimeType: "image/png", buffer: LOGO });
  await expect(editor.getByText(t.owner.logoSaved)).toBeVisible();
  await expect(restaurant.getByTestId("restaurant-logo")).toBeVisible();
  await expectAccessible(page);
});
