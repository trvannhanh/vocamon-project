import { spawn } from 'node:child_process';
import { existsSync, mkdirSync, readdirSync, readFileSync, rmSync, statSync, writeFileSync } from 'node:fs';
import os from 'node:os';
import path from 'node:path';

export interface FactoryJobState {
  runId: string;
  command: string;
  running: boolean;
  stage: string;
  percent: number;
  message: string;
  logs: string[];
  error: string | null;
  startedAtUtc: string;
  finishedAtUtc: string | null;
  exitCode: number | null;
}

export interface FactoryRunSummary {
  runId: string;
  status: string;
  requestText: string;
  createdAtUtc?: string;
  updatedAtUtc?: string;
  creatureCount: number;
  creatureNames: string[];
  hasBulkImportJson: boolean;
  isJobRunning: boolean;
}

declare global {
  var __creatureFactoryJobs: Map<string, FactoryJobState> | undefined;
}

function getJobsMap(): Map<string, FactoryJobState> {
  if (!globalThis.__creatureFactoryJobs) {
    globalThis.__creatureFactoryJobs = new Map<string, FactoryJobState>();
  }
  return globalThis.__creatureFactoryJobs;
}

export function getFactoryDir(): string {
  if (process.env.CREATURE_FACTORY_DIR) {
    return path.resolve(/*turbopackIgnore: true*/ process.env.CREATURE_FACTORY_DIR);
  }
  return path.resolve(/*turbopackIgnore: true*/ process.cwd(), '..', 'WordSoulApi', 'tools', 'creature-factory');
}

export function getOutputsDir(): string {
  return path.join(getFactoryDir(), 'outputs');
}

export function getPythonExecutable(): string {
  if (process.env.CREATURE_FACTORY_PYTHON) {
    return process.env.CREATURE_FACTORY_PYTHON;
  }
  const factoryDir = getFactoryDir();
  const winVenv = path.join(factoryDir, '.venv', 'Scripts', 'python.exe');
  if (existsSync(winVenv)) return winVenv;
  const unixVenv = path.join(factoryDir, '.venv', 'bin', 'python');
  if (existsSync(unixVenv)) return unixVenv;
  return 'python';
}

export function validateRunId(runId: string): string {
  if (!/^[A-Za-z0-9_-]{3,80}$/.test(runId)) {
    throw new Error(`Invalid runId: ${runId}`);
  }
  return runId;
}

export function makeRunId(requestText: string): string {
  const now = new Date();
  const pad = (n: number) => String(n).padStart(2, '0');
  const stamp = `${now.getUTCFullYear()}${pad(now.getUTCMonth() + 1)}${pad(now.getUTCDate())}-${pad(now.getUTCHours())}${pad(now.getUTCMinutes())}${pad(now.getUTCSeconds())}`;
  const slug =
    requestText
      .trim()
      .toLowerCase()
      .replace(/[^a-z0-9]+/g, '-')
      .replace(/^-+|-+$/g, '')
      .slice(0, 24) || 'line';
  return `${stamp}-${slug}`;
}

export function getRunDir(runId: string): string {
  const safeId = validateRunId(runId);
  const outputsDir = getOutputsDir();
  const resolved = path.resolve(outputsDir, safeId);
  if (!resolved.startsWith(path.resolve(outputsDir) + path.sep)) {
    throw new Error('Invalid run directory path.');
  }
  return resolved;
}

export function resolveSafeRunFile(runId: string, segments: string[]): string {
  const runDir = getRunDir(runId);
  const resolved = path.resolve(runDir, ...segments);
  if (!resolved.startsWith(runDir + path.sep)) {
    throw new Error('Path traversal rejected.');
  }
  return resolved;
}

export function getJobState(runId: string): FactoryJobState | null {
  return getJobsMap().get(runId) ?? null;
}

export function readRunDetail(runId: string): {
  manifest: Record<string, unknown> | null;
  bulkImport: unknown[] | null;
  job: FactoryJobState | null;
} {
  const runDir = getRunDir(runId);
  const manifestPath = path.join(runDir, 'manifest.json');
  const bulkPath = path.join(runDir, 'bulk-import-pets.json');

  const manifest = existsSync(manifestPath)
    ? (JSON.parse(readFileSync(manifestPath, 'utf-8')) as Record<string, unknown>)
    : null;
  const bulkImport = existsSync(bulkPath)
    ? (JSON.parse(readFileSync(bulkPath, 'utf-8')) as unknown[])
    : null;

  return {
    manifest,
    bulkImport,
    job: getJobState(runId),
  };
}

