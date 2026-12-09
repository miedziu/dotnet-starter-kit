import { expect, test, type Page } from "@playwright/test";

// Public browsing must work without a backend: the visitor is anonymous and the
// API responses are mocked. Voting and settings are out of scope here - they sit
// behind the sign-in boundary and are covered by the auth suite upstream.

const DISTRICTS = [
  {
    id: "11111111-1111-1111-1111-111111111111",
    number: 1,
    code: "PL-01",
    name: "Okręg wyborczy nr 1",
    seatCity: "Warszawa",
    representativeCount: 2,
  },
  {
    id: "22222222-2222-2222-2222-222222222222",
    number: 2,
    code: "PL-02",
    name: "Okręg wyborczy nr 2",
    seatCity: "Wrocław",
    representativeCount: 0,
  },
];

const REPRESENTATIVES = {
  items: [
    {
      id: "33333333-3333-3333-3333-333333333333",
      fullName: "Anna Kowalska",
      electoralDistrictId: DISTRICTS[0].id,
      electoralDistrictNumber: 1,
      electoralDistrictName: DISTRICTS[0].name,
      party: "Partia Przykładowa",
      bio: "Radna miejska od 2018 roku.",
      photoUrl: null,
      email: "anna@example.com",
      isActive: true,
      createdAtUtc: "2026-01-01T00:00:00Z",
    },
  ],
  pageNumber: 1,
  pageSize: 12,
  totalCount: 1,
  totalPages: 1,
};

const DEMAND = {
  id: "44444444-4444-4444-4444-444444444444",
  title: "Publish council voting records",
  description:
    "Require every district council to publish searchable, per-vote records within 30 days of each session.",
  isOpen: true,
  voteCount: 12,
  hasVoted: false,
  createdAtUtc: "2026-01-01T00:00:00Z",
};

async function mockCivicApi(page: Page) {
  await page.route("**/api/v1/civic/electoral-districts**", (route) => {
    const path = new URL(route.request().url()).pathname;
    const single = DISTRICTS.find((d) => path.endsWith(`/${d.id}`));
    return route.fulfill({ json: single ?? DISTRICTS });
  });
  await page.route("**/api/v1/civic/representatives**", (route) =>
    route.fulfill({ json: REPRESENTATIVES }),
  );
  await page.route("**/api/v1/civic/demands**", (route) => {
    const path = new URL(route.request().url()).pathname;
    if (path.endsWith("/vote")) {
      return route.fulfill({ json: { voteCount: 13, hasVoted: true } });
    }
    if (path.endsWith(`/${DEMAND.id}`)) {
      return route.fulfill({ json: DEMAND });
    }
    return route.fulfill({
      json: {
        items: [DEMAND],
        pageNumber: 1,
        pageSize: 12,
        totalCount: 1,
        totalPages: 1,
      },
    });
  });
  await page.route("**/api/v1/civic/chat/**", (route) =>
    route.fulfill({
      json: {
        roomKey: "electoral:1",
        roomKind: "electoral",
        roomId: "1",
        roomName: "Okręg wyborczy nr 1",
        canPost: false,
        messages: [],
      },
    }),
  );
}

test("home page renders the public landing copy and district preview", async ({ page }) => {
  await mockCivicApi(page);
  await page.goto("/");

  await expect(
    page.getByRole("heading", {
      name: "Choose your representative. Shape the demands that matter.",
    }),
  ).toBeVisible();
  await expect(page.getByText("PL-01")).toBeVisible();
});

test("district list links to a district detail page", async ({ page }) => {
  await mockCivicApi(page);
  await page.goto("/electoral-districts");

  await expect(page.getByRole("heading", { name: "Electoral districts" })).toBeVisible();
  await expect(page.getByText("Okręg wyborczy nr 2")).toBeVisible();

  await page.getByText("Okręg wyborczy nr 1").click();
  await expect(page).toHaveURL(/\/electoral-districts\/11111111/);
  // Anonymous visitors must be able to read the unit chat (regression guard:
  // the public read sends no token, so it must not fail client-side).
  await expect(page.getByText("No messages yet. Be the first to write.")).toBeVisible();
});

test("candidate search shows profiles returned by the public API", async ({ page }) => {
  await mockCivicApi(page);
  await page.goto("/representatives");

  await expect(page.getByText("Anna Kowalska")).toBeVisible();
  await expect(page.getByText("Partia Przykładowa")).toBeVisible();
  await expect(page.getByRole("link", { name: "View profile" })).toBeVisible();
});

test("demands page lists the public demands with their vote counts", async ({ page }) => {
  await mockCivicApi(page);
  await page.goto("/demands");

  await expect(page.getByRole("heading", { name: "Civic demands" })).toBeVisible();
  await expect(page.getByText("Publish council voting records")).toBeVisible();
  await expect(page.getByText("12 votes")).toBeVisible();
});

test("demand detail asks anonymous visitors to sign in before voting", async ({ page }) => {
  await mockCivicApi(page);
  await page.goto(`/demands/${DEMAND.id}`);

  await expect(
    page.getByRole("heading", { name: "Publish council voting records" }),
  ).toBeVisible();
  await expect(page.getByRole("link", { name: "Sign in to vote" })).toBeVisible();
});

test("registration wizard starts on the account step", async ({ page }) => {
  await mockCivicApi(page);
  await page.goto("/register");

  await expect(page.getByRole("heading", { name: "Create your account" })).toBeVisible();
  await expect(page.getByLabel("Email")).toBeVisible();
});
