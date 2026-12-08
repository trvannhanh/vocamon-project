import { NextResponse } from 'next/server';
import { listRuns, makeRunId, startPipelineJob } from '@/lib/creatureFactoryRunner';

export const runtime = 'nodejs';
export const dynamic = 'force-dynamic';

export async function GET() {
  try {
    return NextResponse.json({ runs: listRuns() });
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'Failed to list runs';
    return NextResponse.json({ error: msg }, { status: 500 });
  }
}

export async function POST(req: Request) {
  try {
    const body = (await req.json()) as {
      requestText?: string;
      mode?: 'data-only' | 'full-auto';
      settings?: Record<string, unknown>;
      templates?: Record<string, string>;
      secrets?: Record<string, string>;
      skipCloudinary?: boolean;
    };

    const requestText = (body.requestText ?? '').trim();
    const preferredType =
      typeof body.settings?.preferredType === 'string' && body.settings.preferredType.trim()
        ? body.settings.preferredType.trim()
        : '';
    const runSeed = requestText || `auto-${preferredType || 'random'}`;

    const runId = makeRunId(runSeed);
    const command = body.mode === 'full-auto' ? 'run-all' : 'generate-data';
    const args = ['--request', requestText, '--run-id', runId];
    if (command === 'run-all' && body.skipCloudinary) {
      args.push('--skip-cloudinary');
    }

    const job = startPipelineJob({
      runId,
      command,
      args,
      configPayload: {
        settings: body.settings,
        templates: body.templates,
        secrets: body.secrets,
      },
    });

    return NextResponse.json({ runId, job }, { status: 202 });
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'Failed to start Creature Factory job';
    return NextResponse.json({ error: msg }, { status: 400 });
  }
}
