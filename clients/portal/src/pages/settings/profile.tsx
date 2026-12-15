import { useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Camera, Fingerprint, UserCircle2 } from "lucide-react";
import { toast } from "sonner";
import { useAuth } from "@/auth/use-auth";
import { getMyProfileWithETag, setProfileImage, updateMyProfile } from "@/api/identity";
import type { UserDto } from "@/api/identity";
import { ApiRequestError } from "@/lib/api-client";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { ImageInput } from "@/components/file/image-input";
import { AddressChangePanel } from "@/components/civic/address-change-panel";
import { PointsPanel } from "@/components/civic/points-panel";
import { SettingsSection } from "@/pages/settings/settings-layout";
import { t } from "@/locales/pl";

const PROFILE_KEY = ["identity", "me"] as const;

export function ProfileSettings() {
  const { user } = useAuth();
  const queryClient = useQueryClient();

  const profileQuery = useQuery({
    queryKey: PROFILE_KEY,
    queryFn: getMyProfileWithETag,
  });

  const profile = profileQuery.data?.profile;
  const loading = profileQuery.isLoading;

  // The version this form is editing against, captured when the form is seeded. Deliberately its
  // own state and not `profileQuery.data`: a background refetch would otherwise move it to a
  // version the user never saw, and the save would carry an If-Match that matches whatever someone
  // else just wrote — silently overwriting it, which is exactly what the ETag exists to prevent. It
  // moves only on a deliberate step: a successful save, or the user being told about a conflict.
  const [editingVersion, setEditingVersion] = useState<{
    profile: UserDto;
    etag: string | null;
  } | null>(null);
  const [firstName, setFirstName] = useState("");
  const [lastName, setLastName] = useState("");
  const [phone, setPhone] = useState("");

  // Seed the form from the fetched profile exactly once. The JWT-derived
  // `user` provides an immediate non-empty paint; the authoritative profile
  // then seeds and locks. Seeding once means a later background refetch
  // can't clobber edits the user has already made. Both steps adjust state
  // during render (guarded so each fires once per input change) rather than
  // in an effect.
  const [seeded, setSeeded] = useState(false);
  const [prefilledFrom, setPrefilledFrom] = useState<typeof user | null>(null);
  if (!seeded && profileQuery.data) {
    const { profile: seededProfile } = profileQuery.data;
    setFirstName(seededProfile.firstName ?? "");
    setLastName(seededProfile.lastName ?? "");
    setPhone(seededProfile.phoneNumber ?? "");
    setEditingVersion(profileQuery.data);
    setSeeded(true);
  } else if (!seeded && user && loading && prefilledFrom !== user) {
    setPrefilledFrom(user);
    setFirstName(user.name?.split(" ")[0] ?? "");
    setLastName(user.name?.split(" ").slice(1).join(" ") ?? "");
  }

  // A clean form has nothing to lose, so it follows a refetch: both the version it edits against
  // and the values on screen move together, which keeps the user looking at what the tag says.
  // Without this, a write the form did not make (the topbar language switch rotates the stamp too)
  // strands it on a spent tag, and the next save 412s against the user's own change. A dirty form
  // keeps its version, so a genuine concurrent edit still surfaces as a conflict. Adjusted during
  // render; adopting `next` makes `next === editingVersion`, so it settles in one pass.
  const nextVersion = profileQuery.data;
  if (seeded && editingVersion && nextVersion && nextVersion !== editingVersion) {
    const clean =
      (editingVersion.profile.firstName ?? "") === firstName &&
      (editingVersion.profile.lastName ?? "") === lastName &&
      (editingVersion.profile.phoneNumber ?? "") === phone;
    if (clean) {
      setEditingVersion(nextVersion);
      setFirstName(nextVersion.profile.firstName ?? "");
      setLastName(nextVersion.profile.lastName ?? "");
      setPhone(nextVersion.profile.phoneNumber ?? "");
    }
  }

  // Re-reads the profile and adopts it as the version the form edits against, so the next save
  // carries a tag the server will accept.
  const adoptCurrentVersion = async () => {
    const fresh = await queryClient.fetchQuery({
      queryKey: PROFILE_KEY,
      queryFn: getMyProfileWithETag,
      // Must reach the network. The client's default staleTime would hand back the cached copy,
      // and the cached copy carries the very tag the server just rejected.
      staleTime: 0,
    });
    setEditingVersion(fresh);
    return fresh;
  };

  const saveMutation = useMutation({
    mutationFn: updateMyProfile,
    onSuccess: async () => {
      toast.success(t("settings.profile.toastSaved"));
      // The save moved the profile on, so the tag the form holds is spent: adopt the new one or
      // a second save in the same sitting would 412 against the user's own write. Awaited rather
      // than fire-and-forget: isPending has to stay true until the new tag is in hand, or the
      // button re-enables over a spent one and a quick second click 412s against the user's own
      // save. It also keeps a failed refetch from becoming an unhandled rejection that would
      // strand the form on a tag the server has already rejected.
      await adoptCurrentVersion();
    },
    onError: async (err: unknown) => {
      // 412 means someone else wrote the profile after this form was seeded. Do NOT resend: the
      // only body available is the one typed against the old values, and pushing it through
      // against a fresh tag performs the overwrite the 412 just prevented. Keep the user's
      // edits on screen, adopt the current version, and let them decide whether to save again.
      if (err instanceof ApiRequestError && err.status === 412) {
        await adoptCurrentVersion();
        toast.warning(t("settings.profile.conflict"), { description: t("settings.profile.conflictDetail") });
        return;
      }

      const message =
        err instanceof ApiRequestError
          ? err.problem?.detail ?? err.problem?.title ?? err.message
          : t("settings.profile.saveError");
      toast.error(t("settings.profile.toastSaveFail"), { description: message });
    },
  });

  const onSubmit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const editing = editingVersion;
    if (!editing) return;
    // Everything the save needs travels through mutate(), never through state the callbacks
    // close over: the values that go out must be the ones on screen when the button was pressed.
    saveMutation.mutate({
      profile: editing.profile,
      expectedETag: editing.etag,
      firstName: firstName.trim() || null,
      lastName: lastName.trim() || null,
      phoneNumber: phone.trim() || null,
      // The language is the topbar switcher's to change; this form keeps the one it was seeded with.
      locale: null,
    });
  };

  const onReset = () => {
    if (profile) {
      setFirstName(profile.firstName ?? "");
      setLastName(profile.lastName ?? "");
      setPhone(profile.phoneNumber ?? "");
    }
  };

  const saving = saveMutation.isPending;
  const dirty =
    (profile?.firstName ?? "") !== firstName ||
    (profile?.lastName ?? "") !== lastName ||
    (profile?.phoneNumber ?? "") !== phone;
  // A save carries the unedited fields and the version tag off the profile read, so until that
  // read lands there is nothing to save against. Disabled rather than silently doing nothing.
  const canSave = profileQuery.isSuccess;

  const imageMutation = useMutation({
    mutationFn: (url: string | null) => setProfileImage(url),
    onSuccess: async () => {
      toast.success(t("settings.profile.imageUpdated"));
      // The avatar URL is one of the fields the profile version hashes, so setting the image moves
      // the tag and the one this form is holding is spent. Adopting the new version (which
      // also refreshes the cache, so the topbar avatar still updates) keeps the next save from
      // answering 412 and telling the user someone else edited their profile.
      await adoptCurrentVersion();
    },
    onError: (e: unknown) => {
      const message =
        e instanceof ApiRequestError
          ? (e.problem?.detail ?? e.problem?.title ?? e.message)
          : t("settings.profile.imageUpdateError");
      toast.error(message);
    },
  });

  return (
    <form onSubmit={onSubmit} className="space-y-5 ">
      {profileQuery.isError && (
        <div
          role="alert"
          className="flex items-start gap-2 rounded-lg border border-[oklch(from_var(--color-destructive)_l_c_h_/_0.30)] bg-[oklch(from_var(--color-destructive)_l_c_h_/_0.06)] px-3 py-2 text-sm text-[var(--color-destructive)]"
        >
          <span>{t("settings.profile.loadError")}</span>
        </div>
      )}
      <SettingsSection
        title={t("settings.profile.photo.title")}
        icon={Camera}
        description={t("settings.profile.photo.description")}
      >
        <ImageInput
          value={profile?.imageUrl ?? ""}
          onChange={(next) => imageMutation.mutate(next.length > 0 ? next : null)}
          ownerType="User"
          ownerId={profile?.id ?? null}
          shape="circle"
        />
      </SettingsSection>

      <SettingsSection
        title={t("settings.profile.identity.title")}
        icon={UserCircle2}
        description={t("settings.profile.identity.description")}
        footer={
          <div className="flex items-center justify-end gap-2">
            <Button
              type="button"
              variant="ghost"
              onClick={onReset}
              disabled={saving || !dirty || !canSave}
              size="sm"
            >
              {t("settings.profile.reset")}
            </Button>
            <Button type="submit" disabled={saving || !dirty || !canSave} size="sm">
              {saving ? t("settings.profile.saving") : t("settings.profile.save")}
            </Button>
          </div>
        }
      >
        <div className="grid gap-5 sm:grid-cols-2">
          <Field id="first-name" label={t("settings.profile.field.firstName")}>
            <Input
              id="first-name"
              value={firstName}
              onChange={(e) => setFirstName(e.target.value)}
              autoComplete="given-name"
              disabled={loading}
              className="h-10 text-sm"
            />
          </Field>
          <Field id="last-name" label={t("settings.profile.field.lastName")}>
            <Input
              id="last-name"
              value={lastName}
              onChange={(e) => setLastName(e.target.value)}
              autoComplete="family-name"
              disabled={loading}
              className="h-10 text-sm"
            />
          </Field>
          <Field id="email" label={t("settings.profile.field.email")}>
            <Input
              id="email"
              type="email"
              value={profile?.email ?? user?.email ?? ""}
              readOnly
              disabled
              className="h-10 cursor-not-allowed bg-[var(--color-muted)] text-sm"
            />
            <p className="mt-1 text-xs text-[var(--color-muted-foreground)]">
              {t("settings.profile.emailHint")}
            </p>
          </Field>
          <Field id="phone" label={t("settings.profile.field.phone")}>
            <Input
              id="phone"
              type="tel"
              value={phone}
              onChange={(e) => setPhone(e.target.value)}
              autoComplete="tel"
              placeholder={t("settings.profile.phonePlaceholder")}
              disabled={loading}
              className="h-10 text-sm"
            />
          </Field>
        </div>
      </SettingsSection>

      <AddressChangePanel />

      <PointsPanel />

      <SettingsSection
        title={t("settings.profile.subject.title")}
        icon={Fingerprint}
        description={t("settings.profile.subject.description")}
      >
        <code className="block w-full overflow-x-auto rounded-lg border border-[var(--color-border)] bg-[var(--color-muted)] px-3 py-2 font-mono text-xs">
          {profile?.id ?? user?.id ?? "—"}
        </code>
      </SettingsSection>
    </form>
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
