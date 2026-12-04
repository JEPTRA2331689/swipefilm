"use client";

import { useEffect, useRef, useState } from "react";
import * as signalR from "@microsoft/signalr";
import { actionError } from "@/lib/api";
import { toast } from "@/shared/ui/Toaster";
import {
  getSessionMatches,
  getSessionState,
  isSessionPreview,
  type SessionMatchResult,
  type SessionState,
} from "./api";

interface SwipeProgressEvent {
  memberId: string;
  count: number;
}

interface MemberLeftEvent {
  state: SessionState;
  leftUserId: string;
  newHostUserId: string | null;
}

interface UseSessionHubResult {
  connected: boolean;
  state: SessionState | null;
  matches: SessionMatchResult[] | null;
  swipeProgress: Record<string, number>;
}

// ✅ Même origine que le backend (voir Program.cs — MapHub("/hubs/session")
// servi par le même serveur que l'API) — un chemin relatif suffit, le cookie
// de session HttpOnly part avec la requête de negotiate comme n'importe quel
// autre appel same-origin.
export function useSessionHub(
  code: string | null,
  onStateChange?: (state: SessionState) => void,
  currentState?: SessionState | null,
): UseSessionHubResult {
  const [connected, setConnected] = useState(false);
  const [state, setState] = useState<SessionState | null>(null);
  const [matches, setMatches] = useState<SessionMatchResult[] | null>(null);
  const [swipeProgress, setSwipeProgress] = useState<Record<string, number>>(
    {},
  );
  const stateRef = useRef<SessionState | null>(null);
  stateRef.current = currentState ?? state;
  const onStateChangeRef = useRef(onStateChange);
  onStateChangeRef.current = onStateChange;

  useEffect(() => {
    if (!code) return;

    const connection = new signalR.HubConnectionBuilder()
      .withUrl("/hubs/session", { withCredentials: true })
      .withAutomaticReconnect()
      .build();

    connection.on("MemberJoined", (next: SessionState) => {
      setState(next);
      onStateChangeRef.current?.(next);
    });
    connection.on("PhaseChanged", (next: SessionState) => {
      setState(next);
      onStateChangeRef.current?.(next);
    });
    connection.on("MemberLeft", (evt: MemberLeftEvent) => {
      const left = stateRef.current?.members.find(
        (m) => m.userId === evt.leftUserId,
      );
      const newHost = evt.newHostUserId
        ? evt.state.members.find((m) => m.userId === evt.newHostUserId)
        : null;
      if (newHost)
        toast.success(
          `${left?.displayName ?? "L'hôte"} a quitté la session. ${newHost.displayName} devient l'hôte.`,
        );
      else if (left) toast.success(`${left.displayName} a quitté la session.`);
      setState(evt.state);
      onStateChangeRef.current?.(evt.state);
    });
    connection.on("SwipeProgress", (evt: SwipeProgressEvent) => {
      setSwipeProgress((prev) => ({ ...prev, [evt.memberId]: evt.count }));
    });
    connection.on("MatchesRevealed", (results: SessionMatchResult[]) => {
      setMatches(results);
    });

    // ✅ Après une reconnexion (écran verrouillé, réseau coupé), la nouvelle
    // connexion n'appartient plus au groupe : on le rejoint à nouveau puis on
    // recharge l'état pour rattraper les événements manqués entre-temps.
    connection.onreconnecting(() => setConnected(false));
    connection.onreconnected(async () => {
      setConnected(true);
      try {
        await connection.invoke("JoinGroup", code);
        const next = await getSessionState(code);
        if (isSessionPreview(next)) return;
        setState(next);
        onStateChangeRef.current?.(next);
        if (next.status === 1) setMatches(await getSessionMatches(code));
      } catch (err) {
        toast.error(
          actionError(err, "La session n'a pas pu être resynchronisée."),
        );
      }
    });
    connection.onclose(() => setConnected(false));

    connection
      .start()
      .then(() => {
        setConnected(true);
        return connection.invoke("JoinGroup", code);
      })
      .catch(() => setConnected(false));

    return () => {
      connection.stop();
      setConnected(false);
    };
  }, [code]);

  return { connected, state, matches, swipeProgress };
}
