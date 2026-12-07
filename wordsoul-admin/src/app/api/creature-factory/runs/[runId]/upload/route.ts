import { NextResponse } from 'next/server';
import { startPipelineJob } from '@/lib/creatureFactoryRunner';

export const runtime = 'nodejs';
export const dynamic = 'force-dynamic';

export async function POST(
  req: Request,
  context: { params: Promise<{ runId: string }> }
) {
  try {
    const { runId } = await context.params;
    const body = (await req.json().catch(() => ({}))) as {
      skipCloudinary?: boolean;
      secrets?: Record<string, string>;
    };

    const args = ['--run-id', runId];
    if (body.skipCloudinary) {
      args.push('--skip-cloudinary');
    }

    const job = startPipelineJob({
      runId,
      command: 'upload',
      args,
      configPayload: body.secrets ? { secrets: body.secrets } : undefined,
    });

    return NextResponse.json({ runId, job }, { status: 202 });
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'Failed to start upload job';
    return NextResponse.json({ error: msg }, { status: 400 });
  }
}
