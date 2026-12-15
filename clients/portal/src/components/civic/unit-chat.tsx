import { useEffect, useRef, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { HubConnectionBuilder, type HubConnection } from "@microsoft/signalr";
import { Loader2, MessageSquare, Send } from "lucide-react";
import {
  getChatMessages,
  postChatMessage,
  type ChatMessageDto,
  type ChatRoomKind,
} from "@/api/civic";
import { useAuth } from "@/auth/use-auth";
import { env } from "@/env";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { t } from "@/locales/pl";

const MAX_CHARS = 255;
const MAX_BYTES = 255;

function byteLength(value: string): number {
  return new TextEncoder().encode(value).length;
}

function mergeMessage(current: ChatMessageDto[], next: ChatMessageDto): ChatMessageDto[] {
  if (current.some((m) => m.id === next.id)) return current;
  return [...current, next].slice(-10);
}

/**
 * Live chat for one TERC/electoral unit. Messages are read through the API and
 * then kept live over SignalR; posting goes through the authenticated HTTP
 * endpoint so validation and the anti-spam cooldown stay server-side. Nothing
 * is persisted - the server keeps the last ten messages in memory.
 */
export function UnitChat({
  kind,
  id,
  title,
}: {
  kind: ChatRoomKind;
  id: string;
  title: string;
}) {
  const { isAuthenticated, user } = useAuth();
  const [messages, setMessages] = useState<ChatMessageDto[]>([]);
  const [text, setText] = useState("");
  const [sending, setSending] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [cooldown, setCooldown] = useState(0);
  const [live, setLive] = useState(false);
  const connectionRef = useRef<HubConnection | null>(null);

  const room = useQuery({
    // The payload carries `canPost`, which depends on who is signed in, so the
    // viewer identity belongs in the key - otherwise an anonymous read would
    // keep serving `canPost: false` after sign-in.
    queryKey: ["civic", "chat", kind, id, user?.id ?? "anonymous"],
    queryFn: () => getChatMessages(kind, id),
    enabled: Boolean(id),
    staleTime: 15_000,
  });

  const roomKey = room.data?.roomKey;
  const canPost = room.data?.canPost ?? false;

  // Seed the transcript from the fetch once it lands. Live messages arrive
  // afterwards through the hub and are merged in by id. The seed key also
  // varies with the viewer, so a refetch after sign-in reseeds instead of
  // keeping the anonymous snapshot.
  const [seededKey, setSeededKey] = useState<string | null>(null);
  const seedKey = room.data ? `${room.data.roomKey}:${user?.id ?? "anonymous"}` : null;
  if (room.data && seedKey && seededKey !== seedKey) {
    setSeededKey(seedKey);
    setMessages(room.data.messages);
  }

  useEffect(() => {
    if (!roomKey) return;
    const connection = new HubConnectionBuilder()
      .withUrl(`${env.apiBase}/api/v1/civic/realtime/chat`)
      .withAutomaticReconnect()
      .build();

    connectionRef.current = connection;

    connection.on("ChatMessageReceived", (message: ChatMessageDto) => {
      setMessages((current) => mergeMessage(current, message));
      // Another author posting clears the local countdown, mirroring the
      // server rule that only back-to-back messages from the same author wait.
      if (message.authorId !== user?.id) {
        setCooldown(0);
      }
    });

    let cancelled = false;
    void connection
      .start()
      .then(() => connection.invoke("JoinRoom", roomKey))
      .then(() => {
        if (!cancelled) setLive(true);
      })
      .catch(() => {
        if (!cancelled) setLive(false);
      });

    return () => {
      cancelled = true;
      connectionRef.current = null;
      void connection.stop();
    };
  }, [roomKey, user?.id]);

  useEffect(() => {
    if (cooldown <= 0) return;
    const timer = window.setInterval(() => {
      setCooldown((value) => Math.max(0, value - 1));
    }, 1000);
    return () => window.clearInterval(timer);
  }, [cooldown]);

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    const value = text.trim();
    if (!value || sending || cooldown > 0) return;
    if (byteLength(value) > MAX_BYTES) {
      setError(t("civic.chat.tooLong"));
      return;
    }

    setSending(true);
    setError(null);
    try {
      const result = await postChatMessage(kind, id, value);
      if (result.accepted && result.message) {
        setMessages((current) => mergeMessage(current, result.message as ChatMessageDto));
        setText("");
        setCooldown(0);
      } else {
        setCooldown(Math.max(1, result.retryAfterSeconds));
      }
    } catch {
      setError(t("civic.chat.postError"));
    } finally {
      setSending(false);
    }
  };

  const remaining = MAX_CHARS - text.length;
  const tooManyBytes = byteLength(text) > MAX_BYTES;

  return (
    <section className="rounded-xl border border-[var(--color-border)] bg-[var(--color-card)]">
      <header className="flex flex-wrap items-center justify-between gap-2 border-b border-[var(--color-border)] px-4 py-3">
        <div className="flex items-center gap-2">
          <MessageSquare className="size-4 text-[var(--color-muted-foreground)]" aria-hidden />
          <h2 className="font-display text-sm font-semibold">{t("civic.chat.title", { name: title })}</h2>
        </div>
        <span
          className="flex items-center gap-1.5 text-xs text-[var(--color-muted-foreground)]"
          aria-live="polite"
        >
          <span
            className={`size-1.5 rounded-full ${live ? "bg-[var(--color-success,green)]" : "bg-[var(--color-muted-foreground)]"}`}
            aria-hidden
          />
          {live ? t("civic.chat.live") : t("civic.chat.connecting")}
        </span>
      </header>

      <div className="max-h-96 space-y-3 overflow-y-auto px-4 py-4">
        {room.isLoading ? (
          <p className="flex items-center gap-2 text-sm text-[var(--color-muted-foreground)]">
            <Loader2 className="size-4 animate-spin" aria-hidden />
            {t("civic.chat.loading")}
          </p>
        ) : messages.length ? (
          messages.map((message) => {
            const own = message.authorId === user?.id;
            return (
              <div key={message.id} className={own ? "text-right" : "text-left"}>
                <p className="text-xs text-[var(--color-muted-foreground)]">
                  {own ? t("civic.chat.you") : message.authorName} ·{" "}
                  {new Intl.DateTimeFormat("pl-PL", {
                    hour: "2-digit",
                    minute: "2-digit",
                  }).format(new Date(message.sentAtUtc))}
                </p>
                <p
                  className={`mt-0.5 inline-block max-w-[85%] whitespace-pre-wrap break-words rounded-lg px-3 py-2 text-sm ${
                    own
                      ? "bg-[var(--color-primary)] text-[var(--color-primary-foreground)]"
                      : "bg-[var(--color-muted)]"
                  }`}
                >
                  {message.text}
                </p>
              </div>
            );
          })
        ) : (
          <p className="text-sm text-[var(--color-muted-foreground)]">{t("civic.chat.empty")}</p>
        )}
      </div>

      <div className="border-t border-[var(--color-border)] px-4 py-3">
        {isAuthenticated ? (
          canPost ? (
            <form onSubmit={submit} className="flex flex-col gap-2">
              <div className="flex gap-2">
                <Input
                  value={text}
                  onChange={(event) => setText(event.target.value)}
                  maxLength={MAX_CHARS}
                  placeholder={t("civic.chat.placeholder")}
                  aria-label={t("civic.chat.placeholder")}
                  className="h-10"
                />
                <Button
                  type="submit"
                  size="sm"
                  className="h-10"
                  disabled={sending || cooldown > 0 || !text.trim() || tooManyBytes}
                >
                  {sending ? (
                    <Loader2 className="size-4 animate-spin" aria-hidden />
                  ) : (
                    <Send className="size-4" aria-hidden />
                  )}
                  {cooldown > 0 ? t("civic.chat.wait", { seconds: cooldown }) : t("civic.chat.send")}
                </Button>
              </div>
              <p className="text-xs text-[var(--color-muted-foreground)]">
                {tooManyBytes ? t("civic.chat.tooLong") : t("civic.chat.counter", { remaining })}
              </p>
            </form>
          ) : (
            <p className="text-xs text-[var(--color-muted-foreground)]">{t("civic.chat.readOnly")}</p>
          )
        ) : (
          <p className="text-xs text-[var(--color-muted-foreground)]">{t("civic.chat.signInToPost")}</p>
        )}
        {error ? (
          <p role="alert" className="mt-2 text-xs text-[var(--color-destructive)]">
            {error}
          </p>
        ) : null}
      </div>
    </section>
  );
}
