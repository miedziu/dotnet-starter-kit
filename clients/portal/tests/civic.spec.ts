import { expect, test, type Page } from "@playwright/test";

// Public browsing must work without a backend: the visitor is anonymous and the
// API responses are mocked. Voting is out of scope here; the settings referral
// tests below seed a fake session and mock the profile/points endpoints.

const DISTRICTS = [
  {
    id: "11111111-1111-1111-1111-111111111111",
    number: 1,
    code: "PL-01",
    name: "Okręg wyborczy nr 1",
    seatCity: "Warszawa",
    candidateCount: 2,
  },
  {
    id: "22222222-2222-2222-2222-222222222222",
    number: 2,
    code: "PL-02",
    name: "Okręg wyborczy nr 2",
    seatCity: "Wrocław",
    candidateCount: 0,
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
      electionId: "2027-parliamentary",
      isMine: false,
      isElectionEnded: false,
      createdAtUtc: "2026-01-01T00:00:00Z",
    },
  ],
  pageNumber: 1,
  pageSize: 12,
  totalCount: 1,
  totalPages: 1,
};

const PROPOSAL = {
  id: "44444444-4444-4444-4444-444444444444",
  title: "Publikowanie protokołów głosowań rad",
  description:
    "Wymagać, aby każda rada powiatu publikowała przeszukiwalne protokoły głosowań imiennych w ciągu 30 dni od każdej sesji.",
  scopeLevel: "Country",
  scopeId: 1,
  scopeName: "Polska",
  proposalType: "Perpetual",
  endDateUtc: null,
  isPublished: true,
  isOpen: true,
  voteCount: 12,
  hasVoted: false,
  isAuthor: false,
  canEdit: false,
  canChangeEndDate: false,
  canSoftDelete: false,
  canHardDelete: false,
  canCloseReopen: false,
  approvalWeight: 0,
  approvalThreshold: 2,
  approveCount: 0,
  disapproveCount: 0,
  createdAtUtc: "2026-01-01T00:00:00Z",
  bodyMarkdown: null,
  tags: [],
  myVoteIsPublic: false,
};

