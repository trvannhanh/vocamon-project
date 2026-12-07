import { NextResponse } from 'next/server';
import { runCheckEnv } from '@/lib/creatureFactoryRunner';

export const runtime = 'nodejs';
export const dynamic = 'force-dynamic';

export async function GET() {
  try {
    const info = await runCheckEnv();
    return NextResponse.json(info);
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'Unable to check Python environment';
    return NextResponse.json({ error: msg }, { status: 500 });
  }
}
