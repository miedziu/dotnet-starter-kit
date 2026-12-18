import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, ArrowRight, Check, Loader2 } from "lucide-react";
import {
  completeRegistration,
  getMyCivicProfile,
  listCities,
  listCommunes,
  setRegistrationTerritory,
  startExternalRegistration,
  startRegistration,
} from "@/api/civic";
import { useAuth } from "@/auth/use-auth";
import { tokenStore } from "@/auth/token-store";
import { getReferralUsernames, setPendingReferralHighlight } from "@/hooks/use-referral";
import { ApiRequestError } from "@/lib/api-client";
import { VOIVODESHIPS, districtName, districtsOf } from "@/data/terc";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { t } from "@/locales/pl";

const STEPS = [1, 2, 3] as const;

function errorMessage(error: unknown, fallback: string): string {
  if (error instanceof ApiRequestError) {
    const problem = error.problem;
    if (problem?.errors && !Array.isArray(problem.errors)) {
      const first = Object.values(problem.errors).flat()[0];
      if (first) return first;
    }
    if (Array.isArray(problem?.errors) && problem.errors[0]) return problem.errors[0];
    return problem?.detail ?? problem?.title ?? error.message;
  }
  return fallback;
}

export function RegisterPage() {
  const navigate = useNavigate();
  const queryClient = useQueryClient();

  const { isAuthenticated, user } = useAuth();
  const [externalMode, setExternalMode] = useState(false);

  // Signed-in users without a completed Civic profile arrived via external
  // sign-in: their step 1 is only the document acceptance.
  useEffect(() => {
    if (!isAuthenticated) return;
    let cancelled = false;
    getMyCivicProfile()
      .then((profile) => {
        if (!cancelled && !profile.isRegistrationComplete) setExternalMode(true);
      })
      .catch(() => {
        // Anonymous/error path keeps the regular wizard.
      });
    return () => {
      cancelled = true;
    };
  }, [isAuthenticated]);

  const [step, setStep] = useState<(typeof STEPS)[number]>(1);
  const [registrationToken, setRegistrationToken] = useState("");
  const [error, setError] = useState<string | null>(null);

  // Step 1
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [phone, setPhone] = useState("");
  const [termsAndPrivacyAccepted, setTermsAndPrivacyAccepted] = useState(false);
  // RequiredName: a hidden field real users never see or fill. Bots that do fill
  // it get reputation -128 on their new profile.
  const [requiredName, setRequiredName] = useState("");
  // Referrer users accumulated from /r/{username} visits in this browser. Read once
  // on mount and submitted at step 1; deliberately never cleared afterwards,
  // so a later registration in this browser inherits the same list.
  const [storedReferralUsernames] = useState<string[]>(getReferralUsernames);
  // The most recent /r/{username} visit in this browser, shown as the inviter.
  const referralUserName = storedReferralUsernames.at(-1) ?? "";

  // Step 2
  const [voivodeshipCode, setVoivodeshipCode] = useState(0);
  const [districtCode, setDistrictCode] = useState(0);
  const [communeCode, setCommuneCode] = useState(0);
  const [cityCode, setCityCode] = useState(0);

  // Step 3
  const [userName, setUserName] = useState("");
  const [firstName, setFirstName] = useState("");
  const [lastName, setLastName] = useState("");

  const powiaty = voivodeshipCode ? districtsOf(voivodeshipCode) : [];
  const selectedDistrictName = districtName(districtCode);

  const communes = useQuery({
    queryKey: ["civic", "communes", districtCode],
    queryFn: () => listCommunes(districtCode),
    enabled: districtCode > 0,
    staleTime: 30 * 60_000,
  });

  const cities = useQuery({
    queryKey: ["civic", "cities", communeCode],
    queryFn: () => listCities(communeCode),
    enabled: communeCode > 0,
    staleTime: 30 * 60_000,
  });

  const singleCity = cities.data?.length === 1 ? cities.data[0] : null;
  const effectiveCityCode = singleCity ? singleCity.code : cityCode;

  const step1 = useMutation({
    mutationFn: () =>
      startRegistration({
        email: email.trim(),
        password,
        confirmPassword,
        phoneNumber: phone.trim() || null,
        referralUsernames: storedReferralUsernames.length > 0 ? storedReferralUsernames : null,
        requiredName,
        termsAndPrivacyAccepted,
      }),
    onSuccess: (result) => {
      tokenStore.setTokens(result.accessToken, result.refreshToken);
      setRegistrationToken(result.registrationToken);
      setError(null);
      setStep(2);
    },
    onError: (e) => setError(errorMessage(e, t("civic.register.step1Error"))),
  });

  const externalStep1 = useMutation({
    mutationFn: () =>
      startExternalRegistration({
        termsAndPrivacyAccepted,
      }),
    onSuccess: (result) => {
      setRegistrationToken(result.registrationToken);
      setError(null);
      setStep(2);
    },
    onError: (e) => setError(errorMessage(e, t("civic.register.externalError"))),
  });

  const step2 = useMutation({
    mutationFn: () =>
      setRegistrationTerritory(registrationToken, {
        voivodeshipCode,
        districtCode,
        communeCode: communeCode || null,
        cityCode: effectiveCityCode || null,
      }),
    onSuccess: () => {
      setError(null);
      setStep(3);
    },
    onError: (e) => setError(errorMessage(e, t("civic.register.step2Error"))),
  });

  const step3 = useMutation({
    mutationFn: () =>
      completeRegistration(registrationToken, {
        userName: userName.trim(),
        firstName: firstName.trim(),
        lastName: lastName.trim(),
        phoneNumber: phone.trim() || null,
      }),
    onSuccess: () => {
      setError(null);
      setPendingReferralHighlight(getReferralUsernames().length > 0);
      void queryClient.invalidateQueries({ queryKey: ["civic"] });
      navigate("/ustawienia/profil", { replace: true });
    },
    onError: (e) => setError(errorMessage(e, t("civic.register.step3Error"))),
  });

  const pending = step1.isPending || externalStep1.isPending || step2.isPending || step3.isPending;

  return (
    <div className="mx-auto w-full max-w-xl px-4 py-12 md:px-6">
      <Link
        to="/"
        className="inline-flex items-center gap-1.5 text-xs font-medium text-[var(--color-muted-foreground)] hover:text-[var(--color-foreground)]"
      >
        <ArrowLeft className="size-3.5" aria-hidden />
        {t("civic.register.back")}
      </Link>

      <header className="mt-4">
        <h1 className="font-display text-3xl font-semibold tracking-tight">{t("civic.register.title")}</h1>
        <p className="mt-2 text-sm text-[var(--color-muted-foreground)]">{t("civic.register.subtitle")}</p>
      </header>

      <ol className="mt-6 flex items-center gap-2" aria-label={t("civic.register.progress")}>
        {STEPS.map((value) => {
          const done = step > value;
          const active = step === value;
          return (
            <li key={value} className="flex flex-1 items-center gap-2">
              <span
                className={`grid size-7 place-items-center rounded-full text-xs font-semibold ${
                  done || active
                    ? "bg-[var(--color-primary)] text-[var(--color-primary-foreground)]"
                    : "bg-[var(--color-muted)] text-[var(--color-muted-foreground)]"
                }`}
              >
                {done ? <Check className="size-4" aria-hidden /> : value}
              </span>
              <span
                className={`text-xs ${active ? "font-medium" : "text-[var(--color-muted-foreground)]"}`}
              >
                {t(`civic.register.step${value}`)}
              </span>
            </li>
          );
        })}
      </ol>

      <Card className="mt-4">
        <CardContent className="p-6">
          {step === 1 && externalMode ? (
            <form
              className="space-y-4"
              onSubmit={(event) => {
                event.preventDefault();
                setError(null);
                externalStep1.mutate();
              }}
            >
              <div>
                <h2 className="text-sm font-medium">{t("civic.register.externalTitle")}</h2>
                <p className="mt-1 text-sm text-[var(--color-muted-foreground)]">
                  {t("civic.register.externalBody")}
                </p>
                {user?.email ? (
                  <p className="mt-1 text-sm text-[var(--color-muted-foreground)]">{user.email}</p>
                ) : null}
              </div>
              <label className="flex items-start gap-2 text-sm">
                <input
                  type="checkbox"
                  className="mt-0.5"
                  checked={termsAndPrivacyAccepted}
                  onChange={(e) => setTermsAndPrivacyAccepted(e.target.checked)}
                  required
                />
                <span>
                  {t("civic.register.acceptDocumentsPre")}{" "}
                  <Link to="/regulamin" className="font-medium text-[var(--color-primary)] hover:underline">
                    {t("civic.register.termsLink")}
                  </Link>{" "}
                  {t("civic.register.and")}{" "}
                  <Link to="/polityka-prywatnosci" className="font-medium text-[var(--color-primary)] hover:underline">
                    {t("civic.register.privacyLink")}
                  </Link>
                  .
                </span>
              </label>
              <SubmitRow pending={pending} label={t("civic.register.externalCta")} error={error} />
            </form>
          ) : step === 1 ? (
            <form
              className="space-y-4"
              onSubmit={(event) => {
                event.preventDefault();
                setError(null);
                step1.mutate();
              }}
            >
              <Field id="reg-email" label={t("civic.register.email")}>
                <Input
                  id="reg-email"
                  type="email"
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  autoComplete="email"
                  required
                  className="h-10"
                />
              </Field>
              <Field id="reg-password" label={t("civic.register.password")}>
                <Input
                  id="reg-password"
                  type="password"
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  autoComplete="new-password"
                  minLength={8}
                  required
                  className="h-10"
                />
              </Field>
              <Field id="reg-confirm" label={t("civic.register.confirmPassword")}>
                <Input
                  id="reg-confirm"
                  type="password"
                  value={confirmPassword}
                  onChange={(e) => setConfirmPassword(e.target.value)}
                  autoComplete="new-password"
                  minLength={8}
                  required
                  className="h-10"
                />
              </Field>
              <Field id="reg-phone" label={t("civic.register.phone")}>
                <Input
                  id="reg-phone"
                  type="tel"
                  value={phone}
                  onChange={(e) => setPhone(e.target.value)}
                  autoComplete="tel"
                  className="h-10"
                />
              </Field>
              {/* RequiredName trap field: visually hidden, never labelled for humans. */}
              <div className="hidden" aria-hidden="true">
                <label>
                  <input
                    aria-label="Required name"
                    name="requiredName"
                    tabIndex={-1}
                    autoComplete="off"
                    value={requiredName}
                    onChange={(e) => setRequiredName(e.target.value)}
                  />
                </label>
              </div>
              {referralUserName ? (
                <p className="rounded-lg border border-[var(--color-border)] bg-[var(--color-muted)] px-3 py-2 text-xs">
                  {t("civic.register.referredBy", { name: referralUserName })}
                </p>
              ) : null}

              <label className="flex items-start gap-2 text-sm">
                <input
                  type="checkbox"
                  className="mt-0.5"
                  checked={termsAndPrivacyAccepted}
                  onChange={(e) => setTermsAndPrivacyAccepted(e.target.checked)}
                  required
                />
                <span>
                  {t("civic.register.termsLead")}{" "}
                  <Link to="/regulamin" className="font-medium text-[var(--color-primary)] hover:underline">
                    {t("civic.register.termsLink")}
                  </Link>{" "}
                  {t("civic.register.and")}{" "}
                  <Link to="/polityka-prywatnosci" className="font-medium text-[var(--color-primary)] hover:underline">
                    {t("civic.register.privacyLink")}
                  </Link>
                  .
                </span>
              </label>

              <SubmitRow pending={pending} label={t("civic.register.next")} error={error} />

              <p className="text-center text-xs text-[var(--color-muted-foreground)]">
                {t("civic.register.haveAccount")}{" "}
                <Link to="/login" className="font-medium text-[var(--color-primary)] hover:underline">
                  {t("civic.register.signIn")}
                </Link>
              </p>
            </form>
          ) : null}

          {step === 2 ? (
            <form
              className="space-y-4"
              onSubmit={(event) => {
                event.preventDefault();
                setError(null);
                step2.mutate();
              }}
            >
              <Field id="reg-woj" label={t("civic.register.voivodeship")}>
                <select
                  id="reg-woj"
                  value={voivodeshipCode || ""}
                  required
                  onChange={(e) => {
                    setVoivodeshipCode(Number(e.target.value));
                    setDistrictCode(0);
                    setCommuneCode(0);
                    setCityCode(0);
                  }}
                  className="h-10 w-full rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm"
                >
                  <option value="">{t("civic.register.chooseVoivodeship")}</option>
                  {VOIVODESHIPS.map((v) => (
                    <option key={v.code} value={v.code}>
                      {v.name}
                    </option>
                  ))}
                </select>
              </Field>

              <Field id="reg-powiat" label={t("civic.register.district")}>
                <select
                  id="reg-powiat"
                  value={districtCode || ""}
                  required
                  disabled={!voivodeshipCode}
                  onChange={(e) => {
                    setDistrictCode(Number(e.target.value));
                    setCommuneCode(0);
                    setCityCode(0);
                  }}
                  className="h-10 w-full rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm disabled:opacity-60"
                >
                  <option value="">{t("civic.register.chooseDistrict")}</option>
                  {powiaty.map((d) => (
                    <option key={d.code} value={d.code}>
                      {d.name}
                    </option>
                  ))}
                </select>
              </Field>

              <Field id="reg-gmina" label={t("civic.register.commune")}>
                <select
                  id="reg-gmina"
                  value={communeCode || ""}
                  disabled={!selectedDistrictName || communes.isLoading}
                  onChange={(e) => {
                    setCommuneCode(Number(e.target.value));
                    setCityCode(0);
                  }}
                  className="h-10 w-full rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm disabled:opacity-60"
                >
                  <option value="">
                    {communes.isLoading ? t("civic.register.loadingCommunes") : t("civic.register.chooseCommune")}
                  </option>
                  {communes.data?.map((c) => (
                    <option key={c.code} value={c.code}>
                      {c.name}
                    </option>
                  ))}
                </select>
              </Field>

              {communeCode > 0 ? (
                <Field id="reg-miasto" label={t("civic.register.city")}>
                  <select
                    id="reg-miasto"
                    value={effectiveCityCode || ""}
                    disabled={cities.isLoading || singleCity !== null}
                    onChange={(e) => setCityCode(Number(e.target.value))}
                    className="h-10 w-full rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm disabled:opacity-60"
                  >
                    {singleCity === null ? (
                      <option value="">
                        {cities.isLoading ? t("civic.register.loadingCities") : t("civic.register.chooseCity")}
                      </option>
                    ) : null}
                    {cities.data?.map((c) => (
                      <option key={c.code} value={c.code}>
                        {c.name}
                      </option>
                    ))}
                  </select>
                </Field>
              ) : null}

              <SubmitRow pending={pending} label={t("civic.register.next")} error={error} />
            </form>
          ) : null}

          {step === 3 ? (
            <form
              className="space-y-4"
              onSubmit={(event) => {
                event.preventDefault();
                setError(null);
                step3.mutate();
              }}
            >
              <Field id="reg-username" label={t("civic.register.username")}>
                <Input
                  id="reg-username"
                  value={userName}
                  onChange={(e) => setUserName(e.target.value)}
                  autoComplete="username"
                  minLength={3}
                  maxLength={30}
                  pattern="[A-Za-z0-9._-]+"
                  required
                  className="h-10"
                />
                <p className="mt-1 text-xs text-[var(--color-muted-foreground)]">
                  {t("civic.register.usernameHint")}
                </p>
              </Field>
              <div className="grid gap-4 sm:grid-cols-2">
                <Field id="reg-first" label={t("civic.register.firstName")}>
                  <Input
                    id="reg-first"
                    value={firstName}
                    onChange={(e) => setFirstName(e.target.value)}
                    autoComplete="given-name"
                    required
                    className="h-10"
                  />
                </Field>
                <Field id="reg-last" label={t("civic.register.lastName")}>
                  <Input
                    id="reg-last"
                    value={lastName}
                    onChange={(e) => setLastName(e.target.value)}
                    autoComplete="family-name"
                    required
                    className="h-10"
                  />
                </Field>
              </div>
              <Field id="reg-phone-2" label={t("civic.register.phone")}>
                <Input
                  id="reg-phone-2"
                  type="tel"
                  value={phone}
                  onChange={(e) => setPhone(e.target.value)}
                  autoComplete="tel"
                  className="h-10"
                />
              </Field>

              <SubmitRow pending={pending} label={t("civic.register.finish")} error={error} />
            </form>
          ) : null}
        </CardContent>
      </Card>
    </div>
  );
}

function Field({
  id,
  label,
  children,
}: {
  id: string;
  label: string;
  children: React.ReactNode;
}) {
  return (
    <div>
      <Label
        htmlFor={id}
        className="mb-1.5 block text-xs font-semibold uppercase tracking-wider text-[var(--color-muted-foreground)]"
      >
        {label}
      </Label>
      {children}
    </div>
  );
}

function SubmitRow({
  pending,
  label,
  error,
}: {
  pending: boolean;
  label: string;
  error: string | null;
}) {
  return (
    <div className="space-y-3 pt-2">
      {error ? (
        <p role="alert" className="text-xs text-[var(--color-destructive)]">
          {error}
        </p>
      ) : null}
      <Button type="submit" className="w-full" disabled={pending}>
        {pending ? (
          <Loader2 className="size-4 animate-spin" aria-hidden />
        ) : (
          <ArrowRight className="size-4" aria-hidden />
        )}
        {label}
      </Button>
    </div>
  );
}