export function listRuns(): FactoryRunSummary[] {
  const outputsDir = getOutputsDir();
  if (!existsSync(outputsDir)) return [];

  const entries = readdirSync(outputsDir, { withFileTypes: true }).filter(d => d.isDirectory());
  const summaries: FactoryRunSummary[] = [];

  for (const entry of entries) {
    if (!/^[A-Za-z0-9_-]{3,80}$/.test(entry.name)) continue;
    const runDir = path.join(outputsDir, entry.name);
    const manifestPath = path.join(runDir, 'manifest.json');
    const bulkPath = path.join(runDir, 'bulk-import-pets.json');
    const job = getJobState(entry.name);

    let manifest: Record<string, unknown> | null = null;
    if (existsSync(manifestPath)) {
      try {
        manifest = JSON.parse(readFileSync(manifestPath, 'utf-8')) as Record<string, unknown>;
      } catch {
        manifest = null;
      }
    }

    const creatures = Array.isArray(manifest?.creatures)
      ? (manifest.creatures as Array<Record<string, unknown>>)
      : [];

    summaries.push({
      runId: entry.name,
      status: job?.running ? `running:${job.stage}` : String(manifest?.status ?? 'unknown'),
      requestText: String(manifest?.requestText ?? ''),
      createdAtUtc: (manifest?.createdAtUtc as string | undefined) ?? statSync(runDir).birthtime.toISOString(),
      updatedAtUtc: (manifest?.updatedAtUtc as string | undefined) ?? statSync(runDir).mtime.toISOString(),
      creatureCount: creatures.length,
      creatureNames: creatures.map(c => String(c.Name ?? '')).filter(Boolean),
      hasBulkImportJson: existsSync(bulkPath),
      isJobRunning: Boolean(job?.running),
    });
  }

  return summaries.sort((a, b) => (b.updatedAtUtc ?? '').localeCompare(a.updatedAtUtc ?? ''));
}

export function updateRunCreatures(runId: string, creatures: unknown[]): Record<string, unknown> {
  const runDir = getRunDir(runId);
  const manifestPath = path.join(runDir, 'manifest.json');
  if (!existsSync(manifestPath)) {
    throw new Error(`Run '${runId}' not found.`);
  }
  const manifest = JSON.parse(readFileSync(manifestPath, 'utf-8')) as Record<string, unknown>;
  manifest.creatures = creatures;
  manifest.updatedAtUtc = new Date().toISOString();
  if (manifest.status === 'failed') {
    manifest.status = 'data_ready';
    manifest.error = null;
  }
  writeFileSync(manifestPath, JSON.stringify(manifest, null, 2), 'utf-8');
  writeFileSync(path.join(runDir, 'creatures.json'), JSON.stringify(creatures, null, 2), 'utf-8');
  return manifest;
}

export function deleteRun(runId: string): boolean {
  const job = getJobState(runId);
  if (job?.running) {
    throw new Error('Cannot delete a run while a pipeline job is actively executing.');
  }
  const runDir = getRunDir(runId);
  if (!existsSync(runDir)) return false;
  rmSync(runDir, { recursive: true, force: true });
  getJobsMap().delete(runId);
  return true;
}

export function runCheckEnv(): Promise<Record<string, unknown>> {
  const factoryDir = getFactoryDir();
  const cliPath = path.join(factoryDir, 'cli.py');
  const pythonExe = getPythonExecutable();

  return new Promise((resolve, reject) => {
    if (!existsSync(cliPath)) {
      reject(new Error(`Creature Factory CLI not found at ${cliPath}`));
      return;
    }

    const child = spawn(pythonExe, [cliPath, 'check-env'], {
      cwd: factoryDir,
      windowsHide: true,
      env: { ...process.env, PYTHONIOENCODING: 'utf-8' },
    });

    let stdout = '';
    let stderr = '';
    child.stdout.on('data', chunk => {
      stdout += String(chunk);
    });
    child.stderr.on('data', chunk => {
      stderr += String(chunk);
    });
    child.on('error', err => reject(err));
    child.on('close', code => {
      if (code !== 0) {
        reject(new Error(stderr.trim() || stdout.trim() || `check-env exited with code ${code}`));
        return;
      }
      try {
        resolve(JSON.parse(stdout) as Record<string, unknown>);
      } catch (err) {
        reject(new Error(`Failed to parse check-env JSON: ${String(err)}`));
      }
    });
  });
}