async function mockCivicApi(page: Page) {
  await page.route("**/api/v1/civic/electoral-districts**", (route) => {
    const path = new URL(route.request().url()).pathname;
    const single = DISTRICTS.find((d) => path.endsWith(`/${d.id}`));
    return route.fulfill({ json: single ?? DISTRICTS });
  });
  await page.route("**/api/v1/civic/candidates**", (route) =>
    route.fulfill({ json: REPRESENTATIVES }),
  );
  await page.route("**/api/v1/civic/proposals**", (route) => {
    const path = new URL(route.request().url()).pathname;
    if (path.endsWith("/vote")) {
      return route.fulfill({ json: { voteCount: 13, hasVoted: true, isPublic: false } });
    }
    if (path.endsWith("/voters")) {
      return route.fulfill({ json: [] });
    }
    if (path.endsWith(`/${PROPOSAL.id}`)) {
      return route.fulfill({ json: PROPOSAL });
    }
    return route.fulfill({
      json: {
        items: [PROPOSAL],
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

test("home page renders the Polish landing copy and top proposals", async ({ page }) => {
  await mockCivicApi(page);
  await page.goto("/");

  await expect(
    page.getByRole("heading", {
      name: "Czas zjednoczyć dobrych ludzi wobec patologii obecnego systemu!",
    }),
  ).toBeVisible();
  await expect(page.getByText("Publikowanie protokołów głosowań rad")).toBeVisible();
  await expect(page.getByText("Anna Kowalska")).toBeVisible();
});

test("district list links to a district detail page", async ({ page }) => {
  await mockCivicApi(page);
  await page.goto("/okregi-wyborcze");

  await expect(page.getByRole("heading", { name: "Okręgi wyborcze" }).first()).toBeVisible();
  await expect(page.getByText("Okręg wyborczy nr 2")).toBeVisible();

  await page.getByText("Okręg wyborczy nr 1").click();
  await expect(page).toHaveURL(/\/okregi-wyborcze\/11111111/);
  // Anonymous visitors must be able to read the unit chat (regression guard:
  // the public read sends no token, so it must not fail client-side).
  await expect(page.getByText("Brak wiadomości. Napisz pierwszy.")).toBeVisible();
});

test("candidate search shows profiles returned by the public API", async ({ page }) => {
  await mockCivicApi(page);
  await page.goto("/kandydaci");

  await expect(page.getByText("Anna Kowalska")).toBeVisible();
  await expect(page.getByText("Partia Przykładowa")).toBeVisible();
  await expect(page.getByRole("link", { name: "Zobacz profil" })).toBeVisible();
});

test("proposals page lists the public proposals with their vote counts", async ({ page }) => {
  await mockCivicApi(page);
  await page.goto("/postulaty");

  await expect(page.getByRole("heading", { name: "Propozycje obywatelskie" })).toBeVisible();
  await expect(page.getByText("Publikowanie protokołów głosowań rad")).toBeVisible();
  await expect(page.getByText("12 głosów")).toBeVisible();
});

test("proposal detail asks anonymous visitors to sign in before voting", async ({ page }) => {
  await mockCivicApi(page);
  await page.goto(`/postulaty/${PROPOSAL.id}`);

  await expect(
    page.getByRole("heading", { name: "Publikowanie protokołów głosowań rad" }),
  ).toBeVisible();
  await expect(page.getByRole("link", { name: "Zaloguj się, aby głosować" })).toBeVisible();
});

test("registration wizard starts on the account step", async ({ page }) => {
  await mockCivicApi(page);
  await page.goto("/rejestracja");

  await expect(page.getByRole("heading", { name: "Utwórz swoje konto" })).toBeVisible();
  await expect(page.getByLabel("E-mail")).toBeVisible();
});

test("registration keeps the main menu", async ({ page }) => {
  await mockCivicApi(page);
  await page.goto("/rejestracja");

  // Regression: /register used to sit outside PublicShell, so clicking
  // "Zarejestruj się" dropped the whole chrome.
  await expect(page.getByRole("navigation", { name: "Główna" })).toBeVisible();
  await expect(page.getByRole("link", { name: "Strona główna" })).toBeVisible();
  await expect(page.getByRole("link", { name: "Kandydaci" })).toBeVisible();
});

test("login, password reset, e-mail confirmation and 404 keep the main menu", async ({ page }) => {
  await mockCivicApi(page);
  await page.setViewportSize({ width: 1440, height: 1000 });

  // Regression audit: every public page — not just /register — renders
  // inside PublicShell. AuthShell supplies only the centered card.
  const headings: Array<[string, string]> = [
    ["/login", "Witamy ponownie"],
    ["/zapomniane-haslo", "Zresetuj swoje hasło"],
    ["/reset-hasla", "Ten link jest niekompletny"],
    ["/potwierdz-email", "Nie udało się potwierdzić adresu e-mail"],
    ["/nieistnieje-xyz", "Nie znaleziono strony"],
  ];
  for (const [path, heading] of headings) {
    await page.goto(path);
    await expect(page.getByRole("navigation", { name: "Główna" }), path).toBeVisible();
    await expect(page.getByRole("heading", { name: heading }), path).toBeVisible();
  }

  // The auth card fills the <main> between header and footer instead of
  // stacking its own 100vh on top of the chrome (no forced scroll).
  await page.goto("/login");
  await expect(page.getByRole("heading", { name: "Witamy ponownie" })).toBeVisible();
  const layout = await page.evaluate(() => {
    const main = document.querySelector("main");
    const card = main?.firstElementChild;
    return {
      mainHeight: main?.getBoundingClientRect().height ?? 0,
      cardHeight: card?.getBoundingClientRect().height ?? 0,
      overflow: document.documentElement.scrollHeight - window.innerHeight,
    };
  });
  expect(Math.abs(layout.cardHeight - layout.mainHeight)).toBeLessThan(2);
  expect(layout.overflow).toBeLessThanOrEqual(0);
});

test("root scrollbar gutter is stable so the centered menu does not shift between pages", async ({
  page,
}) => {
  await mockCivicApi(page);
  await page.goto("/");

  // Regression: the root scrollbar appearing/disappearing with page height
  // changed the viewport width and nudged the centered header sideways.
  const gutter = await page.evaluate(
    () => getComputedStyle(document.documentElement).scrollbarGutter,
  );
  expect(gutter).toContain("stable");
});

function fakeJwt(): string {
  const encode = (value: unknown) => Buffer.from(JSON.stringify(value)).toString("base64url");
  return [
    encode({ alg: "none", typ: "JWT" }),
    encode({
      sub: "55555555-5555-5555-5555-555555555555",
      email: "carol@example.com",
      name: "Carol",
      tenant: "root",
      exp: Math.floor(Date.now() / 1000) + 3600,
    }),
    "test",
  ].join(".");
}

test("referral links accumulate in the browser, banner names the most recent referrer user, and step 1 submits the list", async ({
  page,
}) => {
  await mockCivicApi(page);

  let submittedBody: Record<string, unknown> | null = null;
  await page.route("**/api/v1/civic/registration/step1", async (route) => {
    submittedBody = route.request().postDataJSON() as Record<string, unknown>;
    await route.fulfill({
      json: {
        userId: "55555555-5555-5555-5555-555555555555",
        registrationToken: "registration-token",
        accessToken: fakeJwt(),
        refreshToken: "refresh-token",
        accessTokenExpiresAt: new Date(Date.now() + 3600_000).toISOString(),
        refreshTokenExpiresAt: new Date(Date.now() + 86400_000).toISOString(),
      },
    });
  });

  await page.goto("/r/alice");
  await expect(page).toHaveURL(/\/rejestracja$/);
  await expect(page.getByRole("heading", { name: "Utwórz swoje konto" })).toBeVisible();
  await expect(page.getByText("Zaprosił Cię użytkownik alice.")).toBeVisible();
  expect(await page.evaluate(() => localStorage.getItem("fsh.portal.referralUsernames"))).toBe(
    JSON.stringify(["alice"]),
  );

  await page.goto("/r/bob");
  await expect(page).toHaveURL(/\/rejestracja$/);
  await expect(page.getByText("Zaprosił Cię użytkownik bob.")).toBeVisible();
  expect(await page.evaluate(() => localStorage.getItem("fsh.portal.referralUsernames"))).toBe(
    JSON.stringify(["alice", "bob"]),
  );

  await page.getByLabel("E-mail").fill("carol@example.com");
  await page.getByLabel("Hasło", { exact: true }).fill("password-123");
  await page.getByLabel("Potwierdź hasło").fill("password-123");
  await page.locator('input[type="checkbox"]').check();
  await page.getByRole("button", { name: "Dalej" }).click();

  // Step 1 submission advances the wizard to the territory step.
  await expect(page.getByLabel("Województwo")).toBeVisible();
  expect(submittedBody).toMatchObject({ referralUsernames: ["alice", "bob"] });

  // The stored list is never cleared, so a later registration in this browser
  // inherits the same referrer users.
  expect(await page.evaluate(() => localStorage.getItem("fsh.portal.referralUsernames"))).toBe(
    JSON.stringify(["alice", "bob"]),
  );
});

test("profile highlights the last stored referrer user, decrements once, and offers share", async ({
  page,
}) => {
  const token = fakeJwt();
  await page.addInitScript(
    (accessToken) => {
      localStorage.setItem("fsh.portal.accessToken", accessToken);
      localStorage.setItem("fsh.portal.refreshToken", "refresh-token");
      localStorage.setItem("fsh.portal.tenant", "root");
      localStorage.setItem("fsh.portal.permissions", "[]");
      localStorage.setItem("fsh.portal.referralUsernames", JSON.stringify(["alice", "bob"]));
      localStorage.setItem("fsh.portal.pendingReferralHighlight", "5");
    },
    token,
  );

  await page.route("**/api/v1/identity/permissions", (route) => route.fulfill({ json: [] }));
  await page.route("**/api/v1/identity/profile", (route) =>
    route.fulfill({
      json: {
        id: "55555555-5555-5555-5555-555555555555",
        userName: "carol",
        firstName: "Carol",
        lastName: "Example",
        email: "carol@example.com",
        isActive: true,
        emailConfirmed: true,
      },
    }),
  );
  await page.route("**/api/v1/civic/profile/me", (route) =>
    route.fulfill({
      json: {
        userId: "55555555-5555-5555-5555-555555555555",
        userName: "carol",
        displayName: "Carol Example",
        firstName: "Carol",
        lastName: "Example",
        isRegistrationComplete: true,
        voivodeshipCode: 2,
        districtCode: 201,
        communeCode: 201011,
        electoralDistrictId: "11111111-1111-1111-1111-111111111111",
        reputation: 1,
        addressChangeCount: 0,
        lastAddressChangeDateUtc: null,
        addressChangeBlockedUntilUtc: null,
        nextProposalAllowedAtUtc: null,
        proposalVotesPublicByDefault: false,
        candidateVotesPublicByDefault: false,
      },
    }),
  );
  await page.route("**/api/v1/civic/territories/communes/201011/cities", (route) =>
    route.fulfill({ json: [] }),
  );
  await page.route("**/api/v1/civic/territories/communes/201011", (route) =>
    route.fulfill({
      json: {
        code: 201011,
        districtCode: 201,
        name: "Bolesławiec",
        type: 1,
        cityCount: 1,
      },
    }),
  );
  await page.route("**/api/v1/civic/points/me", (route) =>
    route.fulfill({
      json: {
        balance: 25,
        basePoints: 5,
        earnedPoints: 20,
        referralCount: 2,
        referralPointValue: 10,
        referralVoteCount: 0,
        myReferralVote: null,
        candidateId: null,
        candidateName: null,
        candidateVoteReleased: false,
        candidateVoteIsPublic: false,
      },
    }),
  );

  await page.goto("/ustawienia/profil");

  await expect(page.getByText("Polecił Cię użytkownik bob! Witamy!")).toBeVisible();
  await expect(page.getByRole("button", { name: "Udostępnij link" })).toBeVisible();
  await expect(page.getByRole("button", { name: "Kopiuj link" })).toBeVisible();

  const section = page
    .getByRole("heading", { name: "Punkty i głosy" })
    .locator("xpath=ancestor::section[1]");
  await expect(section).toHaveClass(/ring-2/);

  // One profile mount consumes exactly one highlight.
  expect(
    await page.evaluate(() => localStorage.getItem("fsh.portal.pendingReferralHighlight")),
  ).toBe("4");
});

test("public user profile shows public votes and private-vote counts", async ({ page }) => {
  await mockCivicApi(page);
  await page.route("**/api/v1/civic/users/**", (route) =>
    route.fulfill({
      json: {
        userName: "anna.k",
        displayName: "Anna Kowalska",
        createdAtUtc: "2026-01-01T00:00:00Z",
        registrationCompletedAtUtc: "2026-01-02T00:00:00Z",
        reputation: 7,
        isModerator: false,
        voivodeshipName: "Dolnośląskie",
        districtName: "Bolesławiec",
        communeName: "Bolesławiec",
        electoralDistrictName: "Okręg wyborczy nr 1",
        electoralDistrictCode: "PL-01",
        candidateId: null,
        candidateName: null,
        proposalVotesTotal: 3,
        proposalVotesPublic: 1,
        proposalVotesPrivate: 2,
        candidateVotesTotal: 1,
        candidateVotesPublic: 1,
        candidateVotesPrivate: 0,
        sentimentLikes: 4,
        sentimentDislikes: 1,
        proposalVotes: [
          {
            proposalId: PROPOSAL.id,
            title: PROPOSAL.title,
            scopeLevel: "Country",
            createdAtUtc: "2026-02-01T00:00:00Z",
          },
        ],
        candidateVotes: [
          {
            candidateId: "33333333-3333-3333-3333-333333333333",
            candidateName: "Anna Kowalska",
            electionId: "2027-parliamentary",
            points: 25,
            isCounted: true,
            createdAtUtc: "2026-02-02T00:00:00Z",
          },
        ],
      },
    }),
  );

  await page.goto("/uzytkownicy/anna.k");

  await expect(page.getByRole("heading", { name: "Anna Kowalska" })).toBeVisible();
  await expect(page.getByText("@anna.k")).toBeVisible();
  await expect(page.getByText("Głosy publiczne: 1 · Głosy prywatne (tylko liczba): 2 · Wszystkie głosy: 3")).toBeVisible();
  await expect(page.getByRole("link", { name: PROPOSAL.title })).toBeVisible();
  await expect(page.getByText("Lubię (łącznie): 4")).toBeVisible();
  await expect(page.getByText("Nie lubię (łącznie): 1")).toBeVisible();
});

test("login page shows external provider buttons when the API configures them", async ({ page }) => {
  await mockCivicApi(page);
  await page.route("**/api/v1/identity/auth/providers", (route) =>
    route.fulfill({
      json: [
        { id: "google", displayName: "Google" },
        { id: "govpl", displayName: "mObywatel / login.gov.pl" },
      ],
    }),
  );

  await page.goto("/login");

  await expect(page.getByRole("button", { name: "Kontynuuj przez Google" })).toBeVisible();
  await expect(
    page.getByRole("button", { name: "Kontynuuj przez mObywatel / login.gov.pl" }),
  ).toBeVisible();
});

async function mockTerritoryFixtures(page: Page) {
  await page.route("**/api/v1/civic/territories/districts/809/communes", (route) =>
    route.fulfill({
      json: [
        { code: 809064, districtCode: 809, name: "Sulechów (miasto)", type: 4, cityCount: 1 },
        {
          code: 809065,
          districtCode: 809,
          name: "Sulechów (obszar wiejski)",
          type: 5,
          cityCount: 2,
        },
      ],
    }),
  );
  await page.route("**/api/v1/civic/territories/communes/809064/cities", (route) =>
    route.fulfill({
      json: [{ code: 8090641, communeCode: 809064, name: "Sulechów", kind: 96 }],
    }),
  );
  await page.route("**/api/v1/civic/territories/communes/809065/cities", (route) =>
    route.fulfill({
      json: [
        { code: 8090651, communeCode: 809065, name: "Kruszyna", kind: 1 },
        { code: 8090652, communeCode: 809065, name: "Mozów", kind: 1 },
      ],
    }),
  );
  await page.route("**/api/v1/civic/territories/communes/809064", (route) =>
    route.fulfill({
      json: {
        code: 809064,
        districtCode: 809,
        name: "Sulechów (miasto)",
        type: 4,
        cityCount: 1,
      },
    }),
  );
  await page.route("**/api/v1/civic/territories/communes/809065", (route) =>
    route.fulfill({
      json: {
        code: 809065,
        districtCode: 809,
        name: "Sulechów (obszar wiejski)",
        type: 5,
        cityCount: 2,
      },
    }),
  );
  await page.route("**/api/v1/civic/territories/cities/8090641", (route) =>
    route.fulfill({
      json: { code: 8090641, communeCode: 809064, name: "Sulechów", kind: 96 },
    }),
  );
  await page.route("**/api/v1/civic/territories/cities/8090652", (route) =>
    route.fulfill({
      json: { code: 8090652, communeCode: 809065, name: "Mozów", kind: 1 },
    }),
  );
}

async function reachRegistrationTerritoryStep(page: Page): Promise<void> {
  await mockCivicApi(page);
  await mockTerritoryFixtures(page);
  await page.route("**/api/v1/civic/registration/step1", (route) =>
    route.fulfill({
      json: {
        userId: "55555555-5555-5555-5555-555555555555",
        registrationToken: "registration-token",
        accessToken: fakeJwt(),
        refreshToken: "refresh-token",
        accessTokenExpiresAt: new Date(Date.now() + 3600_000).toISOString(),
        refreshTokenExpiresAt: new Date(Date.now() + 86400_000).toISOString(),
      },
    }),
  );
  await page.goto("/rejestracja");
  await page.getByLabel("E-mail").fill("carol@example.com");
  await page.getByLabel("Hasło", { exact: true }).fill("password-123");
  await page.getByLabel("Potwierdź hasło").fill("password-123");
  await page.locator('input[type="checkbox"]').check();
  await page.getByRole("button", { name: "Dalej" }).click();
  await expect(page.locator("#reg-woj")).toBeVisible();
}

test("registration auto-fills and locks the only city of a single-city commune", async ({
  page,
}) => {
  let step2Body: Record<string, unknown> | null = null;
  await reachRegistrationTerritoryStep(page);
  await page.route("**/api/v1/civic/registration/step2", async (route) => {
    step2Body = route.request().postDataJSON() as Record<string, unknown>;
    await route.fulfill({ json: {} });
  });

  await page.locator("#reg-woj").selectOption("8");
  await page.locator("#reg-powiat").selectOption("809");
  await page.locator("#reg-gmina").selectOption("809064");

  await expect(page.locator("#reg-miasto")).toHaveValue("8090641");
  await expect(page.locator("#reg-miasto")).toBeDisabled();

  await page.getByRole("button", { name: "Dalej" }).click();
  await expect(page.locator("#reg-username")).toBeVisible();
  expect(step2Body).toMatchObject({
    voivodeshipCode: 8,
    districtCode: 809,
    communeCode: 809064,
    cityCode: 8090641,
  });
});

test("registration lets a multi-city commune pick an optional city", async ({ page }) => {
  let step2Body: Record<string, unknown> | null = null;
  await reachRegistrationTerritoryStep(page);
  await page.route("**/api/v1/civic/registration/step2", async (route) => {
    step2Body = route.request().postDataJSON() as Record<string, unknown>;
    await route.fulfill({ json: {} });
  });

  await page.locator("#reg-woj").selectOption("8");
  await page.locator("#reg-powiat").selectOption("809");
  await page.locator("#reg-gmina").selectOption("809065");

  await expect(page.locator("#reg-miasto")).toBeEnabled();
  await expect(page.locator("#reg-miasto option")).toHaveText([
    "Wybierz miejscowość",
    "Kruszyna",
    "Mozów",
  ]);
  await page.locator("#reg-miasto").selectOption("8090652");

  await page.getByRole("button", { name: "Dalej" }).click();
  await expect(page.locator("#reg-username")).toBeVisible();
  expect(step2Body).toMatchObject({
    voivodeshipCode: 8,
    districtCode: 809,
    communeCode: 809065,
    cityCode: 8090652,
  });
});

test("registration accepts a district without a commune or city", async ({ page }) => {
  let step2Body: Record<string, unknown> | null = null;
  await reachRegistrationTerritoryStep(page);
  await page.route("**/api/v1/civic/registration/step2", async (route) => {
    step2Body = route.request().postDataJSON() as Record<string, unknown>;
    await route.fulfill({ json: {} });
  });

  await page.locator("#reg-woj").selectOption("8");
  await page.locator("#reg-powiat").selectOption("809");
  await page.getByRole("button", { name: "Dalej" }).click();

  await expect(page.locator("#reg-username")).toBeVisible();
  expect(step2Body).toMatchObject({
    voivodeshipCode: 8,
    districtCode: 809,
    communeCode: null,
    cityCode: null,
  });
});

test("city unit page opens a chat for a multi-city locality", async ({ page }) => {
  await mockCivicApi(page);
  await mockTerritoryFixtures(page);
  await page.route("**/api/v1/civic/chat/city/8090652/messages", (route) =>
    route.fulfill({
      json: {
        roomKey: "city:8090652",
        roomKind: "city",
        roomId: "8090652",
        roomName: "Mozów",
        canPost: false,
        messages: [],
      },
    }),
  );

  await page.goto("/rejony/miasto/8090652");

  await expect(page.getByRole("heading", { name: "Mozów", exact: true })).toBeVisible();
  await expect(page.locator("header p").first()).toContainText("Miejscowość");
  await expect(page).toHaveURL(/\/rejony\/miasto\/8090652$/);
});

test("a single-city locality redirects to its commune page", async ({ page }) => {
  await mockCivicApi(page);
  await mockTerritoryFixtures(page);
  await page.route("**/api/v1/civic/chat/commune/809064/messages", (route) =>
    route.fulfill({
      json: {
        roomKey: "commune:809064",
        roomKind: "commune",
        roomId: "809064",
        roomName: "Sulechów (miasto)",
        canPost: false,
        messages: [],
      },
    }),
  );

  await page.goto("/rejony/miasto/8090641");

  await expect(page).toHaveURL(/\/rejony\/gmina\/809064$/);
  await expect(
    page.getByRole("heading", { name: "Sulechów (miasto)", exact: true }),
  ).toBeVisible();
});

async function mockSignedInWithProfile(
  page: Page,
  profile: Record<string, unknown>,
): Promise<void> {
  const token = fakeJwt();
  await page.addInitScript(
    (accessToken) => {
      localStorage.setItem("fsh.portal.accessToken", accessToken);
      localStorage.setItem("fsh.portal.refreshToken", "refresh-token");
      localStorage.setItem("fsh.portal.tenant", "root");
      localStorage.setItem("fsh.portal.permissions", "[]");
    },
    token,
  );
  await page.route("**/api/v1/identity/permissions", (route) => route.fulfill({ json: [] }));
  await page.route("**/api/v1/identity/profile", (route) =>
    route.fulfill({
      json: {
        id: "55555555-5555-5555-5555-555555555555",
        userName: "carol",
        firstName: "Carol",
        lastName: "Example",
        email: "carol@example.com",
        isActive: true,
        emailConfirmed: true,
      },
    }),
  );
  await page.route("**/api/v1/civic/profile/me", (route) =>
    route.fulfill({
      json: {
        userId: "55555555-5555-5555-5555-555555555555",
        userName: "carol",
        displayName: "Carol Example",
        firstName: "Carol",
        lastName: "Example",
        isRegistrationComplete: true,
        voivodeshipCode: 8,
        districtCode: 809,
        electoralDistrictId: "11111111-1111-1111-1111-111111111111",
        reputation: 1,
        addressChangeCount: 0,
        lastAddressChangeDateUtc: null,
        addressChangeBlockedUntilUtc: null,
        nextProposalAllowedAtUtc: null,
        proposalVotesPublicByDefault: false,
        candidateVotesPublicByDefault: false,
        ...profile,
      },
    }),
  );
}

test("browsing scope shows the city segment for a multi-city commune", async ({ page }) => {
  await mockCivicApi(page);
  await mockTerritoryFixtures(page);
  await mockSignedInWithProfile(page, {
    communeCode: 809065,
    cityCode: 8090652,
  });

  await page.goto("/postulaty");

  await expect(page.getByRole("button", { name: "Mozów" })).toBeVisible();
  await expect(
    page.getByRole("button", { name: "Sulechów (obszar wiejski)" }),
  ).toBeVisible();
});

test("browsing scope hides the city segment for a single-city commune", async ({ page }) => {
  await mockCivicApi(page);
  await mockTerritoryFixtures(page);
  await mockSignedInWithProfile(page, {
    communeCode: 809064,
    cityCode: 8090641,
  });

  await page.goto("/postulaty");

  await expect(page.getByRole("button", { name: "Sulechów (miasto)" })).toBeVisible();
  await expect(page.getByRole("button", { name: "Sulechów", exact: true })).toHaveCount(0);
});
