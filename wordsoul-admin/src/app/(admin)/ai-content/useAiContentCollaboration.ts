'use client';

import { useCallback, useEffect, useRef, useState } from 'react';
import { HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';
import { authApi, BASE_URL, endpoints, getAdminAccessToken } from '@/services/api';

export type CollaborationSnapshot = {
  recordId: string;
  collaborationAvailable: boolean;
  canEdit: boolean;
  isLeaseOwner: boolean;
  leaseToken?: string;
  editorUserId?: number;
  editorDisplayName?: string;
  issuedAtUtc?: string;
  expiresAtUtc?: string;
  warningCode?: string;
};

type PresenceMode = 'connecting' | 'live' | 'polling';

function hubUrl() {
  const url = new URL(BASE_URL, window.location.origin);
  url.pathname = url.pathname.replace(/\/api\/?$/, '');
  url.search = '';
  url.hash = '';
  return `${url.toString().replace(/\/$/, '')}/hubs/ai-content-collaboration`;
}

export function useAiContentCollaboration(recordId?: string, canAcquire = true) {
  const [snapshot, setSnapshot] = useState<CollaborationSnapshot>();
  const [mode, setMode] = useState<PresenceMode>('connecting');
  const [loading, setLoading] = useState(false);
  const snapshotRef = useRef<CollaborationSnapshot | undefined>(undefined);
  const activeRecordIdRef = useRef(recordId);
  const leaseEpochRef = useRef(0);
  const acquireInFlightRef = useRef<{
    recordId: string;
    promise: Promise<CollaborationSnapshot | undefined>;
  } | undefined>(undefined);

  useEffect(() => {
    activeRecordIdRef.current = recordId;
  }, [recordId]);

  const applySnapshot = useCallback((next?: CollaborationSnapshot) => {
    if (next && next.recordId !== activeRecordIdRef.current) {
      if (next.leaseToken) {
        void authApi.post(endpoints.aiContentReleaseLease(next.recordId), { leaseToken: next.leaseToken })
          .catch(() => undefined);
      }
      return;
    }
    const current = snapshotRef.current;
    const normalized = next && !next.collaborationAvailable && current?.recordId === next.recordId && current.leaseToken
      ? { ...next, leaseToken: current.leaseToken }
      : next;
    snapshotRef.current = normalized;
    setSnapshot(normalized);
  }, []);

  const load = useCallback(async (id = recordId) => {
    if (!id) return undefined;
    const leaseEpoch = leaseEpochRef.current;
    const leaseToken = snapshotRef.current?.recordId === id ? snapshotRef.current.leaseToken : undefined;
    const { data } = await authApi.get<CollaborationSnapshot>(endpoints.aiContentCollaboration(id), {
      headers: leaseToken ? { 'X-Edit-Lease-Token': leaseToken } : undefined,
    });
    if (leaseEpoch === leaseEpochRef.current) applySnapshot(data);
    return data;
  }, [applySnapshot, recordId]);

  const acquire = useCallback((id = recordId): Promise<CollaborationSnapshot | undefined> => {
    if (!id) return Promise.resolve(undefined);
    if (acquireInFlightRef.current?.recordId === id) return acquireInFlightRef.current.promise;
    const operation = (async () => {
      setLoading(true);
      const requestEpoch = ++leaseEpochRef.current;
      try {
        const leaseToken = snapshotRef.current?.recordId === id ? snapshotRef.current.leaseToken : undefined;
        const { data } = await authApi.post<CollaborationSnapshot>(
          endpoints.aiContentAcquireLease(id),
          { leaseToken },
        );
        if (requestEpoch === leaseEpochRef.current) {
          leaseEpochRef.current++;
          applySnapshot(data);
        } else if (data.leaseToken) {
          await authApi.post(endpoints.aiContentReleaseLease(data.recordId), {
            leaseToken: data.leaseToken,
          }).catch(() => undefined);
        }
        return data;
      } catch (error) {
        await load(id).catch(() => undefined);
        throw error;
      } finally {
        setLoading(false);
      }
    })();
    acquireInFlightRef.current = { recordId: id, promise: operation };
    void operation.finally(() => {
      if (acquireInFlightRef.current?.promise === operation) acquireInFlightRef.current = undefined;
    }).catch(() => undefined);
    return operation;
  }, [applySnapshot, load, recordId]);

  const release = useCallback(async (id = recordId, leaseToken = snapshotRef.current?.leaseToken) => {
    if (!id || !leaseToken) return;
    try {
      await authApi.post(endpoints.aiContentReleaseLease(id), { leaseToken });
      if (snapshotRef.current?.recordId === id) await load(id);
    } catch {
      // Lease expiry is the server-side safety net when navigation happens offline.
    }
  }, [load, recordId]);

  const forceRelease = useCallback(async (reason: string) => {
    if (!recordId) return undefined;
    const { data } = await authApi.post<CollaborationSnapshot>(
      endpoints.aiContentForceReleaseLease(recordId),
      { reason },
    );
    applySnapshot(data);
    return data;
  }, [applySnapshot, recordId]);

  useEffect(() => {
    if (!recordId) return;

    let disposed = false;
    let pollTimer: ReturnType<typeof setInterval> | undefined;
    let reconnectTimer: ReturnType<typeof setTimeout> | undefined;
    const connection = new HubConnectionBuilder()
      .withUrl(hubUrl(), { accessTokenFactory: () => getAdminAccessToken() ?? '' })
      .withAutomaticReconnect([0, 2_000, 5_000, 15_000, 30_000])
      .configureLogging(LogLevel.Warning)
      .build();

    const refreshPresence = (changed?: CollaborationSnapshot | { recordId?: string }) => {
      if (!changed?.recordId || changed.recordId === recordId) void load(recordId).catch(() => undefined);
    };

    const startPolling = () => {
      if (disposed || pollTimer) return;
      setMode('polling');
      pollTimer = setInterval(() => void load(recordId).catch(() => undefined), 15_000);
    };

    connection.on('AiContentPresenceChanged', refreshPresence);
    connection.onreconnecting(() => startPolling());
    connection.onreconnected(async () => {
      if (pollTimer) clearInterval(pollTimer);
      pollTimer = undefined;
      setMode('live');
      try {
        await connection.invoke('WatchRecord', recordId);
      } catch {
        startPolling();
        await connection.stop().catch(() => undefined);
        if (!disposed) reconnectTimer = setTimeout(() => void connect(), 15_000);
        return;
      }
      await load(recordId).catch(() => undefined);
    });
    connection.onclose(() => startPolling());

    const connect = async () => {
      try {
        if (connection.state !== HubConnectionState.Disconnected) return;
        await connection.start();
        if (disposed) return;
        await connection.invoke('WatchRecord', recordId);
        if (pollTimer) clearInterval(pollTimer);
        pollTimer = undefined;
        setMode('live');
      } catch {
        startPolling();
        if (connection.state !== HubConnectionState.Disconnected) {
          await connection.stop().catch(() => undefined);
        }
        if (!disposed) reconnectTimer = setTimeout(() => void connect(), 15_000);
      }
    };
    const startTimer = setTimeout(() => {
      setMode('connecting');
      if (canAcquire) void acquire(recordId).catch(() => undefined);
      else void load(recordId).catch(() => undefined);
      void connect();
    }, 0);

    return () => {
      disposed = true;
      clearTimeout(startTimer);
      if (reconnectTimer) clearTimeout(reconnectTimer);
      if (pollTimer) clearInterval(pollTimer);
      const leaseToken = snapshotRef.current?.recordId === recordId ? snapshotRef.current.leaseToken : undefined;
      if (leaseToken) {
        const accessToken = getAdminAccessToken();
        void fetch(`${BASE_URL.replace(/\/$/, '')}${endpoints.aiContentReleaseLease(recordId)}`, {
          method: 'POST',
          keepalive: true,
          headers: {
            'Content-Type': 'application/json',
            ...(accessToken ? { Authorization: `Bearer ${accessToken}` } : {}),
          },
          body: JSON.stringify({ leaseToken }),
        }).catch(() => undefined);
      }
      if (connection.state !== HubConnectionState.Disconnected) {
        void connection.invoke('UnwatchRecord', recordId).catch(() => undefined).finally(() => connection.stop());
      }
    };
  }, [acquire, applySnapshot, canAcquire, load, recordId]);

  useEffect(() => {
    if (!recordId || !snapshot?.isLeaseOwner || !snapshot.leaseToken) return;
    const leaseToken = snapshot.leaseToken;
    const timer = setInterval(async () => {
      try {
        const { data } = await authApi.post<CollaborationSnapshot>(
          endpoints.aiContentHeartbeatLease(recordId),
          { leaseToken },
        );
        applySnapshot(data);
      } catch {
        const latest = await load(recordId).catch(() => undefined);
        if (canAcquire && latest?.canEdit && !latest.isLeaseOwner) {
          await acquire(recordId).catch(() => undefined);
        }
      }
    }, 60_000);
    return () => clearInterval(timer);
  }, [acquire, applySnapshot, canAcquire, load, recordId, snapshot?.isLeaseOwner, snapshot?.leaseToken]);

  useEffect(() => {
    if (!recordId || snapshot?.collaborationAvailable !== false) return;
    const recover = async () => {
      const latest = await load(recordId).catch(() => undefined);
      if (canAcquire && latest?.collaborationAvailable && latest.canEdit && !latest.isLeaseOwner) {
        await acquire(recordId).catch(() => undefined);
      }
    };
    const timer = setInterval(() => void recover(), 15_000);
    return () => clearInterval(timer);
  }, [acquire, canAcquire, load, recordId, snapshot?.collaborationAvailable]);

  const currentSnapshot = snapshot?.recordId === recordId ? snapshot : undefined;
  return { snapshot: currentSnapshot, mode, loading, load, acquire, release, forceRelease };
}