export function startPipelineJob(options: {
  runId: string;
  command: 'generate-data' | 'generate-assets' | 'upload' | 'run-all';
  args: string[];
  configPayload?: Record<string, unknown>;
}): FactoryJobState {
  const safeRunId = validateRunId(options.runId);
  const jobs = getJobsMap();
  const existing = jobs.get(safeRunId);
  if (existing?.running) {
    throw new Error(`A job is already running for '${safeRunId}'.`);
  }

  const factoryDir = getFactoryDir();
  const cliPath = path.join(factoryDir, 'cli.py');
  const pythonExe = getPythonExecutable();
  mkdirSync(getOutputsDir(), { recursive: true });

  let tmpConfigPath: string | null = null;
  const fullArgs = [cliPath, options.command, ...options.args];

  if (options.configPayload) {
    tmpConfigPath = path.join(os.tmpdir(), `ws-cf-${safeRunId}-${Date.now()}.json`);
    writeFileSync(tmpConfigPath, JSON.stringify(options.configPayload), 'utf-8');
    fullArgs.push('--config-json', tmpConfigPath);
  }

  const state: FactoryJobState = {
    runId: safeRunId,
    command: options.command,
    running: true,
    stage: options.command,
    percent: 2,
    message: `Starting ${options.command}...`,
    logs: [`[${new Date().toLocaleTimeString()}] Spawned ${options.command}`],
    error: null,
    startedAtUtc: new Date().toISOString(),
    finishedAtUtc: null,
    exitCode: null,
  };
  jobs.set(safeRunId, state);

  const appendLog = (line: string) => {
    state.logs.push(line);
    if (state.logs.length > 200) {
      state.logs.splice(0, state.logs.length - 200);
    }
  };

  const cleanupTmp = () => {
    if (tmpConfigPath && existsSync(tmpConfigPath)) {
      try {
        rmSync(tmpConfigPath, { force: true });
      } catch {
        // Ignore temp file cleanup failures
      }
    }
  };

  const child = spawn(pythonExe, fullArgs, {
    cwd: factoryDir,
    windowsHide: true,
    env: { ...process.env, PYTHONIOENCODING: 'utf-8', PYTHONUNBUFFERED: '1' },
  });

  let stdoutBuffer = '';
  child.stdout.on('data', chunk => {
    stdoutBuffer += String(chunk);
    const lines = stdoutBuffer.split(/\r?\n/);
    stdoutBuffer = lines.pop() ?? '';

    for (const rawLine of lines) {
      const trimmed = rawLine.trim();
      if (!trimmed) continue;
      try {
        const evt = JSON.parse(trimmed) as Record<string, unknown>;
        if (evt.event === 'progress') {
          if (typeof evt.stage === 'string') state.stage = evt.stage;
          if (typeof evt.percent === 'number') state.percent = evt.percent;
          if (typeof evt.message === 'string') {
            state.message = evt.message;
            appendLog(`[${state.percent}%] ${evt.message}`);
          }
        } else if (evt.event === 'log' && typeof evt.message === 'string') {
          appendLog(evt.message);
        } else if (evt.event === 'error' && typeof evt.message === 'string') {
          state.error = evt.message;
          appendLog(`ERROR: ${evt.message}`);
        } else if (evt.event === 'done') {
          state.percent = 100;
          state.message = `Completed (${String(evt.status ?? 'done')})`;
          appendLog(`DONE: ${state.message}`);
        }
      } catch {
        appendLog(trimmed);
      }
    }
  });

  child.stderr.on('data', chunk => {
    const text = String(chunk).trim();
    if (!text) return;
    for (const line of text.split(/\r?\n/)) {
      if (line.trim()) appendLog(`[stderr] ${line.trim()}`);
    }
  });

  child.on('error', err => {
    cleanupTmp();
    state.running = false;
    state.error = err.message;
    state.message = `Failed to launch Python: ${err.message}`;
    state.finishedAtUtc = new Date().toISOString();
    state.exitCode = -1;
    appendLog(`SPAWN ERROR: ${err.message}`);
  });

  child.on('close', code => {
    cleanupTmp();
    state.running = false;
    state.exitCode = code ?? -1;
    state.finishedAtUtc = new Date().toISOString();
    if (code === 0) {
      state.percent = 100;
    } else if (!state.error) {
      state.error = `Pipeline exited with code ${code}`;
    }
  });

  return state;
}
