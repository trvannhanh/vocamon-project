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
    const body = (await req.json()) as {
      stageIndex?: number;
      assetType?: 'all' | 'full' | 'portrait' | 'sprite';
      settings?: Record<string, unknown>;
      templates?: Record<string, string>;
      secrets?: Record<string, string>;
    };

    const assetType = body.assetType ?? 'all';
    const args = ['--run-id', runId, '--asset-type', assetType];
    if (typeof body.stageIndex === 'number' && Number.isInteger(body.stageIndex)) {
      args.push('--stage-index', String(body.stageIndex));
    }

    const job = startPipelineJob({
      runId,
      command: 'generate-assets',
      args,
      configPayload: {
        settings: body.settings,
        templates: body.templates,
        secrets: body.secrets,
      },
    });

    return NextResponse.json({ runId, job }, { status: 202 });
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'Failed to start asset generation';
    return NextResponse.json({ error: msg }, { status: 400 });
  }
}
