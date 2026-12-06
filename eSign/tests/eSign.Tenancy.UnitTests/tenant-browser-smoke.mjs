import assert from "node:assert/strict";
import { pathToFileURL } from "node:url";

const [modulePath, frontend] = process.argv.slice(2);
const { chromium } = await import(pathToFileURL(modulePath).href);
const browser = await chromium.launch({ channel: "msedge", headless: true });

async function signIn(page, email, tenantName) {
  await page.goto(`${frontend}/login`);
  await page.getByLabel("Username or Email").fill(email);
  await page.getByLabel("Password", { exact: true }).fill(process.env.ADMIN_PASSWORD);
  const submit = page.getByRole("button", { name: "Sign In", exact: true });
  await submit.click();
  if (tenantName) {
    const tenant = page.getByLabel("Tenant", { exact: true });
    try {
      await tenant.selectOption({ label: tenantName });
    } catch (error) {
      console.error("Tenant selection did not appear", page.url(),
        (await page.locator("body").innerText()).slice(0, 550));
      throw error;
    }
    await submit.click();
  }
  try {
    await page.getByRole("link", { name: "Dashboard", exact: true }).waitFor();
  } catch (error) {
    console.error("Sign-in did not reach the dashboard", page.url(),
      (await page.locator("body").innerText()).slice(0, 550));
    throw error;
  }
}

try {
  const host = await browser.newPage();
  await signIn(host, "hostadmin@example.com");
  await host.getByRole("link", { name: "Tenants", exact: true }).click();
  await host.getByLabel("Tenant name").fill("Browser-created tenant");
  await host.getByLabel("Tenant administrator email").fill("member@example.com");
  await host.getByRole("button", { name: "Create tenant", exact: true }).click();
  await host.getByText("Browser-created tenant", { exact: true }).waitFor();
  await host.close();

  const context = await browser.newContext();
  const eastTab = await context.newPage();
  await signIn(eastTab, "tenadmin@example.com", "Shared A");
  await eastTab.getByText("Shared A", { exact: true }).waitFor();
  await eastTab.getByRole("link", { name: "Tenant Administration", exact: true }).click();
  await eastTab.getByRole("heading", { name: "Organizations", exact: true }).waitFor();
  await eastTab.getByRole("link", { name: "Dashboard", exact: true }).click();

  async function chooseOrg(page, name) {
    const switcher = page.getByLabel("Organization", { exact: true });
    const option = switcher.getByRole("option", { name, exact: true });
    const id = await option.getAttribute("value");
    const scopedRequest = page.waitForRequest((request) =>
      new URL(request.url()).pathname === "/api/tenant/workspace/organization" &&
      request.headers()["x-org-id"] === id);
    await switcher.selectOption(id);
    await scopedRequest;
    await page.locator("section").getByText(name, { exact: true }).waitFor();
    return id;
  }

  const eastId = await chooseOrg(eastTab, "East");
  const popup = eastTab.waitForEvent("popup");
  await eastTab.evaluate(() => window.open(location.href, "_blank"));
  const westTab = await popup;
  await westTab.getByText("Shared A", { exact: true }).waitFor();
  assert.equal(await westTab.getByLabel("Organization", { exact: true }).inputValue(), "");
  await chooseOrg(westTab, "West");

  assert.equal(await eastTab.getByLabel("Organization", { exact: true }).inputValue(), eastId);
  await eastTab.reload();
  await eastTab.locator("section").getByText("East", { exact: true }).waitFor();
  await westTab.locator("section").getByText("West", { exact: true }).waitFor();
  console.log("Browser smoke passed for Host provisioning, tenant selection, administration, and independent organization tabs.");
} finally {
  await browser.close();
}
