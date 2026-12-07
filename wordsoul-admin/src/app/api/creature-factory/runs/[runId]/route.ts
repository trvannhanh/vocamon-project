import { NextResponse } from 'next/server';
import { deleteRun, readRunDetail } from '@/lib/creatureFactoryRunner';

export const runtime = 'nodejs';
export const dynamic = 'force-dynamic';

export async function GET(
  _req: Request,
  context: { params: Promise<{ runId: string }> }
) {
  try {
    const { runId } = await context.params;
    const detail = readRunDetail(runId);
    if (!detail.manifest && !detail.job) {
      return NextResponse.json({ error: `Run '${runId}' not found.` }, { status: 404 });
    }
    return NextResponse.json(detail);
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'Invalid run request';
    return NextResponse.json({ error: msg }, { status: 400 });
  }
}

export async function DELETE(
  _req: Request,
  context: { params: Promise<{ runId: string }> }
) {
  try {
    const { runId } = await context.params;
    const deleted = deleteRun(runId);
    if (!deleted) {
      return NextResponse.json({ error: `Run '${runId}' not found.` }, { status: 404 });
    }
    return NextResponse.json({ deleted: true, runId });
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'Failed to delete run';
    return NextResponse.json({ error: msg }, { status: 400 });
  }
}
