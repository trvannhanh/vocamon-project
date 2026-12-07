import { NextResponse } from 'next/server';
import { updateRunCreatures } from '@/lib/creatureFactoryRunner';

export const runtime = 'nodejs';
export const dynamic = 'force-dynamic';

export async function PUT(
  req: Request,
  context: { params: Promise<{ runId: string }> }
) {
  try {
    const { runId } = await context.params;
    const body = (await req.json()) as { creatures?: unknown[] };
    if (!Array.isArray(body.creatures) || body.creatures.length === 0) {
      return NextResponse.json({ error: 'creatures must be a non-empty array.' }, { status: 400 });
    }
    const manifest = updateRunCreatures(runId, body.creatures);
    return NextResponse.json({ manifest });
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'Failed to save creatures';
    return NextResponse.json({ error: msg }, { status: 400 });
  }
}
